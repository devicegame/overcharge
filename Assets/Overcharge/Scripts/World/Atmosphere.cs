using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overcharge
{
    /// <summary>Sun, sky, fog, sea, street-lamp lights and the weather mood that follows karma and blackouts.</summary>
    public class Atmosphere
    {
        public static Atmosphere I; public Light sun; public float karma, storm, stormTarget, flash; float builtKarma = 9, builtStorm = 9; readonly Light[] lamps = new Light[10]; Material sky; Cubemap cube; float lampT, thunderT = 8; readonly int[] lampIdx = new int[10]; readonly float[] lampI = new float[10]; Gulls gulls; public Transform water; public float fogMul = 1;
        static readonly int PSun = Shader.PropertyToID("_OCSun"), PCol = Shader.PropertyToID("_OCSunCol"), PFog = Shader.PropertyToID("_OCFog"), PMood = Shader.PropertyToID("_OCMood"), PA = Shader.PropertyToID("_OCPowerA"), PB = Shader.PropertyToID("_OCPowerB");

        public Atmosphere(Transform root)
        {
            I = this; var g = new GameObject("Gunes"); g.transform.SetParent(root, false); g.transform.rotation = Quaternion.LookRotation(-City.Sun); sun = g.AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = 1; RenderSettings.sun = sun;
            sky = Res.NewMat("Sky"); RenderSettings.skybox = sky; RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Custom; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = 1;
            for (int i = 0; i < lamps.Length; i++) { var l = new GameObject("Lamba " + i); l.transform.SetParent(root, false); lamps[i] = l.AddComponent<Light>(); lamps[i].type = LightType.Point; lamps[i].range = 15; lamps[i].color = Util.Hex("FFB765"); lamps[i].shadows = LightShadows.None; lamps[i].intensity = 0; lampIdx[i] = -1; }
            var w = new GameObject("Deniz"); w.transform.SetParent(root, false); water = w.transform; var m = new Mesh { name = "Deniz" }; var v = new List<Vector3>(); var t = new List<int>(); float[] xs = { -3000, -900, -300, -100, -30, 1 }, zs = { -3000, -1000, -400, -150, 0, 150, 400, 1000, 3000 };
            foreach (float x in xs) foreach (float z in zs) v.Add(new Vector3(x, 0, z)); for (int a = 0; a < xs.Length - 1; a++) for (int b = 0; b < zs.Length - 1; b++) { int k = a * zs.Length + b; t.Add(k); t.Add(k + 1); t.Add(k + zs.Length + 1); t.Add(k); t.Add(k + zs.Length + 1); t.Add(k + zs.Length); } m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateBounds();
            w.AddComponent<MeshFilter>().sharedMesh = m; var r = w.AddComponent<MeshRenderer>(); r.sharedMaterial = Res.NewMat("Water"); r.sharedMaterial.SetTexture("_BumpMap", Res.Tex("water_N")); r.shadowCastingMode = ShadowCastingMode.Off; gulls = new Gulls(root); Apply(0);
        }
        public static Color SunCol(float karma) { return Color.Lerp(new Color(1f, .69f, .43f), karma < 0 ? new Color(1f, .50f, .28f) : new Color(1f, .76f, .54f), Mathf.Abs(karma)); }
        /// <summary>CPU copy of OCSkyBase from OCCommon.hlsl, used for ambient light and reflections.</summary>
        public Vector3 SkyBase(Vector3 d)
        {
            float y = Mathf.Max(d.y, 0); Vector2 h = new Vector2(d.x + 1e-4f, d.z + 1e-4f).normalized, s2 = new Vector2(City.Sun.x, City.Sun.z).normalized; float s = Mathf.Clamp01(Vector2.Dot(h, s2) * .5f + .5f), s3 = s * s * s; Vector3 zen = new Vector3(.075f, .165f, .36f), mid = Vector3.Lerp(new Vector3(.27f, .34f, .53f), new Vector3(.72f, .41f, .27f), s * s), hor = Vector3.Lerp(new Vector3(.54f, .42f, .48f), new Vector3(1.38f, .60f, .20f), s3);
            Vector3 c = Vector3.Lerp(hor, mid, Util.Smooth(0, .2f, y)); c = Vector3.Lerp(c, zen, Util.Smooth(.06f, .78f, y)); float m = Mathf.Clamp01(Vector3.Dot(d, City.Sun)), m8 = Mathf.Pow(m, 8); Color sc = Color.Lerp(SunCol(karma), new Color(1, .55f, .22f), .4f) * 2.9f; c += new Vector3(sc.r, sc.g, sc.b) * (m8 * .07f + Mathf.Pow(m8, 8) * .20f);
            float a = Mathf.Clamp01(-karma), b = Mathf.Clamp01(karma); c = Vector3.Scale(c, Vector3.Lerp(Vector3.one, new Vector3(1.16f, .74f, .66f), a)); c = Vector3.Scale(c, Vector3.Lerp(Vector3.one, new Vector3(.94f, 1.02f, 1.1f), b)); float g = Vector3.Dot(c, new Vector3(.3f, .55f, .15f)); return Vector3.Lerp(c, new Vector3(.40f, .47f, .62f) * g * .72f, storm * .85f);
        }
        /// <summary>Basis times cosine lobe times basis constant: exactly what the shader's SampleSH expects per unit of radiance (4/n steps).</summary>
        static float ShBasis(int j, Vector3 d) { switch (j) { case 0: return .2352941f; case 1: return .4705882f * d.y; case 2: return .4705882f * d.z; case 3: return .4705882f * d.x; case 4: return .8823529f * d.x * d.y; case 5: return .8823529f * d.y * d.z; case 6: return .0735294f * (3 * d.z * d.z - 1); case 7: return .8823529f * d.x * d.z; default: return .2205882f * (d.x * d.x - d.y * d.y); } }
        void Rebuild()
        {
            builtKarma = karma; builtStorm = storm; var sh = new SphericalHarmonicsL2(); int n = 220; Vector3 bounce = new Vector3(.30f, .20f, .135f) * (1 - storm * .55f); var k = new float[27];
            for (int i = 0; i < n; i++) { float y = 1 - 2 * (i + .5f) / n, r = Mathf.Sqrt(1 - y * y), a = i * 2.39996f; Vector3 d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), c = y > -.02f ? SkyBase(d) : bounce * (1 + .5f * y); c = Vector3.Min(c, new Vector3(1.6f, 1.4f, 1.4f)) * (3.9f / n); for (int j = 0; j < 9; j++) { float b = ShBasis(j, d); k[j] += c.x * b; k[9 + j] += c.y * b; k[18 + j] += c.z * b; } }
            for (int j = 0; j < 27; j++) sh[j / 9, j % 9] = k[j]; // written directly, so the result does not depend on how the engine normalises added lights
            RenderSettings.ambientProbe = sh; const int S = 32; if (!cube) cube = new Cubemap(S, TextureFormat.RGBAHalf, true) { name = "Yansima" }; var px = new Color[S * S];
            for (int f = 0; f < 6; f++) { for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float u = (x + .5f) / S * 2 - 1, v = (y + .5f) / S * 2 - 1; Vector3 d = f == 0 ? new Vector3(1, -v, -u) : f == 1 ? new Vector3(-1, -v, u) : f == 2 ? new Vector3(u, 1, v) : f == 3 ? new Vector3(u, -1, -v) : f == 4 ? new Vector3(u, -v, 1) : new Vector3(-u, -v, -1); d.Normalize(); Vector3 c = d.y > 0 ? SkyBase(d) : Vector3.Lerp(SkyBase(new Vector3(d.x, .01f, d.z).normalized) * .35f, bounce * .6f, Mathf.Clamp01(-d.y * 4)); px[y * S + x] = new Color(c.x, c.y, c.z, 1); } cube.SetPixels(px, (CubemapFace)f); }
            cube.Apply(true); RenderSettings.customReflectionTexture = cube;
        }
        void Apply(float t)
        {
            if (Mathf.Abs(karma - builtKarma) > .08f || Mathf.Abs(storm - builtStorm) > .1f) Rebuild(); Color c = SunCol(karma); sun.color = c; c = Color.Lerp(c, new Color(1, .55f, .22f), .4f); sun.intensity = 3.1f * (1 - storm * .82f) + flash * 1.4f; Color sc = c * 2.9f; Shader.SetGlobalVector(PSun, new Vector4(City.Sun.x, City.Sun.y, City.Sun.z, sun.intensity)); Shader.SetGlobalVector(PCol, new Vector4(sc.r, sc.g, sc.b, 1) * (1 - storm * .8f));
            Shader.SetGlobalVector(PFog, new Vector4(.00125f * (1 + storm * .9f) * fogMul, .013f, 18, .94f)); Shader.SetGlobalVector(PMood, new Vector4(karma, storm, t, flash)); var p = DistrictSim.I != null ? DistrictSim.I.power : null; if (p == null) { Shader.SetGlobalVector(PA, Vector4.one); Shader.SetGlobalVector(PB, Vector4.one); } else { Shader.SetGlobalVector(PA, new Vector4(p[0], p[1], p[2], p[3])); Shader.SetGlobalVector(PB, new Vector4(p[4], p[5], p[6], p[7])); }
        }
        public void Strike(Vector3 at) { flash = 1; Sfx.Play("thunder", at, 1, Util.Rand(.85f, 1.1f), 400); }
        public void Tick(Vector3 cam, float t, float dt)
        {
            storm = Mathf.MoveTowards(storm, stormTarget, dt * .35f); flash = Mathf.Max(0, flash - dt * (flash > .5f ? 5 : 2.2f)); if (storm > .45f) { thunderT -= dt; if (thunderT < 0) { thunderT = Util.Rand(3, 9); Strike(cam + new Vector3(Util.Rand(-200, 200), 120, Util.Rand(-200, 200))); } }
            Apply(t); lampT -= dt; if (lampT <= 0 && City.lamps != null) { lampT = .4f; Assign(cam); }
            for (int i = 0; i < lamps.Length; i++) { float want = 0; if (lampIdx[i] >= 0) { int d = City.DistrictAt(City.lamps[lampIdx[i]]); float p = DistrictSim.I != null ? DistrictSim.I.power[d] : 1; want = (p > .55f ? 1 : p < .04f ? 0 : Mathf.PerlinNoise(t * 7, i * 3.3f) > .4f ? .35f + p : 0) * 26; } lampI[i] = Mathf.MoveTowards(lampI[i], want, dt * 60); lamps[i].intensity = lampI[i]; lamps[i].enabled = lampI[i] > .05f; }
            gulls.Tick(cam, t);
        }
        void Assign(Vector3 cam)
        {
            var best = new List<KeyValuePair<float, int>>(); for (int i = 0; i < City.lamps.Count; i++) { float d = (City.lamps[i] - cam).sqrMagnitude; if (d < 75 * 75) best.Add(new KeyValuePair<float, int>(d, i)); } best.Sort((a, b) => a.Key.CompareTo(b.Key)); int n = Mathf.Min(lamps.Length, best.Count); var keep = new HashSet<int>(); for (int i = 0; i < n; i++) keep.Add(best[i].Value);
            for (int i = 0; i < lamps.Length; i++) if (lampIdx[i] >= 0 && !keep.Remove(lampIdx[i])) { lampIdx[i] = -1; lampI[i] = 0; } foreach (int k in keep) for (int i = 0; i < lamps.Length; i++) if (lampIdx[i] < 0) { lampIdx[i] = k; lampI[i] = 0; lamps[i].transform.position = City.lamps[k] - Vector3.up * .35f; break; }
        }
    }

    /// <summary>A flock of gulls drawn as one tiny dynamic mesh.</summary>
    public class Gulls
    {
        const int N = 26; readonly Mesh mesh; readonly Vector3[] v = new Vector3[N * 9]; readonly Transform tr; readonly float[] ph = new float[N], rad = new float[N], hi = new float[N]; float cry = 6;
        public Gulls(Transform root)
        {
            var g = new GameObject("Martilar"); g.transform.SetParent(root, false); tr = g.transform; mesh = new Mesh { name = "Martilar" }; mesh.MarkDynamic(); var t = new List<int>(); var c = new Color32[N * 9]; var uv = new Vector2[N * 9]; for (int i = 0; i < N; i++) { int b = i * 9; ph[i] = Util.Hash(i, 1, 1) * 6.28f; rad[i] = 18 + Util.Hash(i, 2, 1) * 90; hi[i] = 22 + Util.Hash(i, 3, 1) * 42; t.AddRange(new[] { b, b + 1, b + 2, b + 1, b + 3, b + 2, b, b + 2, b + 4, b + 2, b + 5, b + 4, b + 6, b + 7, b + 8 }); for (int k = 0; k < 9; k++) c[b + k] = k == 3 || k == 5 ? new Color32(90, 95, 100, 255) : new Color32(240, 240, 238, 255); }
            mesh.vertices = v; var nn = new Vector3[N * 9]; for (int i = 0; i < nn.Length; i++) nn[i] = Vector3.up; mesh.normals = nn; mesh.uv = uv; mesh.colors32 = c; mesh.SetTriangles(t, 0); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 3000); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); var m = Res.NewMat("Foliage"); m.SetFloat("_Stripes", 1); m.SetFloat("_Wind", 0); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; var u2 = new Vector2[N * 9]; for (int i = 0; i < u2.Length; i++) u2[i] = new Vector2(0, 2); mesh.uv2 = u2;
        }
        public void Tick(Vector3 cam, float t)
        {
            Vector3 c0 = new Vector3(Mathf.Clamp(cam.x - 40, -70, 60), 0, cam.z); c0.z = Mathf.Round(c0.z / 160) * 160; for (int i = 0; i < N; i++) { float a = ph[i] + t * 9f / rad[i] * (i % 2 == 0 ? 1 : -1); Vector3 p = c0 + new Vector3(Mathf.Cos(a) * rad[i], hi[i] + Mathf.Sin(t * .4f + ph[i]) * 4, Mathf.Sin(a) * rad[i] + (i % 5 - 2) * 34), f = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * (i % 2 == 0 ? 1 : -1), s = Vector3.Cross(Vector3.up, f); float glide = Mathf.Sin(t * .7f + ph[i] * 3) > .1f ? .15f : 1, fl = Mathf.Sin(t * 8 + ph[i] * 9) * .5f * glide; int b = i * 9; s = (s + Vector3.up * .25f * (i % 2 == 0 ? -1 : 1)).normalized; v[b] = p + f * .22f; v[b + 2] = p - f * .16f; v[b + 1] = p + s * .5f + f * .1f + Vector3.up * (fl + .12f) * .5f; v[b + 3] = p + s * 1.15f - f * .15f + Vector3.up * (fl * .9f); v[b + 4] = p - s * .5f + f * .1f + Vector3.up * (fl + .12f) * .5f; v[b + 5] = p - s * 1.15f - f * .15f + Vector3.up * (fl * .9f); v[b + 6] = p + f * .35f; v[b + 7] = p - f * .3f + s * .09f; v[b + 8] = p - f * .3f - s * .09f; }
            mesh.vertices = v; cry -= Time.deltaTime; if (cry < 0) { cry = Util.Rand(7, 20); if (cam.x < 140) Sfx.Play(Util.Rand(0, 1) < .5f ? "gull1" : "gull2", c0 + Vector3.up * 30, .5f, Util.Rand(.9f, 1.1f), 160); }
        }
    }
}
