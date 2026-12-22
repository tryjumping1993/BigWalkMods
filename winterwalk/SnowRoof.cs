// Winter Walk: what is over and under the falling snow (2026-12-21; the review of the snow in the air).
//
// Until now the whole snowfall was switched off whenever the camera stood under any roof (MineDriver.Roofed: the answer to
// the user's complaint of 2026-11-24, snow falling "inside Stocking Sort's room and every other roofed room"), also the part
// one would see outside: no snow from the covered bridge (the way onto the island, the first place a player would see it),
// from a gondola cabin, a coach, a porch, a cabin's doorway, the hangar's door. And seen from outside, flakes fell through
// roofs into rooms, hidden only by the walls.
//
// This keeps a grid of heights round the camera, 32 x 32 cells of 0.8 m (the flakes' box), fixed to the world and addressed
// round and round as the tracks' window is: each cell is the height of the first solid thing under a point Up metres over
// the camera, found by one ray. A few dozen rays a frame (RaysPerSecond, by time, not by frame): the cells that have just
// come into the window first, from the middle outwards, then every cell in turn (a round every second or so: a door
// opened, a coach gone). The grid goes to the shaders as a 32 x 32 float texture (_BwmRoofTex, _BwmRoof, _BwmRoofAt):
// BWM/SnowSim lands every flake that is below its cell's height (it comes in again at the top), so no flake is under a roof
// or in the ground; the spindrift's grains run over the same heights, up a bank and off an eave; a lamp's ball of flakes
// leaves out what is under a roof. (This is not the mistake of 2026-11-24, the flakes themselves colliding with the world,
// 9,000 particles against layer 10 every frame, 19 fps at the plaza: it is some thirty rays a frame.)
//
// What a ray from above cannot see stays MineDriver's to say (Enclosed: the mine, a railway tunnel, an "Indoors ..." room:
// there the first thing under the ray is the hill far overhead): no snow at all there, as before.
//
// The "hat": under the roof right over the camera flakes land too, at once (MineDriver's five rays up say there is one;
// a ray of ours says how high). It covers the grid's first second in a new place, and a roof that moves with the camera,
// which the grid cannot follow: riding, it reaches along the way the camera goes as far as that roof does (a coach is
// longer than a hat).
//
// Tests (the companion): get?path=WinterWalk.SnowRoof.State ; set ...Off=true (the old behaviour: no snow under any roof,
// flakes through everything) ; RaysPerSecond.
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace WinterWalk
{
    public static class SnowRoof
    {
        const int N = 32;
        const float Cell = 0.8f;
        public static float Up = 40f;                  // metres over the camera the rays come down from
        public static float RaysPerSecond = 900f;      // (a skier at 25 m/s brings 1,000 new cells a second into the window)
        public static bool Off;
        public static string State = "not started";
        internal static bool Ready;                    // the grid is with the shaders
        internal static bool Filling;                  // after a start or a teleport, until every cell has been looked at once
        internal static float Lowest = float.MaxValue; // the lowest ground it knows in the window (the flakes' box reaches down to it)
        internal static bool Deep;                     // ... and whether some of the window has nothing within its rays' reach below (a cliff's edge, the air under a flier)
        internal static float HatY = -10000f;          // the underside of the roof over the camera (far below: none)
        internal static Vector4 HatDir = new Vector4(1f, 0f, 0f, 0f);      // xy: the way that roof goes with the camera; z, w: how far it reaches ahead and behind (m)
        internal static float HatReach = 1.3f;

        const float Unknown = -10000f, Never = -10001f;      // nothing under the ray; not looked at yet (nothing lands there meanwhile)
        static readonly float[] height = new float[N * N];
        static readonly int[] holdsX = new int[N * N], holdsZ = new int[N * N];      // the world cell each place of the grid holds now
        static Texture2D texture;
        static GCHandle pin;
        static int turn, waiting, lastX = int.MinValue, lastZ = int.MinValue, looked;
        static bool dirty, failed, started;
        static float nextHat, nextState;
        static int idRoof, idAt;
        // not the players' own bodies and what they hold (SnowCoat's NotPlayers)
        const int Mask = ~((1 << 11) | (1 << 13) | (1 << 15) | (1 << 20) | (1 << 24));

        static void Start()
        {
            started = true;
            try
            {
                for (int k = 0; k < N * N; k++) { height[k] = Never; holdsX[k] = int.MinValue; holdsZ[k] = int.MinValue; }
                waiting = N * N;
                texture = new Texture2D(N, N, TextureFormat.RFloat, false, true);
                texture.name = "Winter Walk snow roofs";
                texture.wrapMode = TextureWrapMode.Repeat;
                texture.filterMode = FilterMode.Point;
                texture.hideFlags = HideFlags.HideAndDontSave;
                if (!pin.IsAllocated) pin = GCHandle.Alloc(height, GCHandleType.Pinned);
                texture.LoadRawTextureData(pin.AddrOfPinnedObject(), N * N * 4);
                texture.Apply(false, false);
                idRoof = Shader.PropertyToID("_BwmRoof"); idAt = Shader.PropertyToID("_BwmRoofAt");
                dirty = false; Filling = true;
            }
            catch (Exception e)
            {
                failed = true;
                State = "stopped: " + e.GetType().Name + ": " + e.Message + " (no snow under any roof, as before)";
                Plugin.L.LogWarning("Winter Walk: the snow's roof grid " + State);
            }
        }

        static void Clear()
        {
            if (!Ready) return;
            try { Shader.SetGlobalVector(idRoof, Vector4.zero); } catch (Exception) { }
            Ready = false;
        }

        // The camera was put somewhere else: nothing is known of the new place
        internal static void Teleported()
        {
            if (!started || failed) return;
            Filling = true; nextHat = 0f; HatY = -10000f;
        }

        // The falling snow is not running: the grid is not with the shaders
        internal static void Stop() { Clear(); HatY = -10000f; }

        // Every frame the falling snow runs (SnowFall.Step). False: no grid (off, or it could not be made).
        internal static bool Tick(Vector3 c, Vector3 camVel, float dt)
        {
            if (Off || failed) { Clear(); HatY = -10000f; Filling = false; if (!failed) State = "off"; return false; }
            if (!started) { Start(); if (failed) return false; }
            if (texture == null) { started = false; Ready = false; return false; }      // (it went with a scene: made again next frame)
            try
            {
                float ex = c.x, ey = c.y, ez = c.z;
                int cx = (int)Math.Floor(ex / Cell), cz = (int)Math.Floor(ez / Cell);
                // the window has moved: a place of the grid that now holds another cell of the world knows nothing of it yet
                if (cx != lastX || cz != lastZ)
                {
                    lastX = cx; lastZ = cz;
                    for (int j = -N / 2; j < N / 2; j++)
                        for (int i = -N / 2; i < N / 2; i++)
                        {
                            int x = cx + i, z = cz + j, k = (x & (N - 1)) + (z & (N - 1)) * N;
                            if (holdsX[k] == x && holdsZ[k] == z) continue;
                            if (height[k] != Never) waiting++;
                            holdsX[k] = x; holdsZ[k] = z; height[k] = Never; dirty = true;
                        }
                }
                float rays = RaysPerSecond * dt;
                int left = rays < 8f ? 8 : rays > 48f ? 48 : (int)rays;
                // cells nobody has looked at, from the middle outwards (all but four of the frame's rays)
                for (int ring = 0; ring <= N / 2 && left > 4 && waiting > 0; ring++)
                {
                    if (ring == 0) { if (Want(cx, cz)) { Look(cx, cz, ey); left--; } continue; }
                    for (int i = -ring; i <= ring && left > 4; i++)
                    {
                        if (Want(cx + i, cz - ring)) { Look(cx + i, cz - ring, ey); left--; }
                        if (left > 4 && Want(cx + i, cz + ring)) { Look(cx + i, cz + ring, ey); left--; }
                    }
                    for (int j = -ring + 1; j < ring && left > 4; j++)
                    {
                        if (Want(cx - ring, cz + j)) { Look(cx - ring, cz + j, ey); left--; }
                        if (left > 4 && Want(cx + ring, cz + j)) { Look(cx + ring, cz + j, ey); left--; }
                    }
                }
                if (waiting <= 0) Filling = false;
                // then every cell in turn (a door opened, a coach gone, a lump of snow landed)
                for (; left > 0; left--)
                {
                    turn = (turn + 1) & (N * N - 1);
                    if (height[turn] != Never) Look(holdsX[turn], holdsZ[turn], ey);
                }
                if (dirty)
                {
                    texture.LoadRawTextureData(pin.AddrOfPinnedObject(), N * N * 4);
                    texture.Apply(false, false);
                    dirty = false;
                    float low = float.MaxValue;
                    int open = 0;
                    for (int k = 0; k < N * N; k++) { float h = height[k]; if (h > -5000f) { if (h < low) low = h; } else if (h == Unknown) open++; }
                    Lowest = low; Deep = open > 24;
                }
                Hat(c, camVel);
                Shader.SetGlobalTexture("_BwmRoofTex", texture);
                Shader.SetGlobalVector(idRoof, new Vector4(Cell, N - 1, 1f, 0f));
                // (asked only well inside the window: a cell further out is another place's, come round)
                Shader.SetGlobalVector(idAt, new Vector4((cx + 0.5f) * Cell, (cz + 0.5f) * Cell, (N / 2 - 1.5f) * Cell, 0f));
                Ready = true;
                if (Time.unscaledTime >= nextState)
                {
                    nextState = Time.unscaledTime + 0.5f;
                    State = "grid ready, " + waiting + " cells not looked at yet" + (Filling ? " (filling)" : "") + ", " + looked + " rays in all; lowest ground "
                        + (Lowest < 1e9f ? (ey - Lowest).ToString("0.0") + " m under the camera" : "not known")
                        + (HatY > -5000f ? "; a roof " + (HatY - ey).ToString("0.0") + " m over the camera, reaching " + HatDir.z.ToString("0.0") + " m ahead and " + HatDir.w.ToString("0.0") + " behind" : "; no roof over the camera");
                }
                return true;
            }
            catch (Exception e)
            {
                failed = true;
                Clear();
                State = "stopped: " + e.GetType().Name + ": " + e.Message + " (no snow under any roof, as before)";
                Plugin.L.LogWarning("Winter Walk: the snow's roof grid " + State);
                return false;
            }
        }

        static bool Want(int x, int z)
        {
            int k = (x & (N - 1)) + (z & (N - 1)) * N;
            return height[k] == Never && holdsX[k] == x && holdsZ[k] == z;
        }

        static void Look(int x, int z, float eyeY)
        {
            int k = (x & (N - 1)) + (z & (N - 1)) * N;
            float h = Unknown;
            if (Physics.Raycast(new Vector3((x + 0.5f) * Cell, eyeY + Up, (z + 0.5f) * Cell), Vector3.down, out RaycastHit hit, Up + 14f, Mask, QueryTriggerInteraction.Ignore)) h = hit.point.y;
            looked++;
            if (height[k] == Never) waiting--;
            if (h != height[k]) { height[k] = h; dirty = true; }
        }

        // The ground or roof under a point, or false where it is not known (for the drivers)
        internal static bool HeightAt(float x, float z, out float y)
        {
            y = Unknown;
            if (!Ready) return false;
            int ix = (int)Math.Floor(x / Cell), iz = (int)Math.Floor(z / Cell), k = (ix & (N - 1)) + (iz & (N - 1)) * N;
            y = height[k];
            return holdsX[k] == ix && holdsZ[k] == iz && y > -5000f;
        }

        // The roof over the camera, four times a second: how high (the nearest thing of ours straight up, not the dressing's
        // trees), and, moving, how far it goes on ahead and behind (rays up from points along the way the camera goes)
        static void Hat(Vector3 c, Vector3 camVel)
        {
            float now = Time.unscaledTime;
            if (now < nextHat) return;
            nextHat = now + 0.25f;
            float y = -10000f;
            if (MineDriver.RoofRays >= 4 && !MineDriver.NoRoofs)
            {
                float top = RoofOver(c.x, c.y + 0.2f, c.z);
                if (top > 0f) y = c.y + 0.2f + top;
            }
            HatY = y;
            float vx = camVel.x, vz = camVel.z, speed = (float)Math.Sqrt(vx * vx + vz * vz);
            if (y < -5000f || speed < 2f) { HatDir = new Vector4(1f, 0f, 0f, 0f); HatReach = 1.3f; return; }
            float dx = vx / speed, dz = vz / speed, ahead = 0f, behind = 0f;
            for (float d = 2f; d <= 10f; d += 2f) { float t = RoofOver(c.x + dx * d, c.y + 0.2f, c.z + dz * d); if (t > 0f && Math.Abs(c.y + 0.2f + t - y) < 0.8f) ahead = d; else break; }
            for (float d = 2f; d <= 10f; d += 2f) { float t = RoofOver(c.x - dx * d, c.y + 0.2f, c.z - dz * d); if (t > 0f && Math.Abs(c.y + 0.2f + t - y) < 0.8f) behind = d; else break; }
            HatDir = new Vector4(dx, dz, ahead, behind);
            HatReach = 1.5f;
        }

        // How far over a point the nearest thing of ours is (layer 10, the packs' objects; not the dressing's trees and rocks),
        // or 0 with nothing within MineDriver's roof height
        static float RoofOver(float x, float y, float z)
        {
            float nearest = 0f;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(x, y, z), Vector3.up, MineDriver.RoofHeight, 1 << 10, QueryTriggerInteraction.Ignore))
            {
                Collider col = hit.collider;
                if (col == null || col.transform.root.name == "Winter Dressing") continue;
                float d = hit.distance;
                if (nearest <= 0f || d < nearest) nearest = d;
            }
            return nearest;
        }
    }
}
