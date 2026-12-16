// Winter Walk: the firs' boughs against what is round them (2026-12-16; the user, of the versions of 2026-12-13, which moved
// boughs by formula, as stiff wholes: "rework the tree interactions. they currently do not rest up against the environment
// realistically, and fling out of the way cartoonishly when a player approaches branches").
//
// Each bough is a few rods that bend (BoughSim.cs). This driver gives them what they touch and the shader their bends:
//   - At rest: for every fir within RestReach of the camera, nearest first, rays find the surfaces by its boughs: the ground
//     as it is drawn, rocks, logs, other trunks and what is built, under each bough's ends and before each rod. A bough that
//     meets one is settled against it on a worker (its tip on the snow, its middle arched; along a wall; to one side of a
//     post), and lies there from then on. A few firs a frame: RestMs.
//   - Touched: each player this PC draws is three balls on thin legs, two capsules here. The boughs near one wake and are
//     stepped until they hang still again; nothing moves that is not touched. A bough put well aside drops its snow
//     (TreeSnow.Struck).
// The bends go to BWM/Fir (BwmCanopy.hlsl, BwmFirBend) as a row of a texture a fir: four texels a spray, its stem's start,
// middle and tip moved from where they grow, and the surface it lies against, over which the shader lays its needles, as it
// folds them round a body. Only the firs with a bend have a row; a small table finds it by the trunk's place. Every PC works
// this out from the players it sees; nothing is sent.
//
// Tests: Off, NoRest (boughs as they grow, through everything), State, Rest, EyeClip; TestPush stands a body at TestX, TestZ
// for TestSeconds (walking TestVX, TestVZ m/s); TestAgain settles the firs round the camera again. The numbers in BoughSim
// are live.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using V3 = System.Numerics.Vector3;

namespace WinterWalk
{
    internal static class TreeSway
    {
        public static bool Off, NoRest, TestAgain;
        public static string State = "not started", Rest = "";
        public static float RestReach = 80f, RestMs = 1f, BodyReach = 60f;
        public static float EyeClip = 0.5f;      // fronds thin out within this of this PC's player's eye (0: none; for shots from outside)
        public static float Sink = 0.3f, SinkMost = 0.22f;      // a bough presses this share of what it would be under into soft snow, and no further than that (m): its tips lie half buried
        public static float ShedAt = 0.12f;      // a bough a body has put this far aside (m) drops its snow
        public static bool TestPush; public static float TestX, TestZ, TestVX, TestVZ, TestSeconds = 3f;
        public static int Awake, Live, Used;

        const int RowTexels = 4096, RowCount = 256, TableSize = 1024, Capsules = 8;

        // a bough against a surface
        sealed class Lying
        {
            public int b;
            public V3[] settled = new V3[BoughSim.N], n1 = new V3[BoughSim.N], n2 = new V3[BoughSim.N];
            public float[] d1 = new float[BoughSim.N], d2 = new float[BoughSim.N];
            public V3[] face = new V3[4]; public float[] faceAt = new float[4], on = new float[4];      // by part: the surface its needles lie on, and how much it lies there
        }
        sealed class Fir
        {
            public int index; public float x, y, z, scale, height, reach; public float[] turn = new float[9]; public BoughModel model;
            public int stage;                    // 0 not looked at, 1 with the worker, 2 known
            public List<Lying> lying;            // (null: nothing)
            public ushort[] texels;              // its row, as halves (null: nothing bent)
            public int row = -1;
            public BoughSim sim; public float touched;
            public Lying[] by;                   // by bough, while it has a sim
        }
        sealed class Job { public Fir fir; public BoughSim sim; public float[] margin; public List<Lying> lying; public ushort[] texels; public int generation; public string failed; }

        static readonly Dictionary<int, Fir> known = new Dictionary<int, Fir>();
        static readonly List<Fir> live = new List<Fir>();
        static readonly Stack<BoughSim> pool = new Stack<BoughSim>();
        static readonly ConcurrentQueue<Job> done = new ConcurrentQueue<Job>();
        static readonly List<int> near = new List<int>(), queue = new List<int>();
        static int generation = -1, working, queued;
        static Vector3 queueAt = new Vector3(1e9f, 0f, 1e9f), lastCamera = new Vector3(1e9f, 0f, 1e9f);
        static float queueDue, waitUntil, nextState, nextTidy;

        // ---- the textures ----
        static Texture2D poses, staging, table;
        static readonly ushort[] stage = new ushort[RowTexels * 4];
        static readonly float[] tableData = new float[TableSize * 4];
        static GCHandle stagePin, tablePin;
        static readonly Fir[] rows = new Fir[RowCount];
        static bool tableDirty, made, failed;
        static int idInfo, idTable, idPoses, idBodyCount, idBodyA, idBodyB, idEye;
        static Il2CppStructArray<Vector4> bodyA, bodyB;

        static Texture2D New(int w, int h, TextureFormat f, string name)
        {
            var t = new Texture2D(w, h, f, false, true);
            t.name = "Winter Walk " + name; t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Point; t.hideFlags = HideFlags.HideAndDontSave;
            return t;
        }

