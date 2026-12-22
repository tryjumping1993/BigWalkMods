// Winter Walk: clear spells in the dead of night, with an aurora, a bright star and shooting stars over the Winter Isle
// (2026-12-21, the final review of the lights; the user: "improve them as much as you think they can be", "much more
// striking").
//
// The island's night is overcast by rule (WeatherDriver's cloud is 0.75 at midnight) and, since the players called its
// nights "way too bright", black beyond its lamps and bulbs. Now and then, in the dead of night, the cloud parts for three
// to five minutes: SkyDriver thins the sky's own cloud layer and mist, and BWM/Aurora (a dome of directions in the island's
// pack, "Night Sky") draws curtains of green and violet light over the mountain, one bright star with rays, and a shooting
// star every three quarters of a minute or so.
//
// Nothing is sent: the spells are worked out from the network clock (the same on every player's game) and the walk's seed,
// minute by minute from a hash of the minute's number, as the blizzards are; the curtains themselves move on that same
// clock. So everyone in a walk sees the same sky at the same moment ("look up").
//
// It changes the sky only. The snow's own weather (SnowClimate: the ordinary snowfall by WeatherDriver.Cloud, the crowns'
// load) goes on as if the cloud were whole: WeatherDriver's Cloud and Mist are not written, SkyDriver thins its own copies.
// And it adds no light to the ground: the nights stay as dark as they were made.
//
// Tests (set?path=WinterWalk.NightSky.X&value=..): ForceClear 0..1 (holds the sky that clear at any hour; -1 lets go),
// ForceAurora 0..1, ClearMeanMinutes (2 to see spells come and go), Strength (the aurora's brightness, live: the shader's
// own is a first guess that the night's exposure may put ten times out either way), Steps (0: by the quality level),
// ClearCloud and ClearMist (how far a spell thins them), Off, State.
using System;
using UnityEngine;

namespace WinterWalk
{
    public static class NightSky
    {
        public static bool Off;
        public static float Clear;                    // 0..1: how far the cloud has parted now
        public static float Aurora;                   // 0..1: how strongly the aurora stands
        public static float ForceClear = -1f, ForceAurora = -1f;
        public static float ClearMeanMinutes = 10f;   // of play, between spells: with spells of 3.3 to 5.5 minutes a little over half the nights have one
        public static float ClearCloud = 0.85f;       // how far a full spell thins the sky's cloud layer (SkyDriver)
        public static float ClearMist = 0.7f;         // ... and its mist
        public static float Strength = 1f;            // live: the aurora's brightness, times the material's own
        public static int Steps;                      // live: steps through the curtains a pixel (0: 14, or 8 on Medium and below)
        public static string State = "not started";

        const float Slot = 60f;                       // seconds: a spell may begin at the start of any minute
        static float nextTick, offset;
        static int idAurora;
        static bool ids;

        static float Hash(long n, int salt)
        {
            unchecked
            {
                ulong x = (ulong)n * 0x9E3779B97F4A7C15UL + (ulong)salt * 0xBF58476D1CE4E5B9UL;
                x ^= x >> 31; x *= 0x94D049BB133111EBUL; x ^= x >> 29; x *= 0xBF58476D1CE4E5B9UL; x ^= x >> 32;
                return (x & 0xFFFFFF) / (float)0x1000000;
            }
        }
        static float Smooth(float t) { t = t < 0f ? 0f : t > 1f ? 1f : t; return t * t * (3f - 2f * t); }

        // How far the cloud is parted at 'time' seconds on the shared clock (before the hour and the weather have their say)
        public static float SpellAt(double time, int salt)
        {
            float chance = Slot / (Math.Max(1f, ClearMeanMinutes) * 60f);      // each minute's chance of a spell beginning: Poisson arrivals, to the minute
            if (chance > 1f) chance = 1f;
            long now = (long)Math.Floor(time / Slot);
            float strength = 0f;
            for (long slot = now - 7; slot <= now; slot++)      // none lasts longer than five and a half minutes
            {
                if (slot < 1 || Hash(slot, 1 + salt) >= chance) continue;
                float into = (float)(time - slot * (double)Slot), lasts = 200f + 130f * Hash(slot, 2 + salt);
                if (into < 0f || into > lasts) continue;
                float s = Smooth(into / 40f) * Smooth((lasts - into) / 60f);      // it parts over forty seconds and closes over a minute
                if (s > strength) strength = s;
            }
            return strength;
        }

        // From SkyDriver, every frame; works five times a second. 'weight': how far this player's camera is on the island
        // (1) or off it (0): the mainland keeps the game's own sky
        internal static void Tick(float weight)
        {
            float real = Time.unscaledTime;
            if (real < nextTick) return;
            nextTick = real + 0.2f;
            try
            {
                if (!ids) { idAurora = Shader.PropertyToID("_BwmAurora"); ids = true; }
                double clock;
                try { clock = Mirror.NetworkTime.time; } catch (Exception) { clock = Time.unscaledTimeAsDouble; }
                float storm = WeatherDriver.Blizzard;
                float deep = Smooth((WeatherDriver.Night - 0.8f) / 0.2f);      // the dead of night only
                float clear = Off ? 0f
                    : ForceClear >= 0f ? Math.Min(1f, ForceClear)
                    : SpellAt(clock, Session.Mix(23)) * deep * (1f - Smooth(storm / 0.3f));
                Clear = clear;
                // the aurora comes once the cloud has half parted, and swells and sinks slowly while it stands
                float swell = 0.6f + 0.4f * (float)(Math.Sin(clock * 0.047) * Math.Sin(clock * 0.013 + 1.3));
                Aurora = Off ? 0f : ForceAurora >= 0f ? Math.Min(1f, ForceAurora) : Smooth((clear - 0.5f) / 0.5f) * swell;
                // The shader's clock is the shared one, handed over as its difference from the shader's own time (URP sets
                // _Time.y from Time.time), so the curtains run smoothly between these steps and the same on every PC
                float want = (float)(clock % 32768.0) - Time.time;
                if (Math.Abs(want - offset) > 0.25f) offset = want;
                int steps = Steps > 0 ? Steps : QualitySettings.GetQualityLevel() <= 2 ? 8 : 14;
                Shader.SetGlobalVector(idAurora, new Vector4(Aurora * weight * Math.Max(0f, Strength), offset, steps, Clear * weight));
                State = (Off ? "off" : Clear > 0.004f ? "the cloud parted " + Clear.ToString("0.00") + ", aurora " + Aurora.ToString("0.00") : "overcast")
                    + " (night " + WeatherDriver.Night.ToString("0.00") + ", on the island " + weight.ToString("0.00") + ", " + steps + " steps)";
            }
            catch (Exception e)
            {
                WalkRuntime.Warn("night sky", e);
                State = "error: " + e.GetType().Name + ": " + e.Message;
            }
        }
    }
}
