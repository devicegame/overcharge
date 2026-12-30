using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Overcharge
{
    /// <summary>Entry point and conductor. Everything else is created from here at run time; the scene file is empty on purpose.</summary>
    [DefaultExecutionOrder(-50)]
    public class Game : MonoBehaviour
    {
        public static Game I; public static Player P; public enum Mode { Loading, Title, Play } public Mode mode = Mode.Loading; public QuestDirector Quests; public Population Pop; public Hud Hud; public DialogueUi Dlg; public MenuUi Menu; public MapUi Map; public LlmClient Llm; public CityView View; public Npc NearNpc; public static bool God, StoryWalk; public static bool CoreOpen { get { return Story.step >= 10; } } public bool MakaraDown { get { return Story.step >= 40; } } public static Action<Camera> CameraReady; public static Action<float> FrameEnd;
        class Timer { public float t; public Action a; public bool real; } static readonly List<Timer> timers = new List<Timer>(); static float slowT, slowS = 1, stopT, noiseT, noiseR; public static Vector3 NoisePos; float saveT = 60, lowT, titleT, waterT, deadT = -1; bool saidGood, saidBad; Atmosphere atm; Fx fx; bool booted; public static float Difficulty { get { return Settings.Diff == 0 ? .55f : Settings.Diff == 1 ? 1 : 1.55f; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (I != null) return; string s = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name; if (s != "Overcharge") return; new GameObject("Overcharge").AddComponent<Game>(); }

        // ---------------------------------------------------------------- services used everywhere
        public static bool Control { get { return I != null && I.mode == Mode.Play && !Cine.Playing && !I.Blocking && P != null && !P.dead && I.deadT < 0; } }
        /// <summary>A screen that takes over the input is open.</summary>
        public bool Blocking { get { return Menu != null && Menu.page != "" || Map != null && Map.open || Dlg != null && Dlg.Open || Quests != null && Quests.radioTyping; } }
        public static void After(float t, Action a) { timers.Add(new Timer { t = t, a = a }); } public static void AfterReal(float t, Action a) { timers.Add(new Timer { t = t, a = a, real = true }); }
        public static void HitStop(float t) { stopT = Mathf.Max(stopT, t); } public static void Slow(float s, float dur) { slowS = s; slowT = dur; }
        public static void Noise(Vector3 p, float r) { NoisePos = p; noiseR = r; noiseT = .35f; } public static bool NoiseAt(Vector3 p) { return noiseT > 0 && Vector3.Distance(p, NoisePos) < noiseR; }
        public float BaseStorm { get { return Karma.V < -40 ? .28f : 0; } }
        /// <summary>Kıvılcım on the radio, with subtitle. Unimportant lines wait their turn by simply not playing.</summary>
        public void RadioSay(string id, bool urgent = false) { if (!urgent && (Sfx.Talking || Cine.Playing || Dlg.Open)) return; if (urgent) Sfx.Hush(); Sfx.Ui("radio_on", .35f); float d = Sfx.Say(id); if (d < .5f) d = 3; Hud.Sub(VoiceText.Name(VoiceText.Who(id)), VoiceText.Get(id), d + .4f, true, 2); }

        // ---------------------------------------------------------------- boot
        void Awake()
        {
            I = this; Application.targetFrameRate = -1; QualitySettings.vSyncCount = 1; Settings.Load(); var root = new GameObject("Sistem").transform; root.SetParent(transform, false); Ui.Root = root; Camera c = Camera.main; if (c == null) { var g = new GameObject("Kamera") { tag = "MainCamera" }; c = g.AddComponent<Camera>(); } if (!c.GetComponent<AudioListener>()) c.gameObject.AddComponent<AudioListener>(); c.nearClipPlane = .12f; c.farClipPlane = 2600; c.fieldOfView = 58; c.allowHDR = true; Cam.Init(c); if (CameraReady != null) CameraReady(c);
            new Sfx(root); Ui.EventSystemInit(root); Llm = new LlmClient(); Settings.Changed = ApplySettings; Hud = new Hud(); Menu = new MenuUi(); ApplySettings(); Menu.Go("load", ""); Menu.tip.text = Tips[Util.RandI(0, Tips.Length)]; Hud.Fade(1, 0); Hud.Fade(0, .5f); Cam.Script(new Vector3(-300, 40, -60), Quaternion.Euler(0, 80, 0), 40); StartCoroutine(BootSequence());
        }
        static readonly string[] Tips = { "Trafoyu kurutmak seni güçlendirir ama mahalleyi karartır.", "Karakterlere istediğin cümleyi yazabilirsin. Tehdit de bir pazarlıktır; unutmazlar.", "Hat üstünde kayarken enerjin dolar.", "Telsiz sürprizlerine 1 ve 2 dışında, T ile kendi cümlenle de cevap verebilirsin.", "Suya düşersen kısa devre yaparsın.", "Karma mavi ya da kırmızı akar: şimşeğin rengi seçimlerini gösterir." };
        IEnumerator BootSequence()
        {
            yield return null; var b = new CityBuilder(); Exception err = null; var task = Task.Run(() => { try { b.Build(); } catch (Exception e) { err = e; } }); while (!task.IsCompleted) { Menu.Loading(b.progress * .55f, "Sokaklar döşeniyor"); yield return null; } if (err != null) { Debug.LogException(err); Menu.Loading(1, "Şehir kurulamadı: " + err.Message); yield break; }
            View = new CityView(); var it = View.Build(b); while (it.MoveNext()) { Menu.Loading(.55f + View.progress * .3f, "Çatılar kapanıyor"); yield return null; } new DistrictSim(); atm = new Atmosphere(transform); fx = new Fx(transform); Menu.Loading(.88f, "Hatlara akım veriliyor"); yield return null; Physics.SyncTransforms(); Story.Init(); Pop = new Population(); Pop.SpawnNpcs(); Menu.Loading(.94f, "Herkes yerine geçiyor"); yield return null; P = new Player(Story.home, Story.homeYaw); P.Event = Story.OnPlayer; Quests = new QuestDirector(Llm); Map = new MapUi(); Dlg = new DialogueUi(); yield return null; Hook(); booted = true; Llm.Check(); Menu.Loading(1, "Hazır"); ToTitle();
        }
        void Hook()
        {
            var d = DistrictSim.I; d.Shift = (i, what, v) => { if (mode == Mode.Play && !Cine.Playing) Hud.Toast(City.Names[i] + "  ·  " + what + " " + (v > 0 ? "+" : "−") + Mathf.RoundToInt(Mathf.Abs(v) * 100) + "%", what == "Elektrik" ? Palette.Volt : v > 0 ? Palette.Gang : Palette.Heal); }; d.Blackout = i => { Hud.Toast(City.Names[i] + " karanlıkta", Palette.Bad); RadioSay("rd_dark"); }; d.Restored = i => { Hud.Toast(City.Names[i] + " yeniden aydınlık", Palette.Volt); RadioSay("rd_lit"); }; d.Freed = i => { if (mode != Mode.Play) return; Hud.Toast(City.Names[i] + " çeteden kurtuldu", Palette.Heal); Stats.Xp(120, City.Names[i]); RadioSay("rd_free"); }; d.Lost = i => Hud.Toast("Çete " + City.To[i] + " döndü", Palette.Gang);
            Karma.Changed = (v, why) => { if (mode != Mode.Play || Cine.Playing) return; if (Mathf.Abs(v) >= .5f) Hud.Toast(why + "  ·  karma " + (v > 0 ? "+" : "−") + Mathf.Abs(v).ToString("0.#"), v > 0 ? Palette.Good : Palette.Bad); if (Karma.V > 40 && !saidGood) { saidGood = true; RadioSay("rd_good"); } if (Karma.V < -40 && !saidBad) { saidBad = true; RadioSay("rd_bad"); } if (P != null && P.over <= 0 && Story.step != 35) atm.stormTarget = BaseStorm; };
            Stats.LevelUp = l => { Hud.QuestBanner("SEVİYE " + l, "Yeni yetenek puanı: K", Palette.Amber, "", 2.6f); Sfx.Ui("levelup", .8f); if (P != null) { P.hp = Stats.MaxHp; Fx.Ring(P.t.position + Vector3.up * .1f, .4f, 4, Palette.Amber, .7f); } }; Stats.Gained = (v, why) => { if (v >= 14) Hud.Toast(why + "  ·  +" + Mathf.RoundToInt(v) + " tecrübe", Palette.Amber); };
        }
        void ApplySettings() { Llm.Url = Settings.Url; Llm.Model = Settings.Model; Llm.Temperature = Settings.Temp; Llm.Enabled = Settings.LlmOn; if (Llm.Models.Count > 0) Llm.Active = Llm.Models.Contains(Settings.Model) ? Settings.Model : Llm.Models[0]; if (View != null) View.detailDist = Settings.Quality == 0 ? 90 : Settings.Quality == 1 ? 130 : 170; if (Pop != null) Pop.civMax = Settings.Quality == 0 ? 12 : Settings.Quality == 1 ? 18 : 24; }

        // ---------------------------------------------------------------- game flow
        public void ToTitle()
        {
            if (mode == Mode.Play && !P.dead && Story.step > 0 && !Cine.Playing) SaveData.Write(); mode = Mode.Title; Cine.Stop(); Quests.Abort(); Pop.ClearAll(); Hud.bossActor = null; P.dead = false; deadT = -1; P.rig.StopAct(.01f); P.Teleport(Story.edge, 262); atm.storm = atm.stormTarget = 0; titleT = 0; Menu.Go("home", ""); Sfx.Music("title"); Hud.Fade(1, 0); Hud.Fade(0, 1.6f); RefreshCursor();
        }
        void ResetWorld() { Quests.Abort(); Pop.ClearAll(); foreach (var n in City.nodes) { n.charge = 1; n.broken = false; n.regen = 0; } fx.ClearAll(); Hud.bossActor = null; Hud.waypoint = null; P.dead = false; P.over = 0; P.overMeter = 0; deadT = -1; saidGood = saidBad = false; timers.Clear(); slowT = 0; }
        public void NewGame()
        {
            ResetWorld(); SaveData.Delete(); Stats.Reset(); Karma.V = 0; NpcMemory.Reset(); Quests.log.Clear(); DistrictSim.I.Reset(); Story.Reset(); foreach (var n in City.nodes) n.tapped = n.kind == NodeKind.Transformer && Util.Hash(n.id, 3, 9) < DistrictSim.I.gang[n.district] * .8f; mode = Mode.Play; Pop.ambientFoes = false; Menu.Go("", ""); P.hp = Stats.MaxHp; P.energy = 60; RefreshCursor(); if (!Llm.Ready && Settings.LlmOn) Llm.Check();
            Cine.Run(Cuts.Prologue(), () => { DistrictSim.I.Reset(); atm.storm = atm.stormTarget = 0; Hud.Fade(0, .8f); P.Teleport(Story.edge + new Vector3(4.5f, .1f, 0), 262); P.Teleport(Story.home, Story.homeYaw); Cam.Snap(P.t.position, 262); Sfx.Music("explore"); Story.Begin(); });
        }
        public void Continue() { ResetWorld(); DistrictSim.I.Reset(); Story.Reset(); foreach (var n in City.nodes) n.tapped = n.kind == NodeKind.Transformer && Util.Hash(n.id, 3, 9) < DistrictSim.I.gang[n.district] * .8f; if (!SaveData.Read()) { NewGame(); return; } mode = Mode.Play; Menu.Go("", ""); Hud.Fade(1, 0); Hud.Fade(0, 1); Cam.Snap(P.t.position, P.yaw); atm.stormTarget = BaseStorm; saidGood = Karma.V > 40; saidBad = Karma.V < -40; if (Story.step < 10) Story.Go(Mathf.Max(1, Story.step)); Sfx.Music("explore"); RefreshCursor(); }
        public void Close() { if (Map.open) { Map.Show(false); Sfx.Ui("ui_back", .5f); } if (Menu.page != "") { Settings.Save(); Menu.Go("", ""); } RefreshCursor(); }
        public void RefreshCursor() { bool ui = mode != Mode.Play || Blocking; Cursor.lockState = ui ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = ui; }
        public void OpenDialogue(Npc n) { if (Dlg.Open) return; P.velocity = Vector3.zero; P.aiming = false; Vector3 f = Util.Flat(P.t.position - n.t.position).normalized; if (Util.FlatDist(P.t.position, n.t.position) < 1.35f) P.Teleport(City.Ground(n.t.position + f * 1.45f + Vector3.up), P.yaw); P.yaw = Mathf.Atan2(-f.x, -f.z) * Mathf.Rad2Deg; P.t.rotation = Quaternion.Euler(0, P.yaw, 0); Hud.Fade(.0f, 0); Dlg.Begin(n, new Dialogue(n.def, Llm)); RefreshCursor(); }
        public void CallRadio() { if (Dlg.Open || Quests.RadioOpen) return; Sfx.Ui("radio_on", .8f); P.rig.Act("phone", .3f); Dlg.Begin(null, new Dialogue(NpcDef.Get("kivilcim"), Llm, true)); RefreshCursor(); }
        public void DialogueClosed() { Cam.Release(.6f); RefreshCursor(); } public void RadioClosed() { RefreshCursor(); }
        public void OnQuestDone(Quest q) { RadioSay("rd_done" + Util.RandI(1, 3)); After(1, () => SaveData.Write()); } public void OnQuestFailed(Quest q) { RadioSay("rd_fail"); }
        public void Epilogue(Quest q, string line) { if (string.IsNullOrEmpty(line) || mode != Mode.Play || Cine.Playing) return; Sfx.Ui("radio_on", .5f); Hud.Sub(q.Giver.name, line, 3 + line.Length * .055f, true, 2); }
        public void OnWater() { if (Time.time > waterT) { waterT = Time.time + 45; RadioSay("rd_water"); } }
        public void OnPlayerDown(Hurt k) { deadT = 2.6f; Slow(.35f, 1.2f); Sfx.Ui("power_down", .8f); if (Quests.RadioOpen) Quests.Choose(Karma.V >= 0, null); }
        public void Respawn() { Vector3 p = Story.step == 35 ? City.NearestStreet(Story.arena + new Vector3(-40, 0, -20)) : Story.step < 10 ? Story.home : City.NearestStreet(P.t.position + new Vector3(Util.Rand(-30, 30), 0, Util.Rand(-30, 30))); deadT = -1; Menu.Go("", ""); Hud.Fade(1, 0); Hud.Fade(0, 1.2f); P.Revive(City.Ground(p + Vector3.up)); Cam.Snap(P.t.position, P.yaw); Quests.OnRevive(); Story.OnRevive(); foreach (var e in Pop.foes) { e.alert = false; e.st = Enemy.A.Idle; } RefreshCursor(); }

        // ---------------------------------------------------------------- frame
        void Update() { Frame(Time.deltaTime, Time.unscaledDeltaTime); }
        public void Frame(float dt, float ud)
        {
            ud = Mathf.Min(ud, .1f); GameInput.Poll(); Llm.Pump(); Timescale(ud); dt = Mathf.Min(dt, .05f); Timers(dt, ud); if (!booted) { Menu.Tick(ud); Hud.Tick(dt, false); Cam.Tick(null, dt, false); Sfx.I.Tick(ud); if (FrameEnd != null) FrameEnd(dt); return; }
            if (mode == Mode.Play) Play(dt, ud); else if (mode == Mode.Title) { titleT += ud; float a = titleT * .018f; Vector3 e = Story.edge; P.pose = "idle_breathe"; Vector3 c = e + new Vector3(4.3f + Mathf.Sin(a) * .35f, 1.42f + Mathf.Sin(a * .7f) * .12f, .95f + Mathf.Cos(a * 1.3f) * .3f); Cam.Script(c, Quaternion.Euler(-3.5f + Mathf.Sin(a * .9f) * .6f, 244 + Mathf.Sin(a * .6f) * 1.2f, 0), 40); }
            noiseT -= dt; for (int i = Actor.All.Count - 1; i >= 0; i--) if (i < Actor.All.Count) { var a = Actor.All[i]; if (a is Player && mode == Mode.Title) { a.Tick(dt); continue; } a.Tick(dt); } if (mode == Mode.Play) { Quests.Tick(dt); Story.Tick(dt); Projectiles.Tick(dt); Orbs.Tick(dt); Pop.Tick(dt); if (!Cine.Playing) DistrictSim.I.Tick(dt); } Cine.Tick(dt);
            if (mode == Mode.Play && !Dlg.Open && !Cine.Playing && Cam.scripted) Cam.Release(0); Cam.Tick(P, dt, Control); Vector3 cp = Cam.T.position; View.Tick(cp, Time.time, dt); atm.karma = Util.Damp(atm.karma, Karma.V / 100, 1.5f, dt); atm.Tick(cp, Time.time, dt); fx.Tick(Cam.T, dt); Dlg.Tick(ud); Map.Tick(ud); Menu.Tick(ud); Hud.Tick(dt, mode == Mode.Play && !Cine.Playing && !Dlg.Open && !Map.open && Menu.page == ""); Audio(ud); Sfx.I.Tick(ud); if (FrameEnd != null) FrameEnd(dt);
        }
        void Timescale(float ud)
        {
            slowT -= ud; stopT -= ud; float s = 1; if (Menu.page != "" && mode == Mode.Play || Map != null && Map.open) s = 0; else if (stopT > 0) s = .04f; else if (Quests != null && Quests.RadioOpen) s = Quests.radioTyping || Quests.radioWait ? .06f : .28f; else if (slowT > 0) s = slowS; Time.timeScale = s;
        }
        void Timers(float dt, float ud) { for (int i = timers.Count - 1; i >= 0; i--) { if (i >= timers.Count) continue; var t = timers[i]; t.t -= t.real ? ud : dt; if (t.t <= 0) { timers.RemoveAt(i); t.a(); } } }
        void Play(float dt, float ud)
        {
            if (deadT > 0) { deadT -= ud; if (deadT <= 0) { deadT = 0; Menu.Dead(Quests.Busy ? "Görev kaldığın aşamadan devam eder." : "Kıvılcım nabzını yeniden buldu."); RefreshCursor(); } } if (Cine.Playing) { NearNpc = null; return; } if (Quests.RadioOpen && !Quests.radioTyping || !Control) { NearNpc = null; if (!Control && !Blocking && GameInput.Pause && deadT < 0) { } if (!Control) { if (Map.open && (GameInput.Map || GameInput.Pause)) { Close(); GameInput.Clear(); } return; } }
            NearNpc = null; if (!P.InCombat && P.state == Player.S.Ground && !Quests.RadioOpen && !Quests.near && Story.step >= 10) { float b = 2.9f; foreach (var n in Pop.npcs) { float d = Vector3.Distance(n.t.position, P.t.position); if (d < b) { b = d; NearNpc = n; } } if (NearNpc != null && GameInput.Use) { OpenDialogue(NearNpc); GameInput.Clear(); return; } }
            if (GameInput.Pause) { Menu.Go("pause", "pause"); Sfx.Ui("ui_click", .5f); RefreshCursor(); GameInput.Clear(); return; } if (GameInput.Map || GameInput.Quests) { Map.Show(true); Sfx.Ui("ui_click", .5f); RefreshCursor(); GameInput.Clear(); return; } if (GameInput.Skills) { Menu.Go("skills", "game"); RefreshCursor(); GameInput.Clear(); return; } if (GameInput.Radio && !Quests.RadioOpen && Story.Free && P.state == Player.S.Ground && !P.InCombat) { CallRadio(); GameInput.Clear(); return; }
            lowT -= dt; if (P.energy < 8 && P.over <= 0 && lowT < 0 && Story.step >= 10) { lowT = 70; RadioSay("rd_low"); } saveT -= dt; if (saveT < 0 && !P.InCombat && !Quests.Busy && P.state == Player.S.Ground && Story.step >= 10 && Story.step != 35 && Story.step != 40) { saveT = 60; SaveData.Write(); }
        }
        void Audio(float ud)
        {
            float sea = Mathf.Clamp01(1 - Mathf.Max(0, Cam.T.position.x) / 130), h = Mathf.Clamp01((Cam.T.position.y - 8) / 45); Sfx.Hold("amb_sea", .10f + .42f * sea); Sfx.Hold("amb_wind", .06f + .3f * h + (P.state == Player.S.Glide || P.state == Player.S.Grind ? .25f : 0)); Sfx.Hold("amb_city", .22f * (1 - h * .6f)); if (Util.Rand(0, 1) < ud * .06f && sea > .15f) Sfx.Play(Util.Rand(0, 1) < .5f ? "gull1" : "gull2", Cam.T.position + new Vector3(-20, 14, Util.Rand(-30, 30)), .35f, Util.Rand(.9f, 1.1f), 90); if (Util.Rand(0, 1) < ud * .006f) Sfx.Play("ship_horn", new Vector3(-160, 10, Util.Rand(-200, 200)), .5f, 1, 600);
            if (mode != Mode.Play || Cine.Playing) return; Sfx.Music(Story.step == 35 || P.InCombat && Pop.FoesNear(P.t.position, 45) ? "combat" : Quests.Busy ? "tension" : "explore");
        }
        void OnApplicationQuit() { Settings.Save(); }
    }
}
