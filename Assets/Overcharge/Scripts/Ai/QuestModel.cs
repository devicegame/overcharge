using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    public enum Obj { Drain, Restore, Clear, Courier, Deliver, Protect, Grind, Reach, Sabotage, Scan, Elite, Heal }

    /// <summary>One playable objective. Text can come from the model, numbers are always clamped here.</summary>
    public class Stage
    {
        public Obj type; public int district, count = 1; public string text = ""; public float time;
        public static readonly string[] Ids = { "drain", "restore", "clear", "courier", "deliver", "protect", "grind", "reach", "sabotage", "scan", "elite", "heal" };
        static readonly int[] Min = { 2, 1, 4, 1, 1, 1, 3, 1, 2, 2, 1, 2 }, Max = { 4, 3, 9, 1, 1, 3, 6, 1, 4, 4, 1, 4 };
        public static readonly string[] Help = { "trafolardan enerji çekip boşalt", "sönmüş trafolara enerji verip çalıştır", "çete grubunu dağıt", "paketi süre dolmadan yetiştir", "paketi al, çatıdaki alıcıya bırak", "bir trafoyu/kişiyi çete dalgalarından koru", "yüksek gerilim hattında kayarak akım düğümlerini topla", "yüksek bir noktaya tırman", "çetenin kaçak panolarını patlat", "çatılarda telsiz sinyali tara", "çetenin elit adamını (Kablo Gölgesi) alt et", "yaralıları elektrikle iyileştir" };
        public static bool TryType(string s, out Obj t) { t = Obj.Clear; if (string.IsNullOrEmpty(s)) return false; s = s.Trim().ToLowerInvariant(); for (int i = 0; i < Ids.Length; i++) if (s == Ids[i] || s.StartsWith(Ids[i])) { t = (Obj)i; return true; } string[] alt = { "trafo", "onar", "temizle", "kurye", "teslim", "koru", "kay", "tırman", "sabotaj", "tara", "elit", "iyileş" }; for (int i = 0; i < alt.Length; i++) if (s.Contains(alt[i])) { t = (Obj)i; return true; } return false; }
        public static int District(string s, int def) { if (string.IsNullOrEmpty(s)) return def; string a = Intent.Norm(s); for (int i = 0; i < 8; i++) if (a.Contains(Intent.Norm(City.Names[i]))) return i; if (a.Contains("mahalle")) return 3; if (a.Contains("degirmen")) return 7; return def; }
        public static Stage Make(Obj t, int d, int n, string text = null)
        {
            var s = new Stage { type = t, district = Mathf.Clamp(d, 0, 7), count = Mathf.Clamp(n <= 0 ? (Min[(int)t] + Max[(int)t] + 1) / 2 : n, Min[(int)t], Max[(int)t]) }; text = Util.Clean(text, 90); s.text = text.Length > 5 ? text : Default(t, s.district, s.count); return s;
        }
        public static string Default(Obj t, int d, int n)
        {
            string i = City.In[d]; switch (t) { case Obj.Drain: return i + " " + n + " trafonun enerjisini çek"; case Obj.Restore: return i + " " + n + " trafoya yeniden güç ver"; case Obj.Clear: return i + " çete grubunu dağıt"; case Obj.Courier: return "Paketi süre dolmadan " + City.To[d] + " yetiştir"; case Obj.Deliver: return "Paketi al, " + City.In[d] + " çatıdaki alıcıya bırak"; case Obj.Protect: return i + " trafoyu saldırıdan koru"; case Obj.Grind: return i + " hatta kayarak " + n + " akım düğümü topla"; case Obj.Reach: return i + " işaretli tepeye tırman"; case Obj.Sabotage: return i + " " + n + " kaçak panoyu patlat"; case Obj.Scan: return i + " çatılarda " + n + " sinyali tara"; case Obj.Elite: return i + " Kablo Gölgesi'ni alt et"; default: return i + " " + n + " yaralıyı iyileştir"; }
        }
        public string Counter(float done) { if (type == Obj.Protect || count <= 1) return ""; return Mathf.FloorToInt(done) + "/" + count; }
        public Json Save() { return Json.Obj().Set("t", (int)type).Set("d", district).Set("n", count).Set("s", text); } public static Stage Load(Json j) { return Make((Obj)Mathf.Clamp(j["t"].Int(), 0, 11), j["d"].Int(), j["n"].Int(1), j["s"].Str()); }
    }

    /// <summary>One answer to a radio surprise: a new objective plus what it does to karma and to a district.</summary>
    public class Choice { public string label = "", reply = ""; public Stage stage; public float karma, power, gang; public int district; public bool good; public string Effects { get { string s = "Karma " + Sign(karma); if (Mathf.Abs(power) >= .5f) s += "  ·  " + City.Names[district] + " elektrik " + Sign(power) + "%"; if (Mathf.Abs(gang) >= .5f) s += "  ·  çete " + Sign(gang) + "%"; return s; } } static string Sign(float v) { return (v > 0 ? "+" : v < 0 ? "−" : "") + Mathf.RoundToInt(Mathf.Abs(v)); } }
    public class Twist { public string kind = "", speaker = "kivilcim", text = ""; public Choice good, bad; public bool llm; }

    public class Quest
    {
        public string giver, title, brief; public Stage s1; public Twist twist; public Choice chosen; public int phase; public float bonus; public bool forced, llm; public string terms = ""; public float startT; public bool story;
        public NpcDef Giver { get { return NpcDef.Get(giver); } } public Stage Now { get { return phase == 0 || chosen == null ? s1 : chosen.stage; } } public int Xp { get { return Mathf.RoundToInt((110 + s1.count * 8 + Stats.level * 9) * (1 + bonus)); } }
        public string Summary { get { return title + " — " + brief; } }
    }

    /// <summary>Turns model output into safe quests, and writes complete quests on its own when no model is running.</summary>
    public static class QuestFactory
    {
        static readonly System.Random R = new System.Random(); static string Pick(params string[] s) { return s[R.Next(s.Length)]; } static T Any<T>(IList<T> l) { return l[R.Next(l.Count)]; } public static readonly List<string> Recent = new List<string>();
        public static readonly string[] Kinds = { "ihanet", "pusu", "ikilem", "zaman", "karartma", "karsi_teklif", "sivil" };
        // ------------------------------------------------------------ from the model
        public static Quest FromJson(NpcDef n, Json o)
        {
            if (o == null || o.Kind != Json.K.Obj) return null; Obj t; if (!Stage.TryType(o["objective"].Str(o["type"].Str()), out t)) return null; string title = Util.Clean(o["title"].Str(), 44), brief = Util.Clean(o["brief"].Str(o["description"].Str()), 260); if (title.Length < 3) title = Title(t, n.district); if (brief.Length < 12) brief = Reason(n) + " " + Ask(t, Stage.District(o["district"].Str(), n.district), 0);
            int d = Stage.District(o["district"].Str(), n.district); var q = new Quest { giver = n.id, title = title, brief = brief, llm = true, s1 = Stage.Make(t, d, o["count"].Int(0)) }; q.bonus = Mathf.Clamp(o["bonus"].Num() / 100f, 0, .6f); q.terms = Util.Clean(o["terms"].Str(), 110); return q;
        }
        public static Twist TwistFromJson(Quest q, Json o)
        {
            if (o == null || o["text"].Str().Length < 12) return null; var w = new Twist { llm = true, kind = o["kind"].Str("ikilem"), text = Util.Clean(o["text"].Str(), 300), speaker = Speaker(o["speaker"].Str(), q) }; w.good = Side(q, o["good"], true); w.bad = Side(q, o["bad"], false); return w.good == null || w.bad == null ? null : w;
        }
        static string Speaker(string s, Quest q) { s = (s ?? "").Trim().ToLowerInvariant(); if (NpcDef.Get(s) != null || s == "makara") return s; if (s == "ceteci" || s == "çeteci" || s == "thug") return "thug"; string a = Intent.Norm(s); foreach (var n in NpcDef.All) if (a.Contains(n.id) || Intent.Norm(n.name).Contains(a) && a.Length > 2) return n.id; if (a.Contains("makara")) return "makara"; return a.Contains("cete") ? "thug" : "kivilcim"; }
        static Choice Side(Quest q, Json o, bool good)
        {
            Obj t; string label = Util.Clean(o["label"].Str(), 70); if (label.Length < 3 || !Stage.TryType(o["objective"].Str(o["type"].Str()), out t)) return null; int d = Stage.District(o["district"].Str(), q.s1.district); var c = new Choice { good = good, label = label, reply = Util.Clean(o["reply"].Str(), 160), stage = Stage.Make(t, d, o["count"].Int(0), o["goal"].Str()), district = d }; float p = o["power"].Num(), g = o["gang"].Num(), k = Mathf.Abs(o["karma"].Num(good ? 12 : 14)); c.power = Mathf.Clamp(p, -20, 20); c.gang = Mathf.Clamp(g, -20, 20); c.karma = (good ? 1 : -1) * Mathf.Clamp(k, 6, 20); if (Mathf.Abs(c.power) + Mathf.Abs(c.gang) < 3) Default(c); return c;
        }
        static void Default(Choice c) { if (c.good) { c.power = R.Next(4, 11); c.gang = -R.Next(8, 17); } else { c.power = -R.Next(6, 15); c.gang = c.stage.type == Obj.Clear || c.stage.type == Obj.Elite ? -R.Next(4, 12) : R.Next(4, 13); } }

        // ------------------------------------------------------------ written offline
        static string Title(Obj t, int d)
        {
            string[][] T = { new[] { "Fişi Çek", "Aç Trafo", "Kaçak Hat", "Son Damla Volt" }, new[] { "Işık Borcu", "Kalp Masajı", "Sigorta", "Karanlıkta Bir Düğme" }, new[] { "Sokak Temizliği", "Lastik Eldivenler", "Köşe Başı", "Haraç Günü" }, new[] { "Sıcak Paket", "Saate Karşı", "Soğuk Zincir" }, new[] { "Çatıdaki Alıcı", "Elden Teslim", "Mühürlü Zarf" }, new[] { "Son Direk", "Nöbet", "Kıpırdama" }, new[] { "Tel Cambazı", "Akım Avı", "Yetmiş İki Bin Volt" }, new[] { "Tepeden Bakmak", "En Yüksek Anten", "Rüzgâr Hattı" }, new[] { "Kısa Devre", "Pano Avı", "Kablo Makası" }, new[] { "Parazit", "Kayıp Frekans", "Hayalet Sinyal" }, new[] { "Kablo Gölgesi", "Yalıtımsız", "Çatıdaki Adam" }, new[] { "Nabız", "Kalk Ayağa", "Sessiz Koğuş" } }; return Any(T[(int)t]);
        }
        static readonly Dictionary<string, string[]> Why = new Dictionary<string, string[]> {
            {"derya",new[]{"Üç teknem elektriksiz iskelede çürüyor.","Dün gece tayfamdan ikisini dövdüler, evlat.","Buzhane durdu, balık kokmadan bir şey yapmalı.","Çete iskeleden geçiş parası istiyor; ben denizden geçiyorum, parasız."}},
            {"zeki",new[]{"Kırk sene o şebekeye baktım, böyle rezillik görmedim.","Halka bozuldu evladım, akım kendi yolunu arıyor.","Yerine takılan kablo kablo değil, çamaşır ipi!","Bir trafo ağlarsa duyarım ben. Şimdi üçü birden ağlıyor."}},
            {"selin",new[]{"Jeneratörüm bu gece bitecek.","İki hastam cihaza bağlı ve ben saat sayıyorum.","Yaralı sayısı artıyor, kimse kayıt tutmuyor.","Sana güvenmiyorum ama başka seçeneğim de yok."}},
            {"tahsin",new[]{"Resmî olarak bu konuşma hiç olmadı.","Üç ekip istedim, bir bekçi yolladılar.","Mahkeme kararı bekleyemem, insanlar bekleyemez.","Bak kardeşim, senin yapacağını ben yapamam; üniformam var."}},
            {"hatice",new[]{"Kuzum, pazarda ağızlar torba değil ki büzesin; duydum.","Dört tezgâh kapandı bu hafta, sıradaki benim.","Haraç defterinde adım var artık.","Balıkçının oğlu üç gündür eve gelmedi."}},
            {"kivilcim",new[]{"Dostum, frekanslarda biri senin adını satıyor.","Bir log dosyası buldum ve kimse bulmamı istemiyordu.","Rıfat'ın hatlarından birine sızdım, on dakikam var.","Şehir konuşuyor, ben kayda alıyorum. Bir kısım eksik."}},
            {"rifat",new[]{"Şirketimiz bu olaydan büyük zarar gördü, Murdoc Bey.","Bazı kayıtların yanlış ellere geçmesini istemeyiz.","Size cömert davranacağım; karşılığında sessizlik isterim.","Düzen dediğiniz şey, faturayı kimin ödediğidir."}},
            {"cemo",new[]{"Abi beni arıyorlar, kapıyı tekmelediler dün.","Eski ekipten bir çocuk var, on yedi yaşında, çıkmak istiyor.","Makara depoyu taşıyor, yerini biliyorum.","Yemin ederim bu sefer doğru söylüyorum abi."}} };
        static string Reason(NpcDef n) { return Any(Why[n.id]); }
        static string Ask(Obj t, int d, int n)
        {
            string i = City.In[d], a = City.To[d]; switch (t)
            {
                case Obj.Drain: return Pick(i + " kaçak hatta bağlı trafolar var. Onları boşalt, çete fişsiz kalsın.", i + " şu trafoları kurut; akım kesilince kim koşarsa çeteci odur."); case Obj.Restore: return Pick(i + " trafolar ölü. Avucundaki yükü onlara ver, sokak nefes alsın.", i + " karanlığa bir son ver; kendi enerjinden vereceksin, biliyorum.");
                case Obj.Clear: return Pick(i + " köşeyi tutan bir ekip var. Dağıt onları.", i + " kablocular tezgâh açmış. Kapat tezgâhı."); case Obj.Courier: return Pick("Şu paketi " + a + " götür. Süre az, sokaklar kalabalık; çatıdan git.", "Paket soğuk kalmalı. " + a + " yetiştir, dakikalar önemli.");
                case Obj.Deliver: return Pick("Bir paket var; " + i + " çatıda bir adam bekliyor. Kimseye görünme.", "Zarfı al, " + i + " çatıya bırak. Açma, sorma."); case Obj.Protect: return Pick(i + " ana trafoyu söküp götürecekler. Gelene kadar başında dur.", i + " o trafo düşerse mahalle biter. Koru.");
                case Obj.Grind: return Pick(i + " yüksek gerilim hattında akım düğümleri birikmiş. Hattın üstünde kay, topla.", "Hat " + i + " tıkanmış. Senden başka kimse o telin üstünde yürüyemez."); case Obj.Reach: return Pick(i + " en yüksek noktaya çık, bana ne gördüğünü söyle.", i + " tepeye bir göz lazım. Tırmanmayı biliyorsun.");
                case Obj.Sabotage: return Pick(i + " çetenin kaçak panoları var. Patlat, hepsini.", i + " şu panolar şehri emiyor. Sen de onları em, sonra yak."); case Obj.Scan: return Pick(i + " çatılarda garip bir sinyal var. Yaklaş, kulaklığını aç, dinle.", "Çetenin telsizi " + i + " üç noktadan yayın yapıyor. Bul onları.");
                case Obj.Elite: return Pick(i + " bir Kablo Gölgesi geziyor. Çatıdan çatıya atlıyor, senin gibi. Durdur.", "Makara'nın en iyi adamı " + i + ". O düşerse kalanlar dağılır."); default: return Pick(i + " yerde yatanlar var. Ellerin yakabildiği kadar iyileştirir de.", i + " yaralılar var, ambulans yok. Sen varsın.");
            }
        }
        /// <summary>Picks something the city actually needs right now for this character.</summary>
        public static Quest Offline(NpcDef n, int wantDistrict = -1)
        {
            var s = DistrictSim.I; Obj t = Obj.Clear; for (int k = 0; k < 8; k++) { Stage.TryType(Any(n.quests), out t); if (Recent.Count == 0 || Recent[Recent.Count - 1] != Stage.Ids[(int)t]) break; } int d = wantDistrict >= 0 ? wantDistrict : R.NextDouble() < .45 ? n.district : t == Obj.Clear || t == Obj.Elite || t == Obj.Sabotage ? s.WorstGang(R.Next(8)) : t == Obj.Restore ? s.Darkest(R.Next(8)) : R.Next(8); if (t == Obj.Courier && d == n.district) d = (d + 1 + R.Next(6)) % 8;
            var q = new Quest { giver = n.id, title = Title(t, d), brief = Reason(n) + " " + Ask(t, d, 0), s1 = Stage.Make(t, d, 0) }; return q;
        }
        static Choice C(bool good, string label, Obj t, int d, int n, string reply) { var c = new Choice { good = good, label = label, stage = Stage.Make(t, d, n), district = d, reply = reply, karma = good ? R.Next(9, 16) : -R.Next(9, 17) }; Default(c); return c; }
        public static Twist OfflineTwist(Quest q)
        {
            int d = q.s1.district, e = DistrictSim.I.WorstGang(d); var g = q.Giver; string i = City.In[d], nm = g.name; var l = new List<Twist>(); void A(string kind, string sp, string text, Choice a, Choice b) { l.Add(new Twist { kind = kind, speaker = sp, text = text, good = a, bad = b }); }
            A("ihanet", "kivilcim", "Murdoc, " + nm + " sana her şeyi anlatmamış. Bu iş çetenin eski deposunun üstünü örtmek için. Depoda insanlar var, içeride kilitli.", C(true, "İnsanları kurtar", Obj.Heal, d, 3, "Tamam. Kapıyı açıyorum, sen onlara ulaş."), C(false, "Depoyu havaya uçur", Obj.Sabotage, d, 3, "Bunu yaptığına inanamıyorum. Yayını kesiyorum."));
            A("pusu", "thug", "Elektrikçi! Tuzağa yürüdün. " + City.Names[d] + " bizim. Çık dışarı, yoksa sokaktakileri tek tek indiririz.", C(true, "Sivilleri koru", Obj.Protect, d, 2, "Kahraman mı oldun şimdi? Gel bakalım."), C(false, "Hepsini kızart", Obj.Clear, d, 8, "Deli bu! Dağılın!"));
            A("karsi_teklif", "rifat", "Murdoc Bey, " + nm + " size ne verdiyse iki katını veririm. Küçük bir ricam var: o hatta akım kalmasın. Kimse de sormasın.", C(true, "Teklifi reddet, hattı besle", Obj.Restore, d, 2, "Yazık. Pahalı bir vicdanınız var."), C(false, "Parayı al, hattı kurut", Obj.Drain, d, 3, "Akıllı bir karar. Muhasebe sizi arar."));
            A("zaman", "selin", "Murdoc, beni dinle. " + i + " kliniğin yedek hattı düştü. Dört dakikam var, belki beş. Yaptığın işi bırakabilir misin?", C(true, "Kana koş: ilacı yetiştir", Obj.Courier, 3, 1, "Teşekkür ederim. Koş."), C(false, "İşime devam ediyorum", Obj.Clear, d, 6, "Bunu not ediyorum. Tarih ve saatiyle."));
            A("karartma", "kivilcim", "Hat ters döndü! " + City.Names[d] + " şebekesi yüklendi, iki dakikaya ya söner ya patlar. Yükü sen alabilirsin… ya da şehre geri basabilirsin.", C(true, "Yükü şebekeye dağıt", Obj.Restore, d, 2, "Işıklar titriyor… tuttu, tuttu!"), C(false, "Bütün yükü kendime çek", Obj.Drain, d, 4, "Her yer karardı. Mutlu musun?"));
            A("sivil", "hatice", "Kuzum, telsizi çocuklardan aldım. " + i + " kahvenin önünde vurulanlar var, çete hâlâ orada. Kimse yaklaşamıyor.", C(true, "Yaralılara git", Obj.Heal, d, 3, "Allah senden razı olsun."), C(false, "Önce intikam", Obj.Elite, d, 1, "Ah kuzum… kan kanla yıkanmaz ki."));
            A("ihanet", "cemo", "Abi… affet. Yerini çeteye ben söyledim. Kardeşimi tutuyorlardı. Kablo Gölgesi sana doğru geliyor.", C(true, "Kardeşini kurtar", Obj.Elite, d, 1, "Abi sen adamsın. Hakkını ödeyemem."), C(false, "Cemo'nun saklandığı yeri yak", Obj.Sabotage, e, 2, "Abi yapma! Murdoc abi!"));
            A("karsi_teklif", "makara", "Elektrikçi. İyi çalışıyorsun. Yanlış taraf için. " + City.Names[e] + " trafolarını boşalt, " + City.Names[d] + " senin olsun. Söz.", C(true, "Makara'nın hatlarını kes", Obj.Sabotage, e, 3, "O zaman kemiklerine kadar yalıtacağım seni."), C(false, "Anlaşmayı kabul et", Obj.Drain, e, 3, "Bak, konuşunca anlaşıyoruz."));
            A("ikilem", "zeki", "Evladım dur! O işin altından ana bara geçiyor. Devam edersen " + City.Names[e] + " söner. Ama bırakırsan çete burayı alır.", C(true, "Barayı onar, sokakları sonra al", Obj.Grind, d, 4, "Hah, işte usta lafı dinleyen adam."), C(false, "Bara umurumda değil", Obj.Clear, d, 7, "Ben sana güç değil akıl vereydim keşke."));
            A("ikilem", "tahsin", "Komiser Tahsin. Çetenin kuryesini canlı istiyorum, elinde liste var. Rıfat'ın adı da o listede. Sen karar ver kardeşim.", C(true, "Listeyi Tahsin'e götür", Obj.Courier, 2, 1, "Bu dosya ya beni müdür yapar ya mevta."), C(false, "Listeyi Rıfat'a sat", Obj.Deliver, 4, 1, "Demek öyle. Bunu unutmam."));
            A("pusu", "derya", "Evlat, denizden görüyorum: üç kamyonet " + City.To[d] + " giriyor. Ağır silahlı. Ya önlerini kes ya çatıdan izle, nereye gittiklerini öğrenelim.", C(true, "Çatıdan izle, kaynağı bul", Obj.Scan, d, 3, "Sabır, evlat. Büyük balık derinde."), C(false, "Kamyonetleri yolda yak", Obj.Clear, d, 9, "Duman buradan görünüyor. Hay aksi."));
            A("zaman", "kivilcim", "Yayını çözdüm! Makara " + City.In[e] + " canlı yayına çıkacak. Anten tepede. Ya sinyali bana aç, ya anteni yakıp şehri sağır bırak.", C(true, "Anteni Kıvılcım'a aç", Obj.Reach, e, 1, "Yayındayız! Bütün şehir dinliyor!"), C(false, "Anteni yak", Obj.Sabotage, e, 3, "Şimdi kimse kimseyi duymuyor. Bravo."));
            var w = Any(l); for (int k = 0; k < 10 && (Recent.Contains(w.text.Substring(0, 24)) || w.speaker == q.giver && w.kind == "ihanet" || w.speaker == q.giver && w.text.Contains(nm)); k++) w = Any(l); Remember(w.text.Substring(0, 24)); return w;
        }
        public static void Remember(string s) { Recent.Add(s); while (Recent.Count > 6) Recent.RemoveAt(0); }
    }
}
