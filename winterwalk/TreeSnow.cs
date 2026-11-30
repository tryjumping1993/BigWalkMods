// Winter Walk: the snow in the firs' crowns, and its falling (docs/winter-isle-snow-plan.md, stage 4, reworked
// 2026-11-30: the user, of the old random puffs, "snow should melt and fall off trees dynamically").
//
// How full the crowns are goes by the weather (SnowClimate's canopy: snowfall loads them, the sun empties them), and
// each fir's boughs are divided into clumps that let go one by one as the load falls past each clump's own point, or by
// turns under falling snow: the fir shader draws that (BwmCanopy.hlsl: the snow thinning, going, the bough springing
// up), the same on every PC with nothing kept or sent for any tree. This driver gives the shader the crowns' numbers,
// works the same rule out for the firs near the camera, and where a bough lets go drops its snow from there: lumps that
// fall, burst where they land and lie a while, with powder off the bough; and in a thaw, drops of meltwater.
// The firs come from the island's dressing list and their sprays from WinterIsle.boughs (both written by the island's
// build); the lumps' meshes are in the island's pack ("Snow Effects"). Config SnowEffectsQuality 0 draws the crowns'
// snow but drops nothing.
//
// Tests (the companion): get?path=WinterWalk.TreeSnow.State ; set ...TestDrop=3 (three low clumps on the camera's side
// drop from the fir nearest TestX, TestZ, or from the one ahead, whatever they hold) ; set ...Off=true (the shaders
// draw the authored winter) ; the weather: SnowClimate.ForceSun, SnowClimate.Rate, WeatherDriver.ForceBlizzard.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering;

namespace WinterWalk
{
    public class TreeSnow : MonoBehaviour
    {
        public TreeSnow(IntPtr ptr) : base(ptr) { }

        public static float Reach = 40f;           // metres from the camera
        public static float Check = 0.2f;          // seconds between looks at what has let go
        public static int MostFalling = 220, MostLying = 200, MostDrips = 128;
        public static float DripsPerTree = 10f;   // a second, from a fir nearby in a quick thaw
        public static float LieSeconds = 24f;
        public static bool Off;
        public static int TestDrop;
        public static float TestX, TestZ;          // for tests: TestDrop takes the firs nearest here (0, 0: those ahead)
        public static string State = "not started";
        public static string Last = "";             // the last drop (tests)
        public static string LastLanded = "";       // where the last lump landed (tests)
        public static int Drops, Landed, Drips;

        // ---- the firs and their sprays ----
        struct Fir
        {
            public float x, y, z, scale;
            public float xx, xy, xz, yx, yy, yz, zx, zy, zz;      // its turn, as a matrix (rows)
            public int model; public byte band; public bool banded;
        }
        struct Spray { public float x, y, z, length; }
        sealed class Rank { public int clump, rank; public Spray[] sprays; }
        static Fir[] firs;
        static Rank[][] models;                    // by model: its clumps' ranks of sprays
        static Dictionary<long, List<int>> grid;   // 16 m squares
        static volatile int loadState;             // 0 not asked, 1 reading, 2 read, 3 failed
        static string loadError = "";
        const float Square = 16f;
        const int Sectors = 5;                     // (Kit.FirSectors)
        static long Cell(int i, int j) => ((long)i << 32) ^ (uint)j;

