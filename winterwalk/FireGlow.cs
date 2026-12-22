// Winter Walk: a fire's glow in the air (2026-12-21; the user: "the snow and fire effects can be made much more striking
// and believable"; the review: "nothing of ours scatters light in the air: lamps and fires have no glow in mist or
// snowfall"). BWM/FireGlow says how it is worked out; this says for which fires and how strong.
//
// The fires are FireLights' (the six lights it keeps on the strongest fires near the camera, each where it stands this
// frame, at its own strength) and the monster's jet: no second list of what burns. Each is drawn as one square in a pass
// of ours after everything in the world and before the bloom. How much the air scatters goes by the weather the isle
// already has: a trace in clear air, more in the hour's mist (never under 0.35 at night), most in a blizzard, some in
// any snowfall; none in the mine, the cavern or a baked room, none off the isle. By day a fire's light is a quarter of
// its night's (FireLights.DayShare), and so is its glow; in clear daylight it comes to nothing and the pass is not run.
// The pass runs only while a glow strong enough to show is in a camera's picture.
//
// The island's lamps are not in it (the review's verifier: with them it would run all night near any lamp; their glow is
// the lights' own work). Config [Graphics] FireGlow, at [Graphics] Atmosphere 2. Each PC for itself.
//
// Tests: get?path=WinterWalk.FireGlow.State ; live: Off, Air (the scattering, times this), Tight (how fast the glow
// tightens round the fire, 1 / m), Heart (m2 added to a fire's own radius squared: its middle is no brighter than this
// allows), Reach (how far it is drawn, times this), Least (a glow weaker than this is left out), TestBeta (holds the air's
// scattering, 1 / m; -1 by the weather: 0.045 is a blizzard's).
using System;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WinterWalk
{
    // The fires as FireLights has them this frame, and the breath's jet: asked for once a frame by whichever pass asks first
    // (after every LateUpdate: the passes ask as a camera begins to draw)
    internal static class FiresSeen
    {
        internal const int Most = 8;
        internal static int Count;
        internal static readonly float[] X = new float[Most], Y = new float[Most], Z = new float[Most], Radius = new float[Most], Power = new float[Most], Range = new float[Most];
        internal static readonly bool[] Moves = new bool[Most];
        internal static bool Jet; internal static float JetAX, JetAY, JetAZ, JetBX, JetBY, JetBZ;
        static int frame = -1;

        internal static void Gather()
        {
            int f = Time.frameCount;
            if (f == frame) return;
            frame = f; Count = 0;
            for (int i = 0; i < FireLights.Lights && Count < Most; i++)
                if (FireLights.Standing(i, out X[Count], out Y[Count], out Z[Count], out Radius[Count], out Power[Count], out Range[Count], out Moves[Count])) Count++;
            Jet = f - MonsterFire.JetFrame <= 1;
            if (!Jet) return;
            Vector3 a = MonsterFire.JetFrom, b = MonsterFire.JetTo;
            JetAX = a.x; JetAY = a.y; JetAZ = a.z; JetBX = b.x; JetBY = b.y; JetBZ = b.z;
        }
    }

    internal static class FireGlow
    {
        public static bool Off;
        public static float Air = 1f, Tight = 0.12f, Heart = 0.5f, Reach = 1f, Least = 0.004f, TestBeta = -1f;
        public static string State = "no fire";

        const int Most = 8;
        static Il2CppStructArray<Vector4> at, to, col;
        static readonly float[] bx = new float[Most], by = new float[Most], bz = new float[Most], br = new float[Most];      // each glow's ball, for "is it in the picture"
        static int count, builtFrame = -1, missingAt = -1; static float beta;
        static bool Missing => missingAt == RenderHooks.Loads;      // (its shader is not in the bundle that is loaded)
        static RenderHooks.Hook hook;
        static readonly int idAt = Shader.PropertyToID("_FgAt"), idTo = Shader.PropertyToID("_FgTo"), idCol = Shader.PropertyToID("_FgCol"), idHow = Shader.PropertyToID("_FgHow"),
            idVP = Shader.PropertyToID("_FgVP"), idInvVP = Shader.PropertyToID("_FgInvVP"), idEye = Shader.PropertyToID("_FgEye"), idFwd = Shader.PropertyToID("_FgFwd"), idDepth = Shader.PropertyToID("_FgDepth");

        internal static void Make()
        {
            if (hook != null) return;
            hook = new RenderHooks.Hook { name = "Winter Walk fire glow", when = RenderPassEvent.BeforeRenderingPostProcessing, order = 0, guarded = true, wanted = Wanted, run = Run };
            if (!RenderHooks.Add(hook)) { State = "not made (" + RenderHooks.State + "; " + PassGuard.State + ")"; return; }
            if (RenderHooks.MaterialOf("BwmFireGlow") == null) { missingAt = RenderHooks.Loads; State = "no BwmFireGlow in WinterWalk.graphics"; }
        }

        // how much of the light passing through a metre of air is scattered, now
        static float Beta()
        {
            if (TestBeta >= 0f) return TestBeta;
            if (Atmosphere.Indoors > 0.5f) return 0f;
            return Air * Atmosphere.Isle * (0.0015f + 0.012f * WeatherDriver.Mist + 0.03f * WeatherDriver.Blizzard + 0.008f * SnowClimate.Snowing);
        }

        static void Build()
        {
            int f = Time.frameCount;
            if (f == builtFrame) return;
            builtFrame = f; count = 0;
            FiresSeen.Gather();
            if (FiresSeen.Count == 0 && !FiresSeen.Jet) { State = "no fire"; return; }
            beta = Beta();
            if (beta <= 0f) { State = "no mist to show it"; return; }
            if (at == null) { at = new Il2CppStructArray<Vector4>(Most); to = new Il2CppStructArray<Vector4>(Most); col = new Il2CppStructArray<Vector4>(Most); }
            float day = FireLights.DayShare + (1f - FireLights.DayShare) * WeatherDriver.Night;
            float r = FireLights.Red, g = FireLights.Green, b = FireLights.Blue, scale = day * FireLights.Power * beta;
            for (int i = 0; i < FiresSeen.Count && count < Most - 1; i++)
            {
                float p = FiresSeen.Power[i] * scale;
                if (p < Least) continue;
                float radius = FiresSeen.Radius[i], reach = Math.Min(32f, 0.6f * FiresSeen.Range[i] + 2f * radius) * Reach;      // (it tightens by Tight: 30 m out it is a fortieth of itself)
                at[count] = new Vector4(FiresSeen.X[i], FiresSeen.Y[i], FiresSeen.Z[i], reach);
                to[count] = Vector4.zero;
                col[count] = new Vector4(r * p, g * p, b * p, radius * radius + Heart);
                bx[count] = FiresSeen.X[i]; by[count] = FiresSeen.Y[i]; bz[count] = FiresSeen.Z[i]; br[count] = reach;
                count++;
            }
            if (FiresSeen.Jet && count < Most)
            {
                // the breath: a line of light from the jaws to where it strikes (the jaws' and the strike's own lights are among the fires above)
                float p = 5f * scale;
                float dx = FiresSeen.JetBX - FiresSeen.JetAX, dy = FiresSeen.JetBY - FiresSeen.JetAY, dz = FiresSeen.JetBZ - FiresSeen.JetAZ, len2 = dx * dx + dy * dy + dz * dz;
                if (p >= Least && len2 > 1f)
                {
                    float reach = 16f * Reach;
                    at[count] = new Vector4(FiresSeen.JetAX, FiresSeen.JetAY, FiresSeen.JetAZ, reach);
                    to[count] = new Vector4(dx, dy, dz, 1f / len2);
                    col[count] = new Vector4(r * p, g * p, b * p, 1.5f + Heart);
                    bx[count] = FiresSeen.JetAX + dx * 0.5f; by[count] = FiresSeen.JetAY + dy * 0.5f; bz[count] = FiresSeen.JetAZ + dz * 0.5f; br[count] = reach + 0.5f * (float)Math.Sqrt(len2);
                    count++;
                }
            }
            if (count == 0) { if ((f & 31) == 0) State = "fires, and air too clear to show their glow (" + beta.ToString("0.0000") + " a metre)"; return; }
            // (always all eight: the first call fixes an array's length for good)
            Shader.SetGlobalVectorArray(idAt, at); Shader.SetGlobalVectorArray(idTo, to); Shader.SetGlobalVectorArray(idCol, col);
            if ((f & 31) == 0) State = count + " glows, the air scatters " + beta.ToString("0.0000") + " a metre" + (hook != null ? ", drawn " + hook.ran + " times" : "");      // (now and then: not a line put together every frame)
        }

        static bool Wanted(Camera c)
        {
            if (Off || Missing || Atmosphere.Level < 2 || (Atmosphere.GlowOn != null && !Atmosphere.GlowOn.Value)) return false;
            Build();
            if (count == 0 || !RenderHooks.PlayerOrFilm(c)) return false;
            Atmosphere.View v = Atmosphere.View.Of(c);
            for (int k = 0; k < count; k++) if (v.Sees(bx[k], by[k], bz[k], br[k], 400f)) return true;
            return false;
        }

        static void Run(CommandBuffer cmd, RenderHooks.Frame f)
        {
            Material m = RenderHooks.MaterialOf("BwmFireGlow");
            if (m == null) { missingAt = RenderHooks.Loads; return; }
            if (count == 0) return;
            Camera cam = f.camera; Transform t = cam.transform; Vector3 e = t.position, w = t.forward;
            Matrix4x4 vp = GL.GetGPUProjectionMatrix(cam.projectionMatrix, true) * cam.worldToCameraMatrix;
            cmd.SetGlobalMatrix(idVP, vp); cmd.SetGlobalMatrix(idInvVP, vp.inverse);
            cmd.SetGlobalVector(idEye, new Vector4(e.x, e.y, e.z, 0f)); cmd.SetGlobalVector(idFwd, new Vector4(w.x, w.y, w.z, 0f));
            cmd.SetGlobalVector(idHow, new Vector4(count, Tight, 0f, beta));
            cmd.SetGlobalTexture(idDepth, f.depth);
            cmd.SetRenderTarget(f.color);
            cmd.DrawProcedural(Matrix4x4.identity, m, 0, MeshTopology.Triangles, 6, count);      // (a square a glow: each looks itself up by its instance's number)
        }
    }
}