        static bool Make()
        {
            if (made) return true;
            if (failed) return false;
            try
            {
                idInfo = Shader.PropertyToID("_BwmPoseInfo"); idTable = Shader.PropertyToID("_BwmPoseTable"); idPoses = Shader.PropertyToID("_BwmPoseTex");
                idBodyCount = Shader.PropertyToID("_BwmBodyCount"); idBodyA = Shader.PropertyToID("_BwmBodyA"); idBodyB = Shader.PropertyToID("_BwmBodyB"); idEye = Shader.PropertyToID("_BwmEye");
                bodyA = new Il2CppStructArray<Vector4>(Capsules); bodyB = new Il2CppStructArray<Vector4>(Capsules);
                poses = New(RowTexels, RowCount, TextureFormat.RGBAHalf, "boughs"); poses.Apply(false, true);
                staging = New(RowTexels, 1, TextureFormat.RGBAHalf, "boughs (a row)");
                table = New(TableSize, 1, TextureFormat.RGBAFloat, "boughs (the firs)");
                stagePin = GCHandle.Alloc(stage, GCHandleType.Pinned); tablePin = GCHandle.Alloc(tableData, GCHandleType.Pinned);
                tableDirty = true;
                made = true;
            }
            catch (Exception e) { failed = true; Plugin.L.LogWarning("Winter Walk: tree sway: no textures for the boughs (" + e.GetType().Name + ": " + e.Message + ")"); }
            return made;
        }

        // The part of a fir's row from texel 'from' up to 'to', to the graphics card
        static void Send(Fir f, int from, int to)
        {
            if (f.row < 0 || f.texels == null || to <= from) return;
            Buffer.BlockCopy(f.texels, from * 8, stage, from * 8, (to - from) * 8);
            staging.LoadRawTextureData(stagePin.AddrOfPinnedObject(), RowTexels * 8);
            staging.Apply(false, false);
            Graphics.CopyTexture(staging, 0, 0, from, 0, to - from, 1, poses, 0, 0, from, f.row);
        }
        static bool TakeRow(Fir f)
        {
            if (f.row >= 0) return true;
            for (int i = 0; i < RowCount; i++) if (rows[i] == null) { rows[i] = f; f.row = i; tableDirty = true; return true; }
            return false;
        }
        // With more bent firs than rows (the mountain's forest has 800 within RestReach), the nearest have them, and the bends
        // fade out before the last of those
        static readonly List<KeyValuePair<float, Fir>> ranked = new List<KeyValuePair<float, Fir>>();
        static float fadeTo = 86f;
        static void Rank(Vector3 camera)
        {
            ranked.Clear();
            foreach (Fir f in known.Values) if (f.texels != null) ranked.Add(new KeyValuePair<float, Fir>(f.sim != null ? 0f : Away(f.index, camera), f));
            if (ranked.Count <= RowCount) { fadeTo = RestReach + 6f; }
            else
            {
                ranked.Sort((a, b) => a.Key.CompareTo(b.Key));
                for (int i = RowCount; i < ranked.Count; i++) FreeRow(ranked[i].Value);
                fadeTo = Math.Min(RestReach + 6f, (float)Math.Sqrt(ranked[RowCount].Key) - 2f);
            }
            for (int i = 0; i < Math.Min(RowCount, ranked.Count); i++)
            {
                Fir f = ranked[i].Value;
                if (f.row < 0 && TakeRow(f)) Send(f, 0, f.texels.Length / 4);
            }
        }
        static void FreeRow(Fir f) { if (f.row >= 0) { rows[f.row] = null; f.row = -1; tableDirty = true; } }
        static void SendTable()
        {
            if (!tableDirty) return;
            tableDirty = false;
            Array.Clear(tableData, 0, tableData.Length);
            Used = 0;
            foreach (Fir f in rows)
            {
                if (f == null) continue;
                Used++;
                uint h;
                unchecked { h = ((uint)(int)Math.Floor(f.x * 4f) * 73856093u) ^ ((uint)(int)Math.Floor(f.z * 4f) * 19349663u); }
                h ^= h >> 13;
                for (uint i = 0; i < 16; i++)
                {
                    int at = (int)((h + i) & (TableSize - 1)) * 4;
                    if (tableData[at + 2] != 0f) continue;
                    tableData[at] = f.x; tableData[at + 1] = f.z; tableData[at + 2] = f.row + 1; tableData[at + 3] = f.sim != null ? 1f : 0f;
                    break;
                }
            }
            table.LoadRawTextureData(tablePin.AddrOfPinnedObject(), TableSize * 16);
            table.Apply(false, false);
        }