        static void Load(string folder)
        {
            try
            {
                var inv = CultureInfo.InvariantCulture;
                float F(string s) => float.Parse(s, NumberStyles.Float, inv);
                // the sprays: model, clump code, x, y, z, length
                var byModel = new Dictionary<int, SortedDictionary<int, List<Spray>>>();
                int most = -1;
                foreach (string line in File.ReadLines(Path.Combine(folder, "WinterIsle.boughs")))
                {
                    if (line.Length == 0 || line[0] == '#') continue;
                    string[] f = line.Split('\t');
                    if (f.Length < 6) continue;
                    int m = int.Parse(f[0], inv), code = int.Parse(f[1], inv);
                    if (!byModel.TryGetValue(m, out var codes)) byModel[m] = codes = new SortedDictionary<int, List<Spray>>();
                    if (!codes.TryGetValue(code, out var list)) codes[code] = list = new List<Spray>();
                    list.Add(new Spray { x = F(f[2]), y = F(f[3]), z = F(f[4]), length = F(f[5]) });
                    if (m > most) most = m;
                }
                var ranks = new Rank[most + 1][];
                foreach (var kv in byModel)
                {
                    var all = new List<Rank>();
                    foreach (var c in kv.Value) all.Add(new Rank { clump = (c.Key - 1) >> 2, rank = (c.Key - 1) & 3, sprays = c.Value.ToArray() });
                    ranks[kv.Key] = all.ToArray();
                }
                // the firs: kind, x, y, z, yaw, pitch, roll, scale
                var trees = new List<Fir>();
                foreach (string line in File.ReadLines(Path.Combine(folder, "WinterIsle.dressing")))
                {
                    if (!line.StartsWith("fir:", StringComparison.Ordinal)) continue;
                    string[] f = line.Split('\t');
                    if (f.Length < 8) continue;
                    int m = int.Parse(f[0].Substring(4), inv);
                    if (m < 0 || m >= ranks.Length || ranks[m] == null) continue;      // a birch: no snow of its own to drop
                    var t = new Fir { x = F(f[1]), y = F(f[2]), z = F(f[3]), scale = F(f[7]), model = m };
                    // Unity's Euler: roll about z first, then pitch about x, then yaw about y
                    double yaw = F(f[4]) * Math.PI / 180.0, pitch = F(f[5]) * Math.PI / 180.0, roll = F(f[6]) * Math.PI / 180.0;
                    double cy = Math.Cos(yaw), sy = Math.Sin(yaw), cp = Math.Cos(pitch), sp = Math.Sin(pitch), cr = Math.Cos(roll), sr = Math.Sin(roll);
                    t.xx = (float)(cy * cr + sy * sp * sr); t.xy = (float)(-cy * sr + sy * sp * cr); t.xz = (float)(sy * cp);
                    t.yx = (float)(cp * sr); t.yy = (float)(cp * cr); t.yz = (float)(-sp);
                    t.zx = (float)(-sy * cr + cy * sp * sr); t.zy = (float)(sy * sr + cy * sp * cr); t.zz = (float)(cy * cp);
                    trees.Add(t);
                }
                var g = new Dictionary<long, List<int>>();
                for (int i = 0; i < trees.Count; i++)
                {
                    long key = Cell((int)Math.Floor(trees[i].x / Square), (int)Math.Floor(trees[i].z / Square));
                    if (!g.TryGetValue(key, out List<int> list)) g[key] = list = new List<int>();
                    list.Add(i);
                }
                firs = trees.ToArray(); models = ranks; grid = g;
                loadState = 2;
            }
            catch (Exception e) { loadError = e.GetType().Name + ": " + e.Message; loadState = 3; }
        }

        // ---- a clump's own point (BwmCanopy.hlsl: a change there must be made here) ----
        static uint Mix(uint x)
        {
            unchecked
            {
                x ^= x >> 16; x *= 0x7feb352du;
                x ^= x >> 15; x *= 0x846ca68bu;
                x ^= x >> 16;
                return x;
            }
        }
        static float Unit(uint x) => (x >> 8) * (1f / 16777216f);
        static void Point(in Fir t, int clump, int rank, out float hold, out float phase)
        {
            int sector = clump % Sectors, tier = clump / Sectors;
            int ix = (int)Math.Floor(t.x * 4.0f), iz = (int)Math.Floor(t.z * 4.0f);
            uint seed;
            unchecked { seed = Mix(((uint)ix * 73856093u) ^ ((uint)iz * 19349663u) ^ ((uint)clump * 83492791u)); }
            float angle = (sector + 0.5f) * (6.2831853f / 5f);
            float ox = (float)Math.Cos(angle), oz = (float)Math.Sin(angle);
            float wx = t.xx * ox + t.xz * oz, wy = t.yx * ox + t.yz * oz, wz = t.zx * ox + t.zz * oz;
            float facing = wz / Math.Max(1e-5f, (float)Math.Sqrt(wx * wx + wy * wy + wz * wz));
            hold = 0.03f + Unit(seed) * 0.82f + 0.08f * Math.Max(0f, -facing) + 0.012f * tier - 0.006f * rank;
            hold = hold < 0.02f ? 0.02f : hold > 0.97f ? 0.97f : hold;
            phase = Unit(Mix(seed ^ 0x5bd1e995u));
        }
        static float Frac(double v) => (float)(v - Math.Floor(v));

