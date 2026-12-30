using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Overcharge
{
    public class Turn { public string reply = "", tone = "sakin", remember = ""; public float trust, fear; public Quest offer; public bool end, llm; public string note = ""; }

    /// <summary>
    /// A free-form conversation with one character. With LM Studio running every line is written by the local model;
    /// otherwise the offline writer answers from the same memory, city state and intent.
    /// </summary>
    public class Dialogue
    {
        public readonly NpcDef npc; public readonly NpcMemory mem; public readonly bool radio; public Quest offer; public LlmClient.Call call; public bool busy, ended; public Action<Turn> OnTurn; public int turns; readonly LlmClient llm; public string partial { get { return call == null ? "" : Json.PartialString(call.Text, "reply"); } } float bonus; bool threatened; int asked; string seenTopic = "";
        public Dialogue(NpcDef n, LlmClient l, bool radio = false) { npc = n; llm = l; mem = NpcMemory.Of(n.id); this.radio = radio; }
        public void Close() { if (call != null) call.Cancel(); call = null; busy = false; }

        // ---------------------------------------------------------------- prompt
        static Json S(string d, params string[] en) { var j = Json.Obj().Set("type", "string").Set("description", d); if (en.Length > 0) { var a = Json.Arr(); foreach (var e in en) a.Add(e); j.Set("enum", a); } return j; } static Json I(string d, int a, int b) { return Json.Obj().Set("type", "integer").Set("description", d).Set("minimum", a).Set("maximum", b); }
        static Json O(Json props) { var r = Json.Arr(); foreach (var k in props.Keys) r.Add(k); return Json.Obj().Set("type", "object").Set("properties", props).Set("required", r).Set("additionalProperties", false); }
        static readonly string[] Tones = { "sakin", "sicak", "ofkeli", "korkmus", "uzgun", "alayci", "minnettar" };
        public static Json TurnSchema()
        {
            var of = O(Json.Obj().Set("title", S("2-4 kelimelik görev adı")).Set("brief", S("1-2 cümle: ne olacak ve neden")).Set("objective", S("görev türü", Stage.Ids)).Set("district", S("bölge", City.Names)).Set("count", I("hedef sayısı", 1, 9)).Set("bonus", I("pazarlıkla eklenen ödül yüzdesi", 0, 60)).Set("terms", S("anlaşma koşulu, yoksa boş")));
            var any = Json.Obj().Set("anyOf", Json.Arr().Add(Json.Obj().Set("type", "null")).Add(of)); return O(Json.Obj().Set("reply", S("karakterin ağzından 1-3 kısa cümle")).Set("tone", S("ton", Tones)).Set("trust", I("güven değişimi", -15, 15)).Set("fear", I("korku değişimi", -15, 20)).Set("remember", S("bu konuşmadan akılda kalacak tek cümle, yoksa boş")).Set("offer", any).Set("end", Json.Obj().Set("type", "boolean")));
        }
        public static string World(int focus)
        {
            var b = new StringBuilder(); b.Append("ŞEHİR DURUMU (canlı):\n"); for (int i = 0; i < 8; i++) b.Append("- ").Append(DistrictSim.I.Describe(i)).Append('\n'); b.Append("Murdoc'un karması: ").Append(Mathf.RoundToInt(Karma.V)).Append(" (").Append(Karma.Title).Append("; -100 yıkıcı, +100 kurtarıcı). Seviye ").Append(Stats.level).Append(", biten görev ").Append(Stats.quests).Append(".\n"); if (Game.I != null && Game.I.MakaraDown) b.Append("Makara yenildi; çete başsız ama dağılmadı.\n"); return b.ToString();
        }
        public static string Persona(NpcDef n, NpcMemory m)
        {
            var b = new StringBuilder(); b.Append("Sen ").Append(n.name).Append("'sin: ").Append(n.role).Append(". Yerin: ").Append(n.place).Append(".\nKişilik: ").Append(n.persona).Append("\nKonuşma tarzı: ").Append(n.speech).Append("\nİstediğin: ").Append(n.wants).Append("\nSırrın (güven 70 üstüyse ya da çok korkarsan ağzından kaçabilir): ").Append(n.secret).Append("\n\nMURDOC HAKKINDA HAFIZAN: güven ").Append(Mathf.RoundToInt(m.trust)).Append("/100, korku ").Append(Mathf.RoundToInt(m.fear)).Append("/100 (").Append(m.Mood).Append("). Görüşme ").Append(m.met).Append(", senin için bitirdiği iş ").Append(m.done).Append(", yarım kalan ").Append(m.failed).Append(".\n"); foreach (var f in m.facts) b.Append("* ").Append(f).Append('\n'); return b.ToString();
        }
        string System()
        {
            var b = new StringBuilder(); b.Append("Bu, gün batımındaki Ege liman şehri Sektör 01'de geçen bir aksiyon-RPG. Oyuncu, santral patlamasından sonra elektrik gücü kazanan eski hat teknisyeni Murdoc. Şehri Makara'nın Kablo Çetesi paylaşmış.\n\n").Append(Persona(npc, mem)).Append('\n').Append(World(npc.district)).Append("\nGÖREV TÜRLERİ (offer.objective):\n"); for (int i = 0; i < Stage.Ids.Length; i++) b.Append("- ").Append(Stage.Ids[i]).Append(": ").Append(Stage.Help[i]).Append('\n');
            b.Append("\nKURALLAR:\n1. Yalnızca JSON döndür. reply alanı Türkçe, doğal, karakterin ağzından, en çok 3 kısa cümle. Sahne tarifi, emoji, yıldız yok.\n2. Murdoc'un söylediğine gerçekten cevap ver; hafızandaki olaylara değin.\n3. Tehdit edilirsen korku artar, güven düşer; karakterin izin veriyorsa boyun eğ ya da diklen. İyilikte güven artar.\n4. Murdoc iş isterse, yardım teklif ederse ya da konuşma oraya gelirse offer doldur: şehir durumuna uyan, bu karaktere yakışan bir görev. Sohbet sürüyorsa offer null olsun.\n5. Pazarlık ederse bonus yükselt (en çok 60) ve terms alanına koşulu yaz.\n6. remember: yalnızca önemli bir şey olduysa (söz, tehdit, sır, anlaşma) üçüncü tekil kişiyle tek cümle.\n7. Murdoc vedalaşırsa end true.\n"); if (radio) b.Append("8. Bu konuşma telsizden yapılıyor; yüz yüze değilsiniz.\n"); return b.ToString();
        }
        List<LlmClient.Msg> Messages(string user) { var l = new List<LlmClient.Msg> { new LlmClient.Msg("system", System()) }; int from = Mathf.Max(0, mem.talk.Count - 10); if (from < mem.talk.Count && mem.talk[from].Key != "m") from++; string last = "system"; for (int i = from; i < mem.talk.Count; i++) { string r = mem.talk[i].Key == "m" ? "user" : "assistant", t = mem.talk[i].Value; if (r == "assistant") t = Json.Obj().Set("reply", t).ToString(); if (r == last) l[l.Count - 1].text += "\n" + t; else l.Add(new LlmClient.Msg(r, t)); last = r; } if (last == "user") l[l.Count - 1].text += "\n" + user; else l.Add(new LlmClient.Msg("user", user)); return l; }

        // ---------------------------------------------------------------- turns
        public void Open() { mem.met++; Ask("(Murdoc " + (radio ? "telsizden seni aradı" : "yanına geldi") + ". Hafızana göre onu karşıla. Henüz görev verme.)", null, true); }
        public void Say(string text) { text = Util.Clean(text, 300); if (text.Length == 0 || busy) return; var it = Intent.Read(text); mem.Said("m", text); if (offer != null && it.refuse) { } Ask(text, it, false); }
        void Ask(string text, Intent it, bool open)
        {
            busy = true; turns++; if (!llm.Ready) { Game.AfterReal(open ? .25f : Util.Rand(.5f, 1f), () => Finish(Offline(it, open), it, open)); return; }
            var msgs = Messages(text); if (!open && mem.talk.Count > 0) { msgs = Messages2(text); } call = llm.Chat("dialogue", msgs, TurnSchema(), c => { Turn t = c.failed ? null : FromModel(Json.ParseLoose(c.Text), c.Text, it, open); if (t == null) { t = Offline(it, open); t.note = c.failed ? c.error : "model yanıtı çözülemedi"; } call = null; Finish(t, it, open); });
        }
        List<LlmClient.Msg> Messages2(string text) { var last = mem.talk[mem.talk.Count - 1]; mem.talk.RemoveAt(mem.talk.Count - 1); var l = Messages(text); mem.talk.Add(last); return l; }
        Turn FromModel(Json j, string raw, Intent it, bool open)
        {
            string r = j == null ? "" : Util.Clean(j["reply"].Str(j["text"].Str()), 420); if (r.Length < 2) { if (j == null && raw.Length > 8 && raw.IndexOf('{') < 0) { int th = raw.LastIndexOf("</think>", StringComparison.OrdinalIgnoreCase); r = Util.Clean(th >= 0 ? raw.Substring(th + 8) : raw, 420); if (r.Length < 2) return null; var pt = new Turn { reply = r, llm = true }; if (!open) Fallback(pt, it, true); return pt; } return null; }
            var t = new Turn { llm = true, reply = r, tone = j["tone"].Str("sakin"), trust = Mathf.Clamp(j["trust"].Num(j["trust_delta"].Num()), -15, 15), fear = Mathf.Clamp(j["fear"].Num(j["fear_delta"].Num()), -15, 20), remember = j.Cut ? "" : Util.Clean(j["remember"].Str(), 130), end = j["end"].Bool() && !open }; if (!open) { t.offer = j.Cut && !j["offer"].Has("district") ? null : QuestFactory.FromJson(npc, j["offer"]); Fallback(t, it, j.Cut); } if (t.offer != null && t.offer.bonus > .05f && it != null && it.bargain <= 0 && it.threat <= 0) t.offer.bonus = Mathf.Min(t.offer.bonus, .15f); return t;
        }
        /// <summary>The player asked for work and the model answered without a usable offer (cut off, plain text, or twice in a row): write the job card here so the talk never leads nowhere.</summary>
        void Fallback(Turn t, Intent it, bool broken) { if (it == null || offer != null || t.offer != null || it.threat > .3f || !(it.quest || it.wants != null)) return; asked++; if (broken || asked > 1) { t.offer = Make(it); asked = 0; } }
        void Finish(Turn t, Intent it, bool open)
        {
            busy = false; if (ended) return; if (it != null && it.threat > .3f) { threatened = true; if (t.llm && t.fear < 4) t.fear += 6; if (t.llm && t.trust > 0) t.trust = -2; } mem.Trust(t.trust); mem.Fear(t.fear); if (!string.IsNullOrEmpty(t.remember)) mem.Remember(t.remember); mem.Said("n", t.reply); if (t.offer != null) { t.offer.forced = threatened; if (t.offer.bonus > bonus) bonus = t.offer.bonus; else t.offer.bonus = bonus; offer = t.offer; } if (offer != null && threatened) offer.forced = true; if (OnTurn != null) OnTurn(t);
        }
        public void Accept() { if (offer == null) return; mem.Remember("Murdoc \"" + offer.title + "\" işini kabul etti" + (offer.forced ? " ama beni tehdit ederek." : offer.bonus > .1f ? ", sıkı pazarlıkla." : ".")); }
        public void Refuse() { if (offer == null) return; mem.refused++; mem.Trust(-3); mem.Remember("Murdoc \"" + offer.title + "\" işini geri çevirdi."); offer = null; }

        // ---------------------------------------------------------------- offline writer
        Turn Offline(Intent it, bool open)
        {
            string id = npc.id; var t = new Turn(); var m = mem; if (open) { t.reply = Lines.Get(id, m.fear > 58 && m.fear > m.trust ? "fear" : m.trust > 66 ? "warm" : "greet"); string rec = Recall(); if (rec != "") t.reply += " " + rec; t.tone = m.fear > 58 ? "korkmus" : m.trust > 66 ? "sicak" : "sakin"; return t; }
            if (it.bye && !it.quest) { t.reply = Lines.Get(id, "bye"); t.end = true; return t; }
            if (it.insult > .3f) { t.reply = Lines.Get(id, "insult"); t.trust = -8; t.fear = 2; t.tone = "ofkeli"; t.remember = "Murdoc bana hakaret etti."; return t; }
            if (it.threat > .3f) { t.reply = Lines.Get(id, m.fear > 40 ? "fear" : "threat"); t.fear = 14; t.trust = -9; t.tone = m.fear > 30 || id == "cemo" || id == "hatice" ? "korkmus" : "alayci"; t.remember = "Murdoc beni tehdit etti: \"" + Util.Clean(it.raw, 60) + "\""; bool yields = m.fear + 14 > 34; if (offer != null) { if (yields) { bonus = Mathf.Min(.6f, bonus + .3f); offer.bonus = bonus; offer.terms = "Tehditle alınan fazladan pay"; t.offer = offer; t.reply += " Fazlasını da vereceğim, tamam."; } } else if (yields) { t.offer = Make(it); t.reply += " " + t.offer.brief; } return t; }
            if (it.bargain > .3f) { t.reply = Lines.Get(id, "bargain"); t.tone = "alayci"; if (offer != null) { if (bonus < .45f) { bonus = Mathf.Min(.5f, bonus + (m.trust > 45 ? .25f : .15f)); offer.bonus = bonus; offer.terms = "Pazarlık payı +%" + Mathf.RoundToInt(bonus * 100); t.offer = offer; t.trust = -1; t.remember = "Murdoc sıkı pazarlık etti."; } else t.reply = "Bundan fazlası yok. Ya al ya bırak."; } else { bonus = .2f; t.offer = Make(it); t.reply += " " + t.offer.brief; } return t; }
            if (it.accept && offer != null) { t.reply = Lines.Get(id, "accept"); t.trust = 2; t.offer = offer; return t; } if (it.refuse && offer != null) { t.reply = Lines.Get(id, "refuse"); offer = null; t.trust = -3; m.refused++; return t; }
            if (it.quest || it.wants != null) { t.offer = Make(it); t.reply = Lines.Get(id, "offer") + " " + t.offer.brief; return t; }
            if (it.topic == "gecmis") { t.reply = m.trust < 26 && id != "cemo" ? "Sana kendimi anlatacak kadar tanımıyorum seni." : Lines.Get(id, "self"); t.trust = 3; t.tone = "uzgun"; return t; } if (it.topic == "sehir" || it.district >= 0) { int d = it.district >= 0 ? it.district : npc.district; t.reply = Report(d); t.trust = 1; return t; } if (it.topic != "" && it.topic != id && it.topic != seenTopic) { seenTopic = it.topic; t.reply = id == "rifat" && (it.topic == "patlama" || it.topic == "rifat") ? Lines.Get(id, "idle") : id == "cemo" && it.topic == "makara" ? Lines.Get(id, "self") : id == "zeki" && it.topic == "patlama" ? Lines.Get(id, "self") : Lines.Get(id, it.topic); return t; }
            if (it.kind > .3f) { t.reply = Lines.Get(id, "kind"); t.trust = 7; t.fear = -5; t.tone = "minnettar"; t.remember = "Murdoc bana iyi davrandı."; return t; } if (it.greet) { t.reply = Lines.Get(id, m.trust > 60 ? "warm" : "greet"); t.trust = 1; return t; }
            if (turns >= 3 && offer == null && Util.Rand(0, 1) < .6f) { t.offer = Make(it); t.reply = Lines.Get(id, "offer") + " " + t.offer.brief; return t; } t.reply = Lines.Get(id, it.n.Length < 4 ? "huh" : "idle"); return t;
        }
        Quest Make(Intent it) { var q = QuestFactory.Offline(npc, it != null ? it.district : -1); if (it != null && it.wants != null) q.s1 = Stage.Make(it.wants.Value, q.s1.district, 0); q.bonus = bonus; return q; }
        string Recall() { if (mem.facts.Count == 0 || Util.Rand(0, 1) < .25f) return ""; string f = mem.facts[mem.facts.Count - 1]; string n = Intent.Norm(f); if (n.Contains("tehdit")) return "Beni tehdit ettiğini unutmadım."; if (n.Contains("hakaret")) return "Son söylediğin laf hâlâ kulağımda."; if (n.Contains("saldirdi")) return "Bana vurduğun yer hâlâ yanıyor."; if (n.Contains("geri cevirdi")) return "Geçen sefer beni geri çevirmiştin."; if (n.Contains("bitirdi") && n.Contains("insan")) return "Son işte insanları seçtin. Duydum."; if (n.Contains("bitirdi")) return "Son işi bitirdin, nasıl bitirdiğini de duydum."; if (n.Contains("basarisiz") || n.Contains("yarim")) return "Geçen sefer yarım kaldı, biliyorsun."; if (n.Contains("iyi davrandi")) return "Geçen seferki sözlerin iyi gelmişti."; return ""; }
        static string Report(int d) { var s = DistrictSim.I; string a = s.power[d] < .3f ? "zifiri karanlık" : s.power[d] < .6f ? "bir yanıp bir sönüyor" : "ışıl ışıl", b = s.gang[d] > .65f ? "Sokaklar tamamen çetenin." : s.gang[d] > .35f ? "Çete köşelerde, halk içeride." : s.gang[d] > .12f ? "Çete geri çekiliyor." : "Çeteden eser kalmadı.", c = s.morale[d] > .6f ? " İnsanlar umutlu." : s.morale[d] < .35f ? " İnsanlar pes etmek üzere." : ""; return City.Names[d] + " " + a + ". " + b + c; }

        // ---------------------------------------------------------------- other model calls used by the quest director
        static Json SideSchema(string d) { return O(Json.Obj().Set("label", S(d + "; Murdoc'un seçeceği 2-6 kelimelik eylem")).Set("objective", S("yeni hedef türü", Stage.Ids)).Set("district", S("bölge", City.Names)).Set("count", I("hedef sayısı", 1, 9)).Set("karma", I("karma büyüklüğü", 6, 20)).Set("power", I("bölge elektriğine etki yüzdesi", -20, 20)).Set("gang", I("çete kontrolüne etki yüzdesi", -20, 20)).Set("reply", S("seçimden sonra telsizdekinin tek cümlelik cevabı"))); }
        public static LlmClient.Call AskTwist(LlmClient llm, Quest q, Action<Twist> done)
        {
            var g = q.Giver; string[] sp = new string[NpcDef.All.Length + 2]; for (int i = 0; i < NpcDef.All.Length; i++) sp[i] = NpcDef.All[i].id; sp[sp.Length - 2] = "makara"; sp[sp.Length - 1] = "ceteci"; var b = new StringBuilder("Sektör 01 adlı oyunun görev yönetmenisin. Murdoc bir görevin ortasında; telsizden gelen bir sürpriz görevi değiştirecek.\n\n"); b.Append(World(q.s1.district)).Append("\nGÖREVİ VEREN: ").Append(Persona(g, NpcMemory.Of(g.id))).Append("\nGÖREV: ").Append(q.title).Append(" — ").Append(q.brief).Append("\nŞu anki hedef: ").Append(q.s1.text).Append(q.forced ? "\nMurdoc bu işi tehditle aldı; görevi veren intikam peşinde olabilir." : "").Append("\n\nKARAKTERLER: "); foreach (var n in NpcDef.All) b.Append(n.id).Append(" (").Append(n.name).Append(", ").Append(n.role).Append("), "); b.Append("makara (çete lideri), ceteci.\n\nHEDEF TÜRLERİ:\n"); for (int i = 0; i < Stage.Ids.Length; i++) b.Append("- ").Append(Stage.Ids[i]).Append(": ").Append(Stage.Help[i]).Append('\n'); b.Append("\nKURALLAR: Yalnızca JSON. Türkçe. text en çok 3 kısa cümle, telsiz konuşması gibi, konuşanın ağzından. good kurtarıcı yol, bad yıkıcı ama cazip yol; ikisi de şu anki hedeften FARKLI ve birbirinden farklı hedef türü olsun. Sayılar tutarlı olsun: good genelde elektrik artırır, çeteyi azaltır.");
            var schema = O(Json.Obj().Set("kind", S("sürpriz türü", QuestFactory.Kinds)).Set("speaker", S("telsizde konuşan", sp)).Set("text", S("telsiz konuşması")).Set("good", SideSchema("kurtarıcı seçenek")).Set("bad", SideSchema("yıkıcı seçenek"))); return llm.Chat("twist", new List<LlmClient.Msg> { new LlmClient.Msg("system", b.ToString()), new LlmClient.Msg("user", "Telsiz sürprizini üret. Tür önerisi: " + Util.Pick(QuestFactory.Kinds) + ".") }, schema, c => done(c.failed ? null : QuestFactory.TwistFromJson(q, Json.ParseLoose(c.Text))), 650, -1);
        }
        /// <summary>The player answered the radio in their own words: which way does that lean, and what does the other side say?</summary>
        public static LlmClient.Call AskRadio(LlmClient llm, Quest q, Twist w, string said, Action<bool, string> done)
        {
            var schema = O(Json.Obj().Set("choice", S("seçim", "good", "bad")).Set("reply", S("telsizdekinin tek cümlelik Türkçe cevabı"))); string sys = "Telsiz konuşması. Konuşan: " + w.speaker + ". Söylediği: \"" + w.text + "\"\nSeçenekler:\ngood = " + w.good.label + "\nbad = " + w.bad.label + "\nMurdoc serbest bir cümleyle cevap verdi. Niyetine en yakın seçeneği belirle ve konuşanın ağzından tek cümlelik cevap yaz. Yalnızca JSON."; return llm.Chat("radio", new List<LlmClient.Msg> { new LlmClient.Msg("system", sys), new LlmClient.Msg("user", said) }, schema, c => { var j = c.failed ? null : Json.ParseLoose(c.Text); string ch = j == null ? "" : j["choice"].Str().ToLowerInvariant(); bool good = ch.StartsWith("good") ? true : ch.StartsWith("bad") ? false : Intent.Read(said).Lean(w) >= 0; done(good, j == null ? "" : Util.Clean(j["reply"].Str(), 170)); }, 160, .5f, 12000, 25000);
        }
        public static LlmClient.Call AskEpilogue(LlmClient llm, Quest q, bool ok, Action<string, string> done)
        {
            var g = q.Giver; var m = NpcMemory.Of(g.id); var schema = O(Json.Obj().Set("reply", S("telsizden tek ya da iki cümle, Türkçe")).Set("remember", S("hafızada kalacak tek cümle, üçüncü tekil"))); string sys = Persona(g, m) + "\n" + World(q.s1.district) + "\nMurdoc'un işi: " + q.Summary + "\nSonuç: " + (ok ? "tamamlandı" : "başarısız") + (q.chosen != null ? ". Telsizde şu seçimi yaptı: \"" + q.chosen.label + "\" (" + (q.chosen.good ? "kurtarıcı" : "yıkıcı") + ")" : "") + ".\nTelsizden ona ne dersin? Yalnızca JSON."; return llm.Chat("epilogue", new List<LlmClient.Msg> { new LlmClient.Msg("system", sys), new LlmClient.Msg("user", "Konuş.") }, schema, c => { var j = c.failed ? null : Json.ParseLoose(c.Text); done(j == null ? "" : Util.Clean(j["reply"].Str(), 260), j == null ? "" : Util.Clean(j["remember"].Str(), 130)); }, 220, -1, 30000, 60000);
        }
    }
}
