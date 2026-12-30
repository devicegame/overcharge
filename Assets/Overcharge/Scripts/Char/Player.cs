using System;
using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    /// <summary>Murdoc: traversal state machine (run, climb anywhere, mantle, glide, cable grind, thunder drop).</summary>
    public partial class Player : Actor
    {
        public enum S { Ground, Air, Glide, Climb, Mantle, Grind, Slam, Roll, Drain, Down, Locked }
        public S state = S.Ground; public CharacterController cc; public float turnRate, energy = 60, overMeter, over; public bool aiming; public Cable cable; float along, gdir, gspeed, stT, air0, coyote, jumpBuf, glideLock, climbLock, grindLock, rollCd, peakY, stepT, invuln, regenT; Vector3 wallN, mFrom, mTo, mMid, rollDir; float mT, mDur; Fx.Trail trL, trR; public Action<string> Event; float landT; public float waterT;
        public Player(Vector3 p, float y)
        {
            side = Side.Player; label = "Murdoc"; Make("murdoc", p, y, true); t.gameObject.layer = Layers.CharLayer; cc = t.gameObject.AddComponent<CharacterController>(); cc.height = 1.78f; cc.radius = .3f; cc.center = new Vector3(0, .93f, 0); cc.stepOffset = .42f; cc.slopeLimit = 55; cc.skinWidth = .03f; cc.minMoveDistance = 0; maxHp = hp = Stats.MaxHp; rig.feet = true; rig.Play("idle_breathe", 0);
        }
        public void Teleport(Vector3 p, float y) { cc.enabled = false; t.position = p; yaw = y; t.rotation = Quaternion.Euler(0, y, 0); cc.enabled = true; velocity = Vector3.zero; Set(S.Ground); peakY = p.y; }
        public void Set(S s) { if (state == s) return; if (state == S.Grind && trL != null) { trL.dead = trR.dead = true; trL = trR = null; cable = null; } if (state == S.Glide && trL != null) { trL.dead = trR.dead = true; trL = trR = null; } if ((state == S.Climb || state == S.Mantle) && s != S.Climb) { t.rotation = Quaternion.Euler(0, yaw, 0); } state = s; stT = 0; if (s == S.Climb || s == S.Glide || s == S.Grind || s == S.Air) rig.StopAct(.12f); rig.feet = s == S.Ground; if (s == S.Glide || s == S.Grind) { trL = Fx.NewTrail(.09f, s == S.Grind ? .5f : .32f, Karma.Col, 5); trR = Fx.NewTrail(.09f, s == S.Grind ? .5f : .32f, Karma.Col, 5); } }
        bool Ctl { get { return !dead && state != S.Locked && Game.Control; } }
        Vector3 Wish() { if (!Ctl) return Vector3.zero; Vector2 m = Vector2.ClampMagnitude(GameInput.Move, 1); return Cam.FlatForward * m.y + Cam.FlatRight * m.x; }
        void Move(Vector3 d) { if (cc.enabled) cc.Move(d); }

        public override void Tick(float dt)
        {
            Tint(dt); stT += dt; coyote -= dt; jumpBuf -= dt; glideLock -= dt; climbLock -= dt; grindLock -= dt; rollCd -= dt; invuln -= dt; landT -= dt; float y0 = yaw; maxHp = Stats.MaxHp; if (Ctl && GameInput.Jump) jumpBuf = .16f; Vector3 w = Wish(); aiming = Ctl && GameInput.Aim && (state == S.Ground || state == S.Air || state == S.Glide || state == S.Grind);
            switch (state) { case S.Ground: Ground(w, dt); break; case S.Air: Air(w, dt); break; case S.Glide: Glide(w, dt); break; case S.Climb: Climb(dt); break; case S.Mantle: Mantle(dt); break; case S.Grind: Grind(w, dt); break; case S.Slam: Slam(dt); break; case S.Roll: Roll(dt); break; case S.Drain: velocity = Vector3.zero; if (!cc.isGrounded) Move(Vector3.down * 4 * dt); break; case S.Down: case S.Locked: velocity = new Vector3(0, velocity.y - 20 * dt, 0); if (cc.enabled) { cc.Move(velocity * dt); if (cc.isGrounded) velocity.y = -1; } break; }
            turnRate = Util.Damp(turnRate, dt > 0 ? Mathf.DeltaAngle(y0, yaw) / dt : 0, 8, dt); Powers(dt); Animate(w, dt); rig.Tick(dt); if (!dead) { regenT -= dt; if (regenT < 0 && hp < maxHp) hp = Mathf.Min(maxHp, hp + maxHp * .09f * dt); } Water(dt); if (t.position.y < -30) Teleport(City.NearestStreet(t.position), yaw);
        }
        // ---------------------------------------------------------------- ground / air
        void Ground(Vector3 w, float dt)
        {
            grounded = true; bool sprint = Ctl && GameInput.Sprint && !aiming && w.sqrMagnitude > .3f; float max = (aiming ? 2.6f : sprint ? 8.6f : 5f) * (over > 0 ? 1.18f : 1); if (landT > 0) max *= .55f; Vector3 v = Util.Flat(velocity), want = w * max; if (Game.StoryWalk) want = w * 1.5f; v = Vector3.MoveTowards(v, want, (want.sqrMagnitude > v.sqrMagnitude ? 26 : 34) * dt); if (aiming || attackT > 0) Turn(Cam.FlatForward, 900, dt); else if (w.sqrMagnitude > .02f) Turn(w, sprint ? 520 : 760, dt);
            velocity = new Vector3(v.x, -5f, v.z); Move(velocity * dt); velocity.y = 0; if (cc.isGrounded) { coyote = .13f; peakY = t.position.y; } else if (coyote <= 0) { RaycastHit h; if (Physics.Raycast(t.position + Vector3.up * .3f, Vector3.down, out h, .75f, Layers.World)) { Move(Vector3.down * .4f); coyote = .05f; } else { velocity.y = 0; peakY = t.position.y; Set(S.Air); return; } }
            if (jumpBuf > 0) { Jump(8.9f); return; } if (Ctl && GameInput.Drop && rollCd <= 0) { StartRoll(w); return; } float sp = v.magnitude; if (sp > .6f) { stepT += dt * (sp > 6 ? 1.6f : 1); if (stepT > (sp > 6 ? .44f : sp > 3 ? .37f : .53f)) { stepT = 0; Sfx.Play("step" + Util.RandI(1, 5), t.position, sp > 6 ? .5f : .32f, Util.Rand(.9f, 1.1f), 18); if (sp > 7) Fx.Smoke(t.position, 1, .25f, new Color(.75f, .66f, .55f, .16f), .3f, .7f, .1f); } }
            if (w.sqrMagnitude > .5f && sp < 1.2f && stT > .25f && climbLock <= 0 && GameInput.JumpHeld) TryWall(w);
        }
        void Jump(float v) { jumpBuf = coyote = 0; velocity.y = v; air0 = Time.time; Set(S.Air); Move(Vector3.up * .05f); Sfx.Play("whoosh", t.position, .25f, 1.3f, 20); glideLock = .28f; }
        void Air(Vector3 w, float dt)
        {
            grounded = false; Vector3 v = Util.Flat(velocity); float max = Mathf.Max(6.2f, Mathf.Min(v.magnitude, 14)); if (w.sqrMagnitude > .02f) v = Vector3.MoveTowards(v, w * max, 17 * dt); else v = Vector3.MoveTowards(v, Vector3.zero, 3 * dt); if (aiming || attackT > 0) Turn(Cam.FlatForward, 900, dt); else if (w.sqrMagnitude > .02f) Turn(w, 430, dt); velocity = new Vector3(v.x, Mathf.Max(velocity.y - (velocity.y < 0 ? 27 : GameInput.JumpHeld && Ctl ? 19 : 30) * dt, -38), v.z); float vy = velocity.y; Move(velocity * dt); if ((cc.collisionFlags & CollisionFlags.Above) != 0 && velocity.y > 0) velocity.y = 0; if (velocity.y > 0 || t.position.y > peakY) peakY = Mathf.Max(peakY, t.position.y);
            if (cc.isGrounded && vy <= .1f) { Land(peakY - t.position.y); return; } if (Common(w)) return; if (Ctl && GameInput.JumpHeld && glideLock <= 0 && velocity.y < 2.5f) { Set(S.Glide); peakY = t.position.y; }
        }
        bool Common(Vector3 w)
        {
            if (Ctl && GameInput.Drop) { RaycastHit h; float hgt = Physics.Raycast(t.position + Vector3.up * .2f, Vector3.down, out h, 80, Layers.World) ? h.distance : 80; if (hgt > 2.2f) { Set(S.Slam); air0 = t.position.y; velocity = Vector3.up * 3; Sfx.Play("bolt2", t.position, .5f, .7f, 40); return true; } if (Stats.Has("dash") && rollCd <= 0) { StartRoll(w); return true; } } if (climbLock <= 0 && velocity.y < 7.5f && (w.sqrMagnitude > .1f) && TryWall(w)) return true; if (grindLock <= 0 && TryGrind(w)) return true; if (coyote > 0 && jumpBuf > 0) { Jump(8.9f); return true; } return false;
        }
        void Land(float drop) { Set(S.Ground); peakY = t.position.y; float d = Mathf.Max(0, drop); velocity.y = 0; Sfx.Play("land", t.position, Mathf.Clamp(.2f + d * .05f, .2f, .9f), 1, 30); if (d > 2.5f) { Fx.Smoke(t.position, 5, .5f, new Color(.75f, .66f, .55f, .3f), .5f, .9f, .4f); Cam.Shake(t.position, Mathf.Min(.45f, d * .03f), 20); } if (d > 5) { landT = .28f; rig.Act("land", .05f, 1.5f); Fx.Ring(t.position + Vector3.up * .06f, .3f, 1.6f + d * .1f, Karma.Col, .35f, 2.5f); for (int i = 0; i < 4; i++) { Vector3 a = Fx.RandDir(); a.y = .05f; Fx.Bolt(t.position, t.position + a * 1.6f, .04f, Karma.Col, .15f, .3f, false); } } if (Event != null) Event("land"); }
        void StartRoll(Vector3 w) { bool dash = Stats.Has("dash"); rollDir = w.sqrMagnitude > .05f ? w.normalized : Fwd; yaw = Mathf.Atan2(rollDir.x, rollDir.z) * Mathf.Rad2Deg; t.rotation = Quaternion.Euler(0, yaw, 0); rollCd = .85f; invuln = Mathf.Max(invuln, .42f); Set(S.Roll); if (dash) { Sfx.Play("bolt3", t.position, .5f, 1.2f, 40); Fx.Flash(Chest, 1.3f, Karma.Col); } else { rig.Act("roll", .06f, 1.65f); Sfx.Play("whoosh", t.position, .4f, 1, 20); } }
        void Roll(float dt)
        {
            bool dash = Stats.Has("dash"); float dur = dash ? .26f : .62f, sp = dash ? 27 : Mathf.Lerp(9.5f, 4.5f, stT / dur); Vector3 p0 = Chest; velocity = rollDir * sp + Vector3.down * (dash ? 0 : 5); Move(velocity * dt); velocity.y = 0; if (dash) { Fx.Bolt(p0, Chest, .16f, Karma.Col, .28f, .25f); rig.Visible(stT < .03f || stT > dur - .03f); } if (stT >= dur) { rig.Visible(true); velocity = rollDir * 5; if (cc.isGrounded) Set(S.Ground); else { peakY = t.position.y; Set(S.Air); } }
        }
        void Glide(Vector3 w, float dt)
        {
            grounded = false; bool sk = Stats.Has("glide"); float max = sk ? 13.5f : 10.5f, fall = sk ? -1.5f : -2.6f; if (over > 0) { max += 2; fall *= .6f; } Vector3 v = Util.Flat(velocity), f = w.sqrMagnitude > .05f ? w : Fwd; Turn(f, 170, dt); v = Vector3.MoveTowards(v, Fwd * max * Mathf.Clamp(f.magnitude, .6f, 1), 13 * dt); velocity = new Vector3(v.x, Mathf.MoveTowards(velocity.y, fall, 34 * dt), v.z); Move(velocity * dt); peakY = t.position.y; Sfx.Hold("hover_loop", .5f, .9f + v.magnitude * .02f); energy = Mathf.Max(0, energy - .8f * dt);
            Vector3 l = rig.HandPos(false), r = rig.HandPos(true); if (trL != null) { trL.Add(l, Fx.I.Now); trR.Add(r, Fx.I.Now); } if (Util.Rand(0, 1) < dt * 26) { Vector3 h = Util.Rand(0, 1) < .5f ? l : r; Fx.Bolt(h, h + Vector3.down * Util.Rand(.4f, 1f) + Fx.RandDir() * .3f, .03f, Karma.Col, .1f, .3f, false, 5); } Fx.Emit(B.Glow, (Util.Rand(0, 1) < .5f ? l : r), Vector3.down, .12f, .32f, .1f, Karma.Col, Util.A(Karma.Col, 0), 1.6f);
            if (cc.isGrounded) { Land(0); return; } if (Common(w)) return; if (!Ctl || !GameInput.JumpHeld) { Set(S.Air); glideLock = .12f; }
        }
        void Slam(float dt)
        {
            rig.Play("slam_air", .08f); if (stT < .22f) { velocity = Vector3.up * Mathf.Lerp(4, 0, stT / .22f); Fx.Crackle(Chest, 1, Karma.Col, .9f); } else velocity = Vector3.down * Mathf.Min(48, 22 + stT * 60); Vector3 p0 = Chest; Move(velocity * dt); if (stT > .22f) Fx.Bolt(p0 + Vector3.up * 2.5f, Chest, .12f, Karma.Col, .2f, .2f, false); if (cc.isGrounded || stT > 4) { float h = Mathf.Max(1, air0 - t.position.y), r = Mathf.Clamp(3 + h * .22f, 3.5f, 11) * (over > 0 ? 1.4f : 1); Set(S.Ground); peakY = t.position.y; rig.Act("slam_land", .03f, 1.15f); landT = .35f; Area(t.position, r, Mathf.Clamp(24 + h * 2.6f, 30, 120) * Stats.Dmg, 11 + h * .2f, Hurt.Slam, this); Fx.Explosion(t.position + Vector3.up * .3f, r * .6f, Karma.Col); Fx.Scorch(t.position, Vector3.up, r * .5f); for (int i = 0; i < 9; i++) { float a = i * .7f; Fx.Bolt(t.position + Vector3.up * .15f, t.position + new Vector3(Mathf.Cos(a), .05f, Mathf.Sin(a)) * r * Util.Rand(.6f, 1), .09f, Karma.Col, .3f, .22f); } Sfx.Play("slam", t.position, 1, 1, 90); Cam.Shake(t.position, .8f, 40); if (Event != null) Event("slam"); }
        }
        // ---------------------------------------------------------------- climbing
        bool TryWall(Vector3 w)
        {
            RaycastHit h; Vector3 d = w.normalized; if (!Physics.SphereCast(t.position + Vector3.up * 1.05f, .18f, d, out h, .62f, Layers.World)) { if (!Physics.SphereCast(t.position + Vector3.up * .62f, .12f, d, out h, .6f, Layers.World) || Vector3.Dot(d, h.normal) > -.35f || !Ledge(Util.Flat(h.normal).normalized, out mTo)) return false; StartMantle(mTo, .36f); return true; } if (Mathf.Abs(h.normal.y) > .42f || Vector3.Dot(d, h.normal) > -.35f) return false; Vector3 n = Util.Flat(h.normal).normalized; if (Ledge(n, out mTo)) { StartMantle(mTo, .42f); return true; } wallN = n; velocity = Vector3.zero; Set(S.Climb); Face(); Sfx.Play("step2", t.position, .4f, .8f, 15); if (Event != null) Event("climb"); return true;
        }
        void Face() { yaw = Mathf.Atan2(-wallN.x, -wallN.z) * Mathf.Rad2Deg; }
        /// <summary>Is there a standable edge within reach above?</summary>
        bool Ledge(Vector3 n, out Vector3 top)
        {
            top = t.position; RaycastHit h; for (int i = 0; i < 3; i++) { Vector3 o = t.position + Vector3.up * 2.35f - n * (i == 0 ? .62f : i == 1 ? .92f : .45f); if (Physics.CheckSphere(o, .12f, Layers.World)) continue; if (Physics.Raycast(o, Vector3.down, out h, 1.75f, Layers.World) && h.normal.y > .55f && h.point.y > t.position.y + .45f) { if (Physics.Raycast(t.position + Vector3.up * 1.6f, Vector3.up, 1.1f, Layers.World)) continue; if (Physics.CheckCapsule(h.point + Vector3.up * .4f, h.point + Vector3.up * 1.5f, .22f, Layers.World)) continue; top = h.point; return true; } } return false;
        }
        /// <summary>A bay or balcony hangs over the climber: swing out and carry on up its outer face.</summary>
        bool Overhang()
        {
            RaycastHit h; for (float up = 3.0f; up < 4.4f; up += .5f) { Vector3 o = t.position + wallN * 2.6f + Vector3.up * up; if (Physics.Linecast(t.position + Vector3.up + wallN * .2f, o, Layers.World) || !Physics.SphereCast(o, .15f, -wallN, out h, 2.6f, Layers.World) || Mathf.Abs(h.normal.y) > .4f) continue; Vector3 n = Util.Flat(h.normal).normalized, to = h.point + n * .36f - Vector3.up * 1.0f; if (Vector3.Dot(n, wallN) < .5f || Physics.CheckCapsule(to + Vector3.up * .4f + n * .04f, to + Vector3.up * 1.5f + n * .04f, .27f, Layers.World)) continue; StartMantle(to, .6f); mMid = t.position + wallN * 1.7f + Vector3.up * .9f; swing = true; wallN = n; Face(); return true; } return false;
        } bool swing;
        void StartMantle(Vector3 to, float dur) { swing = false; mFrom = t.position; mTo = to; mMid = new Vector3(mFrom.x, to.y + .25f, mFrom.z); mT = 0; mDur = dur; Vector3 d = Util.Flat(to - mFrom); if (d.sqrMagnitude > .01f) yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; Set(S.Mantle); rig.Act("mantle", .08f, .54f / dur); Sfx.Play("whoosh", t.position, .3f, 1.1f, 15); }
        void Mantle(float dt) { mT += dt / mDur; float k = Mathf.Clamp01(mT); Vector3 p = Util.Bezier(mFrom, mMid, mTo, Util.Smooth(0, 1, k)); cc.enabled = false; t.position = p; t.rotation = Quaternion.Euler(0, yaw, 0); cc.enabled = true; velocity = Vector3.zero; if (k >= 1) { peakY = t.position.y; if (swing) { swing = false; Set(S.Climb); Face(); return; } Set(S.Ground); velocity = Fwd * 2.5f; } }
        void Climb(float dt)
        {
            grounded = false; Vector2 m = Ctl ? Vector2.ClampMagnitude(GameInput.Move, 1) : Vector2.zero; float sp = 3.3f * (Stats.Has("climb") ? 1.6f : 1) * (over > 0 ? 1.4f : 1) * (GameInput.Sprint ? 1.25f : 1); Vector3 right = Vector3.Cross(Vector3.up, -wallN); Vector3 mv = (right * m.x * .8f + Vector3.up * m.y) * sp; climbSpeed = m.magnitude < .1f ? 0 : sp * Mathf.Max(Mathf.Abs(m.y), Mathf.Abs(m.x)); climbDir = m; peakY = t.position.y; RaycastHit h; Vector3 c = t.position + Vector3.up * 1.0f;
            if (jumpBuf > 0) { jumpBuf = 0; if (m.y > .3f) { velocity = Vector3.up * 8.2f - wallN * .5f; climbLock = .22f; } else { velocity = (wallN * 6.5f + right * m.x * 3) + Vector3.up * 7; yaw = Mathf.Atan2(wallN.x, wallN.z) * Mathf.Rad2Deg; climbLock = .3f; } glideLock = .3f; Set(S.Air); return; } if (Ctl && GameInput.Drop) { velocity = wallN * 2; climbLock = .5f; Set(S.Air); return; }
            if (m.x != 0 && Physics.SphereCast(c, .16f, right * Mathf.Sign(m.x), out h, .5f, Layers.World) && Mathf.Abs(h.normal.y) < .45f) { wallN = Util.Flat(h.normal).normalized; Face(); } // inner corner
            Vector3 np = c + mv * dt; if (!Physics.SphereCast(np + wallN * .25f, .16f, -wallN, out h, .95f, Layers.World))
            {
                if (m.x != 0) { Vector3 o = c + right * Mathf.Sign(m.x) * .75f - wallN * .55f; if (Physics.SphereCast(o, .12f, -right * Mathf.Sign(m.x), out h, .9f, Layers.World) && Mathf.Abs(h.normal.y) < .45f) { wallN = Util.Flat(h.normal).normalized; cc.enabled = false; t.position = h.point + wallN * .36f - Vector3.up * 1.0f; cc.enabled = true; Face(); return; } mv -= right * Vector3.Dot(mv, right); } // outer corner
            }
            else if (Mathf.Abs(h.normal.y) < .5f) { Vector3 n = Util.Flat(h.normal).normalized; wallN = Vector3.Slerp(wallN, n, 1 - Mathf.Exp(-14 * dt)).normalized; Face(); float gap = Vector3.Dot(np - h.point, wallN) - .36f; mv -= wallN * Mathf.Clamp(gap * 12, -5, 5); }
            if (m.y > .1f) { Vector3 top; if (Ledge(wallN, out top)) { StartMantle(top, .5f); return; } if (Physics.SphereCast(t.position + Vector3.up * 1.5f, .2f, Vector3.up, out h, .55f, Layers.World)) { for (float o = .35f; o < 2.2f; o += .3f) { Vector3 q = t.position + wallN * o + Vector3.up * 4.2f; RaycastHit g; if (!Physics.CheckSphere(q, .1f, Layers.World) && Physics.Raycast(q, Vector3.down, out g, 3.2f, Layers.World) && g.normal.y > .6f && g.point.y > t.position.y + 1.2f && !Physics.CheckCapsule(g.point + Vector3.up * .4f, g.point + Vector3.up * 1.5f, .2f, Layers.World)) { mFrom = t.position; StartMantle(g.point, .62f); mMid = t.position + wallN * 1.9f + Vector3.up * 2.6f; return; } } if (Overhang()) return; mv.y = Mathf.Min(0, mv.y); } }
            Move(mv * dt); velocity = mv; t.rotation = Util.Damp(t.rotation, Quaternion.Euler(0, yaw, 0), 16, dt); if (cc.isGrounded && m.y < -.1f) { Set(S.Ground); climbLock = .3f; return; } if (!Physics.SphereCast(t.position + Vector3.up * 1f + wallN * .3f, .2f, -wallN, out h, 1.1f, Layers.World) && stT > .1f) { if (Ledge(wallN, out mTo)) StartMantle(mTo, .45f); else { climbLock = .25f; velocity = Vector3.up * Mathf.Max(0, mv.y); Set(S.Air); } }
            if (climbSpeed > .1f) { stepT += dt * climbSpeed; if (stepT > 1.3f) { stepT = 0; Sfx.Play("step" + Util.RandI(1, 5), t.position, .22f, 1.2f, 12); } }
        }
        float climbSpeed; Vector2 climbDir; public string pose; public float talkLvl; public Vector3? lookAt;
        // ---------------------------------------------------------------- cables
        bool TryGrind(Vector3 w)
        {
            if (velocity.y > 5f || City.cables == null) return false; Vector3 foot = t.position + Vector3.up * .3f; Cable b = null; float ba = 0, bd = 1.55f; foreach (var c in City.cables) { if (!c.b.Contains(foot)) continue; float a, d = c.Nearest(foot, out a); if (d < bd) { bd = d; b = c; ba = a; } } if (b == null) return false; Vector3 dir; b.At(ba, out dir); Vector3 v = Util.Flat(velocity); if (v.sqrMagnitude < 4) v = w.sqrMagnitude > .1f ? w * 5 : Fwd * 5; gdir = Vector3.Dot(v, dir) >= 0 ? 1 : -1; cable = b; along = ba; gspeed = Mathf.Clamp(v.magnitude, 9, 18); Set(S.Grind); Sfx.Play("bolt1", t.position, .7f, 1.1f, 50); Fx.Flash(t.position, 1.4f, Karma.Col); if (Event != null) Event("grind"); return true;
        }
        void Grind(Vector3 w, float dt)
        {
            grounded = false; bool sk = Stats.Has("grind"); Vector3 dir; Vector3 p = cable.At(along, out dir); dir *= gdir; float max = (sk ? 24 : 18.5f) + (over > 0 ? 5 : 0); if (w.sqrMagnitude > .1f && Vector3.Dot(w, Util.Flat(dir).normalized) < -.7f) { gspeed = Mathf.MoveTowards(gspeed, 0, 32 * dt); if (gspeed < 1) { gdir = -gdir; gspeed = 3; } } else gspeed = Mathf.MoveTowards(gspeed, max, (9 - dir.y * 16) * dt); along += gdir * gspeed * dt; energy = Mathf.Min(Stats.MaxEnergy, energy + (sk ? 11 : 5.5f) * dt); velocity = dir * gspeed;
            if (along <= 0 || along >= cable.len) { Vector3 e = cable.At(Mathf.Clamp(along, 0, cable.len), out dir); Cable nx = null; float best = .15f, na = 0; Vector3 fd = velocity.normalized; foreach (var c in City.cables) { if (c == cable) continue; for (int k = 0; k < 2; k++) { Vector3 q = k == 0 ? c.p[0] : c.p[c.p.Length - 1]; if ((q - e).sqrMagnitude > 5.5f * 5.5f) continue; Vector3 cd; c.At(k == 0 ? .1f : c.len - .1f, out cd); if (k == 1) cd = -cd; float s = Vector3.Dot(Util.Flat(cd).normalized, Util.Flat(w.sqrMagnitude > .1f ? w : fd).normalized) - (q - e).magnitude * .03f; if (s > best) { best = s; nx = c; na = k == 0 ? .05f : c.len - .05f; gdir = k == 0 ? 1 : -1; } } } if (nx == null) { grindLock = .5f; velocity = fd * gspeed * .8f + Vector3.up * 6.5f; peakY = t.position.y; glideLock = .15f; Set(S.Air); return; } cable = nx; along = na; Fx.Flash(e, 1, Karma.Col); }
            p = cable.At(along, out dir); dir *= gdir; Vector3 target = p + Vector3.up * .05f; float k2 = Mathf.Clamp01(stT * 8); cc.enabled = false; t.position = k2 < 1 ? Vector3.Lerp(t.position, target, k2) : target; cc.enabled = true; Turn(dir, 540, dt); peakY = t.position.y; Sfx.Hold("grind_loop", .55f, .7f + gspeed * .03f); Vector3 sp = t.position + Vector3.up * .05f; if (trL != null) { trL.Add(sp - Fwd * .3f, Fx.I.Now); trR.Add(sp + Fwd * .25f, Fx.I.Now); } if (Util.Rand(0, 1) < dt * 50) Fx.Sparks(sp, -dir + Vector3.up * .5f, 3, 7, Karma.Hot, 7); if (Util.Rand(0, 1) < dt * 18) Fx.Bolt(sp, cable.At(Mathf.Clamp(along + gdir * Util.Rand(1, 5), 0, cable.len), out dir), .05f, Karma.Col, .12f, .1f, false); if (Util.Rand(0, 1) < dt * 7) Fx.Light(sp, Karma.Col, 40, 9, .15f);
            if (jumpBuf > 0) { jumpBuf = 0; Vector3 f = w.sqrMagnitude > .1f ? w : Util.Flat(velocity).normalized; velocity = f * Mathf.Max(9, gspeed * .8f) + Vector3.up * 9; grindLock = .45f; glideLock = .25f; Set(S.Air); return; } if (Ctl && GameInput.Drop) { grindLock = .6f; velocity = velocity * .5f; Set(S.Air); }
        }
        void Water(float dt)
        {
            if (t.position.y > .55f || t.position.x > 1.5f || state == S.Grind) { waterT = 0; return; } waterT += dt; if (waterT > .02f && waterT - dt <= .02f) { Sfx.Play("bolt3", t.position, 1, .7f, 60); Sfx.Play("explosion", t.position, .4f, 1.4f, 60); Game.I.OnWater(); } for (int i = 0; i < 2; i++) { Vector3 a = Fx.RandDir(); a.y = 0; Fx.Bolt(new Vector3(t.position.x, .05f, t.position.z), new Vector3(t.position.x, .08f, t.position.z) + a * Util.Rand(1, 5), .07f, Palette.Volt, .12f, .3f); } energy = Mathf.Max(0, energy - 60 * dt); if (waterT > .9f) { Vector3 q = new Vector3(6, City.Quay + .3f, Mathf.Clamp(t.position.z, -300, 300)); waterT = 0; Teleport(q, 90); Damage(maxHp * .35f, Vector3.right, 0, Hurt.Water, null); rig.Act("getup_front", .02f, 1.3f); }
        }
        // ---------------------------------------------------------------- animation
        void Animate(Vector3 w, float dt)
        {
            rig.yOffset = 0; rig.look = lookAt; if (pose != null) { rig.Play(pose, .3f); rig.Upper(null); rig.pitch = 0; rig.talk = talkLvl; rig.lean = rig.leanFwd = 0; return; } float sp = Util.Flat(velocity).magnitude; rig.lean = Util.Damp(rig.lean, state == S.Ground || state == S.Glide || state == S.Grind ? Mathf.Clamp(-turnRate * .045f * Mathf.Clamp01(sp / 7), -16, 16) : 0, 8, dt); rig.leanFwd = Util.Damp(rig.leanFwd, state == S.Glide ? 14 : state == S.Grind ? 6 : state == S.Ground && sp > 7 ? 5 : 0, 5, dt); float up = 0;
            switch (state)
            {
                case S.Ground: { bool strafe = aiming && sp > .3f; rig.Loco(sp, aiming ? "idle_breathe" : hp < maxHp * .3f ? "idle_nervous" : "idle_breathe", hp < maxHp * .3f); if (strafe) { } break; }
                case S.Air: if (velocity.y > 1.5f) rig.Play("jump", .1f, 1, stT < .02f); else rig.Play("fall", .28f); break;
                case S.Glide: rig.Play("hover", .22f); break;
                case S.Climb: if (climbSpeed < .1f) rig.Play("climb_idle", .15f); else if (Mathf.Abs(climbDir.x) > Mathf.Abs(climbDir.y) * 1.4f) rig.Play("climb_side", .15f, Mathf.Sign(climbDir.x) * climbSpeed / 1.9f); else rig.Play("climb_up", .15f, Mathf.Sign(climbDir.y) * climbSpeed / 2.0f); break;
                case S.Grind: rig.Play("grind", .14f); rig.yOffset = .02f; break;
                case S.Drain: rig.Play("drain", .2f); break;
                case S.Roll: rig.Play("run", .1f, 1.2f); break;
            }
            if (aiming || attackT > 0) { up = -Cam.pitch; rig.Upper("bolt_aim"); } else rig.Upper(null); rig.pitch = Util.Damp(rig.pitch, up, 14, dt); rig.talk = talkLvl; if (state == S.Locked) rig.Loco(Util.Flat(velocity).magnitude, "idle_breathe");
        }
    }
}
