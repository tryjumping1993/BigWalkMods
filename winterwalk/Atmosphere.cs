// Winter Walk: the air and the lens (2026-12-21; the user: "Perform a final review of all the graphical effects and
// shaders implemented for this mod and make improve them as much as you think they can be within Unity (the
// ray-tracing/global illumination didn't make much of a difference)").
//
// The review found why the bounced light showed so little: the isle's light already has its bounce painted in (a bright
// sky, soft shadows, a constant fill), nine pixels in ten are snow, which receives nothing, and nothing on the isle has a
// colour to bleed. What was missing was elsewhere: light in the AIR, air that BENDS light, and an hour of the day in the
// picture's colours. This file is what those four things share; each is a file of its own:
//
//   HeatHaze.cs    the air over every fire, and along the monster's breath, shimmers (BWM/Heat)
//   FireGlow.cs    a fire's light in the mist and the falling snow: a soft glow round it (BWM/FireGlow)
//   SunShafts.cs   the low sun's light between the firs in the dawn and dusk mist (BWM/SunShafts)
//   IsleGrade.cs   the picture's colours by the hour, and blue rather than grey where snow is shaded by what stands in it
//                  (no pass: a Volume of our own in the game's colour pipeline)
//   Frost.cs       ice growing in from the screen's corners in a blizzard (BWM/Frost). OFF until the user has seen it.
//
// On for everybody, unlike the bounced light and the extra frames, so each is made safe to be: a config switch of its own
// ([Graphics] HeatShimmer, FireGlow, SunShafts, HourGrade, Frost) under one for all ([Graphics] Atmosphere: 0 none,
// 1 standard: the shimmer, the grade, the frost; 2 full: the glow and the shafts too); a pass runs only while there is
// something on the screen for it (no fire in view: no shimmer pass at all); none reads the GBuffer (the one thing in
// RenderHooks that goes by a raw pointer); the first fault of one switches it off with one line in the log; and
// PassGuard (RenderHooks.cs) keeps one that took the game down from doing it at every start. The passes also follow the
// game's quality level and the mod's "Snow effects" row (Low: standard at most; Off: none); the grade, which costs
// nothing, follows only its own switches. Each PC for itself: nothing is sent.
//
// The hooks are made and the shaders loaded during a walk's start, behind its black screen (Setup.Turn): the first one
// patches the renderer and opens WinterWalk.graphics, which would otherwise happen in the frame of the first fire.
//
// Tests: get?path=WinterWalk.Atmosphere.State ; set ...Atmosphere.Force = 0 / 1 / 2 (-1: by the config) ; each file's
// own switches and numbers, all live.
using System;
using BepInEx.Configuration;
using UnityEngine;

namespace WinterWalk
{
    public class Atmosphere : MonoBehaviour
    {
        public Atmosphere(IntPtr ptr) : base(ptr) { }

        internal static ConfigEntry<int> LevelEntry;
        internal static ConfigEntry<bool> HeatOn, GlowOn, ShaftsOn, GradeOn, FrostOn;
        public static int Force = -1;        // live: 0, 1 or 2 holds the level whatever the config and the quality say; -1 lets go
        public static int Level;             // what the passes go by now: 0 none, 1 standard, 2 full
        public static int Asked;             // the config's own word (the grade goes by this: it costs nothing)
        public static string State = "not started";

        // what every one of them wants to know, worked out five times a second
        internal static float Isle;          // 0 on the mainland .. 1 on the Winter Isle (as the sky's blend)
        internal static float Indoors;       // 0 under the sky .. 1 in the mine, the cavern, a baked room; eased
        internal static float Roofed;        // the same, and under any roof of ours; eased
        internal static float SunUp = 0.5f;  // the sine of the sun's height (under 0: below the horizon)
        internal static float SunBright;     // how strongly the game's main light shines now (0 at night)
        internal static bool SunIsLight;     // the main light is the sun (false: the moon has it)
        internal static bool SunKnown;
        public static string SunSays = "";   // how the sun's height was found (for a first look in the game)

