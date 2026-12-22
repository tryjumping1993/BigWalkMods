// Winter Walk: tracks in the snow, kept and weathered (docs/winter-isle-snow-plan.md, stage 2).
//
// Whoever moves over the Winter Isle's snow presses it down and pushes some of it aside: walking treads an uneven trench
// with a low bank either side, sliding (anything fast) a smoother groove. Into fresh powder a track goes deeper, cutting
// through what has fallen. The track then weathers with the snowpack (SnowClimate): snow that falls after it fills it in
// and masks its banks, melt uncovers it again, and on bare ground there is nothing to see. A later pass over a track
// deepens it a little, up to a limit.
//
// How: each touched texel (6.25 cm) of the island keeps the relief its last pass left (millimetres, in steps of 2 mm),
// the snowpack's net change at that moment (SnowClimate.Net: fallen minus melted) and which pass made it. They are kept
// in 2 m blocks inside 16 m tiles, made only where something has passed, for the whole island (nothing is forgotten as it
// used to be 100 m away; saving to disk and sharing with the other players are the next stage). What a player sees is
// the relief as weathered now: a 64 m window of it round the camera lives in a texture the ground shader reads (BWM/Snow,
// "_BwmTrail..." globals; 128 is untouched, a step is 2 mm), refreshed a few blocks a frame and sent in 4 m tiles as they
// change, the same frame (TileUpload; until 2026-12-13 the whole window at most ten times a second). Since that day a
// walker's trough is shallow with soft walls as wide as it is deep (the user: the tracks looked "like tiered cliffs rather
// than smooth graduations of powder"), and the feet press their own prints into a finer window (SnowSteps). Every PC records from where it sees the players itself; the host's record is the one saved and handed to the
// others (SnowTrails.Sync.cs, stage 3).
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace WinterWalk
{
    public partial class SnowTrails : MonoBehaviour
    {
        public SnowTrails(IntPtr ptr) : base(ptr) { }

        const int N = 1024;                    // the window's side in texels (a power of two: it wraps)
        const float Texel = 0.0625f;           // metres per texel: the window is 64 m across
        const int TileBits = 8, TileSide = 1 << TileBits;      // tiles: 256 texels, 16 m
        const int BlockBits = 5, BlockSide = 1 << BlockBits, BlocksPerSide = TileSide / BlockSide;      // blocks: 32 texels, 2 m
        const float Step = 2f;                 // millimetres per stored and drawn step
        const float Recentre = 4f;             // the window follows the camera once it is this far off centre
        const float SlideSpeed = 4.2f;         // metres a second: faster than this is a slide, not a walk
        const float BodyHeight = 0.75f;        // a standing player's origin is this far above the ground (measured in game)
        public const float Reach = 22f;        // tracks are drawn in full this near the camera (and fade over 5 m)
        public static float Limit = 250f;      // the deepest a track gets (millimetres)
        public static float Deepen = 8f;       // what a later pass adds to a track's depth
        public static int Budget = 16;         // tiles of the window sent a frame (4 m, 4 KB each)
        // A walker's trough (the prints in it are SnowSteps'): a trodden swale this deep into settled snow (mm), and where
        // the fresh snow is deeper than WalkPlowFrom (mm) the legs plow through it, WalkPlow of the rest; its floor this wide
        // (m, from the middle to the top of its wall), its wall this wide plus a share of the depth; a low bank of snow pushed
        // aside. Before 2026-12-13: 72 to 105 mm and 0.8 of all the fresh snow (cut to the ground in the lowland's 7 cm), a
        // wall of half the floor's width (10 cm for up to 25 cm of depth) and a bank of 28 to 50 mm
        public static float WalkDepth = 16f, WalkPlowFrom = 30f, WalkPlow = 0.7f, WalkInner = 0.2f, WalkWall = 0.07f, WalkWallPerMm = 0.0008f, WalkBank = 10f, WalkOuter = 0.5f;
        public static float SlideWall = 0.05f, SlideWallPerMm = 0.0006f;
        public static float RefreshEvery = 0.5f;      // seconds for the weathering to go round every touched block in the window
        public static int Tiles, Blocks, Stamps, Uploads;
        public static float UploadMs;          // the last send's time
        public static string State = "not started";

        // set from outside (the test companion: set?path=WinterWalk.SnowTrails.TestPattern&value=true) to draw a
        // walked line, a slid curve and a crossing in front of the camera
        public static bool TestPattern;
        public static float ProbeX, ProbeZ;
        public static string ProbeHere => live == null ? "no tracks" : live.Probe(ProbeX, ProbeZ);

        sealed class Block
        {
            public readonly sbyte[] relief = new sbyte[BlockSide * BlockSide];      // steps of Step mm: below 0 pressed, above heaped
            public readonly short[] net0 = new short[BlockSide * BlockSide];        // SnowClimate.Net at the pass (mm)
            public readonly byte[] pass = new byte[BlockSide * BlockSide];          // which stroke made it (so one pass does not deepen itself)
        }
        sealed class Tile { public readonly Block[] blocks = new Block[BlocksPerSide * BlocksPerSide]; public int revision; }

        readonly Dictionary<long, Tile> tiles = new Dictionary<long, Tile>();
        readonly byte[] window = new byte[N * N];
        readonly List<long> windowBlocks = new List<long>();      // touched blocks in the window, for the weathering's rounds
        readonly HashSet<long> windowBlockSet = new HashSet<long>();
        int refreshAt;                         // where the weathering's round has got to in windowBlocks
        Texture2D texture;
        TileUpload sender;
        bool dirty, active, haveOrigin, toldGround, toldTrack, failed;
        int ox, oz;                            // the window's lowest texel, in world texels
        static SnowTrails live;
        byte stroke = 1;                       // the stroke being drawn (one per walker's continuous movement)

        struct Walker { public Vector3 last; public float lastT; public bool onSnow; public byte stroke; public float px, pz, pt, vx, vz, offAt; }
        readonly Dictionary<IntPtr, Walker> walkers = new Dictionary<IntPtr, Walker>();
        readonly Dictionary<IntPtr, bool> snowCollider = new Dictionary<IntPtr, bool>();

        static long Key(int tx, int tz) => ((long)tx << 32) ^ (uint)tz;
        // (plain arithmetic in the loops: every Mathf call from this plugin is a call into the game)
        static float Clamp01(float t) => t < 0f ? 0f : t > 1f ? 1f : t;
        static float Smooth(float t) { t = Clamp01(t); return t * t * (3f - 2f * t); }
        static float Smoother(float t) { t = Clamp01(t); return t * t * t * (t * (t * 6f - 15f) + 10f); }
        static int Round(float v) => v >= 0f ? (int)(v + 0.5f) : -(int)(0.5f - v);
        static int Floor(float v) { int i = (int)v; return v < i ? i - 1 : i; }

        void Awake() { live = this; }

        // ---- the store ----

        long cachedTileKey = long.MinValue; Tile cachedTile;
        Tile TileAt(int gx, int gz, bool make)
        {
            long key = Key(gx >> TileBits, gz >> TileBits);
            if (key == cachedTileKey && cachedTile != null) return cachedTile;
            if (!tiles.TryGetValue(key, out Tile tile))
            {
                if (!make) return null;
                tile = new Tile();
                tiles[key] = tile;
                Tiles = tiles.Count;
            }
            cachedTileKey = key; cachedTile = tile;
            return tile;
        }

        Block BlockAt(int gx, int gz, bool make)
        {
            Tile tile = TileAt(gx, gz, make);
            if (tile == null) return null;
            int bi = (((gz >> BlockBits) & (BlocksPerSide - 1)) * BlocksPerSide) | ((gx >> BlockBits) & (BlocksPerSide - 1));
            Block block = tile.blocks[bi];
            if (block == null && make)
            {
                block = tile.blocks[bi] = new Block();
                Blocks++;
                long bk = Key(gx >> BlockBits, gz >> BlockBits);
                if (haveOrigin && InWindowBlock(gx >> BlockBits, gz >> BlockBits) && windowBlockSet.Add(bk)) windowBlocks.Add(bk);
            }
            return block;
        }
        static int Index(int gx, int gz) => ((gz & (BlockSide - 1)) << BlockBits) | (gx & (BlockSide - 1));

        // The relief a texel shows now, in millimetres, given its block's snowpack (the net change and the cover there)
        static float Visible(Block block, int i, float net, float cover)
        {
            int r = block.relief[i];
            if (r == 0 || cover <= 2f) return 0f;
            float relief = r * Step;
            // no deeper than the snow that is left, nor a bank taller (as the pack thaws its tracks thin away with it)
            if (relief < -cover) relief = -cover; else if (relief > cover) relief = cover;
            float fill = net - block.net0[i];      // snow fallen since the pass, less what has melted since
            if (fill <= 0f) return relief;
            float scale = relief < 0f ? -relief : relief;
            if (scale < 20f) scale = 20f;
            return relief * Clamp01(1f - fill / scale);
        }
        static byte Encode(float mm) { int v = Round(128f + mm / Step); return (byte)(v < 0 ? 0 : v > 255 ? 255 : v); }

        // ---- the window ----

        bool InWindowBlock(int bx, int bz) => (bx + 1) * BlockSide > ox && bx * BlockSide < ox + N && (bz + 1) * BlockSide > oz && bz * BlockSide < oz + N;

        // Writes a block's weathered relief into the window (where the block lies in it)
        void DrawBlock(int bx, int bz, Block block)
        {
            float cx = (bx * BlockSide + BlockSide * 0.5f) * Texel, cz = (bz * BlockSide + BlockSide * 0.5f) * Texel;
            float net = SnowClimate.NetAt(cx, cz), cover = SnowClimate.CoverAt(cx, cz);
            int gx0 = bx * BlockSide, gz0 = bz * BlockSide;
            bool changed = false;
            for (int j = 0; j < BlockSide; j++)
            {
                int gz = gz0 + j;
                if (gz < oz || gz >= oz + N) continue;
                int row = (gz & (N - 1)) * N;
                for (int i = 0; i < BlockSide; i++)
                {
                    int gx = gx0 + i;
                    if (gx < ox || gx >= ox + N) continue;
                    byte value = block == null ? (byte)128 : Encode(Visible(block, (j << BlockBits) | i, net, cover));
                    int wi = row | (gx & (N - 1));
                    if (window[wi] != value) { window[wi] = value; changed = true; }
                }
            }
            if (changed) { dirty = true; if (sender != null) sender.MarkWorld(gx0, gz0, gx0 + BlockSide, gz0 + BlockSide); }
        }

        // Refills the window wholly (a new place) or the strips the camera has moved onto
        void Centre(Vector3 camera)
        {
            int nox = Mathf.FloorToInt(camera.x / Texel) - N / 2, noz = Mathf.FloorToInt(camera.z / Texel) - N / 2;
            if (haveOrigin && Mathf.Abs(nox - ox) * Texel < Recentre && Mathf.Abs(noz - oz) * Texel < Recentre) return;
            bool whole = !haveOrigin || Mathf.Abs(nox - ox) >= N || Mathf.Abs(noz - oz) >= N;
            int oldX = ox, oldZ = oz;
            ox = nox; oz = noz; haveOrigin = true;
            if (whole) { for (int k = 0; k < window.Length; k++) window[k] = 128; if (sender != null) sender.MarkAll(); }
            // the blocks now in the window: drawn where they are new to it, listed for the weathering
            windowBlocks.Clear(); windowBlockSet.Clear();
            int bx0 = ox >> BlockBits, bx1 = (ox + N - 1) >> BlockBits, bz0 = oz >> BlockBits, bz1 = (oz + N - 1) >> BlockBits;
            for (int bz = bz0; bz <= bz1; bz++)
                for (int bx = bx0; bx <= bx1; bx++)
                {
                    Block block = BlockAt(bx << BlockBits, bz << BlockBits, false);
                    bool wasIn = !whole && bx * BlockSide >= oldX && (bx + 1) * BlockSide <= oldX + N && bz * BlockSide >= oldZ && (bz + 1) * BlockSide <= oldZ + N;      // (wholly: a block on the old edge had texels outside it)
                    // (a strip that wraps round the window is stale: clear it to untouched, then draw any block over it)
                    if (!wasIn) DrawBlock(bx, bz, block);
                    if (block != null) { long bk = Key(bx, bz); if (windowBlockSet.Add(bk)) windowBlocks.Add(bk); }
                }
            dirty = true;
        }

        // A few blocks a frame: the weathering redrawn, so a round of every touched block takes RefreshEvery
        void Weather(float dt)
        {
            if (windowBlocks.Count == 0) return;
            int per = Mathf.Clamp(Mathf.CeilToInt(windowBlocks.Count * dt / Mathf.Max(0.05f, RefreshEvery)), 1, 96);
            for (int n = 0; n < per && windowBlocks.Count > 0; n++)
            {
                if (refreshAt >= windowBlocks.Count) refreshAt = 0;
                long bk = windowBlocks[refreshAt++];
                int bx = (int)(bk >> 32), bz = (int)(uint)(bk & 0xffffffffL);
                DrawBlock(bx, bz, BlockAt(bx << BlockBits, bz << BlockBits, false));
            }
        }

        // ---- pressing the snow ----

        // One press of the snow at a point: a flat-floored dent, and outside it a bank of the snow pushed aside. Sizes in
        // metres; depth and bank in millimetres for settled snow (fresh powder adds to the depth)
        // 'wall' > 0: the dent's wall is this wide plus wallPerMm a millimetre of depth, ending in a rounded lip just past
        // 'inner' (walking, sliding); 0: the old shape, a wall half the dent's width (pits from the trees)
        void Stamp(float x, float z, float inner, float outer, float depth, float bank, float wall = 0f, float wallPerMm = 0f, float freshShare = 0.8f)
        {
            float cover = SnowClimate.CoverAt(x, z);
            if (cover <= 5f) return;      // bare ground: nothing to press
            float net = SnowClimate.NetAt(x, z), fresh = SnowClimate.FreshAt(x, z);
            Log(x, z, inner, outer, depth, bank, cover, net, fresh, wall, wallPerMm, freshShare);      // (a joining PC replays its own after a block from the host)
            StampWith(x, z, inner, outer, depth, bank, cover, net, fresh, true, wall, wallPerMm, freshShare);
        }

        // The press itself, with the snowpack as it was then; replays leave out the deepening (so twice is the same as once)
        void StampWith(float x, float z, float inner, float outer, float depth, float bank, float cover, float net, float fresh, bool deepen, float wall = 0f, float wallPerMm = 0f, float freshShare = 0.8f)
        {
            float d = depth + freshShare * fresh;
            if (d > cover) d = cover;
            if (d > Limit) d = Limit;
            float w = wall > 0f ? wall + wallPerMm * d : 0f;
            float edge = w > 0f ? inner + 0.35f * w : inner;      // where the dent meets the surface
            float grow = d / depth; if (grow < 0.6f) grow = 0.6f; if (grow > 2f) grow = 2f;
            float bk = bank * grow;
            int nr = Round(net); short n0 = (short)(nr < short.MinValue ? short.MinValue : nr > short.MaxValue ? short.MaxValue : nr);
            int r = (int)(outer / Texel) + 1;
            int cx = Floor(x / Texel), cz = Floor(z / Texel);
            for (int gz = cz - r; gz <= cz + r; gz++)
                for (int gx = cx - r; gx <= cx + r; gx++)
                {
                    float dx = (gx + 0.5f) * Texel - x, dz = (gz + 0.5f) * Texel - z;
                    float dd = (float)Math.Sqrt(dx * dx + dz * dz);
                    if (dd >= outer) continue;
                    Block block = BlockAt(gx, gz, true);
                    int i = Index(gx, gz);
                    float old = Visible(block, i, net, cover);
                    float h = old;
                    if (dd < edge)
                    {
                        // flat over the middle, then a wall rising to the surface at the dent's edge: a soft S as wide as
                        // the dent is deep (walking, sliding), or the old steep one over half its width
                        float floor = w > 0f ? -d * (1f - Smoother((dd - (inner - w)) / (1.35f * w))) : -d * (1f - Smooth((dd - inner * 0.5f) / (inner * 0.5f)));
                        if (floor < h - 1f) h = floor;
                        else if (deepen && block.pass[i] != stroke && old <= floor + 6f && floor < -10f) { h = old - Deepen; if (h < -Limit) h = -Limit; }      // a later pass deepens a track a little
                    }
                    else if (old >= -4f)
                    {
                        // the bank: steep on the track's side, tailing off outwards; never heaped into another track
                        float t = (dd - edge) / (outer - edge);
                        float heap = bk * Smooth(t / 0.3f) * (1f - Smooth((t - 0.3f) / 0.7f));
                        if (heap > h) h = heap;
                    }
                    else continue;
                    int sv = Round(h / Step); sbyte value = (sbyte)(sv < -127 ? -127 : sv > 127 ? 127 : sv);
                    if (value == block.relief[i] && block.net0[i] == n0 && block.pass[i] == stroke) continue;
                    block.relief[i] = value; block.net0[i] = n0; block.pass[i] = stroke;
                    if (block != lastChanged) { lastChanged = block; Changed(gx >> BlockBits, gz >> BlockBits); }
                    if (haveOrigin && gx >= ox && gx < ox + N && gz >= oz && gz < oz + N)
                    {
                        window[((gz & (N - 1)) * N) | (gx & (N - 1))] = Encode(value * Step);
                        dirty = true;
                        if (sender != null) sender.Mark(gx & (N - 1), gz & (N - 1));
                    }
                }
            lastChanged = null;
            Stamps++;
        }
        Block lastChanged;
        bool tell; float nextTell;

        // Something moved from a to b over the snow at this speed
        void Line(Vector3 a, Vector3 b, float speed, float cut = 0f)
        {
            float length = new Vector2(b.x - a.x, b.z - a.z).magnitude;
            int steps = Mathf.Max(1, Mathf.CeilToInt(length / Texel));
            bool slide = speed > SlideSpeed;
            for (int s = 1; s <= steps; s++)
            {
                float x = Mathf.Lerp(a.x, b.x, (float)s / steps), z = Mathf.Lerp(a.z, b.z, (float)s / steps);
                if (slide) Stamp(x, z, 0.24f + .08f*cut, 0.46f + .12f*cut, 46f + 16f*cut, 30f + 12f*cut, SlideWall, SlideWallPerMm);
                else
                {
                    // a walked trough is uneven: each step sinks a little more or less than the last (the prints in it are SnowSteps')
                    float uneven = Mathf.PerlinNoise(x * 3.1f + 17f, z * 3.1f + 5f);
                    float plow = SnowClimate.FreshAt(x, z) - WalkPlowFrom;
                    float depth = WalkDepth * (0.85f + 0.3f * uneven) + (plow > 0f ? WalkPlow * plow : 0f);
                    Stamp(x, z, WalkInner + 0.04f * uneven, WalkOuter, depth, WalkBank * (0.7f + 0.6f * Mathf.PerlinNoise(x * 5.3f, z * 5.3f + 9f)), WalkWall, WalkWallPerMm, 0f);
                }
            }
        }

        // Something that fell on the island's snow leaves its mark (TreeSnow: a lump of snow off a bough, a drop of meltwater):
        // a pit with a little rim, kept, weathered and shared as the players' tracks are. 'landed' is the collider it fell
        // on; only the island's ground and the pistes' sheets take marks.
        public static int Pits;
        internal static void Pit(float x, float z, float inner, float outer, float depth, float bank, Collider landed)
        {
            SnowTrails me = live;
            if (me == null || me.session == null || landed == null || !me.IsSnow(landed)) return;
            me.Stamp(x, z, inner, outer, depth, bank);
            Pits++;
        }
        internal static bool IsSnowCollider(Collider c) { SnowTrails me = live; return me != null && c != null && me.IsSnow(c); }
        internal static bool InWalk { get { SnowTrails me = live; return me != null && me.session != null; } }

        // A round hollow pressed into the snow (SnowCoat: a player sitting, lying or landing in it): its floor 'inner' wide
        // (m, from the middle), 'depth' millimetres down (the fresh snow already counted), its rim of pushed snow out to
        // 'outer'; kept, weathered and shared as the tracks are
        public static int Dents;
        internal static void Dent(float x, float z, float inner, float depth, float outer)
        {
            SnowTrails me = live;
            if (me == null || me.session == null || depth < 2f) return;
            if (!me.haveOrigin && !SnowClimate.Loaded) return;
            me.Stamp(x, z, inner, Math.Max(outer, inner + 0.08f), depth, Math.Min(14f, 2f + 0.3f * depth), 0.05f, 0.0008f, 0f);
            Dents++;
        }
        bool IsSnow(Collider first)
        {
            if (!snowCollider.TryGetValue(first.Pointer, out bool snow))
            {
                string n = first.name;
                snow = n.StartsWith("Island ", StringComparison.Ordinal) || n.StartsWith("Piste Sheet", StringComparison.Ordinal);
                if (snowCollider.Count > 4096) snowCollider.Clear();
                snowCollider[first.Pointer] = snow;
            }
            return snow;
        }

        // Is this character on the island's snow? The first solid thing under the feet (not a player's own body, layers 11 and 15)
        // must be the island's ground ("Island ...") or a piste's sheet, within reach: a chair, a coach, a half-pipe's floor,
        // a cabin's or a tunnel's floor hides the snow. Seated players (their body moved into a seat's pose) leave none.
        bool OnSnow(PlayerCharacter pc, Vector3 p)
        {
            try { Transform k = pc.kernal; if (k != null && k.parent != null && k.parent.name == "pose") return false; } catch (Exception) { }
            if (!SnowClimate.OnLand(p.x, p.z)) return false;
            // (not the players' own bodies: the capsule is on layer 11 and the body's spheres on 15; one ray, nothing allocated)
            if (!Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, out RaycastHit hit, 2.2f, ~((1 << 11) | (1 << 15)), QueryTriggerInteraction.Ignore)) return false;
            Collider first = hit.collider; float best = hit.distance;
            if (first == null) return false;
            bool snow = IsSnow(first);      // (whether a collider is snow, remembered: its name is a new string every time it is asked)
            if (snow && !toldGround)
            {
                toldGround = true;
                Plugin.L.LogInfo("Winter Walk: a player is over the snow, " + (best - 0.6f).ToString("0.00") + " m above it");
            }
            return snow && best - 0.6f < BodyHeight + 0.25f;
        }

        void Follow(PlayerCharacter pc, float now)
        {
            IntPtr key = pc.Pointer;
            walkers.TryGetValue(key, out Walker w);
            Vector3 p = pc.transform.position;
            // put somewhere else since the last frame (a teleport, woken at a tower): no track between. Judged frame by frame:
            // judged by the time since the last press, which grows while a walker stands still, a relocation after a
            // minute's standing pressed a track 1.8 km long (found by review the day it was written, 2026-12-13)
            float idt = now - w.pt;
            float jx = p.x - w.px, jz = p.z - w.pz, allow = 30f * (idt < 0.001f ? 0.001f : idt > 0.25f ? 0.25f : idt);
            if (allow < 1.5f) allow = 1.5f;
            bool relocated = w.pt > 0f && jx * jx + jz * jz > allow * allow;
            // how fast it goes, smoothed over a tenth of a second (for the feet: SnowSteps)
            if (w.pt > 0f && idt > 0f && idt < 0.5f && !relocated)
            {
                float k = 1f - (float)Math.Exp(-idt / 0.12f);
                w.vx += (jx / idt - w.vx) * k; w.vz += (jz / idt - w.vz) * k;
            }
            else { w.vx = 0f; w.vz = 0f; }
            w.px = p.x; w.pz = p.z; w.pt = now;
            bool onSnow = OnSnow(pc, p);
            SnowSpray.Seen(key, p, onSnow);      // (the snow skis, boards and boots throw up)
            if (onSnow && w.onSnow)
            {
                float moved = new Vector2(p.x - w.last.x, p.z - w.last.z).magnitude;
                // the time since the last press (until 2026-12-13 it was one frame's: a walker is pressed once it has gone
                // 3 cm, every few frames above about 60 fps, so a walk read as faster than SlideSpeed and pressed a ski's
                // groove, 46 mm with 30 mm banks; at the test's 30 fps it never showed)
                float span = now - w.lastT; if (span < 0.001f) span = 0.001f;
                if (relocated) { w.last = p; w.lastT = now; w.stroke = 0; }      // carried or put somewhere else: no track between
                else if (moved > 0.03f)
                {
                    float speed = moved / span;
                    if (!toldTrack) { toldTrack = true; Plugin.L.LogInfo("Winter Walk: a player is leaving a track in the snow"); }
                    if (w.stroke == 0) { stroke = (byte)(stroke == 255 ? 1 : stroke + 1); w.stroke = stroke; }
                    byte keep = stroke; stroke = w.stroke;
                    // (sitting or lying in the snow, sliding on the seat: SnowCoat presses the body's own groove instead)
                    if (!SnowCoat.Seated(key))
                    {
                        Line(w.last, p, speed, key == SkiDriver.LocalRider ? SkiDriver.Cut : 0);
                        if (speed <= SlideSpeed) SnowSteps.Walked(key, w.last, p, speed);      // (prints along the way when its feet are not seen)
                    }
                    SnowEffects.Moved(key, p, speed);      // (powder kicked up in deep snow and by skis)
                    stroke = keep;
                    w.last = p; w.lastT = now;
                }
            }
            else
            {
                // off the snow: a new stroke only once it has been off for half a second (a foot or a stick under the body
                // hides the snow from the ray for a frame now and then, and each new stroke deepened the track by Deepen: a
                // walker's 16 mm trough came out 40 deep and hid the prints in it, 2026-12-13)
                if (!onSnow && w.onSnow) w.offAt = now;
                if (now - w.offAt > 0.5f) w.stroke = 0;
                w.last = p; w.lastT = now;
            }
            w.onSnow = onSnow;
            walkers[key] = w;
        }

        // A character's state for its feet (SnowSteps): on the island's snow, and how fast it goes
        internal static bool WalkerOnSnow(IntPtr who, out float speed, out float vx, out float vz)
        {
            speed = vx = vz = 0f;
            SnowTrails me = live;
            if (me == null || !me.walkers.TryGetValue(who, out Walker w)) return false;
            vx = w.vx; vz = w.vz; speed = (float)Math.Sqrt(vx * vx + vz * vz);
            return w.onSnow;
        }

        // The trough's relief under a point as drawn (millimetres; 0 outside the window)
        internal static float ReliefMmAt(float x, float z)
        {
            SnowTrails me = live;
            if (me == null || !me.haveOrigin) return 0f;
            float fx = x / Texel - 0.5f, fz = z / Texel - 0.5f;
            int ix = Floor(fx), iz = Floor(fz);
            if (ix < me.ox || iz < me.oz || ix + 1 >= me.ox + N || iz + 1 >= me.oz + N) return 0f;
            float tx = fx - ix, tz = fz - iz;
            byte[] wdw = me.window;
            int r0 = (iz & (N - 1)) * N, r1 = ((iz + 1) & (N - 1)) * N, c0 = ix & (N - 1), c1 = (ix + 1) & (N - 1);
            float v = (wdw[r0 | c0] * (1f - tx) + wdw[r0 | c1] * tx) * (1f - tz) + (wdw[r1 | c0] * (1f - tx) + wdw[r1 | c1] * tx) * tz;
            return (v - 128f) * Step;
        }

        void DrawTest(Camera cam)
        {
            Vector3 c = cam.transform.position, f = cam.transform.forward, r = cam.transform.right;
            f.y = 0f; f.Normalize(); r.y = 0f; r.Normalize();
            stroke = (byte)(stroke == 255 ? 1 : stroke + 1);
            // a walked line going away, wandering a little
            Vector3 last = c + f * 2.5f - r * 1.2f;
            for (int i = 1; i <= 60; i++)
            {
                Vector3 next = c + f * (2.5f + i * 0.2f) - r * (1.2f + Mathf.Sin(i * 0.25f) * 0.5f);
                Line(last, next, 1.5f);
                last = next;
            }
            // a slid curve crossing the view
            stroke = (byte)(stroke == 255 ? 1 : stroke + 1);
            last = c + f * 4f + r * 5f;
            for (int i = 1; i <= 60; i++)
            {
                float a = i / 60f;
                Vector3 next = c + f * (4f + a * 9f + Mathf.Sin(a * 6f) * 1.2f) + r * (5f - a * 9f);
                Line(last, next, 8f);
                last = next;
            }
            Plugin.L.LogInfo("Winter Walk: drew the test tracks (" + Stamps + " stamps so far, " + tiles.Count + " tiles, " + Blocks + " blocks)");
        }

        string Probe(float x, float z)
        {
            int gx = Mathf.FloorToInt(x / Texel), gz = Mathf.FloorToInt(z / Texel);
            Block block = BlockAt(gx, gz, false);
            string track = "no track";
            if (block != null)
            {
                int i = Index(gx, gz);
                track = "relief " + (block.relief[i] * Step).ToString("0") + " mm, net at the pass " + block.net0[i] + " mm, shows " + Visible(block, i, SnowClimate.NetAt(x, z), SnowClimate.CoverAt(x, z)).ToString("0") + " mm";
            }
            return "at " + x.ToString("0.0") + ", " + z.ToString("0.0") + ": " + track + " | " + SnowClimate.Probe(x, z);
        }

        void LateUpdate()
        {
            using var diag = Diag.Time("tracks");
            try
            {
                tell = Time.unscaledTime >= nextTell;      // the states are written twice a second (a new string every frame is garbage)
                if (tell) nextTell = Time.unscaledTime + 0.5f;
                SnowClimate.Load();
                SnowLook.Tick();        // the snow's look, as set live (SnowLook.cs: each has its own guard)
                FarShadow.Tick();       // the land's horizons for the mountain's shadow, worked out once on a worker (FarShadow.cs)
                Session();
                SnowClimate.Tick();
                SnowClimate.DrawCover(session != null);
                Camera cam = Camera.main;
                if (cam == null) return;
                Vector3 c = cam.transform.position;
                bool near = Plugin.Tracks.Value && c.x > Dresser.X0 - 100f && c.x < Dresser.X1 + 100f && c.z > Dresser.Z0 - 100f && c.z < Dresser.Z1 + 100f;

                // every player on the island's snow leaves a track, wherever this PC's camera is
                Il2CppSystem.Collections.Generic.List<PlayerCharacter> all = PlayerCharacter.allPlayerCharacters;
                float now = Time.time;
                if (all != null && SnowClimate.Loaded && session != null)
                    for (int i = 0; i < all.Count; i++)
                    {
                        PlayerCharacter pc = all[i];
                        if (pc != null) Follow(pc, now);
                    }
                SnowSteps.Tick(cam, session != null && SnowClimate.Loaded, near);      // (the feet's prints: their own window)
                bool isle = c.x > Dresser.X0 - 100f && c.x < Dresser.X1 + 100f && c.z > Dresser.Z0 - 100f && c.z < Dresser.Z1 + 100f;
                SnowFall.Tick(cam, isle && session != null);      // (the falling snow, simulated on the graphics card)

                if (!near)
                {
                    if (active) { Shader.SetGlobalFloat("_BwmTrail", 0f); active = false; }
                    if (tell) State = SnowClimate.State + " | " + tiles.Count + " tiles, " + Blocks + " blocks (window off)";
                    return;
                }
                if (texture == null)
                {
                    texture = new Texture2D(N, N, TextureFormat.R8, false, true);
                    texture.name = "Winter Walk snow tracks";
                    texture.wrapMode = TextureWrapMode.Repeat;
                    texture.filterMode = FilterMode.Bilinear;
                    texture.hideFlags = HideFlags.HideAndDontSave;
                    sender = new TileUpload(texture, window, N, 6, 1, TextureFormat.R8);
                    sender.MarkAll();
                    haveOrigin = false;
                    active = false;
                }
                Centre(c);
                if (TestPattern) { TestPattern = false; DrawTest(cam); }
                Weather(Time.unscaledDeltaTime);
                if (dirty || sender.Pending)
                {
                    sender.Send(Budget, Floor(c.x / Texel) & (N - 1), Floor(c.z / Texel) & (N - 1));
                    dirty = sender.Pending; Uploads = sender.Sent; UploadMs = sender.Ms;
                }

                if (!active)
                {
                    Shader.SetGlobalTexture("_BwmTrailTex", texture);
                    Shader.SetGlobalFloat("_BwmTrail", 1f);
                    active = true;
                }
                // x: texture coordinates per metre; y: full strength this near the camera; z: fades to nothing by here; w: metres per texel
                Shader.SetGlobalVector("_BwmTrailParams", new Vector4(1f / (N * Texel), Reach, Reach + 5f, Texel));
                if (tell) State = SnowClimate.State + " | " + tiles.Count + " tiles, " + Blocks + " blocks, " + windowBlocks.Count + " in the window; " + Uploads + " tiles sent (" + sender.Wholes + " whole), the last frame's " + UploadMs.ToString("0.000") + " ms" + (sender.Problem != "" ? "; " + sender.Problem : "");
            }
            catch (Exception e)
            {
                if (!failed) Plugin.L.LogWarning("Winter Walk: snow tracks stopped: " + e.GetType().Name + ": " + e.Message);
                failed = true;      // said once
                Shader.SetGlobalFloat("_BwmTrail", 0f);
                active = false;
            }
        }
    }
}
