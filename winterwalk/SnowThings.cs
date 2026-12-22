// Winter Walk: the snow on things, set live (2026-12-21).
//
// The second part of the review of the island's snow (the user: "the snow and fire effects can be made much more
// striking and believable") was the snow that lies ON things: roofs, posts and props (BWM/Snowy), the game's rocks
// (BWM/SnowOverlay), the firs (BWM/Fir), the players (BWM/SnowCoat), and the icicles. Each new part of its look multiplies
// by a number from here, handed to the shaders four times a second as a global (BwmSnowCommon.hlsl: _BwmThingTune to
// _BwmThingTune3; BwmSnowCoat.shader: _BwmCoatTune; BwmSnowy.shader: _BwmRoofSnow), as SnowLook.cs does for the ground. Nobody who wrote them could see
// them, and a shader change is a pack rebuild: so
//     game 'set?path=WinterWalk.SnowThings.Lining&value=0'
// compares and tunes each in the running game. 1 is each part as built, 0 the look without it (the shaders read a
// global nobody has set as 1: a pack loaded before this runs looks as built).
//
// Two more things happen here, each PC for itself, nothing sent:
//  - The far lights on the firs. The ground shows the lamps and Christmas lights beyond the real lights' reach from
//    a map the island's build bakes; the trees showed nothing, so at night the strings down the mountain lit the snow
//    between black trunks. The map is on the ground's material: it is lent to BWM/Fir as a global (_BwmFarGlowMap,
//    its box, and the two strengths times how far it is night), once a walk, from one of the island's ground tiles.
//  - FirDepthOnce, a switch for measuring (off as built): the firs' lit pass stops writing depth, which our own
//    GBuffer pass has already written, so the card may throw hidden pixels away before shading them. If the grove's
//    frame rate moves with it, it can become the rule; it sets two numbers on every BWM/Fir material.
using System;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace WinterWalk
{
    public static class SnowThings
    {
        // ---- every snow that lies on a thing (BwmSnowCommon.hlsl: BwmSnowOnWith) ----
        public static float Lining = 1f;          // thin snow lined with light seen against the sun (a bough's load, a cap's edge, the snow on a player)
        public static float Through = 1f;         // thin snow lit through from behind
        public static float Mirror = 1f;          // the sun's mirror on things' snow (it had a faint sheen; the ground's own strength, SnowLook.Mirror, multiplies it too)
        // ---- roofs, posts, props (BWM/Snowy) ----
        public static float Rim = 1f;             // the snow's rounded edge where its line crosses a surface, and its shadow on what it lies on (0: the painted edge there was)
        public static float SouthFirst = 1f;      // in a thaw, faces turned south lose their snow first (0: every face alike, as before)
        public static float Wet = 1f;             // what has just lost its snow is wet: darker, with a gleam
        public static float StoneRelief = 1f;     // dressed stone's joints as grooves
        public static float Icicles = 1f;         // icicles as ice (0: lit as painted wood, as before)
        public static float RoofSnow = 1f;        // the blankets of snow on the cabins' roofs, with their lips at the eaves: 1 as built, up to 2 deeper (0: none, the painted roofs there were)
        // ---- the game's rocks (BWM/SnowOverlay) ----
        public static float RockCrust = 1f;       // the caps' thickness near the eye: 1 is 5 cm (0: the flat decal there was)
        // ---- firs and birches (BWM/Fir) ----
        public static float NeedleLight = 1f;     // the light through the needles at the crown's fringe, against the sun
        public static float Skirt = 1f;           // the skirt of snow at the foot of a trunk
        public static float FarGlow = 1f;         // the far lamps' and Christmas lights' pools on the trees at night
        public static bool FirDepthOnce;          // for measuring: the firs' lit pass leaves depth to the GBuffer pass (see above)
        // ---- the players (BWM/SnowCoat) ----
        public static float CoatHeap = 1f;        // the heap on a player who has stood through a storm: 1 is 2.4 times the part's thickness (0: none)
        public static float CoatContact = 1f;     // each clump a touch darker where it thins into the wool
        public static string State = "not set";

        static int idTune, idTune2, idTune3, idCoat, idRoof, idMap, idBox, idGain;
        static float next, nextLend, nextDepth;
        static Material ground;                   // the island's ground material, whose map of the lights' pools is lent
        static int lentFor = -1, depthFor = -1;
        static float lampR, lampG, lampB, strings;
        static bool depthOnce;
        static string said = "the lights' map not lent yet";

        static float On(float v) => v > 1e-4f ? v : 1e-4f;      // (0 would read as "not set": a very small number is "off")
        // (a material's colour is kept as it was typed; the game's shaders get it as a linear value. A global vector is
        // handed over as it is, so the conversion is done here, in plain numbers)
        static float Linear(float c) => c <= 0.04045f ? c / 12.92f : (float)Math.Pow((c + 0.055) / 1.055, 2.4);

        // every frame, from TreeSnow.LateUpdate; sets the globals four times a second
        public static void Tick()
        {
            float now = Time.unscaledTime;
            if (now < next) return;
            next = now + 0.25f;
            try
            {
                if (idTune == 0)
                {
                    idTune = Shader.PropertyToID("_BwmThingTune"); idTune2 = Shader.PropertyToID("_BwmThingTune2"); idTune3 = Shader.PropertyToID("_BwmThingTune3");
                    idCoat = Shader.PropertyToID("_BwmCoatTune"); idMap = Shader.PropertyToID("_BwmFarGlowMap"); idBox = Shader.PropertyToID("_BwmFarGlowBox");
                    idGain = Shader.PropertyToID("_BwmFarGlowGain"); idRoof = Shader.PropertyToID("_BwmRoofSnow");
                }
                Shader.SetGlobalVector(idTune, new Vector4(On(Lining), On(Through), On(Rim), On(RockCrust)));
                Shader.SetGlobalVector(idTune2, new Vector4(On(Icicles), On(NeedleLight), On(StoneRelief), On(Wet)));
                Shader.SetGlobalVector(idTune3, new Vector4(On(Skirt), On(SouthFirst), On(CoatContact), On(Mirror)));
                Shader.SetGlobalVector(idCoat, new Vector4(On(CoatHeap), 0f, 0f, 0f));
                Shader.SetGlobalVector(idRoof, new Vector4(On(RoofSnow), 0f, 0f, 0f));

                // the lights' map, from the island's ground: once a walk (and again if its pack is loaded anew)
                int walk = WalkRuntime.Generation;
                if (lentFor != walk && now >= nextLend && WalkRuntime.CanDiscover && Setup.Turn())      // (until the island's pack is found; again when packs are loaded anew)
                {
                    nextLend = now + 3f;
                    Lend(walk);
                }
                float night = ground != null ? WeatherDriver.Night * FarGlow : 0f;
                night = night < 0f ? 0f : night > 4f ? 4f : night;
                Shader.SetGlobalVector(idGain, new Vector4(lampR * night, lampG * night, lampB * night, strings * night));

                if ((FirDepthOnce != depthOnce || (FirDepthOnce && depthFor != walk)) && now >= nextDepth && Setup.Turn())
                {
                    nextDepth = now + 3f;
                    DepthOnce(walk);
                }
                State = "lining " + Lining.ToString("0.##") + ", through " + Through.ToString("0.##") + ", rim " + Rim.ToString("0.##") + ", rock crust " + RockCrust.ToString("0.##")
                    + ", roof snow " + RoofSnow.ToString("0.##") + ", icicles " + Icicles.ToString("0.##") + ", needles " + NeedleLight.ToString("0.##") + ", coat heap " + CoatHeap.ToString("0.##")
                    + "; " + said + (ground != null ? " (night " + night.ToString("0.00") + ")" : "") + (depthOnce ? "; the firs' lit pass writes no depth" : "");
            }
            catch (Exception e) { WalkRuntime.Warn("the snow on things' live settings were not handed to the shaders", e); }      // (said once in thirty seconds)
        }

        // The island's ground material has the baked map of the lights' pools (WinterIslePuzzle's Garlands: _GlowMap, its
        // box, and the strengths the ground shows it at). Found on one of the ground's tiles ("Island i-j", children of the
        // island's root, as "Snow Effects" is), not by a search of every material in the game.
        static void Lend(int walk)
        {
            Transform effects = WalkRuntime.PackChild("Snow Effects");
            Transform isle = effects != null ? effects.parent : null;
            if (isle == null) return;      // (the island's pack is not here yet: looked for again in three seconds)
            int count = isle.childCount;
            for (int i = 0; i < count; i++)
            {
                Transform t = isle.GetChild(i);
                if (t == null) continue;
                string name = t.name;
                if (name == null || !name.StartsWith("Island ", StringComparison.Ordinal)) continue;
                MeshRenderer r = t.GetComponent<MeshRenderer>();
                Material m = r != null ? r.sharedMaterial : null;
                if (m == null || !m.HasProperty("_GlowBox") || !m.HasProperty("_GlowMap")) continue;
                Color box = m.GetColor("_GlowBox");      // (a vector: x0, z0, 1 / width, 1 / depth; read as the four numbers it is)
                Texture map = m.GetTexture("_GlowMap");
                lentFor = walk;
                if (map == null || box.b <= 0f)
                {
                    ground = null;
                    said = "the island's ground has no map of the lights (the trees take no far lights)";
                    Shader.SetGlobalVector(idBox, new Vector4(0f, 0f, 0f, 0f));
                    return;
                }
                Color lamp = m.HasProperty("_LampGlow") ? m.GetColor("_LampGlow") : new Color(0.3f, 0.24f, 0.165f, 1f);
                lampR = Linear(lamp.r); lampG = Linear(lamp.g); lampB = Linear(lamp.b);
                strings = m.HasProperty("_GlowStrength") ? m.GetFloat("_GlowStrength") : 0.5f;
                Shader.SetGlobalTexture(idMap, map);
                Shader.SetGlobalVector(idBox, new Vector4(box.r, box.g, box.b, box.a));
                ground = m;
                said = "the lights' map lent to the firs";
                Plugin.L.LogInfo("Winter Walk: lent the island's map of its lights' pools to the firs (the far lamps and Christmas lights on the trees at night)");
                return;
            }
        }

        // FirDepthOnce: every BWM/Fir material's lit pass writes depth or leaves it to the GBuffer pass. (A search of
        // every material in the game, as the Dresser's lending is: only when the switch is used.)
        static void DepthOnce(int walk)
        {
            bool on = FirDepthOnce;
            int set = 0;
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<Material>()))
            {
                Material m = o != null ? o.TryCast<Material>() : null;
                if (m == null || m.shader == null || m.shader.name != "BWM/Fir" || !m.HasProperty("_LitZWrite")) continue;
                m.SetFloat("_LitZWrite", on ? 0f : 1f);
                m.SetFloat("_LitOffset", on ? -1f : 0f);
                set++;
            }
            depthOnce = on; depthFor = walk;
            Plugin.L.LogInfo("Winter Walk: the firs' lit pass " + (on ? "leaves depth to the GBuffer pass" : "writes depth again") + " (" + set + " materials)");
        }
    }
}
