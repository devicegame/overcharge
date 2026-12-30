// Real-time renderer: one big vertex buffer, multi-draw-indirect batches, compute skinning, four shadow cascades, screen tiles for lights.
using System; using System.Collections.Concurrent; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Text; using System.Threading.Tasks; using OpenTK.Graphics.OpenGL4; using UnityEngine; using UnityEngine.Rendering; using Overcharge;
using Mesh = UnityEngine.Mesh;

public class GMesh { public int baseV, nv, baseI, skin; public int[] first, count; }
public class GMat { public int ubo, ver, texVer = -1, id; public int[] tex; public Gfx.Sh sh; }

/// <summary>Row-major 4x4 matrix with D3D-style clip space (z 1 near, 0 far).</summary>
public sealed class M4
{
    public readonly float[] m = new float[16]; public float this[int r, int c] { get => m[r * 4 + c]; set => m[r * 4 + c] = value; } public static M4 Id() { var a = new M4(); a.m[0] = a.m[5] = a.m[10] = a.m[15] = 1; return a; }
    public static M4 operator *(M4 a, M4 b) { var o = new M4(); for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) { float s = 0; for (int k = 0; k < 4; k++) s += a.m[r * 4 + k] * b.m[k * 4 + c]; o.m[r * 4 + c] = s; } return o; }
    public static M4 View(Vector3 p, Vector3 r, Vector3 u, Vector3 f) { var a = new M4(); Vector3[] x = { r, u, -f }; for (int i = 0; i < 3; i++) { a[i, 0] = x[i].x; a[i, 1] = x[i].y; a[i, 2] = x[i].z; a[i, 3] = -Vector3.Dot(x[i], p); } a[3, 3] = 1; return a; }
    public static M4 Persp(float fov, float asp, float n, float f) { float t = 1 / Mathf.Tan(fov * Mathf.Deg2Rad * .5f); var a = new M4(); a[0, 0] = t / asp; a[1, 1] = t; a[2, 2] = n / (f - n); a[2, 3] = n * f / (f - n); a[3, 2] = -1; return a; }
    public static M4 Ortho(float r, float n, float f) { var a = Id(); a[0, 0] = a[1, 1] = 1 / r; a[2, 2] = 1 / (f - n); a[2, 3] = f / (f - n); return a; }
    public M4 Inverse()
    {
        var a = new double[4, 8]; for (int i = 0; i < 4; i++) { for (int j = 0; j < 4; j++) a[i, j] = this[i, j]; a[i, 4 + i] = 1; } for (int c = 0; c < 4; c++) { int p = c; for (int r = c + 1; r < 4; r++) if (Math.Abs(a[r, c]) > Math.Abs(a[p, c])) p = r; if (p != c) for (int j = 0; j < 8; j++) (a[p, j], a[c, j]) = (a[c, j], a[p, j]); double d = a[c, c]; if (Math.Abs(d) < 1e-30) d = 1e-30; for (int j = 0; j < 8; j++) a[c, j] /= d; for (int r = 0; r < 4; r++) if (r != c) { double k = a[r, c]; if (k != 0) for (int j = 0; j < 8; j++) a[r, j] -= k * a[c, j]; } } var o = new M4(); for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) o[i, j] = (float)a[i, 4 + j]; return o;
    }
    public void Put(float[] d, int o) { for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) d[o + c * 4 + r] = m[r * 4 + c]; }
    public Vector4 Mul(Vector3 p) => new Vector4(m[0] * p.x + m[1] * p.y + m[2] * p.z + m[3], m[4] * p.x + m[5] * p.y + m[6] * p.z + m[7], m[8] * p.x + m[9] * p.y + m[10] * p.z + m[11], m[12] * p.x + m[13] * p.y + m[14] * p.z + m[15]);
    public Vector4[] Planes(bool ortho) { Vector4 R(int i) => new Vector4(this[i, 0], this[i, 1], this[i, 2], this[i, 3]); Vector4 A(Vector4 a, Vector4 b, float s) => new Vector4(a.x + b.x * s, a.y + b.y * s, a.z + b.z * s, a.w + b.w * s); var w = R(3); var l = new List<Vector4> { A(w, R(0), 1), A(w, R(0), -1), A(w, R(1), 1), A(w, R(1), -1) }; if (!ortho) l.Add(A(w, R(2), -1)); else l.Add(R(2)); return l.ToArray(); }
}