        internal static void Bind(ConfigFile config)
        {
            LevelEntry = config.Bind("Graphics", "Atmosphere", 2, "Air and lens effects on the Winter Isle, on this PC only: 0 none; 1 standard (heat shimmer over fires, the picture's colours by the hour); 2 full (also a fire's glow in mist and falling snow, and shafts of low sun between the trees). The game's Low and Very Low quality, and \"Snow effects: Low\" in Settings, Christmas Walk, hold the passes to standard; \"Snow effects: Off\" switches them off. Each also has a switch of its own below.");
            HeatOn = config.Bind("Graphics", "HeatShimmer", true, "The air over fires and along the monster's breath shimmers. Drawn only while a fire is in view.");
            GlowOn = config.Bind("Graphics", "FireGlow", true, "A fire's light glows in mist, falling snow and blizzards. Drawn only while a fire is in view and the air is thick enough to show it.");
            ShaftsOn = config.Bind("Graphics", "SunShafts", false, "(Off as built, 2026-12-21: looked at, it laid a pale veil over every low-sun view for half of each day.) Shafts of light between the trees while the sun is low and there is mist (dawn and dusk). Needs the game's sun shadows (Medium quality and above).");
            GradeOn = config.Bind("Graphics", "HourGrade", true, "The picture's colours follow the hour on the Winter Isle (warmer light and bluer shade at a low sun, a cold dusk, a greyer blizzard), and shade where things stand in the snow is blue rather than grey. Costs nothing.");
            FrostOn = config.Bind("Graphics", "Frost", false, "Ice grows in from the corners of the screen while you are out in a blizzard, and thaws under a roof or by a fire. Off unless switched on here.");
        }

        static bool made;
        static float next, nextSunLook, nextQuality, nextSay;
        static int quality = 4;
        static Light sunLight; static Transform sunBody, anchor;
        static IntPtr skyAt;

        static float Smooth(float t) { t = t < 0f ? 0f : t > 1f ? 1f : t; return t * t * (3f - 2f * t); }

        // the hooks and their shaders, once a game start, during a walk's set-up
        static void Make()
        {
            made = true;
            try
            {
                HeatHaze.Make(); FireGlow.Make(); SunShafts.Make(); Frost.Make(); IsleGrade.Prepare();
                Plugin.L.LogInfo("Winter Walk: air and lens passes ready (" + RenderHooks.State + "; guard: " + PassGuard.State + ")");
            }
            catch (Exception e) { Plugin.L.LogWarning("Winter Walk: air and lens passes: " + e); }
        }

        void Update()
        {
            using var diag = Diag.Time("atmosphere");
            try
            {
                float now = Time.unscaledTime;
                Frost.Ease(Time.unscaledDeltaTime);
                if (!made && Level > 0 && WalkRuntime.CanDiscover && Setup.Turn()) Make();
                if (now < next) return;
                next = now + 0.2f;
                Tick(now);
            }
            catch (Exception e) { WalkRuntime.Warn("atmosphere", e); }
        }

        static void Tick(float now)
        {
            PassGuard.Tick();
            // the level: the config's, held down by the quality in use and the mod's own "Snow effects" row
            int asked = LevelEntry != null ? Math.Max(0, Math.Min(2, LevelEntry.Value)) : 2;
            Asked = Force >= 0 ? Math.Min(Force, 2) : asked;
            int level = Asked;
            if (Force < 0)
            {
                if (now >= nextQuality) { nextQuality = now + 2f; try { quality = QualitySettings.GetQualityLevel(); } catch (Exception) { } }
                int effects = Plugin.EffectsQuality != null ? Plugin.EffectsQuality.Value : 2;
                if (effects <= 0) level = 0;
                else if (effects == 1 || quality <= 1) level = Math.Min(level, 1);
            }
            Level = level;

            bool walk = WalkRuntime.Stage != WalkRuntime.Phase.Outside;
            Camera cam = walk ? Camera.main : null;
            if (cam == null)
            {
                Isle = 0f; Indoors = 0f; Roofed = 0f;
                IsleGrade.Tick(0f, SunUp, 0f, 0f, 1f);
                SunShafts.Tick(0f); Frost.Tick(0f, 0f);
                State = "not in a walk";
                return;
            }
            Vector3 p = cam.transform.position;
            // (the isle's box and the fade outside it, as SkyDriver blends the sky)
            float dx = Math.Max(0f, Math.Max(Dresser.X0 - p.x, p.x - Dresser.X1)), dz = Math.Max(0f, Math.Max(Dresser.Z0 - p.z, p.z - Dresser.Z1));
            Isle = Plugin.Enabled != null && !Plugin.Enabled.Value ? 0f : 1f - Smooth((float)Math.Sqrt(dx * dx + dz * dz) / 170f);

            float inside = Math.Max(Math.Max(CrystalDriver.Cave, PropHunt.Indoor), MineDriver.Underground ? 1f : 0f);
            float roofed = Math.Max(inside, MineDriver.Sheltered ? 1f : 0f);
            Indoors += Math.Max(-0.17f, Math.Min(0.17f, inside - Indoors));      // (over about a second: a doorway is not a switch)
            Roofed += Math.Max(-0.17f, Math.Min(0.17f, roofed - Roofed));

            Sun(now);
            IsleGrade.Tick(Isle, SunUp, WeatherDriver.Night, WeatherDriver.Blizzard, Roofed);
            SunShafts.Tick(Isle);
            Frost.Tick(Isle, roofed);
            if (now < nextSay) return;
            nextSay = now + 1f;
            State = "level " + Level + (Force >= 0 ? " (held)" : Level != asked ? " (the config says " + asked + ")" : "") + ", isle " + Isle.ToString("0.00") + ", indoors " + Indoors.ToString("0.00")
                + ", sun " + (SunKnown ? SunUp.ToString("0.00") + " up, " + SunBright.ToString("0.00") + " bright" + (SunIsLight ? "" : " (the moon has the light)") : "not found")
                + "; heat " + HeatHaze.State + "; glow " + FireGlow.State + "; shafts " + SunShafts.State + "; grade " + IsleGrade.State + "; frost " + Frost.State + "; guard " + PassGuard.State;
        }

