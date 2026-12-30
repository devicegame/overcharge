using System;
using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    /// <summary>Keeps the streets alive around the player: pedestrians, gang camps, patrols, the injured and the named characters.</summary>
    public class Population
    {
        public readonly List<Npc> npcs = new List<Npc>(); public readonly List<Citizen> civs = new List<Citizen>(); public readonly List<Enemy> foes = new List<Enemy>(); readonly Dictionary<Spot, float> campT = new Dictionary<Spot, float>(); readonly Dictionary<Spot, List<Enemy>> campLive = new Dictionary<Spot, List<Enemy>>(); float civT, patT = 20, injT = 14; public int civMax = 20; public bool on = true; public bool ambientFoes = true; public Action<Spot> CampCleared; readonly System.Random r = new System.Random(); int nextM, nextF;
        public Npc Get(string id) { foreach (var n in npcs) if (n.def.id == id) return n; return null; }
        public void SpawnNpcs() { NpcDef.Place(); foreach (var d in NpcDef.All) npcs.Add(new Npc(d)); }
        string Model() { bool f = Util.Rand(0, 1) < .5f; return f ? "cit_f" + (1 + nextF++ % 4) : "cit_m" + (1 + nextM++ % 4); }
        public Citizen AddCitizen(Vector3 p, float yaw) { var c = new Citizen(Model(), City.Ground(p), yaw); civs.Add(c); return c; }
        public Enemy AddEnemy(Foe f, Vector3 p, float yaw, bool quest = false) { var e = new Enemy(f, City.Ground(p + Vector3.up * .5f), yaw); e.quest = quest; foes.Add(e); return e; }
        /// <summary>Drops a gang around a point; the mix follows how strong the gang is in the district.</summary>
        public List<Enemy> Gang(Vector3 c, int n, float power, bool quest, float spread = 7)
        {
            var l = new List<Enemy>(); for (int i = 0; i < n; i++) { float a = i * 2.4f + Util.Rand(-.3f, .3f), d = spread * Mathf.Sqrt((i + .6f) / n); Vector3 p = c + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); p = Free(p, c); float k = Util.Rand(0, 1); Foe f = i == 0 && n >= 4 && power > .45f ? Foe.Welder : i == 1 && power > .72f && Stats.level >= 4 ? Foe.Elite : k < .56f ? Foe.Thug : Foe.Rifle; var e = AddEnemy(f, p, Util.Rand(0, 360), quest); e.guard = p; l.Add(e); } return l;
        }
        /// <summary>Shrinks an offset towards its centre until nothing solid is in the way.</summary>
        public static Vector3 Free(Vector3 p, Vector3 c) { for (int k = 0; k < 6; k++) { Vector3 g = City.Ground(p + Vector3.up); if (Mathf.Abs(g.y - c.y) < 1.6f && !Physics.CheckCapsule(g + Vector3.up * .55f, g + Vector3.up * 1.6f, .3f, Layers.World)) return g; p = Vector3.Lerp(p, c, .3f); } return City.Ground(c + Vector3.up); }
        public void ClearAll() { foreach (var a in new List<Actor>(Actor.All)) if (!(a is Player) && !(a is Npc)) a.Remove(); civs.Clear(); foes.Clear(); campLive.Clear(); campT.Clear(); Projectiles.Clear(); Orbs.Clear(); Enemy.Tokens = 0; }
        public void ClearFoes() { foreach (var e in foes) if (!e.gone) e.Remove(); foes.Clear(); campLive.Clear(); Enemy.Tokens = 0; Projectiles.Clear(); }
        public void OnEnemyDown(Enemy e)
        {
            foreach (var kv in campLive) if (kv.Value.Contains(e)) { foreach (var x in kv.Value) if (!x.dead && x != e && x.hp > 0) return; var s = kv.Key; campLive.Remove(s); campT[s] = 260; DistrictSim.I.Gang(s.district, -.12f); DistrictSim.I.Morale(s.district, .08f); Karma.Add(4, City.In[s.district] + " bir çete kampı dağıtıldı"); Stats.Xp(60, "Kamp temizlendi"); if (CampCleared != null) CampCleared(s); break; } if (!e.quest) DistrictSim.I.Gang(City.DistrictAt(e.t.position), -.006f, false);
        }
        public bool FoesNear(Vector3 p, float d) { foreach (var e in foes) if (!e.dead && e.alert && Vector3.Distance(e.t.position, p) < d) return true; return false; }
        public void Tick(float dt)
        {
            civs.RemoveAll(c => c.gone); foes.RemoveAll(c => c.gone); if (!on) return; Vector3 pp = Game.P.t.position; int d = City.DistrictAt(pp); var s = DistrictSim.I;
            civT -= dt; if (civT < 0) { civT = .35f; for (int i = civs.Count - 1; i >= 0; i--) { var c = civs[i]; if (!c.quest && Util.FlatDist(c.t.position, pp) > 105) { c.Remove(); civs.RemoveAt(i); } } int want = Mathf.RoundToInt(civMax * Mathf.Lerp(1.05f, .5f, s.gang[d])); if (civs.Count < want) SpawnCiv(pp, d); }
            if (!ambientFoes) return; foreach (var c in City.camps) { float t; campT.TryGetValue(c, out t); if (t > 0) { campT[c] = t - dt; continue; } bool live = campLive.ContainsKey(c); float dist = Vector3.Distance(c.pos, pp); if (!live && dist < 78 && dist > 24 && s.gang[c.district] > .12f && foes.Count < 16) { int n = Mathf.Clamp(Mathf.RoundToInt(2.4f + s.gang[c.district] * 4.2f), 3, 7); var g = Gang(c.pos, n, s.gang[c.district], false); campLive[c] = g; } else if (live && dist > 125) { foreach (var e in campLive[c]) if (!e.gone) e.Remove(); campLive.Remove(c); } }
            patT -= dt; if (patT < 0) { patT = Util.Rand(28, 55); if (foes.Count < 7 && Util.Rand(0, 1) < s.gang[d] * .85f && !Game.I.Quests.Busy) { Vector3 p; if (Hidden(pp, d, 38, 70, out p)) { var g = Gang(p, Util.RandI(2, 4), s.gang[d] * .6f, false, 3); foreach (var e in g) e.guard = p; } } for (int i = foes.Count - 1; i >= 0; i--) { var e = foes[i]; if (!e.quest && !InCamp(e) && Vector3.Distance(e.t.position, pp) > 130) { e.Remove(); foes.RemoveAt(i); } } }
            injT -= dt; if (injT < 0) { injT = Util.Rand(35, 70); int inj = 0; foreach (var c in civs) if (c.injured) inj++; if (inj < 2 && Util.Rand(0, 1) < .25f + s.gang[d] * .7f) { Vector3 p; if (Hidden(pp, d, 26, 60, out p)) AddCitizen(p, Util.Rand(0, 360)).Injure(); } }
            foreach (var n in City.nodes) if (n.regen > 0) { n.regen -= dt; if (n.regen <= 0) { n.broken = false; n.charge = 1; } } else if (n.charge < 1 && !n.broken && !(Game.P.state == Player.S.Drain && Game.P.node == n)) n.charge = Mathf.Min(1, n.charge + dt * .008f);
        }
        bool InCamp(Enemy e) { foreach (var l in campLive.Values) if (l.Contains(e)) return true; return false; }
        bool Hidden(Vector3 pp, int d, float a, float b, out Vector3 p) { for (int k = 0; k < 14; k++) { p = City.StreetPoint(d, r); float q = Util.FlatDist(p, pp); if (q < a || q > b || Cam.Visible(p + Vector3.up)) continue; if (!Physics.CheckCapsule(p + Vector3.up * .6f, p + Vector3.up * 1.6f, .3f, Layers.World)) return true; } p = pp; return false; }
        void SpawnCiv(Vector3 pp, int d)
        {
            for (int k = 0; k < 10; k++)
            {
                if (Util.Rand(0, 1) < .3f) foreach (var z in City.plazas) if (Util.FlatDist(z.pos, pp) < 90 && Util.FlatDist(z.pos, pp) > 14 && Util.Rand(0, 1) < .5f) { float a = Util.Rand(0, 6.28f); Vector3 q = z.pos + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Util.Rand(4, 11); if (Cam.Visible(q + Vector3.up) && Vector3.Distance(q, pp) < 45) continue; q = City.Ground(q + Vector3.up); if (Physics.CheckCapsule(q + Vector3.up * .6f, q + Vector3.up * 1.6f, .35f, Layers.World)) continue; var c1 = AddCitizen(q, 0); Vector3 q2 = q + new Vector3(Mathf.Cos(a + 1), 0, Mathf.Sin(a + 1)) * 1.25f; var c2 = AddCitizen(q2, 0); c1.Stand(q, 0, c2); c2.Stand(q2, 0, c1); return; }
                Vector3 p = City.StreetPoint(Util.Rand(0, 1) < .85f ? d : Util.RandI(0, 8), r); float f = Util.FlatDist(p, pp); if (f > 88 || f < 16 || f < 50 && Cam.Visible(p + Vector3.up)) continue; if (Physics.CheckCapsule(p + Vector3.up * .6f, p + Vector3.up * 1.6f, .3f, Layers.World)) continue; AddCitizen(p, Util.Rand(0, 360)); return;
            }
        }
    }
}