        // ---- what falls ----
        struct Lump
        {
            public float x, y, z, vx, vy, vz, size, ground, spin, turn, tip, until;
            public bool powder;
            public float breakAt;              // the height it breaks in two at (0: it holds together)
        }
        readonly List<Lump> falling = new List<Lump>(), lying = new List<Lump>(), drips = new List<Lump>(), waiting = new List<Lump>();

        // ---- the driver ----
        Il2CppStructArray<Vector4> crowns;
        Il2CppStructArray<Matrix4x4> lumpMatrices, dripMatrices;
        Mesh lumpMesh, dripMesh;
        Material lumpMaterial, dripMaterial;
        int idCrowns, idOn;
        bool shaderOn;
        float nextBind, nextCheck, nextState, dripDue;
        readonly float[] wasLoad = new float[SnowClimate.Canopies], nowLoad = new float[SnowClimate.Canopies], change = new float[SnowClimate.Canopies];
        readonly double[] wasClock = new double[SnowClimate.Canopies], nowClock = new double[SnowClimate.Canopies];
        int jumps = -1;
        readonly List<int> near = new List<int>();
        readonly System.Random random = new System.Random();
        float Rand(float a, float b) => a + (b - a) * (float)random.NextDouble();

        static int Quality => Plugin.EffectsQuality == null ? 2 : Math.Max(0, Math.Min(3, Plugin.EffectsQuality.Value));

        bool Bind()
        {
            if (lumpMesh != null && lumpMaterial != null) return true;      // (a destroyed object is == null: the pack was loaded anew)
            if (Time.unscaledTime < nextBind) return false;
            nextBind = Time.unscaledTime + 3f;
            GameObject snowfall = GameObject.Find("Snowfall");
            Transform pack = snowfall != null ? snowfall.transform.parent : null;
            Transform found = pack != null ? pack.Find("Snow Effects") : null;
            if (found == null) return false;
            Transform lump = found.Find("Snow Chunk"), drip = found.Find("Snow Drip");
            if (lump == null || drip == null) return false;
            lumpMesh = lump.GetComponent<MeshFilter>().sharedMesh; lumpMaterial = lump.GetComponent<MeshRenderer>().sharedMaterial;
            dripMesh = drip.GetComponent<MeshFilter>().sharedMesh; dripMaterial = drip.GetComponent<MeshRenderer>().sharedMaterial;
            return lumpMesh != null && lumpMaterial != null;
        }

