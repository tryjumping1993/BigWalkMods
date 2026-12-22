// Winter Walk: bounced light (2026-12-16; the user: "add optional global illumination ... if possible").
//
// The game lights a surface by the sun, its lamps and one colour for the sky; light that has fallen on one thing and shines on
// the next is left out. This works that out from what is on the screen (BWM/Bounce says how) and adds it to the picture after
// the solid things are drawn and before fog, glass and flames: snow lights the firs and the players from below, a lamp its
// beams, the cavern's crystals the rock round them. Anything solid that moves or glows takes part, with nothing baked (flames
// are drawn after it: what they light bounces, they themselves do not);
// what is off the screen gives nothing, so it is a little brighter or darker at the picture's edge as the view turns.
//
// Two options, both off unless asked for, each PC for itself (the user, 2026-12-16: "separate screen space illumination and hardware ray
// tracing as separate options"):
//  - screen-space illumination: config [Graphics] ScreenSpaceIllumination, 0 off, 1 low, 2 medium, 3 high (Level);
//  - hardware ray tracing: config [Graphics] HardwareRayTracing (Tracing): the same light by the card's own rays (BWM/BounceRT, RayScene.cs): what is off
//    the screen counts too, and where something stands before the sky it grows darker. It needs the game on Direct3D 12 (Steam's launch option
//    -force-d3d12) and a card that can; anywhere else it does nothing.
// With both on the rays work alone: they find what is on the screen as well, and adding the two would count that light twice. Where there can be
// no rays, the screen-space level is what is seen: without Direct3D 12, and wherever the rays' scene holds nothing (the base game's own things are not
// in it: the mainland, the menu, the first seconds of a walk).
// Tests: Level, Tracing (live), Strength, Reach, Thick, Look (the light alone), AnyCamera (the companion's cameras too), State.
//
// 2026-12-21 (the review of every effect; the user: "the ray-tracing/global illumination didn't make much of a difference").
// Why, read from the code: the isle's light has its bounce painted in already (a bright sky, shadows only 60 % dark, a
// constant fill in every shader of ours); nine pixels in ten are snow, and open snow receives nothing; nothing on the isle
// has a colour to bleed; and the screen-space kind worked out how much sky each point had lost and dropped it. That last is
// put right (SkyShade: BWM/Bounce's head says how), the one cheap change that makes the option honest; what was really
// missing, light and heat in the AIR and an hour in the picture's colours, is elsewhere (Atmosphere.cs). State is put
// together twice a second, not every frame; the pass runs after any other pass of ours at its moment (Hook.order).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WinterWalk
{
    public class BounceLight : MonoBehaviour
    {
        public BounceLight(IntPtr ptr) : base(ptr) { }

        public static int Level;                          // screen-space: 0 off, 1 low, 2 medium, 3 high
        public static bool Tracing;                       // the card's rays, if it can
        static bool raysFailed;                           // (they threw once: not again until the game is started anew)
        public static float Strength = 2.2f, Reach = 7f, Thick = 0.6f;
        public static bool Look, AnyCamera;
        public static string State = "off";

        // how hard each level works (4: with the rays): lines through a pixel, steps along each side, frames remembered, goes of the blur
        static readonly int[] slices = { 0, 1, 2, 3, 3 }, steps = { 0, 6, 8, 12, 12 }, remembers = { 0, 24, 24, 32, 32 }, blurs = { 0, 2, 3, 3, 4 };
        public static float RayReach = 60f, SkyShare = 0.6f, Rays = 2f, RayStrength = 1.6f;      // (the rays find all the light there is: less to make up for than the screen's share)
        public static float SkyShade = 0.4f;              // screen-space: how much of the sky's light is taken off where something stands before the sky (0: none, as it was)
        static float nextState;
        static readonly int idRay = Shader.PropertyToID("_BgiRay"), idScene = Shader.PropertyToID("_BgiScene");
        internal static bool CanTrace => RayScene.Can;
        static bool RaysOn => Tracing && !raysFailed && RayScene.Can;
        static bool Traced => RaysOn && RayScene.Scene != null && RayScene.Ready;

        sealed class Eye      // what is kept for a camera from one frame to the next
        {
            public int w, h, flip; public bool fresh = true;
            public RenderTexture small, light, spare; public readonly RenderTexture[] was = new RenderTexture[2], wasDepth = new RenderTexture[2];
            public Matrix4x4 wasVP; public float last;
        }
        static readonly Dictionary<IntPtr, Eye> eyes = new Dictionary<IntPtr, Eye>();
        static RenderHooks.Hook hook;
        static int frame;

        static int Id(string s) => Shader.PropertyToID(s);
        static readonly int idColor = Id("_BgiColor"), idSmall = Id("_BgiSmall"), idLight = Id("_BgiLight"), idHistory = Id("_BgiHistory"), idAlbedo = Id("_BgiAlbedo"), idNormals = Id("_BgiNormals"),
            idDepth = Id("_BgiDepth"), idWasDepth = Id("_BgiWasDepth"), idInvVP = Id("_BgiInvVP"), idVP = Id("_BgiVP"), idWasVP = Id("_BgiWasVP"), idFull = Id("_BgiFull"), idHalf = Id("_BgiHalf"),
            idEye = Id("_BgiEye"), idLens = Id("_BgiLens"), idHow = Id("_BgiHow"), idStep = Id("_BgiStep");

        void Update()
        {
            RenderHooks.Tick();
            bool rays = RaysOn;
            if (Level <= 0 && !rays)
            {
                if (eyes.Count > 0) { foreach (Eye e in eyes.Values) Free(e); eyes.Clear(); }
                if (RayScene.Scene != null) RayScene.Drop();
                State = "off" + Why(); return;
            }
            if (hook == null)
            {
                hook = new RenderHooks.Hook { name = "Winter Walk bounced light", when = RenderPassEvent.AfterRenderingSkybox, order = 10, gbuffer = true, wanted = Wanted, run = Run };
                RenderHooks.Add(hook);
            }
            Camera eye = Camera.main;
            if (rays && eye != null) { using var diag = Diag.Time("ray scene"); try { RayScene.Tick(eye.transform.position); } catch (Exception e) { Plugin.L.LogWarning("Winter Walk: ray scene: " + e); raysFailed = true; } }
            else if (RayScene.Scene != null) RayScene.Drop();
            if (Time.unscaledTime < nextState) return;
            nextState = Time.unscaledTime + 0.5f;
            State = (Traced ? "ray traced, " + RayScene.State : "screen space, level " + Level + Why()) + ", drawn " + hook.ran + " times, " + eyes.Count + " cameras; " + RenderHooks.State;
        }

        static string Why() => !Tracing || RaysOn ? "" : raysFailed ? " (the rays failed: see the log)" : " (no ray tracing here: " + RayScene.Why + ")";

        static bool Wanted(Camera c)
        {
            if (Level <= 0 && !RaysOn) return false;
            if (c.cameraType != CameraType.Game || c.orthographic || c.pixelWidth < 320) return false;
            if (AnyCamera) return c.targetTexture == null || c.pixelWidth >= 640;
            Camera main = Camera.main;
            return main != null && main.Pointer == c.Pointer;
        }

        static RenderTexture Make(int w, int h, RenderTextureFormat f, string name)
        {
            var t = new RenderTexture(w, h, 0, f) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.Create();
            return t;
        }
        static void Free(Eye e)
        {
            foreach (RenderTexture t in new[] { e.small, e.light, e.spare, e.was[0], e.was[1], e.wasDepth[0], e.wasDepth[1] }) if (t != null) { t.Release(); Destroy(t); }
            e.small = e.light = e.spare = e.was[0] = e.was[1] = e.wasDepth[0] = e.wasDepth[1] = null;
        }

        static void Run(CommandBuffer cmd, RenderHooks.Frame f)
        {
            Material m = RenderHooks.MaterialOf("BwmBounce");
            if (m == null) { Level = 0; Tracing = false; return; }
            Material rays = Traced ? RenderHooks.MaterialOf("BwmBounceRT") : null;
            if (rays == null && Level <= 0) return;      // (the rays' scene is not there yet, and nothing else is asked for)
            Camera cam = f.camera;
            float scale = 1f;
            try { scale = UniversalRenderPipeline.asset.renderScale; } catch (Exception) { }
            int W = Math.Max(8, (int)(cam.pixelWidth * scale)), H = Math.Max(8, (int)(cam.pixelHeight * scale)), w = (W + 1) / 2, h = (H + 1) / 2;
            if (!eyes.TryGetValue(cam.Pointer, out Eye e)) { if (eyes.Count > 3) { foreach (Eye x in eyes.Values) Free(x); eyes.Clear(); } eyes[cam.Pointer] = e = new Eye(); }
            if (e.w != w || e.h != h || e.small == null)
            {
                Free(e); e.w = w; e.h = h; e.fresh = true;
                e.small = Make(w, h, RenderTextureFormat.ARGBHalf, "Bwm GI small"); e.light = Make(w, h, RenderTextureFormat.ARGBHalf, "Bwm GI light"); e.spare = Make(w, h, RenderTextureFormat.ARGBHalf, "Bwm GI spare");
                for (int k = 0; k < 2; k++) { e.was[k] = Make(w, h, RenderTextureFormat.ARGBHalf, "Bwm GI was " + k); e.wasDepth[k] = Make(w, h, RenderTextureFormat.RFloat, "Bwm GI depth " + k); }
            }
            Matrix4x4 vp = GL.GetGPUProjectionMatrix(cam.projectionMatrix, true) * cam.worldToCameraMatrix;
            float now = Time.unscaledTime;
            if (e.fresh || now - e.last > 0.5f) { e.wasVP = vp; }
            int level = rays != null ? 4 : Math.Max(0, Math.Min(Level, 3));
            Vector3 eye = cam.transform.position;
            cmd.SetGlobalMatrix(idVP, vp); cmd.SetGlobalMatrix(idInvVP, vp.inverse); cmd.SetGlobalMatrix(idWasVP, e.wasVP);
            cmd.SetGlobalVector(idFull, new Vector4(W, H, 1f / W, 1f / H)); cmd.SetGlobalVector(idHalf, new Vector4(w, h, 1f / w, 1f / h));
            cmd.SetGlobalVector(idEye, new Vector4(eye.x, eye.y, eye.z, Shader.GetGlobalFloat("_BwmGBufferOct")));
            cmd.SetGlobalVector(idLens, new Vector4(H / (2f * (float)Math.Tan(cam.fieldOfView * 0.5 * Math.PI / 180.0)), slices[level], steps[level], frame++ % 4096));
            cmd.SetGlobalVector(idHow, new Vector4(Reach, Thick, rays != null ? RayStrength : Strength, e.fresh || now - e.last > 0.5f ? 1f : remembers[level]));
            cmd.SetGlobalTexture(idColor, f.color); cmd.SetGlobalTexture(idDepth, f.depth); cmd.SetGlobalTexture(idAlbedo, f.albedo); cmd.SetGlobalTexture(idNormals, f.normals);
            e.last = now; e.fresh = false; e.wasVP = vp;

            cmd.SetRenderTarget(new RenderTargetIdentifier(e.small)); RenderHooks.Draw(cmd, m, 0);
            cmd.SetGlobalTexture(idSmall, new RenderTargetIdentifier(e.small));
            cmd.SetGlobalVector(idRay, new Vector4(RayReach, rays != null ? SkyShare : SkyShade, Rays, 0f));
            if (rays != null)
            {
                cmd.BuildRayTracingAccelerationStructure(RayScene.Scene);
                cmd.SetGlobalRayTracingAccelerationStructure(idScene, RayScene.Scene);
            }
            cmd.SetRenderTarget(new RenderTargetIdentifier(e.light)); RenderHooks.Draw(cmd, rays ?? m, rays != null ? 0 : 1);
            // with the frames before
            int into = e.flip ^= 1, from = into ^ 1;
            cmd.SetGlobalTexture(idLight, new RenderTargetIdentifier(e.light)); cmd.SetGlobalTexture(idHistory, new RenderTargetIdentifier(e.was[from])); cmd.SetGlobalTexture(idWasDepth, new RenderTargetIdentifier(e.wasDepth[from]));
            cmd.SetRenderTarget(new RenderTargetIdentifier(e.was[into])); RenderHooks.Draw(cmd, m, 2);
            cmd.SetRenderTarget(new RenderTargetIdentifier(e.wasDepth[into])); RenderHooks.Draw(cmd, m, 6);
            // smoothed (the remembered light itself is left as it is)
            RenderTexture have = e.was[into];
            for (int k = 0; k < blurs[level]; k++)
            {
                RenderTexture to = k % 2 == 0 ? e.spare : e.light;
                cmd.SetGlobalTexture(idLight, new RenderTargetIdentifier(have)); cmd.SetGlobalVector(idStep, new Vector4(1 << k, 0f, 0f, 0f));
                cmd.SetRenderTarget(new RenderTargetIdentifier(to)); RenderHooks.Draw(cmd, m, 3);
                have = to;
            }
            cmd.SetGlobalTexture(idLight, new RenderTargetIdentifier(have));
            cmd.SetRenderTarget(f.color); RenderHooks.Draw(cmd, m, Look ? 5 : 4);
        }
    }
}