        static ushort H(float v) => BitConverter.HalfToUInt16Bits((Half)v);
        static readonly int[] Mid = { 1, 4, 6, 8 };
        // A bough's sprays as they lie now, into its fir's row
        static void Write(ushort[] into, BoughSim s, int b, Lying l, ref int from, ref int to)
        {
            int o = b * BoughSim.N;
            for (int part = 0; part < 4; part++)
            {
                int i = s.Model.part[b * 4 + part];
                if (i < 0) continue;
                int m = o + Mid[part], at = i * 16;
                V3 a = part < 2 ? V3.Zero : s.at[o + 1] - s.rest[o + 1], c = s.at[m] - s.rest[m], t = s.at[m + 1] - s.rest[m + 1];
                V3 face = l != null ? l.face[part] : V3.Zero;
                bool any = face != V3.Zero || a.LengthSquared() + c.LengthSquared() + t.LengthSquared() > 1e-6f;
                into[at] = H(a.X); into[at + 1] = H(a.Y); into[at + 2] = H(a.Z); into[at + 3] = H(any ? 1f / Math.Max(0.05f, s.length[m] + s.length[m + 1]) : 0f);
                into[at + 4] = H(c.X); into[at + 5] = H(c.Y); into[at + 6] = H(c.Z); into[at + 7] = H(l != null ? l.on[part] : 0f);
                into[at + 8] = H(t.X); into[at + 9] = H(t.Y); into[at + 10] = H(t.Z); into[at + 11] = 0;
                into[at + 12] = H(face.X); into[at + 13] = H(face.Y); into[at + 14] = H(face.Z); into[at + 15] = H(l != null ? l.faceAt[part] : 0f);
                if (i * 4 < from) from = i * 4;
                if (i * 4 + 4 > to) to = i * 4 + 4;
            }
        }

        static Fir Know(int i)
        {
            if (known.TryGetValue(i, out Fir f)) return f;
            f = new Fir { index = i };
            TreeSnow.FirInfo(i, out f.x, out f.y, out f.z, out f.height, out f.reach);
            f.model = TreeSnow.FirShape(i, f.turn, out f.scale);
            if (f.model == null) f.stage = 2;
            known[i] = f;
            return f;
        }

        // ---- what is round a fir ----
        // A collider's kind: 0 nothing to a bough, 1 the ground, 2 something solid, 3 a fir's or another tree's trunk
        static readonly Dictionary<int, byte> kinds = new Dictionary<int, byte>();
        static readonly Dictionary<int, Bounds> boxes = new Dictionary<int, Bounds>();
        const int Mask = ~((1 << 8) | (1 << 11) | (1 << 13) | (1 << 15));      // (not things that are carried, players, or what only they meet)
        static Transform dressing;
        static byte Kind(Collider c)
        {
            int id = c.GetInstanceID();
            if (kinds.TryGetValue(id, out byte k)) return k;
            Transform t = c.transform;
            string name = t.name;
            if (name.StartsWith("Island ", StringComparison.Ordinal) || name.StartsWith("Piste Sheet", StringComparison.Ordinal) || name == "Shed Lids") k = 1;
            else if (c.attachedRigidbody != null) k = 0;
            else
            {
                if (dressing == null) dressing = Dresser.Holder;      // (a search of the whole scene by name took 18 ms of a walk's first look)
                if (dressing != null && t.IsChildOf(dressing))
                {
                    // (a copy stands straight under its cell, named for its kind: a rock, a log, or a fir's model's number)
                    for (Transform up = t; up != null && up != dressing; up = up.parent)
                    {
                        Transform p = up.parent;
                        if (p != null && p.name.StartsWith("cell ", StringComparison.Ordinal)) { name = up.name; break; }
                    }
                    k = name.StartsWith("rock", StringComparison.Ordinal) || name.StartsWith("Litter_", StringComparison.Ordinal) ? (byte)2 : name.Length > 0 && char.IsDigit(name[0]) ? (byte)3 : (byte)0;
                }
                else { Vector3 e = c.bounds.extents; k = e.x <= 25f && e.y <= 25f && e.z <= 25f ? (byte)2 : (byte)0; }
            }
            kinds[id] = k;
            if (k >= 2) boxes[id] = c.bounds;
            return k;
        }

        // The highest the climate's 8 m grid has the ground round there (the rays find it exactly)
        static float Coarse(float x, float z) => Math.Max(Math.Max(SnowClimate.ElevAt(x - 4f, z - 4f), SnowClimate.ElevAt(x + 4f, z - 4f)), Math.Max(SnowClimate.ElevAt(x - 4f, z + 4f), SnowClimate.ElevAt(x + 4f, z + 4f)));

        struct Solid { public float x0, x1, y0, y1, z0, z1; }
        static readonly List<Solid> solids = new List<Solid>();
        static readonly HashSet<int> seen = new HashSet<int>();
        static int rays;

        // The first ground or solid thing under a point, from 'top' down to 'bottom' (heights over the trunk's foot)
        static bool Under(Fir f, V3 at, float top, float bottom, out V3 n, out V3 p, out byte kind)
        {
            n = V3.UnitY; p = at; kind = 0;
            for (int tries = 0; tries < 3 && top > bottom; tries++)
            {
                rays++;
                if (!Physics.Raycast(new Vector3(f.x + at.X, f.y + top, f.z + at.Z), Vector3.down, out RaycastHit hit, top - bottom, Mask, QueryTriggerInteraction.Ignore)) return false;
                Vector3 hp = hit.point;
                kind = Kind(hit.collider);
                // (a beam or a roof the bough is well under is not what it lies on)
                if (kind == 1 || kind == 2 && hp.y - f.y - at.Y < 0.9f) { Vector3 hn = hit.normal; n = new V3(hn.x, hn.y, hn.z); p = new V3(hp.x - f.x, hp.y - f.y, hp.z - f.z); return true; }
                top = hp.y - f.y - 0.03f;
            }
            return false;
        }

