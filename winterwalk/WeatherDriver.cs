// Winter Walk: the Winter Isle's weather.
//
// The island is cloudy, and its weather turns with the time of day: freezing mist at dawn, a clearer, brighter spell
// about midday, snow thickening towards evening, a heavy still night. On top of that come blizzards, as a Poisson
// process: on average one every hour and a half of play (config BlizzardMeanMinutes), each lasting six to eleven minutes,
// setting in over a minute and blowing itself out over two. In a blizzard the fog closes in, the light dims, and a
// second, driving snowfall from the island's pack ("Blizzard Snowfall") is switched on.
//
// Nothing is sent between players: the blizzards are worked out from the network clock (Mirror's NetworkTime, the
// same on every player's game), minute by minute from a hash of the minute's number, so everyone is in the same
// storm. SkyDriver reads Mist, Cloud, Gloom and Blizzard from here and blends them in with the island's sky.
//
// 2026-12-21: also the wind, one for everything that is blown (Blow: the flakes, the powder, the lumps off the firs, the
// spindrift, the smoke), and the hour's weather on the falling snow (Fall, Kind, Calm: the evening's heavy still fall, the
// midday's thin crystals, showers). Both are at the end of this file, "the air".
using System;
using UnityEngine;

namespace WinterWalk
{
    public class WeatherDriver : MonoBehaviour
    {
        public WeatherDriver(IntPtr ptr) : base(ptr) { }

        public static float Hour = 12f;      // the sky's hour
        public static float Night;           // 0 day .. 1 night: how far the island's lights are lit
        public static float ForceNight = -1f;      // for tests: 0..1 holds the lights there, -1 lets go
        public static float Blizzard;        // 0 none .. 1 full
        public static float Mist;            // 0..1: how much the fog is thickened by the hour
        public static float Cloud;           // 0..1: extra cloud by the hour
        public static float Gloom;           // 0..1: how much the sun is dimmed
        public static float ForceBlizzard = -1f;      // for testing: 0..1 holds the blizzard at that strength (set?path=WinterWalk.WeatherDriver.ForceBlizzard&value=1)
        public static string State = "not loaded";

        const float Slot = 60f;              // seconds: a blizzard may begin at the start of any minute
        GameObject snowfall, blizzardSnow;
        float nextLook;

        static float Hash(long n, int salt)
        {
            unchecked
            {
                ulong x = (ulong)n * 0x9E3779B97F4A7C15UL + (ulong)salt * 0xBF58476D1CE4E5B9UL;
                x ^= x >> 31; x *= 0x94D049BB133111EBUL; x ^= x >> 29; x *= 0xBF58476D1CE4E5B9UL; x ^= x >> 32;
                return (x & 0xFFFFFF) / (float)0x1000000;
            }
        }
        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        // How hard it is blowing at 'time' seconds on the shared clock
        public static float BlizzardAt(double time)
        {
            float mean = Mathf.Max(1f, Plugin.BlizzardMean.Value) * 60f;
            float chance = Mathf.Clamp01(Slot / mean);      // each minute's chance of a blizzard beginning: Poisson arrivals, to the minute
            long now = (long)Math.Floor(time / Slot);
            float strength = 0f;
            int salt = Session.Mix(11);      // (the walk's seed: each walk its own storms; a storm blowing when the last walk ended does not carry over)
            for (long slot = now - 12; slot <= now; slot++)      // none lasts longer than eleven minutes
            {
                if (slot < 1 || Hash(slot, 1 + salt) >= chance) continue;
                float began = slot * Slot, lasts = Mathf.Lerp(360f, 660f, Hash(slot, 2 + salt));
                float into = (float)(time - began);
                if (into < 0f || into > lasts) continue;
                strength = Mathf.Max(strength, Smooth(into / 60f) * Smooth((lasts - into) / 120f));
            }
            return strength;
        }

        float nextWeather;

