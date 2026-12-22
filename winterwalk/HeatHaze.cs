// Winter Walk: heat shimmer over fires and along the monster's breath (2026-12-21; the user: "the snow and fire effects
// can be made much more striking and believable"; the fire's review asked for it as F10, the passes' review as SP-2: one
// was built, with the second's capsules and the first's strength). BWM/Heat says how it is drawn.
//
// The hot air is laid from what FireLights already keeps (its six lights on the strongest fires near the camera: a
// bonfire, trees alight, a building, the monster's jaws, a missile, a jetpack) and the breath's jet, so there is no second
// list of what burns:
//  - over a fire: a column from a little under its middle, as tall and as wide as its body of flame is big, leaning with
//    the wind the snow falls on, hotter the stronger the fire;
//  - under a small fire that moves (a jetpack's exhaust): a short capsule downward, as hot all along;
//  - along the breath: one capsule from the jaws to the strike.
// The pass runs only while one of them can be in a camera's picture within Far metres: no fire in view, no pass, no copy
// of the picture. It costs one copy of the picture and one draw that discards nearly every pixel.
// Config [Graphics] HeatShimmer, at [Graphics] Atmosphere 1 and up. Each PC for itself.
//
// Tests: get?path=WinterWalk.HeatHaze.State ; live: Off, Shimmer (0 none, 1 as it ships, 2 strong), Angle (the bend at a
// column's heart, radians), MostPx / LeastPx (the push's ceiling, and its floor where a column is wide on the screen),
// Far, Ripples (to the metre), Rise (m/s), Tall, Wide (a column's size, times these). With MonsterFire.TestBonfire by day
// against trees: the trunks behind the column waver, a trunk before it does not.
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WinterWalk
{
    internal static class HeatHaze
    {
        public static bool Off;
        public static float Shimmer = 1f, Angle = 0.05f, MostPx = 10f, LeastPx = 1.5f, Far = 140f, Ripples = 2.2f, Rise = 1.3f, Tall = 1f, Wide = 1f;
        public static string State = "no fire";

        const int Most = 8;
        static Il2CppStructArray<Vector4> arrA, arrB;
        static readonly float[] bx = new float[Most], by = new float[Most], bz = new float[Most], br = new float[Most];      // each capsule's ball, for "is it in the picture"
        static int count, builtFrame = -1, missingAt = -1;
        static bool Missing => missingAt == RenderHooks.Loads;      // (its shader is not in the bundle that is loaded)
        static RenderHooks.Hook hook;
        sealed class Eye { public int w, h; public RenderTexture kept; }
        static readonly Dictionary<IntPtr, Eye> eyes = new Dictionary<IntPtr, Eye>();
        static float lastRan;

        static readonly int idA = Shader.PropertyToID("_HtA"), idB = Shader.PropertyToID("_HtB"), idHow = Shader.PropertyToID("_HtHow"), idHow2 = Shader.PropertyToID("_HtHow2"),
            idInvVP = Shader.PropertyToID("_HtInvVP"), idEye = Shader.PropertyToID("_HtEye"), idFwd = Shader.PropertyToID("_HtFwd"), idSize = Shader.PropertyToID("_HtSize"),
            idColor = Shader.PropertyToID("_HtColor"), idKept = Shader.PropertyToID("_HtKept"), idDepth = Shader.PropertyToID("_HtDepth");

        internal static void Make()
        {
            if (hook != null) return;
            // (after the fire's glow in the air, which is at the same moment: what glows is seen through the heat too)
            hook = new RenderHooks.Hook { name = "Winter Walk heat shimmer", when = RenderPassEvent.BeforeRenderingPostProcessing, order = 10, guarded = true, wanted = Wanted, run = Run };
            if (!RenderHooks.Add(hook)) { State = "not made (" + RenderHooks.State + "; " + PassGuard.State + ")"; return; }
            if (RenderHooks.MaterialOf("BwmHeat") == null) { missingAt = RenderHooks.Loads; State = "no BwmHeat in WinterWalk.graphics"; }
        }

        static void Put(float x, float y, float z, float radius, float tx, float ty, float tz, float hot)
        {
            if (count >= Most) return;
            arrA[count] = new Vector4(x, y, z, radius);
            arrB[count] = new Vector4(tx, ty, tz, hot);
            bx[count] = x + tx * 0.5f; by[count] = y + ty * 0.5f; bz[count] = z + tz * 0.5f;
            br[count] = 0.5f * (float)Math.Sqrt(tx * tx + ty * ty + tz * tz) + radius * 2.6f;
            count++;
        }

        static void Build()
        {
            int f = Time.frameCount;
            if (f == builtFrame) return;
            builtFrame = f; count = 0;
            FiresSeen.Gather();
            if (FiresSeen.Count == 0 && !FiresSeen.Jet) { if (eyes.Count > 0 && Time.unscaledTime - lastRan > 20f) Free(); State = "no fire"; return; }
            if (arrA == null) { arrA = new Il2CppStructArray<Vector4>(Most); arrB = new Il2CppStructArray<Vector4>(Most); }
            Vector3 wind = SnowFall.WindNow;
            if (FiresSeen.Jet)
                Put(FiresSeen.JetAX, FiresSeen.JetAY, FiresSeen.JetAZ, 1.3f * Wide, FiresSeen.JetBX - FiresSeen.JetAX, FiresSeen.JetBY - FiresSeen.JetAY, FiresSeen.JetBZ - FiresSeen.JetAZ, -1f);
            for (int i = 0; i < FiresSeen.Count; i++)
            {
                float r = FiresSeen.Radius[i], p = FiresSeen.Power[i];
                if (FiresSeen.Moves[i] && r < 0.8f)
                {
                    // a jetpack's exhaust: blown down from the nozzles
                    Put(FiresSeen.X[i], FiresSeen.Y[i] + 0.2f, FiresSeen.Z[i], (0.25f + r * 0.5f) * Wide, 0f, -1.7f * Tall, 0f, -Math.Min(0.8f, 0.3f + p * 0.3f));
                    continue;
                }
                float tall = (FiresSeen.Moves[i] ? 1.5f + 1.5f * r : 2.5f + 3.5f * r) * Tall;
                // (it leans with the wind, never flat: a blizzard's 14 m/s would lay it along the ground)
                float lx = wind.x * 0.12f * tall, lz = wind.z * 0.12f * tall, lean = (float)Math.Sqrt(lx * lx + lz * lz), most = 0.8f * tall;
                if (lean > most) { lx *= most / lean; lz *= most / lean; }
                Put(FiresSeen.X[i], FiresSeen.Y[i] - 0.3f * r, FiresSeen.Z[i], (0.5f + 0.9f * r) * Wide, lx, tall, lz, Math.Min(1f, 0.3f + p * 0.25f));
            }
            // (always all eight: the first call fixes an array's length for good)
            Shader.SetGlobalVectorArray(idA, arrA); Shader.SetGlobalVectorArray(idB, arrB);
            if ((f & 31) == 0) State = count + " columns of hot air" + (hook != null ? ", drawn " + hook.ran + " times" : "");      // (now and then: not a line put together every frame)
        }

        static bool Wanted(Camera c)
        {
            if (Off || Missing || Shimmer <= 0f || Atmosphere.Level < 1 || (Atmosphere.HeatOn != null && !Atmosphere.HeatOn.Value)) return false;
            Build();
            if (count == 0 || !RenderHooks.PlayerOrFilm(c)) return false;
            Atmosphere.View v = Atmosphere.View.Of(c);
            for (int k = 0; k < count; k++) if (v.Sees(bx[k], by[k], bz[k], br[k], Far)) return true;
            return false;
        }

        static void Free()
        {
            foreach (Eye e in eyes.Values) if (e.kept != null) { e.kept.Release(); UnityEngine.Object.Destroy(e.kept); }
            eyes.Clear();
        }

        static void Run(CommandBuffer cmd, RenderHooks.Frame f)
        {
            Material m = RenderHooks.MaterialOf("BwmHeat");
            if (m == null) { missingAt = RenderHooks.Loads; return; }
            if (count == 0) return;
            Camera cam = f.camera;
            float scale = 1f;
            try { scale = UniversalRenderPipeline.asset.renderScale; } catch (Exception) { }
            int W = Math.Max(8, (int)(cam.pixelWidth * scale)), H = Math.Max(8, (int)(cam.pixelHeight * scale));
            if (!eyes.TryGetValue(cam.Pointer, out Eye e)) { if (eyes.Count > 3) Free(); eyes[cam.Pointer] = e = new Eye(); }
            if (e.w != W || e.h != H || e.kept == null)
            {
                if (e.kept != null) { e.kept.Release(); UnityEngine.Object.Destroy(e.kept); }
                e.w = W; e.h = H;
                e.kept = new RenderTexture(W, H, 0, RenderTextureFormat.ARGBHalf) { name = "Bwm heat kept picture", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                e.kept.Create();
            }
            lastRan = Time.unscaledTime;
            Transform t = cam.transform; Vector3 eye = t.position, fwd = t.forward;
            Matrix4x4 vp = GL.GetGPUProjectionMatrix(cam.projectionMatrix, true) * cam.worldToCameraMatrix;
            float lens = H / (2f * (float)Math.Tan(cam.fieldOfView * 0.5 * Math.PI / 180.0));
            cmd.SetGlobalMatrix(idInvVP, vp.inverse);
            cmd.SetGlobalVector(idEye, new Vector4(eye.x, eye.y, eye.z, 0f)); cmd.SetGlobalVector(idFwd, new Vector4(fwd.x, fwd.y, fwd.z, lens));
            cmd.SetGlobalVector(idSize, new Vector4(W, H, 1f / W, 1f / H));
            cmd.SetGlobalVector(idHow, new Vector4(count, Shimmer * Angle * lens, Far, Ripples));
            cmd.SetGlobalVector(idHow2, new Vector4(MostPx, LeastPx, Time.time % 3600f, Rise));
            cmd.SetGlobalTexture(idColor, f.color); cmd.SetGlobalTexture(idDepth, f.depth);
            var kept = new RenderTargetIdentifier(e.kept);
            cmd.SetRenderTarget(kept); RenderHooks.Draw(cmd, m, 0);
            cmd.SetGlobalTexture(idKept, kept);
            cmd.SetRenderTarget(f.color); RenderHooks.Draw(cmd, m, 1);
        }
    }
}
