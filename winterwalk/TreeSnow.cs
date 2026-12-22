// Winter Walk: the snow in the firs' crowns, and its falling (docs/winter-isle-snow-plan.md, stage 4, reworked
// 2026-11-30: the user, of the old random puffs, "snow should melt and fall off trees dynamically").
//
// How full the crowns are goes by the weather (SnowClimate's canopy: snowfall loads them, the sun empties them), and
// each fir's boughs are divided into clumps that let go one by one as the load falls past each clump's own point, or by
// turns under falling snow: the fir shader draws that (BwmCanopy.hlsl: the snow thinning, going, the bough springing
// up), the same on every PC with nothing kept or sent for any tree. This driver gives the shader the crowns' numbers,
// works the same rule out for the firs near the camera, and where a bough lets go drops its snow from there: lumps that
// fall, burst where they land and lie a while, with powder off the bough; and in a thaw, drops of meltwater.
// A player who pushes a fir's boughs aside (any player this PC sees: TreeSway says which) knocks their snow off: it falls round them,
// and those boughs hold none (the shader is told: _BwmBrushA/B) until snowfall loads them again. Fallen lumps melt away
// within seconds in a thaw (a while in cold air), sink under new snow, and burst when anyone steps on them. Every lump
// and every drop leaves its pit in the snow where it lands (SnowTrails.Pit): kept, weathered and shared as tracks are, so
// the snow under a fir that unloads is pocked, and the next snowfall smooths it again.
// The firs come from the island's dressing list and their sprays from WinterIsle.boughs (both written by the island's
// build); the lumps' meshes are in the island's pack ("Snow Effects"). Config SnowEffectsQuality 0 draws the crowns'
// snow but drops nothing.
//
// Tests (the companion): get?path=WinterWalk.TreeSnow.State ; set ...TestDrop=3 (three low clumps on the camera's side
// drop from the fir nearest TestX, TestZ, or from the one ahead, whatever they hold) ; set ...Off=true (the shaders
// draw the authored winter) ; set ...TestBrush=1 (this PC's player brushes the nearest fir) ; the weather:
// SnowClimate.ForceSun, SnowClimate.Rate, WeatherDriver.ForceBlizzard.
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
        public static int TestBrush;               // for tests: this PC's player brushes the nearest fir now, from where it stands
        public static int TestBrushMask = -1;      // for tests: the clumps TestBrush knocks bare (bit sector + 5 x tier), -1 the usual
        public static string LastBrush = "";
        public static int Brushes;
        public static bool Debug;                  // for tests: drifts drawn red where trodden, green as melted, blue by their height
        bool debugShown;
        public static string State = "not started";
        public static string Last = "";             // the last drop (tests)
        public static string LastLanded = "";       // where the last lump landed (tests)
        public static int Drops, Landed, Drips, Trodden;

        // ---- the firs and their sprays ----
        struct Fir
        {
            public float x, y, z, scale;
            public float xx, xy, xz, yx, yy, yz, zx, zy, zz;      // its turn, as a matrix (rows)
            public int model; public byte band; public bool banded;
            public float height, crown;                            // its height and crown radius (m)
            public float reach;                                    // how far its drawn boughs reach from the trunk (m: its sprays, scaled)
        }
        struct Spray { public float x, y, z, length; }
        sealed class Rank { public int clump, rank; public Spray[] sprays; }
        static Fir[] firs;
        static Rank[][] models;                    // by model: its clumps' ranks of sprays
        static int[][] clumpsOf;                   // by model: the clumps it has (a clump need not have every rank)
        static Dictionary<long, List<int>> grid;   // 16 m squares
        static volatile int loadState;             // 0 not asked, 1 reading, 2 read, 3 failed
        static string loadError = "";
        const float Square = 16f;
        const int Sectors = 5;                     // (Kit.FirSectors)
        static long Cell(int i, int j) => ((long)i << 32) ^ (uint)j;

        // ---- the firs for TreeSway (players pushing through boughs; boughs against what is built) ----
        internal static int FirCount => loadState == 2 && firs != null ? firs.Length : 0;
        internal static void FirInfo(int i, out float x, out float y, out float z, out float height, out float crown)
        { Fir f = firs[i]; x = f.x; y = f.y; z = f.z; height = f.height; crown = f.reach; }      // (the boughs' drawn reach: TreeSway)
        // A fir's shape, for its boughs to bend: its model's sprays, its turn (rows) and its scale. Null: none listed
        static BoughModel[] bending;
        internal static BoughModel FirShape(int i, float[] turn, out float scale)
        {
            Fir f = firs[i];
            turn[0] = f.xx; turn[1] = f.xy; turn[2] = f.xz; turn[3] = f.yx; turn[4] = f.yy; turn[5] = f.yz; turn[6] = f.zx; turn[7] = f.zy; turn[8] = f.zz;
            scale = f.scale;
            return bending[f.model];
        }
        internal static void FirsNear(float x, float z, float r, List<int> into)
        {
            into.Clear();
            if (loadState != 2 || grid == null) return;
            int i0 = (int)Math.Floor((x - r) / Square), i1 = (int)Math.Floor((x + r) / Square);
            int j0 = (int)Math.Floor((z - r) / Square), j1 = (int)Math.Floor((z + r) / Square);
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                    if (grid.TryGetValue(Cell(i, j), out List<int> list)) into.AddRange(list);
        }

        static void Load(string folder)
        {
            try
            {
                var inv = CultureInfo.InvariantCulture;
                float F(string s) => float.Parse(s, NumberStyles.Float, inv);
                // the sprays: model, clump code, x, y, z, length; then the spray's number, its bough, its part, its start and
                // its tip (for the boughs to bend: BoughSim)
                var byModel = new Dictionary<int, SortedDictionary<int, List<Spray>>>();
                var shapes = new Dictionary<int, List<(int, BoughModel.Spray)>>();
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
                    if (f.Length < 15) continue;
                    if (!shapes.TryGetValue(m, out var shape)) shapes[m] = shape = new List<(int, BoughModel.Spray)>();
                    shape.Add((int.Parse(f[6], inv), new BoughModel.Spray
                    {
                        code = code, bough = int.Parse(f[7], inv), part = int.Parse(f[8], inv), middle = new System.Numerics.Vector3(F(f[2]), F(f[3]), F(f[4])),
                        start = new System.Numerics.Vector3(F(f[9]), F(f[10]), F(f[11])), tip = new System.Numerics.Vector3(F(f[12]), F(f[13]), F(f[14])),
                    }));
                }
                var bends = new BoughModel[most + 1];
                foreach (var kv in shapes) bends[kv.Key] = BoughModel.From(kv.Value);
                var ranks = new Rank[most + 1][];
                var modelReach = new float[most + 1];
                foreach (var kv in byModel)
                {
                    var all = new List<Rank>();
                    foreach (var c in kv.Value) all.Add(new Rank { clump = (c.Key - 1) >> 2, rank = (c.Key - 1) & 3, sprays = c.Value.ToArray() });
                    ranks[kv.Key] = all.ToArray();
                    // how far this model's boughs reach: the furthest spray's middle from the trunk and half its length
                    float far = 0f;
                    foreach (var c in kv.Value) foreach (Spray sp in c.Value) far = Math.Max(far, (float)Math.Sqrt(sp.x * sp.x + sp.z * sp.z) + sp.length * 0.5f);
                    modelReach[kv.Key] = far;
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
                    // (the island's tree models, WinterIsleDressing.Models: height, and crown radius as a share of it)
                    float tall = m < 20 ? 4.5f + m / 2 : m < 30 ? 7f + (m - 20) / 2 * 2.5f : 9f + (m - 38) / 2 * 2.5f, share = m < 20 ? 0.3f : m < 30 ? 0.19f : 0.22f;
                    t.height = tall * t.scale; t.crown = Math.Max(0.8f, t.height * share);
                    t.reach = Math.Max(t.crown, modelReach[m] * t.scale);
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
                var clumps = new int[ranks.Length][];
                for (int m = 0; m < ranks.Length; m++)
                {
                    if (ranks[m] == null) continue;
                    var set = new SortedSet<int>();
                    foreach (Rank r in ranks[m]) set.Add(r.clump);
                    clumps[m] = new int[set.Count]; set.CopyTo(clumps[m]);
                }
                firs = trees.ToArray(); bending = bends; models = ranks; clumpsOf = clumps; grid = g;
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

        // ---- boughs brushed by players ----
        struct BrushMark { public int tree; public uint mask; public float at, back; }
        readonly List<BrushMark> brushes = new List<BrushMark>();
        struct Strike { public int tree; public uint clumps; public float dx, dz; public bool mine; public Vector3 player; public IntPtr who; }
        static readonly List<Strike> strikes = new List<Strike>();
        // TreeSway: a player has pushed boughs of these clumps aside (bit sector + 5 x tier), standing dx, dz from the trunk
        internal static void Struck(int tree, uint clumps, float dx, float dz, bool mine, Vector3 player, IntPtr who)
        { if (strikes.Count < 64) strikes.Add(new Strike { tree = tree, clumps = clumps, dx = dx, dz = dz, mine = mine, player = player, who = who }); }
        Il2CppStructArray<Vector4> brushA, brushB;
        int idBrushA, idBrushB, idBrushCount;
        float nextBrush;
        readonly List<KeyValuePair<float, int>> brushNear = new List<KeyValuePair<float, int>>();

        bool BrushedClump(int tree, int clump)
        {
            foreach (BrushMark b in brushes) if (b.tree == tree && (b.mask & (1u << clump)) != 0 && b.back < 1f) return true;
            return false;
        }

        // Every player on fallen snow
        void FindTrodden()
        {
            Il2CppSystem.Collections.Generic.List<PlayerCharacter> all = PlayerCharacter.allPlayerCharacters;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                PlayerCharacter pc = all[i];
                if (pc == null) continue;
                Vector3 p = pc.transform.position;
                float feet = p.y - 0.75f;
                // a lump stepped on bursts
                for (int k = lying.Count - 1; k >= 0; k--)
                {
                    Lump l = lying[k];
                    float lx = l.x - p.x, lz = l.z - p.z, reachFeet = 0.35f + l.size * 0.5f;
                    if (lx * lx + lz * lz > reachFeet * reachFeet || Math.Abs(l.y - feet) > 0.8f) continue;
                    SnowEffects.Puff(new Vector3(l.x, l.y, l.z), 0.12f + 0.4f * l.size);
                    lying.RemoveAt(k);
                    Trodden++;
                }
            }
        }

        // For tests (TestBrush): the clumps of a fir's lowest tier on the player's side, and the one above them, let their snow go
        void Brush(int tree, float dx, float dz, float now, int q, bool mine, Vector3 player, IntPtr who)
        {
            if (!firs[tree].banded) { firs[tree].band = (byte)SnowClimate.CrownBandAt(firs[tree].x, firs[tree].z); firs[tree].banded = true; }
            Fir f = firs[tree];
            // the player's way from the trunk in the tree's own frame, where Kit.AddFir numbered the boughs
            float lx = f.xx * dx + f.zx * dz, lz = f.xz * dx + f.zz * dz;
            double a = Math.Atan2(lz, lx) / (2.0 * Math.PI);
            int sector = Math.Min(Sectors - 1, (int)((a - Math.Floor(a)) * Sectors));
            // the lowest tier on the player's side (the sector they are in and both beside it), and the tier above in
            // their own sector: the boughs they push through
            uint mask = 1u << (sector + Sectors);
            for (int s = 0; s < Sectors; s++)
            {
                int off = (s - sector + Sectors) % Sectors;
                if (off == 0 || off == 1 || off == Sectors - 1) mask |= 1u << s;
            }
            if (TestBrushMask >= 0 && mine) mask = (uint)TestBrushMask;
            Bare(tree, mask, dx, dz, now, q, mine, player, who);
        }

        // Clumps of a fir let their snow go at a touch
        void Bare(int tree, uint clumps, float dx, float dz, float now, int q, bool mine, Vector3 player, IntPtr who)
        {
            if (!firs[tree].banded) { firs[tree].band = (byte)SnowClimate.CrownBandAt(firs[tree].x, firs[tree].z); firs[tree].banded = true; }
            Fir f = firs[tree];
            uint drop = 0;
            float load = nowLoad[f.band];
            // (by clump, whatever ranks it has: picking clumps by their top rank's sprays left out the lowest tier, which
            // seldom has a spray in the top quarter of its height, and the tier above went bare instead)
            foreach (int clump in clumpsOf[f.model])
            {
                if ((clumps & (1u << clump)) == 0) continue;
                Point(f, clump, 0, out float hold, out _);
                if (load > hold && !BrushedClump(tree, clump)) drop |= 1u << clump;
            }
            LastBrush = "fir " + tree + " (model " + f.model + ") at " + f.x.ToString("0.00") + ", " + f.z.ToString("0.00") + ": touched 0x" + clumps.ToString("x") + ", bare 0x" + drop.ToString("x");
            if (drop == 0) return;
            foreach (Rank r in models[f.model])
                if ((drop & (1u << r.clump)) != 0) Drop(tree, r, now + 0.06f * r.rank + Rand(0f, 0.1f), q < 3 ? 1 : 2);      // (fewer lumps than a thaw's: every bough pushed past drops some, and with all of it the puffs where they land hid the player)
            // (the shader takes sixteen marks: clumps touched within a moment of each other share one)
            int with = brushes.FindLastIndex(b => b.tree == tree && now - b.at < 0.3f);
            if (with >= 0) { BrushMark b = brushes[with]; b.mask |= drop; brushes[with] = b; }
            else brushes.Add(new BrushMark { tree = tree, mask = drop, at = now, back = 0f });
            if (brushes.Count > 256) brushes.RemoveAt(0);
            Brushes++;
            Last = "brushed the fir at " + f.x.ToString("0.00") + ", " + f.z.ToString("0.00") + " (" + CountBits(drop) + " clumps)";
            // snow down the neck: a burst of powder at the player's head, and what fell on them stays on them a while (SnowCoat)
            SnowEffects.Powder(new Vector3(player.x, player.y + 0.9f, player.z), mine ? 1.2f : 0.8f);
            SnowCoat.Dumped(who, CountBits(drop), load, dx, dz);
        }
        static int CountBits(uint v) { int n = 0; while (v != 0) { n += (int)(v & 1); v >>= 1; } return n; }

        // The brushed boughs load again with snowfall; the shader is told about the nearest
        void SendBrushes(Vector3 camera, float now, float realDt)
        {
            if (brushA == null)
            {
                brushA = new Il2CppStructArray<Vector4>(16); brushB = new Il2CppStructArray<Vector4>(16);
                idBrushA = Shader.PropertyToID("_BwmBrushA"); idBrushB = Shader.PropertyToID("_BwmBrushB"); idBrushCount = Shader.PropertyToID("_BwmBrushCount");
            }
            float gain = SnowClimate.CrownGainPerSecond * realDt;
            for (int i = brushes.Count - 1; i >= 0; i--)
            {
                BrushMark b = brushes[i];
                b.back += gain;
                if (b.back >= 1f) { brushes.RemoveAt(i); continue; }
                brushes[i] = b;
            }
            brushNear.Clear();
            for (int i = 0; i < brushes.Count; i++)
            {
                Fir f = firs[brushes[i].tree];
                float dx = f.x - camera.x, dz = f.z - camera.z, d = dx * dx + dz * dz;
                if (d < 150f * 150f) brushNear.Add(new KeyValuePair<float, int>(d, i));
            }
            brushNear.Sort((p, q) => p.Key.CompareTo(q.Key));
            int n = Math.Min(16, brushNear.Count);
            for (int k = 0; k < n; k++)
            {
                BrushMark b = brushes[brushNear[k].Value];
                Fir f = firs[b.tree];
                brushA[k] = new Vector4(f.x, f.z, b.mask & 0x7FFF, (b.mask >> 15) & 0x7FFF);
                brushB[k] = new Vector4(Math.Min(99f, now - b.at), b.back, 0f, 0f);
            }
            if (n > 0) { Shader.SetGlobalVectorArray(idBrushA, brushA); Shader.SetGlobalVectorArray(idBrushB, brushB); }
            Shader.SetGlobalFloat(idBrushCount, n);
        }

        // ---- what falls ----
        struct Lump
        {
            public float x, y, z, vx, vy, vz, size, ground, spin, turn, tip, until;
            public bool powder;
            public float lie;                  // how long it lies, once landed (s)
            public Collider landed;            // what it falls on (a lump of snow or a drop on the island's snow leaves a pit: SnowTrails.Pit)
            public float breakAt;              // the height it breaks in two at (0: it holds together)
            public float trail;                // when it next sheds a little of the veil of powder it trails (s)
        }
        public static float Trail = 1f;        // live: how much powder a falling lump trails (0: none, as before 2026-12-21)
        float trailRoom;                       // the trails' share of the thrown snow's room: so many small clouds a second, for all the lumps
        readonly List<Lump> falling = new List<Lump>(), lying = new List<Lump>(), drips = new List<Lump>(), waiting = new List<Lump>();
        static TreeSnow live;
        // for the debug log's mark: every lump falling or lying, its place and size
        internal static void EachLump(Action<float, float, float, float> f)
        {
            if (live == null) return;
            foreach (Lump l in live.falling) f(l.x, l.y, l.z, l.size);
            foreach (Lump l in live.lying) f(l.x, l.y, l.z, l.size);
        }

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
            Transform found = WalkRuntime.PackChild("Snow Effects");      // (not through "Snowfall", which is off while the simulated snow runs)
            if (found == null) return false;
            Transform lump = found.Find("Snow Chunk"), drip = found.Find("Snow Drip");
            if (lump == null || drip == null) return false;
            lumpMesh = lump.GetComponent<MeshFilter>().sharedMesh; lumpMaterial = lump.GetComponent<MeshRenderer>().sharedMaterial;
            dripMesh = drip.GetComponent<MeshFilter>().sharedMesh; dripMaterial = drip.GetComponent<MeshRenderer>().sharedMaterial;
            return lumpMesh != null && lumpMaterial != null;
        }

        void LateUpdate()
        {
            live = this;
            using var diag = Diag.Time("tree snow");
            SnowThings.Tick();      // (the live strengths of the snow on things, and the lights' map for the firs: SnowThings.cs)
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
                if (Debug != debugShown) { Shader.SetGlobalFloat("_BwmSnowDebug", Debug ? 1f : 0f); debugShown = Debug; }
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
                    if (TestBrush > 0)
                    {
                        TestBrush = 0;
                        // this PC's player brushes the nearest fir, from where it stands
                        PlayerCharacter me = null;
                        var all = PlayerCharacter.allPlayerCharacters;
                        for (int i = 0; all != null && i < all.Count; i++) if (all[i] != null && all[i].isLocalPlayer) me = all[i];
                        if (me != null)
                        {
                            Vector3 p = me.transform.position;
                            int best = -1; float bestD = 64f;
                            foreach (var kv in grid)
                                foreach (int t in kv.Value) { float dx = firs[t].x - p.x, dz = firs[t].z - p.z, d = dx * dx + dz * dz; if (d < bestD && firs[t].height >= 3f) { bestD = d; best = t; } }
                            if (best >= 0) Brush(best, p.x - firs[best].x, p.z - firs[best].z, now, q, true, p, me.Pointer);
                        }
                    }
                    if (real >= nextBrush) { nextBrush = real + 0.1f; FindTrodden(); }
                    foreach (Strike k in strikes) if (firs[k.tree].height >= 1.5f) Bare(k.tree, k.clumps, k.dx, k.dz, now, q, k.mine, k.player, k.who);
                }
                strikes.Clear();
                if (loadState == 2) SendBrushes(at, now, Time.unscaledDeltaTime);
                using (Diag.Time("tree sway")) TreeSway.Tick(at, loadState == 2 && isle);
                bool bound = isle && Bind();
                Move(now, dt);
                if (bound) Draw();
                if (real >= nextState) nextState = real + 0.5f; else return;      // (a new string every frame is garbage)
                State = (loadState == 2 ? firs.Length + " firs" : loadState == 3 ? "the firs would not read: " + loadError : "reading the firs") + (bound || !isle ? "" : ", no lumps in the island's pack")
                    + "; crowns " + nowLoad[1].ToString("0.00") + " low and sunny (" + (change[1] * 60f).ToString("+0.00;-0.00;0") + " a minute), " + nowLoad[SnowClimate.Canopies - 2].ToString("0.00") + " high up"
                    + "; " + Brushes + " brushed (" + brushes.Count + " loading again)"
                    + "; " + Drops + " drops, " + falling.Count + " falling, " + lying.Count + " lying, " + Landed + " landed, " + Trodden + " trodden, " + SnowTrails.Pits + " pits in the snow; " + Drips + " drips (" + drips.Count + " now); " + near.Count + " firs near; quality " + q;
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
        readonly List<KeyValuePair<int, Rank>> lettingGo = new List<KeyValuePair<int, Rank>>();      // (kept: Look runs five times a second)
        void Look(float now, int q)
        {
            lettingGo.Clear();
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
                    if (thawed || slid) lettingGo.Add(new KeyValuePair<int, Rank>(t, r));
                }
            }
            // (a quick thaw in a thick wood can be more than there is room to show: a fair share, at random)
            int most = q == 1 ? 5 : q == 3 ? 24 : 12;
            while (lettingGo.Count > most) lettingGo.RemoveAt(random.Next(lettingGo.Count));
            foreach (var f in lettingGo) Drop(f.Key, f.Value, now, q);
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
            var seen = new HashSet<int>();
            foreach (Rank r in models[fir.model])
            {
                if (!seen.Add(r.clump)) continue;      // (each clump once, by the first of its ranks listed)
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
                var drop = new Lump { x = x, y = y, z = z, size = Rand(0.7f, 1.2f), ground = t.y - 0.4f };
                try
                {
                    if (Physics.Raycast(new Vector3(x, y - 0.2f, z), Vector3.down, out RaycastHit hit, 20f, ~((1 << 11) | (1 << 15)), QueryTriggerInteraction.Ignore) && hit.collider != null)
                    {
                        drop.ground = hit.point.y;
                        drop.landed = hit.collider;
                    }
                }
                catch (Exception) { }
                drips.Add(drop);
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
                    {
                        l.ground = hit.point.y;
                        l.landed = hit.collider;
                    }
                }
                catch (Exception) { }
                falling.Add(l);
                waiting.RemoveAt(i);
                if (l.powder) SnowEffects.Powder(new Vector3(l.x, l.y, l.z), 0.3f + l.size);
            }
            // (the wind that takes the lumps is WeatherDriver's, the flakes' own; it was (+2.2, -2.2) m/s2 times the blizzard)
            float windX = SnowFall.WindNow.x, windZ = SnowFall.WindNow.z;
            trailRoom = Math.Min(24f, trailRoom + 110f * dt);
            for (int i = falling.Count - 1; i >= 0; i--)
            {
                Lump l = falling[i];
                l.vy = Math.Max(-6.5f, l.vy - 8.5f * dt);      // (a lump of snow breaks up as it goes: slower than a stone)
                l.vx += (windX - l.vx) * 0.3f * dt; l.vz += (windZ - l.vz) * 0.3f * dt;
                l.x += l.vx * dt; l.y += l.vy * dt; l.z += l.vz * dt;
                l.turn += l.spin * dt;
                // a lump of snow sheds a fine veil all the way down, which hangs and drifts off down the wind (it was a clean
                // ball with one burst at the start)
                if (Trail > 0f && now >= l.trail && l.y > l.ground + 0.5f && trailRoom >= 1f)
                {
                    l.trail = now + Rand(0.06f, 0.1f) / Math.Min(2f, Trail);
                    if (SnowSpray.Mist(l.x + Rand(-0.05f, 0.05f), l.y, l.z + Rand(-0.05f, 0.05f), l.vx * 0.3f, l.vy * 0.25f, l.vz * 0.3f, 0.1f + 0.25f * l.size, Rand(0.10f, 0.16f), Rand(1.2f, 2f), 0.3f)) trailRoom -= 1f;
                }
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
                // the pit it makes in the snow, with a little rim, the bigger the deeper
                SnowTrails.Pit(l.x, l.z, 0.3f * l.size, 0.55f * l.size + 0.05f, 20f + 70f * l.size, 8f + 25f * l.size, l.landed);
                l.y = l.ground + l.size * 0.08f;
                // (in a thaw a lump of snow on the ground is gone in seconds: it melts into the old snow round it)
                float thaw = Math.Max(SnowClimate.WetAt(l.x, l.z), Math.Max(0f, Math.Min(1f, -change[SnowClimate.CrownBandAt(l.x, l.z)] * 350f)));
                l.lie = LieSeconds * Rand(0.7f, 1.3f) * (1f - 0.75f * thaw);
                l.until = now + l.lie;
                l.tip = 0f;
                if (lying.Count >= MostLying) lying.RemoveAt(0);
                lying.Add(l);
            }
            for (int i = lying.Count - 1; i >= 0; i--) if (now >= lying[i].until) lying.RemoveAt(i);
            // new snow buries what lies on the snow
            float burying = SnowClimate.Snowing * dt * 0.02f;
            if (burying > 0f) for (int i = 0; i < lying.Count; i++) { Lump l = lying[i]; l.y -= burying; lying[i] = l; }
            for (int i = drips.Count - 1; i >= 0; i--)
            {
                Lump l = drips[i];
                l.vy = Math.Max(-7f, l.vy - 9.81f * dt);
                l.y += l.vy * dt;
                if (l.y < l.ground)
                {
                    // a drop pocks the snow along the drip line (most of the snow under a fir in a thaw is pocked so)
                    SnowTrails.Pit(l.x, l.z, 0.025f, 0.06f, 12f, 3f, l.landed);
                    drips.RemoveAt(i);
                    continue;
                }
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
                float left = Math.Min(1f, (l.until - now) / Math.Max(1f, Math.Min(7f, l.lie * 0.6f)));      // (it sinks into the snow as it goes: over its last seven seconds, or most of a thaw's short lie)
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
