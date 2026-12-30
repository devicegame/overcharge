// One frame: gather, cull, skin, shadows, depth + normals, occlusion, lit pass, water, effects.
using System; using System.Collections.Generic; using OpenTK.Graphics.OpenGL4; using UnityEngine; using UnityEngine.Rendering; using Overcharge; using Mesh = UnityEngine.Mesh;

public static unsafe partial class Gfx
{
    struct Item { public Renderer r; public Material m; public GMat g; public Sh sh; public int first, count, baseV, inst, vao, queue; public bool neg; public Vector3 lo, hi; public float dist, rad; public ulong kf, kd; public byte sc; }
    struct Batch { public Pass p; public GMat g; public Material m; public int vao, off, n; public bool neg; }
    static Item[] it = new Item[4096]; static int n; static readonly ulong[] kd = new ulong[4096], kf = new ulong[4096]; static readonly int[] od = new int[4096], of = new int[4096]; static float[] rows = new float[4096 * 12]; static int nInst; static int[] cmds = new int[1 << 16]; static int nCmd; static readonly List<Batch>[] lists = { new List<Batch>(), new List<Batch>(), new List<Batch>(), new List<Batch>(), new List<Batch>(), new List<Batch>(), new List<Batch>(), new List<Batch>() };
    static byte[] dv = new byte[1 << 20]; static int[] di = new int[1 << 16]; static int nDv, nDi; static float[] bones = new float[BoneMax * 12]; static int nBone, nSkin; static readonly List<(int src, int dst, int cnt, int bone)> skins = new List<(int, int, int, int)>();
    static readonly float[] cb = new float[1024], lb = new float[2096 / 4]; public static int frame; public static bool Force; public static double tCpu; static readonly System.Diagnostics.Stopwatch cw = new System.Diagnostics.Stopwatch(); static readonly GMesh skyMesh = new GMesh(); static Mesh sky; static Material skyMat;
    public static int W, H, Q = 2, Shadow = 2048, Ms = 4; public static float Dist = 190; static readonly M4[] w2s = new M4[4], lvp = new M4[4]; static readonly Vector4[] sph = new Vector4[4]; static Vector3 lastCam, lastF; static int refl, reflVer = -1; static Cubemap reflC; public static M4 VP, IVP, PrevVP; public static Vector3 CamP, SunL; public static Vector4 ZB; public static float Near, Far;
    static readonly float[] split = { .055f, .16f, .42f, 1 };

    static GMat Mat(Material m)
    {
        var g = m.g ??= new GMat { sh = shaders[m.shader.name], id = nmat++ }; var s = g.sh; if (g.ver != m.ver && s.mem != null)
        {
            g.ver = m.ver; Array.Clear(cb, 0, s.size / 4 + 4); foreach (var x in s.mem) { if (m.v.TryGetValue(x.n, out var v)) { cb[x.o / 4] = v.x; if (x.c > 1) cb[x.o / 4 + 1] = v.y; if (x.c > 2) cb[x.o / 4 + 2] = v.z; if (x.c > 3) cb[x.o / 4 + 3] = v.w; } else if (s.def.TryGetValue(x.n, out var d)) for (int i = 0; i < x.c && i < d.Length; i++) cb[x.o / 4 + i] = d[i]; else if (x.n == "_BaseMap_ST") cb[x.o / 4] = cb[x.o / 4 + 1] = 1; } if (g.ubo == 0) GL.CreateBuffers(1, out g.ubo); GL.NamedBufferData(g.ubo, s.size, cb, BufferUsageHint.DynamicDraw);
        }
        return g;
    }
    static int MatTex(Material m, GMat g, string n) { if (m.t.TryGetValue(n, out var t) && t is not null) return Tex(t, true); string d = g.sh.tex.TryGetValue(n, out var x) ? x : "white"; return d == "bump" ? bump : d == "gray" ? gray : d == "black" ? black : white; }