        // The sun: where it stands (also under the horizon, which the hour's grade needs), and how brightly the game's main
        // light shines. The sky system keeps a body for the sun, a body for the moon and ONE directional light that it hands
        // from the one to the other; the shafts' shader reads that light (_MainLightPosition), so by day the two are the
        // same thing. The body's height is taken from where it stands about the sky's anchor, or, if it is only turned and
        // not moved, from the way it faces (as a light's: the way its light travels).
        static void Sun(float now)
        {
            try
            {
                Enviro.EnviroManager env = Enviro.EnviroManager.instance;
                if (env == null || env.Objects == null) { SunKnown = false; return; }
                if (env.Pointer != skyAt || now >= nextSunLook || sunLight == null)
                {
                    skyAt = env.Pointer; nextSunLook = now + 5f;
                    Enviro.GeneralObjects o = env.Objects;
                    sunLight = o.directionalLight;
                    sunBody = o.sun != null ? o.sun.transform : null;
                    anchor = o.worldAnchor != null ? o.worldAnchor.transform : env.transform;
                }
                bool night = env.isNight;
                float lightUp = 0f; SunBright = 0f;
                if (sunLight != null)
                {
                    lightUp = -sunLight.transform.forward.y;
                    SunBright = sunLight.enabled && sunLight.gameObject.activeInHierarchy ? sunLight.intensity : 0f;
                }
                float up; string how;
                if (sunBody != null)
                {
                    Vector3 d = sunBody.position - (anchor != null ? anchor.position : Vector3.zero);
                    float far = d.magnitude;
                    if (far > 1f) { up = d.y / far; how = "by where the sun's body stands"; }
                    else { up = -sunBody.forward.y; how = "by the way the sun's body faces"; }
                    // (by day the light is the sun's: if the two disagree, the light is what the picture shows)
                    if (!night && sunLight != null && Math.Abs(up - lightUp) > 0.2f) { up = lightUp; how = "by the main light (the sun's body says otherwise)"; }
                }
                else if (sunLight != null) { up = night ? -0.3f : lightUp; how = "by the main light alone"; }
                else { SunKnown = false; return; }
                SunUp = up; SunIsLight = !night; SunKnown = true;
                if (how != SunSays) { SunSays = how; Plugin.L.LogInfo("Winter Walk: the sun's height is read " + how + " (" + up.ToString("0.00") + " at " + WeatherDriver.Hour.ToString("0.0") + " h)"); }
            }
            catch (Exception e) { SunKnown = false; WalkRuntime.Warn("the sun's height", e); }
        }

        // whether a ball (its middle, its radius) can be in a camera's picture: the test each pass makes before it asks for a
        // frame ("no fire in view: no shimmer pass"). The cone about the camera's way that holds its whole picture.
        internal struct View
        {
            public float x, y, z, fx, fy, fz, cos, sin;
            internal static View Of(Camera c)
            {
                Transform t = c.transform; Vector3 p = t.position, f = t.forward;
                double half = c.fieldOfView * 0.5 * Math.PI / 180.0, tan = Math.Tan(half), aspect = c.aspect;
                double corner = Math.Atan(tan * Math.Sqrt(1.0 + aspect * aspect));
                return new View { x = p.x, y = p.y, z = p.z, fx = f.x, fy = f.y, fz = f.z, cos = (float)Math.Cos(corner), sin = (float)Math.Sin(corner) };
            }
            internal bool Sees(float px, float py, float pz, float radius, float within)
            {
                float dx = px - x, dy = py - y, dz = pz - z, d2 = dx * dx + dy * dy + dz * dz;
                if (d2 > (within + radius) * (within + radius)) return false;
                if (d2 < radius * radius) return true;
                // (how far outside the cone the middle is, against the radius)
                float along = dx * fx + dy * fy + dz * fz, across = (float)Math.Sqrt(Math.Max(0f, d2 - along * along));
                return across * cos - along * sin < radius;
            }
        }
    }
}
