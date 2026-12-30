using System;
using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    public class QuestPoint { public Vector3 pos; public string label = "", verb = ""; public float hold = 0, t, radius = 2.6f; public bool done, hidden; public PowerNode node; public Citizen civ; public Transform prop; public Actor foe; public string icon = "ui_diamond"; }
    public class LogEntry { public string title, giver, text; public bool ok; public int side; }

    /// <summary>Runs a quest in the world: spawns targets, tracks progress, springs the radio surprise halfway and settles the bill.</summary>
    public class QuestDirector
    {
        public Quest quest; public readonly List<QuestPoint> pts = new List<QuestPoint>(); public readonly List<Enemy> foes = new List<Enemy>(); public readonly List<LogEntry> log = new List<LogEntry>(); public float done, timer = -1, timerMax, holdK, targetHp, targetMax; public Vector3 center; Enemy elite; int step, wave; float waveT, stageT, distMax; bool twistFired, pending; Twist ready; LlmClient.Call twistCall, radioCall; readonly LlmClient llm; readonly System.Random R = new System.Random(); public string holdLabel = ""; 
        /// <summary>A quest interaction is within reach and owns the use key, so standing next to a character does not open a conversation.</summary>
        public bool near { get { if (quest == null) return false; var pl = Game.P; foreach (var p in pts) { if (p.done || p.hidden) continue; if (p.node != null) { if (p.node == pl.node) return true; } else if (p.civ != null) { if (p.civ == pl.patient) return true; } else if (p.hold > 0 && Vector3.Distance(p.pos, pl.t.position + Vector3.up * .3f) <= p.radius) return true; } return false; } }
        // radio surprise state (drawn by the HUD)
        public Twist radio; public float radioT, radioMax = 18; public bool radioTyping, radioWait; public string giverLine;
        public QuestDirector(LlmClient l) { llm = l; }
        public bool Busy { get { return quest != null; } } public bool RadioOpen { get { return radio != null; } } public Stage Stage { get { return quest == null ? null : quest.Now; } }

        public void Start(Quest q)
        {
            Abort(); quest = q; q.phase = 0; q.startT = Time.time; twistFired = pending = false; ready = q.twist; QuestFactory.Remember(Stage.Ids[(int)q.s1.type]); Begin(q.s1); Sfx.Ui("quest_new", .8f); Game.I.Hud.QuestBanner(q.title, q.s1.text, Palette.Amber); if (ready == null && llm.Ready) twistCall = Dialogue.AskTwist(llm, q, w => { twistCall = null; if (w != null && quest == q) ready = w; });
        }
        public void Abort() { if (twistCall != null) twistCall.Cancel(); if (radioCall != null) radioCall.Cancel(); twistCall = radioCall = null; CloseRadio(); Clear(); quest = null; ready = null; }
        void Clear() { foreach (var p in pts) { if (p.prop) UnityEngine.Object.Destroy(p.prop.gameObject); if (p.civ != null && !p.civ.gone) p.civ.quest = false; if (p.node != null && p.node.regen > 9999) p.node.regen = 30; } pts.Clear(); foreach (var e in foes) if (!e.gone) { e.quest = false; e.raid = null; } foes.Clear(); elite = null; timer = -1; done = 0; step = 0; wave = 0; targetMax = 0; holdK = 0; stageT = 0; }

        // ---------------------------------------------------------------- stage set-up
        public Vector3 Site(int d) { var c = new List<Vector3>(); foreach (var s in City.camps) if (s.district == d) c.Add(s.pos); foreach (var s in City.plazas) if (s.district == d) c.Add(s.pos + new Vector3(4, 0, 4)); if (c.Count == 0) c.Add(City.Center(d)); Vector3 b = c[0]; float bs = -1e9f; foreach (var v in c) { float f = Util.FlatDist(v, Game.P.t.position), s = -Mathf.Abs(f - 85) + Util.Rand(-45, 45); if (s > bs) { bs = s; b = v; } } return b; }
        public Vector3 Street(int d, float min) { Vector3 p = City.StreetPoint(d, R); for (int k = 0; k < 30; k++) { p = City.StreetPoint(d, R); if (Util.FlatDist(p, Game.P.t.position) < min) continue; bool ok = true; foreach (var q in pts) if (Util.FlatDist(q.pos, p) < 26) ok = false; if (ok && !Physics.CheckCapsule(p + Vector3.up * .6f, p + Vector3.up * 1.7f, .7f, Layers.World)) break; } return City.Ground(p + Vector3.up); }
        public Vector3 RoofPt(int d) { Vector3 p = City.Center(d); for (int k = 0; k < 24; k++) { var r = City.RandomRoof(d, R, 40); if (r == null) break; p = Vector3.Lerp(r.c, r.p[R.Next(r.p.Length)], .3f); p.y = r.y; p = City.Ground(p + Vector3.up * 1.5f); bool ok = Mathf.Abs(p.y - r.y) < 1; foreach (var q in pts) if (Util.FlatDist(q.pos, p) < 22) ok = false; if (ok && !Physics.CheckCapsule(p + Vector3.up * .6f, p + Vector3.up * 1.7f, .5f, Layers.World)) break; } return p; }
        List<PowerNode> Nodes(int d, int n, Func<PowerNode, bool> ok) { var l = City.nodes.FindAll(x => x.kind == NodeKind.Transformer && x.district == d && ok(x)); l.Sort((a, b) => ((a.id * 7919) % 97).CompareTo((b.id * 7919) % 97)); int o = l.Count > 0 ? R.Next(l.Count) : 0; var r = new List<PowerNode>(); for (int i = 0; i < l.Count && r.Count < n; i++) { var x = l[(i + o) % l.Count]; bool near = false; foreach (var y in r) if (Util.FlatDist(x.pos, y.pos) < 18) near = true; if (!near || l.Count - i <= n - r.Count) r.Add(x); } return r; }
        QuestPoint Pt(Vector3 p, string label, string verb = "", float hold = 0, string prop = null) { var q = new QuestPoint { pos = p, label = label, verb = verb, hold = hold }; if (prop != null) q.prop = Props.Spawn(prop, p, Util.RandI(0, 4) * 90); pts.Add(q); return q; }
        void Foes(Vector3 c, int n, float extra = 0) { foreach (var e in Game.I.Pop.Gang(c, n, Mathf.Clamp01(DistrictSim.I.gang[City.DistrictAt(c)] + extra), true)) foes.Add(e); }

        void Begin(Stage s)
        {
            Clear(); int d = s.district; switch (s.type)
            {
                case Obj.Drain: { var l = Nodes(d, s.count, x => !x.broken && x.charge > .4f); if (l.Count == 0) { foreach (var x in City.nodes) if (x.district == d && x.kind == NodeKind.Transformer) { x.broken = false; x.charge = 1; } l = Nodes(d, s.count, x => true); } foreach (var x in l) { x.charge = 1; Pt(x.pos + Vector3.up * 1.2f, "Trafo").node = x; } s.count = Mathf.Max(1, l.Count); center = l.Count > 0 ? l[0].pos : City.Center(d); if (DistrictSim.I.gang[d] > .4f && l.Count > 0) Foes(Population.Free(l[0].pos + new Vector3(3, 0, 3), l[0].pos), 3); break; }
                case Obj.Restore: { var l = Nodes(d, s.count, x => true); foreach (var x in l) { x.charge = 0; x.broken = false; x.regen = 99999; Pt(x.pos + Vector3.up * 1.2f, "Sönük trafo").node = x; } s.count = Mathf.Max(1, l.Count); center = l.Count > 0 ? l[0].pos : City.Center(d); break; }
                case Obj.Clear: center = Site(d); Foes(center, Mathf.Min(s.count, 6), .15f); if (s.count > 6) Foes(Population.Free(center + new Vector3(18, 0, 6), center), s.count - 6); s.count = foes.Count; break;
                case Obj.Elite: { center = Site(d); elite = Game.I.Pop.AddEnemy(Foe.Elite, center, 0, true); elite.maxHp = elite.hp = elite.maxHp * 1.6f; foes.Add(elite); Foes(Population.Free(center + new Vector3(4, 0, -3), center), 3); break; }
                case Obj.Courier: case Obj.Deliver: { var g = quest.Giver; Vector3 a = quest.phase == 0 && g != null ? City.Ground(g.pos + Quaternion.Euler(0, g.yaw + 60, 0) * Vector3.forward * 2.2f + Vector3.up) : Street(City.DistrictAt(Game.P.t.position), 20); if (quest.phase > 0) for (int k = 0; k < 12 && Util.FlatDist(a, Game.P.t.position) > 75; k++) a = Street(City.DistrictAt(Game.P.t.position), 14); Pt(a, "Paket", "Paketi al", .25f, "paket"); center = a; break; }
                case Obj.Protect: { var l = Nodes(d, 1, x => x.pos.y < City.H(x.pos.x, x.pos.z) + 3); if (l.Count == 0) l = Nodes(d, 1, x => true); var n = l[0]; n.charge = 1; n.broken = false; var p = Pt(n.pos + Vector3.up * 1.4f, "Koru"); p.node = n; center = n.pos; targetMax = targetHp = 100; wave = 0; waveT = 6; break; }
                case Obj.Grind: { var l = new List<Cable>(); foreach (var c in City.cables) { Vector3 dir; if (c.len > 14 && (City.DistrictAt(c.At(c.len * .5f, out dir)) == d)) l.Add(c); } l.Sort((x, y) => (y.hv ? 1 : 0).CompareTo(x.hv ? 1 : 0)); int n = 0; foreach (var c in l) { if (n >= s.count) break; Vector3 dir; Vector3 p = c.At(c.len * Util.Rand(.35f, .65f), out dir) + Vector3.up * .9f; bool near = false; foreach (var q in pts) if (Vector3.Distance(q.pos, p) < 20) near = true; if (near) continue; Pt(p, "Akım düğümü").radius = 3.1f; n++; } s.count = Mathf.Max(1, n); center = pts.Count > 0 ? pts[0].pos : City.Center(d); if (pts.Count == 0) Pt(RoofPt(d), "Akım düğümü"); break; }
                case Obj.Reach: { Vector3 p = High(d); Pt(p, "Zirve").radius = 3.4f; center = p; distMax = Vector3.Distance(p, Game.P.t.position); break; }
                case Obj.Sabotage: for (int i = 0; i < s.count; i++) { Vector3 p = Street(d, 25); Pt(p, "Kaçak pano", "Panoyu aşırı yükle", 1.5f, "pano"); if (i < 2) Foes(Population.Free(p + new Vector3(3, 0, 2), p), 2 + (i == 0 ? 1 : 0)); } center = pts[0].pos; break;
                case Obj.Scan: for (int i = 0; i < s.count; i++) Pt(RoofPt(d), "Sinyal", "Sinyali dinle", 2.6f, "anten"); center = pts[0].pos; break;
                case Obj.Heal: { center = Site(d); for (int i = 0; i < s.count; i++) { float a = i * 2.2f + .4f; Vector3 p = Population.Free(center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (4 + i * 2.5f), center); var c = Game.I.Pop.AddCitizen(p, Util.Rand(0, 360)); c.quest = true; c.Injure(); var q = Pt(p + Vector3.up * .8f, "Yaralı"); q.civ = c; q.icon = "ui_circle"; } if (DistrictSim.I.gang[d] > .5f) Foes(Population.Free(center + new Vector3(12, 0, 8), center), 3); break; }
            }
            if (s.type != Obj.Reach) distMax = Mathf.Max(20, Util.FlatDist(center, Game.P.t.position));
        }
        public Vector3 High(int d) { string[] k = { "slip", "yardL", "clock", null, "chimney", null, "castle", "turbine" }; Roof b = null; foreach (var r in City.roofs) if (r.district == d && r.flat && r.area > 30 && Util.FlatDist(r.c, City.Center(d)) < 170 && (b == null || r.y > b.y)) b = r; Vector3 p = b != null ? b.c : City.Center(d) + Vector3.up * 20; Vector3 l; if (k[d] != null && City.landmarks.TryGetValue(k[d], out l) && d != 4 && d != 7) { RaycastHit h; for (int i = 0; i < 40; i++) { Vector3 q = l + new Vector3(Util.Rand(-14, 14), 60, Util.Rand(-14, 14)); if (Physics.Raycast(q, Vector3.down, out h, 80, Layers.World) && h.normal.y > .8f && h.point.y > p.y + 1 && h.point.y < l.y + 32 && !Physics.CheckCapsule(h.point + Vector3.up * .6f, h.point + Vector3.up * 1.7f, .35f, Layers.World)) p = h.point; } } return City.Ground(p + Vector3.up); }

        // ---------------------------------------------------------------- per-frame
        public float Fraction()
        {
            var s = Stage; if (s == null) return 0; switch (s.type) { case Obj.Courier: case Obj.Deliver: return step == 0 ? 0 : .3f + .7f * Mathf.Clamp01(1 - Util.FlatDist(Game.P.t.position, pts[pts.Count - 1].pos) / Mathf.Max(20, distMax)); case Obj.Reach: return Mathf.Clamp01(1 - Vector3.Distance(Game.P.t.position, center) / Mathf.Max(20, distMax)); case Obj.Elite: return elite == null ? 1 : elite.dead ? 1 : 1 - elite.hp / elite.maxHp; case Obj.Protect: return Mathf.Clamp01(wave / (s.count + 1f) + (1 - Alive() / 5f) * .2f * (wave > 0 ? 1 : 0)); default: return done / Mathf.Max(1, s.count); }
        }
        int Alive() { int n = 0; foreach (var e in foes) if (!e.dead) n++; return n; }
        float TwistAt(Stage s) { switch (s.type) { case Obj.Courier: case Obj.Deliver: return .55f; case Obj.Reach: return .55f; case Obj.Elite: return .45f; case Obj.Protect: return .4f; case Obj.Restore: return s.count == 1 ? 1 : .3f; default: return .32f; } }
        public void Tick(float dt)
        {
            if (radio != null) { RadioTick(); } if (quest == null) return; var s = Stage; var pl = Game.P; stageT += dt; holdK = 0; holdLabel = ""; if (!Game.Control && radio == null) return; foreach (var p in pts) if (!p.done && !p.hidden) Beacon(p, dt);
            for (int i = pts.Count - 1; i >= 0; i--) { var p = pts[i]; if (p.done || p.hidden || pl.dead) continue; if (p.foe != null) p.pos = p.foe.Head + Vector3.up * .5f; if (p.civ != null && !p.civ.gone) p.pos = p.civ.t.position + Vector3.up * .9f; if (p.node != null || p.civ != null) continue; float d = Vector3.Distance(p.pos, pl.t.position + Vector3.up * .3f); if (d > p.radius) { p.t = Mathf.Max(0, p.t - dt); continue; } if (p.hold <= 0) { Reached(p); continue; } if (pl.node != null && pl.state == Player.S.Drain) continue; pl.prompt = GameInput.Key("E") + "  " + p.verb; pl.prompt2 = ""; if (GameInput.UseHeld && Game.Control) { p.t += dt; holdK = p.t / p.hold; holdLabel = p.verb; Holding(p, dt); if (p.t >= p.hold) Reached(p); } else p.t = Mathf.Max(0, p.t - dt * 2); }
            if (quest == null) return; if (s != Stage) return; if (timer > 0 && radio == null && !pending) { timer -= dt; if (timer <= 0) { Fail("Süre doldu"); return; } }
            switch (s.type)
            {
                case Obj.Restore: foreach (var p in pts) if (!p.done && p.node.charge >= .88f) { p.done = true; p.node.regen = 0; p.node.charge = 1; done++; Tickle(p.pos); } break;
                case Obj.Clear: { int dead = 0; foreach (var e in foes) if (e.dead || e.gone) dead++; if (dead > done) done = dead; break; }
                case Obj.Elite: if (elite == null || elite.dead) done = 1; break;
                case Obj.Protect: ProtectTick(s, dt); break;
                case Obj.Heal: foreach (var p in pts) { if (p.done) continue; if (p.civ.dead || p.civ.gone) { p.done = true; s.count--; Game.I.Hud.Toast("Bir yaralı öldü", Palette.Bad); if (s.count <= 0) { Fail("Kimse kurtulamadı"); return; } } else if (!p.civ.injured) { p.done = true; done++; Tickle(p.pos); } } break;
            }
            if (quest == null) return; float f = Fraction(); if (!twistFired && quest.phase == 0 && !quest.story && stageT > 6 && f >= TwistAt(s) - .001f && !pl.dead) { if (ready != null || twistCall == null || f >= .999f) { FireTwist(); return; } }
            bool fin = s.type == Obj.Courier || s.type == Obj.Deliver ? step >= 2 : s.type == Obj.Protect ? wave > s.count && Alive() == 0 : done >= s.count; if (fin && radio == null && !pending) { if (!twistFired && quest.phase == 0 && !quest.story) FireTwist(); else Finish(); }
        }
        void ProtectTick(Stage s, float dt)
        {
            int al = 0; foreach (var e in foes) if (!e.dead && !e.gone) { al++; if (e.raid != null && Vector3.Distance(e.t.position, center) < 4.2f && (e.st == Enemy.A.Chase || e.st == Enemy.A.Idle) && Vector3.Distance(e.t.position, Game.P.t.position) > 6) { targetHp -= dt * 2.6f; if (Util.Rand(0, 1) < dt * 5) Fx.Sparks(center + Vector3.up, Fx.RandDir(), 5, 5, Palette.Amber); } } if (targetHp <= 0) { Fx.Explosion(center + Vector3.up, 3, Palette.Amber, true); Sfx.Play("explosion", center, 1); if (pts.Count > 0 && pts[0].node != null) { pts[0].node.charge = 0; pts[0].node.broken = true; pts[0].node.regen = 200; } DistrictSim.I.Power(s.district, -.08f); Fail("Trafo düştü"); return; }
            waveT -= dt; if (wave <= s.count && (waveT <= 0 || al == 0 && wave > 0 && waveT > 4)) { if (al == 0 && waveT > 4) waveT = Mathf.Min(waveT, 4); if (waveT > 0) return; if (Util.FlatDist(Game.P.t.position, center) > 70 && wave == 0) { waveT = 2; return; } wave++; if (wave > s.count) return; waveT = 34; int n = 2 + wave + (DistrictSim.I.gang[s.district] > .6f ? 1 : 0); for (int i = 0; i < 2; i++) { Vector3 p = center; for (int k = 0; k < 24; k++) { p = City.StreetPoint(s.district, R); float q = Util.FlatDist(p, center); if (q > 24 && q < 46 && !Cam.Visible(p + Vector3.up)) break; } int k0 = foes.Count; Foes(City.Ground(p + Vector3.up), i == 0 ? n / 2 + n % 2 : n / 2, wave * .1f); for (int k = k0; k < foes.Count; k++) { foes[k].raid = center; foes[k].Alert(false); } } Game.I.Hud.Toast("Dalga " + wave + "/" + s.count, Palette.Gang); if (wave == 1) Game.I.RadioSay("rd_reinf"); }
        }
        void Beacon(QuestPoint p, float dt) { if (Util.Rand(0, 1) > dt * 14 || Vector3.Distance(p.pos, Game.P.t.position) > 90) return; Color c = Palette.Amber; Vector3 a = p.pos + new Vector3(Util.Rand(-.6f, .6f), Util.Rand(-.6f, .3f), Util.Rand(-.6f, .6f)); Fx.Emit(B.Glow, a, Vector3.up * Util.Rand(.6f, 1.6f), Util.Rand(.6f, 1.2f), .09f, .02f, c, Util.A(c, 0), 3); if (p.label == "Akım düğümü") { Fx.Crackle(p.pos, .7f, Palette.Volt, 1); Fx.Emit(B.Glow, p.pos, Vector3.zero, .14f, 1.1f, .8f, Palette.Volt, Util.A(Palette.Volt, 0), 2.2f); } }
        void Holding(QuestPoint p, float dt) { if (p.label == "Kaçak pano") { Game.P.Turn(p.pos - Game.P.t.position, 500, dt); if (Util.Rand(0, 1) < .6f) Fx.Bolt(Game.P.rig.HandPos(Util.Rand(0, 1) < .5f), p.pos + Vector3.up * 1.1f + Fx.RandDir() * .3f, .06f, Karma.Col, .12f, .2f); Sfx.Hold("drain_loop", .7f, .8f + holdK); } else if (p.label == "Sinyal") { Sfx.Hold("hum_loop", .5f, 1.4f + Mathf.PerlinNoise(Time.time * 3, 0) * .8f); if (Util.Rand(0, 1) < dt * 7) Fx.Ring(p.pos + Vector3.up * 2.6f, .1f, 1.5f, Palette.Volt, .6f, 2); } }
        void Tickle(Vector3 p) { Sfx.Ui("blip3", .7f, 1.1f); Fx.Ring(p, .3f, 2.2f, Palette.Amber, .5f); Game.I.Hud.PulseQuest(); }
        void Reached(QuestPoint p)
        {
            var s = Stage; p.done = true; Tickle(p.pos); if (p.prop && p.label != "Sinyal") { UnityEngine.Object.Destroy(p.prop.gameObject); p.prop = null; } if (p.label == "Kaçak pano") { Game.P.Boom(p.pos + Vector3.up, 4.5f, 60, 9); DistrictSim.I.Gang(s.district, -.03f); Game.P.energy = Mathf.Min(Game.P.Cap, Game.P.energy + 35); }
            if (s.type != Obj.Courier && s.type != Obj.Deliver) { done++; return; } step++; if (step == 1) { Vector3 b; if (s.type == Obj.Deliver) b = RoofPt(s.district); else { b = Street(s.district, 60); var n = Game.I.Pop.npcs.Find(x => x.def.district == s.district && x.def.id != quest.giver); if (n != null) b = City.Ground(n.t.position + n.Fwd * 1.8f + Vector3.up); } var q = Pt(b, s.type == Obj.Deliver ? "Alıcı" : "Teslim noktası", "Paketi teslim et", .3f); distMax = Util.FlatDist(b, p.pos); center = b; if (s.type == Obj.Courier) { timerMax = timer = Mathf.Max(45, distMax / 4.6f + 26); } Game.I.Hud.Toast("Paket sende — " + City.To[s.district], Palette.Amber); if (s.type == Obj.Deliver && DistrictSim.I.gang[s.district] > .3f) { Vector3 g = City.NearestStreet(Vector3.Lerp(p.pos, b, .6f)); Foes(City.Ground(g + Vector3.up), 3); } } else done = 1;
        }

        // ---------------------------------------------------------------- the radio surprise
        void FireTwist() { twistFired = pending = true; quest.twist = ready ?? QuestFactory.OfflineTwist(quest); if (twistCall != null) { twistCall.Cancel(); twistCall = null; } var q = quest; int v = Util.RandI(1, 4); Sfx.Ui("radio_on", .9f); Game.I.RadioSay("rd_twist" + v, true); Game.AfterReal(Sfx.I == null ? .5f : 2.3f, () => { if (quest != q) return; pending = false; if (radio == null && !Game.P.dead) OpenRadio(); else twistFired = false; }); }
        void OpenRadio() { radio = quest.twist; radioT = radioMax; radioTyping = radioWait = false; Sfx.Ui("radio_on", .8f); Game.I.Hud.RadioOpened(); }
        void CloseRadio() { radio = null; radioTyping = radioWait = false; }
        void RadioTick()
        {
            if (!Game.Control && !radioTyping) return; if (radioWait) return; if (!radioTyping) { radioT -= Time.unscaledDeltaTime; if (GameInput.ChoiceA) { Choose(true, null); return; } if (GameInput.ChoiceB) { Choose(false, null); return; } if (GameInput.Radio) { radioTyping = true; Game.I.Hud.RadioType(); return; } if (radioT <= 0) { bool g = Karma.V >= 0; Game.I.Hud.Toast("Sessizlik de bir cevaptır", Palette.Mist); Choose(g, null); } }
        }
        /// <summary>The player answered in their own words.</summary>
        public void RadioSay(string text)
        {
            text = Util.Clean(text, 200); radioTyping = false; if (radio == null || text.Length < 2) return; var w = radio; var q = quest; NpcMemory.Of(q.giver).Remember("Murdoc telsizde \"" + Util.Clean(text, 70) + "\" dedi."); if (!llm.Ready) { Choose(Intent.Read(text).Lean(w) >= 0, null); return; } radioWait = true; radioCall = Dialogue.AskRadio(llm, q, w, text, (g, r) => { radioCall = null; if (radio == w && quest == q) Choose(g, r); });
        }
        public void Choose(bool good, string reply)
        {
            var w = radio; if (w == null || quest == null) return; var c = good ? w.good : w.bad; quest.chosen = c; quest.phase = 1; CloseRadio(); Sfx.Ui("ui_click", .8f); Sfx.Ui("radio_off", .6f); Karma.Add(c.karma * .5f, c.label); string r = !string.IsNullOrEmpty(reply) ? reply : c.reply; string who = VoiceText.Name(w.speaker); if (!string.IsNullOrEmpty(r)) Game.I.Hud.Sub(who, r, 5, true); if (NpcDef.Get(w.speaker) != null) { var m = NpcMemory.Of(w.speaker); m.Trust(good ? 4 : -6); if (!good) m.Fear(4); m.Remember("Murdoc telsizde \"" + c.label + "\" dedi."); } Begin(c.stage); Game.I.Hud.QuestBanner("PLAN DEĞİŞTİ", c.stage.text, good ? Palette.Good : Palette.Bad); Game.I.RadioClosed();
        }

        // ---------------------------------------------------------------- settling
        void Finish()
        {
            var q = quest; var s = q.Now; var c = q.chosen; var ds = DistrictSim.I; int d = s.district; float p = 0, g = 0, m = 0; switch (s.type) { case Obj.Drain: g = -.03f; break; case Obj.Restore: p = .05f; m = .05f; break; case Obj.Clear: g = -.08f; break; case Obj.Elite: g = -.10f; break; case Obj.Courier: case Obj.Deliver: m = .07f; break; case Obj.Protect: p = .05f; g = -.05f; break; case Obj.Grind: p = .06f; break; case Obj.Reach: m = .05f; break; case Obj.Sabotage: g = -.04f; break; case Obj.Scan: g = -.05f; break; case Obj.Heal: m = .10f; break; }
            ds.Power(d, p); ds.Gang(d, g); ds.Morale(d, m); if (c != null) { ds.Power(c.district, c.power / 100f); ds.Gang(c.district, c.gang / 100f); ds.Morale(c.district, c.good ? .06f : -.07f); Karma.Add(c.karma * .5f, q.title); } if (q.forced) Karma.Add(-4, "İşi tehditle aldın"); if (q.bonus > .1f && !q.forced) Karma.Add(-1, "Sıkı pazarlık"); Stats.quests++; Stats.Xp(q.Xp, q.title); Settle(q, true); quest = null; Sfx.Ui("quest_done", .9f); Game.I.Hud.QuestDone(q); Game.I.OnQuestDone(q);
        }
        void Fail(string why) { var q = quest; Settle(q, false); quest = null; Sfx.Ui("quest_fail", .9f); Game.I.Hud.QuestBanner("GÖREV BAŞARISIZ", why, Palette.Bad); Game.I.OnQuestFailed(q); }
        void Settle(Quest q, bool ok)
        {
            var m = NpcMemory.Of(q.giver); var c = q.chosen; if (ok) { m.done++; m.Trust(c == null || c.good ? 9 : q.giver == "rifat" ? 8 : -2); if (c != null && !c.good) m.Fear(6); if (q.forced) m.Trust(-5); m.Remember("Murdoc \"" + q.title + "\" işini bitirdi" + (c == null ? "." : c.good ? " ve telsizde insanları seçti: " + c.label + "." : " ama telsizde sert yolu seçti: " + c.label + ".")); } else { m.failed++; m.Trust(-7); m.Remember("Murdoc \"" + q.title + "\" işinde başarısız oldu."); } log.Insert(0, new LogEntry { title = q.title, giver = q.Giver.name, ok = ok, side = c == null ? 0 : c.good ? 1 : -1, text = c == null ? q.s1.text : c.label }); while (log.Count > 40) log.RemoveAt(log.Count - 1); if (twistCall != null) { twistCall.Cancel(); twistCall = null; } CloseRadio(); Clear(); ready = null;
            string off = Lines.Get(q.giver, !ok ? "fail" : c == null || c.good ? "done_good" : "done_bad"); if (llm.Ready) Dialogue.AskEpilogue(llm, q, ok, (r, mem) => { if (mem.Length > 4) m.Remember(mem); m.Said("n", r.Length > 2 ? r : off); Game.I.Epilogue(q, r.Length > 2 ? r : off); }); else Game.AfterReal(4.5f, () => Game.I.Epilogue(q, off));
        }
        public void OnDrained(PowerNode n) { if (quest == null || Stage.type != Obj.Drain) return; foreach (var p in pts) if (p.node == n && !p.done) { p.done = true; done++; Tickle(p.pos); } }
        public void OnRestored(PowerNode n) { } public void OnHealed(Citizen c) { } public void OnEnemyDown(Enemy e) { if (foes.Contains(e)) Game.I.Hud.PulseQuest(); } public void OnCivDown(Citizen c, Actor src) { }
        public void OnRevive() { if (quest == null) return; foreach (var e in foes) if (!e.dead) { e.hp = e.maxHp; e.alert = false; e.st = Enemy.A.Idle; } if (targetMax > 0) targetHp = targetMax; if (timer > 0) timer = timerMax; }
        /// <summary>Everything the compass and the map should point at.</summary>
        public void Markers(List<QuestPoint> o) { o.Clear(); if (quest == null) return; foreach (var p in pts) if (!p.done && !p.hidden) o.Add(p); var s = Stage; if (s.type == Obj.Clear || s.type == Obj.Elite) { float dc = Util.FlatDist(center, Game.P.t.position); if (dc > 45) o.Add(new QuestPoint { pos = center + Vector3.up * 2, label = s.type == Obj.Elite ? "Kablo Gölgesi" : "Çete" }); else foreach (var e in foes) if (!e.dead && !e.gone && (s.type == Obj.Clear || e == elite)) o.Add(new QuestPoint { pos = e.Head + Vector3.up * .55f, label = "", foe = e }); } }
        public Json SaveLog() { var a = Json.Arr(); foreach (var e in log) a.Add(Json.Arr().Add(e.title).Add(e.giver).Add(e.text).Add(e.ok).Add(e.side)); return a; } public void LoadLog(Json j) { log.Clear(); for (int i = 0; i < j.Count; i++) log.Add(new LogEntry { title = j[i][0].Str(), giver = j[i][1].Str(), text = j[i][2].Str(), ok = j[i][3].Bool(), side = j[i][4].Int() }); }
    }
}