    static void Row(in Matrix4x4 m) { if (rows.Length < (nInst + 1) * 12) Array.Resize(ref rows, rows.Length * 2); int o = nInst++ * 12; rows[o] = m.X.x; rows[o + 1] = m.Y.x; rows[o + 2] = m.Z.x; rows[o + 3] = m.T.x; rows[o + 4] = m.X.y; rows[o + 5] = m.Y.y; rows[o + 6] = m.Z.y; rows[o + 7] = m.T.y; rows[o + 8] = m.X.z; rows[o + 9] = m.Y.z; rows[o + 10] = m.Z.z; rows[o + 11] = m.T.z; }
    static readonly Matrix4x4 one = Matrix4x4.identity;
    static void Add(Renderer r, Material m, int first, int count, int baseV, int ins, int vao, in Vector3 lo, in Vector3 hi, bool neg)
    {
        if (m is null || count == 0 || n >= it.Length) return; var g = Mat(m); ref Item x = ref it[n]; x.r = r; x.m = m; x.g = g; x.sh = g.sh; x.first = first; x.count = count; x.baseV = baseV; x.inst = ins; x.vao = vao; x.lo = lo; x.hi = hi; x.neg = neg; x.queue = m.renderQueue >= 0 ? m.renderQueue : g.sh.queue; var c = (lo + hi) * .5f; x.rad = (hi - lo).magnitude * .5f; x.dist = Math.Max(0, (c - CamP).magnitude - x.rad); x.sc = (byte)(r is null ? ShadowCastingMode.Off : r.shadowCastingMode);
        ulong fl = (ulong)(vao == vaoS ? 0 : vao == vaoK ? 1 : 2) << 1 | (neg ? 1ul : 0), ds = (ulong)Math.Min(4095, (int)(x.dist * 4)); var dp = x.sh.depth; x.kd = dp == null ? ulong.MaxValue : (ulong)dp.p.idx << 40 | (ulong)(dp.p.mat || dp.p.units.Count > 0 ? g.id : 0) << 20 | fl << 16 | ds; x.kf = (ulong)Math.Clamp(x.queue / 10, 0, 1023) << 52 | (ulong)x.sh.id << 44 | (ulong)g.id << 24 | fl << 16 | ds; kd[n] = x.kd; kf[n] = x.kf; od[n] = of[n] = n; n++;
    }
    static void Gather()
    {
        n = nInst = nCmd = nDv = nDi = nBone = nSkin = 0; skins.Clear(); foreach (var l in lists) l.Clear(); var all = Renderer.All; for (int k = 0; k < all.Count; k++)
        {
            var r = all[k]; if (!r.enabled || !r.gameObject.activeInHierarchy) continue; if (r is SkinnedMeshRenderer s)
            {
                var m = s.sharedMesh; if (m is null || s.bones == null) continue; Vector3 lo = new Vector3(1e9f, 1e9f, 1e9f), hi = -lo; for (int i = 0; i < s.bones.Length; i++) { var p = s.bones[i].position; lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); } var pad = Vector3.one * .4f; lo -= pad; hi += pad; if (((lo + hi) * .5f - CamP).sqrMagnitude > 260 * 260) continue;
                var g = Ensure(m, true); if (nSkin + g.nv > SkinMax || nBone + s.bones.Length > BoneMax) continue; for (int i = 0; i < s.bones.Length; i++) { var x = s.bones[i].localToWorldMatrix * m.bindposes[i]; int o = (nBone + i) * 12; bones[o] = x.X.x; bones[o + 1] = x.Y.x; bones[o + 2] = x.Z.x; bones[o + 3] = x.T.x; bones[o + 4] = x.X.y; bones[o + 5] = x.Y.y; bones[o + 6] = x.Z.y; bones[o + 7] = x.T.y; bones[o + 8] = x.X.z; bones[o + 9] = x.Y.z; bones[o + 10] = x.Z.z; bones[o + 11] = x.T.z; }
                skins.Add((g.skin, nSkin, g.nv, nBone)); int id = nInst; Row(one); for (int i = 0; i < s.sharedMaterials.Length && i < g.first.Length; i++) Add(r, s.sharedMaterials[i], g.first[i], g.count[i], nSkin, id, vaoK, lo, hi, false); nSkin += g.nv; nBone += s.bones.Length; continue;
            }
            r.mf ??= r.GetComponent<MeshFilter>(); var me = r.mf?.sharedMesh; if (me is null) continue; var t = r.transform; var mt = t.localToWorldMatrix; if (t.stamp != r.stamp) { r.stamp = t.stamp; r.m = mt; Vector3 c = mt.MultiplyPoint3x4(me.bounds.center), e = me.bounds.extents, h = new Vector3(Math.Abs(mt.X.x) * e.x + Math.Abs(mt.Y.x) * e.y + Math.Abs(mt.Z.x) * e.z, Math.Abs(mt.X.y) * e.x + Math.Abs(mt.Y.y) * e.y + Math.Abs(mt.Z.y) * e.z, Math.Abs(mt.X.z) * e.x + Math.Abs(mt.Y.z) * e.y + Math.Abs(mt.Z.z) * e.z); r.lo = c - h; r.hi = c + h; r.neg = Vector3.Dot(mt.X, Vector3.Cross(mt.Y, mt.Z)) < 0; }
            if (me.dyn)
            {
                int nv = me.v.Length, ni = me.tri[0].Length; if (nv == 0 || ni == 0) continue; if (dv.Length < (nDv + nv) * 60) Array.Resize(ref dv, (nDv + nv) * 120); if (di.Length < nDi + ni) Array.Resize(ref di, (nDi + ni) * 2); fixed (byte* p = &dv[nDv * 60]) for (int i = 0; i < nv; i++) Write(p + i * 60, me, i, true); Array.Copy(me.tri[0], 0, di, nDi, ni); int id = nInst; Row(mt); Add(r, r.sharedMaterial, nDi, ni, nDv, id, vaoD, r.lo, r.hi, r.neg); nDv += nv; nDi += ni; continue;
            }
            var gm = Ensure(me, false); { int id = nInst; Row(mt); for (int i = 0; i < r.sharedMaterials.Length && i < gm.first.Length; i++) Add(r, r.sharedMaterials[i], gm.first[i], gm.count[i], gm.baseV, id, vaoS, r.lo, r.hi, r.neg); }
        }
        Array.Sort(kd, od, 0, n); Array.Sort(kf, of, 0, n);
    }
    static bool Vis(Vector4[] pl, in Vector3 lo, in Vector3 hi) { for (int i = 0; i < pl.Length; i++) { ref Vector4 q = ref pl[i]; if (q.x * (q.x > 0 ? hi.x : lo.x) + q.y * (q.y > 0 ? hi.y : lo.y) + q.z * (q.z > 0 ? hi.z : lo.z) + q.w < 0) return false; } return true; }
    static void Cmd(ref Item x) { if (cmds.Length < nCmd + 5) Array.Resize(ref cmds, cmds.Length * 2); cmds[nCmd] = x.count; cmds[nCmd + 1] = 1; cmds[nCmd + 2] = x.first; cmds[nCmd + 3] = x.baseV; cmds[nCmd + 4] = x.inst; nCmd += 5; Tris += x.count / 3; Draws++; }
    /// <summary>mode 0 shadow, 1 depth + normals, 2 opaque, 3 water, 4 transparent.</summary>
    static void Record(int list, int mode, Vector4[] pl, float minRad)
    {
        var L = lists[list]; bool depth = mode < 2; ulong last = ulong.MaxValue; var ord = depth ? od : of; for (int k = 0; k < n; k++)
        {
            ref Item x = ref it[ord[k]]; bool water = x.sh.name == "Water"; if (mode == 0 && (x.sc == 0 || x.queue >= 2900 || x.rad < minRad) || mode == 1 && x.queue >= 2900 || mode == 2 && x.queue >= 2900 || mode == 3 && !water || mode == 4 && (x.queue < 2900 || water)) continue; if (depth && x.sh.depth == null || !Vis(pl, x.lo, x.hi)) continue;
            ulong key = (depth ? x.kd : x.kf) >> 16; if (key != last || mode == 4) { last = key; L.Add(new Batch { p = mode == 0 ? x.sh.shadow : mode == 1 ? x.sh.depth : x.sh.fwd, g = x.g, m = x.m, vao = x.vao, off = nCmd * 4, neg = x.neg }); } Cmd(ref x); var b = L[L.Count - 1]; b.n++; L[L.Count - 1] = b;
        }
    }
    static void Run(int list)
    {
        Prog cur = null; int vao = -1, neg = -1; GMat mat = null; GL.BindBuffer(BufferTarget.DrawIndirectBuffer, cmd); foreach (var b in lists[list])
        {
            var p = b.p.p; if (p != cur) { cur = p; mat = null; GL.UseProgram(p.id); if (p.glob != 0) { if (p.globFrame != frame) { p.globFrame = frame; Array.Clear(cb, 0, p.globSize / 4); foreach (var x in p.globMem) if (Shader.globals.TryGetValue(x.n, out var v)) { cb[x.o / 4] = v.x; cb[x.o / 4 + 1] = v.y; cb[x.o / 4 + 2] = v.z; if (x.o / 4 + 3 < p.globSize / 4) cb[x.o / 4 + 3] = v.w; } GL.NamedBufferData(p.glob, p.globSize, cb, BufferUsageHint.StreamDraw); } GL.BindBufferBase(BufferRangeTarget.UniformBuffer, 2, p.glob); } if (b.p.cull) GL.Enable(EnableCap.CullFace); else GL.Disable(EnableCap.CullFace); GL.DepthMask(b.p.zwrite); }
            if (b.vao != vao) { vao = b.vao; GL.BindVertexArray(vao); } if ((b.neg ? 1 : 0) != neg) { neg = b.neg ? 1 : 0; GL.FrontFace(b.neg ? FrontFaceDirection.Ccw : FrontFaceDirection.Cw); }
            if (b.g != mat)
            {
                mat = b.g; if (p.mat && mat.ubo != 0) GL.BindBufferBase(BufferRangeTarget.UniformBuffer, 3, mat.ubo); for (int i = 0; i < p.units.Count; i++) { int t = Special(p.units[i]); GL.BindTextureUnit(i, t != 0 ? t : MatTex(b.m, mat, p.units[i])); }
                if (b.p.blend) { GL.Enable(EnableCap.Blend); b.m.v.TryGetValue("_Dst", out var d); GL.BlendFunc(BlendingFactor.One, d.x > 5 ? BlendingFactor.OneMinusSrcAlpha : BlendingFactor.One); } else GL.Disable(EnableCap.Blend); bool any = b.p.zt == "Always" || b.p.zt == "[_ZT]" && b.m.v.TryGetValue("_ZT", out var z) && z.x == 8; GL.DepthFunc(any ? DepthFunction.Always : DepthFunction.Gequal);
            }
            GL.MultiDrawElementsIndirect(PrimitiveType.Triangles, DrawElementsType.UnsignedInt, (IntPtr)b.off, b.n, 0); Batches++;
        }
        GL.DepthMask(true); GL.Disable(EnableCap.Blend); GL.Disable(EnableCap.CullFace);
    }
    static int Special(string u) { switch (u) { case "rtShadowMap": return shadowT; case "rtOcclusion": return Q == 0 || !AoOn ? white : aoT; case "rtReflection": return refl; case "_CameraDepthTexture": return depthT; case "_CameraOpaqueTexture": return opaqueT; } return 0; }
    static void ViewBlock(int ubo, M4 vp, float bias, int w, int h) { vp.Put(cb, 0); cb[16] = CamP.x; cb[17] = CamP.y; cb[18] = CamP.z; cb[19] = 1; cb[20] = ZB.x; cb[21] = ZB.y; cb[22] = ZB.z; cb[23] = ZB.w; cb[24] = -1; cb[25] = Near; cb[26] = Far; cb[27] = 1 / Far; cb[28] = w; cb[29] = h; cb[30] = 1f / w; cb[31] = 1f / h; cb[32] = bias; cb[33] = bias; cb[34] = cb[35] = 0; float t = Shader.globals.TryGetValue("_OCMood", out var m) ? m.z : Time.time; cb[36] = t / 20; cb[37] = t; cb[38] = t * 2; cb[39] = t * 3; GL.NamedBufferData(ubo, 160, cb, BufferUsageHint.StreamDraw); }
    static void Put(int o, float x, float y, float z, float w) { lb[o] = x; lb[o + 1] = y; lb[o + 2] = z; lb[o + 3] = w; }
    static readonly List<(float d, Light l)> pts = new List<(float, Light)>();
    static void Lights(Camera cam, M4 vp)
    {
        Array.Clear(lb, 0, lb.Length); Light sun = RenderSettings.sun; Color sc = sun != null ? sun.color.linear * sun.intensity : Color.white; Put(0, SunL.x, SunL.y, SunL.z, 0); Put(4, sc.r, sc.g, sc.b, 1); for (int i = 0; i < 4; i++) { w2s[i].Put(lb, 8 + i * 16); Put(72 + i * 4, sph[i].x, sph[i].y, sph[i].z, sph[i].w); } float m2 = Dist * Dist, st = .64f * m2; Put(88, 1f / (Shadow * 2), 1 / (m2 - st), -st / (m2 - st), 1);
        var c = RenderSettings.ambientProbe.c; if (c != null) { for (int i = 0; i < 3; i++) { int o = i * 9; Put(92 + i * 4, c[o + 3], c[o + 1], c[o + 2], c[o] - c[o + 6]); Put(104 + i * 4, c[o + 4], c[o + 5], c[o + 6] * 3, c[o + 7]); } Put(116, c[8], c[17], c[26], 1); } Put(120, 16, 9, 5, .15f);
        pts.Clear(); foreach (var l in Light.All) if (l.enabled && l.type == LightType.Point && l.intensity > .01f && l.gameObject.activeInHierarchy) { float d = (l.transform.position - CamP).magnitude; if (d < l.range + 120) pts.Add((d, l)); } pts.Sort((a, b) => a.d.CompareTo(b.d)); var mk = System.Runtime.InteropServices.MemoryMarshal.Cast<float, uint>(lb.AsSpan(380, 144));
        for (int i = 0; i < pts.Count && i < 32; i++)
        {
            var l = pts[i].l; var p = l.transform.position; var k = l.color.linear * l.intensity; Put(124 + i * 4, p.x, p.y, p.z, 1 / (l.range * l.range)); Put(252 + i * 4, k.r, k.g, k.b, 1); float x0 = 1, x1 = 0, y0 = 1, y1 = 0; for (int q = 0; q < 8; q++) { var h = vp.Mul(p + new Vector3((q & 1) == 0 ? -l.range : l.range, (q & 2) == 0 ? -l.range : l.range, (q & 4) == 0 ? -l.range : l.range)); if (h.w < Near) { x0 = y0 = 0; x1 = y1 = 1; break; } float x = h.x / h.w * .5f + .5f, y = .5f - h.y / h.w * .5f; x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
            for (int y = Math.Max(0, (int)(y0 * 9)); y <= Math.Min(8, (int)(y1 * 9)); y++) for (int x = Math.Max(0, (int)(x0 * 16)); x <= Math.Min(15, (int)(x1 * 16)); x++) mk[y * 16 + x] |= 1u << i;
        }
        GL.NamedBufferData(lightU, lb.Length * 4, lb, BufferUsageHint.StreamDraw); GL.BindBufferBase(BufferRangeTarget.UniformBuffer, 1, lightU);
    }
    static bool Cascade(int i, Vector3 f, float fov, float asp, bool force)
    {
        if (!force && (i == 2 && (frame & 1) != 0 || i == 3 && (frame & 3) != 1)) return false; float th = Mathf.Tan(fov * Mathf.Deg2Rad * .5f), z0 = i == 0 ? Near : split[i - 1] * Dist, z1 = split[i] * Dist, k2 = th * th * (1 + asp * asp), zc = Math.Min(z1, (z0 + z1) * .5f * (1 + k2)), rad = Math.Max(Mathf.Sqrt((z1 - zc) * (z1 - zc) + k2 * z1 * z1), Mathf.Sqrt((zc - z0) * (zc - z0) + k2 * z0 * z0)) * (i > 1 ? 1.06f : 1); rad = MathF.Ceiling(rad * 8) / 8;
        Vector3 c = CamP + f * zc, rr = Vector3.Cross(Vector3.up, -SunL).normalized, uu = Vector3.Cross(-SunL, rr); float tx = 2 * rad / Shadow, a = Vector3.Dot(c, rr), b = Vector3.Dot(c, uu); c = c - rr * (a - Mathf.Floor(a / tx) * tx) - uu * (b - Mathf.Floor(b / tx) * tx); lvp[i] = M4.Ortho(rad, 0, 300 + rad) * M4.View(c + SunL * 300, rr, uu, -SunL); sph[i] = new Vector4(c.x, c.y, c.z, rad * rad); var T = M4.Id(); T[0, 0] = .25f; T[0, 3] = .25f + .5f * (i % 2); T[1, 1] = -.25f; T[1, 3] = .25f + .5f * (i / 2); w2s[i] = T * lvp[i]; ViewBlock(viewUbo[i], lvp[i], tx * 2.2f, Shadow, Shadow); return true;
    }
    static void SkyInit() { sky = new Mesh { name = "gök" }; var v = new List<Vector3>(); var t = new List<int>(); for (int y = 0; y < 17; y++) for (int x = 0; x < 33; x++) { float a = x / 32f * 2 * Mathf.PI, b = (y / 16f - .5f) * Mathf.PI; v.Add(new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b))); } for (int y = 0; y < 16; y++) for (int x = 0; x < 32; x++) { int i = y * 33 + x; t.AddRange(new[] { i, i + 1, i + 33, i + 1, i + 34, i + 33 }); } sky.SetVertices(v); sky.SetTriangles(t, 0); }
    static void Reflection() { var c = RenderSettings.customReflectionTexture as Cubemap; if (c is null) { if (refl == 0) { GL.CreateTextures(TextureTarget.TextureCubeMap, 1, out refl); GL.TextureStorage2D(refl, 1, SizedInternalFormat.Rgba16f, 1, 1); } return; } if (ReferenceEquals(c, reflC) && c.version == reflVer) return; if (!ReferenceEquals(c, reflC)) { if (refl != 0) GL.DeleteTexture(refl); GL.CreateTextures(TextureTarget.TextureCubeMap, 1, out refl); GL.TextureStorage2D(refl, 6, SizedInternalFormat.Rgba16f, c.size, c.size); GL.TextureParameter(refl, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.LinearMipmapLinear); reflC = c; } reflVer = c.version; for (int f = 0; f < 6; f++) GL.TextureSubImage3D(refl, 0, 0, 0, f, c.size, c.size, 1, PixelFormat.Rgba, PixelType.Float, c.faces[f]); GL.GenerateTextureMipmap(refl); }

    public static void Frame(Camera cam, int bw, int bh)
    {
        frame++; Tris = Draws = Batches = 0; Targets(bw, bh); cw.Restart(); if (sky is null) SkyInit(); var ct = cam.transform; CamP = ct.position; Vector3 f = ct.forward, r = ct.right, u = ct.up; Near = cam.nearClipPlane; Far = cam.farClipPlane; ZB = new Vector4(Far / Near - 1, 1, (Far / Near - 1) / Far, 1 / Far); float asp = bw / (float)bh; var V = M4.View(CamP, r, u, f); PrevVP = VP; VP = M4.Persp(cam.fieldOfView, asp, Near, Far) * V; PrevVP ??= VP; IVP = VP.Inverse(); SunL = RenderSettings.sun != null ? -RenderSettings.sun.transform.forward : City.Sun; Shader.globals["_LightDirection"] = new Vector4(SunL.x, SunL.y, SunL.z, 0); bool ready = RenderSettings.sun != null; Reflection(); Gather();
        skyMat ??= RenderSettings.skybox; int skyCmd = -1; if (RenderSettings.skybox != null) { skyMat = RenderSettings.skybox; var g = Ensure(sky, false); int id = nInst; Row(Matrix4x4.TRS(CamP, Quaternion.identity, Vector3.one * 1500)); Mat(skyMat); lists[7].Add(new Batch { p = shaders["Sky"].fwd, g = skyMat.g, m = skyMat, vao = vaoS, off = nCmd * 4, n = 1 }); var x = new Item { count = g.count[0], first = g.first[0], baseV = g.baseV, inst = id }; Cmd(ref x); skyCmd = 1; }
        bool jump = Force || frame < 3 || (CamP - lastCam).sqrMagnitude > 9 || Vector3.Dot(f, lastF) < .97f; if (jump) PrevVP = VP; lastCam = CamP; lastF = f; var pl = VP.Planes(false); var done = new bool[4]; if (ready) for (int i = 0; i < 4; i++) if (done[i] = Cascade(i, f, cam.fieldOfView, asp, jump)) Record(i, 0, lvp[i].Planes(true), i < 2 ? 0 : i == 2 ? .22f : .7f);
        ViewBlock(viewUbo[4], VP, 0, RW, RH); int dn = 4; Record(dn, 1, pl, 0); int op = 5; Record(op, 2, pl, 0); int tr = 6; int before = lists[tr].Count; Record(tr, 3, pl, 0); int water = lists[tr].Count - before; Record(tr, 4, pl, 0);
        tCpu += cw.Elapsed.TotalSeconds; GL.NamedBufferData(inst, nInst * 48, rows, BufferUsageHint.StreamDraw); GL.NamedBufferData(cmd, Math.Max(20, nCmd * 4), cmds, BufferUsageHint.StreamDraw); if (nDi > 0) { GL.NamedBufferData(dynV, nDv * 60, dv, BufferUsageHint.StreamDraw); GL.NamedBufferData(dynI, nDi * 4, di, BufferUsageHint.StreamDraw); }
        if (skins.Count > 0) { GL.NamedBufferData(boneB, nBone * 48, bones, BufferUsageHint.StreamDraw); GL.UseProgram(skinProg); GL.BindBufferBase(BufferRangeTarget.ShaderStorageBuffer, 0, skinSrc); GL.BindBufferBase(BufferRangeTarget.ShaderStorageBuffer, 1, skinV); GL.BindBufferBase(BufferRangeTarget.ShaderStorageBuffer, 2, boneB); int lo = GL.GetUniformLocation(skinProg, "r"); foreach (var s in skins) { GL.Uniform4(lo, s.src, s.dst, s.cnt, s.bone); GL.DispatchCompute((s.cnt + 63) / 64, 1, 1); } GL.MemoryBarrier(MemoryBarrierFlags.VertexAttribArrayBarrierBit); }
        if (ready) Lights(cam, VP); GL.ClipControl(ClipOrigin.UpperLeft, ClipDepthMode.ZeroToOne); GL.Enable(EnableCap.DepthTest); GL.DepthFunc(DepthFunction.Gequal); GL.ColorMask(true, true, true, true); float zero = 0; float[] none = { 0, 0, 0, 0 };
        if (ready) { GL.BindFramebuffer(FramebufferTarget.Framebuffer, shadowF); GL.Enable(EnableCap.ScissorTest); for (int i = 0; i < 4; i++) { if (!done[i]) continue; int x = i % 2 * Shadow, y = i / 2 * Shadow; GL.Viewport(x, y, Shadow, Shadow); GL.Scissor(x, y, Shadow, Shadow); GL.DepthMask(true); GL.ClearBuffer(ClearBuffer.Depth, 0, ref zero); GL.BindBufferBase(BufferRangeTarget.UniformBuffer, 0, viewUbo[i]); Run(i); } GL.Disable(EnableCap.ScissorTest); }
        GL.BindBufferBase(BufferRangeTarget.UniformBuffer, 0, viewUbo[4]); GL.Viewport(0, 0, RW, RH); GL.BindFramebuffer(FramebufferTarget.Framebuffer, depthF); GL.DepthMask(true); GL.ClearBuffer(ClearBuffer.Color, 0, none); GL.ClearBuffer(ClearBuffer.Depth, 0, ref zero); Run(dn); if (AoOn && Q > 0) Occlusion();
        GL.ClipControl(ClipOrigin.UpperLeft, ClipDepthMode.ZeroToOne); GL.Enable(EnableCap.DepthTest); GL.Viewport(0, 0, RW, RH); int F = Ms > 1 ? msF : colorF; GL.BindFramebuffer(FramebufferTarget.Framebuffer, F); GL.DepthMask(true); GL.ClearBuffer(ClearBuffer.Color, 0, none); GL.ClearBuffer(ClearBuffer.Depth, 0, ref zero); if (Ms > 1) GL.Enable(EnableCap.Multisample); Run(op); if (skyCmd > 0) Run(7);
        if (lists[tr].Count > 0) { if (water > 0) Resolve(F, opaqueF); GL.BindFramebuffer(FramebufferTarget.Framebuffer, F); Run(tr); } if (Ms > 1) Resolve(F, colorF); GL.BindVertexArray(vaoS);
    }
    static void Resolve(int a, int b) => GL.BlitNamedFramebuffer(a, b, 0, 0, RW, RH, 0, 0, RW, RH, ClearBufferMask.ColorBufferBit, BlitFramebufferFilter.Nearest);
}
