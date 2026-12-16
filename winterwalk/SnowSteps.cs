// Winter Walk: footprints in the snow (2026-12-13; the user, of the tracks seen up close: they "look like tiered cliffs
// rather than smooth graduations of powder", and "players just step in the snow and it will deform at a slight time lag.
// It should look like players are *actually* walking through real snow").
//
// The game sets each foot of every character it draws on the ground itself (PlayerFeet.UpdateForFoot: a ray down from the
// foot, the foot moved onto what it meets). Winter Walk follows that call and tells from how fast each foot moves when it
// is set down and when it is lifted (measured that day: a walking foot stands about 0.37 s, sliding forward at 0.4 m/s
// while the body goes 1.76, then swings 0.3 s at 3 to 6 m/s, 13 cm up; 2.9 steps a second). Where a foot is set down on
// the island's snow a print is pressed: the foot's own outline, pressed in over PressTime, longer by however far the foot
// slides while it stands, with a ragged edge and a little snow heaped round it, and a groove where the toe flicks forward
// as it lifts. The foot is drawn sunk into the snow under it (lowered after the game has set it on the snow's surface:
// the leg follows, tried that day), so the print and the foot go down together.
//
// Prints are kept for the walk on this PC only, in a list, and drawn into a second, finer window round the camera
// (1.56 cm texels, 32 m across, R16 in 0.01 mm steps; the ground shader takes the lower of it and the tracks' own window:
// BwmPrints.hlsl). They are neither saved nor sent: every PC presses the prints of the players it sees, from the feet it
// draws, and the tracks' own window (SnowTrails) keeps the trough each walker treads, which is saved and shared as before.
// A walker whose feet are not seen here (too far for the game to set them) gets prints laid along their path instead.
//
// The hook is made once a walk has been going a few seconds: made as the plugin loaded, together with one on the game's
// footstep sounds (FootstepSound.DoWalkRunLand), the game crashed in Steam's tier0 1.4 s into the first walk; this one
// alone, made during a walk, ran (2026-12-13).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace WinterWalk
{
    public static class SnowSteps
    {
        // ---- the window of prints ----
        const int PN = 2048;                    // texels a side (a power of two: it wraps)
        const float PTexel = 1f / 64f;          // 1.5625 cm: 32 m across
        const int TileShift = 7;                // tiles of 128 texels, 2 m, sent as they change
        const float PRecentre = 3f;             // the window follows the camera once it is this far off its middle
        public static float Reach = 12f, Fade = 2.5f;      // prints drawn in full this near the camera, gone 2.5 m further (the window reaches 16 m from its middle)

        // ---- prints ----
        public static float FootLen = 0.19f, FootWid = 0.095f;     // a print's size (metres) as the foot stands, before it slides (the game's shoe is long and narrow)
        public static float FootFwd = 0.045f;   // its middle this far ahead of the foot's bone, towards the toe
        public static float PrintDepth = 38f;   // millimetres into settled snow
        public static float FreshShare = 0.8f;  // and this share of the fresh snow on top of it; never deeper than the snow
        public static float PisteShare = 0.45f; // a groomed run is firmer
        public static float PackedMm = 12f;     // on a trodden path a print goes this far below the trough already there (a path deepens with each pass)
        public static float PressTime = 0.08f;  // seconds a print takes to be pressed in
        public static float Wall = 0.016f, WallPerMm = 0.00005f;  // metres of wall at a print's edge, a little more for a deep one, never over 3/4 of its heel's half-width
                                                                  // (wider, the floor of a deep print in powder never reached its depth: 16 cm where it was 27)
        public static float RimMm = 2.5f, RimPerMm = 0.05f, RimWidth = 0.022f;   // the snow heaped round it
        public static float Crumble = 0.004f, Grain = 0.0015f;   // how ragged its edge is (metres), in lobes and texel by texel
        public static float Kick = 0.4f, KickLen = 0.06f;        // the toe's flick: a groove this share of the depth, this long
        public static float MaxSlide = 0.06f;   // the furthest a standing foot is followed (the game's feet slide some 14 cm while they stand: a print that long read as a slot)
        public static float SinkShare = 0.9f;   // how far into the snow under it a foot is drawn
        public static float StepLen = 0.6f;     // a walker whose feet are not seen: a print every this far along their path
        public static int Budget = 12;          // tiles sent a frame
        public static bool Off, NoSink;
        public static float DownSlack = 0.35f, DownShare = 0.45f;  // a foot is down while it moves slower than this plus this share of its body's speed

        // ---- tests ----
        public static int TestRecord;           // record every foot's place for this many seconds (Z:\Temp\claude\BigWalkMods\snow\feet-n.csv)
        public static bool TestPattern;         // a line of prints across the snow ahead of the camera, as feet would leave them
        public static string State = "not started", Last = "";
        public static float ProbeX, ProbeZ;
        public static string ProbeHere => "at " + ProbeX.ToString("0.00") + ", " + ProbeZ.ToString("0.00") + ": the surface " + SurfaceMm(ProbeX, ProbeZ).ToString("0.0") + " mm (the trough " + SnowTrails.ReliefMmAt(ProbeX, ProbeZ).ToString("0.0") + ", the prints " + PrintMm(ProbeX, ProbeZ).ToString("0.0") + ")";
        // For tests: the last 'n' prints, one a line
        public static int TestList;
        static void ListPrints(int n)
        {
            var sb = new StringBuilder();
            for (long id = Math.Max(1, nextId - n); id < nextId; id++)
            {
                if (!Valid(id)) continue;
                Print p = prints[id & (MaxPrints - 1)];
                sb.Append(id).Append(": ").Append(p.x.ToString("0.000")).Append(", ").Append(p.z.ToString("0.000")).Append(" heading ").Append(p.hx.ToString("0.00")).Append(", ").Append(p.hz.ToString("0.00"))
                  .Append(" depth ").Append(p.depth.ToString("0")).Append(" press ").Append(p.press.ToString("0.00")).Append(" slide ").Append(p.slide.ToString("0.000")).Append(" kick ").Append(p.kick.ToString("0")).Append(" here ").Append(PrintMm(p.x, p.z).ToString("0.0")).Append('\n');
            }
            Last = sb.ToString();
        }
        static float PrintMm(float x, float z)
        {
            if (!have) return 0f;
            int ix = FloorM(x / PTexel), iz = FloorM(z / PTexel);
            if (ix < pox || iz < poz || ix >= pox + PN || iz >= poz + PN) return 0f;
            return Dec(field[((iz & (PN - 1)) * PN) | (ix & (PN - 1))]);
        }
        public static int Calls, Prints, Plants, Lifts, PathPrints, Errors;
        // For tests: TestTrace n traces the next n calls of the feet: the body's speed as SnowTrails gives it, the body's own
        // speed from its place, and which foot (into Trace)
        public static int TestTrace;
        public static string Trace = "";
        static readonly StringBuilder trace = new StringBuilder();
        static readonly Dictionary<IntPtr, Vector3> traceAt = new Dictionary<IntPtr, Vector3>();
        static readonly Dictionary<IntPtr, float> traceT = new Dictionary<IntPtr, float>();
        public static int Count => (int)Math.Min(nextId - 1, MaxPrints);

        // ---- the hook ----
        static bool hooked, hookTried;
        static float walkSince = -1f;

        static void Hook()
        {
            hookTried = true;
            try
            {
                var feetMethod = AccessTools.Method(typeof(PlayerFeet), "UpdateForFoot");
                if (feetMethod == null) { Last = "the game's foot method was not found: prints laid along paths only"; Plugin.L.LogWarning("Winter Walk: footprints: " + Last); return; }
                new Harmony("bwm.winterwalk.feet").Patch(feetMethod, postfix: new HarmonyMethod(typeof(SnowSteps), nameof(AfterFoot)));
                hooked = true;
                Plugin.L.LogInfo("Winter Walk: footprints follow the game's feet (PlayerFeet.UpdateForFoot)");
            }
            catch (Exception e) { Last = "not hooked: " + e.GetType().Name + ": " + e.Message; Plugin.L.LogWarning("Winter Walk: footprints " + Last); }
        }

        // ---- the store ----
        struct Print
        {
            public long id;                     // 0: an empty slot
            public float x, z;                  // where the foot was set down
            public float hx, hz;                // the way it points
            public float slide;                 // how far the foot slid forward while it stood
            public float depth, rim;            // millimetres, pressed in full, before weathering
            public float press;                 // 0..1: how far it is pressed in yet
            public float kick;                  // 0..1: the toe's flick as it lifted
            public float net0;                  // SnowClimate.Net when it was pressed
            public float w1, w2;                // the ragged edge's phases
            public float radius;                // 0: a foot; else a ball of this radius (m) pressed in (SnowCoat: a seat, a hand, a head), dragged 'slide' along hx, hz
        }
        const int MaxPrints = 1 << 16;
        static readonly Print[] prints = new Print[MaxPrints];
        static long nextId = 1;
        const float Cell = 4f;                  // prints are found by 4 m cells
        static readonly Dictionary<long, List<long>> cells = new Dictionary<long, List<long>>();
        static long CellKey(int cx, int cz) => ((long)cx << 32) ^ (uint)cz;
        const float Spread = 0.75f;             // the furthest a print's marks reach from where its foot was set down
        static float SpreadOf(in Print p) => p.radius > 0f ? p.slide + 0.45f : Spread;      // (a ball's hollow: its contact, lip and rim; a slide's length)

        static long Add(Print p)
        {
            long id = nextId++;
            p.id = id;
            prints[id & (MaxPrints - 1)] = p;
            float spread = SpreadOf(p);
            float ex = p.radius > 0f ? p.x + p.hx * p.slide : p.x, ez = p.radius > 0f ? p.z + p.hz * p.slide : p.z;
            int cx0 = FloorM((Math.Min(p.x, ex) - spread) / Cell), cx1 = FloorM((Math.Max(p.x, ex) + spread) / Cell), cz0 = FloorM((Math.Min(p.z, ez) - spread) / Cell), cz1 = FloorM((Math.Max(p.z, ez) + spread) / Cell);
            for (int cz = cz0; cz <= cz1; cz++)
                for (int cx = cx0; cx <= cx1; cx++)
                {
                    long key = CellKey(cx, cz);
                    if (!cells.TryGetValue(key, out List<long> list)) cells[key] = list = new List<long>();
                    list.Add(id);
                }
            Prints++;
            return id;
        }
        static bool Valid(long id) => id > 0 && prints[id & (MaxPrints - 1)].id == id;

        // ---- the window ----
        static ushort[] field;                  // row by row (z); world texel g at g & (PN - 1); 32768 untouched, 0.01 mm a step
        static Texture2D tex;
        static TileUpload up;
        static int pox, poz;                    // the window's lowest world texel
        static bool have, active;
        const ushort Untouched = 32768;
        static ushort Enc(float mm) { int v = (int)(32768.5f + mm * 100f); return (ushort)(v < 0 ? 0 : v > 65535 ? 65535 : v); }
        static float Dec(ushort v) => (v - 32768) * 0.01f;

        static int FloorM(float v) { int i = (int)v; return v < i ? i - 1 : i; }
        static float Clamp01(float t) => t < 0f ? 0f : t > 1f ? 1f : t;
        static float Smoother(float t) { t = Clamp01(t); return t * t * t * (t * (t * 6f - 15f) + 10f); }
        static float Hash(int x, int z, uint seed = 0)
        {
            uint h = (uint)x * 0x8da6b343u ^ (uint)z * 0xd8163841u ^ seed * 0xcb1ab31fu;
            h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
            return (h & 0xffffff) / 16777216f;
        }

        static void MakeWindow()
        {
            field = new ushort[PN * PN];
            for (int k = 0; k < field.Length; k++) field[k] = Untouched;
            tex = new Texture2D(PN, PN, TextureFormat.R16, false, true);
            tex.name = "Winter Walk footprints";
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.hideFlags = HideFlags.HideAndDontSave;
            up = new TileUpload(tex, field, PN, TileShift, 2, TextureFormat.R16);
            have = false;
        }

        // The window follows the camera; the strips it moves onto held another place's prints and are drawn again
        static void Centre(Vector3 cam)
        {
            int nox = FloorM(cam.x / PTexel) - PN / 2, noz = FloorM(cam.z / PTexel) - PN / 2;
            if (have && Math.Abs(nox - pox) * PTexel < PRecentre && Math.Abs(noz - poz) * PTexel < PRecentre) return;
            bool whole = !have || Math.Abs(nox - pox) >= PN || Math.Abs(noz - poz) >= PN;
            int ox0 = pox, oz0 = poz;
            pox = nox; poz = noz; have = true;
            if (whole) { Redraw(pox, poz, pox + PN, poz + PN); up.MarkAll(); return; }
            if (nox > ox0) Redraw(ox0 + PN, poz, nox + PN, poz + PN); else if (nox < ox0) Redraw(nox, poz, ox0, poz + PN);
            if (noz > oz0) Redraw(pox, oz0 + PN, pox + PN, noz + PN); else if (noz < oz0) Redraw(pox, noz, pox + PN, oz0);
        }

        // Clears a rectangle of world texels (upper bounds exclusive) and presses every print over it again, as it is now
        static void Redraw(int gx0, int gz0, int gx1, int gz1)
        {
            for (int gz = gz0; gz < gz1; gz++)
            {
                int row = (gz & (PN - 1)) * PN;
                for (int gx = gx0; gx < gx1; gx++)
                {
                    int wi = row | (gx & (PN - 1));
                    if (field[wi] != Untouched) { field[wi] = Untouched; up.Mark(gx & (PN - 1), gz & (PN - 1)); }      // (only tiles that held prints are sent again)
                }
            }
            int cx0 = FloorM((gx0 * PTexel - Spread) / Cell), cx1 = FloorM((gx1 * PTexel + Spread) / Cell);      // (a print is listed in every cell its marks reach)
            int cz0 = FloorM((gz0 * PTexel - Spread) / Cell), cz1 = FloorM((gz1 * PTexel + Spread) / Cell);
            for (int cz = cz0; cz <= cz1; cz++)
                for (int cx = cx0; cx <= cx1; cx++)
                {
                    if (!cells.TryGetValue(CellKey(cx, cz), out List<long> list)) continue;
                    for (int n = list.Count - 1; n >= 0; n--) if (!Valid(list[n])) list.RemoveAt(n);      // (slots since taken by newer prints)
                    foreach (long id in list) Press(ref prints[id & (MaxPrints - 1)], gx0, gz0, gx1, gz1);
                }
        }

        // ---- pressing a print ----

        // Draws one print into the window, clipped to a rectangle of world texels; what is deeper stays (a print over an
        // older one), and heaped snow only rises where nothing is pressed
        static void Press(ref Print p, int cgx0, int cgz0, int cgx1, int cgz1)
        {
            if (p.radius > 0f) { PressRound(ref p, cgx0, cgz0, cgx1, cgz1); return; }
            float cover = SnowClimate.CoverAt(p.x, p.z);
            if (cover <= 3f) return;
            float d = p.depth, rim = p.rim;
            if (d > cover) d = cover;
            float fill = SnowClimate.NetAt(p.x, p.z) - p.net0;      // snow fallen since, less what has melted
            if (fill > 0f) { float keep = Clamp01(1f - fill / (d < 20f ? 20f : d)); d *= keep; rim *= keep; }
            float pressed = Smoother(p.press);
            d *= pressed; rim *= pressed;
            if (d < 0.3f) return;
            float half = (FootLen + p.slide) * 0.5f, hw0 = FootWid * 0.5f;
            float mx = p.x + p.hx * (p.slide * 0.5f), mz = p.z + p.hz * (p.slide * 0.5f);
            float wall = Wall + WallPerMm * d, rimW = RimWidth + 0.0003f * d;
            float most = 0.75f * Width(0f, hw0); if (wall > most) wall = most;
            float kickLen = p.kick > 0f ? KickLen : 0f;
            float reach = half + kickLen + rimW + 2f * PTexel;
            float u0 = -half + Width(0f, hw0), u1 = half - Width(1f, hw0);
            int gx0 = FloorM((mx - reach) / PTexel), gx1 = FloorM((mx + reach) / PTexel) + 1, gz0 = FloorM((mz - reach) / PTexel), gz1 = FloorM((mz + reach) / PTexel) + 1;
            if (gx0 < cgx0) gx0 = cgx0; if (gz0 < cgz0) gz0 = cgz0; if (gx1 > cgx1) gx1 = cgx1; if (gz1 > cgz1) gz1 = cgz1;
            if (gx0 < pox) gx0 = pox; if (gz0 < poz) gz0 = poz; if (gx1 > pox + PN) gx1 = pox + PN; if (gz1 > poz + PN) gz1 = poz + PN;
            if (gx1 <= gx0 || gz1 <= gz0) return;
            uint seed = (uint)p.id;
            for (int gz = gz0; gz < gz1; gz++)
            {
                int row = (gz & (PN - 1)) * PN;
                float pz = (gz + 0.5f) * PTexel - mz;
                for (int gx = gx0; gx < gx1; gx++)
                {
                    float px = (gx + 0.5f) * PTexel - mx;
                    float u = px * p.hx + pz * p.hz, v = pz * p.hx - px * p.hz;      // along the foot (toe +), across it
                    // the foot's outline: a capsule narrower at the heel than across the ball (the distance to its edge,
                    // in metres: from the nearest point of its middle line, less its half-width there), ragged
                    float uc = u < u0 ? u0 : u > u1 ? u1 : u;
                    float t = (uc + half) / (2f * half);
                    float dv = u - uc;
                    float edge = (float)Math.Sqrt(dv * dv + v * v) - Width(t, hw0);
                    float ang = (float)Math.Atan2(v, u);
                    edge += Crumble * (0.6f * (float)Math.Sin(3f * ang + p.w1) + 0.4f * (float)Math.Sin(5f * ang + p.w2)) + Grain * (Hash(gx, gz, seed) * 2f - 1f);
                    float h;
                    if (edge < 0f) h = -d * Smoother(-edge / wall) * (1f + 0.08f * (0.5f - t));      // a rounded lip down to a floor a little deeper at the heel
                    else
                    {
                        float o = edge / rimW;
                        h = o < 1f ? rim * (t > 0.75f ? 1.6f : 1f) * 4f * o * (1f - o) * (0.7f + 0.6f * Hash(gx >> 1, gz >> 1, seed + 7u)) : 0f;      // pushed up round it, most ahead of the toe
                    }
                    if (kickLen > 0f && u > half - 0.03f)
                    {
                        // the toe's flick: a shallow groove running on from the toe
                        float ka = (u - (half - 0.025f)) / kickLen;
                        if (ka > 0f && ka < 1f)
                        {
                            float kw = hw0 * 0.6f * (1f - ka * 0.55f), kb = v / kw;
                            if (kb > -1f && kb < 1f) { float kd = -d * Kick * p.kick * (1f - ka * ka) * (1f - kb * kb); if (kd < h) h = kd; }
                        }
                    }
                    if (h > -0.05f && h < 0.05f) continue;
                    int wi = row | (gx & (PN - 1));
                    float cur = Dec(field[wi]);
                    float nh = h < 0f ? (h < cur ? h : cur) : (cur >= 0f && h > cur ? h : cur);
                    if (nh != cur) field[wi] = Enc(nh);
                }
            }
            up.MarkWorld(gx0, gz0, gx1, gz1);
        }

        // A ball pressed into the snow (SnowCoat): the hollow its lower side leaves, round-bottomed, as wide as the ball is where
        // it meets the surface, a soft lip, a little snow heaped round it; dragged along (a slide on the seat) it is a groove
        // of that section. What is deeper stays, as for feet.
        static void PressRound(ref Print p, int cgx0, int cgz0, int cgx1, int cgz1)
        {
            float cover = SnowClimate.CoverAt(p.x, p.z);
            if (cover <= 3f) return;
            float d = p.depth, rim = p.rim;
            if (d > cover) d = cover;
            float fill = SnowClimate.NetAt(p.x, p.z) - p.net0;
            if (fill > 0f) { float keep = Clamp01(1f - fill / (d < 20f ? 20f : d)); d *= keep; rim *= keep; }
            if (d < 0.3f) return;
            float R = p.radius, dm = Math.Min(d * 0.001f, R * 0.9f);
            float a = (float)Math.Sqrt(Math.Max(1e-6f, 2f * R * dm - dm * dm));      // where the ball met the surface
            float lip = 0.01f + 0.15f * a, rimW = RimWidth + 0.25f * a;
            float reach = a + lip + rimW + 2f * PTexel;
            float ex = p.x + p.hx * p.slide, ez = p.z + p.hz * p.slide;
            int gx0 = FloorM((Math.Min(p.x, ex) - reach) / PTexel), gx1 = FloorM((Math.Max(p.x, ex) + reach) / PTexel) + 1;
            int gz0 = FloorM((Math.Min(p.z, ez) - reach) / PTexel), gz1 = FloorM((Math.Max(p.z, ez) + reach) / PTexel) + 1;
            if (gx0 < cgx0) gx0 = cgx0; if (gz0 < cgz0) gz0 = cgz0; if (gx1 > cgx1) gx1 = cgx1; if (gz1 > cgz1) gz1 = cgz1;
            if (gx0 < pox) gx0 = pox; if (gz0 < poz) gz0 = poz; if (gx1 > pox + PN) gx1 = pox + PN; if (gz1 > poz + PN) gz1 = poz + PN;
            if (gx1 <= gx0 || gz1 <= gz0) return;
            uint seed = (uint)p.id;
            for (int gz = gz0; gz < gz1; gz++)
            {
                int row = (gz & (PN - 1)) * PN;
                float pz = (gz + 0.5f) * PTexel - p.z;
                for (int gx = gx0; gx < gx1; gx++)
                {
                    float px = (gx + 0.5f) * PTexel - p.x;
                    // the distance from the ball's path (a point, or the segment it slid along)
                    float along = p.slide > 0f ? px * p.hx + pz * p.hz : 0f;
                    if (along < 0f) along = 0f; else if (along > p.slide) along = p.slide;
                    float qx = px - p.hx * along, qz = pz - p.hz * along;
                    float dist = (float)Math.Sqrt(qx * qx + qz * qz);
                    float ang = (float)Math.Atan2(qz, qx);
                    dist += Crumble * 0.7f * ((float)Math.Sin(5f * ang + p.w1) * 0.6f + (float)Math.Sin(9f * ang + p.w2) * 0.4f) + Grain * (Hash(gx, gz, seed) * 2f - 1f);
                    float h;
                    if (dist < a + lip)
                    {
                        // the ball's own curve below the surface, eased into a soft lip at its edge
                        float sr = dist < R ? dist : R;
                        float cap = -(dm - (R - (float)Math.Sqrt(Math.Max(0f, R * R - sr * sr)))) * 1000f;      // mm (negative: down)
                        if (cap > 0f) cap = 0f;
                        float ease = dist > a - lip ? Smoother((a + lip - dist) / (2f * lip)) : 1f;
                        h = Math.Min(cap, -d * 0.15f) * ease;
                    }
                    else
                    {
                        float o = (dist - a - lip) / rimW;
                        h = o < 1f ? rim * 4f * o * (1f - o) * (0.7f + 0.6f * Hash(gx >> 1, gz >> 1, seed + 7u)) : 0f;
                    }
                    if (h > -0.05f && h < 0.05f) continue;
                    int wi = row | (gx & (PN - 1));
                    float cur = Dec(field[wi]);
                    float nh = h < 0f ? (h < cur ? h : cur) : (cur >= 0f && h > cur ? h : cur);
                    if (nh != cur) field[wi] = Enc(nh);
                }
            }
            up.MarkWorld(gx0, gz0, gx1, gz1);
        }

        // SnowCoat: a ball of radius r pressed 'depthMm' into the snow at x, z (the fresh snow already counted), dragged
        // 'slide' metres along ux, uz from there
        internal static void Round(float x, float z, float r, float depthMm, float ux, float uz, float slide)
        {
            if (Off || depthMm < 1f || field == null) return;
            uint s = (uint)(nextId * 2654435761L);
            long id = Add(new Print
            {
                x = x, z = z, hx = ux, hz = uz, slide = slide, press = 1f, depth = depthMm, rim = RimMm + RimPerMm * depthMm, radius = r,
                net0 = SnowClimate.NetAt(x, z), w1 = (s & 1023) * 0.00614f, w2 = ((s >> 10) & 1023) * 0.00614f
            });
            PressNew(id);
            RoundPrints++;
        }
        public static int RoundPrints;

        // A print's half-width along it, t from 0 at the heel to 1 at the toe
        static float Width(float t, float hw0)
        {
            float s = t / 0.65f; if (s > 1f) s = 1f;
            float w = hw0 * (0.78f + 0.22f * s * s * (3f - 2f * s));
            return t > 0.8f ? w * (1f - (t - 0.8f) * 0.35f) : w;
        }

        static float DepthFor(float x, float z)
        {
            float cover = SnowClimate.CoverAt(x, z);
            if (cover <= 5f) return 0f;
            float d = PrintDepth + FreshShare * SnowClimate.FreshAt(x, z);
            if ((SnowClimate.FlagsAt(x, z) & 16) != 0) d *= PisteShare;
            float trough = -SnowTrails.ReliefMmAt(x, z);      // (a print below the trough would not show: on a trodden path it goes PackedMm below it)
            if (trough + PackedMm > d) d = trough + PackedMm;
            return d > cover ? cover : d;
        }

        static long NewPrint(float x, float z, float hx, float hz, float press, float slide, float kick, float deeper = 1f)
        {
            float d = DepthFor(x, z);
            if (d < 1f) return -1;
            if (deeper > 1f) { float cover = SnowClimate.CoverAt(x, z); d = Math.Min(cover, d * deeper); }
            uint s = (uint)(nextId * 2654435761L);
            return Add(new Print
            {
                x = x, z = z, hx = hx, hz = hz, slide = slide, press = press, kick = kick, depth = d, rim = RimMm + RimPerMm * d,
                net0 = SnowClimate.NetAt(x, z), w1 = (s & 1023) * 0.00614f, w2 = ((s >> 10) & 1023) * 0.00614f
            });
        }

        static void PressNew(long id)
        {
            if (!have || !Valid(id)) return;
            Press(ref prints[id & (MaxPrints - 1)], pox, poz, pox + PN, poz + PN);
        }

        // ---- the feet ----
        sealed class Foot
        {
            public IntPtr owner;
            public float x, y, z, t;
            public bool seen, down;
            public long print = -1;
            public float plantX, plantZ, hx, hz;
            public float sink;
            public Transform toe; public bool toeLooked;
        }
        static readonly Dictionary<IntPtr, Foot> feet = new Dictionary<IntPtr, Foot>();
        static readonly Dictionary<IntPtr, IntPtr> ownerOf = new Dictionary<IntPtr, IntPtr>();      // PlayerFeet -> its PlayerCharacter
        static readonly Dictionary<IntPtr, float> feetSeen = new Dictionary<IntPtr, float>();       // a character -> when its feet were last set
        internal static bool FeetSeen(IntPtr who) => hooked && feetSeen.TryGetValue(who, out float t) && Time.time - t < 0.4f;
        static readonly Dictionary<IntPtr, float> sincePlant = new Dictionary<IntPtr, float>();     // a character -> metres it has gone since a foot was set down

        static void AfterFoot(PlayerFeet __instance, Transform __0)
        {
            Calls++;
            if (__0 == null || __instance == null) return;
            // (a foot in a ski's or a board's boot is put there instead, and presses no print: GearFit.cs)
            try { if (GearFit.Foot(__instance, __0)) return; } catch (Exception e) { WalkRuntime.Warn("feet on skis", e); }
            if (Off || !active) return;
            try { Follow(__instance, __0); }
            catch (Exception e) { if (Errors++ < 5) Plugin.L.LogWarning("Winter Walk: footprints: " + e.GetType().Name + ": " + e.Message); }
        }

        static void Follow(PlayerFeet owner, Transform foot)
        {
            float now = Time.time;
            IntPtr ok = owner.Pointer;
            if (!ownerOf.TryGetValue(ok, out IntPtr who)) { PlayerCharacter pc = owner.playerCharacter; who = pc != null ? pc.Pointer : IntPtr.Zero; ownerOf[ok] = who; }
            if (who == IntPtr.Zero) return;
            feetSeen[who] = now;
            if (!feet.TryGetValue(foot.Pointer, out Foot f)) feet[foot.Pointer] = f = new Foot();
            f.owner = who;
            Vector3 p = foot.position;      // where the game has set it, on the surface of what is under it
            bool onSnow = SnowTrails.WalkerOnSnow(who, out float bodySpeed, out float bvx, out float bvz);
            if (TestTrace > 0)
            {
                TestTrace--;
                PlayerCharacter tpc = owner.playerCharacter;
                Vector3 b = tpc != null ? tpc.transform.position : Vector3.zero;
                float own = -1f;
                if (traceAt.TryGetValue(who, out Vector3 b0) && traceT.TryGetValue(who, out float t0) && now - t0 > 0.001f)
                    own = (float)Math.Sqrt((b.x - b0.x) * (b.x - b0.x) + (b.z - b0.z) * (b.z - b0.z)) / (now - t0);
                if (own >= 0f || !traceAt.ContainsKey(who)) { traceAt[who] = b; traceT[who] = now; }
                trace.Append(now.ToString("0.000")).Append(' ').Append(foot.name).Append(' ').Append(bodySpeed.ToString("0.00")).Append(' ').Append(own.ToString("0.00")).Append(" | ");
                if (TestTrace == 0) { Trace = trace.ToString(); trace.Clear(); traceAt.Clear(); traceT.Clear(); }
            }
            float dt = now - f.t;
            bool fresh = f.seen && dt > 0f && dt < 0.25f;
            if (fresh)
            {
                float sp = (float)Math.Sqrt((p.x - f.x) * (p.x - f.x) + (p.z - f.z) * (p.z - f.z)) / dt;
                float limit = DownSlack + DownShare * bodySpeed;
                if (!f.down && sp < limit) Plant(f, foot, p, onSnow, bvx, bvz);
                else if (f.down && sp > limit * 1.3f + 0.1f) Lift(f, p, onSnow, bodySpeed);
                else if (f.down && f.print > 0) Stand(f, p, dt);
            }
            else { f.down = false; f.print = -1; }
            f.x = p.x; f.y = p.y; f.z = p.z; f.t = now; f.seen = true;

            // drawn sunk into the snow under it, eased (the print goes down as the foot does)
            if (NoSink) { f.sink = 0f; return; }
            float target = onSnow ? -SurfaceMm(p.x, p.z) * 0.001f * SinkShare : 0f;
            if (target < 0f) target = 0f;
            f.sink += (target - f.sink) * (1f - (float)Math.Exp(-(fresh ? dt : 0.033f) / 0.03f));
            if (f.sink > 0.0005f) foot.position = new Vector3(p.x, p.y - f.sink, p.z);
        }

        static void Plant(Foot f, Transform foot, Vector3 p, bool onSnow, float bvx, float bvz)
        {
            f.down = true; f.print = -1;
            if (!onSnow) SnowCoat.Stepped(f.owner, p, 0f, false, 0f);      // (on a floor or bare ground the snow is stamped off the feet)
            if (!onSnow || !have) return;
            // which way the foot points: from its bone to its toe's end; else the way the body goes
            float hx = bvx, hz = bvz;
            if (!f.toeLooked)
            {
                f.toeLooked = true;
                try
                {
                    for (int i = 0; i < foot.childCount && f.toe == null; i++)
                    {
                        Transform c = foot.GetChild(i);
                        for (int j = 0; j < c.childCount; j++) { Transform e = c.GetChild(j); if (e.name.EndsWith("_end", StringComparison.Ordinal)) { f.toe = e; break; } }
                    }
                }
                catch (Exception) { }
            }
            if (f.toe != null) { Vector3 e = f.toe.position; float ex = e.x - p.x, ez = e.z - p.z; if (ex * ex + ez * ez > 0.0004f) { hx = ex; hz = ez; } }
            float l = (float)Math.Sqrt(hx * hx + hz * hz);
            if (l < 1e-4f) return;
            hx /= l; hz /= l;
            f.hx = hx; f.hz = hz;
            f.plantX = p.x + hx * FootFwd; f.plantZ = p.z + hz * FootFwd;
            // (just down from a jump or a fall: the foot goes in deeper, by how hard it came down: SnowCoat)
            float impact = SnowCoat.Impact(f.owner);
            f.print = NewPrint(f.plantX, f.plantZ, hx, hz, impact > 0f ? 0.6f : 0f, 0f, 0f, 1f + 0.9f * impact);
            Plants++;
            SnowCoat.Stepped(f.owner, p, Valid(f.print) ? prints[f.print & (MaxPrints - 1)].depth : 0f, true, SnowClimate.FreshAt(f.plantX, f.plantZ));
            sincePlant[f.owner] = 0f;
            SnowSpray.Step(f.plantX, p.y, f.plantZ, hx, hz, false, (float)Math.Sqrt(bvx * bvx + bvz * bvz));
        }

        static void Stand(Foot f, Vector3 p, float dt)
        {
            if (!Valid(f.print)) { f.print = -1; return; }
            ref Print pr = ref prints[f.print & (MaxPrints - 1)];
            bool grew = false;
            if (pr.press < 1f) { pr.press += dt / PressTime; if (pr.press > 1f) pr.press = 1f; grew = true; }
            float along = (p.x + f.hx * FootFwd - f.plantX) * f.hx + (p.z + f.hz * FootFwd - f.plantZ) * f.hz;
            if (along > MaxSlide) along = MaxSlide;
            if (along > pr.slide + 0.004f) { pr.slide = along; grew = true; }
            if (grew) PressNew(f.print);
        }

        static void Lift(Foot f, Vector3 p, bool onSnow, float bodySpeed)
        {
            f.down = false;
            if (!Valid(f.print)) { f.print = -1; return; }
            ref Print pr = ref prints[f.print & (MaxPrints - 1)];
            pr.press = 1f; pr.kick = 1f;
            PressNew(f.print);
            Lifts++;
            if (onSnow) SnowSpray.Step(pr.x + pr.hx * (FootLen * 0.5f + pr.slide), p.y, pr.z + pr.hz * (FootLen * 0.5f + pr.slide), pr.hx, pr.hz, true, bodySpeed);
            f.print = -1;
        }

        // ---- walkers whose feet are not seen: prints along their path ----
        sealed class Path { public float along; public int side; }
        static readonly Dictionary<IntPtr, Path> paths = new Dictionary<IntPtr, Path>();

        internal static void Walked(IntPtr who, Vector3 a, Vector3 b, float speed)
        {
            if (Off || !active) return;
            float dx = b.x - a.x, dz = b.z - a.z, d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d < 1e-4f) return;
            // a walker whose feet this PC sets presses its own prints, unless it goes two strides without setting one down
            // (moved without stepping: the test companion's walk slides a player along)
            sincePlant.TryGetValue(who, out float since);
            sincePlant[who] = since + d;
            if (FeetSeen(who) && since + d < StepLen * 2.5f) return;
            float hx = dx / d, hz = dz / d;
            if (!paths.TryGetValue(who, out Path path)) paths[who] = path = new Path();
            path.along += d;
            float step = StepLen * (speed > 2.2f ? 1.35f : 1f);
            while (path.along >= step)
            {
                path.along -= step;
                float back = path.along, s = path.side == 0 ? 1f : -1f;
                path.side ^= 1;
                float x = b.x - hx * back - hz * 0.085f * s, z = b.z - hz * back + hx * 0.085f * s;      // (left of the way: -hz, hx)
                long id = NewPrint(x, z, hx, hz, 1f, 0.05f, 1f);
                if (id > 0) { PressNew(id); PathPrints++; }
            }
        }

        // ---- reading the snow's surface (for the feet) ----

        // The surface under a point in millimetres about the untouched snow, as the ground shader draws it: the lower of the
        // prints and the tracks' trough
        internal static float SurfaceMm(float x, float z)
        {
            float c = SnowTrails.ReliefMmAt(x, z);
            if (!have) return c;
            float fx = x / PTexel - 0.5f, fz = z / PTexel - 0.5f;
            int ix = FloorM(fx), iz = FloorM(fz);
            if (ix < pox || iz < poz || ix + 1 >= pox + PN || iz + 1 >= poz + PN) return c;
            float tx = fx - ix, tz = fz - iz;
            int r0 = (iz & (PN - 1)) * PN, r1 = ((iz + 1) & (PN - 1)) * PN, c0 = ix & (PN - 1), c1 = (ix + 1) & (PN - 1);
            float f = (Dec(field[r0 | c0]) * (1f - tx) + Dec(field[r0 | c1]) * tx) * (1f - tz) + (Dec(field[r1 | c0]) * (1f - tx) + Dec(field[r1 | c1]) * tx) * tz;
            return f < -0.1f && f < c ? f : c;
        }

        // ---- every frame, from SnowTrails ----
        internal static void Tick(Camera cam, bool walk, bool near)
        {
            TickRecord();
            if (!walk) { walkSince = -1f; Deactivate(); return; }
            if (Plugin.FootprintsOn != null && !Plugin.FootprintsOn.Value) { State = "off (config: [General] Footprints)"; Deactivate(); return; }
            if (walkSince < 0f) walkSince = Time.time;
            if (!hookTried && Time.time - walkSince > 3f) Hook();
            if (!near || Off || cam == null) { Deactivate(); return; }
            if (field == null) MakeWindow();
            Vector3 c = cam.transform.position;
            Centre(c);
            active = true;
            if (TestPattern) { TestPattern = false; DrawTest(cam); }
            if (TestList > 0) { ListPrints(TestList); TestList = 0; }
            up.Send(Budget, FloorM(c.x / PTexel) & (PN - 1), FloorM(c.z / PTexel) & (PN - 1));
            Shader.SetGlobalTexture("_BwmPrintTex", tex);
            Shader.SetGlobalFloat("_BwmPrints", 1f);
            // x: texture coordinates per metre; y: full strength this near the camera; z: nothing beyond; w: metres per texel
            Shader.SetGlobalVector("_BwmPrintParams", new Vector4(1f / (PN * PTexel), Reach, Reach + Fade, PTexel));
            if (Time.unscaledTime >= nextState)
            {
                nextState = Time.unscaledTime + 0.5f;
                State = (hooked ? "following the game's feet" : hookTried ? "prints along paths only" : "waiting to follow the feet") + "; " + Count + " prints (" + Plants + " set down, "
                    + Lifts + " lifted, " + PathPrints + " along paths); " + up.Sent + " tiles sent, " + up.Wholes + " whole; the last frame's " + up.Ms.ToString("0.000") + " ms" + (up.Problem != "" ? "; " + up.Problem : "");
            }
        }
        static float nextState;

        static void Deactivate()
        {
            if (!active) return;
            active = false;
            Shader.SetGlobalFloat("_BwmPrints", 0f);
        }

        // A new walk: the last one's prints go
        internal static void Clear()
        {
            for (int i = 0; i < prints.Length; i++) prints[i].id = 0;
            cells.Clear(); feet.Clear(); ownerOf.Clear(); feetSeen.Clear(); paths.Clear(); sincePlant.Clear();
            if (field != null) { for (int k = 0; k < field.Length; k++) field[k] = Untouched; up.MarkAll(); }
        }

        // For tests: a line of prints going away from the camera, left and right, as a walker's feet would leave them
        static void DrawTest(Camera cam)
        {
            Vector3 c = cam.transform.position, f = cam.transform.forward; f.y = 0f; f.Normalize();
            float hx = f.x, hz = f.z;
            for (int i = 0; i < 14; i++)
            {
                float s = (i & 1) == 0 ? 1f : -1f, along = 1.6f + i * 0.31f;
                float x = c.x + hx * along - hz * 0.09f * s, z = c.z + hz * along + hx * 0.09f * s;
                PressNew(NewPrint(x, z, hx, hz, 1f, 0.06f, 1f));
            }
            Last = "drew 14 test prints ahead";
        }

        // ---- recording the feet (tests) ----
        struct Rec { public float t; public long pc; public int foot; public float x, y, z, bx, by, bz; }
        static readonly List<Rec> recs = new List<Rec>();
        static float recordUntil;
        static int dumps;
        static void TickRecord()
        {
            if (TestRecord > 0) { recs.Clear(); recordUntil = Time.time + TestRecord; TestRecord = 0; Last = "recording"; }
            if (recordUntil <= 0f) return;
            if (Time.time > recordUntil) { recordUntil = 0f; Dump(); return; }
            Il2CppSystem.Collections.Generic.List<PlayerCharacter> all = PlayerCharacter.allPlayerCharacters;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                PlayerCharacter pc = all[i];
                if (pc == null) continue;
                try
                {
                    PlayerRegistry reg = pc.registry;
                    Vector3 b = pc.transform.position;
                    for (int k = 0; k < 2; k++)
                    {
                        Transform foot = k == 0 ? reg.leftFoot : reg.rightFoot;
                        if (foot == null) continue;
                        Vector3 p = foot.position;
                        recs.Add(new Rec { t = Time.time, pc = pc.Pointer.ToInt64(), foot = k, x = p.x, y = p.y, z = p.z, bx = b.x, by = b.y, bz = b.z });
                    }
                }
                catch (Exception e) { Last = "recording: " + e.GetType().Name + ": " + e.Message; }
            }
        }
        static void Dump()
        {
            try
            {
                string dir = @"Z:\Temp\claude\BigWalkMods\snow";
                Directory.CreateDirectory(dir);
                string file = System.IO.Path.Combine(dir, "feet-" + (++dumps) + ".csv");
                var sb = new StringBuilder("t,kind,pc,foot,name,x,y,z,bx,by,bz\n");
                foreach (Rec r in recs)
                    sb.Append(r.t.ToString("0.0000")).Append(",2,").Append(r.pc).Append(',').Append(r.foot).Append(',').Append(r.foot == 0 ? "foot_L" : "foot_R").Append(',')
                      .Append(r.x.ToString("0.0000")).Append(',').Append(r.y.ToString("0.0000")).Append(',').Append(r.z.ToString("0.0000")).Append(',')
                      .Append(r.bx.ToString("0.0000")).Append(',').Append(r.by.ToString("0.0000")).Append(',').Append(r.bz.ToString("0.0000")).Append('\n');
                File.WriteAllText(file, sb.ToString());
                Last = "wrote " + recs.Count + " rows to " + file;
            }
            catch (Exception e) { Last = "recording: " + e.GetType().Name + ": " + e.Message; }
            recs.Clear();
        }
    }
}
