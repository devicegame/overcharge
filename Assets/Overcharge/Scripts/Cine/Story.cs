using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    /// <summary>The spine of the game: tutorial, Makara's broadcast, the shipyard fight, the two endings. Endless quests run around it.</summary>
    public static class Story
    {
        public static int step; static float t, acc, calm, hint; public static Vector3 home, edge, perch, arena; public static float homeYaw; static PowerNode node; static Vector3 cableP; public static readonly List<Enemy> foes = new List<Enemy>(); public static Boss boss; static bool lineDone, overSeen; static float bossHp = 1; static readonly QuestPoint mk = new QuestPoint(), mk2 = new QuestPoint();
        public static bool Free { get { return step >= 10 && step != 35 && step != 40; } }
        public static string Chapter { get { return step < 10 ? "İlk kıvılcım" : step < 30 ? "Sektör 01" : step < 40 ? "Makara" : ""; } } public static string Heading { get { return step < 10 ? "Ayağa kalk" : step < 30 ? (Stats.quests == 0 ? "Şehirle konuş" : "Dengeyi değiştir") : step < 35 ? "Kablonun ucu" : step == 35 ? "Makara" : ""; } }
        public static string Objective
        {
            get
            {
                string K(string k) { return Ui.Col(Ui.Accent, GameInput.Key(k)); } switch (step)
                {
                    case 1: return "Çatının deniz tarafındaki kenarına yürü"; case 2: return "İşaretli çatıya tırman: duvara doğru yürü ve " + K("SPACE") + " ile tutun"; case 3: return "Zıpla ve havada " + K("SPACE") + " tuşunu basılı tut"; case 4: return "Kablonun üstüne süzül ve hat boyunca kay"; case 5: return "Trafoya yaklaş, " + K("E") + " ile enerjisini çek"; case 6: return "Kablocuları dağıt: sol tık şimşek, " + K("Q") + " dalga, " + K("F") + " yumruk"; case 7: return overSeen ? "Fazla yükü üzerlerine boşalt" : K("V") + " ile aşırı yükü serbest bırak";
                    case 10: case 20: return Stats.quests == 0 ? "Haritada işaretli birine git ya da " + K("T") + " ile Kıvılcım'ı ara. Kendi cümlelerinle konuş." : Stats.quests < 4 ? "Şehirdekilerden iş al. Makara duyuyor.   " + Ui.Col(Ui.Accent, Mathf.Min(4, Stats.quests) + "/4") : ""; case 30: return "Tersane'deki açık alana git. Makara bekliyor."; case 35: return "Dalga, bomba ve çatıdan inişle yalıtımını kır, sonra vur"; default: return "";
                }
            }
        }
        public static void Markers(List<QuestPoint> o) { if (Game.I.Quests.Busy) return; mk.label = ""; switch (step) { case 1: mk.pos = edge + Vector3.up * .6f; break; case 2: mk.pos = perch + Vector3.up; break; case 4: mk.pos = cableP + Vector3.up; mk.label = "Hat"; break; case 5: if (node == null) return; mk.pos = node.Mouth; mk.label = "Trafo"; break; case 30: mk.pos = arena + Vector3.up * 2; mk.label = "Makara"; break; case 6: case 7: foreach (var e in foes) if (!e.dead && !e.gone) o.Add(new QuestPoint { pos = e.Head + Vector3.up * .5f, foe = e }); return; default: return; } o.Add(mk); }
        public static void Init()
        {
            City.landmarks.TryGetValue("arena", out arena); arena = City.Ground(arena + Vector3.up * 2); Vector3 c; City.landmarks.TryGetValue("clock", out c); Roof b = null; float bs = 1e9f; foreach (var r in City.roofs) { if (!r.flat || r.area < 70 || r.district != 2) continue; Vector3 p = r.c; RaycastHit h; if (!Physics.Raycast(p + Vector3.up * 4, Vector3.down, out h, 6, Layers.World) || Mathf.Abs(h.point.y - r.y) > .7f) continue; float s = Util.FlatDist(r.c, c + new Vector3(0, 0, 40)) + Mathf.Abs(r.y - City.H(r.c.x, r.c.z) - 11) * 5 + r.c.x * .35f; bool blocked = Physics.Raycast(p + Vector3.up * 1.6f, new Vector3(-1, 0, -.25f), 40, Layers.World); if (blocked) s += 60; if (s < bs) { bs = s; b = r; } }
            if (b == null) b = City.RoofNear(c, 40); home = City.Ground(b.c + Vector3.up * 2); homeYaw = 262; Vector3 e = home; for (float k = .5f; k < 14; k += .25f) { Vector3 q = home + new Vector3(-k, 0, 0); RaycastHit h; if (!Physics.Raycast(q + Vector3.up * 1.2f, Vector3.down, out h, 2.2f, Layers.World) || Mathf.Abs(h.point.y - home.y) > .5f) break; e = h.point; } edge = e + new Vector3(.7f, 0, 0); Roof pr = null; bs = 1e9f; foreach (var r in City.roofs) { if (r == b || !r.flat || r.area < 35) continue; float dy = r.y - City.H(r.c.x, r.c.z), d = Util.FlatDist(r.c, b.c); if (dy < 6 || d < 9 || d > 70) continue; float s = d + Mathf.Abs(r.y - b.y - 3) * 4; if (s < bs) { bs = s; pr = r; } } perch = pr != null ? City.Ground(pr.c + Vector3.up * 2) : home;
        }
        public static void Reset() { step = 0; bossHp = 1; t = acc = calm = 0; foes.Clear(); boss = null; overSeen = false; node = null; }
        public static void Begin() { Go(1); }
        public static void Go(int s)
        {
            step = s; t = 0; acc = 0; lineDone = false; hint = 0; switch (s)
            {
                case 1: Say("tu_1"); break; case 2: Say("tu_2"); break; case 3: Say("tu_3"); break;
                case 4: { Say("tu_4"); float bs = 1e9f; Vector3 pp = Game.P.t.position; foreach (var c in City.cables) { if (c.len < 15) continue; Vector3 dir, m = c.At(c.len * .5f, out dir); float d = Util.FlatDist(m, pp) + Mathf.Max(0, m.y - pp.y + 1) * 14 - (c.hv ? 14 : 0); if (d < bs) { bs = d; cableP = m; } } break; }
                case 5: Say("tu_5"); node = Near(Game.P.t.position); if (node != null) { node.charge = 1; node.broken = false; } Game.P.energy = Mathf.Min(Game.P.energy, 18); break;
                case 6: { Say("tu_6"); foes.Clear(); Vector3 c = City.NearestStreet(node != null ? node.pos : Game.P.t.position); if (Util.FlatDist(c, Game.P.t.position) < 9) c = City.NearestStreet(c + new Vector3(0, 0, 13)); for (int i = 0; i < 4; i++) { var p = Population.Free(City.Ground(c + Vector3.up) + new Vector3(Mathf.Cos(i * 1.7f), 0, Mathf.Sin(i * 1.7f)) * 3, c); foes.Add(Game.I.Pop.AddEnemy(i == 3 ? Foe.Rifle : Foe.Thug, p, i * 90, true)); } Game.P.energy = Mathf.Max(Game.P.energy, 70); break; }
                case 7: Say("tu_7"); Game.P.overMeter = 100; overSeen = false; break;
                case 10: Say("tu_8"); Game.I.Pop.ambientFoes = true; Stats.Xp(60, "İlk kıvılcım"); Game.I.Hud.QuestBanner("SEKTÖR 01", "Sekiz bölge, sekiz karakter, bir seçim", Palette.Volt, "", 5); SaveData.Write(); break;
                case 30: Game.I.Hud.QuestBanner("KABLONUN UCU", "Makara seni Tersane'de bekliyor", Palette.Gang, "", 5); Game.I.Hud.Sub("Kıvılcım", "Murdoc, sinyali buldum. Makara Tersane'de, konteynerlerin ortasında. Hazır olunca git.", 6, true, 2); break;
            }
        }
        static void Say(string id) { Game.I.RadioSay(id, true); } static PowerNode Near(Vector3 p) { PowerNode b = null; float bd = 1e9f; foreach (var n in City.nodes) { if (n.kind != NodeKind.Transformer) continue; float d = Vector3.Distance(n.pos, p); if (d < bd) { bd = d; b = n; } } return b; }
        public static void OnPlayer(string ev) { if (ev == "over" && step == 7 && !overSeen) { overSeen = true; Cine.Run(Cuts.FirstOver(), () => { foes.Clear(); Vector3 c = City.NearestStreet(Game.P.t.position); foreach (var e in Game.I.Pop.Gang(Population.Free(c + new Vector3(7, 0, 5), c), 6, .5f, true)) { e.Alert(false); foes.Add(e); } t = 0; Game.P.over = 14; }); } }
        static bool Dead() { foreach (var e in foes) if (!e.dead && !e.gone) return false; return true; }
        public static void Tick(float dt)
        {
            if (step == 0 || Cine.Playing || Game.P.dead) return; t += dt; var p = Game.P; Vector3 pos = p.t.position; bool ctl = Game.Control; switch (step)
            {
                case 1: if (Util.FlatDist(pos, edge) < 2.2f || Util.FlatDist(pos, home) > 14) Go(2); break;
                case 2: if (p.state == Player.S.Climb && p.velocity.magnitude > .5f) acc += dt; if (acc > 2.2f || Vector3.Distance(pos, perch) < 5 && t > 2 || t > 110) Go(3); break;
                case 3: if (p.state == Player.S.Glide) acc += dt; if (acc > 1.7f || t > 90) Go(4); break;
                case 4: if (p.state == Player.S.Grind) acc += dt; if (acc > 1.2f && p.state != Player.S.Grind || acc > 4 || t > 110) Go(5); break;
                case 5: if (node == null || node.charge < .35f || node.broken) { Go(6); } break;
                case 6: if (Dead() && t > 2) Go(7); break;
                case 7: if (overSeen && (Dead() && t > 1.5f)) { p.over = Mathf.Min(p.over, .1f); Go(10); } break;
                case 10: if (Stats.quests >= 2 && Calm(dt)) { Cine.Run(Cuts.Broadcast(), () => { step = 20; SaveData.Write(); }); } break;
                case 20: if (Stats.quests >= 4 && Calm(dt)) Go(30); break;
                case 30: if (!Game.I.Quests.Busy && Util.FlatDist(pos, arena) < 24 && ctl) { Game.I.Pop.ClearFoes(); Game.I.Pop.ambientFoes = false; Cine.Run(Cuts.BossIntro(), StartBoss); } break;
                case 35: if (boss != null && !boss.dead && Util.FlatDist(pos, arena) > 62) { p.Damage(12 * dt, Vector3.zero, 0, Hurt.Fire, null); hint -= dt; if (hint < 0) { hint = 6; Game.I.Hud.Toast("Alandan uzaklaşma", Palette.Bad); } } break;
            }
        }
        static bool Calm(float dt) { calm = Game.I.Quests.Busy || Game.P.InCombat || !Game.Control || Sfx.Talking || Game.P.state != Player.S.Ground ? 0 : calm + dt; if (calm > 7) { calm = 0; return true; } return false; }
        static void StartBoss() { step = 35; foes.Clear(); boss = new Boss(arena + new Vector3(0, 0, 9), 180, arena); boss.Resume(bossHp); foreach (var n in City.nodes) if (Util.FlatDist(n.pos, arena) < 60) { n.charge = 1; n.broken = false; } Game.I.Pop.foes.Add(boss); Game.I.Hud.bossActor = boss; Atmosphere.I.stormTarget = .35f; Game.P.Teleport(City.Ground(arena + new Vector3(0, 2, -9)), 0); Cam.Snap(Game.P.t.position, 0); Game.P.hp = Game.P.maxHp; Game.P.energy = Game.P.Cap; hint = 0; }
        public static void OnRevive() { if (step == 35) { if (boss != null) bossHp = Mathf.Clamp(boss.hp / boss.maxHp + .15f, .3f, 1); Game.I.Pop.ClearFoes(); boss = null; Game.I.Hud.bossActor = null; foes.Clear(); step = 30; Atmosphere.I.stormTarget = Game.I.BaseStorm; } else if (step == 6 || step == 7) { foreach (var e in foes) if (!e.dead) e.hp = e.maxHp; } }
        public static void BossDown() { step = 40; Game.Slow(.22f, 1.6f); Game.I.Hud.QuestBanner("MAKARA YENİLDİ", "Kablonun iki ucu da artık sende", Palette.Volt, "", 4); foreach (var e in foes) e.Flee(); var d = DistrictSim.I; for (int i = 0; i < 8; i++) d.Gang(i, i == 0 ? -.4f : -.12f, false); Game.After(5.5f, () => { bool good = Karma.V >= 0; Cine.Run(good ? Cuts.EndGood() : Cuts.EndBad(), () => { step = 50; Game.I.Hud.bossActor = null; Game.I.Pop.ClearFoes(); Game.I.Pop.ambientFoes = true; Atmosphere.I.stormTarget = Game.I.BaseStorm; if (good) for (int i = 0; i < 8; i++) d.Power(i, .15f, false); else for (int i = 0; i < 8; i++) d.Power(i, -.2f, false); foreach (var n in NpcDef.All) NpcMemory.Of(n.id).Remember(good ? "Murdoc Makara'yı yendi ve şehrin ışığını geri verdi." : "Murdoc Makara'yı yendi, sonra karanlığın sahibi oldu."); Game.I.Hud.QuestBanner(good ? "KURTARICI" : "YIKICI", "Hikâye bitti, şehir bitmedi. İşler devam ediyor.", good ? Palette.Volt : Palette.Rage, "", 7); Game.P.Teleport(home, homeYaw); Cam.Snap(home, homeYaw); SaveData.Write(); }); }); }
        public static Json Save() { return Json.Obj().Set("s", step == 35 || step == 40 ? 30 : step); }
        public static void Load(Json j) { Reset(); step = j["s"].Int(1); if (step > 0 && step < 10) { int s = Mathf.Min(step, 5); step = s; } Game.I.Pop.ambientFoes = step >= 10; }
    }
}
