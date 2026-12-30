// Ogg decoding, a small software mixer with distance and panning, and output through the Windows wave API.
using System; using System.Collections.Generic; using System.IO; using System.Runtime.InteropServices; using System.Threading; using System.Threading.Tasks;

namespace UnityEngine
{
    public class AudioClip : Object
    {
        public float length; public volatile short[] pcm; public int ch = 1, rate = 44100, frames; Pak.E e; int started;
        public static AudioClip From(Pak.E e)
        {
            var c = new AudioClip { e = e }; var b = e.Read(); for (int i = 0; i < b.Length - 20; i++) if (b[i] == 1 && b[i + 1] == 'v' && b[i + 2] == 'o' && b[i + 3] == 'r' && b[i + 4] == 'b') { c.ch = b[i + 11]; c.rate = BitConverter.ToInt32(b, i + 12); break; }
            long last = 0; for (int i = b.Length - 27; i >= 0; i--) if (b[i] == 'O' && b[i + 1] == 'g' && b[i + 2] == 'g' && b[i + 3] == 'S') { last = BitConverter.ToInt64(b, i + 6); break; } c.length = last / (float)Math.Max(1, c.rate); c.Decode(b); return c;
        }
        void Decode(byte[] b)
        {
            if (Interlocked.Exchange(ref started, 1) == 1) return; Task.Run(() => { try { using var v = new NVorbis.VorbisReader(new MemoryStream(b), true); int n = v.Channels; var l = new List<short>((int)(v.TotalSamples * n) + 4096); var f = new float[8192 * n]; int k; while ((k = v.ReadSamples(f, 0, f.Length)) > 0) for (int i = 0; i < k; i++) l.Add((short)Math.Clamp(f[i] * 32767f, -32768f, 32767f)); ch = n; rate = v.SampleRate; frames = l.Count / n; pcm = l.ToArray(); } catch (Exception x) { Sim.Bad("warning: ses çözülemedi " + e.name + ": " + x.Message); pcm = new short[2]; frames = 1; } });
        }
    }
    public class AudioListener : Behaviour { internal override void Init() { Mixer.ear = transform; } }
    public class AudioSource : Behaviour
    {
        public AudioClip clip; public float volume = 1, pitch = 1, dopplerLevel, maxDistance = 500, minDistance = 1, spatialBlend; public bool loop, playOnAwake; public int priority; public AudioRolloffMode rolloffMode; internal double pos; internal volatile bool on; internal float gl, gr, tl, tr; internal bool fresh; internal float vPitch = 1; internal AudioClip cur; internal bool vLoop;
        public bool isPlaying => on && clip != null; internal override void Init() { lock (Mixer.gate) Mixer.src.Add(this); } internal override void Gone() { on = false; lock (Mixer.gate) Mixer.src.Remove(this); }
        public void Play() { lock (Mixer.gate) { cur = clip; pos = 0; fresh = true; vPitch = pitch; vLoop = loop; on = clip != null; } Mixer.Aim(this); } public void Stop() { on = false; }
        public void GetOutputData(float[] d, int c) { Array.Clear(d, 0, d.Length); var k = cur; var p = k?.pcm; if (!on || p == null) return; int o = (int)pos; for (int i = 0; i < d.Length; i++) { int s = (o + i) * k.ch; if (s < p.Length) d[i] = p[s] / 32768f * volume; } }
    }
}