        // What a rod meets on its way out: where, which way it faces, and the box it stands in
        static bool Before(Fir f, V3 a, V3 b, out V3 n, out V3 p, out Solid box)
        {
            n = V3.Zero; p = b; box = default;
            V3 d = b - a; float l = d.Length();
            if (l < 0.05f) return false;
            d /= l;
            rays++;
            if (!Physics.Raycast(new Vector3(f.x + a.X, f.y + a.Y, f.z + a.Z), new Vector3(d.X, d.Y, d.Z), out RaycastHit hit, l + 0.1f, Mask, QueryTriggerInteraction.Ignore)) return false;
            Collider c = hit.collider;
            if (Kind(c) < 2) return false;
            Vector3 hp = hit.point, hn = hit.normal;
            p = new V3(hp.x - f.x, hp.y - f.y, hp.z - f.z); n = new V3(hn.x, hn.y, hn.z);
            box = Box(c, f);
            return true;
        }
        static Solid Box(Collider c, Fir f)
        {
            if (!boxes.TryGetValue(c.GetInstanceID(), out Bounds bb)) bb = c.bounds;
            Vector3 lo = bb.min, hi = bb.max;
            return new Solid { x0 = lo.x - f.x, x1 = hi.x - f.x, y0 = lo.y - f.y, y1 = hi.y - f.y, z0 = lo.z - f.z, z1 = hi.z - f.z };
        }

        static readonly int[] Tips = { 2, 5, 7, 9 }, Others = { 1, 4, 6, 8 };
        static readonly int[][] Runs = { new[] { 0, 1, 2 }, new[] { 3, 4, 5 }, new[] { 1, 6, 7 }, new[] { 1, 8, 9 } };

        // The surfaces round a fir's boughs (the main thread: rays). Null when nothing is near any of them
        static Job Gather(Fir f)
        {
            BoughSim s;
            lock (pool) s = pool.Count > 0 ? pool.Pop() : new BoughSim();
            s.Reset(f.model, f.turn, f.scale);
            // what stands round it
            solids.Clear(); seen.Clear();
            for (int at = 0; at < 3; at++)
            {
                if (at > 0 && f.height < 2.5f) break;
                float up = at == 0 ? 0.12f : at == 1 ? 0.45f : 0.75f, radius = f.reach * (at == 0 ? 1f : at == 1 ? 0.7f : 0.4f);
                foreach (Collider c in Physics.OverlapSphere(new Vector3(f.x, f.y + f.height * up, f.z), radius, Mask, QueryTriggerInteraction.Ignore))
                {
                    if (c == null || !seen.Add(c.GetInstanceID())) continue;
                    byte k = Kind(c);
                    if (k < 2) continue;
                    if (k == 3) { Vector3 tp = c.transform.position; if (Math.Abs(tp.x - f.x) + Math.Abs(tp.z - f.z) < 0.05f) continue; }      // (its own trunk)
                    solids.Add(Box(c, f));
                }
            }
            float first = float.MaxValue;
            for (int b = 0; b < s.Boughs; b++) first = Math.Min(first, s.rest[b * BoughSim.N].Y);
            bool any = false;
            var margins = new float[s.Boughs];
            for (int b = 0; b < s.Boughs; b++)
            {
                int o = b * BoughSim.N;
                // (boughs laid on the snow lie on one another, the higher the further from it)
                float margin = 0.04f + Math.Clamp((s.rest[o].Y - first) * 0.08f, 0f, 0.2f);
                margins[b] = margin;
                V3 lo = s.rest[o], hi = s.rest[o];
                for (int k = 1; k < BoughSim.N; k++) if (s.has[o + k]) { lo = V3.Min(lo, s.rest[o + k]); hi = V3.Max(hi, s.rest[o + k]); }
                bool beside = false;
                foreach (Solid q in solids) if (q.x0 < hi.X + 0.15f && q.x1 > lo.X - 0.15f && q.z0 < hi.Z + 0.15f && q.z1 > lo.Z - 0.15f && q.y0 < hi.Y + 0.1f && q.y1 > lo.Y - 0.5f) { beside = true; break; }
                V3 tip = s.rest[o + 2];
                float ground = Coarse(f.x + tip.X, f.z + tip.Z) - f.y;
                if (!beside && lo.Y - ground > 1f) continue;
                bool surfaced = Lay(f, s, o, Tips, ground, margin);
                if (surfaced) Lay(f, s, o, Others, ground, margin);
                if (beside) foreach (int[] run in Runs) surfaced |= Meet(f, s, o, run, margin);
                s.surfaced[b] = surfaced;
                any |= surfaced;
            }
            if (!any) { lock (pool) pool.Push(s); return null; }
            return new Job { fir = f, sim = s, margin = margins, generation = generation };
        }

        // What lies under some of a bough's points
        static bool Lay(Fir f, BoughSim s, int o, int[] points, float ground, float margin)
        {
            bool near1 = false;
            foreach (int k in points)
            {
                if (!s.has[o + k]) continue;
                V3 at = s.rest[o + k];
                float top = Math.Max(Math.Max(s.rest[o].Y, at.Y) + 0.4f, Math.Min(ground + 0.6f, at.Y + 4f));
                if (!Under(f, at, top, at.Y - 0.6f, out V3 n, out V3 p, out byte kind)) continue;
                float d = V3.Dot(n, p) + margin;
                if (kind == 1) d -= Math.Clamp((d - V3.Dot(n, at)) * Sink, 0f, SinkMost) * s.far[o + k];
                s.n1[o + k] = n; s.d1[o + k] = d;
                if (V3.Dot(n, at) - d < 0.3f) near1 = true;
            }
            return near1;
        }

