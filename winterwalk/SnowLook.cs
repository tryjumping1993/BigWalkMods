// Winter Walk: the snow's look, set live (2026-12-21).
//
// The review of the island's snow (the user: "the snow and fire effects can be made much more striking and believable")
// gave the ground's shader, and the snow all our shaders share, a dozen new parts: glints fired by every light, the sun
// by colour, shade that keeps the relief, a mirror, powder after a snowfall, the drifts' districts, a bevel at the snow's
// edge. A shader change is a pack rebuild and nobody who wrote them could see them, so each part multiplies by a number
// that comes from here: a static below, handed to the shaders four times a second as a global (BwmSnowCommon.hlsl:
// _BwmSnowTune to _BwmSnowTune4, _BwmSnowSky; BwmSunShadow.hlsl: _BwmSunTune). So every strength can be
// compared and tuned in the running game, and only the final numbers need a build:
//     game 'set?path=WinterWalk.SnowLook.Glints&value=0.5'
// 1 is each part as built, 0 is the look without it (the shaders read a global nobody has set as 1: a pack loaded
// before this runs, or without the plugin, looks as built).
//
// It also says what the shaders cannot find out for themselves: how much of a storm there is (the shade's blue is a clear
// sky's: in a blizzard it goes to grey), and whether the game's sky cubemap has mips (the ground mirrors the sky at
// grazing angles from a blurred level of it: without mips every pixel of a bumpy surface would show another sharp texel
// of sky, so the sky's average stands in). Each PC for itself; nothing is sent.
using System;
using UnityEngine;

namespace WinterWalk
{
    public static class SnowLook
    {
        // ---- every snow of ours (BwmSnowCommon.hlsl) ----
        public static float Glints = 1f;          // the flakes' sparkle, under every light
        public static float LampGlints = 1f;      // ...under the lamps, the Christmas lights, the fireworks and torches alone
        public static float GlintDensity = 3.5f;    // how many flakes flash at once (if the nearest ground looks bare of them, raise this rather than Glints)
        public static float GlintSize = 1.6f;       // a glint's size on the screen (1: a point about a pixel across; larger if the game's own smoothing makes them crawl)
        public static float Blue = 1f;            // blue before dark at the terminator and across a shadow's edge (0: one grey curve, as before)
        public static float SkyReach = 1f;        // the relief kept in shade: troughs take less of the sky (0: the flat shade there was)
        public static float StormGrey = 1f;       // how far a full blizzard takes the shade's blue to grey (0: blue in any weather)
        public static bool SoftShadows = true;    // the sun's shadow filtered as the game's own surfaces' is (false: the one plain tap there was)
        // ---- the ground (BwmSnow.shader) ----
        public static float Mirror = 1f;          // the glare towards a low sun, the gleam of crust, wet snow and ice
        public static float SkyMirror = 1f;       // the sky itself at grazing angles
        public static float Rake = 1f;            // the wind's ridges throwing shadows under a low sun (0: troughs darkened by the old rule)
        public static float Powder = 1f;          // new snow's look after a snowfall, and the paths half buried under it
        public static float Edge = 1f;            // the bevel where the snow ends, near the eye
        public static float Macro = 1f;           // the drifts: whalebacks, and districts of crust and deposit (0: level, even)
        public static float TileSlip = 1f;        // the wind map's slow slip, which hides its 12 m tile from the air
        public static float Grit = 1f;            // grit and needles in old snow
        public static float FarWoods = 0f;        // 0..1: the forest floor darkened beyond the sun's shadow map (off: nobody has looked at it yet)
        public static bool OldHandOver;           // the lights' pools on the ground as before: real light plus the baked map's, each with its own fade
        public static bool OldTrackMarch;         // tracks and prints marched by the world's level, as before (on a slope they swam), to compare on a piste
        public static int SkyCube = -1;           // the ground's sky mirror reads the game's sky cubemap: -1 if it has mips, 0 never, 1 always
        public static string State = "not set";

        static int idTune, idTune2, idTune3, idTune4, idSky, idSun;
        static float next, nextMips;
        static int mips = -1;                     // the sky cubemap: -1 not looked at yet, 0 no mips, 1 mips
        static string mipsSaid = "";

