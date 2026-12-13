// Winter Walk: falling snow, simulated on the graphics card (2026-12-13; the user: "do another pass on the snow to make it
// even realistic by adding actual simulated particle effects for snow in the players' viewports").
//
// Until then the snow fell as a stock particle system of the island's pack ("Snowfall", and "Blizzard Snowfall" in a
// storm): 9,000 soft discs of 3 to 7.5 cm, ten times a flake's size, the same however hard it snowed. Now up to 131,072
// flakes live in a box round the camera (Half each way across, from Below under it to Above over it), each a texel of two
// float textures (its place and its speed) that BWM/SnowSim moves a step every frame: it falls at its own speed through
// the air, takes up the air's speed in its own time (the wind from the north-west, gusting and veering, and eddies that
// carry flakes round without gathering them), and flutters. A flake that leaves the box comes back in at the other side
// (from the floor to the top, somewhere new), so moving through the snow never empties it. BWM/SnowFall draws each as
// itself (BwmFlakes.hlsl): one to four millimetres, a few clumps to a centimetre, a streak as long as it crosses the view
// while the eye's "shutter" is open, lit by the sun and the sky (and the lamps at night), flashing as it tumbles.
// How many show follows the island's own weather (SnowClimate.Snowing, the blizzard): Ordinary of them always (it is
// always snowing a little on the Winter Isle, as it was), all of them in a storm. Under a roof, in a tunnel or a room
// (MineDriver.Sheltered) the snow fades away. Every PC runs its own; nothing is sent. The particle snowfall stays in the
// pack, switched off while this runs, and comes back if this cannot run here.
using System;
using UnityEngine;

namespace WinterWalk
{
    public static class SnowFall
    {
        const int W = 512, H = 256, PerMesh = 16384, Meshes = 8;      // (the island's pack carries 8 meshes of 16,384 flakes)

        // ---- live ----
        public static bool Off;                   // the particle snowfall instead
        public static float Size = 1.8f, SizeFar = 7f, SizeFrom = 6f;      // the flakes' size against their real one, near the eye and from SizeFrom metres on
        public static float Blur = 1.5f;          // how much a flake right before the eye grows out of focus
        public static float Opacity = 0.9f;
        public static float Shutter = 1f / 60f;   // seconds a flake's streak is
        public static float NearFade = 0.35f;     // metres from the eye in which a flake fades out
        public static float Ordinary = 0.35f;     // the share of the flakes falling whenever it is not snowing harder
        public static float Wind = 1.2f, StormWind = 13f;          // m/s: the wind, and what a full blizzard adds
        public static float Eddies = 0.45f, StormEddies = 2.4f;    // m/s: the eddies' strength
        public static float Flutter = 1f;
        public static float Half = 12f, Below = 3f, Above = 13f;   // the box round the camera (m)
        public static int TestCount = -1;         // for tests: this many flakes, whatever the weather (-1: by the weather)
        public static string State = "not started";
        public static float StepMs;               // the last frame's simulation, on this side (the graphics card's own time is not counted)
        internal static bool Running;             // the particle snowfall stays off meanwhile (MineDriver, WeatherDriver)
        internal static Vector3 WindNow = new Vector3(0.94f, 0f, -0.33f) * 1.2f;      // the air's speed now (m/s; from the north-west): SnowCoat plasters the windward side

        static Transform root;
        static readonly GameObject[] flakes = new GameObject[Meshes];
        static Material sim, draw;
        static RenderTexture posA, posB, velA, velB;
        static bool started, failed;
        static float nextBind, shown, clock, nextState;
        static Vector3 lastCam, camVel;
        static bool haveCam;
        static int meshesOn = -1, count;

