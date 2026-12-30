using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Overcharge
{
    /// <summary>The film look. Builds one global Volume at run time and drives it from Look, karma, storm and combat state.</summary>
    public static class PostFx
    {
        static VolumeProfile pr; static Bloom bloom; static ColorAdjustments col; static WhiteBalance wb; static SplitToning split; static Vignette vig; static FilmGrain grain; static DepthOfField dof; static MotionBlur mb; static ChromaticAberration ca; static LensDistortion lens; static Camera cam; static UniversalAdditionalCameraData data; static float focus = 6, dofW, fov;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() { Game.CameraReady -= Init; Game.CameraReady += Init; Game.FrameEnd -= Tick; Game.FrameEnd += Tick; }

        static void Init(Camera c)
        {
            cam = c; fov = c.fieldOfView; data = c.GetUniversalAdditionalCameraData(); data.renderPostProcessing = true; data.renderShadows = true; data.dithering = true; data.volumeLayerMask = ~0; data.requiresDepthOption = CameraOverrideOption.On; data.requiresColorOption = CameraOverrideOption.On;
            var g = new GameObject("Film"); g.transform.SetParent(Game.I.transform, false); var v = g.AddComponent<Volume>(); v.isGlobal = true; v.priority = 10; pr = ScriptableObject.CreateInstance<VolumeProfile>(); pr.name = "Overcharge Film"; v.sharedProfile = pr;
            var tone = pr.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
            bloom = pr.Add<Bloom>(); bloom.threshold.Override(1.05f); bloom.intensity.Override(.55f); bloom.scatter.Override(.72f); bloom.tint.Override(new Color(1f, .93f, .86f)); bloom.highQualityFiltering.Override(true); bloom.clamp.Override(40);
            col = pr.Add<ColorAdjustments>(); col.postExposure.Override(0); col.contrast.Override(12); col.saturation.Override(4); col.colorFilter.Override(Color.white);
            wb = pr.Add<WhiteBalance>(); wb.temperature.Override(3); wb.tint.Override(0);
            split = pr.Add<SplitToning>(); split.shadows.Override(new Color(.42f, .5f, .6f)); split.highlights.Override(new Color(.56f, .5f, .45f)); split.balance.Override(-10);
            vig = pr.Add<Vignette>(); vig.intensity.Override(.24f); vig.smoothness.Override(.45f); vig.color.Override(new Color(.02f, .02f, .05f));
            grain = pr.Add<FilmGrain>(); grain.type.Override(FilmGrainLookup.Medium2); grain.intensity.Override(.16f); grain.response.Override(.75f);
            dof = pr.Add<DepthOfField>(); dof.mode.Override(DepthOfFieldMode.Off); dof.focusDistance.Override(6); dof.aperture.Override(5); dof.focalLength.Override(60); dof.bladeCount.Override(7); dof.bladeCurvature.Override(.9f);
            mb = pr.Add<MotionBlur>(); mb.mode.Override(MotionBlurMode.CameraOnly); mb.quality.Override(MotionBlurQuality.Medium); mb.intensity.Override(.22f); mb.clamp.Override(.04f);
            ca = pr.Add<ChromaticAberration>(); ca.intensity.Override(0); lens = pr.Add<LensDistortion>(); lens.intensity.Override(0); GodRays.Install(c); applied = -1;
        }
        static int applied = -1;
        static void Quality()
        {
            applied = Settings.Quality; bool hi = applied == 2, lo = applied == 0; data.antialiasing = lo ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing; data.antialiasingQuality = hi ? AntialiasingQuality.High : AntialiasingQuality.Medium;
            var a = UniversalRenderPipeline.asset; if (a != null) { a.msaaSampleCount = hi ? 4 : lo ? 1 : 2; a.shadowDistance = hi ? 190 : lo ? 90 : 140; a.renderScale = lo ? .8f : 1; } mb.active = !lo; grain.active = !lo; GodRays.On = !lo;
        }
        static void Tick(float dt)
        {
            if (pr == null) return; if (applied != Settings.Quality) Quality(); float ud = Mathf.Min(Time.unscaledDeltaTime, .1f); var at = Atmosphere.I; float storm = at != null ? at.storm : 0, k = at != null ? at.karma : 0; var p = Game.P; float hurt = p != null && Game.Control ? Mathf.Clamp01(1 - p.hp / Mathf.Max(1, p.maxHp) - .45f) * 1.6f : 0, over = p != null && p.over > 0 ? 1 : 0;
            col.postExposure.value = Mathf.MoveTowards(col.postExposure.value, .10f + storm * .28f + Look.exposure, ud); col.saturation.value = Mathf.MoveTowards(col.saturation.value, 5 - storm * 16 - hurt * 34 + Look.sat + Mathf.Max(0, k) * 5, ud * 60); col.contrast.value = 12 + storm * 6 + Mathf.Max(0, -k) * 8; wb.temperature.value = 3 - storm * 14; wb.tint.value = Mathf.Max(0, -k) * 5;
            vig.intensity.value = Mathf.MoveTowards(vig.intensity.value, .22f + hurt * .16f + Look.vignette + (Cine.Playing ? .06f : 0), ud * .8f); bloom.intensity.value = .55f + over * .25f + Look.bloom; grain.intensity.value = .15f + Look.grain * .6f + (Cine.Playing ? .05f : 0); ca.intensity.value = Mathf.MoveTowards(ca.intensity.value, over * .25f + Look.chroma + hurt * .3f, ud * 2);
            bool want = Look.focus > .05f && Settings.Quality > 0; dofW = Mathf.MoveTowards(dofW, want ? 1 : 0, ud * 5); if (want) focus = Util.Damp(focus, Look.focus, 9, ud); dof.mode.value = dofW > .01f ? DepthOfFieldMode.Bokeh : DepthOfFieldMode.Off; if (dofW > .01f) { dof.focusDistance.value = Mathf.Max(.15f, focus); dof.aperture.value = Mathf.Lerp(16, Look.aperture, dofW); dof.focalLength.value = Mathf.Clamp(12f / Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad), 20, 90); }
            mb.intensity.value = Look.motionBlur && !Cine.Playing ? .2f : Cine.Playing ? .12f : 0; GodRays.Tick(storm, k);
        }
    }
}