        // What stands in the way of a run of a bough's rods
        static bool Meet(Fir f, BoughSim s, int o, int[] run, float margin)
        {
            if (!s.has[o + run[1]]) return false;
            for (int r = 0; r < 2; r++)
            {
                if (!Before(f, s.rest[o + run[r]], s.rest[o + run[r + 1]], out V3 n, out V3 p, out Solid box)) continue;
                // a thing narrow across the bough's way: the bough goes to its nearer side, not back from it
                V3 way = s.rest[o + run[r + 1]] - s.rest[o]; way.Y = 0f;
                float wl = way.Length();
                if (wl > 0.1f)
                {
                    way /= wl;
                    var across = new V3(-way.Z, 0f, way.X);
                    float least = 9f, most = -9f;
                    for (int c = 0; c < 4; c++) { float v = V3.Dot(new V3((c & 1) == 0 ? box.x0 : box.x1, 0f, (c & 2) == 0 ? box.z0 : box.z1) - s.rest[o], across); least = Math.Min(least, v); most = Math.Max(most, v); }
                    float right = most + 0.08f, left = least - 0.08f, shift = Math.Abs(right) < Math.Abs(left) ? right : left;
                    V3 toThing = p - s.rest[o]; toThing.Y = 0f;
                    if (Math.Abs(shift) < 0.42f * Math.Max(0.3f, toThing.Length()) && p.Y < box.y1 - 0.15f)
                    {
                        n = across * Math.Sign(shift);
                        p = s.rest[o] + across * shift;
                    }
                }
                float d = V3.Dot(n, p) + (Math.Abs(n.Y) > 0.5f ? margin : 0.05f);
                for (int later = r + 1; later <= 2; later++) { s.n2[o + run[later]] = n; s.d2[o + run[later]] = d; }
                if (run[0] == 0 && r == 0) for (int k = 6; k < 10; k++) if (s.has[o + k]) { s.n2[o + k] = n; s.d2[o + k] = d; }      // (and what grows on it)
                return true;
            }
            return false;
        }

        // How its boughs lie (a worker)
        static void Solve(Job j)
        {
            try
            {
                BoughSim s = j.sim;
                j.lying = new List<Lying>();
                j.texels = new ushort[s.Model.sprays.Length * 16];
                int from = 0, to = 0;
                for (int b = 0; b < s.Boughs; b++)
                {
                    if (!s.surfaced[b]) continue;
                    s.Settle(b);
                    int o = b * BoughSim.N;
                    var l = new Lying { b = b };
                    for (int k = 0; k < BoughSim.N; k++) { l.settled[k] = s.settled[o + k]; l.n1[k] = s.n1[o + k]; l.n2[k] = s.n2[o + k]; l.d1[k] = s.d1[o + k]; l.d2[k] = s.d2[o + k]; }
                    for (int part = 0; part < 4; part++)
                    {
                        // the surface nearest the spray's middle or tip is the one its needles lie on
                        float least = 0.35f;
                        for (int k = Mid[part]; k <= Mid[part] + 1; k++)
                        {
                            if (!s.has[o + k]) continue;
                            for (int which = 0; which < 2; which++)
                            {
                                V3 n = which == 0 ? s.n1[o + k] : s.n2[o + k];
                                if (n == V3.Zero) continue;
                                float d = which == 0 ? s.d1[o + k] : s.d2[o + k], over = V3.Dot(n, s.settled[o + k]) - d;
                                if (over >= least) continue;
                                least = over;
                                l.face[part] = n; l.faceAt[part] = d - (which == 0 || Math.Abs(n.Y) > 0.5f ? j.margin[b] * 0.75f : 0.03f);
                                l.on[part] = Math.Clamp(1f - over / 0.2f, 0f, 1f);
                            }
                        }
                    }
                    j.lying.Add(l);
                    Write(j.texels, s, b, l, ref from, ref to);
                }
            }
            catch (Exception e) { j.failed = e.GetType().Name + ": " + e.Message; }
            done.Enqueue(j);
        }

        static void Forget()
        {
            foreach (Fir f in known.Values) if (f.sim != null) { lock (pool) pool.Push(f.sim); f.sim = null; }
            known.Clear(); live.Clear(); queue.Clear(); queued = 0; kinds.Clear(); boxes.Clear(); dressing = null;
            for (int i = 0; i < RowCount; i++) rows[i] = null;
            tableDirty = true;
            queueAt = new Vector3(1e9f, 0f, 1e9f);
        }