        void Update()
        {
            using var diag = Diag.Time("weather");
            try
            {
                Air();      // (every frame: the hour's weather on the falling snow eased, and the wind when nothing else asks for it)
                if (Time.unscaledTime < nextWeather) return;      // five times a second: the weather turns slowly
                nextWeather = Time.unscaledTime + 0.2f;
                Enviro.EnviroManager env = Enviro.EnviroManager.instance;
                if (env == null || env.Time == null) { State = "no sky"; return; }
                float hour = env.Time.Settings.timeOfDay; Hour = hour;
                // by the hour: mist thickest about six in the morning and again at dusk, least at one in the afternoon
                float dawn = Mathf.Exp(-Mathf.Pow(Mathf.DeltaAngle(hour * 15f, 6.5f * 15f) / 30f, 2f));
                float dusk = Mathf.Exp(-Mathf.Pow(Mathf.DeltaAngle(hour * 15f, 18.5f * 15f) / 34f, 2f));
                float night = Smooth((Mathf.Abs(Mathf.DeltaAngle(hour * 15f, 180f)) - 95f) / 40f);      // 1 in the small hours
                Mist = Mathf.Clamp01(dawn * 0.9f + dusk * 0.5f + night * 0.35f);
                Cloud = Mathf.Clamp01(0.35f + dusk * 0.5f + night * 0.4f + dawn * 0.3f);

                double clock = 0;
                try { clock = Mirror.NetworkTime.time; } catch (Exception) { clock = Time.unscaledTimeAsDouble; }
                clock += SnowClimate.WeatherOffset;      // (the host's save puts a storm back where it was: SnowTrails.Sync)
                Blizzard = ForceBlizzard >= 0f ? Mathf.Clamp01(ForceBlizzard) : BlizzardAt(clock);
                Gloom = Mathf.Clamp01(Blizzard * 0.75f + Mist * 0.15f);
                Shader.SetGlobalFloat("_BwmBlizzard", Blizzard);
                // how far the island's lights are lit: up through dusk (17 to 19 h), down through dawn (5.5 to 7.5 h), and
                // half lit in a blizzard's gloom. The light strings, the fog's glow and the lights' pools on the snow read it.
                float lit = ForceNight >= 0f ? Mathf.Clamp01(ForceNight) : Mathf.Max(Mathf.Max(Smooth((hour - 17f) / 2f), 1f - Smooth((hour - 5.5f) / 2f)), Blizzard * 0.5f);
                Night = lit;
                Shader.SetGlobalFloat("_BwmNight", lit);

                // the driving snow: on the island only (it follows the camera as the snowfall does), not underground
                if (Time.unscaledTime >= nextLook && (snowfall == null || blizzardSnow == null))
                {
                    nextLook = Time.unscaledTime + 3f;
                    Transform s = WalkRuntime.PackChild("Snowfall"), b = WalkRuntime.PackChild("Blizzard Snowfall");      // (on or off: SnowFall switches them off)
                    snowfall = s != null ? s.gameObject : null;
                    blizzardSnow = b != null ? b.gameObject : null;
                }
                if (blizzardSnow != null)
                {
                    bool on = Blizzard > 0.12f && !MineDriver.Sheltered && !SnowFall.Running;      // (the same shelter as the ordinary snowfall: rooms, roofs and tunnels too; none while the simulated snow runs)
                    if (blizzardSnow.activeSelf != on) blizzardSnow.SetActive(on);
                }
                State = (Blizzard > 0.01f ? "blizzard " + Blizzard.ToString("0.00") : "no blizzard") + ", mist " + Mist.ToString("0.00") + ", cloud " + Cloud.ToString("0.00") + " at " + hour.ToString("0.0") + " h";
            }
            catch (Exception e)
            {
                if (State.StartsWith("stopped")) return;
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                Plugin.L.LogWarning("Winter Walk: weather stopped: " + e.GetType().Name + ": " + e.Message);
            }
        }

