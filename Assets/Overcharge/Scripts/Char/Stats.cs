using System;
using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    public class SkillDef { public string id, name, desc, icon; public int col, row, cost; public int karma; }
    /// <summary>Levels, skill points and everything a skill changes.</summary>
    public static class Stats
    {
        public static int level = 1, points; public static float xp; public static readonly HashSet<string> have = new HashSet<string>(); public static Action<int> LevelUp; public static Action<float, string> Gained; public static int kills, saved, drained, restored, quests;
        public static readonly SkillDef[] Defs = {
            new SkillDef{id="glide",name="Statik Süzülüş",desc="Süzülürken çok daha yavaş alçalır, daha hızlı ilerlersin.",col=0,row=0,cost=1}, new SkillDef{id="climb",name="Duvar Akımı",desc="Tırmanış hızı %60 artar.",col=0,row=1,cost=1}, new SkillDef{id="grind",name="Hat Ustası",desc="Yüksek gerilim hattında daha hızlı kayar, iki kat enerji toplarsın.",col=0,row=2,cost=2}, new SkillDef{id="dash",name="Şimşek Atılım",desc="Yuvarlanma şimşeğe dönüşür: daha uzağa gider, havada da çalışır.",col=0,row=3,cost=3},
            new SkillDef{id="bolt",name="Keskin Akım",desc="Şimşek hasarı %35 artar.",col=1,row=0,cost=1}, new SkillDef{id="chain",name="Zincir",desc="Şimşek yakındaki iki düşmana daha sıçrar.",col=1,row=1,cost=2}, new SkillDef{id="blast",name="Kırılma Dalgası",desc="Şok dalgası daha geniş ve çok daha sert iter.",col=1,row=2,cost=2}, new SkillDef{id="storm",name="Gök Gürültüsü",desc="X: hedef bölgeye art arda yıldırım düşür (60 enerji).",col=1,row=3,cost=3},
            new SkillDef{id="cell",name="Derin Depo",desc="En fazla enerji 100'den 140'a çıkar.",col=2,row=0,cost=1}, new SkillDef{id="drain",name="Hızlı Çekim",desc="Trafolardan %70 daha hızlı enerji çekersin.",col=2,row=1,cost=1}, new SkillDef{id="skin",name="Yalıtkan Deri",desc="Aldığın hasar %25 azalır.",col=2,row=2,cost=2}, new SkillDef{id="over",name="Uzun Yük",desc="Aşırı Yük 12 yerine 18 saniye sürer.",col=2,row=3,cost=3},
            new SkillDef{id="good",name="Can Suyu",desc="Yalnızca kurtarıcı yolunda: iyileştirme çevredeki herkesi ve seni kapsar.",col=3,row=0,cost=2,karma=1}, new SkillDef{id="bad",name="Kan Akımı",desc="Yalnızca yıkıcı yolunda: alt ettiğin her düşman can ve enerji verir.",col=3,row=1,cost=2,karma=-1} };
        public static bool Has(string s) { return have.Contains(s); }
        public static float Need(int l) { return Mathf.Round(110 * Mathf.Pow(l, 1.22f)); }
        public static void Xp(float v, string why) { xp += v; if (Gained != null) Gained(v, why); while (xp >= Need(level)) { xp -= Need(level); level++; points += level % 3 == 0 ? 2 : 1; if (LevelUp != null) LevelUp(level); } }
        public static string Block(SkillDef d) { if (Has(d.id)) return "Açık"; if (d.karma > 0 && Karma.V < 40) return "Karma +40 gerekir"; if (d.karma < 0 && Karma.V > -40) return "Karma -40 gerekir"; if (d.col < 3 && d.row > 0) foreach (var e in Defs) if (e.col == d.col && e.row == d.row - 1 && !Has(e.id)) return "Önce: " + e.name; if (points < d.cost) return d.cost + " puan gerekir"; return null; }
        public static bool Buy(SkillDef d) { if (Block(d) != null) return false; points -= d.cost; have.Add(d.id); return true; }
        public static float MaxHp { get { return 100 + (level - 1) * 7; } } public static float MaxEnergy { get { return Has("cell") ? 140 : 100; } } public static float Dmg { get { return 1 + (level - 1) * .06f; } }
        public static void Reset() { level = 1; points = 0; xp = 0; have.Clear(); kills = saved = drained = restored = quests = 0; }
        public static Json Save() { var s = Json.Arr(); foreach (var h in have) s.Add(h); return Json.Obj().Set("l", level).Set("p", points).Set("x", xp).Set("s", s).Set("k", kills).Set("sv", saved).Set("d", drained).Set("r", restored).Set("q", quests); }
        public static void Load(Json j) { Reset(); level = Mathf.Max(1, j["l"].Int(1)); points = j["p"].Int(); xp = j["x"].Num(); for (int i = 0; i < j["s"].Count; i++) have.Add(j["s"][i].Str()); kills = j["k"].Int(); saved = j["sv"].Int(); drained = j["d"].Int(); restored = j["r"].Int(); quests = j["q"].Int(); }
    }
}