        static float On(float v) => v > 1e-4f ? v : 1e-4f;      // (0 would read as "not set": a very small number is "off")

        // every frame, from SnowTrails.LateUpdate; sets the globals four times a second
        public static void Tick()
        {
            float now = Time.unscaledTime;
            if (now < next) return;
            next = now + 0.25f;
            try
            {
                if (idTune == 0)
                {
                    idTune = Shader.PropertyToID("_BwmSnowTune"); idTune2 = Shader.PropertyToID("_BwmSnowTune2"); idTune3 = Shader.PropertyToID("_BwmSnowTune3");
                    idTune4 = Shader.PropertyToID("_BwmSnowTune4"); idSky = Shader.PropertyToID("_BwmSnowSky"); idSun = Shader.PropertyToID("_BwmSunTune");
                }
                if (now >= nextMips) { nextMips = now + (mips < 0 ? 2f : 15f); LookAtSky(); }
                float storm = WeatherDriver.Blizzard * StormGrey;
                storm = storm < 0f ? 0f : storm > 1f ? 1f : storm;
                float cube = SkyCube == 0 ? 0f : SkyCube > 0 ? 1f : mips != 0 ? 1f : 0f;
                float woods = FarWoods < 0f ? 0f : FarWoods > 1f ? 1f : FarWoods;
                Shader.SetGlobalVector(idTune, new Vector4(On(Glints), On(Mirror), On(SkyMirror), On(SkyReach)));
                Shader.SetGlobalVector(idTune2, new Vector4(On(LampGlints), On(Rake), On(Powder), On(Edge)));
                Shader.SetGlobalVector(idTune3, new Vector4(On(Blue), On(Macro), On(TileSlip), On(Grit)));
                Shader.SetGlobalVector(idTune4, new Vector4(On(GlintDensity), On(GlintSize), OldTrackMarch ? 1f : 0f, 0f));
                Shader.SetGlobalVector(idSky, new Vector4(storm, cube, OldHandOver ? 1f : 0f, woods));
                Shader.SetGlobalVector(idSun, new Vector4(SoftShadows ? 0f : -1f, 0f, 0f, 0f));
                State = "glints " + Glints.ToString("0.##") + " (lamps " + LampGlints.ToString("0.##") + "), mirror " + Mirror.ToString("0.##") + ", sky " + SkyMirror.ToString("0.##")
                    + (cube > 0f ? " (the sky's cubemap" + mipsSaid + ")" : " (the sky's average" + mipsSaid + ")") + ", storm grey " + storm.ToString("0.00")
                    + ", soft shadows " + (SoftShadows ? "on" : "off") + (OldHandOver ? ", the lights' old hand-over" : "");
            }
            catch (Exception e) { WalkRuntime.Warn("the snow's live settings were not handed to the shaders", e); }      // (said once in thirty seconds)
        }

        // Whether the game's sky cubemap (Plugin.SkyCube hands it to our shaders) has mips
        static void LookAtSky()
        {
            try
            {
                SkyboxToCubemapCamera sky = SkyboxToCubemapCamera.Instance;
                RenderTexture cube = sky != null ? sky.cubemapTexture : null;
                if (cube == null) return;      // (not made yet: looked at again in two seconds)
                int count = cube.mipmapCount;
                int has = count > 1 ? 1 : 0;
                if (has != mips)
                {
                    mips = has;
                    mipsSaid = ": " + count + (count == 1 ? " level" : " levels");
                    Plugin.L.LogInfo("Winter Walk: the sky's cubemap has " + count + (count == 1 ? " level" : " levels") + (has == 1 ? ": the snow mirrors the sky from it" : ": no mips, so the snow mirrors the sky's average instead"));
                }
            }
            catch (Exception e)
            {
                // (the count could not be read: BWM/Ice and the fog box read the cube at a blurred level and look right, so mips are assumed)
                if (mips != 1) { mips = 1; mipsSaid = ": its levels could not be counted"; Plugin.L.LogInfo("Winter Walk: the sky cubemap's levels could not be counted (" + e.GetType().Name + "); the snow mirrors the sky from it as the ice does"); }
            }
        }
    }
}
