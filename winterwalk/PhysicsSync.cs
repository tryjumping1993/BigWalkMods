using System;
using UnityEngine;

namespace WinterWalk
{
    // Our vehicles are set down at a new place every frame by moving their transforms, and Unity moves their colliders to
    // match only at the next physics step. Until then every ray (the game's reach above all) meets each collider where it
    // was: in a mantrip at 20 m/s the reach found the rider's own seat's click box instead of the radio in front of them
    // (2026-12-09; players: "no one can use the radio in the mantrip while it's tramming"). A driver that has moved a
    // vehicle calls Moved(); the physics world is brought up to date once, at once.
    internal static class PhysicsSync
    {
        static int lastFrame = -1;
        static bool failed;
        public static int Syncs;

        internal static void Moved()
        {
            if (failed) return;
            int f = Time.frameCount;
            if (f == lastFrame) return;
            lastFrame = f;
            try { Physics.SyncTransforms(); Syncs++; }
            catch (Exception e) { failed = true; Plugin.L.LogWarning("Winter Walk: the physics world could not be brought up to date after moving vehicles: " + e.GetType().Name + ": " + e.Message); }
        }
    }
}
