using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    public enum Foe { Thug, Rifle, Welder, Elite, Boss }

    /// <summary>Cable Gang members: melee thugs, gunmen, armoured welders and roof-jumping elites.</summary>
    public class Enemy : Actor
    {
        public enum A { Idle, Patrol, Chase, Wind, Attack, Knock, Up, Dead, Flee, Leap } public Foe foe; public A st = A.Idle; public float sT, atkCd, thinkT, sawT, seeT, burst, burstT, deadT, showHp, strafe, strafeT; public bool alert, quest; public Vector3 home, guard; List<Vector3> path; int pi; float pathT; public Transform weapon; float speedMul; Vector3 lastSeen, wander; float wanderT; public string voiceId; Vector3 leapA, leapB; float leapT; public int group; public float dmgMul = 1; public Vector3? raid;
        public static int Tokens; static readonly string[] Shouts = { "en_1", "en_2", "en_3", "en_4", "en_5" }; static float shoutCd;
        public Enemy(Foe f, Vector3 p, float y)
        {
            foe = f; side = Side.Gang; string m = f == Foe.Welder ? "welder" : f == Foe.Elite ? "elite" : f == Foe.Boss ? "makara" : "thug"; Make(m, p, y); home = guard = p; float lv = 1 + (Stats.level - 1) * .09f; maxHp = hp = (f == Foe.Thug ? 62 : f == Foe.Rifle ? 54 : f == Foe.Welder ? 190 : f == Foe.Elite ? 125 : 1500) * lv; dmgMul = 1 + (Stats.level - 1) * .05f; label = f == Foe.Thug ? "Çeteci" : f == Foe.Rifle ? "Nişancı" : f == Foe.Welder ? "Kaynakçı" : f == Foe.Elite ? "Kablo Gölgesi" : "MAKARA"; speedMul = Util.Rand(.92f, 1.08f); if (f == Foe.Welder) { radius = .5f; }
            weapon = Weapons.Attach(rig, f); rig.Play(f == Foe.Rifle || f == Foe.Elite ? "rifle_idle" : "idle_look", 0); rig.BaseTime = Util.Rand(0, 3); atkCd = Util.Rand(.5f, 1.6f); if (f == Foe.Thug || f == Foe.Rifle) { float k = Util.Rand(.72f, 1.1f); rig.SetCol("_Tint", new Color(k, k * Util.Rand(.92f, 1), k * Util.Rand(.86f, 1), 1)); } if (f == Foe.Elite) { rig.SetCol("_VeinCol", Palette.Rage * 3); rig.Set("_Veins", .9f); rig.Set("_Rim", 1.8f); }
        }
        bool Ranged { get { return foe == Foe.Rifle || foe == Foe.Elite; } }
        public void Alert(bool spread) { if (alert || dead) return; alert = true; st = A.Chase; sawT = 0; if (spread) { foreach (var a in All) { var e = a as Enemy; if (e != null && e != this && !e.alert && Vector3.Distance(e.t.position, t.position) < 26) { var x = e; Game.After(Util.Rand(.2f, .8f), () => { if (!x.dead) x.Alert(false); }); } } if (Time.time > shoutCd) { shoutCd = Time.time + 14; Game.I.Hud.Bark(this, Pick(new[] { "Elektrikli geldi! Dağılın!", "Murdoc bu! Vurun!", "Kabloları koruyun!", "Bu sefer kaçamaz!" })); } } }
        static string Pick(string[] s) { return s[Util.RandI(0, s.Length)]; }
        public override void Tick(float dt)
        {
            Tint(dt); sT += dt; showHp -= dt; var pl = Game.P; if (dead) { DeadTick(dt); rig.Tick(dt); return; } float dist = Vector3.Distance(t.position, pl.t.position); rig.far = dist > 45; atkCd -= dt; thinkT -= dt; bool can = !pl.dead && Game.Control; if (thinkT <= 0) { thinkT = Util.Rand(.18f, .28f); bool see = can && dist < (alert ? 60 : 27) && (alert || dist < 9 || Vector3.Dot((pl.t.position - t.position).normalized, Fwd) > .1f) && Sight(Head, pl.Chest); if (see) { seeT += .25f; lastSeen = pl.t.position; sawT = 0; if (!alert && seeT > (dist < 12 ? .3f : .9f)) Alert(true); } else { seeT = Mathf.Max(0, seeT - .1f); } visible = see; if (Game.NoiseAt(t.position) && !alert) Alert(true); } sawT += dt; if (alert && sawT > 22 && dist > 40) { alert = false; st = A.Idle; }
            rig.look = alert && can ? (Vector3?)pl.Head : null; Vector3 want = Vector3.zero;
            switch (st)
            {
                case A.Idle: case A.Patrol: Roam(ref want, dt); break;
                case A.Chase: want = can ? Combat(pl, dist, dt) : Vector3.zero; break;
                case A.Wind: Turn(pl.t.position - t.position, 420, dt); if (Ranged) { rig.Upper("rifle_aim"); rig.pitch = Util.Damp(rig.pitch, Pitch(pl.Chest), 12, dt); if (sT < .55f) Glint(); } if (sT > (foe == Foe.Rifle ? .62f : foe == Foe.Elite ? .5f : foe == Foe.Welder ? .55f : .34f)) { st = A.Attack; sT = 0; burst = foe == Foe.Rifle ? 4 : foe == Foe.Elite ? 2 : 1; burstT = 0; } break;
                case A.Attack: Attack(pl, dist, dt); break;
                case A.Knock: velocity.y -= 21 * dt; Fly(dt); if (grounded && sT > .25f) { if (hp <= 0) Die(); else { st = A.Up; sT = 0; rig.StopAct(.1f); rig.Act("getup_back", .12f, 1.7f); } } rig.Tick(dt); return;
                case A.Up: if (sT > 1.55f) { st = A.Chase; sT = 0; } break;
                case A.Flee: want = Util.Flat(t.position - pl.t.position).normalized * 5.4f; if (sT > 7 || dist > 60) { Remove(); return; } break;
                case A.Leap: Leap(dt); rig.Tick(dt); return;
            }
            Walk(want, dt, 18); float v = Util.Flat(velocity).magnitude; if (st != A.Knock) { if (v > .15f && st != A.Attack && st != A.Wind) Turn(alert && Ranged && visible ? pl.t.position - t.position : velocity, 480, dt); rig.Loco(v, Ranged ? "rifle_idle" : alert ? "idle_shake" : "idle_look"); if (Ranged && alert && visible && st == A.Chase) rig.Upper("rifle_aim"); else if (st != A.Wind && st != A.Attack) { rig.Upper(null); rig.pitch = 0; } } rig.Tick(dt); if (foe == Foe.Elite && Util.Rand(0, 1) < dt * 4 && !rig.far) Fx.Crackle(Chest, .5f, Palette.Rage, 1);
        }
        bool visible; float Pitch(Vector3 p) { Vector3 v = p - Chest; return Mathf.Atan2(v.y, Util.Flat(v).magnitude) * Mathf.Rad2Deg; }
        void Glint() { Vector3 m = Muzzle; if (Util.Rand(0, 1) < .4f) Fx.Emit(B.Flare, m, Vector3.zero, .05f, .35f, .2f, Palette.Rage, Palette.Rage, 3); }
        public Vector3 Muzzle { get { return weapon ? weapon.TransformPoint(Weapons.Tip(foe)) : Chest + Fwd * .6f; } }
        void Roam(ref Vector3 want, float dt)
        {
            wanderT -= dt; if (wanderT < 0) { wanderT = Util.Rand(3, 9); wander = Util.Rand(0, 1) < .55f ? guard + new Vector3(Util.Rand(-5, 5), 0, Util.Rand(-5, 5)) : t.position; if (Util.Rand(0, 1) < .25f && foe != Foe.Welder && !Ranged) rig.Act(Util.Rand(0, 1) < .5f ? "talk1" : "phone", .3f); } Vector3 d = Util.Flat(wander - t.position); if (d.magnitude > .8f) want = d.normalized * 1.35f * speedMul; if (blocked > .5f) { wanderT = 0; blocked = 0; }
        }
        Vector3 Combat(Player pl, float dist, float dt)
        {
            if (raid != null && dist > 11) { Vector3 rd = Util.Flat(raid.Value - t.position); if (rd.magnitude < 3) { Turn(rd, 300, dt); if (!rig.Acting) rig.Act(Util.Rand(0, 1) < .5f ? "punch_r" : "kick", .15f, .9f); return Vector3.zero; } return rd.magnitude < 14 ? rd.normalized * 4 * speedMul : Route(raid.Value, 4.6f * speedMul, dt); }
            Vector3 to = pl.t.position - t.position, f = Util.Flat(to); float fd = f.magnitude; f /= Mathf.Max(.01f, fd); strafeT -= dt; if (strafeT < 0) { strafeT = Util.Rand(.8f, 2.2f); strafe = Util.RandI(-1, 2); } Vector3 side = Vector3.Cross(Vector3.up, f) * strafe; bool high = Mathf.Abs(to.y) > 2.2f; float run = (foe == Foe.Welder ? 2.5f : foe == Foe.Elite ? 5.6f : 5f) * speedMul;
            if (foe == Foe.Elite && atkCd < .3f && (high || dist > 17) && dist < 46 && Util.Rand(0, 1) < dt * 1.3f) { if (StartLeap(pl)) return Vector3.zero; }
            if (Ranged) { if (visible && dist < 34) { if (atkCd <= 0 && Tokens < 2) { Begin(); return Vector3.zero; } return fd < 7 ? (-f + side).normalized * 3 : fd > 21 ? (f + side * .4f).normalized * run : side * 1.7f; } return Route(pl.t.position, run, dt); }
            if (foe == Foe.Welder) { if (visible && dist < 5.2f && atkCd <= 0) { Begin(); return Vector3.zero; } if (visible && dist > 7 && dist < 24 && atkCd <= 0) { Begin(); return Vector3.zero; } return dist < 3 ? Vector3.zero : visible && !high ? f * run : Route(pl.t.position, run, dt); }
            if (high && fd < 20 || pl.state == Player.S.Grind) { if (visible && atkCd <= 0 && dist < 26 && Tokens < 2) { Begin(); return Vector3.zero; } if (fd < 9) return side * 2; return Route(pl.t.position, run, dt); } if (fd < 2.1f) { if (atkCd <= 0 && Tokens < 2) { Begin(); return f * 1.5f; } return (side - f * .6f) * 1.6f; } if (fd < 5.5f && Tokens >= 2) return side * 1.9f; return visible ? f * run : Route(pl.t.position, run, dt);
        }
        void Begin() { st = A.Wind; sT = 0; Tokens++; token = true; if (!Ranged) { if (foe == Foe.Thug) rig.Act(Vector3.Distance(t.position, Game.P.t.position) < 3 ? (Util.Rand(0, 1) < .5f ? "punch_r" : "punch_cross") : "throw", .12f, 1.05f); else rig.Act("cast", .15f, 1); } } bool token; void End(float cd) { if (token) { token = false; Tokens = Mathf.Max(0, Tokens - 1); } st = A.Chase; sT = 0; atkCd = cd; }
        Vector3 Route(Vector3 goal, float run, float dt)
        {
            pathT -= dt; if (path == null || pathT < 0) { pathT = Util.Rand(1.6f, 2.6f); path = Nav.Path(t.position, goal); pi = 0; } if (pi >= path.Count) return Vector3.zero; Vector3 d = Util.Flat(path[pi] - t.position); if (d.magnitude < 2.2f && pi < path.Count - 1) { pi++; d = Util.Flat(path[pi] - t.position); } if (blocked > .45f) { blocked = 0; strafe = Util.Rand(0, 1) < .5f ? 1 : -1; dodge = .6f; } if (dodge > 0) { dodge -= dt; return Vector3.Cross(Vector3.up, d.normalized) * strafe * run; } return d.magnitude < .6f ? Vector3.zero : d.normalized * run;
        }
        float dodge;
        void Attack(Player pl, float dist, float dt)
        {
            if (foe == Foe.Thug)
            {
                if (dist < 3.2f) { if (dist < 2.3f && Vector3.Dot((pl.t.position - t.position).normalized, Fwd) > .2f) { pl.Damage(11 * dmgMul, Fwd, 3, Hurt.Melee, this); Sfx.Play("hit", pl.Chest, .7f, .9f, 30); Fx.Sparks(pl.Chest, -Fwd, 5, 4, Palette.Amber, 3); } End(Util.Rand(.9f, 1.9f)); } else { Throw(pl, true); End(Util.Rand(2.4f, 4)); } return;
            }
            if (Ranged)
            {
                Turn(pl.t.position - t.position, 200, dt); rig.Upper("rifle_aim"); rig.pitch = Util.Damp(rig.pitch, Pitch(pl.Chest), 10, dt); burstT -= dt; if (burstT > 0) return; burstT = foe == Foe.Rifle ? .13f : .34f; burst--; if (foe == Foe.Elite) { Projectiles.Add(Muzzle, (Lead(pl, 30) - Muzzle).normalized * 30, Projectiles.K.Emp, 10 * dmgMul, this); Sfx.Play("stungun", t.position, .7f, 1, 60); } else Shoot(pl, dist); if (burst <= 0) End(Util.Rand(1.3f, 2.8f)); return;
            }
            if (dist < 6) { Sfx.Hold("grind_loop", .25f, .6f); Turn(pl.t.position - t.position, 130, dt); Vector3 m = Muzzle, d = (pl.Chest - m).normalized; d = Vector3.Slerp(Fwd, d, .6f).normalized; for (int i = 0; i < 3; i++) Fx.Emit(B.Glow, m, (d + Fx.RandDir() * .16f) * Util.Rand(8, 12), Util.Rand(.25f, .45f), .18f, .75f, new Color(1, .62f, .25f, .8f), new Color(.9f, .15f, .03f, 0), 3.5f, 1.5f, 2); Fx.Sparks(m, d, 1, 9, Palette.Amber, 6); burstT -= dt; if (burstT <= 0) { burstT = .2f; if (dist < 5 && Vector3.Dot(d, (pl.Chest - m).normalized) > .86f) pl.Damage(4.5f * dmgMul, d, 0, Hurt.Fire, this); } if (sT > 2.2f) End(Util.Rand(1.2f, 2.2f)); } else { Throw(pl, false); End(Util.Rand(2.6f, 4.2f)); }
        }
        Vector3 Lead(Player pl, float sp) { return pl.Chest + pl.velocity * Mathf.Min(.9f, Vector3.Distance(pl.Chest, Muzzle) / sp) * .75f; }
        void Throw(Player pl, bool fire) { Vector3 a = rig.HandPos(true), d = Lead(pl, 15) - a; float ft = Mathf.Clamp(Util.Flat(d).magnitude / 14, .5f, 2.2f); Vector3 v = d / ft + Vector3.up * 8.5f * ft; Projectiles.Add(a, v, fire ? Projectiles.K.Molotov : Projectiles.K.Arc, 16 * dmgMul, this); Sfx.Play("whoosh", a, .5f, .8f, 30); }
        void Shoot(Player pl, float dist)
        {
            Vector3 m = Muzzle, aim = pl.Chest; float sp = Util.Flat(pl.velocity).magnitude, sprd = .018f + sp * .0042f + (pl.state == Player.S.Ground ? 0 : .02f); Vector3 d = ((aim - m).normalized + Fx.RandDir() * sprd * Util.Rand(.3f, 1.6f)).normalized; RaycastHit h; float max = 80; bool w = Physics.Raycast(m, d, out h, max, Layers.World); if (w) max = h.distance; Actor a; float s; Vector3 end = m + d * max; if (RayActor(m, d, max, this, 0, out a, out s) && a.side != Side.Gang) { end = m + d * s; a.Damage((a.side == Side.Civ ? 14 : 5.2f) * dmgMul, d, 1, Hurt.Gun, this); } else if (w) Fx.Sparks(h.point, h.normal, 4, 4, Palette.Amber, 3);
            Fx.Emit(B.Glow, m, d * 2, .05f, .5f, .7f, new Color(1, .8f, .5f, 1), new Color(1, .5f, .2f, 0), 5); Fx.Light(m, new Color(1, .75f, .45f), 40, 9, .07f); Vector3 mid = m + d * Mathf.Min(6, max * .4f); Fx.Emit(B.Spark, mid, d * 130, Mathf.Min(.12f, max / 130f), .035f, .03f, new Color(1, .8f, .5f, 1), new Color(1, .7f, .4f, .5f), 5, 0, 0, 0, .012f); Sfx.Play("gun", m, .55f, Util.Rand(.93f, 1.07f), 90); if (!w && (end - pl.Head).magnitude < 3) Sfx.Play("whoosh", pl.Head, .2f, 2, 8);
        }
        bool StartLeap(Player pl) { Vector3 g = pl.t.position + Quaternion.Euler(0, Util.Rand(0, 360), 0) * Vector3.forward * Util.Rand(3.5f, 6); RaycastHit h; if (!Physics.Raycast(g + Vector3.up * 4, Vector3.down, out h, 7, Layers.World) || h.normal.y < .7f || Mathf.Abs(h.point.y - pl.t.position.y) > 2) return false; leapA = t.position; leapB = h.point; leapT = 0; st = A.Leap; sT = 0; rig.StopAct(.05f); Fx.Smoke(t.position, 6, .6f, new Color(.6f, .55f, .5f, .4f), .6f, 1); Fx.Flash(Chest, 1.6f, Palette.Rage); Sfx.Play("whoosh", t.position, .9f, .7f, 60); return true; }
        void Leap(float dt) { float d = Mathf.Clamp(Vector3.Distance(leapA, leapB) / 19, .5f, 1.6f); leapT += dt / d; float k = Mathf.Clamp01(leapT); Vector3 p = Vector3.Lerp(leapA, leapB, k); p.y += Mathf.Sin(k * Mathf.PI) * (3 + Mathf.Abs(leapB.y - leapA.y) * .35f); t.position = p; Turn(leapB - leapA, 900, dt); rig.Play(k < .4f ? "jump" : "fall", .1f); if (Util.Rand(0, 1) < .5f) Fx.Bolt(p + Vector3.up, p + Vector3.up + Fx.RandDir(), .04f, Palette.Rage, .12f, .3f, false); if (k >= 1) { t.position = leapB; velocity = Vector3.zero; grounded = true; st = A.Chase; sT = 0; atkCd = .5f; rig.Act("land", .05f, 1.4f); Fx.Ring(leapB + Vector3.up * .05f, .3f, 2.6f, Palette.Rage, .4f); Sfx.Play("land", leapB, .8f, .8f, 40); } }
        void Fly(float dt) { Vector3 m = velocity * dt, p = t.position; float l = m.magnitude; RaycastHit h; if (l > 1e-4f && Physics.SphereCast(p + Vector3.up * .8f, .3f, m / l, out h, l, Layers.World) && h.normal.y < .5f) { float imp = -Vector3.Dot(velocity, h.normal); velocity = Vector3.Reflect(velocity, h.normal) * .25f; if (imp > 9) { Hurt2(imp * 1.6f); Fx.Smoke(h.point, 3, .5f, new Color(.7f, .65f, .6f, .4f), .3f, .8f); Sfx.Play("hit", p, .8f, .7f, 40); } m = velocity * dt; } p += m; if (velocity.y <= 0 && Physics.Raycast(p + Vector3.up * .8f, Vector3.down, out h, .85f, Layers.World)) { p.y = h.point.y; grounded = true; velocity = Vector3.MoveTowards(Util.Flat(velocity), Vector3.zero, 22 * dt); } else grounded = false; if (p.y < -.5f) { p.y = -.5f; hp = 0; Fx.Smoke(p, 6, .8f, new Color(.7f, .8f, .9f, .5f), 2, 1); grounded = true; } t.position = p; }
        void Hurt2(float d) { hp -= d; showHp = 4; flash = .8f; }
        public override void Damage(float d, Vector3 dir, float knock, Hurt k, Actor src)
        {
            if (dead) return; if (src != null && src.side == Side.Player) Alert(true); if (foe == Foe.Welder) { knock *= .4f; if (k == Hurt.Bolt && Vector3.Dot(dir, Fwd) < -.3f) d *= .7f; } if (foe == Foe.Elite) knock *= .7f; hp -= d; showHp = 5; flash = .9f; rig.Hit(dir, Mathf.Clamp(d / 22, .35f, 1)); Fx.Crackle(Chest, .6f, src != null && src.side == Side.Player ? Karma.Col : Palette.Amber, 1); if (src != null && src.side == Side.Player) { Game.I.Hud.HitMark(hp <= 0, d, Chest); }
            if (st == A.Leap && knock > 3) { velocity = Vector3.zero; } if (hp <= 0 || knock > 6.5f || !grounded) { if (token) { token = false; Tokens = Mathf.Max(0, Tokens - 1); } if (knock > 4.5f) { st = A.Knock; sT = 0; velocity = dir * knock * .85f + Vector3.up * knock * .32f; grounded = false; rig.StopAct(.02f); rig.Upper(null); rig.Act("die_back", .08f, 1.15f, false, true); Turn(-dir, 9999, 1); if (hp <= 0) Count(src); return; } if (hp <= 0) { Count(src); Die(); return; } } if (st == A.Wind && d > 12 && foe != Foe.Welder) { End(.8f); rig.StopAct(.1f); }
        }
        bool counted; void Count(Actor src) { if (counted) return; counted = true; bool pl = src != null && src.side == Side.Player; if (pl) { Game.P.OnKill(this); Stats.Xp(foe == Foe.Thug ? 12 : foe == Foe.Rifle ? 14 : foe == Foe.Welder ? 34 : foe == Foe.Elite ? 40 : 300, label); } Game.I.Pop.OnEnemyDown(this); Game.I.Quests.OnEnemyDown(this); }
        void Die() { if (dead) return; if (token) { token = false; Tokens = Mathf.Max(0, Tokens - 1); } Count(null); dead = true; st = A.Dead; deadT = 0; rig.Upper(null); rig.pitch = 0; if (rig.ActName != "die_back") rig.Act(Util.Rand(0, 1) < .5f ? "die_back" : "die_front", .12f, 1.1f, false, true); if (foe != Foe.Boss && Util.Rand(0, 1) < .35f) Orbs.Drop(Chest, foe == Foe.Welder ? 3 : 1); }
        void DeadTick(float dt) { deadT += dt; velocity.y -= 21 * dt; if (!grounded) Fly(dt); if (foe == Foe.Boss) return; float k = (deadT - 5) / 1.5f; if (k > 0) { rig.SetCol("_VeinCol", Karma.Col * 3); rig.Set("_Dissolve", Mathf.Clamp01(k)); if (Util.Rand(0, 1) < .3f) Fx.Emit(B.Glow, t.position + Vector3.up * .2f + Fx.RandDir() * .6f, Vector3.up * 1.5f, .6f, .12f, .02f, Karma.Col, Util.A(Karma.Col, 0), 3); } if (k > 1) Remove(); }
        public override void Remove() { if (token) { token = false; Tokens = Mathf.Max(0, Tokens - 1); } base.Remove(); }
        public void Flee() { if (dead) return; End(9); st = A.Flee; sT = 0; }
    }

    /// <summary>Hand-held props, built from the same mesh writer as the city.</summary>
    public static class Weapons
    {
        static readonly Dictionary<Foe, List<KeyValuePair<Mesh, M>>> cache = new Dictionary<Foe, List<KeyValuePair<Mesh, M>>>();
        public static Vector3 Tip(Foe f) { return f == Foe.Rifle || f == Foe.Elite ? new Vector3(0, .05f, .62f) : f == Foe.Welder ? new Vector3(0, .02f, .55f) : new Vector3(0, 0, .7f); }
        static List<KeyValuePair<Mesh, M>> Build(Foe f)
        {
            List<KeyValuePair<Mesh, M>> l; if (cache.TryGetValue(f, out l) && l[0].Key) return l; var m = new MeshB { solid = false }; m.At(Vector3.zero); Quaternion q = Quaternion.identity; Color dk = Util.Hex("23272B"), gr = Util.Hex("5C6368");
            if (f == Foe.Rifle || f == Foe.Elite) { m.Tint(dk); m.Box(M.Metal, new Vector3(0, .05f, .12f), new Vector3(.05f, .08f, .42f), q, 1); m.Tint(gr); m.Cyl(M.Metal, new Vector3(0, .06f, .3f), .013f, .013f, .32f, 8, 1, true, false, Quaternion.Euler(90, 0, 0)); m.Tint(dk); m.Box(M.Metal, new Vector3(0, .055f, .4f), new Vector3(.045f, .05f, .16f), q, 1); m.Box(M.Metal, new Vector3(0, -.05f, 0), new Vector3(.035f, .14f, .05f), Quaternion.Euler(18, 0, 0), 1); m.Box(M.Metal, new Vector3(0, -.06f, .17f), new Vector3(.03f, .2f, .06f), Quaternion.Euler(-14, 0, 0), 1); m.Tint(f == Foe.Elite ? Util.Hex("7A2A22") : Util.Hex("6A4A30")); m.Box(M.Wood, new Vector3(0, .02f, -.2f), new Vector3(.04f, .11f, .24f), Quaternion.Euler(-6, 0, 0), 1); m.Tint(dk); m.Box(M.Metal, new Vector3(0, .115f, .1f), new Vector3(.03f, .035f, .13f), q, 1); }
            else if (f == Foe.Welder) { m.Tint(gr); m.Cyl(M.Metal, new Vector3(0, 0, -.12f), .03f, .026f, .5f, 10, 1, true, false, Quaternion.Euler(90, 0, 0)); m.Tint(Util.Hex("B8723A")); m.Cyl(M.Metal, new Vector3(0, 0, .36f), .026f, .012f, .17f, 10, 1, true, false, Quaternion.Euler(74, 0, 0)); m.Tint(Util.Hex("A8382A")); m.Box(M.Metal, new Vector3(0, -.05f, .02f), new Vector3(.03f, .09f, .1f), q, 1); }
            else if (f == Foe.Thug) { m.Tint(Util.Hex("8A8F93")); m.Cyl(M.Metal, new Vector3(0, 0, -.14f), .022f, .024f, .86f, 10, 1, true, false, Quaternion.Euler(90, 0, 0)); m.Tint(Util.Hex("B04A30")); for (int k = 0; k < 5; k++) m.Cyl(M.Plaster, new Vector3(0, 0, .42f + k * .055f), .034f, .034f, .03f, 10, 1, true, false, Quaternion.Euler(90, 0, 0)); m.Tint(dk); m.Cyl(M.Metal, new Vector3(0, 0, .7f), .04f, .034f, .09f, 8, 1, true, false, Quaternion.Euler(90, 0, 0)); }
            else { m.Tint(dk); for (int k = 0; k < 14; k++) { float a = k * Mathf.PI / 7; m.Tint(k % 2 == 0 ? Util.Hex("B5532E") : dk); m.Beam(M.Metal, new Vector3(Mathf.Cos(a) * .3f, Mathf.Sin(a) * .3f, .1f), new Vector3(Mathf.Cos(a + .45f) * .3f, Mathf.Sin(a + .45f) * .3f, .1f), .07f, .16f, 1); } m.Tint(gr); m.Cyl(M.Metal, new Vector3(0, 0, .02f), .13f, .13f, .16f, 14, 1, true, false, Quaternion.Euler(90, 0, 0)); m.Beam(M.Metal, new Vector3(-.3f, 0, .1f), new Vector3(.3f, 0, .1f), .04f, .04f, 1); m.Beam(M.Metal, new Vector3(0, -.3f, .1f), new Vector3(0, .3f, .1f), .04f, .04f, 1); }
            l = new List<KeyValuePair<Mesh, M>>(); foreach (var c in m.cells.Values) for (int i = 0; i < (int)M.COUNT; i++) if (c.main[i] != null) l.Add(new KeyValuePair<Mesh, M>(c.main[i].ToMesh("silah"), (M)i)); cache[f] = l; return l;
        }
        public static Vector3 GripPos = new Vector3(-.085f, .025f, 0); public static Quaternion GripRot = Quaternion.Euler(0, -90, 90);
        public static Transform Attach(Rig r, Foe f) { var g = new GameObject("Silah").transform; g.SetParent(r.b[r.handR], false); g.localPosition = GripPos; g.localRotation = GripRot; foreach (var p in Build(f)) { var o = new GameObject("parca"); o.transform.SetParent(g, false); o.AddComponent<MeshFilter>().sharedMesh = p.Key; o.AddComponent<MeshRenderer>().sharedMaterial = Res.City(p.Value); } return g; }
    }

    /// <summary>Thrown and fired things that travel: EMP bolts, molotovs, arc grenades, the boss' cable reel.</summary>
    public static class Projectiles
    {
        public enum K { Emp, Molotov, Arc, Reel } class P { public Vector3 p, v; public K k; public float t, dmg; public Actor src; } class Pool { public Vector3 p; public float t, tick; } static readonly List<P> ps = new List<P>(); static readonly List<Pool> fires = new List<Pool>();
        public static void Add(Vector3 p, Vector3 v, K k, float dmg, Actor src) { ps.Add(new P { p = p, v = v, k = k, dmg = dmg, src = src, t = 6 }); }
        public static void Clear() { ps.Clear(); fires.Clear(); }
        public static void Tick(float dt)
        {
            for (int i = ps.Count - 1; i >= 0; i--)
            {
                var s = ps[i]; s.t -= dt; if (s.k != K.Emp && s.k != K.Reel) s.v.y -= 17 * dt; Vector3 d = s.v * dt; float l = d.magnitude; RaycastHit h; Actor a; float q; bool end = s.t <= 0; Vector3 at = s.p + d; if (Actor.RayActor(s.p, d / Mathf.Max(1e-5f, l), l, s.src, .12f, out a, out q) && a.side != Side.Gang) { end = true; at = s.p + d / l * q; a.Damage(s.dmg * (s.k == K.Emp ? 1 : .6f), d / l, s.k == K.Reel ? 12 : 2, Hurt.Gun, s.src); if (s.k == K.Emp && a.side == Side.Player) Game.P.energy = Mathf.Max(0, Game.P.energy - 14); } else if (Physics.Raycast(s.p, d / Mathf.Max(1e-5f, l), out h, l + .05f, Layers.World)) { end = true; at = h.point; } s.p = at;
                Color c = s.k == K.Molotov ? new Color(1, .5f, .15f) : s.k == K.Reel ? Palette.Amber : Palette.Rage; Fx.Emit(B.Glow, s.p, Vector3.zero, .12f, s.k == K.Reel ? 1.2f : .45f, .1f, c, Util.A(c, 0), 3.5f); if (s.k != K.Molotov) Fx.Crackle(s.p, .3f, c, .5f); if (!end) continue; ps.RemoveAt(i);
                if (s.k == K.Molotov) { Fx.Explosion(at, 1.6f, new Color(1, .55f, .2f), true); Sfx.Play("explosion", at, .6f, 1.4f, 60); if (fires.Count > 8) fires.RemoveAt(0); fires.Add(new Pool { p = at, t = 6 }); } else if (s.k == K.Arc || s.k == K.Reel) { Fx.Explosion(at, 2.6f, c, s.k == K.Reel); Sfx.Play("explosion", at, .8f, 1.1f, 80); Actor.Area(at, 4, s.dmg, 8, Hurt.Fire, s.src); } else { Fx.Flash(at, 1, c); Fx.Sparks(at, -d.normalized, 8, 6, c); Sfx.Play("bolt3", at, .4f, 1.3f, 30); }
            }
            for (int i = fires.Count - 1; i >= 0; i--) { var f = fires[i]; f.t -= dt; f.tick -= dt; if (Util.Rand(0, 1) < dt * 40) Fx.Emit(B.Glow, f.p + new Vector3(Util.Rand(-1.1f, 1.1f), .1f, Util.Rand(-1.1f, 1.1f)), Vector3.up * Util.Rand(1, 2.4f), Util.Rand(.3f, .7f), .5f, .12f, new Color(1, .55f, .18f, .8f), new Color(.9f, .1f, .02f, 0), 2.6f); if (Util.Rand(0, 1) < dt * 5) Fx.Smoke(f.p + Vector3.up, 1, .5f, new Color(.1f, .09f, .09f, .4f), 2, 1.8f, .5f); if (f.tick <= 0) { f.tick = .4f; foreach (var a in new List<Actor>(Actor.All)) if (a.side != Side.Gang && Vector3.Distance(a.t.position, f.p) < 1.7f) a.Damage(5, Vector3.zero, 0, Hurt.Fire, null); } if (f.t <= 0) fires.RemoveAt(i); }
        }
    }

    /// <summary>Energy shards left by enemies; fly to Murdoc when close.</summary>
    public static class Orbs
    {
        class O { public Vector3 p, v; public float t; } static readonly List<O> os = new List<O>(); public static void Clear() { os.Clear(); }
        public static void Drop(Vector3 p, int n) { for (int i = 0; i < n; i++) os.Add(new O { p = p, v = Fx.RandDir() * 2 + Vector3.up * 3, t = 14 }); }
        public static void Tick(float dt) { for (int i = os.Count - 1; i >= 0; i--) { var o = os[i]; o.t -= dt; Vector3 d = Game.P.Chest - o.p; float l = d.magnitude; if (l < 6) o.v = Vector3.Lerp(o.v, d / l * 15, dt * 8); else { o.v.y -= 9 * dt; RaycastHit h; if (Physics.Raycast(o.p, Vector3.down, out h, .5f, Layers.World)) { o.v = Vector3.zero; o.p.y = h.point.y + .5f + Mathf.Sin(o.t * 3) * .05f; } } o.p += o.v * dt; Fx.Emit(B.Glow, o.p, Vector3.zero, .05f, .42f, .4f, Palette.Volt, Palette.Volt, 3); Fx.Crackle(o.p, .22f, Palette.Volt, .3f); if (l < .8f) { Game.P.energy = Mathf.Min(Game.P.Cap, Game.P.energy + 16); Game.P.hp = Mathf.Min(Game.P.maxHp, Game.P.hp + 8); Sfx.Play("blip2", o.p, .5f, 1.3f, 20); os.RemoveAt(i); } else if (o.t <= 0) os.RemoveAt(i); } }
    }
}