public static unsafe class Mixer
{
    public const int Rate = 48000, N = 480; public static readonly object gate = new object(); public static readonly List<UnityEngine.AudioSource> src = new List<UnityEngine.AudioSource>(); public static UnityEngine.Transform ear; static Thread th; static volatile bool run; public static string info = "yok"; public static double peak; static FileStream wav; static long wavN;
    /// <summary>Main thread, once per frame: turns positions and volumes into left/right gains.</summary>
    public static bool Manual; static double owed; static float[] mf; static short[] ms; /// <summary>Self test only: sound follows the simulated clock.</summary>
    public static void Pull(float dt) { owed = Math.Min(owed + dt * Rate, Rate); mf ??= new float[N * 2]; ms ??= new short[N * 2]; while (owed >= N) { owed -= N; Fill(mf); Out(mf, ms); } } static void Out(float[] f, short[] s) { if (wav == null) return; for (int i = 0; i < f.Length; i++) s[i] = (short)(f[i] * 32767); wav.Write(MemoryMarshal.AsBytes(s.AsSpan())); wavN += s.Length * 2; }
    public static void Tick() { for (int i = 0; i < src.Count; i++) if (src[i].on) Aim(src[i]); }
    public static void Aim(UnityEngine.AudioSource a)
    {
        float v = Math.Max(0, a.volume), l = v, r = v; if (a.spatialBlend > .5f && ear is not null) { var d = a.transform.position - ear.position; float m = d.magnitude, k = 1 - Math.Clamp((m - a.minDistance) / Math.Max(.01f, a.maxDistance - a.minDistance), 0, 1); float p = m < .01f ? 0 : UnityEngine.Vector3.Dot(d / m, ear.right) * Math.Clamp(m / 3, 0, 1) * .75f; double t = (p + 1) * Math.PI / 4; l = v * k * (float)(Math.Cos(t) * 1.4142); r = v * k * (float)(Math.Sin(t) * 1.4142); } a.tl = l; a.tr = r; a.vPitch = a.pitch; a.vLoop = a.loop;
    }
    public static void Fill(float[] o)
    {
        Array.Clear(o, 0, o.Length); lock (gate) for (int s = 0; s < src.Count; s++)
        {
            var a = src[s]; if (!a.on) continue; var c = a.cur; var p = c?.pcm; if (p == null && Manual && c != null) for (int w = 0; w < 2000 && (p = c.pcm) == null; w++) Thread.Sleep(1); if (p == null) continue; int ch = c.ch, fr = c.frames; double step = a.vPitch * c.rate / (double)Rate; if (a.fresh) { a.gl = a.tl; a.gr = a.tr; a.fresh = false; } float gl = a.gl, gr = a.gr, dl = (a.tl - gl) / N, dr = (a.tr - gr) / N; double pos = a.pos;
            if (gl < 1e-4f && gr < 1e-4f && a.tl < 1e-4f && a.tr < 1e-4f) { pos += step * N; if (pos >= fr) { if (a.vLoop) pos %= fr; else a.on = false; } a.pos = pos; continue; }
            for (int i = 0; i < N; i++)
            {
                int k = (int)pos; if (k >= fr - 1) { if (!a.vLoop) { a.on = false; break; } pos -= fr - 1; if (pos < 0) pos = 0; k = (int)pos; } float f = (float)(pos - k); float l, r; if (ch == 1) { l = p[k] + (p[k + 1] - p[k]) * f; r = l; } else { int q = k * ch; l = p[q] + (p[q + ch] - p[q]) * f; r = p[q + 1] + (p[q + ch + 1] - p[q + 1]) * f; } gl += dl; gr += dr; o[i * 2] += l * gl; o[i * 2 + 1] += r * gr; pos += step;
            }
            a.pos = pos; a.gl = a.tl; a.gr = a.tr;
        }
        for (int i = 0; i < o.Length; i++) { float x = o[i] / 32768f; float m = Math.Abs(x); if (m > .7f) x = Math.Sign(x) * (.7f + .3f * (float)Math.Tanh((m - .7f) / .3f)); o[i] = x; if (m > peak) peak = m; }
    }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Fmt { public short tag, ch; public int rate, bps; public short align, bits, extra; } [StructLayout(LayoutKind.Sequential)] struct Hdr { public IntPtr data; public int len, rec; public IntPtr user; public int flags, loops; public IntPtr next, res; }
    [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr h, int dev, ref Fmt f, IntPtr cb, IntPtr inst, int flags); [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr h, Hdr* p, int n); [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr h, Hdr* p, int n); [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr h); [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr h);
    public static void Start() { run = true; string w = Environment.GetEnvironmentVariable("OC_WAV"); if (!string.IsNullOrEmpty(w)) { wav = File.Create(w); wav.Write(new byte[44]); } if (Manual) return; th = new Thread(OperatingSystem.IsWindows() && wav == null ? Win : Dummy) { IsBackground = true, Name = "Ses", Priority = ThreadPriority.AboveNormal }; th.Start(); }
    public static void Stop() { run = false; th?.Join(400); if (wav != null) { wav.Position = 0; var b = new BinaryWriter(wav); b.Write(0x46464952); b.Write((int)(36 + wavN)); b.Write(0x45564157); b.Write(0x20746D66); b.Write(16); b.Write((short)1); b.Write((short)2); b.Write(Rate); b.Write(Rate * 4); b.Write((short)4); b.Write((short)16); b.Write(0x61746164); b.Write((int)wavN); wav.Dispose(); } }
    static void Dummy(double max) { info = wav != null ? "wav" : "sessiz"; var f = new float[N * 2]; var s = new short[N * 2]; var t = System.Diagnostics.Stopwatch.StartNew(); long n = 0; while (run && t.Elapsed.TotalSeconds < max) { Fill(f); Out(f, s); n += N; double ahead = n / (double)Rate - t.Elapsed.TotalSeconds; if (ahead > .01) Thread.Sleep((int)(ahead * 1000)); } }
    static void Dummy() => Dummy(double.MaxValue);
    /// <summary>Plays through the default device; when there is none, or it is unplugged, keeps time silently and looks again every few seconds.</summary>
    static void Win() { while (run) { if (!Device()) Dummy(3); } }
    static bool told;
    static bool Device()
    {
        try
        {
            var f = new Fmt { tag = 1, ch = 2, rate = Rate, bits = 16, align = 4, bps = Rate * 4 }; using var ev = new AutoResetEvent(false); int rc = waveOutOpen(out var h, -1, ref f, ev.SafeWaitHandle.DangerousGetHandle(), IntPtr.Zero, 0x50000); if (rc != 0) { info = "aygıt açılamadı (" + rc + ")"; if (!told) Sim.Log("ses: " + info); told = true; return false; } info = "wave"; told = false; int bad = 0;
            const int B = 6; int hs = sizeof(Hdr), bytes = N * 4; var mem = (byte*)NativeMemory.AllocZeroed((nuint)(B * (hs + bytes + 16))); var hd = new Hdr*[B]; for (int i = 0; i < B; i++) { hd[i] = (Hdr*)(mem + i * hs); hd[i]->data = (IntPtr)(mem + B * hs + i * bytes); hd[i]->len = bytes; waveOutPrepareHeader(h, hd[i], hs); hd[i]->flags |= 1; }
            var o = new float[N * 2]; while (run) { bool any = false; for (int i = 0; i < B; i++) if ((hd[i]->flags & 1) != 0) { Fill(o); var d = (short*)hd[i]->data; for (int k = 0; k < o.Length; k++) d[k] = (short)(o[k] * 32767); hd[i]->flags &= ~1; if (waveOutWrite(h, hd[i], hs) != 0) { hd[i]->flags |= 1; Thread.Sleep(20); bad++; } else bad = 0; any = true; } if (bad > 40) break; if (!any) ev.WaitOne(15); } waveOutReset(h); waveOutClose(h); return bad == 0;
        }
        catch (Exception e) { info = "hata"; if (!told) Sim.Log("ses: " + e.Message); told = true; return false; }
    }
}
