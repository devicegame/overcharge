using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Overcharge
{
    /// <summary>Motion-capture clip in the game's own compact format (see README, "Veri biçimleri").</summary>
    public class Clip
    {
        public string name; public int frames; public float fps, speed, dur, refY; public bool loop; public Vector3[] pel; public string[] bones; public Quaternion[][] q; static readonly Dictionary<string, Clip> cache = new Dictionary<string, Clip>();
        public static Clip Get(string n)
        {
            Clip c; if (cache.TryGetValue(n, out c)) return c; var d = Res.Bytes("Anims/" + n); if (d == null) { cache[n] = null; return null; } c = new Clip { name = n }; var r = new BinaryReader(new MemoryStream(d)); r.ReadInt32(); c.frames = r.ReadInt32(); c.fps = r.ReadSingle(); c.loop = r.ReadByte() != 0; c.speed = r.ReadSingle(); r.ReadSingle(); c.refY = r.ReadSingle(); r.ReadSingle(); c.pel = new Vector3[c.frames];
            for (int i = 0; i < c.frames; i++) c.pel[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); int n2 = r.ReadInt32(); c.bones = new string[n2]; c.q = new Quaternion[n2][]; for (int b = 0; b < n2; b++) { int l = r.ReadUInt16(); c.bones[b] = Encoding.UTF8.GetString(r.ReadBytes(l)); bool k = r.ReadByte() != 0; int m = k ? 1 : c.frames; var a = new Quaternion[m]; for (int i = 0; i < m; i++) a[i] = new Quaternion(r.ReadInt16() / 32767f, r.ReadInt16() / 32767f, r.ReadInt16() / 32767f, r.ReadInt16() / 32767f); c.q[b] = a; }
            c.dur = (c.frames - 1) / c.fps; cache[n] = c; return c;
        }
    }

    /// <summary>Skinned character loaded from Chars/*.bytes; one shared mesh, any number of rigs.</summary>
    public class CharModel
    {
        public string name; public int n; public string[] bones; public int[] parent; public Vector3[] pos; public Quaternion[] rot; public Mesh mesh; public string[] kinds; public Dictionary<string, int> idx = new Dictionary<string, int>(); readonly Dictionary<Clip, int[]> maps = new Dictionary<Clip, int[]>(); public float pelvisY, height; public Vector3 jawAxis = Vector3.up; static readonly Dictionary<string, CharModel> cache = new Dictionary<string, CharModel>();
        public static CharModel Get(string id)
        {
            CharModel c; if (cache.TryGetValue(id, out c) && c.mesh) return c; var d = Res.Bytes("Chars/" + id); if (d == null) throw new Exception("Karakter verisi yok: " + id); c = new CharModel { name = id }; var r = new BinaryReader(new MemoryStream(d)); r.ReadInt32(); int n = c.n = r.ReadInt32(); c.bones = new string[n]; c.parent = new int[n]; c.pos = new Vector3[n]; c.rot = new Quaternion[n];
            for (int i = 0; i < n; i++) { int l = r.ReadUInt16(); c.bones[i] = Encoding.UTF8.GetString(r.ReadBytes(l)); c.idx[c.bones[i]] = i; c.parent[i] = r.ReadInt32(); c.pos[i] = V(r); c.rot[i] = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); }
            int vc = r.ReadInt32(); var v = new Vector3[vc]; var nr = new Vector3[vc]; var uv = new Vector2[vc]; var w = new BoneWeight[vc]; for (int i = 0; i < vc; i++) v[i] = V(r); for (int i = 0; i < vc; i++) nr[i] = V(r); for (int i = 0; i < vc; i++) uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); for (int i = 0; i < vc; i++) { var b = r.ReadBytes(4); w[i].boneIndex0 = b[0]; w[i].boneIndex1 = b[1]; w[i].boneIndex2 = b[2]; w[i].boneIndex3 = b[3]; } for (int i = 0; i < vc; i++) { var b = r.ReadBytes(4); w[i].weight0 = b[0] / 255f; w[i].weight1 = b[1] / 255f; w[i].weight2 = b[2] / 255f; w[i].weight3 = b[3] / 255f; }
            int sc = r.ReadInt32(); c.kinds = new string[sc]; var m = new Mesh { name = id }; m.vertices = v; m.normals = nr; m.uv = uv; m.boneWeights = w; m.subMeshCount = sc; for (int s = 0; s < sc; s++) { int l = r.ReadUInt16(); c.kinds[s] = Encoding.UTF8.GetString(r.ReadBytes(l)); int ic = r.ReadInt32(); var t = new int[ic]; for (int i = 0; i < ic; i++) t[i % 3 == 0 ? i : i % 3 == 1 ? i + 1 : i - 1] = r.ReadInt32(); m.SetTriangles(t, s); } // files are counter-clockwise, Unity wants clockwise
            m.RecalculateTangents(); m.RecalculateBounds(); c.height = m.bounds.max.y; var gp = new Vector3[n]; var gr = new Quaternion[n]; var bp = new Matrix4x4[n]; for (int i = 0; i < n; i++) { int p = c.parent[i]; gp[i] = p < 0 ? c.pos[i] : gp[p] + gr[p] * c.pos[i]; gr[i] = p < 0 ? c.rot[i] : gr[p] * c.rot[i]; bp[i] = Matrix4x4.TRS(gp[i], gr[i], Vector3.one).inverse; } m.bindposes = bp; int jw; if (c.idx.TryGetValue("MJaw", out jw)) JawFrom(c, gr[jw]); c.mesh = m; c.pelvisY = c.pos[0].y; cache[id] = c; return c;
        }
        static void JawFrom(CharModel c, Quaternion world) { c.jawAxis = Quaternion.Inverse(world) * Vector3.right; } // the jaw opens around the head's left-right axis, whatever the bone's own axes are
        static Vector3 V(BinaryReader r) { return new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); }
        public int[] Map(Clip c) { int[] m; if (maps.TryGetValue(c, out m)) return m; m = new int[c.bones.Length]; for (int i = 0; i < m.Length; i++) { int k; m[i] = idx.TryGetValue(c.bones[i], out k) ? k : -1; } maps[c] = m; return m; }
        public Material Mat(int s, bool energy)
        {
            string k = kinds[s]; bool cut = k == "opacity"; var m = Res.NewMat("Character"); m.name = name + " " + k; m.SetTexture("_BaseMap", Res.Load<Texture2D>("CharTex/" + name + "_" + k + "_C")); var nm = cut ? null : Res.Load<Texture2D>("CharTex/" + name + "_" + k + "_N"); if (nm) m.SetTexture("_BumpMap", nm); var sp = k == "body" || k == "head" ? Res.Load<Texture2D>("CharTex/" + name + "_" + k + "_S") : null; if (sp) m.SetTexture("_SpecMap", sp); m.SetFloat("_Cut", cut ? 1 : 0); m.SetFloat("_Skin", k == "head" ? 1 : k == "body" ? .35f : 0); if (cut) m.renderQueue = 2450;
            if (energy && k == "body") { m.SetTexture("_EmissionMap", Res.Load<Texture2D>("CharTex/murdoc_body_E")); m.SetFloat("_HasEmission", 1); } return m;
        }
    }

    /// <summary>
    /// Procedural animation graph on top of mocap: phase-synced locomotion, cross-faded base clips, one-shot actions,
    /// upper-body layer, look-at, aiming, lip-sync, blinking, foot placement and additive leaning.
    /// </summary>
    public class Rig
    {
        class Track { public Clip c; public float t, w, speed; public bool phase; }
        public readonly CharModel model; public readonly Transform root, body; public readonly Transform[] b; public readonly SkinnedMeshRenderer smr; public readonly Material[] mats; readonly Quaternion[] cur, tmp; readonly bool[] upper; readonly List<Track> tracks = new List<Track>(); float fade = .2f, phase;
        Clip act; float actT, actW, actSpeed, actFade; bool actUpper, actHold; Clip up; float upT, upW, upTarget; public float upWeightMul = 1;
        public Vector3? look; public float lookWeight = 1, talk, pitch, twist, lean, leanFwd, hitAmt; public Vector3 hitDir; float lookW, jaw, blinkT = 2, blink; Quaternion lookQ = Quaternion.identity; public bool feet, far; float footL, footR, pelvisOff, acc; public bool female, squint; readonly int spine, spine1, spine2, neck, head, jawI, ltop, rtop, lbot, rbot; public float yOffset, visTime;
        public readonly int handR, handL; Vector3 pel;

        public Rig(string id, Transform parent, bool energy = false)
        {
            model = CharModel.Get(id); root = new GameObject("Rig " + id).transform; root.SetParent(parent, false); body = root; b = new Transform[model.n]; cur = new Quaternion[model.n]; tmp = new Quaternion[model.n]; upper = new bool[model.n]; for (int i = 0; i < model.n; i++) { b[i] = new GameObject(model.bones[i]).transform; b[i].SetParent(model.parent[i] < 0 ? root : b[model.parent[i]], false); b[i].localPosition = model.pos[i]; b[i].localRotation = model.rot[i]; upper[i] = model.bones[i] == "Spine1" || model.parent[i] >= 0 && upper[model.parent[i]]; }
            var g = new GameObject("Govde"); g.transform.SetParent(root, false); smr = g.AddComponent<SkinnedMeshRenderer>(); smr.sharedMesh = model.mesh; smr.bones = b; smr.rootBone = b[0]; mats = new Material[model.kinds.Length]; for (int i = 0; i < mats.Length; i++) mats[i] = model.Mat(i, energy); smr.sharedMaterials = mats; smr.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.6f); smr.quality = SkinQuality.Bone4; smr.updateWhenOffscreen = false;
            spine = I("Spine"); spine1 = I("Spine1"); spine2 = I("Spine2"); neck = I("Neck"); head = I("Head"); jawI = I("MJaw"); ltop = I("LEyeBlinkTop"); rtop = I("REyeBlinkTop"); lbot = I("LEyeBlinkBottom"); rbot = I("REyeBlinkBottom"); handR = I("R Hand"); handL = I("L Hand"); female = id.StartsWith("cit_f") || id == "derya" || id == "selin" || id == "hatice" || id == "kivilcim"; Play(female ? "f_idle" : "idle", 0);
        }
        int I(string s) { int i; return model.idx.TryGetValue(s, out i) ? i : -1; }
        public Transform Bone(string s) { int i = I(s); return i < 0 ? root : b[i]; }
        public Vector3 HandPos(bool right) { return b[right ? handR : handL].TransformPoint(new Vector3(-.09f, 0, 0)); }
        public Vector3 HeadPos { get { return b[head].position + Vector3.up * .08f; } }

        // ---- control
        public string Base { get { return tracks.Count > 0 ? tracks[tracks.Count - 1].c.name : ""; } }
        public void Play(string clip, float f = .22f, float speed = 1, bool restart = false)
        {
            var c = Clip.Get(clip); if (c == null) return; if (tracks.Count > 0) { var l = tracks[tracks.Count - 1]; if (l.c == c && !restart) { l.speed = speed; return; } } fade = Mathf.Max(.001f, f); for (int i = 0; i < tracks.Count; i++) if (tracks[i].c == c) { var tk = tracks[i]; tracks.RemoveAt(i); tk.speed = speed; if (restart) tk.t = 0; tracks.Add(tk); return; }
            tracks.Add(new Track { c = c, w = f <= 0 || tracks.Count == 0 ? 1 : 0, speed = speed, phase = c.loop && c.speed > .1f }); if (tracks.Count > 5) tracks.RemoveAt(0); if (f <= 0) tracks.RemoveRange(0, tracks.Count - 1);
        }
        public float BaseTime { get { return tracks.Count == 0 ? 0 : tracks[tracks.Count - 1].t; } set { if (tracks.Count > 0) tracks[tracks.Count - 1].t = value; } }
        /// <summary>Picks and paces a locomotion clip from ground speed.</summary>
        public void Loco(float v, string idle, bool injured = false)
        {
            if (v < .12f) { Play(idle, .28f); return; } string c; if (female) c = v < 2.1f ? "f_walk" : v < 4.6f ? "f_run" : "sprint"; else c = injured && v > 1.6f ? "run_injured" : v < 1.95f ? "walk" : v < 2.75f ? "jog" : v < 4.7f ? "run" : "sprint"; var k = Clip.Get(c); Play(c, .2f, Mathf.Clamp(v / Mathf.Max(.4f, k.speed), .55f, 1.55f));
        }
        public void Act(string clip, float f = .1f, float speed = 1, bool upperOnly = false, bool hold = false) { var c = Clip.Get(clip); if (c == null) return; act = c; actT = 0; actFade = Mathf.Max(.001f, f); actSpeed = speed; actUpper = upperOnly; actHold = hold; actW = f <= 0 ? 1 : Mathf.Min(actW, .35f); }
        public void StopAct(float f = .15f) { actHold = false; actFade = f; if (act != null) actT = act.dur + 1; }
        public bool Acting { get { return act != null && (actHold || actT < act.dur); } } public string ActName { get { return Acting ? act.name : ""; } } public float ActT { get { return act == null ? 1 : actT / act.dur; } }
        public void Upper(string clip) { if (clip == null) { upTarget = 0; return; } var c = Clip.Get(clip); if (c == null) return; if (up != c) { up = c; upT = 0; } upTarget = 1; }
        public void Hit(Vector3 dir, float amt) { hitDir = dir; hitAmt = Mathf.Max(hitAmt, amt); }

        // ---- evaluation
        void Sample(Clip c, float t, Quaternion[] o, out Vector3 p)
        {
            int n = c.frames; float f = c.loop ? Mathf.Repeat(t / c.dur, 1) * (n - 1) : Mathf.Clamp(t * c.fps, 0, n - 1); int a = Mathf.Min((int)f, n - 1), z = Mathf.Min(a + 1, n - 1); float k = f - a; var m = model.Map(c); for (int i = 0; i < model.n; i++) o[i] = model.rot[i];
            for (int i = 0; i < m.Length; i++) { if (m[i] < 0) continue; var q = c.q[i]; o[m[i]] = q.Length == 1 ? q[0] : N(q[a], q[z], k); } p = Vector3.Lerp(c.pel[a], c.pel[z], k) * (model.pelvisY / c.refY);
        }
        static Quaternion N(Quaternion a, Quaternion b, float t)
        {
            float d = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w, s = d < 0 ? -t : t, u = 1 - t; float x = a.x * u + b.x * s, y = a.y * u + b.y * s, z = a.z * u + b.z * s, w = a.w * u + b.w * s, l = 1f / Mathf.Sqrt(x * x + y * y + z * z + w * w); return new Quaternion(x * l, y * l, z * l, w * l);
        }
        public void Tick(float dt)
        {
            if (far) { acc += dt; if (acc < .066f) return; dt = acc; acc = 0; } if (tracks.Count == 0) return; var last = tracks[tracks.Count - 1]; float df = dt / fade; if (last.phase) phase = Mathf.Repeat(phase + dt * last.speed / last.c.dur, 1); float tw = 0; Vector3 p; bool first = true;
            for (int i = 0; i < tracks.Count; i++) { var t = tracks[i]; t.w = Mathf.MoveTowards(t.w, i == tracks.Count - 1 ? 1 : 0, df); if (t.phase && last.phase) t.t = phase * t.c.dur; else t.t += dt * t.speed; }
            for (int i = tracks.Count - 2; i >= 0; i--) if (tracks[i].w <= 0 || last.w >= 1) tracks.RemoveAt(i);
            for (int i = 0; i < tracks.Count; i++) { var t = tracks[i]; float w = Mathf.Max(t.w, .0001f); if (first) { Sample(t.c, t.t, cur, out pel); first = false; tw = w; } else { Sample(t.c, t.t, tmp, out p); float k = i == tracks.Count - 1 ? Util.Smooth(0, 1, t.w) : w / (tw + w); tw += w; for (int j = 0; j < cur.Length; j++) cur[j] = N(cur[j], tmp[j], k); pel = Vector3.Lerp(pel, p, k); } }
            upW = Mathf.MoveTowards(upW, upTarget * upWeightMul, dt * 6); if (up != null && upW > 0) { upT += dt; Sample(up, upT, tmp, out p); for (int j = 0; j < cur.Length; j++) if (upper[j]) cur[j] = N(cur[j], tmp[j], upW); }
            if (act != null) { actT += dt * actSpeed; bool on = actHold || actT < act.dur - actFade * actSpeed; actW = Mathf.MoveTowards(actW, on ? 1 : 0, dt / actFade); Sample(act, Mathf.Min(actT, act.dur), tmp, out p); float k = Util.Smooth(0, 1, actW); for (int j = 0; j < cur.Length; j++) if (!actUpper || upper[j]) cur[j] = N(cur[j], tmp[j], k); if (!actUpper) pel = Vector3.Lerp(pel, p, k); if (actW <= 0 && !on) act = null; }
            for (int j = 0; j < cur.Length; j++) b[j].localRotation = cur[j]; b[0].localPosition = pel + Vector3.up * (yOffset + pelvisOff); if (far) return;
            // additive body language in world space
            Vector3 right = root.right, fwd = root.forward; if (Mathf.Abs(twist) > .1f || Mathf.Abs(pitch) > .1f) { var q = Quaternion.AngleAxis(twist * .34f, Vector3.up) * Quaternion.AngleAxis(-pitch * .3f, right); b[spine].rotation = Quaternion.AngleAxis(twist * .2f, Vector3.up) * b[spine].rotation; b[spine1].rotation = q * b[spine1].rotation; b[spine2].rotation = q * b[spine2].rotation; }
            if (Mathf.Abs(lean) > .1f || Mathf.Abs(leanFwd) > .1f) b[0].rotation = Quaternion.AngleAxis(-lean, fwd) * Quaternion.AngleAxis(leanFwd, right) * b[0].rotation;
            if (hitAmt > .01f) { hitAmt = Mathf.Max(0, hitAmt - dt * 3.4f); Vector3 ax = Vector3.Cross(Vector3.up, hitDir); float a = Mathf.Sin(Mathf.Min(1, hitAmt) * Mathf.PI) * 24; b[spine1].rotation = Quaternion.AngleAxis(a, ax) * b[spine1].rotation; b[head].rotation = Quaternion.AngleAxis(a * .7f, ax) * b[head].rotation; }
            LookTick(dt); Face(dt); if (feet) Feet(dt); else { pelvisOff = Mathf.MoveTowards(pelvisOff, 0, dt); footL = footR = 0; }
        }
        void LookTick(float dt)
        {
            float want = 0; Quaternion q = Quaternion.identity; if (look.HasValue) { Vector3 d = look.Value - b[head].position, l = root.InverseTransformDirection(d.normalized); float yaw = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg, pit = -Mathf.Asin(Mathf.Clamp(l.y, -1, 1)) * Mathf.Rad2Deg; if (Mathf.Abs(yaw) < 115) { yaw = Mathf.Clamp(yaw, -72, 72); pit = Mathf.Clamp(pit, -38, 34); q = Quaternion.Euler(pit, yaw, 0); want = lookWeight; } }
            lookW = Mathf.MoveTowards(lookW, want, dt * 2.4f); if (want > 0) lookQ = Util.Damp(lookQ, q, 7, dt); if (lookW < .01f) return; Quaternion half = Quaternion.Slerp(Quaternion.identity, lookQ, lookW * .34f), rq = root.rotation, inv = Quaternion.Inverse(rq); half = rq * half * inv; b[spine2].rotation = Quaternion.Slerp(Quaternion.identity, half, .35f) * b[spine2].rotation; b[neck].rotation = half * b[neck].rotation; b[head].rotation = half * b[head].rotation; float l2 = b[ltop].localPosition.x; if (l2 > 99) return;
        }
        void Face(float dt)
        {
            if (jawI < 0) return; jaw = Mathf.Lerp(jaw, talk, 1 - Mathf.Exp(-22 * dt)); b[jawI].localRotation = model.rot[jawI] * Quaternion.AngleAxis(jaw * 9.5f, model.jawAxis); if (ltop < 0) return; blinkT -= dt; if (blinkT < 0) { blinkT = Util.Rand(1.6f, 5.2f); blink = 1; } blink = Mathf.Max(0, blink - dt * 6.5f); float k = Mathf.Sin(blink * Mathf.PI) * .92f; if (squint) k = Mathf.Max(k, .25f); b[ltop].localPosition = Vector3.Lerp(model.pos[ltop], model.pos[lbot], k); b[rtop].localPosition = Vector3.Lerp(model.pos[rtop], model.pos[rbot], k);
        }
        public void EyesClosed() { if (ltop < 0) return; b[ltop].localPosition = Vector3.Lerp(model.pos[ltop], model.pos[lbot], .95f); b[rtop].localPosition = Vector3.Lerp(model.pos[rtop], model.pos[rbot], .95f); }
        void Feet(float dt)
        {
            int lt = I("L Thigh"), lc = I("L Calf"), lf = I("L Foot"), rt = I("R Thigh"), rc = I("R Calf"), rf = I("R Foot"); float y0 = root.position.y; float gl = Gnd(b[lf].position, y0), gr = Gnd(b[rf].position, y0); footL = Util.Damp(footL, gl, 14, dt); footR = Util.Damp(footR, gr, 14, dt); float drop = Mathf.Min(0, Mathf.Min(footL, footR)); pelvisOff = Util.Damp(pelvisOff, drop, 12, dt);
            Leg(b[lt], b[lc], b[lf], footL - pelvisOff); Leg(b[rt], b[rc], b[rf], footR - pelvisOff);
        }
        static float Gnd(Vector3 f, float y0) { RaycastHit h; if (Physics.Raycast(new Vector3(f.x, y0 + .55f, f.z), Vector3.down, out h, 1.05f, Layers.World)) return Mathf.Clamp(h.point.y - y0, -.42f, .42f); return 0; }
        static void Leg(Transform a, Transform m, Transform e, float up)
        {
            if (Mathf.Abs(up) < .004f) return; Quaternion er = e.rotation; Vector3 A = a.position, M0 = m.position, E = e.position, T = E + Vector3.up * up; float l1 = Vector3.Distance(A, M0), l2 = Vector3.Distance(M0, E), d = Mathf.Clamp(Vector3.Distance(A, T), .05f, (l1 + l2) * .999f); Vector3 ax = Vector3.Cross(M0 - A, E - M0); if (ax.sqrMagnitude < 1e-6f) return; ax.Normalize();
            float cur = Mathf.Acos(Mathf.Clamp(Vector3.Dot((E - A).normalized, (M0 - A).normalized), -1, 1)), want = Mathf.Acos(Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2 * l1 * d), -1, 1)); a.rotation = Quaternion.AngleAxis((cur - want) * Mathf.Rad2Deg, ax) * a.rotation; Vector3 M1 = m.position; Vector3 c2 = (e.position - M1).normalized; Vector3 dirT = (T - A).normalized; Vector3 want2 = (A + dirT * d - M1).normalized; m.rotation = Quaternion.FromToRotation(c2, want2) * m.rotation; Vector3 e1 = e.position; a.rotation = Quaternion.FromToRotation((e1 - A).normalized, dirT) * a.rotation; e.rotation = er;
        }
        public void Set(string prop, float v) { foreach (var m in mats) m.SetFloat(prop, v); }
        public void SetCol(string prop, Color v) { foreach (var m in mats) m.SetColor(prop, v); }
        public void Visible(bool v) { smr.enabled = v; }
    }
}