        static int settledCount, freeCount;
        static float slowest, slowestAt;
        static void StepRest(Vector3 camera)
        {
            float now = Time.unscaledTime;
            if (generation != WalkRuntime.Generation || TestAgain) { generation = WalkRuntime.Generation; TestAgain = false; Forget(); settledCount = freeCount = 0; }
            float jx = camera.x - lastCamera.x, jz = camera.z - lastCamera.z;
            if (jx * jx + jz * jz > 30f * 30f) waitUntil = now + 1.2f;      // (a jump: the dressing round the new place wakes first)
            lastCamera = camera;

            while (done.TryDequeue(out Job j))
            {
                working--;
                Fir f = j.fir;
                bool mine = j.generation == generation && known.TryGetValue(f.index, out Fir same) && same == f;
                if (j.failed != null) { WalkRuntime.Warn("tree sway, settling a fir's boughs", new Exception(j.failed)); f.stage = 2; }
                else if (mine)
                {
                    f.stage = 2; f.lying = j.lying;
                    settledCount++;
                    if (f.sim != null)
                    {
                        // (a player is in it already: its boughs learn what they lie on and go there by themselves)
                        Learn(f);
                        foreach (Lying l in f.lying) { f.sim.awake[l.b] = true; f.sim.still[l.b] = 0f; }
                    }
                    else { f.texels = j.texels; if (TakeRow(f)) Send(f, 0, f.texels.Length / 4); }
                }
                lock (pool) pool.Push(j.sim);
            }

            if (NoRest || now < waitUntil || Dresser.Busy) return;
            float qx = camera.x - queueAt.x, qz = camera.z - queueAt.z;
            if (qx * qx + qz * qz > 8f * 8f || now > queueDue)
            {
                queueAt = camera; queueDue = now + 6f;
                TreeSnow.FirsNear(camera.x, camera.z, RestReach, near);
                queue.Clear(); queued = 0;
                foreach (int i in near)
                {
                    if (known.TryGetValue(i, out Fir f) && f.stage > 0) continue;
                    TreeSnow.FirInfo(i, out float x, out _, out float z, out float height, out _);
                    if (height < 0.7f || (x - camera.x) * (x - camera.x) + (z - camera.z) * (z - camera.z) > RestReach * RestReach) continue;
                    queue.Add(i);
                }
                queue.Sort((a, b) => Away(a, camera).CompareTo(Away(b, camera)));
            }
            float until = Time.realtimeSinceStartup + (StartFade.Holding ? 8f : RestMs) * 0.001f;
            while (queued < queue.Count && working < 24)
            {
                // (in the mountain's forest every row is taken by the firs nearest: none further off would be drawn bent)
                if (ranked.Count > RowCount && Away(queue[queued], camera) > (fadeTo + 8f) * (fadeTo + 8f)) break;
                Fir f = Know(queue[queued++]);
                if (f.stage != 0) continue;
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                Job j = Gather(f);
                float took = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000f / System.Diagnostics.Stopwatch.Frequency;
                if (took > slowest) { slowest = took; slowestAt = now; }
                if (j == null) { f.stage = 2; freeCount++; }
                else { f.stage = 1; working++; ThreadPool.QueueUserWorkItem(_ => Solve(j)); }
                if (Time.realtimeSinceStartup >= until) break;
            }
            if (now >= nextTidy)
            {
                // the firs left behind
                nextTidy = now + 0.5f;
                near.Clear();
                foreach (Fir f in known.Values) if (f.sim == null && f.stage != 1 && Away(f.index, camera) > (RestReach + 25f) * (RestReach + 25f)) near.Add(f.index);
                foreach (int i in near) { FreeRow(known[i]); known.Remove(i); }
                Rank(camera);
            }
        }
        static float Away(int i, Vector3 camera) { TreeSnow.FirInfo(i, out float x, out _, out float z, out _, out _); return (x - camera.x) * (x - camera.x) + (z - camera.z) * (z - camera.z); }

        // A fir's sim takes what its boughs lie on
        static void Learn(Fir f)
        {
            Array.Clear(f.by, 0, f.by.Length);
            if (f.lying == null) return;
            foreach (Lying l in f.lying)
            {
                int o = l.b * BoughSim.N;
                f.by[l.b] = l; f.sim.surfaced[l.b] = true;
                for (int k = 0; k < BoughSim.N; k++) { f.sim.settled[o + k] = l.settled[k]; f.sim.n1[o + k] = l.n1[k]; f.sim.n2[o + k] = l.n2[k]; f.sim.d1[o + k] = l.d1[k]; f.sim.d2[o + k] = l.d2[k]; }
            }
        }

        // ---- the players ----
        struct Body { public V3 hip, head, foot, knee, wasHip, wasHead, wasFoot, wasKnee; public float d2; public bool local; public IntPtr who; }
        static readonly List<Body> bodies = new List<Body>();
        static readonly Dictionary<long, Body> last = new Dictionary<long, Body>();
        static float testUntil, testFrom; static Vector3 testAt;
        const float HipR = 0.25f, HeadR = 0.19f, LegR = 0.13f;

        static void Add(long key, Vector3 p, float headUp, Vector3 head, bool local, IntPtr who, float d2)
        {
            float feet = p.y - 0.75f, hipUp = Math.Min(0.66f, Math.Max(0.3f, headUp - 0.35f));
            var b = new Body
            {
                local = local, who = who, d2 = d2,
                hip = new V3(p.x, feet + hipUp, p.z), head = new V3(head.x, feet + Math.Max(headUp, hipUp + 0.05f), head.z),
                foot = new V3(p.x, feet + 0.12f, p.z), knee = new V3(p.x, feet + Math.Max(0.15f, hipUp - 0.2f), p.z),
            };
            if (last.TryGetValue(key, out Body was) && (was.hip - b.hip).LengthSquared() < 3f * 3f) { b.wasHip = was.hip; b.wasHead = was.head; b.wasFoot = was.foot; b.wasKnee = was.knee; }
            else { b.wasHip = b.hip; b.wasHead = b.head; b.wasFoot = b.foot; b.wasKnee = b.knee; }      // (a teleport is no push)
            last[key] = b;
            bodies.Add(b);
        }

