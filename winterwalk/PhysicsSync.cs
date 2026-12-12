using System;
using UnityEngine;

namespace WinterWalk
{
    // Our vehicles are set down at a new place every frame by moving their transforms, and Unity moves their colliders to
    // match only at the next physics step. Until then every ray (the game's reach above all) meets each collider where it
    // was: in a mantrip at 20 m/s the reach found the rider's own seat's click box instead of the radio in front of them
    // (2026-12-09; players: "no one can use the radio in the mantrip while it's tramming"). A driver that has moved a
    // vehicle calls Moved(); the physics world is brought up to date once, at once.
    //
    // Only when a moved vehicle is within Near metres of the camera (2026-12-12): the sync costs 0.2 to 0.3 ms a frame, and
    // the gondola, the lift, the trains and the mantrips move all the time, wherever the player is; nothing far off is
    // reached for. Each driver says how near the camera the nearest vehicle it moved is (NearSq).
    internal static class PhysicsSync
    {
        static int lastFrame = -1, camFrame = -1;
        static bool failed, haveCamera;
        static float camX, camY, camZ;
        public static int Syncs, Skipped;
        public static float Near = 40f;

        // the squared distance from this frame's camera to a point (float.MaxValue with no camera)
        internal static float NearSq(Vector3 at)
        {
            int f = Time.frameCount;
            if (camFrame != f)
            {
                camFrame = f;
                Camera cam = Camera.main;
                haveCamera = cam != null;
                if (haveCamera) { Vector3 c = cam.transform.position; camX = c.x; camY = c.y; camZ = c.z; }
            }
            if (!haveCamera) return float.MaxValue;
            float dx = at.x - camX, dy = at.y - camY, dz = at.z - camZ;
            return dx * dx + dy * dy + dz * dz;
        }

        // a driver moved its vehicles; nearestSq: the nearest of them to the camera, squared (NearSq)
        internal static void Moved(float nearestSq)
        {
            if (failed) return;
            if (nearestSq > Near * Near) { Skipped++; return; }
            int f = Time.frameCount;
            if (f == lastFrame) return;
            lastFrame = f;
            try { Physics.SyncTransforms(); Syncs++; }
            catch (Exception e) { failed = true; Plugin.L.LogWarning("Winter Walk: the physics world could not be brought up to date after moving vehicles: " + e.GetType().Name + ": " + e.Message); }
        }
    }
}
