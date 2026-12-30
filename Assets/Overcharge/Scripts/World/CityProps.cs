using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    public partial class CityBuilder
    {
        public class Pyl { public Vector3 p; public float h; public Vector3 arm; }
        readonly Dictionary<int, Pyl> pylons = new Dictionary<int, Pyl>(); readonly List<Spot> panelSpots = new List<Spot>(), gardenSpots = new List<Spot>();
        static int Key(int i, int j) { return i * 100 + j; }
        static readonly int[][] HvLines = {
            new[]{500,503,506,508,611,614}, new[]{503,203,206,209,212,315,614}, new[]{506,206}, new[]{500,800,903,906,909,611}, new[]{203,3,103} };
        static bool PylonLot(int i, int j) { int k = Key(i, j); foreach (var l in HvLines) foreach (int n in l) if (n == k) return true; return false; }
        static Vector3 BlockCenter(int k) { int i = k / 100, j = k % 100; return (City.cross[i, j] + City.cross[i + 1, j] + City.cross[i + 1, j + 1] + City.cross[i, j + 1]) * .25f; }

        // ------------------------------------------------------------------ vegetation
        static readonly Rect UvPalm = new Rect(0, .5f, .5f, .5f), UvOlive = new Rect(.5f, .5f, .5f, .5f), UvBoug = new Rect(0, 0, .5f, .5f), UvCyp = new Rect(.5f, 0, .5f, .5f);
        void Palm(Vector3 p, float h)
        {
            mb.At(p); Vector3 lean = new Vector3(r.R(-.09f, .09f), 1, r.R(-.09f, .09f)); mb.Tint(Util.Hex("A58E74")); Vector3 q = p; int seg = 5; float rad = .24f; mb.solid = true;
            for (int k = 0; k < seg; k++) { Vector3 q2 = q + new Vector3(lean.x * (k + 1) * .5f, 1, lean.z * (k + 1) * .5f) * (h / seg); float r2 = Mathf.Lerp(.24f, .15f, (k + 1f) / seg); mb.Cyl(M.Wood, q, rad, r2, Vector3.Distance(q, q2), 8, .6f, false, k == 0, Quaternion.FromToRotation(Vector3.up, q2 - q)); q = q2; rad = r2; }
            int n = 15; for (int k = 0; k < n; k++)
            {
                float a = k * Mathf.PI * 2 / n + r.R(-.2f, .2f), up = k % 3 == 0 ? .75f : k % 3 == 1 ? .3f : -.05f, len = r.R(2.5f, 3.3f); Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), side = new Vector3(-d.z, 0, d.x) * .62f; mb.Tint(Color.Lerp(Util.Hex("B8C98A"), Util.Hex("8FAE6A"), r.F()));
                Vector3 a0 = q, a1 = q + d * len * .5f + Vector3.up * up * len * .35f, a2 = q + d * len + Vector3.up * (up * .3f - .42f) * len; Vector3 nn = (Vector3.up + d * .4f).normalized; var u0 = UvPalm; float um = u0.x + u0.width * .5f, uv0 = u0.x + .008f, uv1 = u0.xMax - .008f;
                mb.QuadN(M.Foliage, a0 - side, a0 + side, a1 + side, a1 - side, new Vector2(uv0, u0.yMin + .01f), new Vector2(uv0, u0.yMax - .01f), new Vector2(um, u0.yMax - .01f), new Vector2(um, u0.yMin + .01f), nn, nn, nn, nn); mb.QuadN(M.Foliage, a1 - side, a1 + side, a2 + side * .8f, a2 - side * .8f, new Vector2(um, u0.yMin + .01f), new Vector2(um, u0.yMax - .01f), new Vector2(uv1, u0.yMax - .01f), new Vector2(uv1, u0.yMin + .01f), nn, nn, nn, nn);
            }
        }
        void Clump(Vector3 c, float rad, Rect uv, int n, Color a, Color b, float flat = 1)
        {
            for (int k = 0; k < n; k++)
            {
                Vector3 d = new Vector3(r.G(), r.R(-.35f, 1f) * flat, r.G()).normalized; Vector3 p = c + d * rad * r.R(.35f, .8f); float s = rad * r.R(.75f, 1.1f); float yaw = r.R(0, 6.283f); Vector3 x = new Vector3(Mathf.Cos(yaw), r.R(-.3f, .3f), Mathf.Sin(yaw)).normalized * s, y = Vector3.Cross(new Vector3(-x.z, r.R(-.5f, .5f) * s, x.x), x).normalized * s; if (y.y < 0) y = -y;
                mb.Tint(Color.Lerp(a, b, r.F() * .6f + .4f * Mathf.Clamp01(d.y))); Vector3 nn = (d + Vector3.up * .5f).normalized; mb.Card(M.Foliage, p - x - y, p - x + y, p + x + y, p + x - y, uv, nn);
            }
        }
        void Olive(Vector3 p, float s, bool big) { mb.At(p); mb.Tint(Util.Hex("8B7A66")); mb.Cyl(M.Wood, p, .22f * s, .13f * s, 1.7f * s, 7, .6f, false, big, Quaternion.Euler(r.R(-9, 9), 0, r.R(-9, 9))); mb.Tint(Util.Hex("8B7A66")); mb.Beam(M.Wood, p + Vector3.up * 1.3f * s, p + new Vector3(.7f, 2.3f, .3f) * s, .1f * s, .1f * s); mb.Beam(M.Wood, p + Vector3.up * 1.3f * s, p + new Vector3(-.6f, 2.4f, -.4f) * s, .1f * s, .1f * s); Clump(p + Vector3.up * 2.7f * s, 1.5f * s, UvOlive, big ? 26 : 9, Util.Hex("6F7E52"), Util.Hex("C2CBA0"), .7f); }
        void Cypress(Vector3 p, float h) { mb.At(p); float w = h * .17f; for (int k = 0; k < 4; k++) { float a = k * Mathf.PI / 4 + .2f; Vector3 x = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * w; mb.Tint(Color.Lerp(Util.Hex("7F9468"), Util.Hex("A3B07E"), r.F())); mb.Card(M.Foliage, p - x, p - x + Vector3.up * h, p + x + Vector3.up * h, p + x, UvCyp, new Vector3(-x.z * .3f, 1, x.x * .3f).normalized); } }
        void Bougain(Vector3 p, Vector3 n, float w, float h)
        {
            mb.detail = false; Vector3 x = new Vector3(-n.z, 0, n.x); int c = Mathf.RoundToInt(w * h * 1.8f) + 4; Color a = r.P(.8f) ? Util.Hex("B44CB0") : Util.Hex("D87A8A");
            for (int k = 0; k < c; k++) { float t = r.F(), s = r.R(.5f, .85f); Vector3 q = p + x * (Mathf.Sin(t * 5 + w) * .3f + (r.F() - .5f)) * w * (.3f + .7f * t) + Vector3.up * t * h * 1.9f + n * r.R(.05f, .3f); float an = r.R(-.7f, .7f); Vector3 X = (x * Mathf.Cos(an) + Vector3.up * Mathf.Sin(an)) * s, Y1 = (Vector3.up * Mathf.Cos(an) - x * Mathf.Sin(an)) * s + n * r.R(-.25f, .25f); mb.Tint(Color.Lerp(a, White, r.F() * .4f)); mb.Card(M.Foliage, q + X - Y1, q + X + Y1, q - X + Y1, q - X - Y1, UvBoug, (n + Vector3.up * .4f).normalized); }
        }
        void Pot(Vector3 p, float s) { bool d0 = mb.detail; mb.detail = true; mb.Tint(Util.Hex("C2714C")); mb.Cyl(M.Plaster, p, .17f * s, .26f * s, .42f * s, 8, .5f, true, false); Clump(p + Vector3.up * .72f * s, .42f * s, r.P(.5f) ? UvBoug : UvOlive, 5, Util.Hex("9FB070"), White); mb.detail = d0; }

        // ------------------------------------------------------------------ small props
        void Ac(Vector3 p, Quaternion q) { mb.Tint(Util.Hex("DAD8D2")); mb.Box(M.Metal, p, new Vector3(.82f, .6f, .34f), q, .5f, false); mb.Tint(Dark); mb.Cyl(M.Metal, p + q * new Vector3(-.12f, 0, -.175f), .22f, .22f, .012f, 12, .5f, true, false, q * Quaternion.Euler(-90, 0, 0)); }
        void Laundry(Vector3 a, Vector3 b)
        {
            bool d0 = mb.detail; mb.detail = true; mb.Tint(Dark); mb.Beam(M.Metal, a, b, .015f, .015f); float l = Vector3.Distance(a, b); Vector3 x = (b - a) / l; float t = .15f; string[] cs = { "F2EEE6", "7FA6C4", "D86A54", "E8C468", "F7F4EE", "5C7F6E", "C9A7B8" };
            while (t < l - .5f) { float w = r.R(.4f, .95f), h = r.R(.55f, 1.15f); if (t + w > l) break; mb.Tint(Util.Hex(cs[r.I(0, cs.Length)])); mb.misc = 2; Vector3 p = a + x * t; mb.Quad(M.Cloth, p - Vector3.up * h, p, p + x * w, p + x * w - Vector3.up * h, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), false); t += w + r.R(.05f, .3f); }
            mb.detail = d0;
        }
        void RoofProps(Vector3[] q, float y, int style, int d, Color wall, M wm, float area)
        {
            var inn = Inset(q, 1.3f); Vector3 R(float u, float v) { return H(Bil(inn, u, v), y); }
            Vector3 X = (q[1] - q[0]).normalized; var rot = Quaternion.LookRotation(Vector3.Cross(X, Vector3.up), Vector3.up); mb.detail = false;
            if (style == 2 || r.P(.3f)) { Vector3 c = R(.18f, .22f); mb.Tint(wall); mb.Box(wm, c + Vector3.up * 1.2f, new Vector3(2.6f, 2.4f, 2.8f), rot, .3f, true, 32); mb.Tint(Util.Hex("B9A797")); mb.Box(M.Concrete, c + Vector3.up * 2.48f, new Vector3(2.9f, .16f, 3.1f), rot, .3f); mb.detail = true; Win(c + rot * new Vector3(-.45f, .05f, -1.41f), rot * Vector3.right, .9f, 2f, 4, 2); mb.detail = false; }
            mb.detail = false; if (r.P(.7f)) SolarTank(R(r.R(.55f, .85f), r.R(.6f, .9f)), Quaternion.Euler(0, 180 + r.R(-15, 15), 0));
            if (area > 90 && r.P(.4f)) { Vector3 p = R(.85f, .15f); mb.Tint(Util.Hex(r.P(.5f) ? "4A6F96" : "C9C6BE")); mb.Cyl(M.Metal, p + Vector3.up * .5f, .72f, .72f, 1.5f, 14, .4f); mb.Tint(Metal); for (int k = 0; k < 4; k++) mb.Box(M.Metal, p + Quaternion.Euler(0, k * 90 + 45, 0) * new Vector3(.6f, .25f, 0), new Vector3(.1f, .5f, .1f), Quaternion.identity, .5f); }
            mb.detail = true; if (style == 2) for (int k = r.I(1, 4); k > 0; k--) Ac(R(r.F(), r.F()) + Vector3.up * .32f, rot * Quaternion.Euler(0, r.I(0, 4) * 90, 0));
            if (r.P(.5f)) { Vector3 p = R(r.F(), r.F()); mb.Tint(Metal); mb.Beam(M.Metal, p, p + Vector3.up * 2.6f, .05f, .05f); for (int k = 0; k < 5; k++) mb.Beam(M.Metal, p + new Vector3(-.5f + k * .06f, 2.5f - k * .02f, k * .16f - .3f), p + new Vector3(.5f - k * .06f, 2.5f - k * .02f, k * .16f - .3f), .02f, .02f); }
            if (r.P(.35f)) { Vector3 p = R(r.F(), r.F()); mb.Tint(Util.Hex("E3E0DA")); mb.Dome(M.Plaster, p + Vector3.up * .7f, .45f, .16f, 10, 2, .5f, false); mb.Tint(Metal); mb.Beam(M.Metal, p, p + Vector3.up * .75f, .05f, .05f); }
            if (r.P(.4f)) { Vector3 a = R(.1f, .75f), b = R(.55f, .8f); mb.Tint(Metal); mb.Beam(M.Metal, a, a + Vector3.up * 1.9f, .05f, .05f); mb.Beam(M.Metal, b, b + Vector3.up * 1.9f, .05f, .05f); Laundry(a + Vector3.up * 1.85f, b + Vector3.up * 1.85f); }
            if ((d == 3 || d == 7 || d == 2) && r.P(.4f)) { Vector3 p = R(.7f, .3f); CafeTable(p, false); Pot(R(.95f, .05f), 1.1f); }
            if (r.P(.12f) && (d == 5 || d == 2 || d == 0)) { Vector3 c = (q[0] + q[1]) * .5f; Vector3 n = new Vector3(X.z, 0, -X.x); Graf(H(c, y + .1f) + X * r.R(-1, 1) - n * .0f + Vector3.up * -1.6f + n * .05f, X, 2.6f, r.I(0, 4)); }
            mb.detail = false;
        }
        void SolarTank(Vector3 p, Quaternion q)
        {
            mb.Tint(Metal); for (int k = 0; k < 2; k++) mb.Box(M.Metal, p + q * new Vector3(k * 1.5f - .75f, .75f, .7f), new Vector3(.06f, 1.5f, .06f), q, .5f, false); mb.Tint(Util.Hex("DAD7D0")); mb.Cyl(M.Metal, p + q * new Vector3(-.95f, 1.62f, .72f), .29f, .29f, 1.9f, 10, .4f, true, false, q * Quaternion.Euler(0, 0, -90));
            mb.Tint(Util.Hex("22324A")); mb.Box(M.Metal, p + q * new Vector3(0, .78f, -.05f), new Vector3(1.7f, .07f, 1.75f), q * Quaternion.Euler(-42, 0, 0), .5f);
        }
        void CafeTable(Vector3 p, bool umbrella)
        {
            bool d0 = mb.detail; mb.detail = true; mb.Tint(Util.Hex("8F6B4A")); mb.Cyl(M.Wood, p + Vector3.up * .7f, .4f, .4f, .04f, 10, .6f, true, false); mb.Tint(Dark); mb.Beam(M.Metal, p, p + Vector3.up * .7f, .06f, .06f); int n = r.I(2, 5); float a0 = r.R(0, 6);
            for (int k = 0; k < n; k++) { var q = Quaternion.Euler(0, a0 * 57 + k * 360f / n, 0); Vector3 c = p + q * new Vector3(0, 0, .8f); mb.Tint(Util.Hex("3C78A0")); mb.Box(M.Wood, c + Vector3.up * .44f, new Vector3(.4f, .04f, .4f), q, .6f, false); mb.Box(M.Wood, c + q * new Vector3(0, .72f, .19f), new Vector3(.4f, .5f, .03f), q, .6f, false); for (int e = 0; e < 4; e++) mb.Box(M.Wood, c + q * new Vector3(e % 2 * .34f - .17f, .22f, e / 2 * .34f - .17f), new Vector3(.035f, .44f, .035f), q, .6f, false, 48); }
            if (umbrella) { mb.detail = false; mb.Tint(Util.Hex("D8D4CC")); mb.Beam(M.Metal, p, p + Vector3.up * 2.6f, .06f, .06f); mb.Tint(Util.Hex(r.P(.5f) ? "E9E1CE" : r.P(.5f) ? "C8503A" : "2F7FA8")); mb.misc = 2; for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4, b = (k + 1) * Mathf.PI / 4; Vector3 t = p + Vector3.up * 2.7f, A = p + new Vector3(Mathf.Cos(a) * 1.5f, 2.2f, Mathf.Sin(a) * 1.5f), B = p + new Vector3(Mathf.Cos(b) * 1.5f, 2.2f, Mathf.Sin(b) * 1.5f); mb.Quad(M.Cloth, A, t, t, B, Vector2.zero, Vector2.up, Vector2.up, Vector2.right, true); } }
            mb.detail = d0;
        }
        void Lamp(Vector3 p, Vector3 dir, bool classic)
        {
            mb.At(p); mb.district = City.DistrictAt(p); mb.Tint(Util.Hex("34424A")); mb.detail = false; float h = classic ? 3.9f : 6.2f; mb.Cyl(M.Metal, p, .13f, .11f, .5f, 8, .5f, false, false); mb.Cyl(M.Metal, p, .06f, .045f, h, 6, .5f, false, false); Vector3 e;
            if (classic) { e = p + Vector3.up * (h + .1f); mb.Cyl(M.Metal, e + Vector3.up * .3f, .26f, .03f, .2f, 8, .5f, false, false); mb.Cyl(M.Metal, e - Vector3.up * .14f, .08f, .14f, .06f, 8, .5f, false, false); mb.Tint(Util.Hex("FFCF8A")); mb.Dome(M.Glow, e - Vector3.up * .06f, .17f, .32f, 8, 3, 1, false); e += Vector3.up * .1f; }
            else { e = p + Vector3.up * h + dir * 1.5f; mb.Beam(M.Metal, p + Vector3.up * (h - .05f), e, .06f, .06f); mb.Box(M.Metal, e, new Vector3(.28f, .09f, .6f), Quaternion.LookRotation(dir), .5f, false); mb.Tint(Util.Hex("FFD9A0")); mb.Box(M.Glow, e - Vector3.up * .055f, new Vector3(.22f, .03f, .5f), Quaternion.LookRotation(dir), 1, false); }
            City.lamps.Add(e);
        }
        void Car(Vector3 p, float yaw)
        {
            string[] cs = { "C9CCCE", "2B3036", "8E2F2A", "2E5478", "E6E2DA", "6F7A68", "C49A3A", "B8BDC2" }; mb.At(p); mb.detail = false; Color body = Util.Hex(cs[r.I(0, cs.Length)]); var q = Quaternion.Euler(0, yaw, 0); Vector3 V(float x, float y, float z) { return p + q * new Vector3(x, y, z); }
            // side profile (z, y) front -> back, with a narrower cabin
            float[] pz = { 2.02f, 2.0f, 1.15f, .55f, -.75f, -1.45f, -1.95f, -2.0f }, py = { .38f, .72f, .9f, 1.42f, 1.46f, .98f, .92f, .4f }, pw = { .78f, .83f, .84f, .66f, .66f, .82f, .8f, .78f }; mb.Tint(body);
            for (int k = 0; k + 1 < pz.Length; k++)
            {
                bool gl = k == 2 || k == 4; Vector3 a = V(-pw[k], py[k], pz[k]), b = V(-pw[k + 1], py[k + 1], pz[k + 1]), c = V(pw[k + 1], py[k + 1], pz[k + 1]), d = V(pw[k], py[k], pz[k]);
                if (gl) { mb.Tint(Util.Hex("1C2A33")); mb.misc = .99f; } mb.Quad(M.Metal, d, c, b, a, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); mb.Tint(body);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 lo0 = V(s * .8f, .3f, pz[k]), lo1 = V(s * .8f, .3f, pz[k + 1]), m0 = V(s * pw[k], Mathf.Min(py[k], .92f), pz[k]), m1 = V(s * pw[k + 1], Mathf.Min(py[k + 1], .92f), pz[k + 1]), t0 = V(s * pw[k], py[k], pz[k]), t1 = V(s * pw[k + 1], py[k + 1], pz[k + 1]);
                    if (s > 0) mb.Quad(M.Metal, lo0, m0, m1, lo1, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); else mb.Quad(M.Metal, lo1, m1, m0, lo0, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                    if (k >= 2 && k <= 4) { mb.Tint(Util.Hex("1C2A33")); if (s > 0) mb.Quad(M.Metal, m0, t0, t1, m1, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); else mb.Quad(M.Metal, m1, t1, t0, m0, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); mb.Tint(body); }
                }
            }
            for (int k = 0; k < 4; k++) { float s = k % 2 * 2 - 1, z = k < 2 ? 1.25f : -1.25f; mb.Tint(Util.Hex("1E1E20")); mb.Cyl(M.Plaster, V(s * .62f, .32f, z), .33f, .33f, .22f, 12, .5f, false, false, q * Quaternion.Euler(0, 0, -90 * s)); mb.Tint(Util.Hex("A8ACB0")); mb.Cyl(M.Metal, V(s * .845f, .32f, z), .3f, .19f, .012f, 10, .5f, true, false, q * Quaternion.Euler(0, 0, -90 * s)); }
            mb.Tint(Util.Hex("FFF2D8")); for (int s = -1; s <= 1; s += 2) { mb.Box(M.Plaster, V(s * .58f, .64f, 2.0f), new Vector3(.32f, .14f, .05f), q, 1, false); } mb.Tint(Util.Hex("B02A22")); for (int s = -1; s <= 1; s += 2) mb.Box(M.Plaster, V(s * .62f, .72f, -1.98f), new Vector3(.26f, .14f, .05f), q, 1, false); mb.Tint(Util.Hex("202326")); mb.Box(M.Plaster, V(0, .36f, 0), new Vector3(1.55f, .16f, 3.95f), q, 1, false);
        }
        void Crates(Vector3 p, int n)
        {
            mb.At(p); mb.detail = false; for (int k = 0; k < n; k++) { float s = r.R(.6f, 1.05f); Vector3 c = Y(p + new Vector3(r.R(-1.3f, 1.3f), 0, r.R(-1.3f, 1.3f)), s * .5f + .1f); if (k > n / 2) c.y += .85f; if (r.P(.7f)) { mb.Tint(Util.Hex(r.P(.5f) ? "B08D62" : "8F7350")); mb.Box(M.Wood, c, Vector3.one * s, Quaternion.Euler(0, r.R(0, 90), 0), .7f); } else { mb.Tint(Util.Hex(new[] { "3C6C8E", "8C3B2C", "5C6B4C" }[r.I(0, 3)])); c.y -= s * .5f; mb.Cyl(M.Metal, c, .3f, .3f, .9f, 10, .5f); } }
        }
        void Container(Vector3 p, float yaw, int stack)
        {
            mb.At(p); mb.detail = false; for (int k = 0; k < stack; k++) { mb.Tint(Util.Hex(new[] { "A8442E", "2F658C", "3F7A5C", "C98A2E", "7B7F84", "7A3A55" }[r.I(0, 6)])); var q = Quaternion.Euler(0, yaw + r.R(-2, 2), 0); Vector3 c = p + Vector3.up * (1.3f + k * 2.6f); mb.Box(M.Corrugated, c, new Vector3(2.44f, 2.56f, 6.06f), q, .5f, true, 32); mb.Tint(Color.Lerp(mb.tint, Dark, .35f)); for (int e = 0; e < 4; e++) mb.Box(M.Metal, c + q * new Vector3(e % 2 * 2.4f - 1.2f, 0, e / 2 * 6f - 3f), new Vector3(.16f, 2.6f, .16f), q, .5f, false, 48); }
        }
        // ------------------------------------------------------------------ electric hardware
        Pyl Pylon(Vector3 p, float h, int d)
        {
            Vector3 dir = Vector3.zero; int key = -1; float bd = 1e9f; foreach (var l in HvLines) foreach (int n in l) { float dd = Util.FlatDist(BlockCenter(n), p); if (dd < bd) { bd = dd; key = n; } }
            foreach (var l in HvLines) for (int k = 0; k < l.Length; k++) if (l[k] == key) { for (int e = -1; e <= 1; e += 2) if (k + e >= 0 && k + e < l.Length) { Vector3 v = Util.Flat(BlockCenter(l[k + e]) - BlockCenter(key)).normalized; if (Vector3.Dot(v, dir) < -.01f) v = -v; dir += v; } }
            if (dir.sqrMagnitude < .1f) dir = Vector3.forward; dir.Normalize(); Vector3 arm = Vector3.Cross(Vector3.up, dir); mb.At(p); mb.detail = false; mb.Tint(Util.Hex("8C959B")); var q = Quaternion.LookRotation(dir); p.y -= .3f;
            Vector3 L(int c, float y) { float w = Mathf.Lerp(1.75f, .42f, Mathf.Pow(y / h, .8f)); return p + q * new Vector3(c == 0 || c == 3 ? -w : w, y, c < 2 ? -w : w); }
            int lv = 7; for (int k = 0; k < lv; k++) { float y0 = h * k / lv, y1 = h * (k + 1) / lv; for (int c = 0; c < 4; c++) { mb.Beam(M.Metal, L(c, y0), L(c, y1), .16f, .16f, .5f); mb.Beam(M.Metal, L(c, y0), L((c + 1) & 3, y1), .07f, .07f, .5f); mb.Beam(M.Metal, L((c + 1) & 3, y0), L(c, y1), .07f, .07f, .5f); mb.Beam(M.Metal, L(c, y1), L((c + 1) & 3, y1), .08f, .08f, .5f); } }
            for (int c = 0; c < 4; c++) { mb.Tint(Util.Hex("B9B2A6")); mb.Box(M.Concrete, L(c, 0) + Vector3.up * .3f, new Vector3(.7f, .8f, .7f), q, .4f); } mb.Tint(new Color(1, 1, 1, 0)); // solid proxy so the tower can be climbed
            for (int c = 0; c < 4; c++) mb.Col(L(c, 0), L(c, h), L((c + 1) & 3, h), L((c + 1) & 3, 0)); mb.Col(L(0, h), L(3, h), L(2, h), L(1, h)); mb.Tint(Util.Hex("8C959B"));
            for (int k = 0; k < 2; k++) { float y = h - 1.5f - k * 4.2f, w = 3.3f + k; for (int s = -1; s <= 1; s += 2) { Vector3 t = p + arm * s * w + Vector3.up * y; mb.Beam(M.Metal, p + arm * s * .3f + Vector3.up * (y + .9f), t, .1f, .1f); mb.Beam(M.Metal, p + arm * s * .5f + dir * .3f + Vector3.up * y, t, .1f, .1f); mb.Beam(M.Metal, p + arm * s * .5f - dir * .3f + Vector3.up * y, t, .1f, .1f); mb.Tint(Util.Hex("7E4A3A")); for (int e = 0; e < 5; e++) mb.Cyl(M.Metal, t - Vector3.up * (.14f + e * .16f), .13f, .07f, .09f, 8, 1, true, false); mb.Tint(Util.Hex("8C959B")); } }
            mb.Beam(M.Metal, L(0, h), p + Vector3.up * (h + 1.8f), .09f, .09f); mb.Beam(M.Metal, L(2, h), p + Vector3.up * (h + 1.8f), .09f, .09f); mb.Tint(Util.Hex("FF4030")); mb.Box(M.Glow, p + Vector3.up * (h + 1.9f), Vector3.one * .22f, q, 1, false); return new Pyl { p = p, h = h, arm = arm };
        }
        void Transformer(Vector3 p, float yaw, bool gang)
        {
            mb.At(p); mb.detail = false; mb.district = City.DistrictAt(p); var q = Quaternion.Euler(0, yaw, 0); mb.Tint(Util.Hex("B7B1A6")); mb.Box(M.Concrete, p + Vector3.up * .1f, new Vector3(2.7f, .3f, 2f), q, .4f); mb.Tint(Util.Hex("8FA196")); mb.Box(M.Metal, p + Vector3.up * 1f, new Vector3(1.7f, 1.5f, 1.05f), q, .4f); mb.Tint(Util.Hex("7E9085")); mb.Box(M.Metal, p + Vector3.up * 1.8f, new Vector3(1.86f, .12f, 1.2f), q, .4f);
            for (int k = 0; k < 7; k++) for (int s = -1; s <= 1; s += 2) mb.Box(M.Metal, p + q * new Vector3(-.72f + k * .24f, .95f, s * .68f), new Vector3(.05f, 1.15f, .3f), q, .4f, false); for (int k = 0; k < 3; k++) { Vector3 b = p + q * new Vector3(-.5f + k * .5f, 1.85f, 0); mb.Tint(Util.Hex("8A4A38")); for (int e = 0; e < 4; e++) mb.Cyl(M.Plaster, b + Vector3.up * e * .13f, .14f, .08f, .11f, 8, 1, true, false); mb.Tint(Metal); mb.Cyl(M.Metal, b + Vector3.up * .5f, .035f, .035f, .2f, 6, 1, true, false); }
            mb.Tint(Util.Hex("7E9085")); mb.Cyl(M.Metal, p + q * new Vector3(.62f, 2.05f, -.2f), .2f, .2f, .9f, 10, .5f, true, false, q * Quaternion.Euler(0, 0, 90)); mb.Tint(Yellow); mb.Box(M.Plaster, p + q * new Vector3(0, 1.1f, -.535f), new Vector3(.42f, .42f, .02f), q * Quaternion.Euler(0, 0, 45), 1, false); mb.Tint(Color.white); mb.misc = 3; mb.Box(M.Glow, p + q * new Vector3(-.6f, 1.45f, -.54f), new Vector3(.12f, .12f, .03f), q, 1, false);
        }
        void Panel(Vector3 p, float yaw) { mb.At(p); mb.district = City.DistrictAt(p); mb.detail = false; var q = Quaternion.Euler(0, yaw, 0); mb.Tint(Util.Hex("9AA39C")); mb.Box(M.Metal, p, new Vector3(.62f, .92f, .26f), q, .5f); mb.Tint(Dark); mb.Beam(M.Metal, p + Vector3.up * .45f, p + Vector3.up * 2.6f, .06f, .06f); mb.Tint(Yellow); mb.Box(M.Plaster, p + q * new Vector3(0, .1f, .135f), new Vector3(.2f, .2f, .012f), q * Quaternion.Euler(0, 0, 45), 1, false); }

        // ------------------------------------------------------------------ cables
        void Wire(Vector3 a, Vector3 b, float sag, bool hv, bool grind)
        {
            float l = Vector3.Distance(a, b); int n = Mathf.Max(6, Mathf.RoundToInt(l / 5)); var p = new List<Vector3>(); for (int k = 0; k <= n; k++) { float t = k / (float)n; p.Add(Vector3.Lerp(a, b, t) - Vector3.up * sag * 4 * t * (1 - t)); }
            mb.detail = false; mb.Tint(Util.Hex("23282C")); for (int k = 0; k < n; k++) { mb.At((p[k] + p[k + 1]) * .5f); mb.Tube(M.Metal, new[] { p[k], p[k + 1] }, hv ? .055f : .035f, 5); } if (grind) City.cables.Add(new Cable(p, hv));
        }
        float TopAt(Vector3 p) { float t = City.H(p.x, p.z); foreach (var b in blds) { if (p.x < b.b.min.x || p.x > b.b.max.x || p.z < b.b.min.z || p.z > b.b.max.z || b.top < t) continue; bool ins = true; for (int k = 0; k < 4 && ins; k++) { Vector3 e = b.q[(k + 1) & 3] - b.q[k], w = p - b.q[k]; if (e.x * w.z - e.z * w.x < 0) ins = false; } if (ins) t = b.top; } return t; }
        bool Clear(Vector3 a, Vector3 b, float sag, float margin) { int n = Mathf.CeilToInt(Vector3.Distance(a, b) / 3); for (int k = 2; k < n - 1; k++) { float t = k / (float)n; Vector3 p = Vector3.Lerp(a, b, t) - Vector3.up * sag * 4 * t * (1 - t); if (TopAt(p) + margin > p.y) return false; } return true; }
        void Lines()
        {
            foreach (var l in HvLines) for (int k = 0; k + 1 < l.Length; k++)
                {
                    Pyl A, B; if (!pylons.TryGetValue(l[k], out A) || !pylons.TryGetValue(l[k + 1], out B)) continue; Vector3 dir = Util.Flat(B.p - A.p).normalized, left = Vector3.Cross(Vector3.up, dir); float sa = Mathf.Sign(Vector3.Dot(A.arm, left)), sb = Mathf.Sign(Vector3.Dot(B.arm, left)); float len = Vector3.Distance(A.p, B.p);
                    for (int e = 0; e < 2; e++) for (int s = -1; s <= 1; s += 2) { float w = 3.3f + e, dy = -1.5f - e * 4.2f - .95f; Wire(A.p + A.arm * sa * s * w + Vector3.up * (A.h + dy), B.p + B.arm * sb * s * w + Vector3.up * (B.h + dy), len * .035f, true, true); }
                }
            for (int d = 0; d < 8; d++)
            {
                var rs = City.roofs.FindAll(x => x.flat && x.district == d && x.area > 40 && x.p != null && x.c.x < City.X0 + (City.NX - 1) * City.Step + 5); var poles = new List<Vector3>(); var used = new HashSet<Roof>(); if (rs.Count == 0) continue; int lines = 0;
                Vector3 Pole(Roof f) { Vector3 b = H(f.p[r.I(0, 4)], f.y); mb.At(b); mb.detail = false; mb.Tint(Util.Hex("6F5A46")); mb.Cyl(M.Wood, b, .11f, .08f, 4.4f, 7, .6f, true, true); mb.Tint(Metal); mb.Beam(M.Metal, b + new Vector3(-.6f, 4.1f, 0), b + new Vector3(.6f, 4.1f, 0), .08f, .08f); return b + Vector3.up * 4.3f; }
                foreach (var kv in pylons) { if (City.DistrictAt(kv.Value.p) != d) continue; Roof best = null; float bd = 1e9f; foreach (var f in rs) { float dd = Util.FlatDist(f.c, kv.Value.p); if (dd > 14 && dd < 62 && dd < bd && !used.Contains(f)) { Vector3 t = H(f.p[0], f.y + 4.3f); if (Clear(kv.Value.p + Vector3.up * (kv.Value.h - 7), t, .6f, 1.2f)) { bd = dd; best = f; } } } if (best != null) { used.Add(best); var t = Pole(best); Wire(kv.Value.p + Vector3.up * (kv.Value.h - 7), t, .8f, false, true); poles.Add(t); } }
                if (poles.Count == 0) { var f = rs[r.I(0, rs.Count)]; used.Add(f); poles.Add(Pole(f)); }
                for (int it = 0; it < 80 && lines < 12; it++)
                {
                    Vector3 a = poles[it < 20 ? poles.Count - 1 - it % Mathf.Min(poles.Count, 3) : r.I(0, poles.Count)]; Roof best = null; float bs = 1e9f; Vector3 bp = a; foreach (var f in rs) { if (used.Contains(f)) continue; float dd = Util.FlatDist(f.c, a); if (dd < 22 || dd > 66) continue; Vector3 t = H(f.p[0], f.y + 4.3f); float sc = Mathf.Abs(dd - 42) + r.R(0, 14) + Mathf.Abs(t.y - a.y); if (sc < bs && Clear(a, t, dd * .03f, 1.3f)) { bs = sc; best = f; } }
                    if (best == null) continue; used.Add(best); var tp = Pole(best); if (!Clear(a, tp, 1.2f, .3f)) { used.Add(best); } Wire(a, tp, Vector3.Distance(a, tp) * .03f, false, true); Wire(a + new Vector3(.45f, -.2f, 0), tp + new Vector3(.45f, -.2f, 0), Vector3.Distance(a, tp) * .036f, false, false); poles.Add(tp); lines++;
                }
            }
        }
        void Nodes()
        {
            int id = 0; for (int d = 0; d < 8; d++)
            {
                int n = 0; foreach (var g in gardenSpots) if (g.district == d && n < 3 && g.tag == "trafo") { Transformer(g.pos, g.yaw, false); City.nodes.Add(new PowerNode { pos = g.pos, yaw = g.yaw, district = d, kind = NodeKind.Transformer, id = id++ }); n++; }
                var rs = City.roofs.FindAll(x => x.flat && x.district == d && x.area > 55 && x.p != null && x.c.x < City.X0 + (City.NX - 1) * City.Step + 5); int tries = 0; var pts = new List<Vector3>();
                while (n < 7 && rs.Count > 0 && tries++ < 200) { var f = rs[r.I(0, rs.Count)]; bool near = false; foreach (var q in pts) if (Util.FlatDist(q, f.c) < 26) near = true; if (near && tries < 150) continue; pts.Add(f.c); Vector3 X = f.p[1] - f.p[0]; float yaw = Mathf.Atan2(X.x, X.z) * Mathf.Rad2Deg + 90; Transformer(f.c, yaw, false); City.nodes.Add(new PowerNode { pos = f.c, yaw = yaw, district = d, kind = NodeKind.Transformer, id = id++ }); n++; }
                var ps = panelSpots.FindAll(x => x.district == d); for (int k = 0; k < 14 && ps.Count > 0; k++) { int i = r.I(0, ps.Count); var s = ps[i]; ps.RemoveAt(i); Panel(s.pos, s.yaw); City.nodes.Add(new PowerNode { pos = s.pos, yaw = s.yaw, district = d, kind = NodeKind.Panel, id = id++ }); }
            }
            City.nodes.Add(new PowerNode { pos = City.plant, district = 4, kind = NodeKind.Core, id = id++ });
        }
        void StreetFurniture()
        {
            for (int i = 0; i < City.NX; i++) for (int j = 0; j < City.NZ; j++) for (int k = 0; k < 2; k++)
                    {
                        int i2 = i + (k == 0 ? 1 : 0), j2 = j + (k == 1 ? 1 : 0); if (i2 >= City.NX || j2 >= City.NZ) continue; Vector3 a = City.cross[i, j], b = City.cross[i2, j2]; Vector3 x = Util.Flat(b - a); float L = x.magnitude; x /= L; Vector3 n = Vector3.Cross(Vector3.up, x); float w = (k == 0 ? City.rowW[j] : City.colW[i]) * .5f; int d = City.DistrictAt((a + b) * .5f); bool main = w > 4; mb.district = d;
                        Vector3 P(float s, float o, float y = 0) { return Y(Util.Flat(a) + x * s + n * o, y); }
                        float yaw = Mathf.Atan2(x.x, x.z) * Mathf.Rad2Deg; bool classic = d == 2 || d == 3 || d == 5 || d == 6 || d == 7;
                        if (main || (i + j) % 2 == 0) { int c = main ? 2 : 1; for (int e = 0; e < c; e++) { float s = L * (e + .5f) / c + r.R(-1, 1); float sd = (e + i + j) % 2 == 0 ? 1 : -1; Lamp(P(s, sd * (w + .35f), .15f), -n * sd, classic); } }
                        if (d != 3 && r.P(main ? .75f : .28f) && i > 0) { int c = main ? r.I(1, 4) : 1; for (int e = 0; e < c; e++) { float s = r.R(8, L - 8), sd = r.P(.5f) ? 1 : -1; if (!main) sd = 1; Car(P(s, sd * (w - 1.05f), .03f), yaw + (r.P(.5f) ? 180 : 0) + r.R(-2, 2)); if (!main) break; } }
                        if ((d == 0 || d == 1) && r.P(.4f)) Crates(P(r.R(8, L - 8), (w + .6f) * (r.P(.5f) ? 1 : -1)), r.I(3, 7));
                        if (d == 5 && !main && r.P(.7f)) for (float s = 6; s < L - 6; s += r.R(4.5f, 7)) { mb.At(P(s, 0)); mb.Tint(Util.Hex(new[] { "E8DCC2", "C8573C", "3E86A8", "E2B24C", "EFE8DA" }[r.I(0, 5)])); mb.misc = 2; float y0 = P(s, 0).y + r.R(4.2f, 5.2f), dw = r.R(1.3f, 2f), o = w + 1.1f; Vector3 c0 = H(P(s - dw, -o), y0 + r.R(-.4f, .4f)), c1 = H(P(s - dw, o), y0 + r.R(-.4f, .4f)), c2 = H(P(s + dw, o), y0 + r.R(-.4f, .4f)), c3 = H(P(s + dw, -o), y0 + r.R(-.4f, .4f)); mb.Quad(M.Cloth, c0, c1, c2, c3, Vector2.zero, Vector2.up, Vector2.one, Vector2.right, true); }
                        if ((d == 3 || d == 5 || d == 2) && !main && r.P(.35f)) { mb.detail = true; Vector3 m = P(L * .5f, 0); float y0 = m.y + 5.4f; mb.At(m); mb.Tint(Dark); Vector3 A = H(P(L * .3f, -w - 1), y0), B = H(P(L * .7f, w + 1), y0); int ns = 14; for (int e = 0; e < ns; e++) { float t0 = e / (float)ns, t1 = (e + 1f) / ns; Vector3 p0 = Vector3.Lerp(A, B, t0) - Vector3.up * 3f * t0 * (1 - t0), p1 = Vector3.Lerp(A, B, t1) - Vector3.up * 3f * t1 * (1 - t1); mb.Tint(Dark); mb.Beam(M.Metal, p0, p1, .015f, .015f); mb.Tint(Util.Hex("FFC878")); mb.Box(M.Glow, p1 - Vector3.up * .08f, Vector3.one * .09f, Quaternion.identity, 1, false); } mb.detail = false; }
                        if (d == 2 && i == 0 && k == 1) { }
                        if (r.P(.5f)) { mb.detail = true; Vector3 p = P(r.R(6, L - 6), w + .5f, .16f); mb.At(p); mb.Tint(Util.Hex(r.P(.5f) ? "3F5F4C" : "50565C")); mb.Cyl(M.Metal, p, .26f, .3f, .85f, 10, .5f); mb.detail = false; }
                    }
        }
        void Garden(Lot l, int d)
        {
            var q = l.q; Vector3 c = (q[0] + q[1] + q[2] + q[3]) * .25f; mb.At(c); mb.district = d; float w = Vector3.Distance(q[0], q[1]); mb.Tint(Util.Hex("D9CFB8")); var o = Inset(q, .2f);
            for (int e = 0; e < 4; e++) if (e != 0) { Vector3 a = o[e], b = o[(e + 1) & 3]; int n = 4; for (int k = 0; k < n; k++) { Vector3 p0 = Vector3.Lerp(a, b, k / (float)n), p1 = Vector3.Lerp(a, b, (k + 1f) / n), m = (p0 + p1) * .5f; float y0 = City.H(m.x, m.z); mb.Box(M.Stone, H(m, y0 + .35f), new Vector3(Vector3.Distance(p0, p1), 1.1f, .35f), Quaternion.LookRotation(Vector3.Cross(p1 - p0, Vector3.up)), .33f); } }
            bool tr = r.P(.55f); if (tr) gardenSpots.Add(new Spot { pos = Y(c, .16f), yaw = r.I(0, 4) * 90, district = d, tag = "trafo" }); int t = r.I(1, 4);
            for (int k = 0; k < t; k++) { Vector3 p = Y(Bil(o, r.R(.15f, .85f), r.R(.2f, .85f)), .1f); if (tr && Util.FlatDist(p, c) < 2.6f) continue; if (d == 2 && r.P(.6f)) Palm(p, r.R(5, 8)); else if (r.P(.7f)) Olive(p, r.R(1, 1.5f), true); else Cypress(p, r.R(6, 10)); }
            if (d == 2 || d == 3 || d == 5) for (int k = 0; k < 3; k++) CafeTable(Y(Bil(o, r.R(.15f, .85f), r.R(.05f, .3f)), .17f), r.P(.6f));
        }
        void Camps()
        {
            // Gang hangouts: open crossings and squares, far enough from each other
            for (int d = 0; d < 8; d++)
            {
                int c = 0; for (int it = 0; it < 60 && c < (d == 0 ? 5 : 3); it++) { int i = r.I(d < 4 ? 0 : 5, d < 4 ? 4 : 10), j = (d % 4) * 4 + r.I(0, 4); Vector3 p = City.cross[i, j]; bool near = false; foreach (var s in City.camps) if (Util.FlatDist(s.pos, p) < 60) near = true; if (near) continue; City.camps.Add(new Spot { pos = Y(p, .05f), district = d, tag = "camp" }); c++; Vector3 q = Y(p + new Vector3(City.colW[i] * .5f + 1.2f, 0, City.rowW[j] * .5f + 1.2f), .1f); if (d == 0 || r.P(.6f)) Crates(q, 4); mb.At(q); mb.Tint(Util.Hex("5A3A2A")); mb.Cyl(M.Metal, Y(p + new Vector3(City.colW[i] * .5f + .5f, 0, -City.rowW[j] * .5f - .5f), .15f), .3f, .33f, .9f, 10, .5f, false); }
            }
        }
    }
}