        static void Players(Vector3 camera, float now)
        {
            bodies.Clear();
            Il2CppSystem.Collections.Generic.List<PlayerCharacter> all = PlayerCharacter.allPlayerCharacters;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                PlayerCharacter pc = all[i];
                if (pc == null) continue;
                Vector3 p = pc.transform.position;
                float cx = p.x - camera.x, cz = p.z - camera.z, d2 = cx * cx + cz * cz;
                if (d2 > BodyReach * BodyReach) continue;
                bool local = pc.isLocalPlayer;
                Vector3 head = p; float up = 1.37f;
                if (SnowCoat.HeadOf(pc.Pointer, out Vector3 h) && Math.Abs(h.x - p.x) + Math.Abs(h.z - p.z) < 0.9f) { head = h; up = Math.Min(1.6f, Math.Max(0.35f, h.y - p.y + 0.75f)); }
                if (local && Math.Abs(camera.x - p.x) + Math.Abs(camera.z - p.z) < 0.6f) up = Math.Max(up, camera.y - p.y + 0.75f);
                Add(pc.Pointer.ToInt64(), p, up, head, local, pc.Pointer, d2);
            }
            if (TestPush) { TestPush = false; testFrom = now; testUntil = now + TestSeconds; testAt = TestX != 0f || TestZ != 0f ? new Vector3(TestX, camera.y, TestZ) : camera; }
            if (now < testUntil)
            {
                float x = testAt.x + TestVX * (now - testFrom), z = testAt.z + TestVZ * (now - testFrom), ground = testAt.y;
                for (float top = testAt.y + 50f; top > testAt.y - 60f;)
                {
                    if (!Physics.Raycast(new Vector3(x, top, z), Vector3.down, out RaycastHit hit, 120f, 1 << 10, QueryTriggerInteraction.Ignore)) break;
                    Vector3 hp = hit.point;
                    if (Kind(hit.collider) == 1) { ground = hp.y; break; }
                    top = hp.y - 0.05f;
                }
                Vector3 p = new Vector3(x, ground + 0.75f, z);
                Add(-1, p, 1.37f, p, false, IntPtr.Zero, (x - camera.x) * (x - camera.x) + (z - camera.z) * (z - camera.z));
            }
            if (last.Count > 64) last.Clear();
            bodies.Sort((a, b) => a.d2.CompareTo(b.d2));
            if (bodies.Count > Capsules / 2) bodies.RemoveRange(Capsules / 2, bodies.Count - Capsules / 2);
        }

        static readonly TouchBody[] touch = new TouchBody[Capsules];
        static Fir writing; static int writeFrom, writeTo;
        static readonly Action<int> wrote = b => Write(writing.texels, writing.sim, b, writing.by[b], ref writeFrom, ref writeTo);

        static void StepLive(float now, float dt)
        {
            foreach (Body b in bodies)
            {
                TreeSnow.FirsNear(b.hip.X, b.hip.Z, 7f, near);
                foreach (int i in near)
                {
                    TreeSnow.FirInfo(i, out float x, out float y, out float z, out float height, out float reach);
                    float dx = b.hip.X - x, dz = b.hip.Z - z, r = reach + 0.8f;
                    if (height < 0.7f || dx * dx + dz * dz > r * r || b.head.Y < y - 0.5f || b.foot.Y > y + height) continue;
                    Fir f = Know(i);
                    if (f.model == null) continue;
                    f.touched = now;
                    if (f.sim != null || live.Count >= 24) continue;
                    if (!TakeRow(f))
                    {
                        Fir worst = null; float most = 0f;
                        foreach (Fir r1 in rows) if (r1.sim == null) { float d = Away(r1.index, new Vector3(b.hip.X, 0f, b.hip.Z)); if (d > most) { most = d; worst = r1; } }
                        if (worst == null) continue;
                        FreeRow(worst); TakeRow(f);
                    }
                    if (f.texels == null) f.texels = new ushort[f.model.sprays.Length * 16];
                    lock (pool) f.sim = pool.Count > 0 ? pool.Pop() : new BoughSim();
                    f.sim.Reset(f.model, f.turn, f.scale);
                    f.by = new Lying[f.model.Boughs];
                    Learn(f);
                    Array.Copy(f.sim.settled, f.sim.at, f.model.Boughs * BoughSim.N);
                    Send(f, 0, f.texels.Length / 4);
                    live.Add(f);
                    tableDirty = true;
                }
            }
            Awake = 0;
            for (int n = live.Count - 1; n >= 0; n--)
            {
                Fir f = live[n];
                int count = 0;
                var foot = new V3(f.x, f.y, f.z);
                foreach (Body b in bodies)
                {
                    float dx = b.hip.X - f.x, dz = b.hip.Z - f.z, r = f.reach + 1.2f;
                    if (dx * dx + dz * dz > r * r) continue;
                    touch[count++] = new TouchBody { a = b.hip - foot, b = b.head - foot, wasA = b.wasHip - foot, wasB = b.wasHead - foot, radius = HipR, radiusB = HeadR };
                    touch[count++] = new TouchBody { a = b.foot - foot, b = b.knee - foot, wasA = b.wasFoot - foot, wasB = b.wasKnee - foot, radius = LegR, radiusB = LegR };
                }
                writing = f; writeFrom = int.MaxValue; writeTo = 0;
                int on = dt > 1e-5f ? f.sim.Advance(dt, touch, count, wrote) : 1;
                Awake += on;
                if (writeTo > writeFrom) Send(f, writeFrom, writeTo);
                if (count > 0) Shed(f);
                if (on == 0 && now - f.touched > 1f)
                {
                    // everything hangs still again: the row keeps how it lies, or goes back if nothing is bent
                    lock (pool) pool.Push(f.sim);
                    f.sim = null; f.by = null;
                    live.RemoveAt(n);
                    if (f.lying == null && f.stage == 2) { FreeRow(f); f.texels = null; }
                    tableDirty = true;
                }
            }
            Live = live.Count;
        }

