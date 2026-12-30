// Scene graph, components, resources, settings and clock of the stand-alone runtime.
using System; using System.Collections; using System.Collections.Generic; using System.Globalization; using System.IO; using System.IO.Compression; using System.Linq; using System.Reflection; using System.Text; using UnityEngine.Rendering;

/// <summary>Coroutines, clock and log shared by the runtime.</summary>
public static partial class Sim
{
    public static readonly List<UnityEngine.Coroutine> cos = new List<UnityEngine.Coroutine>(); public static readonly List<UnityEngine.MonoBehaviour> monos = new List<UnityEngine.MonoBehaviour>(); public static double real; public static UnityEngine.Vector2 canvas = new UnityEngine.Vector2(1920, 1080); public static string dir = "."; static readonly Dictionary<string, int> seen = new Dictionary<string, int>(); static StreamWriter w; static readonly object gate = new object(); public static int problems; static partial void Reg(UnityEngine.GameObject g, bool on); public static void Born(UnityEngine.GameObject g) => Reg(g, true); public static void Died(UnityEngine.GameObject g) => Reg(g, false);
    public static void Open(string d) { dir = d; try { Directory.CreateDirectory(d); w = new StreamWriter(new FileStream(Path.Combine(d, "gunluk.txt"), FileMode.Create, FileAccess.Write, FileShare.ReadWrite)) { AutoFlush = true }; } catch (Exception) { } }
    public static void Log(string s) { lock (gate) { try { string l = "[" + real.ToString("0.0", CultureInfo.InvariantCulture) + "] " + s; if (w != null) w.WriteLine(l); if (App.Echo) Console.WriteLine(l); } catch (Exception) { } } }
    public static void Bad(string s) { lock (gate) { seen.TryGetValue(s, out int n); seen[s] = n + 1; if (n > 0 || seen.Count > 300) return; problems++; } Log("! " + s + (s.StartsWith("exception") || s.StartsWith("warning") ? "" : "\n" + string.Join("\n", Environment.StackTrace.Split('\n').Skip(2).Take(6)))); }
}

