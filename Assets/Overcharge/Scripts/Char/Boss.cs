using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    /// <summary>
    /// Makara: ceramic armour shrugs off electricity until it cracks. Shock blasts, grenades, thunder drops and overcharge
    /// break the insulation; a missed reel slam does too. Then there are a few seconds to strike.
    /// </summary>
    public class Boss : Enemy
    {
        public float armor = 100, exposed; public int phase = 1; enum M2 { Walk, Whip, Reel, Slam, Wave, Rush, Stun } M2 m = M2.Walk; float mt, cd = 2.5f, waveR = -1; Vector3 waveC, rushDir, slamA, slamB; bool waveHit, hitDone; readonly Vector3 arena; int combo; float taunt = 9;
        static readonly string[] Taunts = { "Kablonun ucu bende, elektrikçi!", "Seramik bu. Çatlamaz.", "Şehir bana borçlu!", "Karanlık herkese yakışır." };
        public Boss(Vector3 p, float y, Vector3 arenaC) : base(Foe.Boss, p, y) { arena = arenaC; maxHp = hp = 1000 + Stats.level * 45; label = "MAKARA"; alert = true; radius = .55f; quest = true; rig.Set("_Rim", 1.2f); }
        /// <summary>A second attempt starts close to where the last one ended, so a defeat costs time and not the whole fight.</summary>
        public void Resume(float k) { hp = maxHp * k; phase = k < .33f ? 3 : k < .66f ? 2 : 1; }
        float Speed { get { return 1 + (phase - 1) * .16f; } }
        public override void Tick(float dt)
        {
            Tint(dt); mt += dt; cd -= dt; taunt -= dt; exposed -= dt; showHp = 0; var pl = Game.P; if (dead) { rig.Tick(dt); return; } Wave(dt); if (!Game.Control || pl.dead) { rig.Loco(0, "idle_look"); rig.Upper(null); Walk(Vector3.zero, dt); rig.Tick(dt); return; }
            Vector3 to = pl.t.position - t.position, f = Util.Flat(to); float d = f.magnitude; f /= Mathf.Max(.01f, d); rig.look = pl.Head; Vector3 want = Vector3.zero; rig.SetCol("_VeinCol", (exposed > 0 ? Karma.Col : Palette.Amber) * 3); rig.Set("_Veins", exposed > 0 ? 1.8f + Mathf.Sin(Time.time * 20) * .5f : (100 - armor) * .012f); if (exposed > 0) Fx.Crackle(Chest, .8f, Karma.Col, .5f); if (taunt < 0) { taunt = Util.Rand(12, 20); Game.I.Hud.Sub("Makara", Util.Pick(Taunts), 2.6f, false, 0); }
            switch (m)
            {
                case M2.Walk: { Turn(to, 200 * Speed, dt); if (d > 3.4f) want = f * (d > 14 ? 4.4f : 2.7f) * Speed; if (Util.FlatDist(t.position, arena) > 30) want = Util.Flat(arena - t.position).normalized * 4; if (cd <= 0) Pick(d, Mathf.Abs(to.y)); break; }
                case M2.Whip: Turn(to, mt < .6f ? 260 : 40, dt); if (mt > .62f && !hitDone) { hitDone = true; WhipHit(pl); } if (mt > 1.15f) { if (phase >= 2 && combo < phase - 1) { combo++; mt = 0; hitDone = false; rig.Act(combo % 2 == 0 ? "punch_r" : "punch_cross", .08f, 1.1f); } else Done(1.3f); } break;
                case M2.Reel: Turn(to, 300, dt); if (mt > .68f && !hitDone) { hitDone = true; int n = phase == 3 ? 3 : phase == 2 ? 2 : 1; for (int i = 0; i < n; i++) { Vector3 a = rig.HandPos(true) + Fwd * .4f, v = (pl.Chest + pl.velocity * .35f - a).normalized; v = Quaternion.AngleAxis((i - (n - 1) * .5f) * 11, Vector3.up) * v; Projectiles.Add(a, v * 25, Projectiles.K.Reel, 24, this); } Sfx.Play("stungun", t.position, 1, .7f, 80); } if (mt > 1.3f) Done(1.5f); break;
                case M2.Slam: { float k = Mathf.Clamp01(mt / .95f); if (mt < .35f) { Turn(slamB - t.position, 700, dt); rig.Play("jump", .1f); } else if (k < 1) { float u = (mt - .35f) / .6f; Vector3 p = Vector3.Lerp(slamA, slamB, u); p.y += Mathf.Sin(u * Mathf.PI) * 5.5f; t.position = p; rig.Play("fall", .1f); rig.Tick(dt); return; } else if (!hitDone) { hitDone = true; t.position = slamB; velocity = Vector3.zero; grounded = true; rig.Act("slam_land", .04f, 1); Fx.Explosion(slamB + Vector3.up * .4f, 3.4f, Palette.Amber, true); Fx.Scorch(slamB, Vector3.up, 3); Sfx.Play("slam", slamB, 1, .8f, 100); Cam.Shake(slamB, .9f, 40); StartWave(slamB); if (Vector3.Distance(pl.t.position, slamB) < 4.2f) pl.Damage(30, Util.Flat(pl.t.position - slamB).normalized, 11, Hurt.Slam, this); else if (Util.Rand(0, 1) < .6f) Crack(30, "Zemine saplandı!"); } if (mt > 2.1f) Done(1.2f); break; }
                case M2.Wave: if (mt > .75f && !hitDone) { hitDone = true; StartWave(t.position); Sfx.Play("blast", t.position, 1, .7f, 90); } if (mt > 1.5f) Done(1.2f); break;
                case M2.Rush: { if (mt < .55f) { Turn(to, 300, dt); rushDir = Fwd; rig.Set("_Rim", 3); } else { want = rushDir * 15 * Speed; if (!hitDone && Vector3.Distance(pl.t.position, t.position) < 1.7f) { hitDone = true; pl.Damage(26, rushDir, 14, Hurt.Melee, this); Sfx.Play("hit", t.position, 1, .7f, 40); } if (blocked > .12f) { blocked = 0; Crack(45, "Duvara tosladı!"); Cam.Shake(t.position, .8f, 40); Fx.Smoke(t.position + Vector3.up, 8, .8f, new Color(.7f, .65f, .6f, .5f), .5f, 1); Done(2.6f); m = M2.Stun; mt = 0; rig.Act("listen_angry", .1f, .8f); } if (mt > 1.5f) Done(1.6f); } break; }
                case M2.Stun: if (mt > 2.4f) Done(.6f); break;
            }
            Walk(want, dt, m == M2.Rush ? 60 : 16); rig.Loco(Util.Flat(velocity).magnitude, "idle_look"); if (m != M2.Rush) rig.Set("_Rim", 1.2f); rig.Tick(dt);
        }
        void Done(float c) { m = M2.Walk; mt = 0; cd = c / Speed * Util.Rand(.8f, 1.2f); combo = 0; }
        void Pick(float d, float dy) { mt = 0; hitDone = false; float r = Util.Rand(0, 1); blocked = 0; if (dy > 3 || d > 22) { if (r < .55f) { m = M2.Reel; rig.Act("throw", .1f, 1.05f); } else Leap(); return; } if (d < 7.5f && r < .5f) { m = M2.Whip; rig.Act("punch_r", .1f, .95f); } else if (r < .66f) { m = M2.Reel; rig.Act("throw", .1f, 1.05f); } else if (r < .8f) Leap(); else if (r < .9f || phase == 1) { m = M2.Wave; rig.Act("overcharge", .1f, 1.5f); } else { m = M2.Rush; rig.Act("listen_angry", .1f, 1.3f); } }
        void Leap() { Vector3 g = Game.P.t.position + Game.P.velocity * .4f; if (Util.FlatDist(g, arena) > 34) g = arena + Util.Flat(g - arena).normalized * 30; RaycastHit h; if (!Physics.Raycast(g + Vector3.up * 3, Vector3.down, out h, 14, Layers.World)) { Done(.5f); return; } m = M2.Slam; slamA = t.position; slamB = h.point; Sfx.Play("whoosh", t.position, 1, .6f, 60); Fx.Ring(slamB + Vector3.up * .08f, 4.2f, 3.6f, Palette.Amber, .95f, 2); }
        void WhipHit(Player pl) { Vector3 a = rig.HandPos(true), e = pl.Chest - a; float l = Mathf.Min(8.5f, e.magnitude); Vector3 tip = a + (Fwd * .4f + e.normalized * .6f).normalized * 8.5f; for (int i = 0; i < 3; i++) Fx.Bolt(a, tip + Fx.RandDir() * .5f, .12f, Palette.Amber, .25f, .13f); Sfx.Play("bolt3", a, 1, .7f, 70); Fx.Flash(tip, 1.2f, Palette.Amber); if (e.magnitude < 9 && Vector3.Dot(e.normalized, Fwd) > .55f) pl.Damage(17, Fwd, 6, Hurt.Melee, this); }
        void StartWave(Vector3 c) { waveC = c; waveR = 1; waveHit = false; Fx.Ring(c + Vector3.up * .12f, 1, 24, Palette.Amber, 1.15f, 3); }
        void Wave(float dt) { if (waveR < 0) return; waveR += 20 * dt; if (waveR > 24) { waveR = -1; return; } if (Util.Rand(0, 1) < .8f) { float a = Util.Rand(0, 6.28f); Vector3 q = waveC + new Vector3(Mathf.Cos(a), .02f, Mathf.Sin(a)) * waveR; Fx.Bolt(q, q + new Vector3(-Mathf.Sin(a), .25f, Mathf.Cos(a)) * 2, .06f, Palette.Amber, .14f, .3f, false); } var p = Game.P; float d = Util.FlatDist(p.t.position, waveC); if (!waveHit && Mathf.Abs(d - waveR) < 1.1f && p.grounded && Mathf.Abs(p.t.position.y - waveC.y) < 1.2f) { waveHit = true; p.Damage(18, Util.Flat(p.t.position - waveC).normalized, 9, Hurt.Slam, this); } }
        void Crack(float a, string why) { if (exposed > 0) return; armor -= a; if (armor > 0) { if (why != "") Game.I.Hud.Toast(why + "  Yalıtım %" + Mathf.RoundToInt(armor), Palette.Amber); return; } armor = 100; exposed = 6.5f; Orbs.Drop(Chest, 4); Game.I.Hud.QuestBanner("YALITIM ÇATLADI", "Şimdi vur", Palette.Volt, "", 1.8f); Fx.Explosion(Chest, 2.6f, Karma.Col); Sfx.Play("explosion", t.position, 1, 1.3f, 80); Game.Slow(.35f, .5f); m = M2.Stun; mt = 0; rig.Act("listen_angry", .08f, .7f); }
        public override void Damage(float d, Vector3 dir, float knock, Hurt k, Actor src)
        {
            if (dead || src == null || src.side != Side.Player) return; bool ov = Game.P.over > 0; if (exposed <= 0) { Crack(k == Hurt.Blast ? 24 : k == Hurt.Slam ? 34 : k == Hurt.Melee ? 5 : ov ? 5 : 1.1f, ""); d *= ov ? .5f : .13f; Fx.Sparks(Chest - dir * .4f, -dir, 5, 5, Palette.Amber, 4); } else d *= 1.25f; hp -= d; flash = exposed > 0 ? .9f : .3f; rig.Hit(dir, exposed > 0 ? .6f : .2f); Game.I.Hud.HitMark(false, d, Chest); int np = hp < maxHp * .33f ? 3 : hp < maxHp * .66f ? 2 : 1; if (np > phase) { phase = np; Adds(); Game.I.Hud.Sub("Makara", np == 2 ? "Çocuklar! Kabloları getirin!" : "Yeter! Şehri de seni de karartacağım!", 3); Atmosphere.I.stormTarget = np == 3 ? 1 : .6f; }
            if (hp <= 0) { hp = 0; dead = true; st = A.Dead; rig.Upper(null); rig.StopAct(.05f); rig.Act("die_back", .1f, .8f, false, true); Game.P.OnKill(this); Stats.Xp(400, "Makara"); Story.BossDown(); }
        }
        void Adds() { var l = Game.I.Pop.Gang(Population.Free(arena + new Vector3(-10, 0, 8), arena), 2 + phase, .6f, true, 5); foreach (var e in l) { e.Alert(false); Story.foes.Add(e); } }
    }
}