        // The boughs a body has put aside drop their snow
        static void Shed(Fir f)
        {
            uint clumps = 0;
            for (int b = 0; b < f.sim.Boughs; b++)
            {
                if (f.sim.struck[b] < ShedAt) continue;
                f.sim.struck[b] = 0f;
                int i = f.model.part[b * 4];
                if (i >= 0 && f.model.sprays[i].code > 0) clumps |= 1u << ((f.model.sprays[i].code - 1) >> 2);
            }
            if (clumps == 0) return;
            Body best = bodies[0]; float d = float.MaxValue;
            foreach (Body b in bodies) { float dx = b.hip.X - f.x, dz = b.hip.Z - f.z, e = dx * dx + dz * dz; if (e < d) { d = e; best = b; } }
            TreeSnow.Struck(f.index, clumps, best.hip.X - f.x, best.hip.Z - f.z, best.local, new Vector3(best.hip.X, best.foot.Y + 0.63f, best.hip.Z), best.who);
        }

        // Compiled behind the start of the walk's black screen: left to their first use, they held up the first frame by a wood
        // for 9 to 36 ms
        static bool warmed;
        static void Warm()
        {
            warmed = true;
            try
            {
                const System.Reflection.BindingFlags own = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly;
                foreach (Type t in new[] { typeof(BoughSim), typeof(TreeSway) })
                    foreach (System.Reflection.MethodInfo m in t.GetMethods(own)) if (!m.ContainsGenericParameters) System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(m.MethodHandle);
            }
            catch (Exception e) { WalkRuntime.Warn("tree sway, warming up", e); }
        }

        internal static void Tick(Vector3 camera, bool ready)
        {
            if (!warmed) Warm();
            if (!Make()) { State = "no textures"; return; }
            Shader.SetGlobalVector(idEye, new Vector4(camera.x, camera.y, camera.z, !Off && ready ? EyeClip : 0f));
            if (Off || !ready)
            {
                Shader.SetGlobalVector(idInfo, default);
                State = Off ? "off" : "waiting for the firs";
                return;
            }
            float now = Time.time, dt = Math.Min(Time.deltaTime, 0.1f);
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            StepRest(camera);
            long t1 = System.Diagnostics.Stopwatch.GetTimestamp();
            Players(camera, now);
            StepLive(now, dt);
            SendTable();
            long t2 = System.Diagnostics.Stopwatch.GetTimestamp();
            int c = 0;
            if (live.Count > 0)
            {
                foreach (Body b in bodies)
                {
                    bodyA[c] = new Vector4(b.hip.X, b.hip.Y, b.hip.Z, HipR); bodyB[c++] = new Vector4(b.head.X, b.head.Y, b.head.Z, HeadR);
                    bodyA[c] = new Vector4(b.foot.X, b.foot.Y, b.foot.Z, LegR); bodyB[c++] = new Vector4(b.knee.X, b.knee.Y, b.knee.Z, LegR);
                }
                Shader.SetGlobalVectorArray(idBodyA, bodyA); Shader.SetGlobalVectorArray(idBodyB, bodyB);
            }
            Shader.SetGlobalFloat(idBodyCount, c);
            Shader.SetGlobalTexture(idPoses, poses); Shader.SetGlobalTexture(idTable, table);
            Shader.SetGlobalVector(idInfo, new Vector4(1f, TableSize - 1, fadeTo * 0.82f, fadeTo));
            double ms = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            restMs += ((t1 - t0) * ms - restMs) * 0.05; liveMs += ((t2 - t1) * ms - liveMs) * 0.05;
            if (Time.unscaledTime < nextState) return;
            nextState = Time.unscaledTime + 0.5f;
            State = Live + " firs touched, " + Awake + " boughs moving; " + Used + " rows; " + bodies.Count + " bodies; " + liveMs.ToString("0.00") + " ms + " + restMs.ToString("0.00") + " ms settling";
            Rest = known.Count + " firs known, " + settledCount + " settled against something, " + freeCount + " free, " + (queue.Count - queued) + " to do, " + working + " with the worker, " + rays + " rays; the slowest look " + slowest.ToString("0.0") + " ms, " + (Time.unscaledTime - slowestAt).ToString("0") + " s ago";
        }
        static double restMs, liveMs;
    }
}
