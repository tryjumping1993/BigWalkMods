// Winter Walk: shafts of the low sun in the mist (2026-12-21; the review of every effect: "the sun throws no shafts
// through the firs in the dawn mist that WeatherDriver makes every 15 minutes"). BWM/SunShafts says how they are drawn.
//
// When: on the isle, under the sky, while the game's main light is the sun and it stands low (from just over the horizon
// to about half way up, most at a hand's breadth), where the quality level in use draws sun shadows at all (not on Low or
// Very Low), less in a blizzard and as the lamps come on. How thick: by the hour's mist and the snowfall, a little always.
// At noon, at night, in a storm, underground: the pass is not run. It reads the sun's shadow map, which a pass of ours has
// to declare to the renderer (RenderHooks' Hook.shadows); the cascades' numbers are the renderer's own globals.
// The numbers it started from added half the sun's colour to open sunlit ground at dawn (the review's verifier): so the
// walked air dims with distance, light is added only looking towards the sun, and elsewhere a shaft is the air in shade
// dimming what is behind it a little (at most MostDim: in the thickest dawn mist a wood in shade is a quarter darker
// than the lanes of light through it, and open sunlit ground is not touched at all).
// Config [Graphics] SunShafts, at [Graphics] Atmosphere 2. Each PC for itself.
//
// The sky system (Enviro) has volumetric light of its own, which the game leaves off; whether its shader survived the
// game's build is not known. TestEnviro switches it on in every quality level's override (the game copies those into the
// settings each frame: setting Fog.Settings alone would not stay) and says what it found; if it shows shafts at a fair
// cost it could take this pass's place. A test, not something that ships on.
//
// Tests: get?path=WinterWalk.SunShafts.State ; live: Off, Density (the air's thickness, times this), Strength (the light
// added towards the sun), ShadeDim and MostDim (how fast with the shaded air before a thing it dims, and how far at most), Forward (0..0.9: how much
// the mist throws light on rather than about), Far (m), MistTop (m over the eye), TestWeight (0..1 holds it on at any
// hour; -1 by the sun), TestEnviro.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WinterWalk
{
    internal static class SunShafts
    {
        public static bool Off, TestEnviro;
        public static float Density = 1f, Strength = 0.22f, ShadeDim = 2f, MostDim = 0.3f, Forward = 0.5f, Far = 80f, MistTop = 14f, TestWeight = -1f;
        public static float Weight;      // read: how much of it there is now, 0..1
        public static string State = "off", EnviroSays = "";

        static float beta, reach = 80f, shadowDistance = 150f, nextAsk, nextSay;
        static int missingAt = -1;
        static bool Missing => missingAt == RenderHooks.Loads;      // (its shader is not in the bundle that is loaded)
        static RenderHooks.Hook hook;
        sealed class Eye { public int w, h; public RenderTexture a, b; }
        static readonly Dictionary<IntPtr, Eye> eyes = new Dictionary<IntPtr, Eye>();
        static float lastRan;

        static readonly int idDepth = Shader.PropertyToID("_SsDepth"), idSmall = Shader.PropertyToID("_SsSmall"), idInvVP = Shader.PropertyToID("_SsInvVP"), idEye = Shader.PropertyToID("_SsEye"),
            idQuarter = Shader.PropertyToID("_SsQuarter"), idAir = Shader.PropertyToID("_SsAir"), idLook = Shader.PropertyToID("_SsLook");

        internal static void Make()
        {
            if (hook != null) return;
            hook = new RenderHooks.Hook { name = "Winter Walk sun shafts", when = RenderPassEvent.AfterRenderingTransparents, shadows = true, guarded = true, wanted = Wanted, run = Run };
            if (!RenderHooks.Add(hook)) { State = "not made (" + RenderHooks.State + "; " + PassGuard.State + ")"; return; }
            if (RenderHooks.MaterialOf("BwmSunShafts") == null) { missingAt = RenderHooks.Loads; State = "no BwmSunShafts in WinterWalk.graphics"; }
        }

        static float S(float x, float a, float b) { float t = (x - a) / (b - a); t = t < 0f ? 0f : t > 1f ? 1f : t; return t * t * (3f - 2f * t); }

        // five times a second (Atmosphere)
        internal static void Tick(float isle)
        {
            float now = Time.unscaledTime;
            if (TestEnviro != enviroOn) Enviro3(TestEnviro);
            if (hook == null || !hook.added || Missing) { Weight = 0f; return; }
            if (Off || Atmosphere.Level < 2 || (Atmosphere.ShaftsOn != null && !Atmosphere.ShaftsOn.Value)) { Weight = 0f; State = "off"; Rest(now); return; }
            float shadows = 0f;
            try { shadows = Shader.GetGlobalFloat("_BwmSunShadows"); } catch (Exception) { }
            float w;
            if (TestWeight >= 0f) w = Math.Min(1f, TestWeight) * (shadows > 0.5f ? 1f : 0f);
            else if (!Atmosphere.SunKnown || !Atmosphere.SunIsLight || shadows < 0.5f) w = 0f;
            else
            {
                float up = Atmosphere.SunUp;
                w = isle * (1f - Atmosphere.Indoors) * S(up, 0.02f, 0.12f) * (1f - S(up, 0.5f, 0.8f)) * (1f - 0.85f * WeatherDriver.Blizzard) * (1f - 0.6f * WeatherDriver.Night)
                    * Math.Min(1f, Atmosphere.SunBright / 0.15f);
            }
            beta = Math.Max(0f, Density) * (0.006f + 0.03f * WeatherDriver.Mist + 0.012f * SnowClimate.Snowing);
            if (beta < 1e-4f) w = 0f;
            Weight = w;
            if (w > 0.02f && now >= nextAsk)
            {
                // (no further than the sun's shadows are drawn: beyond them all air would count as lit)
                nextAsk = now + 2f;
                try
                {
                    var urp = (QualitySettings.renderPipeline ?? GraphicsSettings.defaultRenderPipeline)?.TryCast<UniversalRenderPipelineAsset>();
                    if (urp != null) shadowDistance = urp.shadowDistance;
                }
                catch (Exception) { }
            }
            reach = Math.Max(10f, Math.Min(Far, 0.85f * shadowDistance));
            if (w <= 0.02f) Rest(now);
            if (now < nextSay) return;
            nextSay = now + 1f;
            State = w <= 0.02f ? (shadows < 0.5f ? "no sun shadows at this quality level" : "not now (sun " + Atmosphere.SunUp.ToString("0.00") + " up)")
                : "weight " + w.ToString("0.00") + ", the air scatters " + beta.ToString("0.000") + " a metre, walked " + reach.ToString("0") + " m, drawn " + hook.ran + " times";
        }

        // (the small pictures are given back once it has not run for a while)
        static void Rest(float now)
        {
            if (eyes.Count == 0 || now - lastRan < 30f) return;
            foreach (Eye e in eyes.Values) Free(e);
            eyes.Clear();
        }
        static void Free(Eye e)
        {
            foreach (RenderTexture t in new[] { e.a, e.b }) if (t != null) { t.Release(); UnityEngine.Object.Destroy(t); }
            e.a = e.b = null;
        }
        static RenderTexture Small(int w, int h, string name)
        {
            var t = new RenderTexture(w, h, 0, RenderTextureFormat.ARGBHalf) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.Create();
            return t;
        }

        static bool Wanted(Camera c) => Weight > 0.02f && !Missing && RenderHooks.PlayerOrFilm(c);

        static void Run(CommandBuffer cmd, RenderHooks.Frame f)
        {
            if (!f.hasShadows) return;      // (this camera has no sun shadow map this frame: nothing to tell lit air from shaded)
            Material m = RenderHooks.MaterialOf("BwmSunShafts");
            if (m == null) { missingAt = RenderHooks.Loads; return; }
            Camera cam = f.camera;
            float scale = 1f;
            try { scale = UniversalRenderPipeline.asset.renderScale; } catch (Exception) { }
            int W = Math.Max(8, (int)(cam.pixelWidth * scale)), H = Math.Max(8, (int)(cam.pixelHeight * scale)), w = (W + 3) / 4, h = (H + 3) / 4;
            if (!eyes.TryGetValue(cam.Pointer, out Eye e)) { if (eyes.Count > 3) { foreach (Eye x in eyes.Values) Free(x); eyes.Clear(); } eyes[cam.Pointer] = e = new Eye(); }
            if (e.w != w || e.h != h || e.a == null)
            {
                Free(e); e.w = w; e.h = h;
                e.a = Small(w, h, "Bwm shafts walked"); e.b = Small(w, h, "Bwm shafts evened");
            }
            lastRan = Time.unscaledTime;
            Vector3 eye = cam.transform.position;
            Matrix4x4 vp = GL.GetGPUProjectionMatrix(cam.projectionMatrix, true) * cam.worldToCameraMatrix;
            cmd.SetGlobalMatrix(idInvVP, vp.inverse);
            cmd.SetGlobalVector(idEye, new Vector4(eye.x, eye.y, eye.z, 0f));
            cmd.SetGlobalVector(idQuarter, new Vector4(w, h, 1f / w, 1f / h));
            cmd.SetGlobalVector(idAir, new Vector4(beta, reach, eye.y + Math.Max(1f, MistTop), 1f / 12f));
            cmd.SetGlobalVector(idLook, new Vector4(Strength * Weight, Math.Max(0f, Math.Min(0.9f, Forward)), ShadeDim, Math.Max(0f, Math.Min(0.9f, MostDim)) * Weight));
            cmd.SetGlobalTexture(idDepth, f.depth);
            var a = new RenderTargetIdentifier(e.a); var b = new RenderTargetIdentifier(e.b);
            cmd.SetRenderTarget(a); RenderHooks.Draw(cmd, m, 0);
            cmd.SetGlobalTexture(idSmall, a);
            cmd.SetRenderTarget(b); RenderHooks.Draw(cmd, m, 1);
            cmd.SetGlobalTexture(idSmall, b);
            cmd.SetRenderTarget(f.color); RenderHooks.Draw(cmd, m, 2);
        }

        // ---- a test: the sky system's own volumetric light (see the head) ----
        static bool enviroOn, fogWas; static bool[] levelsWas = new bool[0];
        static Enviro.EnviroQuality Level(Enviro.EnviroManager env, int i)
        {
            Enviro.EnviroQualities q = env.Quality.Settings;
            return i == 0 ? q.defaultQuality : q.Qualities[i - 1];
        }
        static void Enviro3(bool on)
        {
            enviroOn = on;
            try
            {
                Enviro.EnviroManager env = Enviro.EnviroManager.instance;
                if (env == null || env.Fog == null) { EnviroSays = "no sky system here"; return; }
                int levels = env.Quality != null && env.Quality.Settings != null ? 1 + (env.Quality.Settings.Qualities != null ? env.Quality.Settings.Qualities.Count : 0) : 0;
                Enviro.EnviroFogSettings fog = env.Fog.Settings;
                if (on)
                {
                    fogWas = fog.volumetrics; levelsWas = new bool[levels];
                    for (int i = 0; i < levels; i++) { Enviro.EnviroQuality l = Level(env, i); levelsWas[i] = l != null && l.fogOverride != null && l.fogOverride.volumetrics; }
                }
                int set = 0;
                for (int i = 0; i < levels && i < levelsWas.Length; i++)
                {
                    Enviro.EnviroQuality l = Level(env, i);
                    if (l == null || l.fogOverride == null) continue;
                    l.fogOverride.volumetrics = on || levelsWas[i]; set++;
                }
                fog.volumetrics = on || fogWas;
                bool sunHas = env.Fog.directionaLight != null;
                if (on && !sunHas && env.Objects != null && env.Objects.directionalLight != null)
                {
                    // (its fog asks each light for a helper of its own; the sun has none if the game never used this)
                    try { env.Objects.directionalLight.gameObject.AddComponent<Enviro.EnviroVolumetricFogLight>(); sunHas = env.Fog.directionaLight != null; } catch (Exception e) { EnviroSays = "the sun's helper: " + e.Message + "; "; }
                }
                EnviroSays = (on ? "on" : "as it was") + " in " + set + " of " + levels + " quality levels (it was " + (fogWas ? "on" : "off") + "); scattering " + fog.scattering.ToString("0.###") + ", extinction " + fog.extinction.ToString("0.###")
                    + ", anistropy " + fog.anistropy.ToString("0.##") + ", range " + fog.maxRange.ToString("0") + ", steps " + fog.steps + "; the sun " + (sunHas ? "has" : "has not") + " its helper; its material " + (env.Fog.volumetricsMat != null ? "is there" : "is not there");
                Plugin.L.LogInfo("Winter Walk: the sky system's own volumetric light: " + EnviroSays);
            }
            catch (Exception e) { EnviroSays = "failed: " + e.GetType().Name + ": " + e.Message; Plugin.L.LogWarning("Winter Walk: the sky system's own volumetric light: " + e); }
        }
    }
}