        void LateUpdate()
        {
            using var diag = Diag.Time("tree snow");
            try
            {
                if (crowns == null) { crowns = new Il2CppStructArray<Vector4>(SnowClimate.Canopies); idCrowns = Shader.PropertyToID("_BwmCanopyA"); idOn = Shader.PropertyToID("_BwmCanopyOn"); }
                // the crowns' numbers to the shaders, while there is a walk (the trees show from the mainland too)
                bool on = !Off && SnowClimate.Loaded && !SnowClimate.Paused && SnowClimate.CoverDrawn;
                if (!on)
                {
                    if (shaderOn) { Shader.SetGlobalFloat(idOn, 0f); shaderOn = false; }
                    falling.Clear(); lying.Clear(); drips.Clear(); waiting.Clear(); jumps = -1;
                    State = Off ? "off" : "no walk";
                    return;
                }
                float real = Time.unscaledTime;
                for (int c = 0; c < SnowClimate.Canopies; c++)
                {
                    SnowClimate.Crown(c, Time.time, out float load, out float rate, out double clock, out float clockRate);
                    nowLoad[c] = load; change[c] = rate; nowClock[c] = clock;
                    crowns[c] = new Vector4(load, rate, Frac(clock), clockRate);
                }
                Shader.SetGlobalVectorArray(idCrowns, crowns);
                if (!shaderOn) { Shader.SetGlobalFloat(idOn, 1f); shaderOn = true; }

                if (loadState == 0)
                {
                    loadState = 1;
                    string folder = Path.GetDirectoryName(typeof(TreeSnow).Assembly.Location) ?? "";
                    ThreadPool.QueueUserWorkItem(_ => Load(folder));
                }
                Camera cam = Camera.main;
                int q = Quality;
                Vector3 at = cam != null ? cam.transform.position : Vector3.zero;
                bool isle = cam != null && at.x > Dresser.X0 - 60f && at.x < Dresser.X1 + 60f && at.z > Dresser.Z0 - 60f && at.z < Dresser.Z1 + 60f;
                bool dropping = isle && q > 0 && loadState == 2 && !MineDriver.Sheltered;
                float now = Time.time, dt = Math.Min(Time.deltaTime, 0.1f);
                if (!dropping) { jumps = -1; if (!isle || q == 0) { falling.Clear(); lying.Clear(); drips.Clear(); waiting.Clear(); } }
                else
                {
                    if (jumps != SnowClimate.CrownJumps)
                    {
                        // a load or a reset, or the first look: what has changed by that did not fall
                        jumps = SnowClimate.CrownJumps;
                        Remember();
                    }
                    if (TestDrop > 0) { int n = TestDrop; TestDrop = 0; Gather(cam, at); ForceDrops(n, cam, at, now); }
                    if (real >= nextCheck)
                    {
                        nextCheck = real + Check;
                        Gather(cam, at);
                        Look(now, q);
                        Remember();
                    }
                    if (q >= 2) Drip(at, dt, q);
                }
                bool bound = isle && Bind();
                Move(now, dt);
                if (bound) Draw();
                if (real >= nextState) nextState = real + 0.5f; else return;      // (a new string every frame is garbage)
                State = (loadState == 2 ? firs.Length + " firs" : loadState == 3 ? "the firs would not read: " + loadError : "reading the firs") + (bound || !isle ? "" : ", no lumps in the island's pack")
                    + "; crowns " + nowLoad[1].ToString("0.00") + " low and sunny (" + (change[1] * 60f).ToString("+0.00;-0.00;0") + " a minute), " + nowLoad[SnowClimate.Canopies - 2].ToString("0.00") + " high up"
                    + "; " + Drops + " drops, " + falling.Count + " falling, " + lying.Count + " lying, " + Landed + " landed; " + Drips + " drips (" + drips.Count + " now); " + near.Count + " firs near; quality " + q;
            }
            catch (Exception e)
            {
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                if (!told) { told = true; Plugin.L.LogWarning("Winter Walk: tree snow stopped: " + e.GetType().Name + ": " + e.Message); }
            }
        }
        bool told;

        void Remember()
        {
            for (int c = 0; c < SnowClimate.Canopies; c++) { wasLoad[c] = nowLoad[c]; wasClock[c] = nowClock[c]; }
        }

        // The firs within reach: all that are close, and further off those ahead
        void Gather(Camera cam, Vector3 c)
        {
            near.Clear();
            Vector3 f = cam.transform.forward;
            float fl = (float)Math.Sqrt(f.x * f.x + f.z * f.z), fx = fl > 1e-3f ? f.x / fl : 0f, fz = fl > 1e-3f ? f.z / fl : 1f;
            int i0 = (int)Math.Floor((c.x - Reach) / Square), i1 = (int)Math.Floor((c.x + Reach) / Square);
            int j0 = (int)Math.Floor((c.z - Reach) / Square), j1 = (int)Math.Floor((c.z + Reach) / Square);
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    if (!grid.TryGetValue(Cell(i, j), out List<int> list)) continue;
                    foreach (int t in list)
                    {
                        float dx = firs[t].x - c.x, dz = firs[t].z - c.z, d = (float)Math.Sqrt(dx * dx + dz * dz);
                        if (d > Reach) continue;
                        if (d > 12f && (dx * fx + dz * fz) / d < 0.2f) continue;
                        if (!firs[t].banded) { firs[t].band = (byte)SnowClimate.CrownBandAt(firs[t].x, firs[t].z); firs[t].banded = true; }
                        near.Add(t);
                    }
                }
        }

        // Which clumps have let go since the last look: the load fell past a clump's point, or its turn came round
        void Look(float now, int q)
        {
            var found = new List<KeyValuePair<int, Rank>>();
            foreach (int t in near)
            {
                Fir fir = firs[t];
                int c = fir.band;
                float was = wasLoad[c], load = nowLoad[c];
                double clockWas = wasClock[c], clock = nowClock[c];
                if (load >= was - 1e-6f && clock <= clockWas + 1e-9) continue;
                foreach (Rank r in models[fir.model])
                {
                    Point(fir, r.clump, r.rank, out float hold, out float phase);
                    float turnNow = Frac(clock + phase - 0.0015 * r.rank), turnWas = Frac(clockWas + phase - 0.0015 * r.rank);
                    bool thawed = was > hold && load <= hold && turnNow > 0.12f;      // it had snow, and the load has passed its point
                    bool slid = turnNow < turnWas - 0.5f && load > hold && load > 0.15f;      // its turn came round while it held some
                    if (thawed || slid) found.Add(new KeyValuePair<int, Rank>(t, r));
                }
            }
            // (a quick thaw in a thick wood can be more than there is room to show: a fair share, at random)
            int most = q == 1 ? 5 : q == 3 ? 24 : 12;
            while (found.Count > most) found.RemoveAt(random.Next(found.Count));
            foreach (var f in found) Drop(f.Key, f.Value, now, q);
        }