namespace UnityEngine
{
    public class Object
    {
        public string name = ""; public bool dead; static int ids; public readonly int id = System.Threading.Interlocked.Increment(ref ids);
        public static bool operator ==(Object a, Object b) { bool x = a is null || a.dead, y = b is null || b.dead; return x && y || !x && !y && ReferenceEquals(a, b); } public static bool operator !=(Object a, Object b) => !(a == b); public static implicit operator bool(Object o) => o != null; public override bool Equals(object o) => ReferenceEquals(this, o); public override int GetHashCode() => id;
        public static void Destroy(Object o) { if (o == null) return; if (o is GameObject g) g.Kill(); else { o.dead = true; if (o is Component c) { c.gameObject.comps.Remove(c); c.Gone(); } } }
    }
    public class GameObject : Object
    {
        public readonly List<Component> comps = new List<Component>(4); public Transform transform; bool self = true; public bool activeSelf => self; public bool isStatic; public int layer; public string tag = "Untagged";
        public GameObject(string n, params Type[] t) { name = n; transform = Array.IndexOf(t, typeof(RectTransform)) >= 0 ? new RectTransform() : new Transform(); transform.gameObject = this; comps.Add(transform); Sim.Born(this); foreach (var x in t) if (x != typeof(RectTransform)) Add(x); }
        public GameObject(string n) : this(n, Array.Empty<Type>()) { }
        public bool activeInHierarchy { get { for (var t = transform; t is not null; t = t.parent) if (!t.gameObject.self) return false; return true; } }
        Component Add(Type t) { var c = (Component)Activator.CreateInstance(t); c.gameObject = this; c.name = name; comps.Add(c); if (c is Behaviour b) b.enabled = true; c.Init(); if (c is MonoBehaviour m) m.Hook(); return c; }
        public T AddComponent<T>() where T : Component => (T)Add(typeof(T));
        public T GetComponent<T>() { for (int i = 0; i < comps.Count; i++) if (comps[i] is T x) return x; return default; }
        public void SetActive(bool a) { if (a == self) return; bool was = activeInHierarchy; self = a; if (was && !a) Sleep(this); }
        static void Sleep(GameObject g) { foreach (var c in g.comps) if (c is MonoBehaviour m) m.Sleep(); foreach (var k in g.transform.kids) if (k.gameObject.self) Sleep(k.gameObject); }
        internal void Kill() { if (dead) return; foreach (var c in transform.kids.ToArray()) c.gameObject.Kill(); foreach (var c in comps) { c.dead = true; c.Gone(); } dead = true; Sim.Died(this); if (transform.parent is not null) transform.parent.kids.Remove(transform); }
    }
    public class Component : Object { public GameObject gameObject; public Transform transform => gameObject.transform; public T GetComponent<T>() => gameObject.GetComponent<T>(); public T GetComponentInChildren<T>() { var r = GetComponent<T>(); if (r != null) return r; foreach (var k in transform.kids) { r = k.GetComponentInChildren<T>(); if (r != null) return r; } return default; } internal virtual void Init() { } internal virtual void Gone() { } }
    public class Behaviour : Component { public bool enabled; public bool isActiveAndEnabled => enabled && gameObject.activeInHierarchy; }
    public class Coroutine { public IEnumerator e; }
    public class MonoBehaviour : Behaviour
    {
        Action update, disable, quit; Action Bind(string n) { var m = GetType().GetMethod(n, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, Type.EmptyTypes, null); return m == null ? null : (Action)Delegate.CreateDelegate(typeof(Action), this, m); }
        internal void Hook() { update = Bind("Update"); disable = Bind("OnDisable"); quit = Bind("OnApplicationQuit"); Sim.monos.Add(this); Bind("Awake")?.Invoke(); } internal override void Gone() { Sim.monos.Remove(this); } internal void Sleep() { disable?.Invoke(); } public void Tick() { if (update != null && isActiveAndEnabled) update(); } public void Quit() { quit?.Invoke(); }
        public Coroutine StartCoroutine(IEnumerator e) { var c = new Coroutine { e = e }; if (e.MoveNext()) Sim.cos.Add(c); return c; }
    }
    /// <summary>Local position, rotation, scale plus a cached world matrix. A dirty node always has only dirty descendants.</summary>
    public class Transform : Component, IEnumerable
    {
        public Transform parent; public readonly List<Transform> kids = new List<Transform>(0); Vector3 lp, ls = Vector3.one; Quaternion lr = Quaternion.identity, wr; Matrix4x4 m; bool dirty = true; public int stamp;
        void Dirty() { if (dirty) return; dirty = true; for (int i = 0; i < kids.Count; i++) kids[i].Dirty(); }
        void Clean() { if (!dirty) return; m = Matrix4x4.TRS(lp, lr, ls); if (parent is null) wr = lr; else { parent.Clean(); m = parent.m * m; wr = parent.wr * lr; } dirty = false; stamp++; }
        public Vector3 localPosition { get => lp; set { if (value.Bad) { Sim.Bad("NaN localPosition " + gameObject.name); return; } lp = value; Dirty(); } } public Quaternion localRotation { get => lr; set { if (value.Bad) { Sim.Bad("bad localRotation " + gameObject.name); return; } lr = value; Dirty(); } } public Vector3 localScale { get => ls; set { ls = value; Dirty(); } }
        public Matrix4x4 localToWorldMatrix { get { Clean(); return m; } } public Quaternion rotation { get { Clean(); return wr; } set => localRotation = Quaternion.Norm(parent is null ? value : Quaternion.Inverse(parent.rotation) * value); } public Vector3 position { get { Clean(); return m.T; } set => localPosition = parent is null ? value : parent.InverseTransformPoint(value); }
        public Vector3 eulerAngles => rotation.eulerAngles; public Vector3 forward => rotation * Vector3.forward; public Vector3 up => rotation * Vector3.up; public Vector3 right => rotation * Vector3.right; public Vector3 TransformPoint(Vector3 p) { Clean(); return m.MultiplyPoint3x4(p); }
        public Vector3 InverseTransformPoint(Vector3 p) { if (parent is not null) p = parent.InverseTransformPoint(p); p = Quaternion.Inverse(lr) * (p - lp); return new Vector3(p.x / ls.x, p.y / ls.y, p.z / ls.z); } public Vector3 InverseTransformDirection(Vector3 d) => Quaternion.Inverse(rotation) * d; public Vector3 TransformDirection(Vector3 d) => rotation * d;
        public void SetParent(Transform p, bool stay = true) { Vector3 wp = position; Quaternion q = rotation; if (parent is not null) parent.kids.Remove(this); parent = p is null || p.dead ? null : p; if (parent is not null) parent.kids.Add(this); Dirty(); if (stay) { position = wp; rotation = q; } }
        public int childCount => kids.Count; public Transform GetChild(int i) => kids[i]; public IEnumerator GetEnumerator() => kids.ToArray().GetEnumerator();
    }
    public class RectTransform : Transform
    {
        public Vector2 anchorMin = new Vector2(.5f, .5f), anchorMax = new Vector2(.5f, .5f), pivot = new Vector2(.5f, .5f), anchoredPosition, sizeDelta = new Vector2(100, 100); Canvas cv; bool looked;
        public Vector2 offsetMin { get => new Vector2(anchoredPosition.x - sizeDelta.x * pivot.x, anchoredPosition.y - sizeDelta.y * pivot.y); set { var o = value - offsetMin; sizeDelta = sizeDelta - o; anchoredPosition = anchoredPosition + new Vector2(o.x * (1 - pivot.x), o.y * (1 - pivot.y)); } } public Vector2 offsetMax { get => new Vector2(anchoredPosition.x + sizeDelta.x * (1 - pivot.x), anchoredPosition.y + sizeDelta.y * (1 - pivot.y)); set { var o = value - offsetMax; sizeDelta = sizeDelta + o; anchoredPosition = anchoredPosition + new Vector2(o.x * pivot.x, o.y * pivot.y); } }
        public Vector2 Size { get { if (!looked) { cv = GetComponent<Canvas>(); looked = gameObject.comps.Count > 1; } if (cv is not null) return Sim.canvas; Vector2 ps = parent is RectTransform p ? p.Size : Sim.canvas; return new Vector2((anchorMax.x - anchorMin.x) * ps.x + sizeDelta.x, (anchorMax.y - anchorMin.y) * ps.y + sizeDelta.y); } } public Rect rect { get { var s = Size; return new Rect(-pivot.x * s.x, -pivot.y * s.y, s.x, s.y); } }
    }
    public class Shader : Object { static readonly Dictionary<string, int> ids = new Dictionary<string, int>(); public static readonly List<string> names = new List<string>(); public static readonly Dictionary<string, Vector4> globals = new Dictionary<string, Vector4>(); public static int PropertyToID(string s) { if (!ids.TryGetValue(s, out int i)) { i = ids.Count; ids[s] = i; names.Add(s); } return i; } public static Shader Find(string s) => null; public static void SetGlobalVector(int i, Vector4 v) => globals[names[i]] = v; }
    public class Material : Object
    {
        public Shader shader; public int renderQueue = -1; public readonly Dictionary<string, Vector4> v = new Dictionary<string, Vector4>(); public readonly Dictionary<string, Texture> t = new Dictionary<string, Texture>(); public int ver = 1, texVer = 1; public GMat g; public Material(Shader s) { if (s == null) Sim.Bad("null shader"); shader = s; }
        void Put(string n, Vector4 x) { if (v.TryGetValue(n, out var o) && o.x == x.x && o.y == x.y && o.z == x.z && o.w == x.w) return; v[n] = x; ver++; } public void SetColor(string n, Color c) { if (Gfx.IsColor(shader.name, n)) c = c.linear; Put(n, new Vector4(c.r, c.g, c.b, c.a)); } public void SetFloat(string n, float f) => Put(n, new Vector4(f, 0, 0, 0)); public void SetTexture(string n, Texture x) { t[n] = x; texVer++; } public void SetVector(int i, Vector4 x) => Put(Shader.names[i], x);
    }
    public class Texture : Object { public int width, height; public TextureWrapMode wrapMode; public Pak.E file; public int glS, glU; public int version; }
    public class Texture2D : Texture { public Color32[] px; public Texture2D(int w, int h, TextureFormat f, bool m) { width = w; height = h; } public Texture2D() { } public void SetPixels32(Color32[] p) { px = p; } public void Apply(bool m) { version++; } }
    public class Cubemap : Texture { public int size; public Color[][] faces = new Color[6][]; public Cubemap(int s, TextureFormat f, bool m) { size = s; } public void SetPixels(Color[] c, CubemapFace f) { faces[(int)f] = (Color[])c.Clone(); } public void Apply(bool m) { version++; } }
    public class Font : Object { public byte[] ttf; public object face; }
    public class TextAsset : Object { public byte[] bytes; public string text => Encoding.UTF8.GetString(bytes); }
    public class MeshFilter : Component { public Mesh sharedMesh; }
    public class Renderer : Component { public static readonly List<Renderer> All = new List<Renderer>(); public bool enabled = true, receiveShadows = true; public Material[] sharedMaterials = new Material[1]; public Material sharedMaterial { get => sharedMaterials[0]; set => sharedMaterials = new[] { value }; } public ShadowCastingMode shadowCastingMode = ShadowCastingMode.On; public LightProbeUsage lightProbeUsage; public Bounds localBounds; public MeshFilter mf; public int stamp = -1; public Vector3 lo, hi; public Matrix4x4 m; public bool neg; internal override void Init() { All.Add(this); } internal override void Gone() { All.Remove(this); } }
    public class MeshRenderer : Renderer { }
    public class SkinnedMeshRenderer : Renderer { public Mesh sharedMesh; public Transform[] bones; public Transform rootBone; public SkinQuality quality; public bool updateWhenOffscreen; }
    public class Light : Behaviour { public static readonly List<Light> All = new List<Light>(); public LightType type; public Color color = Color.white; public float intensity = 1, range = 10, shadowStrength = 1; public LightShadows shadows; internal override void Init() { All.Add(this); } internal override void Gone() { All.Remove(this); } }
    public class Camera : Behaviour
    {
        public float fieldOfView = 60, nearClipPlane = .3f, farClipPlane = 1000; public bool allowHDR; public float aspect => Screen.width / (float)Screen.height; static Camera first; internal override void Init() { first ??= this; } public static Camera main => first;
        public Vector3 WorldToViewportPoint(Vector3 p) { Vector3 l = Quaternion.Inverse(transform.rotation) * (p - transform.position); float t = Mathf.Tan(fieldOfView * .5f * Mathf.Deg2Rad); return new Vector3(l.x / (l.z * t * aspect) * .5f + .5f, l.y / (l.z * t) * .5f + .5f, l.z); } public Vector3 WorldToScreenPoint(Vector3 p) { var v = WorldToViewportPoint(p); return new Vector3(v.x * Screen.width, v.y * Screen.height, v.z); }
    }
    public class Canvas : Behaviour { public static readonly List<Canvas> All = new List<Canvas>(); public RenderMode renderMode; public int sortingOrder; public bool pixelPerfect; internal override void Init() { All.Add(this); } internal override void Gone() { All.Remove(this); } }
    public class CanvasGroup : Behaviour { public float alpha = 1; public bool interactable = true, blocksRaycasts = true; }
    public static class Screen { public static int width = 1280, height = 720; }
    public static class Application { public static string persistentDataPath => Sim.dir; public static int targetFrameRate { set { } } public static bool quit; public static void Quit() { quit = true; } public static bool isPlaying => true; }
    public static class Time { public static float time, deltaTime, unscaledTime, unscaledDeltaTime, timeScale = 1; public static int frameCount; }
    public static class QualitySettings { public static int vSyncCount { set { } } }
    public static class Cursor { public static CursorLockMode lockState; public static bool visible = true; }
    public static class Debug { public static void Log(object o) => Sim.Log("" + o); public static void LogWarning(object o) => Sim.Bad("warning: " + o); public static void LogError(object o) => Sim.Bad("error: " + o); public static void LogException(Exception e) => Sim.Bad("exception: " + e); }
    /// <summary>Player settings as a small text file next to the save game.</summary>
    public static class PlayerPrefs
    {
        static readonly Dictionary<string, string> d = new Dictionary<string, string>(); static bool loaded; static string F => Path.Combine(Sim.dir, "ayarlar.txt");
        static void L() { if (loaded) return; loaded = true; try { if (File.Exists(F)) foreach (var l in File.ReadAllLines(F)) { int i = l.IndexOf('='); if (i > 0) d[l.Substring(0, i)] = l.Substring(i + 1).Replace("\\n", "\n"); } } catch (Exception e) { Sim.Log("ayarlar okunamadı: " + e.Message); } }
        public static bool HasKey(string k) { L(); return d.ContainsKey(k); } public static string GetString(string k, string v) { L(); return d.TryGetValue(k, out var s) ? s : v; } public static int GetInt(string k, int v) => int.TryParse(GetString(k, ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out int i) ? i : v; public static float GetFloat(string k, float v) => float.TryParse(GetString(k, ""), NumberStyles.Float, CultureInfo.InvariantCulture, out float i) ? i : v;
        public static void SetString(string k, string v) { L(); d[k] = v ?? ""; } public static void SetInt(string k, int v) => SetString(k, v.ToString(CultureInfo.InvariantCulture)); public static void SetFloat(string k, float v) => SetString(k, v.ToString("R", CultureInfo.InvariantCulture)); public static void Save() { L(); try { File.WriteAllLines(F, d.OrderBy(x => x.Key).Select(x => x.Key + "=" + x.Value.Replace("\n", "\\n"))); } catch (Exception e) { Sim.Log("ayarlar yazılamadı: " + e.Message); } }
    }
    public static class Resources
    {
        static readonly Dictionary<string, Object> c = new Dictionary<string, Object>();
        public static T Load<T>(string p) where T : Object
        {
            string k = typeof(T).Name + p; if (c.TryGetValue(k, out var o)) return (T)o; Object r = null; if (typeof(T) == typeof(Shader)) { if (Gfx.HasShader(Path.GetFileName(p))) r = new Shader(); }
            else { var e = Pak.Find(p); if (e != null) { if (typeof(T) == typeof(TextAsset)) r = new TextAsset { bytes = e.Read() }; else if (typeof(T) == typeof(Texture2D) && e.kind != Pak.BYTES) r = new Texture2D { width = e.w, height = e.h, file = e }; else if (typeof(T) == typeof(AudioClip)) r = AudioClip.From(e); else if (typeof(T) == typeof(Font)) r = new Font { ttf = e.Read() }; } }
            if (r is not null) r.name = Path.GetFileName(p); c[k] = r; return (T)r;
        }
    }
}

/// <summary>The single data file: at the end of the exe, or next to it as oyun.pak.</summary>
public static class Pak
{
    public const int RAW = 0, BC1 = 1, BC1S = 2, BC3S = 3, BC4 = 4, BC5 = 5, BC7S = 6, BC7 = 7, BYTES = 9; static readonly Dictionary<string, E> d = new Dictionary<string, E>(); static string path; static long baseOff;
    public class E { public string name; public int kind, w, h, mips; public long off; public int len, raw; public byte[] Read() { var b = new byte[len]; using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 16)) { f.Position = baseOff + off; f.ReadExactly(b); } if (len == raw) return b; var o = new byte[raw]; if (!BrotliDecoder.TryDecompress(b, o, out int n) || n != raw) throw new InvalidDataException("Veri bozuk: " + name); return o; } }
    public static E Find(string n) => d.TryGetValue(n, out var e) ? e : null; public static IEnumerable<E> All => d.Values;
    public static bool Open()
    {
        string exe = Environment.ProcessPath ?? "", alt = Path.Combine(AppContext.BaseDirectory, "oyun.pak"), env = Environment.GetEnvironmentVariable("OC_PAK"); foreach (var p in new[] { env, exe, alt }) if (!string.IsNullOrEmpty(p) && File.Exists(p) && Try(p)) return true; return false;
    }
    static bool Try(string p)
    {
        using var f = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite); long start = 0; var r = new BinaryReader(f); if (f.Length < 32) return false; int hl = r.ReadInt32(); if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "OCPK") { f.Position = f.Length - 16; start = r.ReadInt64(); if (r.ReadInt64() != 0x4B41504347524843L || start <= 0 || start >= f.Length) return false; f.Position = start; hl = r.ReadInt32(); if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "OCPK") return false; }
        int n = r.ReadInt32(); for (int i = 0; i < n; i++) { int l = r.ReadUInt16(); var e = new E { name = Encoding.UTF8.GetString(r.ReadBytes(l)), kind = r.ReadByte(), w = r.ReadUInt16(), h = r.ReadUInt16(), mips = r.ReadByte(), off = r.ReadInt64(), len = r.ReadInt32(), raw = r.ReadInt32() }; d[e.name] = e; } path = p; baseOff = start + 4 + hl; return true;
    }
}
