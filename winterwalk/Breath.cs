// Winter Walk: breath (2026-12-21; from the review of the snow in the air: "the small thing that says 'cold' in every film").
//
// Every player this PC draws on the Winter Isle breathes out a small cloud: from the mouth (the head's ball, a radius ahead
// the way the character faces, a little down; for this PC's own player 12 cm ahead of the camera and 7 cm under it, where
// the thrown snow's near fade lets it appear half a metre on), every 4.2 s at rest and every 1.3 s after a sprint, with an
// "effort" that builds over 6 s of running and falls over 18 s: a player who has just run up a slope stands there
// steaming. And when a player talks, the game's own lips (their loudness, which the dinosaurs listen to) add puffs in time
// with the words. Not under a roof, in a room or the mine (the coat's own "roofed" of each player). The clouds are
// SnowSpray's (Mist): they grow, rise a little, drift off down the wind, and a blizzard takes them at once.
// Each PC works it out alone from what it already has of each player (SnowCoat follows their heads): nothing is sent.
// Config [General] Breath. It needs SnowOnPlayers on (that is what follows the heads).
//
// Tests (the companion): get?path=WinterWalk.Breath.State ; set ...TestEffort=1 (as after a sprint; -1 lets go) ;
// set ...TestVoice=0.6 (as if talking; -1 lets go; a second player's lips have not been watched) ; Amount ; NoSelf ; Off.
// SnowCoat.TestSelf draws this PC's own player whole and its breath from its mouth, for a camera outside.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace WinterWalk
{
    public static class Breath
    {
        public static bool Off;
        public static bool NoSelf = true;          // this PC's own player's breath is not drawn before its own eyes (as built: seen from the player's own view it was a white puff in the middle of the picture)
        public static float Amount = 1f;
        public static float TestEffort = -1f, TestVoice = -1f;
        public static string State = "not started";
        public static int Puffs;

        sealed class Lungs { public float phase, effort, due, voice, nextVoice, seen; }
        static readonly Dictionary<IntPtr, Lungs> lungs = new Dictionary<IntPtr, Lungs>();
        static readonly List<IntPtr> gone = new List<IntPtr>();
        static readonly System.Random random = new System.Random();
        static float nextState, nextTidy;
        static int breathing;

        // SnowEffects, every frame ('isle': the camera is on or near the island and the effects are on)
        internal static void Tick(Camera cam, bool isle, float dt)
        {
            try
            {
                bool on = !Off && isle && cam != null && (Plugin.BreathOn == null || Plugin.BreathOn.Value);
                if (!on) { if (Time.unscaledTime >= nextState) { nextState = Time.unscaledTime + 1f; State = Off ? "off" : !isle ? "off the island" : "off (config)"; } return; }
                Il2CppSystem.Collections.Generic.List<PlayerCharacter> all = PlayerCharacter.allPlayerCharacters;
                if (all == null) return;
                float now = Time.time;
                Transform camT = cam.transform;
                Vector3 camPos = camT.position;
                float cx = camPos.x, cz = camPos.z, night = WeatherDriver.Night;
                int count = 0;
                for (int i = 0; i < all.Count; i++)
                {
                    PlayerCharacter pc = all[i];
                    if (pc == null) continue;
                    IntPtr key = pc.Pointer;
                    if (!SnowCoat.Breather(key, out Vector3 head, out float radius, out float vx, out float vy, out float vz, out float speed, out bool roofed, out bool local)) continue;
                    float hx = head.x, hy = head.y, hz = head.z;
                    float dx = hx - cx, dz = hz - cz;
                    if (dx * dx + dz * dz > 45f * 45f) continue;
                    if (!lungs.TryGetValue(key, out Lungs l)) { l = new Lungs { phase = (float)random.NextDouble() }; lungs[key] = l; }
                    l.seen = now;
                    // how hard they have been running: up over six seconds of it, down over eighteen
                    float run = speed <= 2.2f ? 0f : speed >= 4f ? 1f : (speed - 2.2f) / 1.8f;
                    l.effort += (run - l.effort) * (1f - (float)Math.Exp(-dt / (run > l.effort ? 6f : 18f)));
                    float effort = TestEffort >= 0f ? Math.Min(1f, TestEffort) : l.effort;
                    l.phase += dt / (4.2f - 2.9f * effort);
                    if (l.phase >= 1f) l.phase -= 1f;
                    // their voice, ten times a second (the game's own lips)
                    if (now >= l.nextVoice)
                    {
                        l.nextVoice = now + 0.1f;
                        float voice = 0f;
                        try { if (pc.lips != null && !pc.lips.isMuted) voice = Math.Max(0f, Math.Min(1f, pc.lips.amplitude)); } catch (Exception) { }
                        l.voice = TestVoice >= 0f ? Math.Min(1f, TestVoice) : voice;
                    }
                    if (roofed || (hy < 0.5f && !SnowClimate.OnLand(hx, hz))) continue;      // under a roof; swimming
                    count++;
                    // out on the first two fifths of each breath, and with the words
                    float rate = (l.phase < 0.4f ? 7f + 10f * effort : 0f) + (l.voice > 0.08f ? 26f * l.voice : 0f);
                    l.due += rate * dt * Amount;
                    if (l.due < 1f) continue;
                    l.due = Math.Min(l.due - 1f, 2f);
                    float fx, fy, fz, ax, ay, az;
                    if (local && !SnowCoat.TestSelf)
                    {
                        if (NoSelf) continue;
                        Vector3 f = camT.forward, u = camT.up;
                        fx = f.x; fy = f.y; fz = f.z;
                        ax = camPos.x + fx * 0.12f - u.x * 0.07f; ay = camPos.y + fy * 0.12f - u.y * 0.07f; az = camPos.z + fz * 0.12f - u.z * 0.07f;
                    }
                    else
                    {
                        Vector3 f = pc.transform.forward;
                        fx = f.x; fy = f.y; fz = f.z;
                        ax = hx + fx * radius * 0.9f; ay = hy + fy * radius * 0.9f - radius * 0.25f; az = hz + fz * radius * 0.9f;
                    }
                    float push = 0.5f + 0.7f * effort + 0.8f * l.voice;
                    // (a little more of it shows after dark, in a lamp's light)
                    if (SnowSpray.Mist(ax, ay, az, vx * 0.7f + fx * push, vy * 0.5f + fy * push + 0.1f, vz * 0.7f + fz * push,
                        0.05f, (0.10f + 0.08f * effort) * (1f + 0.5f * night), 1.0f + 0.5f * effort, 0.75f)) Puffs++;
                }
                breathing = count;
                if (now >= nextTidy)
                {
                    // players who left
                    nextTidy = now + 5f;
                    gone.Clear();
                    foreach (var kv in lungs) if (now - kv.Value.seen > 4f || now < kv.Value.seen) gone.Add(kv.Key);
                    foreach (IntPtr k in gone) lungs.Remove(k);
                }
                if (Time.unscaledTime >= nextState)
                {
                    nextState = Time.unscaledTime + 0.5f;
                    State = breathing + " players breathing, " + Puffs + " puffs";
                }
            }
            catch (Exception e) { WalkRuntime.Warn("Breath", e); }
        }
    }
}
