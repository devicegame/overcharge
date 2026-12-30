using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    /// <summary>Who the talking characters are. The same card feeds the language model and the offline writer.</summary>
    public class NpcDef
    {
        public string id, model, name, role, place, persona, wants, secret, speech; public int district; public string idle, voice; public Vector3 pos; public float yaw; public string[] likes, quests; public Color col;
        public static readonly NpcDef[] All = {
            new NpcDef{id="derya",model="derya",name="Derya Kaptan",role="balıkçı kooperatifinin başı, tekne kaptanı",place="Kordon iskelesi",district=2,idle="f_idle",persona="Sert, alaycı, lafını esirgemez ama sözünün eri. Denizi insanlardan çok sever.",wants="İskelelerin elektriğinin geri gelmesi, çetenin limandan çekilmesi, tayfasının güvende olması.",secret="Kardeşi Kablo Çetesi için dalgıçlık yapıyor.",speech="Kısa cümleler, denizci deyimleri, 'evlat' der.",quests=new[]{"courier","clear","deliver","protect"},col=Util.Hex("4FA3C7")},
            new NpcDef{id="zeki",model="zeki",name="Zeki Usta",role="emekli trafo teknisyeni, tamirci",place="Çarşı",district=5,idle="idle",persona="Huysuz, sabırsız, işini kutsal sayan bir usta. Murdoc'un gücünden hem korkar hem hayran.",wants="Şebekenin düzgün onarılması, kaçak hatların sökülmesi.",secret="Patlama gecesi santralde vardiyadaydı ve uyarıyı görmezden geldi.",speech="Teknik terimler, 'evladım', söylenerek konuşur.",quests=new[]{"restore","drain","scan","grind"},col=Util.Hex("D9A441")},
            new NpcDef{id="selin",model="selin",name="Dr. Selin Aras",role="mahalle kliniğinin doktoru",place="Beyaz Mahalle",district=3,idle="f_listen",persona="Soğukkanlı, yorgun, idealist. Güce güvenmez, sonuçlara güvenir.",wants="Kliniğe kesintisiz elektrik, yaralıların taşınması, ilaç.",secret="Murdoc'un kan örneğini gizlice inceliyor; gücün onu öldürebileceğini biliyor.",speech="Net ve ölçülü, sorular sorar.",quests=new[]{"heal","deliver","restore","protect"},col=Util.Hex("7BE3A1")},
            new NpcDef{id="tahsin",model="tahsin",name="Komiser Tahsin",role="polis komiseri",place="Saat Kulesi meydanı",district=2,idle="idle_look",persona="Yorgun, şüpheci, kitabına uygun gitmek ister ama çaresiz kalınca kuralları esnetir.",wants="Çetenin dağıtılması, sokak huzuru, Murdoc'un kontrol altında olması.",secret="Amirleri Rıfat Bey'den para alıyor; o da biliyor ve susuyor.",speech="Resmî, kuru mizah, 'bak kardeşim'.",quests=new[]{"clear","elite","scan","protect"},col=Util.Hex("8FA6C9")},
            new NpcDef{id="hatice",model="hatice",name="Hatice Abla",role="balık pazarında tezgâh sahibi, mahallenin kulağı",place="Balık Pazarı, Liman",district=1,idle="f_talk1",persona="Sıcak, dedikoducu, kurnaz. Herkesi tanır, kimseye borçlu kalmaz.",wants="Pazarın haraçtan kurtulması, buzhaneye elektrik.",secret="Çeteye bilgi satıyordu, artık pişman.",speech="Samimi, 'kuzum', 'canım', atasözleri.",quests=new[]{"deliver","clear","heal","courier"},col=Util.Hex("E88A6A")},
            new NpcDef{id="kivilcim",model="kivilcim",name="Kıvılcım",role="korsan radyocu, hacker",place="Kale",district=6,idle="f_idle",persona="Hızlı, küstah, komplo teorisi sever; yalnız ve sadık.",wants="Rıfat Bey'in suçlarını yayınlamak, baz istasyonlarını ele geçirmek.",secret="Rıfat Bey'in kızı.",speech="Genç argosu, hızlı, 'dostum'.",quests=new[]{"scan","grind","sabotage","reach"},col=Util.Hex("B98BE8")},
            new NpcDef{id="rifat",model="rifat",name="Rıfat Bey",role="Ege Elektrik'in bölge müdürü",place="Santral kapısı",district=4,idle="idle",persona="Kibar, kibirli, her şeyin fiyatını bilir. Tehdit edildiğinde gülümser.",wants="Patlamanın üstünün örtülmesi, şirketin hatlarının korunması.",secret="Santral deneyini onaylayan imza onun.",speech="Resmî 'siz' dili, ince tehditler.",quests=new[]{"sabotage","courier","drain","elite"},col=Util.Hex("C9B37A")},
            new NpcDef{id="cemo",model="cemo",name="Cemo",role="Kablo Çetesi'nden kaçan eski tetikçi",place="Değirmenler",district=7,idle="idle_nervous",persona="Gergin, espriyle korkusunu saklar, iyi biri olmak istiyor ama beceremiyor.",wants="Çeteden korunmak, eski arkadaşlarını da kurtarmak.",secret="Makara'nın öz kardeşi.",speech="Sokak ağzı, 'abi', yarım cümleler.",quests=new[]{"clear","sabotage","elite","courier"},col=Util.Hex("C75B4A")} };
        public static NpcDef Get(string id) { foreach (var d in All) if (d.id == id) return d; return null; }
        public static void Place()
        {
            var L = City.landmarks; float q = City.Quay; void P(string id, Vector3 p, float y) { var d = Get(id); d.pos = p; d.yaw = y; } P("derya", new Vector3(3.4f, q + .05f, 43.5f), 60); P("zeki", At("bazaar", 0, 2.6f), 160); P("selin", At("square", -3.4f, -4.4f), 200); P("tahsin", At("clock", -6.6f, 4), 230); P("hatice", At("market", 0, -1.6f), 200); P("kivilcim", City.plazas.Find(x => x.tag == "castle").pos + new Vector3(2, 0, -2), 220); P("rifat", At("yard", 0, -17.6f), 180); P("cemo", At("mill", 1, 2), 240);
        }
        static Vector3 At(string k, float dx, float dz) { Vector3 v; if (!City.landmarks.TryGetValue(k, out v)) v = City.Center(2); return v + new Vector3(dx, 0, dz); }
    }

    public class Npc : Actor
    {
        public readonly NpcDef def; float gT = 3, greetT; public bool talking; public string mood = "listen"; public Npc(NpcDef d) { def = d; side = Side.Civ; label = d.name; Make(d.model, City.Ground(d.pos + Vector3.up), d.yaw); d.pos = t.position; hp = maxHp = 9999; rig.Play(d.idle, 0); radius = .4f; }
        public override void Damage(float d, Vector3 dir, float knock, Hurt k, Actor src) { rig.Hit(dir, 1); if (src != null && src.side == global::Overcharge.Side.Player && k != Hurt.Slam) { var m = NpcMemory.Of(def.id); if (Time.time - lastHit > 3) { lastHit = Time.time; m.Trust(-6); m.Fear(10); m.Remember("Murdoc bana saldırdı."); Karma.Add(-2, def.name + " seni gördü"); } } } float lastHit = -9;
        public override void Tick(float dt)
        {
            float dist = Vector3.Distance(t.position, Game.P.t.position); rig.far = dist > 40; if (dist > 90) { if (rig.smr.enabled) rig.Visible(false); return; } if (!rig.smr.enabled) rig.Visible(true); rig.feet = dist < 12; Vector3 to = Game.P.t.position - t.position; if (talking) { Turn(to, 140, dt); rig.look = Game.P.Head; } else { rig.look = dist < 9 ? (Vector3?)Game.P.Head : null; float dy = Mathf.DeltaAngle(yaw, def.yaw); if (dist > 6 && Mathf.Abs(dy) > 4) { yaw += Mathf.Sign(dy) * 60 * dt; t.rotation = Quaternion.Euler(0, yaw, 0); } gT -= dt; if (gT < 0) { gT = Util.Rand(7, 16); rig.Act(rig.female ? "f_listen" : Util.Rand(0, 1) < .5f ? "think" : "idle_look", .4f); } greetT -= dt; if (dist < 5.5f && greetT < 0 && Game.Control && Sfx.I != null && !Sfx.Talking && !Game.P.InCombat && Mathf.Abs(to.y) < 3) { greetT = 90; string v = "gr_" + def.id + Util.RandI(1, 3); Sfx.Say(v); speak = 3; Game.I.Hud.Sub(def.name, VoiceText.Get(v), 3.2f); } }
            speak -= dt; rig.talk = speak > 0 || talking && talkLvl > 0 ? Mathf.Max(talkLvl, speak > 0 ? Sfx.voiceLevel : 0) : 0; rig.Tick(dt);
        }
        public float speak = -1, talkLvl;
        public void Gesture(string tone) { bool f = rig.female; string c; switch (tone) { case "ofkeli": case "öfkeli": c = f ? "f_talk_excited" : "talk_excited"; break; case "korkmus": case "korkmuş": c = f ? "f_talk2" : "talk_nervous"; break; case "uzgun": case "üzgün": c = f ? "f_talk2" : "talk_sad"; break; case "minnettar": c = f ? "f_talk1" : "nod"; break; case "alayci": case "alaycı": c = f ? "f_talk_excited" : "shrug"; break; default: c = f ? (Util.Rand(0, 1) < .5f ? "f_talk1" : "f_talk2") : (Util.Rand(0, 1) < .5f ? "talk1" : "talk2"); break; } rig.Act(c, .3f); }
    }

    /// <summary>Subtitles for the recorded voice lines (Resources/Data/voice_lines).</summary>
    public static class VoiceText
    {
        static Dictionary<string, string[]> d; static void Init() { d = new Dictionary<string, string[]>(); foreach (var l in Res.Text("Data/voice_lines").Split('\n')) { var p = l.Trim().Split('|'); if (p.Length >= 3) d[p[0]] = new[] { p[1], p[2] }; } }
        public static string Get(string id) { if (d == null) Init(); string[] s; return d.TryGetValue(id, out s) ? s[1] : ""; } public static string Who(string id) { if (d == null) Init(); string[] s; return d.TryGetValue(id, out s) ? s[0] : ""; }
        public static string Name(string sp) { switch (sp) { case "murdoc": return "Murdoc"; case "makara": return "Makara"; case "elite": case "thug": case "welder": return "Çeteci"; } var n = NpcDef.Get(sp); return n != null ? n.name : sp; }
    }
}