        // For tests: the nearest fir to TestX, TestZ (or ahead) drops 'clumps' of its low clumps on the camera's side,
        // each one's four ranks a moment apart
        void ForceDrops(int clumps, Camera cam, Vector3 c, float now)
        {
            Vector3 f = cam.transform.forward;
            bool here = TestX != 0f || TestZ != 0f;
            int tree = -1; float best = float.MaxValue;
            foreach (int t in near)
            {
                float dx = firs[t].x - (here ? TestX : c.x), dz = firs[t].z - (here ? TestZ : c.z), d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (!here && (d < 3f || (dx * f.x + dz * f.z) / d < 0.6f)) continue;
                if (d < best) { best = d; tree = t; }
            }
            if (tree < 0) return;
            Fir fir = firs[tree];
            var low = new SortedDictionary<float, int>();
            foreach (Rank r in models[fir.model])
            {
                if (r.rank != 0) continue;
                Place(fir, r.sprays[0], out float x, out float y, out float z);
                if ((x - fir.x) * (c.x - fir.x) + (z - fir.z) * (c.z - fir.z) > 0f && y - fir.y > 1.5f) low[y + r.clump * 0.0001f] = r.clump;
            }
            int done = 0;
            foreach (var kv in low)
            {
                foreach (Rank r in models[fir.model]) if (r.clump == kv.Value) Drop(tree, r, now + 0.18f * r.rank + done * 0.25f, 2);
                if (++done >= clumps) break;
            }
        }

        // A bough's snow goes: lumps off the outer part of its sprays (inside the crown nobody would see them go), the
        // first the biggest, and powder with them
        void Drop(int tree, Rank rank, float when, int q)
        {
            Fir t = firs[tree];
            int lumps = q == 1 ? 2 : q == 3 ? 6 : 4;
            int start = random.Next(rank.sprays.Length);
            for (int n = 0; n < lumps; n++)
            {
                if (falling.Count + waiting.Count >= MostFalling) return;
                Spray s = rank.sprays[(start + n * 7) % rank.sprays.Length];
                Place(t, s, out float x, out float y, out float z);
                float ox = x - t.x, oz = z - t.z, o = Math.Max(0.2f, (float)Math.Sqrt(ox * ox + oz * oz));
                float len = s.length * t.scale, beyond = len * Rand(0.15f, 0.45f);
                x += ox / o * beyond; z += oz / o * beyond; y += 0.06f - beyond * 0.35f;      // (the spray droops outwards)
                float size = (0.24f + 0.17f * Math.Min(2.2f, len)) * Rand(0.8f, 1.2f) * (n == 0 ? 1f : Rand(0.35f, 0.7f));
                float push = Rand(0.35f, 1f);
                var lump = new Lump { x = x + Rand(-0.2f, 0.2f), y = y, z = z + Rand(-0.2f, 0.2f), vx = ox / o * push, vy = Rand(-0.3f, 0.2f), vz = oz / o * push, size = size, spin = Rand(-220f, 220f), turn = Rand(0f, 360f), tip = Rand(-40f, 40f), ground = t.y, powder = n == 0 };
                if (size > 0.3f && y - t.y > 1.2f && random.Next(3) > 0) lump.breakAt = t.y + (y - t.y) * Rand(0.3f, 0.75f);
                lump.until = when + n * Rand(0.03f, 0.14f);      // (when it starts)
                waiting.Add(lump);
            }
            Drops++;
            Last = "fir at " + t.x.ToString("0.00") + ", " + t.y.ToString("0.00") + ", " + t.z.ToString("0.00") + ", clump " + rank.clump + " rank " + rank.rank + ", " + (t.scale * rank.sprays[start].y).ToString("0.0") + " m up";
        }
        static void Place(in Fir t, in Spray s, out float x, out float y, out float z)
        {
            x = t.x + t.scale * (t.xx * s.x + t.xy * s.y + t.xz * s.z);
            y = t.y + t.scale * (t.yx * s.x + t.yy * s.y + t.yz * s.z);
            z = t.z + t.scale * (t.zx * s.x + t.zy * s.y + t.zz * s.z);
        }

