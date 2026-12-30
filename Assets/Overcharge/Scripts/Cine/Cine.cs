using System;
using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    /// <summary>
    /// Cutscene runner. A cutscene is an iterator that yields seconds to wait; Shot() moves the camera while it waits,
    /// Line() speaks and subtitles. Holding the skip key jumps to the end state.
    /// </summary>
    public static class Cine
    {
        public static bool Playing; static IEnumerator<float> seq; static Action end; static float wait, shotT, shotD, skipK; static Vector3 p0, p1, l0, l1; static float f0, f1; static Func<float, Vector3> track, trackL; public static bool canSkip = true; static int ease; static string speaker = ""; static readonly List<Puppet> pup = new List<Puppet>(); public static float time; static Func<Vector3> aim; static Vector3 aimP; static Light key, rim;
        public static void Run(IEnumerator<float> s, Action done) { Stop(); Playing = true; seq = s; end = done; wait = 0; shotD = 0; skipK = 0; canSkip = true; time = 0; Game.I.Hud.Letter(true); Look.Reset(); if (Game.P != null) { Game.P.Set(Player.S.Locked); Game.P.velocity = Vector3.zero; Game.P.aiming = false; } GameInput.Clear(); Sfx.Hush(); Game.I.Hud.SubOff(); }
        public static void Stop() { if (!Playing) return; Playing = false; seq = null; foreach (var p in pup) if (!p.gone) p.Remove(); pup.Clear(); speaker = ""; aim = null; Lights(false); Player.cineVeins = -1; Look.Reset(); Game.I.Hud.Letter(false); Game.I.Hud.showSkip = false; if (Game.P != null) { Game.P.pose = null; Game.P.talkLvl = 0; Game.P.lookAt = null; Game.P.rig.Visible(true); if (Game.P.state == Player.S.Locked) { Game.P.Set(Player.S.Ground); Game.P.rig.StopAct(.25f); } } Cam.handheld = 1; Cam.Release(0); }
        static void Finish() { var e = end; end = null; Sfx.Hush(); Game.I.Hud.SubOff(); Stop(); if (e != null) e(); }
        /// <summary>Moves from (a looking at la) to (b looking at lb). A camera that would stand behind a wall swings around its subject until it can see it.</summary>
        public static float Shot(Vector3 a, Vector3 la, float fa, Vector3 b, Vector3 lb, float fb, float dur, int e = 0)
        {
            aim = null; if ((a - la).sqrMagnitude < 26 * 26) { int[] w = { 0, 22, -22, 45, -45, 70, -70, 100, -100, 135, -135, 180 }; foreach (int y in w) { Quaternion q = Quaternion.Euler(0, y, 0); Vector3 a2 = la + q * (a - la), b2 = lb + q * (b - lb); if (!Sees(a2, la) || !Sees(b2, lb)) continue; a = a2; b = b2; break; } }
            p0 = a; l0 = la; f0 = fa; p1 = b; l1 = lb; f1 = fb; shotT = 0; shotD = dur; track = trackL = null; ease = e; Look.focus = 0; Apply(0); KeyFor(a, la); return dur;
        }
        static bool Sees(Vector3 c, Vector3 l) { if (Physics.CheckSphere(c, .28f, Layers.World)) return false; Vector3 d = c - l; float m = d.magnitude; return m < .5f || !Physics.Raycast(l + d / m * .3f, d / m, m - .3f, Layers.World); }
        public static float Path(Func<float, Vector3> pos, Func<float, Vector3> look, float fa, float fb, float dur) { aim = null; track = pos; trackL = look; f0 = fa; f1 = fb; shotT = 0; shotD = dur; ease = 0; Look.focus = 0; Apply(0); Lights(false); return dur; }
        /// <summary>Keeps the current shot pointed at something that moves, such as a face, and in focus.</summary>
        public static void Aim(Func<Vector3> f, float ap = 2.2f) { aim = f; aimP = f(); Look.aperture = ap; Apply(0); }
        static Light Lamp(string n) { var g = new GameObject(n); g.transform.SetParent(Game.I.transform, false); var l = g.AddComponent<Light>(); l.type = LightType.Point; l.shadows = LightShadows.None; return l; }
        static void Lights(bool on) { if (key) key.enabled = on; if (rim) rim.enabled = on; }
        /// <summary>Close shots get a soft key and a rim light, the way a film crew would light a face.</summary>
        static void KeyFor(Vector3 cam, Vector3 look)
        {
            float d = Vector3.Distance(cam, look); if (d > 7) { Lights(false); return; } if (!key) { key = Lamp("Sahne anahtar isigi"); rim = Lamp("Sahne kontur isigi"); } Lights(true); Vector3 f = (cam - look) / Mathf.Max(.01f, d), r = Vector3.Cross(Vector3.up, f).normalized; float k = Mathf.Clamp(d * .9f, 1.1f, 3.4f), dark = .5f + Atmosphere.I.storm * .55f;
            key.transform.position = look + (f + r * .75f + Vector3.up * .55f).normalized * k; key.color = Util.Hex("FFDDB4"); key.intensity = dark * k * k; key.range = k * 3; rim.transform.position = look + (-f * 1.1f - r * .7f + Vector3.up * .8f).normalized * k; rim.color = Util.Hex("8FC4FF"); rim.intensity = dark * 1.3f * k * k; rim.range = k * 3;
        }
        public static void Focus(float m, float ap = 2.4f) { Look.focus = m; Look.aperture = ap; }
        public static float Line(string id, float extra = .35f) { speaker = VoiceText.Who(id); float d = Sfx.Say(id); if (d < .5f) d = 2 + VoiceText.Get(id).Length * .05f; Game.I.Hud.Sub(VoiceText.Name(speaker), VoiceText.Get(id), d + .25f, false, 3); return d + extra; }
        public static Puppet Actor(string model, Vector3 p, float yaw, string clip = "idle") { var a = new Puppet(model, p, yaw) { clip = clip }; pup.Add(a); return a; }
        static void Apply(float k) { float e = ease == 1 ? k * k * (3 - 2 * k) : ease == 2 ? 1 - (1 - k) * (1 - k) : k; Vector3 p = track != null ? track(e) : Vector3.Lerp(p0, p1, e), l = trackL != null ? trackL(e) : Vector3.Lerp(l0, l1, e); if (aim != null) { l = aimP; Look.focus = Vector3.Distance(p, l); } Vector3 d = l - p; if (d.sqrMagnitude < 1e-5f) d = Vector3.forward; Cam.Script(p, Quaternion.LookRotation(d), Mathf.Lerp(f0, f1, e)); }
        public static void Tick(float dt)
        {
            if (!Playing) return; time += dt; if (canSkip) { skipK = GameInput.SkipHeld || GameInput.Pause ? skipK + Time.unscaledDeltaTime * 1.25f : Mathf.Max(0, skipK - Time.unscaledDeltaTime * 2); Game.I.Hud.showSkip = skipK > 0 || time > 1.5f && time < 7; Game.I.Hud.skipK = skipK; if (skipK >= 1) { Finish(); return; } }
            if (aim != null) aimP = Vector3.Lerp(aimP, aim(), 1 - Mathf.Exp(-7 * dt)); if (shotD > 0) { shotT += dt; Apply(Mathf.Clamp01(shotT / shotD)); } wait -= dt; int g = 0; while (wait <= 0 && g++ < 50) { if (seq == null) return; if (!seq.MoveNext()) { Finish(); return; } wait += seq.Current; } float lv = Sfx.Talking ? Mathf.Max(.12f, Sfx.voiceLevel) : 0; if (Game.P != null) Game.P.talkLvl = speaker == "murdoc" ? lv : 0; foreach (var p in pup) p.talk = p.who == speaker ? lv : 0;
        }
    }

    /// <summary>A body used only inside cutscenes.</summary>
    public class Puppet : Actor
    {
        public string clip = "idle", who; public float talk, speed; public Vector3? go; public Vector3? lookAt;
        public Puppet(string model, Vector3 p, float y) { side = Side.Civ; who = model; Make(model, p, y); hp = maxHp = 1e9f; rig.feet = true; rig.Play(clip, 0); }
        public override void Damage(float d, Vector3 dir, float knock, Hurt k, Actor src) { }
        public override void Tick(float dt) { if (go != null) { Vector3 d = Util.Flat(go.Value - t.position); if (d.magnitude < .15f) go = null; else { Turn(d, 260, dt); Vector3 p = t.position + d.normalized * Mathf.Min(d.magnitude, speed * dt); RaycastHit h; if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out h, 3, Layers.World)) p.y = h.point.y; t.position = p; rig.Loco(speed, clip); } } else rig.Play(clip, .3f); rig.look = lookAt; rig.talk = talk; rig.Tick(dt); }
    }
}
