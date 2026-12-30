using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Overcharge
{
    /// <summary>Screen-space light shafts from the low sun: mask the bright sky, blur it away from the sun, add it back. Quarter-resolution.</summary>
    public static class GodRays
    {
        public static bool On = true; static Pass pass; static Camera cam; static float strength; static bool broken; static readonly int PRay = Shader.PropertyToID("_OCRay"), PCol = Shader.PropertyToID("_OCRayCol");
        public static void Install(Camera c)
        {
            cam = c; RenderPipelineManager.beginCameraRendering -= Begin; Material m = null; try { m = Res.NewMat("GodRays"); } catch (Exception) { } if (m == null) return; pass = new Pass(m); RenderPipelineManager.beginCameraRendering += Begin;
        }
        public static void Tick(float storm, float karma)
        {
            if (cam == null || pass == null) return; Vector3 v = cam.WorldToViewportPoint(cam.transform.position + City.Sun * 1000); float f = Vector3.Dot(cam.transform.forward, City.Sun), edge = Mathf.Clamp01(1.6f - Mathf.Max(Mathf.Abs(v.x - .5f), Mathf.Abs(v.y - .5f)) * 1.3f); strength = f <= .05f ? 0 : Mathf.Clamp01(f * 1.6f) * edge * (1 - storm * .9f) * .30f; pass.mat.SetVector(PRay, new Vector4(v.x, v.y, strength, cam.aspect)); Color c = Atmosphere.SunCol(karma); pass.mat.SetVector(PCol, new Vector4(c.r * 1.3f, c.g * 1.25f, c.b * 1.2f, 1));
        }
        static void Begin(ScriptableRenderContext ctx, Camera c)
        {
            if (broken || !On || c != cam || strength < .01f || pass == null || pass.mat == null) return; try { c.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass); } catch (Exception e) { broken = true; Debug.LogWarning("Işık huzmeleri kapatıldı: " + e.Message); }
        }
        class Pass : ScriptableRenderPass
        {
            public readonly Material mat; class Data { public Material mat; public TextureHandle src; public int pass; }
            public Pass(Material m) { mat = m; renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing; ConfigureInput(ScriptableRenderPassInput.Depth); requiresIntermediateTexture = true; }
            static void Draw(Data d, RasterGraphContext c) { Blitter.BlitTexture(c.cmd, d.src, new Vector4(1, 1, 0, 0), d.mat, d.pass); }
            void Add(RenderGraph g, string name, TextureHandle src, TextureHandle dst, TextureHandle depth, int p, AccessFlags f)
            {
                using (var b = g.AddRasterRenderPass<Data>(name, out var d)) { d.mat = mat; d.src = src; d.pass = p; b.UseTexture(src); if (depth.IsValid()) b.UseTexture(depth); b.SetRenderAttachment(dst, 0, f); b.SetRenderFunc(static (Data x, RasterGraphContext c) => Draw(x, c)); }
            }
            public override void RecordRenderGraph(RenderGraph g, ContextContainer frame)
            {
                var r = frame.Get<UniversalResourceData>(); if (r.isActiveTargetBackBuffer) return; TextureHandle color = r.activeColorTexture, depth = r.cameraDepthTexture; if (!color.IsValid() || !depth.IsValid()) return;
                var t = color.GetDescriptor(g); t.width = Mathf.Max(1, t.width / 4); t.height = Mathf.Max(1, t.height / 4); t.msaaSamples = MSAASamples.None; t.clearBuffer = false; t.filterMode = FilterMode.Bilinear; t.wrapMode = TextureWrapMode.Clamp; t.name = "_OCRayMask"; var a = g.CreateTexture(t); t.name = "_OCRayBlur"; var b = g.CreateTexture(t); t.name = "_OCRayBlur2"; var c = g.CreateTexture(t);
                Add(g, "Huzme maske", color, a, depth, 0, AccessFlags.WriteAll); Add(g, "Huzme 1", a, b, TextureHandle.nullHandle, 1, AccessFlags.WriteAll); Add(g, "Huzme 2", b, c, TextureHandle.nullHandle, 1, AccessFlags.WriteAll); Add(g, "Huzme ekle", c, color, TextureHandle.nullHandle, 2, AccessFlags.ReadWrite);
            }
        }
    }
}