        static bool Bind()
        {
            if (root != null && sim != null && draw != null) return true;
            root = null; sim = null; draw = null; started = false; meshesOn = -1;
            if (Time.unscaledTime < nextBind) return false;
            nextBind = Time.unscaledTime + 3f;
            Transform t = WalkRuntime.PackChild("Snow Fall Sim");
            if (t == null) { State = "waiting for the island's pack"; return false; }
            Transform m = t.Find("Snow Sim Material");
            sim = m != null ? m.GetComponent<MeshRenderer>().sharedMaterial : null;
            for (int i = 0; i < Meshes; i++)
            {
                Transform f = t.Find("Snow Flakes " + i);
                flakes[i] = f != null ? f.gameObject : null;
                if (f != null && draw == null) draw = f.GetComponent<MeshRenderer>().sharedMaterial;
            }
            if (sim == null || draw == null || flakes[Meshes - 1] == null) { State = "the island's pack has the falling snow only in part"; return false; }
            root = t;
            return true;
        }

        static void Release()
        {
            foreach (RenderTexture rt in new[] { posA, posB, velA, velB })
                if (rt != null) { rt.Release(); UnityEngine.Object.Destroy(rt); }
            posA = posB = velA = velB = null;
        }

        static RenderTexture Texture(string name)
        {
            var rt = new RenderTexture(W, H, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            rt.name = "Winter Walk snowflakes " + name;
            rt.filterMode = FilterMode.Point;
            rt.wrapMode = TextureWrapMode.Clamp;
            rt.useMipMap = false;
            rt.hideFlags = HideFlags.HideAndDontSave;
            if (!rt.Create()) throw new InvalidOperationException("a float render texture could not be made");
            return rt;
        }

        // Every frame, from SnowTrails ('near': the camera is on or near the island)
        internal static void Tick(Camera cam, bool near)
        {
            if (Off || failed || cam == null || !near) { Stop(Off ? "off" : failed ? State : "away from the island"); return; }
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
            Running = false;
            State = why;
        }

        static void Step(Camera cam, float dt)
        {
            Vector3 c = cam.transform.position;
            if (!started)
            {
                if (!SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBFloat)) throw new InvalidOperationException("this graphics card has no float render textures");
                Release();      // (a reload binds the pack again: the last walk's textures go)
                posA = Texture("places A"); posB = Texture("places B"); velA = Texture("speeds A"); velB = Texture("speeds B");
                SetBox(c, 0f, Vector3.zero, 1f, 0f);
                Graphics.Blit(posB, posA, sim, 2);      // scattered through the box
                Graphics.Blit(velB, velA, sim, 3);      // falling
                started = true;
                haveCam = false;
                Plugin.L.LogInfo("Winter Walk: falling snow simulated on the graphics card (" + (W * H) + " flakes at most)");
            }
            // the camera's own speed (the streaks are the flakes' speed less it); a jump of 5 m is a teleport, not a speed
            if (haveCam && dt > 0f)
            {
                float dx = c.x - lastCam.x, dy = c.y - lastCam.y, dz = c.z - lastCam.z;
                if (dx * dx + dy * dy + dz * dz > 25f) camVel = Vector3.zero;
                else
                {
                    float k = 1f - (float)Math.Exp(-dt / 0.08f);
                    camVel = new Vector3(camVel.x + (dx / dt - camVel.x) * k, camVel.y + (dy / dt - camVel.y) * k, camVel.z + (dz / dt - camVel.z) * k);
                }
            }
            lastCam = c; haveCam = true;

            // how much snow: the island's own weather; none under a roof (faded over a fraction of a second)
            float want = MineDriver.Sheltered ? 0f : 1f;
            float fade = Time.unscaledDeltaTime * 2.5f;
            shown = shown < want ? Math.Min(want, shown + fade) : Math.Max(want, shown - fade);
            float blizzard = WeatherDriver.Blizzard;
            float snowing = Math.Max(SnowClimate.Snowing, blizzard);
            count = TestCount >= 0 ? Math.Min(TestCount, W * H) : (int)(W * H * Math.Min(1f, Ordinary + (1f - Ordinary) * snowing));
            // fewer on the game's lower settings and the effects' lower quality (each flake is four corners lit one by one)
            if (TestCount < 0)
            {
                int level = QualitySettings.GetQualityLevel(), effects = Plugin.EffectsQuality != null ? Plugin.EffectsQuality.Value : 2;
                float most = level <= 1 || effects <= 1 ? 0.25f : level == 2 ? 0.5f : 1f;
                if (count > (int)(W * H * most)) count = (int)(W * H * most);
            }
            if (shown <= 0f) count = 0;

            // the wind: from the north-west, gusting and veering a little
            clock += dt;
            float speed = Wind + StormWind * blizzard;
            float gust = 1f + 0.9f * (Mathf.PerlinNoise(clock * 0.23f, 3.1f) - 0.5f) + 0.5f * (Mathf.PerlinNoise(clock * 1.1f, 7.7f) - 0.5f);
            float veer = (Mathf.PerlinNoise(clock * 0.07f, 11.3f) - 0.5f) * 0.6f - 0.34f;
            Vector3 wind = new Vector3((float)Math.Cos(veer) * speed, 0f, (float)Math.Sin(veer) * speed);
            WindNow = wind * gust;

            if (count > 0)
            {
                SetBox(c, dt, wind, gust, blizzard);
                SetBodies(c);
                sim.SetTexture("_FlakePos", posA); sim.SetTexture("_FlakeVel", velA);
                Graphics.Blit(velA, velB, sim, 0);      // the speeds
                sim.SetTexture("_FlakeVel", velB);
                Graphics.Blit(posA, posB, sim, 1);      // the places, by the new speeds
                RenderTexture p = posA; posA = posB; posB = p;
                RenderTexture v = velA; velA = velB; velB = v;
                draw.SetTexture("_FlakePos", posA); draw.SetTexture("_FlakeVel", velA);
            }
            float hh = (Above + Below) * 0.5f;
            draw.SetVector("_FlakeInfo", new Vector4(W, count, Half, Shutter));
            draw.SetVector("_FlakeCam", new Vector4(camVel.x, camVel.y, camVel.z, shown));
            draw.SetVector("_FlakeLook", new Vector4(Size, Opacity, NearFade, blizzard));
            draw.SetVector("_FlakeBox", new Vector4(c.x, c.y + (Above - Below) * 0.5f, c.z, hh));
            draw.SetVector("_FlakeSize", new Vector4(Size, SizeFar, SizeFrom, Blur));
            root.position = c;      // (the meshes' bounds go with the camera; the vertex shader places every flake)
            int meshes = (count + PerMesh - 1) / PerMesh;
            if (meshes != meshesOn)
            {
                for (int i = 0; i < Meshes; i++) if (flakes[i] != null && flakes[i].activeSelf != i < meshes) flakes[i].SetActive(i < meshes);
                meshesOn = meshes;
            }
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            Running = true;
            if (Time.unscaledTime >= nextState)
            {
                nextState = Time.unscaledTime + 0.5f;
                State = "running: " + count + " flakes (" + meshes + " meshes), snowing " + snowing.ToString("0.00") + ", wind " + (speed * gust).ToString("0.0") + " m/s, shown " + shown.ToString("0.00") + "; " + Bodies + " players in it; " + StepMs.ToString("0.000") + " ms here";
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
            if (n > 0) { sim.SetVectorArray(idBodies, bodyAt); sim.SetVectorArray(idBodyVel, bodyVel); }
            sim.SetFloat(idBodyCount, n);
            Bodies = n;
        }

        static void SetBox(Vector3 c, float dt, Vector3 wind, float gust, float blizzard)
        {
            float hh = (Above + Below) * 0.5f;
            sim.SetVector("_SimInfo", new Vector4(W, Math.Min(dt, 0.1f), clock, 0f));
            sim.SetVector("_SimBox", new Vector4(c.x, c.y + (Above - Below) * 0.5f, c.z, Half));
            sim.SetVector("_SimBoxY", new Vector4(hh, 0f, 0f, 0f));
            sim.SetVector("_SimAir", new Vector4(wind.x, wind.y, wind.z, Eddies + StormEddies * blizzard));
            sim.SetVector("_SimFlake", new Vector4(blizzard, Flutter, 0f, gust));
        }
    }
}
