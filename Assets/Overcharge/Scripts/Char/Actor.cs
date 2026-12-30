using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    public enum Side { Player, Gang, Civ } public enum Hurt { Bolt, Blast, Melee, Gun, Slam, Fire, Water, Fall }

    /// <summary>Anything with a body and health. Hits are tested analytically against capsules in Actor.All.</summary>
    public abstract class Actor
    {
        public static readonly List<Actor> All = new List<Actor>(); public Transform t; public Rig rig; public float hp = 100, maxHp = 100, radius = .36f, height = 1.8f, yaw; public bool dead, gone, grounded = true; public Side side; public Vector3 velocity; public string label = ""; public float flash; public int lodSkip;
        public Vector3 Chest { get { return t.position + Vector3.up * height * .68f; } } public Vector3 Head { get { return t.position + Vector3.up * height * .93f; } }
        protected void Make(string model, Vector3 p, float y, bool energy = false) { t = new GameObject(GetType().Name + " " + model).transform; t.position = p; yaw = y; t.rotation = Quaternion.Euler(0, y, 0); rig = new Rig(model, t, energy); height = rig.model.height; All.Add(this); }
        public virtual void Remove() { gone = true; All.Remove(this); if (t) Object.Destroy(t.gameObject); }
        public abstract void Damage(float d, Vector3 dir, float knock, Hurt k, Actor src);
        public abstract void Tick(float dt);
        public Vector3 Fwd { get { return Quaternion.Euler(0, yaw, 0) * Vector3.forward; } }
        public void Turn(Vector3 dir, float speed, float dt) { dir.y = 0; if (dir.sqrMagnitude < 1e-4f) return; yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, speed * dt); t.rotation = Quaternion.Euler(0, yaw, 0); }
        /// <summary>Kinematic walking for everyone except the player: slides along walls, follows ground, falls.</summary>
        public void Walk(Vector3 want, float dt, float accel = 14)
        {
            Vector3 v = Util.Flat(velocity); v = Vector3.MoveTowards(v, want, accel * dt); Vector3 p = t.position; Vector3 m = v * dt; float l = m.magnitude; RaycastHit h;
            if (l > 1e-4f) { Vector3 d = m / l, o = p + Vector3.up * .75f; if (Physics.SphereCast(o, .28f, d, out h, l + .16f, Layers.World) && h.normal.y < .55f) { Vector3 n = Util.Flat(h.normal).normalized; m -= n * Mathf.Min(0, Vector3.Dot(m, n)); v -= n * Mathf.Min(0, Vector3.Dot(v, n)); l = m.magnitude; if (l > 1e-4f && Physics.SphereCast(o, .28f, m / l, out h, l + .12f, Layers.World) && h.normal.y < .55f) { m = Vector3.zero; v = Vector3.zero; blocked += dt; } } p += m; }
            foreach (var a in All) if (a != this && !a.dead) { Vector3 e = Util.Flat(p - a.t.position); float dd = e.magnitude, r = radius + a.radius; if (dd < r && dd > .001f && Mathf.Abs(p.y - a.t.position.y) < 1.4f) p += e / dd * (r - dd) * .5f; }
            float vy = velocity.y - 21 * dt; if (Physics.Raycast(p + Vector3.up * .9f, Vector3.down, out h, .9f + Mathf.Max(.35f, -vy * dt + .05f), Layers.World) && vy <= .1f) { if (h.point.y > p.y - .35f || vy <= 0) { p.y = grounded ? Mathf.MoveTowards(p.y, h.point.y, dt * 9) : h.point.y; if (!grounded) Landed(-vy); vy = 0; grounded = true; } } else { p.y += vy * dt; grounded = false; } if (p.y < -1) { p = City.NearestStreet(p); vy = 0; } velocity = new Vector3(v.x, vy, v.z); t.position = p; if (l > .001f && blocked > 0) blocked = Mathf.Max(0, blocked - dt * .5f);
        }
        public float blocked; protected virtual void Landed(float v) { }
        protected void Tint(float dt) { if (flash > 0) { flash = Mathf.Max(0, flash - dt * 7); rig.Set("_Flash", flash); } }

        // ---- queries
        public static bool RayActor(Vector3 o, Vector3 d, float max, Actor ignore, float fat, out Actor hit, out float dist)
        {
            hit = null; dist = max; foreach (var a in All) { if (a == ignore || a.gone || a.dead && a.side != Side.Player) continue; Vector3 b = a.t.position + Vector3.up * a.radius, e = a.t.position + Vector3.up * (a.height - a.radius * .6f); float s, u; float q = SegRay(o, d, max, b, e, out s, out u); if (q < a.radius + fat && s < dist) { dist = Mathf.Max(0, s - a.radius); hit = a; } } return hit != null;
        }
        /// <summary>Shortest distance between a ray and a segment.</summary>
        static float SegRay(Vector3 o, Vector3 d, float max, Vector3 a, Vector3 b, out float s, out float u)
        {
            Vector3 v = b - a, w = o - a; float bb = Vector3.Dot(d, v), c = Vector3.Dot(v, v), e = Vector3.Dot(d, w), f = Vector3.Dot(v, w), den = c - bb * bb; u = den < 1e-6f ? 0 : Mathf.Clamp01((f - bb * e) / den); s = Mathf.Clamp(bb * u - e, 0, max); u = Mathf.Clamp01((bb * s + f) / c); s = Mathf.Clamp(bb * u - e, 0, max); return Vector3.Distance(o + d * s, a + v * u);
        }
        public static bool Sight(Vector3 a, Vector3 b) { return !Physics.Linecast(a, b, Layers.World); }
        public static void Area(Vector3 p, float r, float dmg, float knock, Hurt k, Actor src, bool hitCiv = true)
        {
            for (int i = All.Count - 1; i >= 0; i--) { var a = All[i]; if (a == src || a.dead || src != null && src.side == Side.Gang && a.side == Side.Gang) continue; if (!hitCiv && a.side == Side.Civ) continue; float d = Vector3.Distance(a.Chest, p) - a.radius; if (d > r) continue; if (!Sight(p + Vector3.up * .3f, a.Chest)) continue; float f = 1 - .6f * Mathf.Clamp01(d / r); a.Damage(dmg * f, (a.Chest - p + Vector3.up * .6f).normalized, knock * f, k, src); }
        }
    }
}
