using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Overcharge
{
    /// <summary>
    /// Small forgiving JSON reader/writer. Local language models often return slightly broken JSON
    /// (markdown fences, trailing commas, cut-off endings), so the reader repairs what it can.
    /// </summary>
    public class Json
    {
        public enum K { Null, Bool, Num, Str, Arr, Obj }
        public K Kind = K.Null; public double N; public string S; public bool B;
        public List<Json> L; public Dictionary<string, Json> O; List<string> order;

        public static Json Obj() { return new Json { Kind = K.Obj, O = new Dictionary<string, Json>(), order = new List<string>() }; }
        public static Json Arr() { return new Json { Kind = K.Arr, L = new List<Json>() }; }
        public static implicit operator Json(string s) { return s == null ? new Json() : new Json { Kind = K.Str, S = s }; }
        public static implicit operator Json(double d) { return new Json { Kind = K.Num, N = d }; }
        public static implicit operator Json(float d) { return new Json { Kind = K.Num, N = Math.Round(d, 4) }; }
        public static implicit operator Json(int d) { return new Json { Kind = K.Num, N = d }; }
        public static implicit operator Json(bool b) { return new Json { Kind = K.Bool, B = b }; }

        public Json Set(string k, Json v) { if (!O.ContainsKey(k)) order.Add(k); O[k] = v ?? new Json(); return this; }
        public Json Add(Json v) { L.Add(v ?? new Json()); return this; }
        static readonly Json Nil = new Json();
        public Json this[string k] { get { Json v; return Kind == K.Obj && O.TryGetValue(k, out v) ? v : Nil; } }
        public Json this[int i] { get { return Kind == K.Arr && i >= 0 && i < L.Count ? L[i] : Nil; } }
        public int Count { get { return Kind == K.Arr ? L.Count : Kind == K.Obj ? O.Count : 0; } }
        public bool Has(string k) { return Kind == K.Obj && O.ContainsKey(k) && O[k].Kind != K.Null; }
        /// <summary>The text ended before the object was closed; whatever was read last may be half a sentence.</summary>
        public bool Cut;
        public bool IsNull { get { return Kind == K.Null; } }
        public IEnumerable<string> Keys { get { return Kind == K.Obj ? (IEnumerable<string>)order : new string[0]; } }

        public string Str(string d = "") { return Kind == K.Str ? S : Kind == K.Num ? N.ToString(CultureInfo.InvariantCulture) : Kind == K.Bool ? (B ? "true" : "false") : d; }
        public float Num(float d = 0)
        {
            if (Kind == K.Num) return double.IsNaN(N) || double.IsInfinity(N) ? d : (float)N;
            double v; if (Kind == K.Str && double.TryParse(S.Trim().TrimStart('+'), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return (float)v;
            return d;
        }
        public int Int(int d = 0) { return (int)Math.Round(Num(d)); }
        public bool Bool(bool d = false) { return Kind == K.Bool ? B : Kind == K.Str ? S.ToLowerInvariant() == "true" : Kind == K.Num ? N != 0 : d; }

        // ---- writer
        public override string ToString() { var sb = new StringBuilder(); W(sb); return sb.ToString(); }
        void W(StringBuilder sb)
        {
            switch (Kind)
            {
                case K.Null: sb.Append("null"); break;
                case K.Bool: sb.Append(B ? "true" : "false"); break;
                case K.Num: sb.Append(N.ToString("R", CultureInfo.InvariantCulture)); break;
                case K.Str: Q(sb, S); break;
                case K.Arr: sb.Append('['); for (int i = 0; i < L.Count; i++) { if (i > 0) sb.Append(','); L[i].W(sb); } sb.Append(']'); break;
                case K.Obj: sb.Append('{'); bool f = true; foreach (var k in order) { if (!f) sb.Append(','); f = false; Q(sb, k); sb.Append(':'); O[k].W(sb); } sb.Append('}'); break;
            }
        }
        static void Q(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break; case '\\': sb.Append("\\\\"); break; case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break; case '\t': sb.Append("\\t"); break;
                    default: if (c < 32) sb.Append("\\u").Append(((int)c).ToString("x4")); else sb.Append(c); break;
                }
            }
            sb.Append('"');
        }

        // ---- reader
        class P { public string t; public int i; public bool cut; }
        /// <summary>Parses the first JSON object found in the text; returns null when there is none.</summary>
        public static Json ParseLoose(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            int th = text.LastIndexOf("</think>", StringComparison.OrdinalIgnoreCase); if (th >= 0) text = text.Substring(th + 8);
            int a = text.IndexOf('{'); if (a < 0) return null;
            var p = new P { t = text, i = a };
            try { var v = V(p); v.Cut = p.cut; return v.Kind == K.Obj && v.Count > 0 ? v : null; } catch (Exception) { return null; }
        }
        public static Json Parse(string text)
        {
            try { var p = new P { t = text ?? "", i = 0 }; Ws(p); return p.i >= p.t.Length ? new Json() : V(p); } catch (Exception) { return new Json(); }
        }
        static void Ws(P p)
        {
            while (p.i < p.t.Length)
            {
                char c = p.t[p.i];
                if (c <= ' ' || c == '\uFEFF') p.i++;
                else if (c == '/' && p.i + 1 < p.t.Length && p.t[p.i + 1] == '/') { while (p.i < p.t.Length && p.t[p.i] != '\n') p.i++; }
                else break;
            }
        }
        static Json V(P p)
        {
            Ws(p); if (p.i >= p.t.Length) { p.cut = true; return new Json(); }
            char c = p.t[p.i];
            if (c == '{')
            {
                p.i++; var o = Obj();
                while (true)
                {
                    Ws(p); if (p.i >= p.t.Length) { p.cut = true; return o; }
                    c = p.t[p.i];
                    if (c == '}') { p.i++; return o; }
                    if (c == ',') { p.i++; continue; }
                    string k = c == '"' || c == '\'' || c == '“' ? RS(p) : Bare(p); if (k.Length == 0) { p.i++; continue; }
                    Ws(p); if (p.i < p.t.Length && p.t[p.i] == ':') p.i++;
                    o.Set(k, V(p)); if (p.cut) return o;
                }
            }
            if (c == '[')
            {
                p.i++; var l = Arr();
                while (true)
                {
                    Ws(p); if (p.i >= p.t.Length) { p.cut = true; return l; }
                    if (p.t[p.i] == ']') { p.i++; return l; }
                    if (p.t[p.i] == ',') { p.i++; continue; }
                    if (p.t[p.i] == '}') return l;
                    l.Add(V(p)); if (p.cut) return l;
                }
            }
            if (c == '"' || c == '\'' || c == '“') return RS(p);
            string b = Bare(p); if (b.Length == 0) { p.i++; return new Json(); }
            string lo = b.ToLowerInvariant();
            if (lo == "true") return true; if (lo == "false") return false; if (lo == "null" || lo == "none") return new Json();
            double d; if (double.TryParse(b.TrimStart('+'), NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return d;
            return b;
        }
        static string Bare(P p)
        {
            int a = p.i; while (p.i < p.t.Length && ",:{}[]\"\n\r\t ".IndexOf(p.t[p.i]) < 0) p.i++;
            return p.t.Substring(a, p.i - a);
        }
        static string RS(P p)
        {
            char q = p.t[p.i] == '“' ? '”' : p.t[p.i]; p.i++; var sb = new StringBuilder();
            while (p.i < p.t.Length)
            {
                char c = p.t[p.i++];
                if (c == q)
                {
                    // tolerate unescaped quotes inside a sentence: a real terminator is followed by , : } ] or the end
                    int j = p.i; while (j < p.t.Length && p.t[j] <= ' ') j++;
                    if (j >= p.t.Length || ",:}]".IndexOf(p.t[j]) >= 0) return sb.ToString();
                    sb.Append(q); continue;
                }
                if (c == '\\' && p.i < p.t.Length)
                {
                    c = p.t[p.i++];
                    switch (c)
                    {
                        case 'n': sb.Append('\n'); break; case 't': sb.Append('\t'); break; case 'r': break; case 'b': break; case 'f': break;
                        case 'u':
                            int cp; if (p.i + 4 <= p.t.Length && int.TryParse(p.t.Substring(p.i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out cp)) { sb.Append((char)cp); p.i += 4; }
                            break;
                        default: sb.Append(c); break;
                    }
                }
                else sb.Append(c);
            }
            p.cut = true; return sb.ToString();
        }
        /// <summary>Reads a string field out of JSON that is still streaming in (used to type NPC lines live).</summary>
        public static string PartialString(string text, string key)
        {
            int th = text.LastIndexOf("</think>", StringComparison.OrdinalIgnoreCase); if (th >= 0) text = text.Substring(th + 8);
            int k = text.IndexOf("\"" + key + "\"", StringComparison.Ordinal); if (k < 0) return "";
            int i = text.IndexOf(':', k + key.Length + 2); if (i < 0) return "";
            i++; while (i < text.Length && text[i] <= ' ') i++;
            if (i >= text.Length || text[i] != '"') return "";
            var p = new P { t = text, i = i }; string s = RS(p); return s.TrimEnd('\\');
        }
    }
}