        // ---- the air (2026-12-21; the review of the snow in the air) ----
        //
        // One wind for everything that is blown. Until now the flakes had theirs (SnowFall: towards (0.94, -0.33), 1.2 to 24
        // m/s, which only moved while the simulated snow ran), the powder another ((5, -5) times the blizzard), the lumps off
        // the firs a third and the spindrift a fourth; the climate map's lee slopes and the drifts were built for (1, -1). In a
        // storm the spindrift streamed 25 degrees across the flakes' streaks at a third of their speed. Now the wind is worked
        // out here: down the prevailing (1, -1), veering 17 degrees either way, Wind m/s in calm air (less in the evening's
        // still fall), StormWind more in a full blizzard, HighWind more up the mountain, breathing slowly, and gusting as the
        // fronts of BwmFlakes.hlsl's BwmGust pass the camera (GustAt is the same field: a front seen coming in the far
        // snow's haze arrives as a gust). SnowFall.WindNow is what everything reads; _BwmAirWind and _BwmAirCarried (how far
        // the wind has carried the air: the eddies, the fronts and the spindrift's streams travel with it) go to the shaders.
        //
        // And the hour's weather on the falling snow (the look only: SnowClimate's snowpack is not touched). The count was
        // 0.36 of the flakes at every hour that was not a blizzard, one constant light fall for nine tenths of a walk, where
        // this file's own header promises "snow thickening towards evening, a heavy still night". Fall, Kind and Calm: a heavy
        // still fall of big soft flakes at dusk and through the evening, a steady one in the small hours, a thin fall of small
        // bright crystals in the midday clear spell, and showers between on the walk's seed (the same for every player).
        public static float Fall;            // 0..1: how much harder than the ordinary the snow falls now
        public static float Kind;            // -1 small bright crystals .. 0 the ordinary .. 1 big soft clumps
        public static float Calm;            // 0..1: how still the air is
        public static float ForceFall = -1f, ForceKind = -2f;      // for tests: hold Fall (0..1) and Kind (-1..1); -1 and -2 let go
        public static bool NoMoods;          // for tests: the one constant fall, as before 2026-12-21
        public static float WindBearing = -0.785f;      // radians from +x towards +z: where the wind blows to, on average (-0.785: the prevailing (1, -1); it was -0.34)
        internal static Vector3 WindMean = new Vector3(0.85f, 0f, -0.85f);      // the wind without its gusts (m/s)
        internal static float GustNow = 1f, Gustiness = 0.3f, WindSpeed = 1.2f;
        internal static double CarriedX, CarriedZ;      // how far the wind has carried the air since the game began (m)
        static float windClock, nextMood, nextBlow, fallAim, kindAim, calmAim;
        static int blowFrame = -10, idCarried, idWind;
        static bool haveIds;

        static float Bell(float hour, float centre, float width)
        {
            float d = Mathf.DeltaAngle(hour * 15f, centre * 15f) / 15f / width;
            return Mathf.Exp(-d * d);
        }

        // A shower: on the shared clock and the walk's seed, one in five or so of every two and a half minutes begins one,
        // of two and a half to five minutes, coming on over half a minute
        static float ShowerAt(double time)
        {
            const float Span = 150f;
            long now = (long)Math.Floor(time / Span);
            int salt = Session.Mix(23);
            float strength = 0f;
            for (long slot = now - 2; slot <= now; slot++)
            {
                if (slot < 1 || Hash(slot, 5 + salt) >= 0.22f) continue;
                float began = slot * Span, lasts = Mathf.Lerp(150f, 300f, Hash(slot, 6 + salt));
                float into = (float)(time - began);
                if (into < 0f || into > lasts) continue;
                strength = Mathf.Max(strength, Mathf.Lerp(0.35f, 0.8f, Hash(slot, 7 + salt)) * Smooth(into / 30f) * Smooth((lasts - into) / 50f));
            }
            return strength;
        }

        void Air()
        {
            float now = Time.unscaledTime;
            if (now >= nextMood)
            {
                nextMood = now + 0.2f;
                float fall = 0f, kind = 0f, calm = 0f;
                if (!NoMoods)
                {
                    float hour = Hour;
                    float evening = Bell(hour, 20.5f, 2.6f), small = Bell(hour, 2.5f, 3f), noon = Bell(hour, 12.5f, 2.2f);
                    fall = 0.14f + 0.5f * evening + 0.3f * small;      // (0.14: looked at on 2026-12-21, the snow in the air could hardly be seen from late morning to mid afternoon)
                    kind = 0.55f * evening + 0.3f * small - 0.3f * noon;      // (0.9 for the evening made every flake a blob several pixels across; by a fire the air was full of orange confetti)
                    calm = 0.9f * evening + 0.5f * small;
                    double clock;
                    try { clock = Mirror.NetworkTime.time; } catch (Exception) { clock = Time.unscaledTimeAsDouble; }
                    float shower = ShowerAt(clock + SnowClimate.WeatherOffset);
                    if (shower > fall) fall = shower;
                    kind += 0.35f * shower;
                    // (a blizzard is its own weather: hard small snow on a gale)
                    kind *= 1f - Blizzard; calm *= 1f - Blizzard;
                }
                if (ForceFall >= 0f) fall = ForceFall;
                if (ForceKind >= -1f) kind = ForceKind;
                fallAim = fall < 0f ? 0f : fall > 1f ? 1f : fall;
                kindAim = kind < -1f ? -1f : kind > 1f ? 1f : kind;
                calmAim = calm < 0f ? 0f : calm > 1f ? 1f : calm;
            }
            // eased over a few seconds (a flake's size and fall go by Kind: in steps they would jump)
            float k = Math.Min(1f, Time.unscaledDeltaTime * 0.35f);
            Fall += (fallAim - Fall) * k; Kind += (kindAim - Kind) * k; Calm += (calmAim - Calm) * k;
            // the wind, when the falling snow is not there to ask for it every frame (off, away from the island, not started):
            // the powder, the lumps, the smoke still go down it
            if (now >= nextBlow && Time.frameCount - blowFrame > 3)
            {
                nextBlow = now + 0.1f;
                Camera cam = Camera.main;
                Blow(cam != null ? cam.transform.position : Vector3.zero, 0.1f);
            }
        }