        // Meltwater from the boughs of the firs close by, while their crowns thaw
        void Drip(Vector3 c, float dt, int q)
        {
            if (near.Count == 0) return;
            float rate = 0f;
            int thawing = 0;
            foreach (int t in near)
            {
                float dx = firs[t].x - c.x, dz = firs[t].z - c.z;
                if (dx * dx + dz * dz > 14f * 14f) continue;
                float wet = Math.Max(0f, Math.Min(1f, -change[firs[t].band] * 350f)) * Math.Min(1f, nowLoad[firs[t].band] * 3f);
                if (wet > 0.05f) { rate += wet * DripsPerTree; thawing++; }
            }
            if (thawing == 0) { dripDue = 0f; return; }
            dripDue += rate * dt * (q == 3 ? 1.6f : 1f);
            if (dripDue > 6f) dripDue = 6f;
            for (int tries = 0; dripDue >= 1f && drips.Count < MostDrips && tries < 40; tries++)
            {
                int i = near[random.Next(near.Count)];
                Fir t = firs[i];
                float dx = t.x - c.x, dz = t.z - c.z;
                if (dx * dx + dz * dz > 14f * 14f || nowLoad[t.band] <= 0.05f) continue;
                Rank[] ranks = models[t.model];
                Rank r = ranks[random.Next(ranks.Length)];
                Point(t, r.clump, r.rank, out float hold, out _);
                if (nowLoad[t.band] <= hold) continue;      // this bough has let its snow go
                Spray s = r.sprays[random.Next(r.sprays.Length)];
                float reach = Rand(1.1f, 1.5f);      // (out towards the spray's tip, from its middle)
                float x = t.x + t.scale * (t.xx * s.x * reach + t.xy * s.y + t.xz * s.z * reach);
                float y = t.y + t.scale * (t.yx * s.x * reach + t.yy * s.y + t.yz * s.z * reach) - 0.12f * s.length * t.scale;
                float z = t.z + t.scale * (t.zx * s.x * reach + t.zy * s.y + t.zz * s.z * reach);
                drips.Add(new Lump { x = x, y = y, z = z, size = Rand(0.7f, 1.2f), ground = t.y - 0.4f });
                Drips++;
                dripDue -= 1f;
            }
        }

