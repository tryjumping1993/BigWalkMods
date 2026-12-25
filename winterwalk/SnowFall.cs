// Winter Walk: falling snow, simulated on the graphics card (2026-12-13; the user: "do another pass on the snow to make it
// even realistic by adding actual simulated particle effects for snow in the players' viewports").
//
// Until then the snow fell as a stock particle system of the island's pack ("Snowfall", and "Blizzard Snowfall" in a
// storm): 9,000 soft discs of 3 to 7.5 cm, ten times a flake's size, the same however hard it snowed. Now up to 131,072
// flakes live in a box round the camera (Half each way across, from Below under it to Above over it), each a texel of two
// float textures (its place and its speed) that BWM/SnowSim moves a step every frame: it falls at its own speed through
// the air, takes up the air's speed in its own time (the wind, gusting and veering, and eddies that carry flakes round
// without gathering them), and flutters. A flake that leaves the box comes back in at the other side (from the floor to
// the top, somewhere new), so moving through the snow never empties it. BWM/SnowFall draws each as itself
// (BwmFlakes.hlsl): one to four millimetres, a few clumps to a centimetre, a streak as long as it crosses the view while
// the eye's "shutter" is open, lit by the sun and the sky (and the lamps at night), flashing as it tumbles.
// How many show follows the island's own weather (SnowClimate.Snowing, the blizzard, the hour's fall): Ordinary of them
// always (it is always snowing a little on the Winter Isle, as it was), all of them in a storm. Every PC runs its own;
// nothing is sent. The particle snowfall stays in the pack, switched off while this runs, and comes back if this cannot
// run here.
//
// 2026-12-21 (the review of the snow in the air; the user: "the snow and fire effects can be made much more striking and
// believable"):
//  - The snowfall was a bubble: flakes to 12 m, clear air beyond. A second, wider box of flakes (FarHalf 48 m; the same
//    two shaders, a quarter of a million corners at most) is the far snow: each far flake stands for the many too small to
//    see singly (FarGain), comes in exactly where the near flakes fade out, and shows by day. In a storm a full-screen pass
//    (BWM/SnowHaze, HazeStorm) adds the snow too fine to draw at all, paler inside the gusts' fronts, which come down the
//    wind and arrive: the near flakes' wind gusts by the same field (WeatherDriver.GustAt) and they are thicker in it.
//  - At night the lamps were the only light there is, and lit only the flakes within some 10 m of the eye: a lantern across
//    a clearing had no snow in its light. Each of the eight lamps IsleLamps lights now has a ball of flakes of its own
//    ("Snow Halo": no simulation, placed by formula in BWM/SnowFall), as thick as the simulated snow, faded in where that
//    fades out; none for a lamp under a roof (LampRoofed). OFF since 2026-12-24 (HaloOff; the user: "a strange blizzard
//    like effect with the snow around lamposts now ... even in broad daylight or when there's no blizzard"): lit twice as
//    brightly as the ground's snow, each flake standing for six from 25 m, and on from 17 to 7.5 h with the lamps, it was a
//    ball of white sparks round every lantern in the light of dusk and dawn, while a flake or two fell elsewhere.
//  - Under any roof the whole snowfall was switched off, also what one would see outside (the covered bridge, a porch, a
//    coach, a cabin's door). With the roof grid (SnowRoof.cs) every flake lands on what is under it, so the snow goes on
//    outside and none is under a roof; it is off only where a ray from above cannot tell (MineDriver.Enclosed). The far
//    snow, which asks no grid, still goes off under a roof.
//  - The wind is WeatherDriver's, one for everything blown; the eddies travel with it (EddyCarry); a storm's flakes are no
//    longer smaller on the screen than calm air's (0.8 of their size, from 0.55; more opaque; on the game's Low and Medium
//    a storm is not cut below half the flakes).
//  - The last flakes are the spindrift's grains while it blows (Drift, from SnowEffects): BWM/SnowSim runs them a hand over
//    the ground the grid gives, BWM/SnowFall shows them inside wandering streams.
//  - The box reaches down to the lowest ground the grid knows (to BelowMost): from a lift, a cliff's edge or a slope the
//    snow no longer stops under the feet. The snow comes and goes over 40 m at the island's edge (it started and stopped in
//    one frame on a line that runs by the spawn building's door).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace WinterWalk
{
    public static class SnowFall
    {
        const int PerMesh = 16384, Meshes = 8;      // (the island's pack carries 8 meshes of 16,384 flakes)
        const int W = 512, H = 256;                 // the near flakes' texels
        const int FarW = 256, FarH = 256, FarMeshes = 4;      // the far snow: 65,536 flakes, drawn with the first four meshes again
        const int HaloEach = 2048;                  // flakes in each lamp's ball (the "Snow Halo" mesh: 8 lamps)
        const int Grains = 2 * PerMesh;             // the last two meshes' flakes are the spindrift's grains while it blows

        // ---- live ----
        public static bool Off;                   // the particle snowfall instead
        public static float Size = 1.8f, SizeFar = 5.5f, SizeFrom = 6f;      // the flakes' size against their real one, near the eye and from SizeFrom metres on
        public static float Blur = 1.5f;          // how much a flake right before the eye grows out of focus
        public static float Opacity = 0.9f;
        public static float Shutter = 1f / 60f;   // seconds a flake's streak is
        public static float NearFade = 0.35f;     // metres from the eye in which a flake fades out
        public static float Ordinary = 0.35f;     // the share of the flakes falling whenever it is not snowing harder
        public static float Wind = 1.2f, StormWind = 13f, HighWind = 4f;      // m/s: the wind, what a full blizzard adds, and what the mountain's top adds (WeatherDriver.Blow)
        public static float Eddies = 0.45f, StormEddies = 2.4f;    // m/s: the eddies' strength
        public static float EddyCarry = 0.9f;     // how much of the wind's way the eddies go with it (1: a flake at the wind's speed stays in its eddy; if flakes are seen circling, less)
        public static float Flutter = 1f;
        public static float Half = 12f, Below = 3f, Above = 13f;   // the box round the camera (m)
        public static float BelowMost = 9f;       // ... reaching down to the lowest ground the roof grid knows, this far at most
        public static int TestCount = -1;         // for tests: this many flakes, whatever the weather (-1: by the weather)
        public static string State = "not started";
        public static float StepMs;               // the last frame's simulation, on this side (the graphics card's own time is not counted)
        // the flake itself (2026-12-21)
        public static float Plates = 1f;          // 0..1: near flakes are plates that turn over, thin when seen edge on
        public static float Speck = 1f;           // 1: the smallest flakes are a pixel's radius and a cone (steady among the pixels); 0: 0.6 px and a soft disc, as before (they flickered)
        public static float StormOpacity = 0.6f;  // how much more opaque a full blizzard's flakes are (they are streaks)
        public static float Glitter = 1f;         // the sparkle of the air towards the sun
        public static float FrontThick = 1f;      // 0..1: how much thicker the snow is inside a gust's front
        public static float LampGain = 2f, GlowGain = 4f, RealGain = 1f;      // a flake's share of the lamps' light, the Christmas lights' and the real lights' (torches, rooms) against the snow on the ground
        // the far snow
        public static bool FarOff;
        public static float FarHalf = 48f, FarBelow = 10f, FarAbove = 38f;
        public static float FarGain = 30f;        // how many flakes each far one stands for (its opacity against its true size)
        public static float FarShare = 1f;        // 0..1 of the far flakes the weather would show
        // the lamps' balls of snow
        public static bool HaloOff = true;       // (see the head of the file)
        public static float HaloRadius = 3f, HaloShow = 1f;
        public static float HaloGain = 6f;        // how many flakes each of a ball's stands for from 25 m on (a flake that far off is a fifth of a pixel)
        // a storm's haze
        public static bool HazeOff;
        public static float HazeStorm = 0.012f, HazeCalm = 0f;      // 1/m: how thick the snow too fine to draw is, in a full blizzard and in calm air
        // the spindrift's grains
        public static bool DriftOff;
        public static float DriftGrains = 0.75f;  // 0..1 of the 32,768 grains
        internal static float Drift;              // how hard the spindrift blows here, 0..1 (SnowEffects, every frame)
        internal static bool Grid;                // the roof grid is with the simulation: flakes land, the grains run (SnowEffects plays no particle spindrift)
        internal static bool Running;             // the particle snowfall stays off meanwhile (MineDriver, WeatherDriver)
        internal static Vector3 WindNow = new Vector3(0.85f, 0f, -0.85f);      // the air's speed now (m/s; WeatherDriver.Blow sets it): SnowCoat plasters the windward side, the powder, the lumps and the smoke go down it

        // One set of simulated flakes: the near ones, or the far snow
        sealed class Set
        {
            public readonly int w, h;
            public readonly GameObject[] meshes;
            public Material sim, draw;
            public RenderTexture posA, posB, velA, velB;
            public bool started;
            public int on = -1;                 // which meshes are switched on (bits)
            public float shown, half, below, above;
            public bool roofs;                  // asks the roof grid (the near flakes)
            public Set(int w, int h, int meshCount) { this.w = w; this.h = h; meshes = new GameObject[meshCount]; }
            public void Forget() { sim = null; draw = null; started = false; on = -1; for (int i = 0; i < meshes.Length; i++) meshes[i] = null; }
        }
        static readonly Set near = new Set(W, H, Meshes), farSet = new Set(FarW, FarH, FarMeshes);

        static Transform root;
        static GameObject halo, haze;
        static Material hazeMaterial;
        static bool packNew;                      // the pack has the far snow, the balls and the new shaders (built from 2026-12-21)
        static bool failed, haloOn, hazeOn;
        static float nextBind, nextState, holdUntil, belowNow = 3f, farShown;
        static double clock;
        static Vector3 lastCam, camVel;
        static bool haveCam;
        static int count;
        static Vector4 phaseBig, phaseSmall;

        static bool Bind()
        {
            if (root != null && near.sim != null && near.draw != null) return true;
            root = null; near.Forget(); farSet.Forget(); halo = null; haze = null; hazeMaterial = null; packNew = false; haloOn = false; hazeOn = false;
            if (Time.unscaledTime < nextBind) return false;
            nextBind = Time.unscaledTime + 3f;
            Transform t = WalkRuntime.PackChild("Snow Fall Sim");
            if (t == null) { State = "waiting for the island's pack"; return false; }
            Transform m = t.Find("Snow Sim Material");
            near.sim = m != null ? m.GetComponent<MeshRenderer>().sharedMaterial : null;
            for (int i = 0; i < Meshes; i++)
            {
                Transform f = t.Find("Snow Flakes " + i);
                near.meshes[i] = f != null ? f.gameObject : null;
                if (f != null && near.draw == null) near.draw = f.GetComponent<MeshRenderer>().sharedMaterial;
            }
            if (near.sim == null || near.draw == null || near.meshes[Meshes - 1] == null) { near.Forget(); State = "the island's pack has the falling snow only in part"; return false; }
            // the far snow, the lamps' balls, the storm's haze (a pack built before 2026-12-21 has none of them: the near flakes
            // alone then, and no snow under a roof, as it was)
            Transform fm = t.Find("Snow Sim Far Material");
            farSet.sim = fm != null ? fm.GetComponent<MeshRenderer>().sharedMaterial : null;
            for (int i = 0; i < FarMeshes; i++)
            {
                Transform f = t.Find("Snow Far Flakes " + i);
                farSet.meshes[i] = f != null ? f.gameObject : null;
                if (f != null && farSet.draw == null) farSet.draw = f.GetComponent<MeshRenderer>().sharedMaterial;
            }
            if (farSet.sim == null || farSet.draw == null || farSet.meshes[FarMeshes - 1] == null) farSet.Forget();
            Transform hl = t.Find("Snow Halo");
            halo = hl != null ? hl.gameObject : null;
            Transform hz = t.Find("Snow Haze");
            haze = hz != null ? hz.gameObject : null;
            hazeMaterial = hz != null ? hz.GetComponent<MeshRenderer>().sharedMaterial : null;
            packNew = halo != null;
            root = t;
            return true;
        }

        static void Release(Set s)
        {
            foreach (RenderTexture rt in new[] { s.posA, s.posB, s.velA, s.velB })
                if (rt != null) { rt.Release(); UnityEngine.Object.Destroy(rt); }
            s.posA = s.posB = s.velA = s.velB = null;
        }

        static RenderTexture Texture(Set s, string name)
        {
            var rt = new RenderTexture(s.w, s.h, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            rt.name = "Winter Walk snowflakes " + name;
            rt.filterMode = FilterMode.Point;
            rt.wrapMode = TextureWrapMode.Clamp;
            rt.useMipMap = false;
            rt.hideFlags = HideFlags.HideAndDontSave;
            if (!rt.Create()) throw new InvalidOperationException("a float render texture could not be made");
            return rt;
        }

        // Every frame, from SnowTrails ('isle': the camera is on or near the island)
        internal static void Tick(Camera cam, bool isle)
        {
            if (Off || failed || cam == null || !isle) { Stop(Off ? "off" : failed ? State : "away from the island"); return; }
            if (!Bind()) { Stop(State); return; }
            float t0 = Time.realtimeSinceStartup;
            try { Step(cam, Time.deltaTime); }
            catch (Exception e)
            {
                failed = true;
                Stop("stopped: " + e.GetType().Name + ": " + e.Message + " (the particle snowfall instead)");
                Plugin.L.LogWarning("Winter Walk: falling snow " + State);
            }
            StepMs = (Time.realtimeSinceStartup - t0) * 1000f;
        }

        static void Stop(string why)
        {
            if (root != null && root.gameObject.activeSelf) root.gameObject.SetActive(false);
            if (Running || Grid) SnowRoof.Stop();
            Running = false; Grid = false;
            State = why;
        }

        // A set's flakes scattered through its box, falling
        static void Begin(Set s, Vector3 c, string what)
        {
            Release(s);      // (a reload binds the pack again: the last walk's textures go)
            s.posA = Texture(s, what + " places A"); s.posB = Texture(s, what + " places B"); s.velA = Texture(s, what + " speeds A"); s.velB = Texture(s, what + " speeds B");
            SetBox(s, c, 0f, Vector3.zero, 1f, 0f, 0f);
            Graphics.Blit(s.posB, s.posA, s.sim, 2);      // scattered through the box
            Graphics.Blit(s.velB, s.velA, s.sim, 3);      // falling
            s.draw.SetTexture("_FlakePos", s.posA); s.draw.SetTexture("_FlakeVel", s.velA);
            s.started = true; s.on = -1;
        }

        // A step of a set's flakes: the speeds, then the places by the new speeds
        static void Simulate(Set s)
        {
            s.sim.SetTexture("_FlakePos", s.posA); s.sim.SetTexture("_FlakeVel", s.velA);
            Graphics.Blit(s.velA, s.velB, s.sim, 0);
            s.sim.SetTexture("_FlakeVel", s.velB);
            Graphics.Blit(s.posA, s.posB, s.sim, 1);
            RenderTexture p = s.posA; s.posA = s.posB; s.posB = p;
            RenderTexture v = s.velA; s.velA = s.velB; s.velB = v;
            s.draw.SetTexture("_FlakePos", s.posA); s.draw.SetTexture("_FlakeVel", s.velA);
        }

        static void Show(Set s, int mask)
        {
            if (mask == s.on) return;
            for (int i = 0; i < s.meshes.Length; i++)
            {
                bool want = (mask & (1 << i)) != 0;
                if (s.meshes[i] != null && s.meshes[i].activeSelf != want) s.meshes[i].SetActive(want);
            }
            s.on = mask;
        }

        static float Towards(float value, float want, float step) => value < want ? Math.Min(want, value + step) : Math.Max(want, value - step);

        // the eddies' six waves (BwmFlakes.hlsl's BwmFlakeTurbulence: the same numbers): across the ground, and how fast each turns
        static readonly double[] waveX = { 0.71, -0.43, 0.58, 2.3, 1.6, -2.2 }, waveZ = { -0.37, 0.62, 0.88, 1.9, -2.1, 2.6 }, waveTurn = { 0.31, -0.27, 0.23, 0.9, 1.1, -0.8 };
        static readonly float[] phase = new float[6];

        static void Step(Camera cam, float dt)
        {
            Vector3 c = cam.transform.position;
            float cx = c.x, cy = c.y, cz = c.z;
            if (!near.started)
            {
                if (!SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBFloat)) throw new InvalidOperationException("this graphics card has no float render textures");
                near.half = Half; near.below = Below; near.above = Above; near.roofs = false; belowNow = Below;
                Begin(near, c, "near");
                haveCam = false;
                Plugin.L.LogInfo("Winter Walk: falling snow simulated on the graphics card (" + (W * H) + " flakes at most" + (farSet.sim != null ? ", " + (FarW * FarH) + " of far snow" : "") + (packNew ? "" : "; the island's pack is from before 2026-12-21: no far snow, no snow under roofs") + ")");
            }
            bool farHere = farSet.sim != null && farSet.draw != null && !FarOff;
            if (farHere && !farSet.started)
            {
                farSet.half = FarHalf; farSet.below = FarBelow; farSet.above = FarAbove; farSet.roofs = false;
                Begin(farSet, c, "far");
            }
            // the camera's own speed (the streaks are the flakes' speed less it); a jump of 5 m is a teleport, not a speed
            bool jumped = false;
            if (haveCam && dt > 0f)
            {
                float dx = cx - lastCam.x, dy = cy - lastCam.y, dz = cz - lastCam.z;
                if (dx * dx + dy * dy + dz * dz > 25f) { camVel = Vector3.zero; jumped = true; }
                else
                {
                    float k = 1f - (float)Math.Exp(-dt / 0.08f);
                    camVel = new Vector3(camVel.x + (dx / dt - camVel.x) * k, camVel.y + (dy / dt - camVel.y) * k, camVel.z + (dz / dt - camVel.z) * k);
                }
            }
            lastCam = c; haveCam = true;

            // what is over and under the snow (SnowRoof): flakes land on it. Without the grid (an older pack, off, or it could
            // not be made) no snow falls under any roof, as before.
            bool grid = packNew && SnowRoof.Tick(c, camVel, Time.unscaledDeltaTime);
            if (!packNew && Grid) SnowRoof.Stop();
            Grid = grid;
            if (jumped)
            {
                // put somewhere else: nothing is known of the new place for a moment (MineDriver looks four times a second, the
                // grid fills in a second): no snow until it is, rather than a room full of it
                SnowRoof.Teleported();
                holdUntil = Time.unscaledTime + 0.3f;
                near.shown = 0f; farSet.shown = 0f; farShown = 0f;
            }
            bool sheltered = MineDriver.Sheltered, held = Time.unscaledTime < holdUntil;
            bool roofed = MineDriver.RoofRays >= 4 && !MineDriver.NoRoofs;
            float want = grid ? (MineDriver.Enclosed || held || (roofed && SnowRoof.Filling) ? 0f : 1f) : (sheltered ? 0f : 1f);
            // the snow comes and goes over 40 m at the island's edge
            float outside = Math.Max(Math.Max(Dresser.X0 - cx, cx - Dresser.X1), Math.Max(Math.Max(Dresser.Z0 - cz, cz - Dresser.Z1), 0f));
            float rim = outside <= 55f ? 1f : outside >= 95f ? 0f : (95f - outside) / 40f;
            rim = rim * rim * (3f - 2f * rim);
            float fade = Time.unscaledDeltaTime * 2.5f;
            near.shown = Towards(near.shown, want * rim, fade);
            // (the far snow asks no grid: under a roof it would fall through the hangar's floor 30 m off, down the bridge)
            farShown = Towards(farShown, sheltered || held ? 0f : rim, fade);
            farSet.shown = farShown;

            // how much snow: the island's own weather, and the hour's (WeatherDriver.Fall: the evening's heavy fall, showers)
            float blizzard = WeatherDriver.Blizzard, kind = WeatherDriver.Kind;
            float snowing = Math.Max(Math.Max(SnowClimate.Snowing, blizzard), WeatherDriver.Fall);
            float ordinary = Ordinary * (1f - 0.4f * Math.Max(0f, -kind));      // (the midday's crystals are a thinner fall)
            float share = Math.Min(1f, ordinary + (1f - ordinary) * snowing);
            int level = QualitySettings.GetQualityLevel(), effects = Plugin.EffectsQuality != null ? Plugin.EffectsQuality.Value : 2;
            int byWeather = TestCount >= 0 ? Math.Min(TestCount, W * H) : (int)(W * H * share);
            // fewer on the game's lower settings and the effects' lower quality (each flake is four corners lit one by one)
            if (TestCount < 0)
            {
                float most = level <= 1 || effects <= 1 ? 0.25f : level == 2 ? 0.5f : 1f;
                // (but a storm on the game's Low and Medium keeps half: with a quarter of the flakes, each smaller and streaked, a
                // blizzard put less snow on the screen than calm air. The player's own SnowEffectsQuality keeps its cut.)
                if (effects > 1 && most < 0.5f) most += (0.5f - most) * Math.Min(1f, blizzard * 1.5f);
                if (byWeather > (int)(W * H * most)) byWeather = (int)(W * H * most);
            }
            count = near.shown <= 0f ? 0 : byWeather;
            int farCount = 0;
            if (farHere && farShown > 0f && effects > 1 && level > 1)
                farCount = TestCount >= 0 ? Math.Min(TestCount, FarW * FarH) : (int)(FarW * FarH * share * Math.Max(0f, Math.Min(1f, FarShare)) * (level == 2 ? 0.5f : 1f));
            // the spindrift's grains: the last flakes, while it blows over ground the grid knows
            float drift = grid && !DriftOff && near.shown > 0f ? Math.Max(0f, Math.Min(1f, Drift)) : 0f;
            int grains = drift > 0.01f ? (int)(Grains * Math.Max(0f, Math.Min(1f, DriftGrains)) * (level <= 1 || effects <= 1 ? 0.4f : 1f)) : 0;
            int firstGrain = W * H - Grains;

            // the box: down to the lowest ground the grid knows round the camera (a slope, a lift, a cliff's edge)
            float below = Below;
            if (grid && SnowRoof.Deep) below = Math.Max(Below, BelowMost);
            else if (grid && SnowRoof.Lowest < 1e9f) below = Math.Max(Below, Math.Min(BelowMost, cy - SnowRoof.Lowest + 1f));
            belowNow += (below - belowNow) * Math.Min(1f, dt * 2f);
            near.half = Half; near.below = belowNow; near.above = Above; near.roofs = grid;
            farSet.half = FarHalf; farSet.below = FarBelow; farSet.above = FarAbove; farSet.roofs = false;

            // the wind: WeatherDriver's, one for everything that is blown (down the prevailing (1, -1), gusting as the fronts pass)
            clock += dt;
            float step = Math.Min(dt, 0.1f);
            WeatherDriver.Blow(c, step);
            float speed = WeatherDriver.WindSpeed;
            float gust = WeatherDriver.GustNow;
            Vector3 wind = WeatherDriver.WindMean;
            WindNow = wind * gust;

            if (count > 0)
            {
                // the eddies' phases: each wave's turning less how far the air has been carried along it, within one turn
                double carriedX = WeatherDriver.CarriedX * EddyCarry, carriedZ = WeatherDriver.CarriedZ * EddyCarry;
                for (int n = 0; n < 6; n++)
                {
                    double ph = waveTurn[n] * clock - (waveX[n] * carriedX + waveZ[n] * carriedZ);
                    phase[n] = (float)(ph - 2.0 * Math.PI * Math.Floor(ph / (2.0 * Math.PI)));
                }
                phaseBig = new Vector4(phase[0], phase[1], phase[2], 0f); phaseSmall = new Vector4(phase[3], phase[4], phase[5], 0f);
                SetBox(near, c, dt, wind, gust, blizzard, kind);
                SetBodies(c);
                near.sim.SetVector("_SimDrift", new Vector4(drift, firstGrain, grains, 0f));
                near.sim.SetVector("_SimHat", new Vector4(cx, cz, grid ? SnowRoof.HatY : -10000f, SnowRoof.HatReach * SnowRoof.HatReach));
                near.sim.SetVector("_SimHatDir", SnowRoof.HatDir);
                Simulate(near);
            }
            if (farCount > 0)
            {
                SetBox(farSet, c, dt, wind, gust, blizzard, kind);      // (no players, no roofs, no grains: its material is never told of any)
                Simulate(farSet);
            }

            float hh = (Above + belowNow) * 0.5f, boxY = cy + (Above - belowNow) * 0.5f;
            float opacity = Opacity * (1f + StormOpacity * blizzard);      // (a storm's flakes are streaks: more opaque, or the storm is thinner than calm air)
            float night = WeatherDriver.Night;
            // the lamps' balls of snow: as thick as the simulated snow (a cube of 2 HaloRadius against the box)
            bool lit = packNew && halo != null && !HaloOff && night > 0.01f && rim > 0f && effects > 0;
            float cube = 2f * Math.Max(1f, HaloRadius);
            int haloCount = lit ? (int)Math.Min(HaloEach, byWeather * (double)(cube * cube * cube) / (4.0 * Half * Half * (Above + belowNow))) : 0;
            near.draw.SetVector("_FlakeInfo", new Vector4(W, count, Half, Shutter));
            near.draw.SetVector("_FlakeCam", new Vector4(camVel.x, camVel.y, camVel.z, near.shown));
            near.draw.SetVector("_FlakeLook", new Vector4(kind, opacity, NearFade, blizzard));
            near.draw.SetVector("_FlakeBox", new Vector4(cx, boxY, cz, hh));
            near.draw.SetVector("_FlakeSize", new Vector4(Size, SizeFar, SizeFrom, Blur));
            near.draw.SetVector("_FlakeLamp", new Vector4(LampGain, GlowGain, RealGain, night));
            near.draw.SetVector("_FlakeTune", new Vector4(Plates, Glitter, FrontThick, Speck));
            near.draw.SetVector("_FlakeFar", Vector4.zero);
            near.draw.SetVector("_FlakeDrift", new Vector4(drift, firstGrain, grains, 0f));
            near.draw.SetVector("_FlakeHalo", new Vector4(haloCount, Math.Max(1f, HaloRadius), lit ? Math.Max(0f, Math.Min(1f, HaloShow)) * rim : 0f, HaloGain));
            near.draw.SetVector("_FlakeHaloAir", new Vector4((float)(WeatherDriver.CarriedX - cube * Math.Floor(WeatherDriver.CarriedX / cube)), 0f, (float)(WeatherDriver.CarriedZ - cube * Math.Floor(WeatherDriver.CarriedZ / cube)), 0f));
            if (farHere && farSet.started)
            {
                farSet.draw.SetVector("_FlakeInfo", new Vector4(FarW, farCount, FarHalf, Shutter));
                farSet.draw.SetVector("_FlakeCam", new Vector4(camVel.x, camVel.y, camVel.z, farShown));
                farSet.draw.SetVector("_FlakeLook", new Vector4(kind, opacity, NearFade, blizzard));
                farSet.draw.SetVector("_FlakeBox", new Vector4(cx, cy + (FarAbove - FarBelow) * 0.5f, cz, (FarAbove + FarBelow) * 0.5f));
                farSet.draw.SetVector("_FlakeSize", new Vector4(Size, SizeFar, SizeFrom, Blur));
                farSet.draw.SetVector("_FlakeLamp", Vector4.zero);
                farSet.draw.SetVector("_FlakeTune", new Vector4(0f, Glitter, FrontThick, 1f));
                farSet.draw.SetVector("_FlakeFar", new Vector4(1f, Half, hh, FarGain));
                farSet.draw.SetVector("_FlakeFarBox", new Vector4(cx, boxY, cz, 0f));
                farSet.draw.SetVector("_FlakeDrift", Vector4.zero);
                farSet.draw.SetVector("_FlakeHalo", Vector4.zero);
            }
            // a storm's haze: the snow too fine and too many to draw, paler inside the fronts (none in calm weather, where the
            // game's own fog does as much; none on the game's Very Low and Low)
            float beta = Math.Max(0f, HazeCalm + (HazeStorm - HazeCalm) * blizzard * blizzard);
            bool hazy = packNew && haze != null && hazeMaterial != null && !HazeOff && level > 1 && effects > 0 && beta * 100f * farShown >= 0.01f;
            if (hazy) hazeMaterial.SetVector("_HazeLook", new Vector4(0f, beta, farShown, blizzard));
            if (haze != null && hazy != hazeOn) { haze.SetActive(hazy); hazeOn = hazy; }
            if (halo != null && lit != haloOn) { halo.SetActive(lit); haloOn = lit; }

            root.position = c;      // (the meshes' bounds go with the camera; the vertex shader places every flake)
            int meshes = (count + PerMesh - 1) / PerMesh;
            int mask = (1 << meshes) - 1;
            if (grains > 0) mask |= 3 << (Meshes - 2);      // (the grains are the last two meshes' flakes, whatever the count)
            Show(near, mask);
            int farMeshes = (farCount + PerMesh - 1) / PerMesh;
            Show(farSet, (1 << farMeshes) - 1);
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            Running = true;
            if (Time.unscaledTime >= nextState)
            {
                nextState = Time.unscaledTime + 0.5f;
                State = "running: " + count + " flakes (" + meshes + " meshes), " + farCount + " far, " + (lit ? haloCount + " in each lamp's light" : "no lamps' balls") + ", " + (grains > 0 ? grains + " grains of spindrift (" + drift.ToString("0.00") + ")" : "no spindrift")
                    + (hazy ? ", haze " + beta.ToString("0.0000") : "") + "; snowing " + snowing.ToString("0.00") + " (the hour's fall " + WeatherDriver.Fall.ToString("0.00") + ", kind " + kind.ToString("0.00") + "), wind " + (speed * gust).ToString("0.0") + " m/s, shown " + near.shown.ToString("0.00") + " (far " + farShown.ToString("0.00") + ")"
                    + "; " + (grid ? "roofs: " + SnowRoof.State : packNew ? "no roof grid: " + SnowRoof.State : "an older pack: no roof grid") + "; box " + belowNow.ToString("0.0") + " m down; " + Bodies + " players in it; " + StepMs.ToString("0.000") + " ms here";
            }
        }

        // The nearest eight players (SnowCoat knows them): flakes land on them and they push the air
        public static bool NoBodies;
        static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector4> bodyAt, bodyVel;
        static int idBodies, idBodyVel, idBodyCount;
        internal static int Bodies;
        static void SetBodies(Vector3 c)
        {
            if (bodyAt == null)
            {
                bodyAt = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector4>(8); bodyVel = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector4>(8);
                idBodies = Shader.PropertyToID("_SimBodies"); idBodyVel = Shader.PropertyToID("_SimBodyVel"); idBodyCount = Shader.PropertyToID("_SimBodyCount");
            }
            int n = NoBodies ? 0 : SnowCoat.Nearest(c, Half + 2f, bodyAt, bodyVel);
            if (n > 0) { near.sim.SetVectorArray(idBodies, bodyAt); near.sim.SetVectorArray(idBodyVel, bodyVel); }
            near.sim.SetFloat(idBodyCount, n);
            Bodies = n;
        }

        static void SetBox(Set s, Vector3 c, float dt, Vector3 wind, float gust, float blizzard, float kind)
        {
            float hh = (s.above + s.below) * 0.5f;
            s.sim.SetVector("_SimInfo", new Vector4(s.w, Math.Min(dt, 0.1f), (float)clock, 1f));
            s.sim.SetVector("_SimBox", new Vector4(c.x, c.y + (s.above - s.below) * 0.5f, c.z, s.half));
            s.sim.SetVector("_SimBoxY", new Vector4(hh, WeatherDriver.Gustiness, s.roofs ? 1f : 0f, 0f));
            s.sim.SetVector("_SimAir", new Vector4(wind.x, wind.y, wind.z, Eddies + StormEddies * blizzard));
            s.sim.SetVector("_SimFlake", new Vector4(blizzard, Flutter, kind, gust));
            s.sim.SetVector("_SimPhaseBig", phaseBig); s.sim.SetVector("_SimPhaseSmall", phaseSmall);
        }

        // IsleLamps: does this lamp hang under a roof (the bridge's ridge lamps, a station's shelter lamp)? 1: no ball of snow
        // falls through its light; 0: the sky is open over it. Four rays up from a ring 1.5 m round it, a roof at three or
        // more (a porch lamp under its eave meets two); looked at once a walk for each lamp, when the packs are there.
        static readonly Dictionary<long, float> lampRoofed = new Dictionary<long, float>();
        static int lampGeneration = -1;
        internal static float LampRoofed(float x, float y, float z)
        {
            try
            {
                if (WalkRuntime.Generation != lampGeneration) { lampRoofed.Clear(); lampGeneration = WalkRuntime.Generation; }
                long key = ((long)(int)Math.Floor(x * 4f) << 32) ^ (uint)(int)Math.Floor(z * 4f);
                if (lampRoofed.TryGetValue(key, out float roofed)) return roofed;
                if (WalkRuntime.Stage == WalkRuntime.Phase.Outside || WalkRuntime.Stage == WalkRuntime.Phase.WaitingForPacks) return 0f;      // (nothing to meet yet: asked again)
                int met = 0;
                for (int i = 0; i < 4; i++)
                {
                    float ox = i == 0 ? 1.5f : i == 1 ? -1.5f : 0f, oz = i == 2 ? 1.5f : i == 3 ? -1.5f : 0f;
                    foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(x + ox, y + 0.3f, z + oz), Vector3.up, 8f, 1 << 10, QueryTriggerInteraction.Ignore))
                    {
                        Collider col = hit.collider;
                        if (col == null || col.transform.root.name == "Winter Dressing") continue;
                        met++;
                        break;
                    }
                }
                roofed = met >= 3 ? 1f : 0f;
                lampRoofed[key] = roofed;
                return roofed;
            }
            catch (Exception) { return 0f; }
        }
    }
}
