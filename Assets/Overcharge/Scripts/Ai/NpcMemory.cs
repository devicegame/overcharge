using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    /// <summary>What one character knows and feels about Murdoc. Saved with the game and sent to the model on every turn.</summary>
    public class NpcMemory
    {
        static readonly Dictionary<string, NpcMemory> all = new Dictionary<string, NpcMemory>(); public string id; public float trust = 40, fear = 10; public int met, done, failed, refused, betrayed; public readonly List<string> facts = new List<string>(); public readonly List<KeyValuePair<string, string>> talk = new List<KeyValuePair<string, string>>();
        public static NpcMemory Of(string id) { NpcMemory m; if (!all.TryGetValue(id, out m)) { m = new NpcMemory { id = id }; switch (id) { case "kivilcim": m.trust = 62; break; case "tahsin": m.trust = 28; break; case "rifat": m.trust = 22; break; case "cemo": m.fear = 38; m.trust = 30; break; case "hatice": m.trust = 52; break; } all[id] = m; } return m; }
        public void Trust(float d) { trust = Mathf.Clamp(trust + d, 0, 100); } public void Fear(float d) { fear = Mathf.Clamp(fear + d, 0, 100); }
        public void Remember(string s) { s = Util.Clean(s, 130); if (s.Length < 4) return; foreach (var f in facts) if (string.Equals(f, s, System.StringComparison.OrdinalIgnoreCase)) return; facts.Add(s); while (facts.Count > 14) facts.RemoveAt(0); }
        public void Said(string role, string text) { talk.Add(new KeyValuePair<string, string>(role, Util.Clean(text, 420))); while (talk.Count > 16) talk.RemoveAt(0); }
        public string Mood { get { return fear > 62 ? (trust > 55 ? "saygılı ama ürkek" : "korkmuş") : trust > 74 ? "sadık" : trust > 52 ? "sıcak" : trust > 32 ? "temkinli" : trust > 14 ? "soğuk" : "düşman"; } }
        public static void Reset() { all.Clear(); }
        public static Json Save() { var o = Json.Obj(); foreach (var m in all.Values) { Json f = Json.Arr(), t = Json.Arr(); foreach (var s in m.facts) f.Add(s); foreach (var k in m.talk) t.Add(Json.Arr().Add(k.Key).Add(k.Value)); o.Set(m.id, Json.Obj().Set("t", m.trust).Set("f", m.fear).Set("m", m.met).Set("d", m.done).Set("x", m.failed).Set("r", m.refused).Set("b", m.betrayed).Set("facts", f).Set("talk", t)); } return o; }
        public static void Load(Json j) { Reset(); foreach (var k in j.Keys) { if (NpcDef.Get(k) == null) continue; var m = Of(k); var o = j[k]; m.trust = o["t"].Num(40); m.fear = o["f"].Num(10); m.met = o["m"].Int(); m.done = o["d"].Int(); m.failed = o["x"].Int(); m.refused = o["r"].Int(); m.betrayed = o["b"].Int(); for (int i = 0; i < o["facts"].Count; i++) m.facts.Add(o["facts"][i].Str()); for (int i = 0; i < o["talk"].Count; i++) m.talk.Add(new KeyValuePair<string, string>(o["talk"][i][0].Str(), o["talk"][i][1].Str())); } }
    }
}
