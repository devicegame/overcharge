using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overcharge
{
    public enum B { Glow, Flare, Spark, Smoke, Ring, Arc, Dark, COUNT }

    /// <summary>Particles, lightning, trails and light flashes in a handful of dynamic meshes.</summary>
    public class Fx
    {
        public static Fx I; struct P { public Vector3 p, v, n; public float life, max, s0, s1, rot, vr, grav, drag, hdr, stretch; public Color c0, c1; public byte mode; }
        class Batch { public Mesh mesh; public List<P> ps = new List<P>(); public List<Vector3> v = new List<Vector3>(); public List<Color> c = new List<Color>(); public List<Vector2> uv = new List<Vector2>(), uv2 = new List<Vector2>(); public List<int> t = new List<int>(); }
        class Arc { public Vector3 a, b; public float w, life, max, jag, re, hdr; public Color c; public int seed; public bool branch; public Transform fa, fb; public Vector3 oa, ob; }
        public class Trail { public List<Vector3> p = new List<Vector3>(); public List<float> t = new List<float>(); public float w, dur, hdr; public Color c; public bool on = true, dead; public void Add(Vector3 q, float now) { if (p.Count > 0 && (p[p.Count - 1] - q).sqrMagnitude < .01f) return; p.Add(q); t.Add(now); } }
        readonly Batch[] bs = new Batch[(int)B.COUNT]; readonly List<Arc> arcs = new List<Arc>(); readonly List<Trail> trails = new List<Trail>(); readonly Light[] lights = new Light[7]; readonly float[] lt = new float[7], lm = new float[7], li = new float[7]; float now; Vector3 camP, camR, camU, camF; const int MaxP = 1400;

        public Fx(Transform root)
        {
            I = this; string[] sp = { "fx_glow", "fx_flare", "fx_spark", "fx_smoke", "fx_ring", "fx_arc", "fx_smoke" };
            for (int i = 0; i < bs.Length; i++) { var g = new GameObject("Fx " + (B)i); g.transform.SetParent(root, false); var b = bs[i] = new Batch { mesh = new Mesh { name = "Fx" + i } }; b.mesh.MarkDynamic(); b.mesh.indexFormat = IndexFormat.UInt32; b.mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 5000); g.AddComponent<MeshFilter>().sharedMesh = b.mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Res.Fx(sp[i], i == (int)B.Smoke || i == (int)B.Dark ? 1 : 0, i == (int)B.Arc ? .15f : .7f, false, i == (int)B.Smoke); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            for (int i = 0; i < lights.Length; i++) { var g = new GameObject("Fx isik " + i); g.transform.SetParent(root, false); lights[i] = g.AddComponent<Light>(); lights[i].type = LightType.Point; lights[i].shadows = LightShadows.None; lights[i].enabled = false; }
        }
        // ---- emitters
        public static void Emit(B b, Vector3 p, Vector3 v, float life, float s0, float s1, Color c0, Color c1, float hdr = 1, float grav = 0, float drag = 0, float vr = 0, float stretch = 0, byte mode = 0, Vector3? n = null)
        {
            if (I == null) return; var l = I.bs[(int)b].ps; if (l.Count > MaxP) return; l.Add(new P { p = p, v = v, life = life, max = life, s0 = s0, s1 = s1, c0 = c0, c1 = c1, hdr = hdr, grav = grav, drag = drag, vr = vr, rot = Util.Rand(0, 6.28f), stretch = stretch, mode = mode, n = n ?? Vector3.up });
        }
        public static Vector3 RandDir() { return new Vector3(Util.Rand(-1, 1), Util.Rand(-1, 1), Util.Rand(-1, 1)).normalized; }
        public static void Sparks(Vector3 p, Vector3 dir, int n, float sp, Color c, float hdr = 6) { for (int i = 0; i < n; i++) { Vector3 v = (dir + RandDir() * .9f).normalized * sp * Util.Rand(.3f, 1.2f); Emit(B.Spark, p, v, Util.Rand(.2f, .7f), Util.Rand(.02f, .05f), .005f, c, Util.A(c, .2f), hdr, -14, 1.5f, 0, .045f); } }
        public static void Flash(Vector3 p, float size, Color c, float life = .14f, float hdr = 5) { Emit(B.Glow, p, Vector3.zero, life, size, size * 1.3f, c, Util.A(c, 0), hdr); Emit(B.Flare, p, Vector3.zero, life * .8f, size * 1.5f, size * .5f, c, Util.A(c, 0), hdr); }
        public static void Ring(Vector3 p, float r0, float r1, Color c, float life = .5f, float hdr = 3, Vector3? n = null) { Emit(B.Ring, p, Vector3.zero, life, r0, r1, c, Util.A(c, 0), hdr, 0, 0, 0, 0, 2, n); }
        public static void Smoke(Vector3 p, int n, float size, Color c, float up = 1.2f, float life = 2.2f, float spread = .6f) { for (int i = 0; i < n; i++) Emit(B.Smoke, p + RandDir() * spread, RandDir() * spread * .8f + Vector3.up * up * Util.Rand(.5f, 1.3f), life * Util.Rand(.7f, 1.3f), size * Util.Rand(.5f, 1), size * Util.Rand(1.6f, 2.6f), c, Util.A(c, 0), 1, 0, .7f, Util.Rand(-.6f, .6f)); }
        public static void Scorch(Vector3 p, Vector3 n, float s) { Emit(B.Dark, p + n * .03f, Vector3.zero, 26, s, s, new Color(.012f, .011f, .012f, .8f), new Color(.012f, .011f, .012f, 0), 1, 0, 0, 0, 0, 2, n); }
        public static void Bolt(Vector3 a, Vector3 b, float w, Color c, float life = .16f, float jag = .12f, bool branch = true, float hdr = 7, Transform fa = null, Transform fb = null) { if (I == null || I.arcs.Count > 90) return; var x = new Arc { a = a, b = b, w = w, c = c, life = life, max = life, jag = jag, seed = Util.RandI(0, 99999), branch = branch, hdr = hdr, fa = fa, fb = fb }; if (fa) x.oa = fa.InverseTransformPoint(a); if (fb) x.ob = fb.InverseTransformPoint(b); I.arcs.Add(x); }
        public static void Light(Vector3 p, Color c, float intensity, float range, float life) { if (I == null) return; int k = 0; float m = 1e9f; for (int i = 0; i < I.lights.Length; i++) { float s = I.lt[i] <= 0 ? -1 : I.li[i] * I.lt[i] / I.lm[i]; if (s < m) { m = s; k = i; } } var l = I.lights[k]; l.transform.position = p; l.color = c; l.range = range; I.li[k] = intensity; I.lt[k] = I.lm[k] = life; l.enabled = true; l.intensity = intensity; }
        public static Trail NewTrail(float w, float dur, Color c, float hdr) { var t = new Trail { w = w, dur = dur, c = c, hdr = hdr }; if (I != null) I.trails.Add(t); return t; }
        public static void Explosion(Vector3 p, float r, Color c, bool fire = false)
        {
            Flash(p, r * 1.5f, c, .22f, 9); Ring(p, r * .2f, r * 1.7f, c, .45f, 4); Sparks(p, Vector3.up, 26, 13, c, 8); Light(p + Vector3.up, c, 260, r * 5, .4f); Color sm = fire ? new Color(.12f, .10f, .10f, .8f) : new Color(.35f, .36f, .40f, .45f); Smoke(p, 9, r * .45f, sm, 2.2f, 2.4f, r * .35f); if (fire) for (int i = 0; i < 14; i++) Emit(B.Glow, p + RandDir() * r * .3f, RandDir() * r * 1.2f + Vector3.up * 2, Util.Rand(.3f, .7f), r * .5f, r * .1f, new Color(1, .55f, .2f, .9f), new Color(.8f, .1f, .02f, 0), 4, 2, 2); for (int i = 0; i < 5; i++) Bolt(p, p + (RandDir() + Vector3.up * .3f) * r, .09f, c, .22f, .2f); Cam.Shake(p, r * .16f, 40);
        }
        /// <summary>The overcharge release: ring, sparks and arcs around the hero without whiting out the picture.</summary>
        public static void Burst(Vector3 p, float r, Color c) { Flash(p, r * .55f, c, .16f, 2.2f); Ring(p - Vector3.up, r * .2f, r * 2.1f, c, .6f, 3); Ring(p, r * .1f, r * 1.2f, c, .35f, 2); Sparks(p, Vector3.up, 34, 14, c, 7); Light(p + Vector3.up * 1.5f, c, 70, r * 4, .5f); for (int i = 0; i < 11; i++) Bolt(p, p + (RandDir() + Vector3.up * .25f) * r * Util.Rand(.6f, 1.2f), .06f, c, .3f, .2f); Cam.Shake(p, r * .16f, 40); }
        /// <summary>Little crackling arcs crawling over a point, for charged objects.</summary>
        public static void Crackle(Vector3 p, float r, Color c, float chance) { if (Util.Rand(0, 1) > chance) return; Vector3 a = p + RandDir() * r, b = p + RandDir() * r; Bolt(a, b, .022f, c, .1f, .22f, false, 5); if (Util.Rand(0, 1) < .3f) Emit(B.Glow, a, Vector3.zero, .1f, r * .5f, r * .3f, c, Util.A(c, 0), 1.5f); }

        // ---- frame
        public void Tick(Transform cam, float dt)
        {
            now += dt; camP = cam.position; camR = cam.right; camU = cam.up; camF = cam.forward; for (int k = 0; k < bs.Length; k++) { bs[k].v.Clear(); bs[k].c.Clear(); bs[k].uv.Clear(); bs[k].uv2.Clear(); bs[k].t.Clear(); }
            for (int k = 0; k < bs.Length; k++)
            {
                var b = bs[k]; for (int i = b.ps.Count - 1; i >= 0; i--)
                {
                    var p = b.ps[i]; p.life -= dt; if (p.life <= 0) { b.ps[i] = b.ps[b.ps.Count - 1]; b.ps.RemoveAt(b.ps.Count - 1); continue; } p.v.y += p.grav * dt; if (p.drag > 0) p.v *= Mathf.Exp(-p.drag * dt); p.p += p.v * dt; p.rot += p.vr * dt; b.ps[i] = p; float t = 1 - p.life / p.max, s = Mathf.Lerp(p.s0, p.s1, k == (int)B.Smoke || k == (int)B.Ring ? 1 - (1 - t) * (1 - t) : t); Color c = Color.Lerp(p.c0, p.c1, k == (int)B.Dark ? Mathf.Clamp01(t * 4 - 3) : t); if (k == (int)B.Smoke) c.a *= Mathf.Min(1, t * 6); Vector3 x, y;
                    if (p.mode == 2) { x = Vector3.Cross(p.n, Mathf.Abs(p.n.y) > .9f ? Vector3.forward : Vector3.up).normalized * s; y = Vector3.Cross(x, p.n).normalized * s; } else if (p.stretch > 0) { Vector3 d = p.v; float l = d.magnitude; if (l < .01f) d = camU; else d /= l; y = d * (s + l * p.stretch); x = Vector3.Cross(d, camP - p.p).normalized * s; } else { float a = Mathf.Cos(p.rot) * s, e = Mathf.Sin(p.rot) * s; if (k == (int)B.Flare) { a = s; e = 0; } x = camR * a + camU * e; y = camU * a - camR * e; } Quad(b, p.p, x, y, c, p.hdr);
                }
            }
            var ab = bs[(int)B.Arc]; for (int i = arcs.Count - 1; i >= 0; i--) { var a = arcs[i]; a.life -= dt; if (a.life <= 0) { arcs.RemoveAt(i); continue; } if (a.fa) a.a = a.fa.TransformPoint(a.oa); if (a.fb) a.b = a.fb.TransformPoint(a.ob); a.re -= dt; if (a.re < 0) { a.re = .045f; a.seed += 17; } float k = a.life / a.max; DrawArc(ab, a.a, a.b, a.w * (.5f + .5f * k), a.jag, a.c, a.hdr * (.4f + .6f * k), a.seed, a.branch ? 2 : 0); }
            for (int i = trails.Count - 1; i >= 0; i--) { var t = trails[i]; while (t.p.Count > 0 && now - t.t[0] > t.dur) { t.p.RemoveAt(0); t.t.RemoveAt(0); } if (t.dead && t.p.Count < 2) { trails.RemoveAt(i); continue; } DrawTrail(ab, t); }
            for (int k = 0; k < bs.Length; k++) { var b = bs[k]; b.mesh.Clear(true); if (b.v.Count == 0) continue; b.mesh.SetVertices(b.v); b.mesh.SetColors(b.c); b.mesh.SetUVs(0, b.uv); b.mesh.SetUVs(1, b.uv2); b.mesh.SetTriangles(b.t, 0, false); b.mesh.bounds = new Bounds(camP, Vector3.one * 5000); }
            for (int i = 0; i < lights.Length; i++) if (lt[i] > 0) { lt[i] -= dt; float k = Mathf.Max(0, lt[i] / lm[i]); lights[i].intensity = li[i] * k * k; if (lt[i] <= 0) lights[i].enabled = false; }
        }
        public float Now { get { return now; } }
        static void Quad(Batch b, Vector3 p, Vector3 x, Vector3 y, Color c, float hdr) { int k = b.v.Count; b.v.Add(p - x - y); b.v.Add(p - x + y); b.v.Add(p + x + y); b.v.Add(p + x - y); for (int i = 0; i < 4; i++) { b.c.Add(c); b.uv2.Add(new Vector2(hdr, 0)); } b.uv.Add(new Vector2(0, 0)); b.uv.Add(new Vector2(0, 1)); b.uv.Add(new Vector2(1, 1)); b.uv.Add(new Vector2(1, 0)); b.t.Add(k); b.t.Add(k + 1); b.t.Add(k + 2); b.t.Add(k); b.t.Add(k + 2); b.t.Add(k + 3); }
        readonly Vector3[] pts = new Vector3[40];
        void DrawArc(Batch b, Vector3 a, Vector3 e, float w, float jag, Color c, float hdr, int seed, int branch)
        {
            float len = Vector3.Distance(a, e); int n = Mathf.Clamp((int)(len / .55f), 4, 34); Vector3 d = (e - a) / Mathf.Max(.001f, len), s = Vector3.Cross(d, Mathf.Abs(d.y) > .9f ? Vector3.right : Vector3.up).normalized, u = Vector3.Cross(s, d); float amp = Mathf.Min(len * jag, 1.6f); for (int i = 0; i <= n; i++) { float t = i / (float)n, env = Mathf.Sin(t * Mathf.PI); env = Mathf.Min(1, env * 1.6f); float r1 = Util.Hash(i, seed, 1) - .5f, r2 = Util.Hash(i, seed, 2) - .5f, l1 = Mathf.Sin(t * 5 + seed) * .35f; pts[i] = Vector3.Lerp(a, e, t) + (s * (r1 + l1) + u * r2) * amp * env; } Ribbon(b, pts, n + 1, w, c, hdr, seed * .13f, null); Ribbon(b, pts, n + 1, w * 3.6f, Util.A(c, c.a * .22f), hdr * .5f, seed * .13f, null);
            for (int k = 0; k < branch; k++) { int i0 = 1 + (int)(Util.Hash(seed, k, 5) * (n - 2)); Vector3 p0 = pts[i0], dir = (d + (s * (Util.Hash(seed, k, 6) - .5f) + u * (Util.Hash(seed, k, 7) - .5f)) * 2.4f).normalized; DrawArc(b, p0, p0 + dir * len * (.12f + .2f * Util.Hash(seed, k, 8)), w * .5f, .25f, c, hdr * .6f, seed + 31 + k, 0); }
        }
        void Ribbon(Batch b, Vector3[] p, int n, float w, Color c, float hdr, float u0, float[] fade)
        {
            float u = u0; for (int i = 0; i < n; i++) { Vector3 d = i == 0 ? p[1] - p[0] : i == n - 1 ? p[n - 1] - p[n - 2] : p[i + 1] - p[i - 1], s = Vector3.Cross(d, camP - p[i]).normalized * w * .5f; if (i > 0) u += Vector3.Distance(p[i], p[i - 1]) * .35f; float f = fade == null ? 1 : fade[i]; int k = b.v.Count; b.v.Add(p[i] - s); b.v.Add(p[i] + s); Color q = c; q.a *= f; b.c.Add(q); b.c.Add(q); b.uv.Add(new Vector2(u, 0)); b.uv.Add(new Vector2(u, 1)); b.uv2.Add(new Vector2(hdr, 0)); b.uv2.Add(new Vector2(hdr, 0)); if (i > 0) { b.t.Add(k - 2); b.t.Add(k - 1); b.t.Add(k + 1); b.t.Add(k - 2); b.t.Add(k + 1); b.t.Add(k); } }
        }
        void DrawTrail(Batch b, Trail t) { int n = t.p.Count; if (n < 2) return; if (n > 60) { t.p.RemoveRange(0, n - 60); t.t.RemoveRange(0, n - 60); n = 60; } var p = t.p.ToArray(); var f = new float[n]; for (int i = 0; i < n; i++) f[i] = Mathf.Clamp01(1 - (now - t.t[i]) / t.dur); Ribbon(b, p, n, t.w, t.c, t.hdr, now * -2, f); }
        public void ClearAll() { foreach (var b in bs) b.ps.Clear(); arcs.Clear(); }
    }
}
