using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Overcharge
{
    /// <summary>
    /// Talks to LM Studio's OpenAI-compatible local server (GET /v1/models, POST /v1/chat/completions).
    /// All network work runs on worker threads; results are handed back to the game thread in Pump().
    /// </summary>
    public class LlmClient
    {
        public class Msg { public string role, text; public Msg(string r, string t) { role = r; text = t; } }
        public class Call
        {
            readonly StringBuilder sb = new StringBuilder(); public volatile bool done, failed; public string error = ""; public Action<Call> Done; internal CancellationTokenSource cts; public string tag; public float ms;
            public string Text { get { lock (sb) return sb.ToString(); } } internal void Append(string s) { lock (sb) sb.Append(s); } internal void Clear() { lock (sb) sb.Length = 0; } public void Cancel() { Done = null; try { cts.Cancel(); } catch (Exception) { } }
        }
        public enum Link { Unknown, Checking, Ok, NoModel, Down }
        public string Url = "http://localhost:1234/v1", Model = "", Key = ""; public float Temperature = .8f; public int MaxTokens = 700; public bool Enabled = true; public volatile Link State = Link.Unknown; public volatile string Info = ""; public List<string> Models = new List<string>(); public string Active = ""; public float LastMs;
        readonly HttpClient http; readonly ConcurrentQueue<Action> main = new ConcurrentQueue<Action>(); bool schemaOk = true; int epoch;
        public LlmClient() { http = new HttpClient(new HttpClientHandler { UseProxy = false }) { Timeout = Timeout.InfiniteTimeSpan }; }
        public bool Ready { get { return Enabled && State == Link.Ok; } }
        /// <summary>Accepts "localhost:1234", ".../v1", ".../v1/chat/completions" and so on.</summary>
        public string Base { get { string u = (Url ?? "").Trim().TrimEnd('/'); if (u.Length == 0) u = "http://localhost:1234"; if (!u.StartsWith("http", StringComparison.OrdinalIgnoreCase)) u = "http://" + u; int i = u.IndexOf("/chat/completions", StringComparison.OrdinalIgnoreCase); if (i > 0) u = u.Substring(0, i); if (u.EndsWith("/models", StringComparison.OrdinalIgnoreCase)) u = u.Substring(0, u.Length - 7); if (!u.EndsWith("/v1", StringComparison.OrdinalIgnoreCase)) u += "/v1"; return u.Replace("://localhost", "://127.0.0.1"); } }
        public void Pump() { Action a; int n = 0; while (n++ < 64 && main.TryDequeue(out a)) a(); }
        HttpRequestMessage Req(HttpMethod m, string path, string body) { var r = new HttpRequestMessage(m, Base + path); if (!string.IsNullOrEmpty(Key)) r.Headers.TryAddWithoutValidation("Authorization", "Bearer " + Key.Trim()); if (body != null) r.Content = new StringContent(body, new UTF8Encoding(false), "application/json"); return r; }

        /// <summary>Looks for the server and a chat model. Safe to call as often as you like.</summary>
        public void Check(Action<bool> then = null)
        {
            if (!Enabled) { State = Link.Unknown; Info = "Kapalı"; if (then != null) then(false); return; }
            State = Link.Checking; int my = ++epoch; Task.Run(async () =>
            {
                var found = new List<string>(); string err = ""; try { using (var c = new CancellationTokenSource(6000)) using (var q = Req(HttpMethod.Get, "/models", null)) using (var r = await http.SendAsync(q, c.Token).ConfigureAwait(false)) { string s = await r.Content.ReadAsStringAsync().ConfigureAwait(false); if (!r.IsSuccessStatusCode) err = "HTTP " + (int)r.StatusCode; else { var j = Json.Parse(s); for (int i = 0; i < j["data"].Count; i++) { string id = j["data"][i]["id"].Str(); if (id.Length > 0 && id.IndexOf("embed", StringComparison.OrdinalIgnoreCase) < 0) found.Add(id); } } } }
                catch (Exception e) { err = Root(e); }
                main.Enqueue(() => { if (my != epoch) return; Models = found; if (err != "") { State = Link.Down; Info = "LM Studio'ya ulaşılamadı (" + err + ")"; Active = ""; } else if (found.Count == 0) { State = Link.NoModel; Info = "Sunucu açık ama yüklü model yok"; Active = ""; } else { Active = found.Contains(Model) ? Model : found[0]; State = Link.Ok; Info = "Bağlı: " + Active; } if (then != null) then(State == Link.Ok); });
            });
        }
        static string Root(Exception e) { while (e.InnerException != null) e = e.InnerException; return e is OperationCanceledException ? "zaman aşımı" : e.Message.Length > 90 ? e.Message.Substring(0, 90) : e.Message; }

        public string Body(List<Msg> msgs, Json schema, int maxTok, bool stream, float temp)
        {
            var m = Json.Arr(); foreach (var x in msgs) m.Add(Json.Obj().Set("role", x.role).Set("content", x.text)); var b = Json.Obj().Set("model", Active).Set("messages", m).Set("temperature", temp).Set("max_tokens", maxTok).Set("stream", stream); if (schema != null) b.Set("response_format", Json.Obj().Set("type", "json_schema").Set("json_schema", Json.Obj().Set("name", "overcharge").Set("strict", true).Set("schema", schema))); return b.ToString();
        }
        /// <summary>Streams a reply. Done is always called once, on the game thread.</summary>
        public Call Chat(string tag, List<Msg> msgs, Json schema, Action<Call> done, int maxTok = 0, float temp = -1, int firstMs = 60000, int totalMs = 180000)
        {
            var c = new Call { Done = done, tag = tag, cts = new CancellationTokenSource() }; if (maxTok <= 0) maxTok = MaxTokens; if (temp < 0) temp = Temperature; int my = epoch; var t0 = DateTime.UtcNow;
            Task.Run(async () =>
            {
                try { bool useSchema = schemaOk && schema != null; if (!await Try(c, msgs, useSchema ? schema : null, maxTok, temp, firstMs, totalMs).ConfigureAwait(false) && useSchema) { schemaOk = false; c.Clear(); if (!await Try(c, msgs, null, maxTok, temp, firstMs, totalMs).ConfigureAwait(false)) c.failed = true; } else if (c.error != "") c.failed = true; }
                catch (Exception e) { c.failed = true; c.error = Root(e); bool net = !(e is OperationCanceledException) || !c.cts.IsCancellationRequested; if (net && c.Text.Length == 0) main.Enqueue(() => { if (my == epoch && !(e is OperationCanceledException)) { State = Link.Down; Info = "Bağlantı koptu (" + c.error + ")"; } }); }
                c.ms = (float)(DateTime.UtcNow - t0).TotalMilliseconds; c.done = true; main.Enqueue(() => { LastMs = c.ms; var d = c.Done; c.Done = null; if (d != null) d(c); });
            }); return c;
        }
        async Task<bool> Try(Call c, List<Msg> msgs, Json schema, int maxTok, float temp, int firstMs, int totalMs)
        {
            c.error = ""; using (var life = CancellationTokenSource.CreateLinkedTokenSource(c.cts.Token)) using (var q = Req(HttpMethod.Post, "/chat/completions", Body(msgs, schema, maxTok, true, temp)))
            {
                life.CancelAfter(firstMs); using (var r = await http.SendAsync(q, HttpCompletionOption.ResponseHeadersRead, life.Token).ConfigureAwait(false))
                {
                    if (!r.IsSuccessStatusCode) { string e = await r.Content.ReadAsStringAsync().ConfigureAwait(false); c.error = "HTTP " + (int)r.StatusCode + " " + Util.Clean(e, 140); return false; }
                    using (life.Token.Register(() => { try { r.Dispose(); } catch (Exception) { } })) using (var s = await r.Content.ReadAsStreamAsync().ConfigureAwait(false)) using (var rd = new StreamReader(s, Encoding.UTF8))
                    {
                        bool any = false, think = false; string raw = ""; while (true)
                        {
                            string line; try { line = await rd.ReadLineAsync().ConfigureAwait(false); } catch (Exception) { if (life.IsCancellationRequested) throw new OperationCanceledException(); throw; } if (line == null) break; if (line.StartsWith("data:", StringComparison.Ordinal)) { string d = line.Substring(5).Trim(); if (d == "[DONE]") break; var j = Json.Parse(d); if (j.Has("error")) { c.error = Util.Clean(j["error"].Kind == Json.K.Obj ? j["error"]["message"].Str() : j["error"].Str(), 140); return false; } var dl = j["choices"][0]["delta"]; string p = dl["content"].Str(); if (p.Length == 0 && !think && (dl.Has("reasoning_content") || dl.Has("reasoning"))) { think = true; life.CancelAfter(totalMs); } if (p.Length > 0) { if (!any) { any = true; life.CancelAfter(totalMs); } c.Append(p); } } else if (line.Length > 0 && !line.StartsWith("event:", StringComparison.Ordinal) && !line.StartsWith(":", StringComparison.Ordinal)) raw += line + "\n";
                        }
                        if (!any && raw.Length > 0) { var j = Json.Parse(raw); string t = j["choices"][0]["message"]["content"].Str(); if (t.Length > 0) c.Append(t); else if (j.Has("error")) { c.error = Util.Clean(j["error"].Kind == Json.K.Obj ? j["error"]["message"].Str() : j["error"].Str(), 140); return false; } }
                        if (c.Text.Trim().Length == 0) { c.error = "boş yanıt"; return false; } return true;
                    }
                }
            }
        }
    }
}