        void Move(float now, float dt)
        {
            for (int i = waiting.Count - 1; i >= 0; i--)
            {
                Lump l = waiting[i];
                if (now < l.until) continue;
                // the ground under it (the first solid thing below that is not a player's)
                try
                {
                    if (Physics.Raycast(new Vector3(l.x, l.y - 0.4f, l.z), Vector3.down, out RaycastHit hit, 40f, ~((1 << 11) | (1 << 15)), QueryTriggerInteraction.Ignore) && hit.collider != null)
                        l.ground = hit.point.y;
                }
                catch (Exception) { }
                falling.Add(l);
                waiting.RemoveAt(i);
                if (l.powder) SnowEffects.Powder(new Vector3(l.x, l.y, l.z), 0.3f + l.size);
            }
            float storm = WeatherDriver.Blizzard;
            for (int i = falling.Count - 1; i >= 0; i--)
            {
                Lump l = falling[i];
                l.vy = Math.Max(-6.5f, l.vy - 8.5f * dt);      // (a lump of snow breaks up as it goes: slower than a stone)
                l.vx += storm * 2.2f * dt; l.vz -= storm * 2.2f * dt;
                l.x += l.vx * dt; l.y += l.vy * dt; l.z += l.vz * dt;
                l.turn += l.spin * dt;
                if (l.breakAt != 0f && l.y < l.breakAt && l.y > l.ground + l.size && falling.Count < MostFalling)
                {
                    // it comes apart on the way down: two smaller clumps and crumbs
                    l.breakAt = 0f;
                    l.size *= 0.68f;
                    Lump half = l;
                    float ax = Rand(-0.9f, 0.9f), az = Rand(-0.9f, 0.9f);
                    half.vx += ax; half.vz += az; half.vy += Rand(-0.5f, 0.8f); half.spin = Rand(-320f, 320f); half.size *= Rand(0.75f, 1f);
                    l.vx -= ax * 0.6f; l.vz -= az * 0.6f;
                    falling.Add(half);
                    SnowEffects.Powder(new Vector3(l.x, l.y, l.z), 0.2f + l.size * 0.8f);
                }
                if (l.y > l.ground + l.size * 0.25f) { falling[i] = l; continue; }
                falling.RemoveAt(i);
                Landed++;
                LastLanded = l.x.ToString("0.00") + ", " + l.ground.ToString("0.00") + ", " + l.z.ToString("0.00") + ", " + l.size.ToString("0.00") + " m across";
                SnowEffects.Puff(new Vector3(l.x, l.ground + 0.08f, l.z), 0.14f + 0.55f * l.size);
                l.y = l.ground + l.size * 0.08f;
                l.until = now + LieSeconds * Rand(0.7f, 1.3f);
                l.tip = 0f;
                if (lying.Count >= MostLying) lying.RemoveAt(0);
                lying.Add(l);
            }
            for (int i = lying.Count - 1; i >= 0; i--) if (now >= lying[i].until) lying.RemoveAt(i);
            for (int i = drips.Count - 1; i >= 0; i--)
            {
                Lump l = drips[i];
                l.vy = Math.Max(-7f, l.vy - 9.81f * dt);
                l.y += l.vy * dt;
                if (l.y < l.ground) { drips.RemoveAt(i); continue; }
                drips[i] = l;
            }
        }

        // A turn about y by 'yaw' then a tip about x by 'tip' (degrees), scaled, at a place: made here, in plain numbers
        // (Matrix4x4.TRS and Quaternion.Euler are calls into the game)
        static Matrix4x4 Placed(float x, float y, float z, float yaw, float tip, float sx, float sy, float sz)
        {
            double a = yaw * 0.0174532925, b = tip * 0.0174532925;
            float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a), cb = (float)Math.Cos(b), sb = (float)Math.Sin(b);
            var m = new Matrix4x4();
            m.m00 = ca * sx; m.m01 = sa * sb * sy; m.m02 = sa * cb * sz; m.m03 = x;
            m.m10 = 0f; m.m11 = cb * sy; m.m12 = -sb * sz; m.m13 = y;
            m.m20 = -sa * sx; m.m21 = ca * sb * sy; m.m22 = ca * cb * sz; m.m23 = z;
            m.m33 = 1f;
            return m;
        }

        void Draw()
        {
            if (lumpMatrices == null) { lumpMatrices = new Il2CppStructArray<Matrix4x4>(512); dripMatrices = new Il2CppStructArray<Matrix4x4>(128); }
            float now = Time.time;
            int n = 0;
            foreach (Lump l in falling) if (n < 512) lumpMatrices[n++] = Placed(l.x, l.y, l.z, l.turn, l.tip + l.turn * 0.5f, l.size, l.size * 0.7f, l.size * 0.9f);
            foreach (Lump l in lying)
            {
                if (n >= 512) break;
                float left = Math.Min(1f, (l.until - now) / 7f);      // (the last seconds: it sinks into the snow)
                float s = l.size * (0.45f + 0.55f * left);
                lumpMatrices[n++] = Placed(l.x, l.y - (1f - left) * l.size * 0.2f, l.z, l.turn, 0f, s * 1.15f, s * 0.42f * left + 0.01f, s);
            }
            if (n > 0) Graphics.DrawMeshInstanced(lumpMesh, 0, lumpMaterial, lumpMatrices, n, null, ShadowCastingMode.Off, false, 0, null, LightProbeUsage.Off, null);
            int d = 0;
            foreach (Lump l in drips) if (d < 128) dripMatrices[d++] = Placed(l.x, l.y, l.z, 0f, 0f, 0.012f * l.size, (0.025f + 0.014f * -l.vy) * l.size, 0.012f * l.size);
            if (d > 0 && dripMesh != null && dripMaterial != null) Graphics.DrawMeshInstanced(dripMesh, 0, dripMaterial, dripMatrices, d, null, ShadowCastingMode.Off, false, 0, null, LightProbeUsage.Off, null);
        }
    }
}
