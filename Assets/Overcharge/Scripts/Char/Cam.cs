using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    /// <summary>Third-person camera: shoulder aim, speed-driven lens, collision, trauma shake and cutscene takeover.</summary>
    public static class Cam
    {
        public static Camera cam; public static Transform T; public static float yaw, pitch = 8, trauma; static Vector3 pivot, vel; static float dist = 4.6f, fov = 58, side = .45f, roll, idleLook, kick; public static bool scripted; static Vector3 sPos; static Quaternion sRot = Quaternion.identity; static float sFov = 40, blend; static Vector3 bPos; static Quaternion bRot = Quaternion.identity; static float bFov; public static float handheld = 1; static float hh; public static Transform lockOn; public static float extraDist;
        public static void Init(Camera c) { cam = c; T = c.transform; trauma = 0; scripted = false; blend = 0; }
        public static void Shake(Vector3 at, float amt, float range) { if (!T) return; float d = Vector3.Distance(T.position, at); trauma = Mathf.Min(1, trauma + amt * Mathf.Clamp01(1 - d / range)); }
        public static void Kick(float a) { kick += a; }
        public static Vector3 Forward { get { return Quaternion.Euler(pitch, yaw, 0) * Vector3.forward; } } public static Vector3 FlatForward { get { return Quaternion.Euler(0, yaw, 0) * Vector3.forward; } } public static Vector3 FlatRight { get { return Quaternion.Euler(0, yaw, 0) * Vector3.right; } }
        public static void Snap(Vector3 p, float y) { yaw = y; pitch = 8; pivot = p + Vector3.up * 1.5f; vel = Vector3.zero; blend = 0; }
        /// <summary>Hands the camera to a cutscene or dialogue for this frame.</summary>
        public static void Script(Vector3 p, Quaternion r, float f) { sPos = p; sRot = r; sFov = f; scripted = true; }
        public static void Release(float b) { if (scripted && b > 0) { bPos = T.position; bRot = T.rotation; bFov = cam.fieldOfView; blend = b; blendMax = b; } scripted = false; } static float blendMax = 1;
        public static void Follow(Player p, float dt, bool control)
        {
            if (control) { Vector2 l = GameInput.Look; if (GameInput.Aim) l *= .55f; yaw += l.x; pitch = Mathf.Clamp(pitch - l.y, -62, 74); idleLook = l.sqrMagnitude > .0004f ? 0 : idleLook + dt; }
            Vector3 v = p.velocity; float sp = Util.Flat(v).magnitude; bool aim = p.aiming; float wd = aim ? 1.75f : p.state == Player.S.Grind ? 6.2f : p.state == Player.S.Glide ? 6.4f : p.state == Player.S.Climb ? 4.9f : Mathf.Lerp(4.2f, 5.6f, Mathf.InverseLerp(4, 11, sp)); wd += extraDist; float wf = aim ? 46 : p.state == Player.S.Grind ? 76 : p.state == Player.S.Glide ? 70 : Mathf.Lerp(58, 68, Mathf.InverseLerp(5, 11, sp)); if (p.over > 0) wf += 4; float ws = aim ? .68f : p.state == Player.S.Climb ? 0 : .42f;
            if (control && idleLook > 1.4f && sp > 3 && !aim && p.state != Player.S.Climb) { float want = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, d = Mathf.DeltaAngle(yaw, want); if (Mathf.Abs(d) < 150) yaw += d * (1 - Mathf.Exp(-(p.state == Player.S.Grind || p.state == Player.S.Glide ? 1.9f : .75f) * dt)); if (p.state == Player.S.Glide || p.state == Player.S.Grind) pitch = Util.Damp(pitch, 12, .8f, dt); }
            dist = Util.Damp(dist, wd, aim ? 12 : 4, dt); fov = Util.Damp(fov, wf, aim ? 12 : 4, dt); side = Util.Damp(side, ws, 8, dt); Vector3 piv = p.t.position + Vector3.up * (aim ? 1.56f : p.state == Player.S.Roll ? 1.1f : 1.45f); pivot.x = Util.Damp(pivot.x, piv.x, 22, dt); pivot.z = Util.Damp(pivot.z, piv.z, 22, dt); pivot.y = Util.Damp(pivot.y, piv.y, p.grounded ? 11 : 20, dt); if ((pivot - piv).sqrMagnitude > 9) pivot = piv;
            Quaternion r = Quaternion.Euler(pitch, yaw, 0); Vector3 right = r * Vector3.right, back = r * Vector3.back; Vector3 o = pivot; RaycastHit h; float sd = side; if (Physics.SphereCast(o, .2f, right, out h, side + .05f, Layers.World)) sd = Mathf.Max(0, h.distance - .02f); o += right * sd; float dd = dist; if (Physics.SphereCast(o, .24f, back, out h, dist, Layers.World)) dd = Mathf.Max(.55f, h.distance); cdist = dd < cdist ? Util.Damp(cdist, dd, 30, dt) : Util.Damp(cdist, dd, 5, dt); Vector3 pos = o + back * cdist; if (pos.y < .5f) pos.y = .5f; roll = Util.Damp(roll, Mathf.Clamp(-p.turnRate * .012f * Mathf.Clamp01(sp / 9), -4, 4) + (p.state == Player.S.Glide || p.state == Player.S.Grind ? Mathf.Clamp(-p.turnRate * .03f, -7, 7) : 0), 4, dt); Place(pos, r * Quaternion.Euler(0, 0, roll), fov, dt, .35f);
        }
        static float cdist = 4;
        static void Place(Vector3 p, Quaternion r, float f, float dt, float hand)
        {
            hh += dt; trauma = Mathf.Max(0, trauma - dt * 1.5f); kick = Util.Damp(kick, 0, 14, dt); float s = trauma * trauma, t = hh * 24; Vector3 sh = new Vector3(Mathf.PerlinNoise(t, 0) - .5f, Mathf.PerlinNoise(0, t) - .5f, Mathf.PerlinNoise(t, t) - .5f) * s; float g = hh * .55f; Vector3 hv = new Vector3(Mathf.PerlinNoise(g, 3) - .5f, Mathf.PerlinNoise(7, g) - .5f, Mathf.PerlinNoise(g, 11) - .5f) * hand * handheld;
            r = r * Quaternion.Euler(sh.x * 9 + hv.x * 1.3f - kick, sh.y * 9 + hv.y * 1.3f, sh.z * 7 + hv.z * .9f); p += r * (new Vector3(sh.y, sh.x, 0) * .5f + new Vector3(hv.y, hv.z, 0) * .05f); if (blend > 0) { blend -= dt; float k = Util.Smooth(0, 1, 1 - blend / blendMax); p = Vector3.Lerp(bPos, p, k); r = Quaternion.Slerp(bRot, r, k); f = Mathf.Lerp(bFov, f, k); } T.position = p; T.rotation = r; cam.fieldOfView = f;
        }
        public static void Tick(Player p, float dt, bool control) { if (scripted) Place(sPos, sRot, sFov, dt, 1); else if (p != null) Follow(p, dt, control); }
        public static bool Visible(Vector3 w) { Vector3 v = cam.WorldToViewportPoint(w); return v.z > 0 && v.x > -.1f && v.x < 1.1f && v.y > -.1f && v.y < 1.1f; }
    }
}
