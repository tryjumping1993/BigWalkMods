// Winter Walk: the walk's own random seed (2026-12-10; the user: "update it so that all random effects are reseeded whenever
// a host starts a new session").
//
// Several things are worked out alike on every PC from Mirror's network clock, so that nothing need be sent: the Dino Fight
// Club's bouts (FightClub.Make), the dinosaurs' calm walks (DinoDriver.Wander), the blizzards (WeatherDriver.BlizzardAt).
// The network clock starts at 0 whenever a host starts, so until now every walk played the same bouts, walks and storms in
// the same order. Now the host picks a seed when its walk begins (The Tree pack's link, SharedIds.cs "session seed", built
// anew each walk: its Generation counts up) and publishes it; every PC mixes it into those. A joiner hears it with the rest
// of the puzzles' state while its start-up fade holds (until then it works with 0, and moves on to the host's seed when it
// arrives: Generation counts up, and drivers that cache drop what they made with the old one).
// Effects only one PC decides (the monster's and Mothra's plans, the puzzles' deals, every visual flicker) already take
// unseeded randomness and differ every walk.
// Tests: State, TestReseed (host: a new seed now), Seed.
using System;
using System.Globalization;
using System.Reflection;
using UnityEngine;

namespace WinterWalk
{
    public class Session : MonoBehaviour
    {
        public Session(IntPtr ptr) : base(ptr) { }

        public static uint Seed;              // 0 until known (the old behaviour)
        public static bool Known;
        public static int Generation;         // one more each time Seed changes
        public static bool TestReseed;
        public static string State = "no seed yet";

        static FieldInfo lnkText, lnkVersion, lnkGeneration; static MethodInfo lnkPublish;
        static bool Bind()
        {
            if (lnkPublish != null) return true;
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t;
                try { t = asm.GetType("SharedIds"); } catch (Exception) { continue; }
                if (t == null) continue;
                lnkText = t.GetField("Session"); lnkVersion = t.GetField("SessionVersion"); lnkGeneration = t.GetField("Generation"); lnkPublish = t.GetMethod("PublishSession");
                return lnkPublish != null;
            }
            return false;
        }
        static bool IsHost { get { try { return Mirror.NetworkServer.active; } catch (Exception) { return false; } } }

        int seenVersion = -1, seenGeneration = -1;
        float next;

        static void Use(uint seed, string how)
        {
            if (Known && seed == Seed) return;
            Seed = seed; Known = true; Generation++;
            State = "seed " + seed.ToString("X8") + " (" + how + ")";
            Plugin.L.LogInfo("Winter Walk: the walk's seed is " + seed.ToString("X8") + " (" + how + ")");
        }

        void Update()
        {
            try
            {
                if (Time.unscaledTime < next) return;
                next = Time.unscaledTime + 0.25f;
                if (!Bind()) { State = "no link (The Tree pack): seed 0"; return; }
                int generation = (int)lnkGeneration.GetValue(null);
                if (generation != seenGeneration)
                {
                    // a new walk (or the pack built again): forget the last walk's seed until this one's is known
                    seenGeneration = generation; seenVersion = -1;
                    if (Known) { Known = false; Seed = 0; Generation++; }
                    State = "a new walk: waiting for its seed";
                }
                if (generation == 0) { State = "waiting for the walk's packs"; return; }      // (hosting begins a moment before the packs are built: a seed picked then was replaced at once)
                if (IsHost && (!Known || TestReseed))
                {
                    TestReseed = false;
                    uint seed;
                    unchecked { seed = (uint)Guid.NewGuid().GetHashCode() ^ (uint)Environment.TickCount; }
                    if (seed == 0) seed = 1;
                    lnkPublish.Invoke(null, new object[] { "R1|" + seed.ToString(CultureInfo.InvariantCulture) });
                    seenVersion = (int)lnkVersion.GetValue(null);
                    Use(seed, "picked by this PC, the host");
                    return;
                }
                int version = (int)lnkVersion.GetValue(null);
                if (version == seenVersion) return;
                seenVersion = version;
                string text = lnkText.GetValue(null) as string;
                string[] f = text != null ? text.Split('|') : null;
                if (f != null && f.Length == 2 && f[0] == "R1" && uint.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out uint s) && s != 0) Use(s, "the host's");
            }
            catch (Exception e) { State = "stopped: " + e.GetType().Name + ": " + e.Message; next = Time.unscaledTime + 10f; }
        }

        // a number mixed from the seed and a salt, for the drivers' hashes
        public static int Mix(int salt)
        {
            unchecked
            {
                uint h = Seed * 0x9E3779B9u ^ (uint)salt * 0x85EBCA6Bu;
                h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15;
                return (int)h;
            }
        }
    }
}
