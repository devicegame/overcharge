using System;
using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    /// <summary>All sound: pooled one-shots, looping emitters, voice-over with lip-sync level, music cross-fade.</summary>
    public class Sfx
    {
        public static Sfx I; public static float VolMaster = .9f, VolMusic = .7f, VolSfx = .9f, VolVoice = 1f;
        readonly List<AudioSource> pool = new List<AudioSource>(); readonly Transform root; readonly AudioSource[] mus = new AudioSource[2]; readonly float[] musT = new float[2]; int cur; string musName = ""; public AudioSource voice; public static float voiceLevel; readonly float[] buf = new float[256]; float duck = 1; Action voiceEnd; bool voiceOn; public float musicMul = 1;
        class Loop { public AudioSource s; public float target; } readonly Dictionary<string, Loop> loops = new Dictionary<string, Loop>();
        public Sfx(Transform r)
        {
            I = this; root = new GameObject("Ses").transform; root.SetParent(r, false); for (int i = 0; i < 28; i++) pool.Add(Src("s" + i)); for (int i = 0; i < 2; i++) { mus[i] = Src("muzik" + i); mus[i].loop = true; mus[i].spatialBlend = 0; mus[i].priority = 0; } voice = Src("dis ses"); voice.spatialBlend = 0; voice.priority = 1;
        }
        AudioSource Src(string n) { var g = new GameObject(n); g.transform.SetParent(root, false); var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.dopplerLevel = 0; a.rolloffMode = AudioRolloffMode.Linear; return a; }
        public static AudioClip Clip(string n) { return Res.Load<AudioClip>("Sfx/" + n); }
        public static void Play(string n, Vector3 p, float vol = 1, float pitch = 1, float range = 70)
        {
            if (I == null) return; var c = Clip(n); if (!c) return; AudioSource a = null; foreach (var s in I.pool) if (!s.isPlaying) { a = s; break; } if (a == null) a = I.pool[Util.RandI(0, I.pool.Count)]; a.transform.position = p; a.clip = c; a.volume = vol * VolSfx * VolMaster; a.pitch = pitch; a.spatialBlend = 1; a.minDistance = Mathf.Min(6, range * .1f); a.maxDistance = range; a.loop = false; a.Play();
        }
        public static void Ui(string n, float vol = 1, float pitch = 1) { if (I == null) return; var c = Clip(n); if (!c) return; AudioSource a = null; foreach (var s in I.pool) if (!s.isPlaying) { a = s; break; } if (a == null) a = I.pool[0]; a.clip = c; a.volume = vol * VolSfx * VolMaster; a.pitch = pitch; a.spatialBlend = 0; a.loop = false; a.Play(); }
        /// <summary>Keeps a named loop alive at the given volume; call every frame, it fades out by itself.</summary>
        public static void Hold(string n, float vol, float pitch = 1)
        {
            if (I == null) return; Loop l; if (!I.loops.TryGetValue(n, out l)) { var c = Clip(n); if (!c) return; l = new Loop { s = I.Src("dongu " + n) }; l.s.clip = c; l.s.loop = true; l.s.spatialBlend = 0; l.s.volume = 0; I.loops[n] = l; } l.target = vol; l.s.pitch = pitch; if (!l.s.isPlaying && vol > 0) l.s.Play();
        }
        public static float Say(string id, Action end = null, float vol = 1, bool radio = false)
        {
            if (I == null) { return 2; } var c = Res.Load<AudioClip>("Voice/" + id); if (!c) { if (end != null) end(); return 0; } I.voice.Stop(); I.voice.clip = c; I.voice.volume = vol * VolVoice * VolMaster; I.voice.pitch = 1; I.voice.Play(); I.voiceEnd = end; I.voiceOn = true; return c.length;
        }
        public static void Hush() { if (I == null) return; I.voice.Stop(); I.voiceOn = false; I.voiceEnd = null; }
        public static bool Talking { get { return I != null && I.voice.isPlaying; } }
        public static void Music(string n)
        {
            if (I == null || I.musName == n) return; I.musName = n; I.cur ^= 1; var a = I.mus[I.cur]; a.Stop(); I.musT[I.cur ^ 1] = 0; if (n == "") { I.musT[I.cur] = 0; return; } a.clip = Res.Load<AudioClip>("Music/" + n); a.volume = 0; if (a.clip) a.Play(); I.musT[I.cur] = 1;
        }
        public void Tick(float dt)
        {
            voiceLevel = 0; if (voice.isPlaying) { voice.GetOutputData(buf, 0); float s = 0; for (int i = 0; i < buf.Length; i++) s += buf[i] * buf[i]; voiceLevel = Mathf.Clamp01(Mathf.Sqrt(s / buf.Length) * 6f); } else if (voiceOn) { voiceOn = false; var e = voiceEnd; voiceEnd = null; if (e != null) e(); }
            duck = Mathf.MoveTowards(duck, voice.isPlaying ? .42f : 1, dt * 2); for (int i = 0; i < 2; i++) { float v = musT[i] * VolMusic * VolMaster * duck * musicMul * .8f; mus[i].volume = Mathf.MoveTowards(mus[i].volume, v, dt * .55f); if (musT[i] == 0 && mus[i].volume <= .001f && mus[i].isPlaying) mus[i].Stop(); }
            foreach (var l in loops.Values) { l.s.volume = Mathf.MoveTowards(l.s.volume, l.target * VolSfx * VolMaster, dt * 3.5f); if (l.target <= 0 && l.s.volume <= .001f && l.s.isPlaying) l.s.Stop(); l.target = 0; }
        }
    }
}