public static unsafe partial class Gfx
{
    // ------------------------------------------------------------------ shader library
    public class Pass { public string name; public Prog p; public bool cull, zwrite, blend; public string zt; }
    public class Sh { public string name; public int queue, id; public readonly Dictionary<string, float[]> def = new Dictionary<string, float[]>(); public readonly HashSet<string> color = new HashSet<string>(); public readonly Dictionary<string, string> tex = new Dictionary<string, string>(); public Pass fwd, shadow, depth; public List<(string n, int o, int c)> mem; public int size; }
    public class Prog { public int id, idx; public int glob, globSize, globFrame = -1; public List<(string n, int o)> globMem = new List<(string, int)>(); public bool mat; public readonly List<string> units = new List<string>(); }
    static readonly Dictionary<string, Sh> shaders = new Dictionary<string, Sh>(); static bool parsed;
    static void Parse()
    {
        if (parsed) return; parsed = true; Sh s = null; float F(string x) => float.Parse(x, CultureInfo.InvariantCulture); foreach (var l in Encoding.UTF8.GetString(Pak.Find("gl/shaders.txt").Read()).Split('\n')) { var a = l.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (a.Length == 0) continue; if (a[0] == "S") { s = new Sh { name = a[1], queue = int.Parse(a[2]), id = shaders.Count }; shaders[a[1]] = s; } else if (a[0] == "D") { s.def[a[1]] = a.Skip(3).Select(F).ToArray(); if (a[2] == "C") s.color.Add(a[1]); } else if (a[0] == "T") s.tex[a[1]] = a.Length > 2 ? a[2] : "white"; else if (a[0] == "P") { var p = new Pass { name = a[1] }; foreach (var x in a.Skip(2)) { var k = x.Split('='); if (k[0] == "cull") p.cull = k[1] == "Back"; else if (k[0] == "zwrite") p.zwrite = k[1] == "On"; else if (k[0] == "ztest") p.zt = k[1]; else if (k[0] == "blend") p.blend = k[1] == "[_Src]"; } if (a[1] == "ShadowCaster") s.shadow = p; else if (a[1] == "DepthNormals") s.depth = p; else s.fwd = p; } }
    }
    public static bool HasShader(string n) { Parse(); return shaders.ContainsKey(n); } public static bool IsColor(string s, string n) { Parse(); return shaders.TryGetValue(s, out var x) && x.color.Contains(n); }
    static int Compile(ShaderType t, string src, string name) {
#if BOT
        string dd = Environment.GetEnvironmentVariable("OC_GLSL"); if (!string.IsNullOrEmpty(dd)) File.WriteAllText(Path.Combine(dd, name + (t == ShaderType.VertexShader ? ".vert" : t == ShaderType.ComputeShader ? ".comp" : ".frag")), src);
#endif
        int s = GL.CreateShader(t); GL.ShaderSource(s, src); GL.CompileShader(s); GL.GetShader(s, ShaderParameter.CompileStatus, out int ok); if (ok == 0) throw new Exception("Shader derlenemedi: " + name + "\n" + GL.GetShaderInfoLog(s)); return s; }
    static int Link(string name, params int[] s) { int p = GL.CreateProgram(); foreach (int x in s) GL.AttachShader(p, x); GL.LinkProgram(p); GL.GetProgram(p, GetProgramParameterName.LinkStatus, out int ok); if (ok == 0) throw new Exception("Shader bağlanamadı: " + name + "\n" + GL.GetProgramInfoLog(p)); foreach (int x in s) GL.DeleteShader(x); return p; }
    static Prog Load(Sh sh, string pass)
    {
        string b = "gl/" + sh.name + "_" + pass, n = sh.name + "." + pass; string T(string f) => Encoding.UTF8.GetString(Pak.Find(f).Read()); var p = new Prog { id = Link(n, Compile(ShaderType.VertexShader, T(b + "_vs.glsl"), n), Compile(ShaderType.FragmentShader, T(b + "_ps.glsl"), n)), idx = nprog++ };
        void Block(string bn, int bind) { int i = GL.GetUniformBlockIndex(p.id, bn); if (i >= 0) GL.UniformBlockBinding(p.id, i, bind); } Block("type_RTView", 0); Block("type_RTLight", 1); Block("type_Globals", 2); Block("type_UnityPerMaterial", 3);
        List<(string, int, int)> Members(string bn, out int size) { size = 0; int i = GL.GetUniformBlockIndex(p.id, bn); if (i < 0) return null; GL.GetActiveUniformBlock(p.id, i, ActiveUniformBlockParameter.UniformBlockDataSize, out size); GL.GetActiveUniformBlock(p.id, i, ActiveUniformBlockParameter.UniformBlockActiveUniforms, out int c); var ix = new int[c]; GL.GetActiveUniformBlock(p.id, i, ActiveUniformBlockParameter.UniformBlockActiveUniformIndices, ix); var l = new List<(string, int, int)>(); foreach (int u in ix) { string un = GL.GetActiveUniform(p.id, u, out _, out ActiveUniformType t); int uu = u; GL.GetActiveUniforms(p.id, 1, ref uu, ActiveUniformParameter.UniformOffset, out int off); l.Add((un.Substring(un.IndexOf('.') + 1), off, t == ActiveUniformType.FloatVec4 ? 4 : t == ActiveUniformType.FloatVec3 ? 3 : t == ActiveUniformType.FloatVec2 ? 2 : 1)); } return l; }
        var g = Members("type_Globals", out p.globSize); if (g != null) { foreach (var x in g) p.globMem.Add((x.Item1, x.Item2)); GL.CreateBuffers(1, out p.glob); } var mm = Members("type_UnityPerMaterial", out int ms); if (mm != null) { p.mat = true; if (sh.mem == null) { sh.mem = mm.Select(x => (x.Item1, x.Item2, x.Item3)).ToList(); sh.size = ms; } }
        GL.UseProgram(p.id); GL.GetProgram(p.id, GetProgramParameterName.ActiveUniforms, out int nu); for (int i = 0; i < nu; i++) { string un = GL.GetActiveUniform(p.id, i, out _, out _); if (!un.StartsWith("SPIRV_Cross_Combined")) continue; string k = un.Substring(20); int q = k.IndexOf("sampler", 1); if (q < 0) q = k.IndexOf("rtShadowCmp"); k = q > 0 ? k.Substring(0, q) : k; GL.Uniform1(GL.GetUniformLocation(p.id, un), p.units.Count); p.units.Add(k); } return p;
    }
    static int nprog, nmat; public static string Vendor = "", Version = "";
    public static void Init(Action<float> prog)
    {
        Vendor = GL.GetString(StringName.Renderer); Version = GL.GetString(StringName.Version); Sim.Log("ekran kartı: " + Vendor + " | " + Version); Parse(); int k = 0; foreach (var s in shaders.Values) { if (s.fwd != null) s.fwd.p = Load(s, s.fwd.name); if (s.shadow != null) s.shadow.p = Load(s, s.shadow.name); if (s.depth != null) s.depth.p = Load(s, s.depth.name); prog(.6f * ++k / shaders.Count); }
        GL.Enable(EnableCap.TextureCubeMapSeamless); GL.PixelStore(PixelStoreParameter.UnpackAlignment, 1); GL.PixelStore(PixelStoreParameter.PackAlignment, 1); InitBuffers(); InitPost(); prog(1);
    }
    // ------------------------------------------------------------------ textures
    static int white, black, gray, bump, whiteCube; static readonly ConcurrentQueue<(Pak.E e, byte[] d)> ready = new ConcurrentQueue<(Pak.E, byte[])>(); static readonly Dictionary<Pak.E, (int s, int u)> files = new Dictionary<Pak.E, (int, int)>(); static float aniso = 8; public static int Loading;
    static int Flat(byte r, byte g, byte b, byte a) { GL.CreateTextures(TextureTarget.Texture2D, 1, out int t); GL.TextureStorage2D(t, 1, SizedInternalFormat.Rgba8, 1, 1); GL.TextureSubImage2D(t, 0, 0, 0, 1, 1, PixelFormat.Rgba, PixelType.UnsignedByte, new[] { r, g, b, a }); return t; }
    /// <summary>Unpacks all textures on worker threads; the picture thread uploads them in small portions.</summary>
    public static void Preload() { var l = Pak.All.Where(e => e.kind != Pak.BYTES && e.kind != Pak.RAW).OrderBy(e => e.name.StartsWith("Tex/") ? 0 : e.name.Contains("murdoc") ? 1 : 2).ToList(); Loading = l.Count; int next = -1; int n = Math.Clamp(Environment.ProcessorCount - 2, 1, 6); for (int i = 0; i < n; i++) Task.Run(() => { while (true) { int k = System.Threading.Interlocked.Increment(ref next); if (k >= l.Count) return; while (ready.Count > 40) System.Threading.Thread.Sleep(2); try { ready.Enqueue((l[k], l[k].Read())); } catch (Exception e) { Sim.Bad("warning: doku okunamadı " + l[k].name + ": " + e.Message); } } }); }
    public static void Pump(int bytes) { while (bytes > 0 && ready.TryDequeue(out var x)) { Loading--; if (files.ContainsKey(x.e)) continue; files[x.e] = (Upload(x.e, x.d, true), 0); bytes -= x.d.Length; } }
    static int Upload(Pak.E e, byte[] d, bool srgb)
    {
        GL.CreateTextures(TextureTarget.Texture2D, 1, out int t); if (e.kind == Pak.RAW) { int lv = 1 + (int)Math.Log2(Math.Max(e.w, e.h)); GL.TextureStorage2D(t, lv, srgb ? (SizedInternalFormat)All.Srgb8Alpha8 : SizedInternalFormat.Rgba8, e.w, e.h); GL.TextureSubImage2D(t, 0, 0, 0, e.w, e.h, PixelFormat.Rgba, PixelType.UnsignedByte, d); GL.GenerateTextureMipmap(t); }
        else { int f = e.kind == Pak.BC1 ? 0x83F0 : e.kind == Pak.BC1S ? 0x8C4C : e.kind == Pak.BC3S ? 0x8C4F : e.kind == Pak.BC4 ? 0x8DBB : e.kind == Pak.BC5 ? 0x8DBD : e.kind == Pak.BC7S ? 0x8E8D : 0x8E8C, bs = e.kind == Pak.BC1 || e.kind == Pak.BC1S || e.kind == Pak.BC4 ? 8 : 16, o = 0; GL.TextureStorage2D(t, e.mips, (SizedInternalFormat)f, e.w, e.h); fixed (byte* p = d) for (int i = 0; i < e.mips; i++) { int w = Math.Max(1, e.w >> i), h = Math.Max(1, e.h >> i), n = (w + 3) / 4 * ((h + 3) / 4) * bs; GL.CompressedTextureSubImage2D(t, i, 0, 0, w, h, (PixelFormat)f, n, (IntPtr)(p + o)); o += n; } }
        if (e.kind == Pak.BC4) { GL.TextureParameter(t, TextureParameterName.TextureSwizzleG, (int)All.Red); GL.TextureParameter(t, TextureParameterName.TextureSwizzleB, (int)All.Red); } bool clamp = e.name.StartsWith("Sprites/") || e.name.StartsWith("Portraits/"); int wrap = clamp ? (int)TextureWrapMode_.Clamp : (int)TextureWrapMode_.Repeat; GL.TextureParameter(t, TextureParameterName.TextureWrapS, wrap); GL.TextureParameter(t, TextureParameterName.TextureWrapT, wrap); GL.TextureParameter(t, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.LinearMipmapLinear); GL.TextureParameter(t, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear); GL.TextureParameter(t, (TextureParameterName)0x84FE, aniso); return t;
    }
    enum TextureWrapMode_ { Repeat = 0x2901, Clamp = 0x812F }
    public static int Tex(Texture t, bool srgb)
    {
        if (t is null) return white; if (t.file != null) { files.TryGetValue(t.file, out var f); bool two = t.file.kind == Pak.RAW && !srgb; int g = two ? f.u : f.s; if (g == 0) { g = Upload(t.file, t.file.Read(), !two); files[t.file] = two ? (f.s, g) : (g, f.u); } return g; }
        if (t is Texture2D q && q.px != null) { if (t.glU == 0) { GL.CreateTextures(TextureTarget.Texture2D, 1, out t.glU); GL.TextureStorage2D(t.glU, 1, SizedInternalFormat.Rgba8, t.width, t.height); GL.TextureParameter(t.glU, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear); GL.TextureParameter(t.glU, TextureParameterName.TextureWrapS, (int)TextureWrapMode_.Clamp); GL.TextureParameter(t.glU, TextureParameterName.TextureWrapT, (int)TextureWrapMode_.Clamp); t.glS = -1; } if (t.glS != t.version) { t.glS = t.version; GL.TextureSubImage2D(t.glU, 0, 0, 0, t.width, t.height, PixelFormat.Rgba, PixelType.UnsignedByte, q.px); } return t.glU; }
        return white;
    }
    // ------------------------------------------------------------------ geometry buffers
    const int VS = 48; static int vbo, ibo, inst, cmd, skinV, skinSrc, boneB, dynV, dynI, vaoS, vaoK, vaoD, capV, capI, usedV, usedI, capSrc, usedSrc, viewU, lightU, skinProg; static int[] viewUbo = new int[5]; public static int Tris, Draws, Batches;
    static void InitBuffers()
    {
        GL.CreateBuffers(1, out vbo); GL.CreateBuffers(1, out ibo); GL.CreateBuffers(1, out inst); GL.CreateBuffers(1, out cmd); GL.CreateBuffers(1, out skinV); GL.CreateBuffers(1, out skinSrc); GL.CreateBuffers(1, out boneB); GL.CreateBuffers(1, out dynV); GL.CreateBuffers(1, out dynI); GL.CreateBuffers(1, out lightU); GL.CreateBuffers(5, viewUbo); capV = 3200000; capI = 4900000; capSrc = 140000; GL.NamedBufferData(vbo, (IntPtr)((long)capV * VS), IntPtr.Zero, BufferUsageHint.StaticDraw); GL.NamedBufferData(ibo, capI * 4, IntPtr.Zero, BufferUsageHint.StaticDraw); GL.NamedBufferData(skinSrc, capSrc * 56, IntPtr.Zero, BufferUsageHint.StaticDraw); GL.NamedBufferData(skinV, SkinMax * VS, IntPtr.Zero, BufferUsageHint.DynamicCopy); GL.NamedBufferData(boneB, BoneMax * 48, IntPtr.Zero, BufferUsageHint.StreamDraw);
        vaoS = Vao(vbo, ibo, false); vaoK = Vao(skinV, ibo, false); vaoD = Vao(dynV, dynI, true); white = Flat(255, 255, 255, 255); black = Flat(0, 0, 0, 255); gray = Flat(128, 128, 128, 128); bump = Flat(128, 128, 255, 255);
        skinProg = Link("skin", Compile(ShaderType.ComputeShader, SkinSrc, "skin")); aniso = Math.Min(8, GL.GetFloat((GetPName)0x84FF));
    }
    static int Vao(int vb, int ib, bool dyn)
    {
        GL.CreateVertexArrays(1, out int a); int st = dyn ? 60 : VS; GL.VertexArrayVertexBuffer(a, 0, vb, IntPtr.Zero, st); GL.VertexArrayVertexBuffer(a, 1, inst, IntPtr.Zero, 48); GL.VertexArrayBindingDivisor(a, 1, 1); GL.VertexArrayElementBuffer(a, ib); void At(int i, int n, VertexAttribType t, bool norm, int o, int b = 0) { GL.EnableVertexArrayAttrib(a, i); GL.VertexArrayAttribFormat(a, i, n, t, norm, o); GL.VertexArrayAttribBinding(a, i, b); }
        At(0, 3, VertexAttribType.Float, false, 0); At(1, 4, VertexAttribType.Short, true, 12); At(2, 4, VertexAttribType.Short, true, 20); At(3, 2, VertexAttribType.Float, false, 28); At(4, 2, VertexAttribType.Float, false, 36); if (dyn) At(5, 4, VertexAttribType.Float, false, 44); else At(5, 4, VertexAttribType.UnsignedByte, true, 44); At(6, 4, VertexAttribType.Float, false, 0, 1); At(7, 4, VertexAttribType.Float, false, 16, 1); At(8, 4, VertexAttribType.Float, false, 32, 1); return a;
    }
    static short Sn(float f) => (short)Math.Clamp(MathF.Round(f * 32767), -32767, 32767);
    static void Write(byte* d, Mesh m, int i, bool dyn)
    {
        float* f = (float*)d; f[0] = m.v[i].x; f[1] = m.v[i].y; f[2] = m.v[i].z; short* s = (short*)(d + 12); if (m.n != null) { s[0] = Sn(m.n[i].x); s[1] = Sn(m.n[i].y); s[2] = Sn(m.n[i].z); } else { s[0] = s[2] = 0; s[1] = 32767; } s[3] = 0; if (m.tan != null) { s[4] = Sn(m.tan[i].x); s[5] = Sn(m.tan[i].y); s[6] = Sn(m.tan[i].z); s[7] = Sn(m.tan[i].w); } else { s[4] = 32767; s[5] = s[6] = 0; s[7] = 32767; }
        f[7] = m.uv0 != null ? m.uv0[i].x : 0; f[8] = m.uv0 != null ? m.uv0[i].y : 0; f[9] = m.uv1 != null ? m.uv1[i].x : 0; f[10] = m.uv1 != null ? m.uv1[i].y : 0; if (dyn) { Color c = m.colF != null ? m.colF[i] : m.col != null ? m.col[i] : Color.white; f[11] = c.r; f[12] = c.g; f[13] = c.b; f[14] = c.a; } else { Color32 c = m.col != null ? m.col[i] : new Color32(255, 255, 255, 255); d[44] = c.r; d[45] = c.g; d[46] = c.b; d[47] = c.a; }
    }
    static void Grow(ref int buf, int used, ref int cap, int need, int st, Action<int> bind) { if (used + need <= cap) return; int nc = Math.Max(used + need, cap + cap / 2); GL.CreateBuffers(1, out int b); GL.NamedBufferData(b, (IntPtr)((long)nc * st), IntPtr.Zero, BufferUsageHint.StaticDraw); GL.CopyNamedBufferSubData(buf, b, IntPtr.Zero, IntPtr.Zero, (IntPtr)((long)used * st)); GL.DeleteBuffer(buf); buf = b; cap = nc; bind(b); Sim.Log("tampon büyüdü: " + nc * (long)st / 1000000 + " MB"); }
    static readonly byte[] tmp = new byte[4096 * 60]; static byte[] big = new byte[1 << 20];
    public static readonly Dictionary<string, (int n, long v)> up = new Dictionary<string, (int, long)>(); public static string Mem() => $"köşe {usedV / 1000}k/{capV / 1000}k dizin {usedI / 1000}k iskelet {usedSrc / 1000}k: " + string.Join(", ", up.OrderByDescending(x => x.Value.v).Take(14).Select(x => x.Key + " x" + x.Value.n + " " + x.Value.v / 1000 + "k"));
    static GMesh Ensure(Mesh m, bool skin)
    {
        if (m.g != null) return m.g; up[m.name] = (up.TryGetValue(m.name, out var uo) ? uo.n + 1 : 1, uo.v + m.v.Length); var g = m.g = new GMesh { nv = m.v.Length, first = new int[m.tri.Length], count = new int[m.tri.Length] }; int ni = m.tri.Sum(t => t.Length); Grow(ref ibo, usedI, ref capI, ni, 4, b => { GL.VertexArrayElementBuffer(vaoS, b); GL.VertexArrayElementBuffer(vaoK, b); }); g.baseI = usedI; for (int i = 0; i < m.tri.Length; i++) { g.first[i] = usedI; g.count[i] = m.tri[i].Length; if (m.tri[i].Length > 0) GL.NamedBufferSubData(ibo, (IntPtr)(usedI * 4L), m.tri[i].Length * 4, m.tri[i]); usedI += m.tri[i].Length; }
        if (skin)
        {
            Grow(ref skinSrc, usedSrc, ref capSrc, g.nv, 56, b => { }); g.skin = usedSrc; var f = new float[g.nv * 14]; var ix = System.Runtime.InteropServices.MemoryMarshal.Cast<float, uint>(f.AsSpan()); for (int i = 0; i < g.nv; i++) { int o = i * 14; var t = m.tan != null ? m.tan[i] : new Vector4(1, 0, 0, 1); var w = m.boneWeights[i]; f[o] = m.v[i].x; f[o + 1] = m.v[i].y; f[o + 2] = m.v[i].z; f[o + 3] = m.n[i].x; f[o + 4] = m.n[i].y; f[o + 5] = m.n[i].z; f[o + 6] = t.x; f[o + 7] = t.y; f[o + 8] = t.z; f[o + 9] = t.w; f[o + 10] = m.uv0[i].x; f[o + 11] = m.uv0[i].y; ix[o + 12] = (uint)(w.boneIndex0 | w.boneIndex1 << 8 | w.boneIndex2 << 16 | w.boneIndex3 << 24); uint B(float q) => (uint)Math.Clamp((int)MathF.Round(q * 255), 0, 255); ix[o + 13] = B(w.weight0) | B(w.weight1) << 8 | B(w.weight2) << 16 | B(w.weight3) << 24; } GL.NamedBufferSubData(skinSrc, (IntPtr)(usedSrc * 56L), f.Length * 4, f); usedSrc += g.nv;
        }
        else { Grow(ref vbo, usedV, ref capV, g.nv, VS, b => GL.VertexArrayVertexBuffer(vaoS, 0, b, IntPtr.Zero, VS)); g.baseV = usedV; int n = g.nv * VS; if (big.Length < n) big = new byte[n * 5 / 4]; fixed (byte* p = big) { for (int i = 0; i < g.nv; i++) Write(p + i * VS, m, i, false); if (n > 0) GL.NamedBufferSubData(vbo, (IntPtr)((long)usedV * VS), n, (IntPtr)p); } usedV += g.nv; }
        if (m.drop) m.Forget(); return g;
    }
    const int SkinMax = 360000, BoneMax = 8192;
    const string SkinSrc = @"#version 450
layout(local_size_x=64) in;layout(std430,binding=0) readonly buffer A{float a[];};layout(std430,binding=0) readonly buffer AU{uint au[];};layout(std430,binding=1) writeonly buffer B{uint b[];};layout(std430,binding=2) readonly buffer C{vec4 c[];};uniform ivec4 r;
void main(){uint i=gl_GlobalInvocationID.x;if(i>=uint(r.z))return;uint s=(uint(r.x)+i)*14u,d=(uint(r.y)+i)*12u;uint ix=au[s+12u],w=au[s+13u];vec4 m0=vec4(0),m1=m0,m2=m0;for(int k=0;k<4;k++){float q=float(w>>(k*8)&255u)/255.;if(q<=0.)continue;uint o=(uint(r.w)+(ix>>(k*8)&255u))*3u;m0+=c[o]*q;m1+=c[o+1u]*q;m2+=c[o+2u]*q;}
vec4 p=vec4(a[s],a[s+1u],a[s+2u],1);vec3 n=vec3(a[s+3u],a[s+4u],a[s+5u]),t=vec3(a[s+6u],a[s+7u],a[s+8u]);n=vec3(dot(m0.xyz,n),dot(m1.xyz,n),dot(m2.xyz,n));t=vec3(dot(m0.xyz,t),dot(m1.xyz,t),dot(m2.xyz,t));n/=max(length(n),1e-6);t/=max(length(t),1e-6);
b[d]=floatBitsToUint(dot(m0,p));b[d+1u]=floatBitsToUint(dot(m1,p));b[d+2u]=floatBitsToUint(dot(m2,p));b[d+3u]=packSnorm2x16(n.xy);b[d+4u]=packSnorm2x16(vec2(n.z,0));b[d+5u]=packSnorm2x16(t.xy);b[d+6u]=packSnorm2x16(vec2(t.z,a[s+9u]));b[d+7u]=au[s+10u];b[d+8u]=au[s+11u];b[d+9u]=0u;b[d+10u]=0u;b[d+11u]=0xffffffffu;}";
}