        // The wind for this frame, as seen from 'eye' (SnowFall, every frame it runs; else Air, ten times a second)
        internal static void Blow(Vector3 eye, float dt)
        {
            int frame = Time.frameCount;
            if (frame == blowFrame) return;
            blowFrame = frame;
            if (!haveIds) { idCarried = Shader.PropertyToID("_BwmAirCarried"); idWind = Shader.PropertyToID("_BwmAirWind"); haveIds = true; }
            if (!(dt > 0f)) dt = 0f; else if (dt > 0.25f) dt = 0.25f;
            windClock += dt;
            float blizzard = Blizzard, ex = eye.x, ey = eye.y, ez = eye.z;
            // (windier up the mountain: its spindrift is always blowing a little, and at 1.2 m/s nothing drifts)
            float high = ey <= 150f ? 0f : ey >= 450f ? 1f : (ey - 150f) / 300f;
            float speed = SnowFall.Wind * (1f - 0.6f * Calm) + SnowFall.StormWind * blizzard + SnowFall.HighWind * high * (1f - blizzard);
            float veer = (Mathf.PerlinNoise(windClock * 0.07f, 11.3f) - 0.5f) * 0.6f + WindBearing;
            float wx = (float)Math.Cos(veer) * speed, wz = (float)Math.Sin(veer) * speed;
            float breathing = 1f + 0.4f * (Mathf.PerlinNoise(windClock * 0.23f, 3.1f) - 0.5f);
            Gustiness = 0.3f + 0.55f * blizzard;
            // (the air is carried at the wind's own pace, not the gust's: or a lull would hold its own front over the camera)
            CarriedX += wx * breathing * dt; CarriedZ += wz * breathing * dt;
            float gust = breathing * GustAt(ex, ez, Gustiness);
            WindMean = new Vector3(wx, 0f, wz); GustNow = gust; WindSpeed = speed;
            SnowFall.WindNow = new Vector3(wx * gust, 0f, wz * gust);
            Shader.SetGlobalVector(idCarried, new Vector4((float)CarriedX, 0f, (float)CarriedZ, 0f));
            Shader.SetGlobalVector(idWind, new Vector4(wx * gust, 0f, wz * gust, blizzard));
        }

        // BwmFlakes.hlsl's BwmGust, the same numbers (the fronts that come down the wind), for the one gust the flakes' box takes
        static uint AirHashU(uint x) { unchecked { x ^= x >> 16; x *= 0x7feb352du; x ^= x >> 15; x *= 0x846ca68bu; x ^= x >> 16; return x; } }
        static float AirHash(uint id, uint salt) { unchecked { return (AirHashU(id * 0x9E3779B1u + salt * 0x85EBCA77u) & 0xffffffu) / 16777216f; } }
        static float AirNoise(float px, float py)
        {
            float ix = (float)Math.Floor(px), iy = (float)Math.Floor(py), fx = px - ix, fy = py - iy;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            unchecked
            {
                uint x = (uint)(int)ix, y = (uint)(int)iy;
                float a = AirHash((x * 73856093u) ^ (y * 19349663u), 41u), b = AirHash(((x + 1u) * 73856093u) ^ (y * 19349663u), 41u);
                float c = AirHash((x * 73856093u) ^ ((y + 1u) * 19349663u), 41u), d = AirHash(((x + 1u) * 73856093u) ^ ((y + 1u) * 19349663u), 41u);
                float low = a + (b - a) * fx, top = c + (d - c) * fx;
                return low + (top - low) * fy;
            }
        }
        internal static float GustAt(float x, float z, float gustiness)
        {
            float qx = (float)(x - CarriedX), qz = (float)(z - CarriedZ);
            float along = (qx - qz) * 0.7071f, across = (qx + qz) * 0.7071f;
            float n = AirNoise(along / 38f, across / 90f) * 0.65f + AirNoise(along / 13f + 7.3f, across / 31f + 7.3f) * 0.35f;
            return Math.Max(0.15f, 1f + gustiness * (n - 0.5f) * 2.4f);
        }
    }
}
