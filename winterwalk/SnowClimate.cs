// Winter Walk: the Winter Isle's snowpack, by climate band (docs/winter-isle-snow-plan.md, stage 2).
//
// The island's build writes a climate map beside this plugin (WinterIsle.snowclimate: an 8 m grid of height, slope, the
// way the ground faces, the firs' shelter, exposure to the wind, lee or windward, and flags). Every point of it belongs to
// one band: its height band (eight, from the build's own highest ground), how it lies to the wind (sheltered under firs,
// a lee slope, open, windward) and whether it faces the sun (south) or not. Each band carries:
//   - Base: the island's authored winter cover, in millimetres (deeper the higher it lies);
//   - Fresh: loose snow fallen since, in millimetres;
//   - Net: everything that has fallen minus everything that has melted, a running total (Winter Walk's tracks store it
//     at each pass: snow fallen since fills a track in, melt since uncovers it again).
// The bands are stepped once a second from the weather: snowfall (WeatherDriver.Blizzard, and lighter snow by the hour's
// cloud), more on lee slopes and less under the firs' crowns; melt from the sun (the hour, the cloud, the height, the way
// the ground faces, the crowns' shade). A point's cover is its cell's band's, smoothed between neighbouring cells.
// Until the host's state is saved and sent (stage 3), every PC steps its own copy from the same shared inputs.
//
// The firs' crowns hold snow of their own (the canopy: BwmCanopy.hlsl draws it, TreeSnow.cs drops it): by height band
// and sunny or shaded ground, a load (0..1) that snowfall and frost fill and the sun empties within a few minutes,
// whatever lies on the ground, and a turnover clock that runs while snow falls or blows (clumps slide off by turns).
// The same load is the snow on roofs, posts, rocks and bushes (drawn from the second cover texture).
// Drifts have a state of their own by band (1 as built, 0 melted away, up to 1.5 after storms): they go slower than the
// crowns in the sun and are built up by storms, most on lee slopes.
//
// 2026-12-21 (the review of the snow's look): each band also knows how NEW its surface is (0 settled, 1 just snowed on;
// drawn only, as the wetness is: the ground's shader makes powder of it, soft, white and glittering, which settles again
// in some twenty minutes of weather), and the cover goes to the shaders at sixteen bits a channel (a thaw moved in
// jumps of 4 mm, a whole band at a time). The land's heights are lent to FarShadow.cs (Land).
using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace WinterWalk
{
    public static class SnowClimate
    {
        public static bool Loaded;
        public static string State = "not loaded";
        public static float Rate = 1f;                  // for tests: the weather's pace (2 = twice as fast)
        public static float StormMmPerMin = 12f;        // fresh snow on open ground in a full storm
        public static float LightMmPerMin = 0.6f;       // the ordinary snowfall at full cloud
        public static float MeltMmPerMin = 8f;          // full midday sun on open ground at the coast (open shore: bare in about 25 min of clear days)
        public static float ForceSun = -1f;             // for tests: 0..1 holds the sun's strength, -1 lets go
        public static bool TestReset;                   // for tests: back to the authored winter now (the host saves that at its next checkpoint)

        // the map
        static float x0, z0, cell; static int cw, cd;
        static float maxElev; static float[] edges;
        static ushort[] elev; static byte[] slope, aspect, canopy, flags; static sbyte[] exposure, lee;
        static uint[] prints; static int blockCells, bw, bd;
        static byte[] band;                             // each point's band
        public const int Heights = 8, Lies = 4, Suns = 2, Bands = Heights * Lies * Suns;
        // The height bands' edges (m): fine at the shore, where the thaw is quick and the snow thin, coarse on the mountain.
        // Part of the save's layout: change them and saved snowpacks no longer fit. (The last is the island's top.)
        static readonly float[] BandEdges = { 0f, 6f, 15f, 30f, 60f, 120f, 240f, 400f, 601f };
        // the bands' state
        public static readonly float[] Base = new float[Bands], Fresh = new float[Bands], Net = new float[Bands];
        static readonly float[] deposit = new float[Bands], melt = new float[Bands];
        static readonly float[] wet = new float[Bands];      // how wet each band's ground is (melting lately): drawn only, not saved
        // How new each band's surface is, 0 the settled winter .. 1 just snowed on: drawn only, not saved (the fresh snow
        // itself will not do for this: above 240 m it never melts, so it would say "new" for good). Snowfall brings it up
        // (PowderFillMm of it makes a surface new: a minute and a half of a full storm; the ordinary light snowfall holds
        // it at a tenth by day and a third on a snowy night), and it settles by half in about eight minutes of weather.
        static readonly float[] newness = new float[Bands];
        public static float PowderFillMm = 20f;         // snowfall, in millimetres on open ground, that makes a settled surface new
        public static float PowderSettleMinutes = 12f;  // the time (weather minutes) in which a new surface settles to 1/e of what it was
        public static float ForceNew = -1f;             // for tests: 0..1 holds every band's newness as drawn, -1 lets go
        public static float NewAt(float x, float z) => Loaded ? Mathf.Clamp01(ForceNew >= 0f ? ForceNew : Sample(x, z, newness)) : 0f;      // how new the surface is at a point
        public static double Seconds;                   // weather time stepped so far (in this save, while hosted)
        public static double WeatherOffset;             // added to the network clock for the weather (the save's: a storm resumes where it was)
        public static bool Paused = true;               // no walk: the weather waits (SnowTrails.Sync)
        static float lastStep;
        public static float Snowing, Sun;               // the latest inputs, 0..1 (for reading)

        // ---- the firs' crowns ----
        public const int Canopies = Heights * Suns;     // a height band on shaded or sunny ground
        public static float CrownFillStorm = 150f;      // seconds of full storm that load a bare crown
        public static float CrownFillCloud = 540f;      // ...of the ordinary snowfall at full cloud
        public static float CrownFillFrost = 1500f;     // ...of cold air alone (rime), so every morning's trees are white again
        public static float CrownMelt = 360f;           // seconds of full sun that empty a crown on open ground at the coast
        public static float TurnStorm = 240f;           // a clump slides off once in this long in a storm
        public static float TurnCloud = 1500f;          // ...and in the ordinary snowfall
        const float CrownAuthored = 0.92f;
        static readonly float[] load = new float[Canopies], loadWas = new float[Canopies];
        static readonly double[] turn = new double[Canopies], turnWas = new double[Canopies];
        static float crownAt, crownFor = 1f;            // the last change, and over how long it is shown
        public static int CrownJumps;                   // counts the changes that are not weather (a load, a reset): nothing drops for those
        public static float CrownGainPerSecond;         // what snowfall and rime load a crown with now, a second of real time
        public static float DriftMelt = 1500f;          // seconds of full sun that melt a drift away on open ground at the coast
        public static float DriftFill = 360f;           // seconds of full storm that build a drift half up again on open ground
        static readonly float[] drift = new float[Bands];
        public static float DriftAt(float x, float z) => Loaded ? Sample(x, z, drift) : 1f;      // a drift's state at a point (0..1.5)

        // The crowns' load and turnover clock as shown now (smoothed between the weather's steps), and their rates a
        // second. By the game's time (Time.time), so a slowed recording shows the boughs swing as they do.
        public static void Crown(int c, float now, out float amount, out float change, out double clock, out float clockRate)
        {
            float a = crownFor <= 0f ? 1f : (now - crownAt) / crownFor;
            a = a < 0f ? 0f : a > 1f ? 1f : a;
            amount = loadWas[c] + (load[c] - loadWas[c]) * a;
            clock = turnWas[c] + (turn[c] - turnWas[c]) * a;
            float span = Math.Max(0.05f, crownFor);
            change = (load[c] - loadWas[c]) / span;      // (kept through a late step: a bough's swing goes on)
            clockRate = (float)((turn[c] - turnWas[c]) / span);
        }
        // What is shown now becomes the start of the next change
        static void CrownHold(float now, float span)
        {
            for (int c = 0; c < Canopies; c++)
            {
                Crown(c, now, out float amount, out _, out double clock, out _);
                loadWas[c] = amount; turnWas[c] = clock;
            }
            crownAt = now; crownFor = span;
        }
        static void CrownReset()
        {
            for (int c = 0; c < Canopies; c++) { load[c] = loadWas[c] = CrownAuthored; turn[c] = turnWas[c] = 0.0; }
            for (int b = 0; b < Bands; b++) drift[b] = 1f;
            crownFor = 1f; CrownJumps++;
        }
        // The crowns, for the save and the other players (after the snowpack; a reader that does not know of them stops before)
        const int CrownMark = 0x4F4E4143;               // "CANO"
        const int DriftMark = 0x54465244;               // "DRFT", after the crowns
        public static void WriteCrowns(System.IO.BinaryWriter w)
        {
            w.Write(CrownMark); w.Write(Canopies);
            for (int c = 0; c < Canopies; c++) { w.Write(load[c]); w.Write(turn[c]); }
            w.Write(DriftMark); w.Write(Bands);
            for (int b = 0; b < Bands; b++) w.Write(drift[b]);
        }
        // The drifts' states after the crowns (a save or a host from before them has none: they stay as they are)
        static bool ReadDrifts(System.IO.BinaryReader r)
        {
            if (r.BaseStream.Length - r.BaseStream.Position < 8 + Bands * 4) return false;
            long at = r.BaseStream.Position;
            if (r.ReadInt32() != DriftMark || r.ReadInt32() != Bands) { r.BaseStream.Position = at; return false; }
            for (int b = 0; b < Bands; b++) drift[b] = Mathf.Clamp(r.ReadSingle(), 0f, 1.5f);
            return true;
        }
        public static bool ReadCrowns(System.IO.BinaryReader r)
        {
            if (r.BaseStream.Length - r.BaseStream.Position < 8 + Canopies * 12) return false;
            if (r.ReadInt32() != CrownMark || r.ReadInt32() != Canopies) return false;
            var l = new float[Canopies]; var q = new double[Canopies];
            for (int c = 0; c < Canopies; c++) { l[c] = r.ReadSingle(); q[c] = r.ReadDouble(); }
            float now = Time.time;
            bool jump = false;
            for (int c = 0; c < Canopies; c++) if (Math.Abs(l[c] - load[c]) > 0.08f || Math.Abs(q[c] - turn[c]) > 0.08) jump = true;
            for (int c = 0; c < Canopies; c++)
            {
                if (jump) { load[c] = loadWas[c] = Mathf.Clamp01(l[c]); turn[c] = turnWas[c] = q[c]; continue; }
                // a small correction (the host's every few seconds) moves what is shown and where it is going alike: the
                // rate, which times the boughs' swing, stays the weather's
                Crown(c, now, out float shown, out _, out double clock, out _);
                float by = Mathf.Clamp01(l[c]) - shown; double turned = q[c] - clock;
                loadWas[c] = Mathf.Clamp01(loadWas[c] + by); load[c] = Mathf.Clamp01(load[c] + by);
                turnWas[c] += turned; turn[c] += turned;
            }
            if (jump) CrownJumps++;
            ReadDrifts(r);
            return true;
        }
        // The canopy band of a point: its nearest climate point's height band and side to the sun (as the shader reads it)
        public static int CrownBandAt(float x, float z)
        {
            if (!Loaded) return 1;
            int ci = (int)Math.Floor((x - x0) / cell + 0.5f), cj = (int)Math.Floor((z - z0) / cell + 0.5f);
            ci = ci < 0 ? 0 : ci >= cw ? cw - 1 : ci; cj = cj < 0 ? 0 : cj >= cd ? cd - 1 : cj;
            return CrownBandOfCell(cj * cw + ci);
        }
        static int CrownBandOfCell(int i) => (flags[i] & 1) != 0 ? HeightOfBand(band[i]) * Suns + SunOfBand(band[i]) : 1;

        // The bands' layout, saved with a snowpack: a save of another layout starts from the authored cover
        public static int Layout
        {
            get
            {
                unchecked
                {
                    int h = 17 + Heights * 31 + Lies * 131 + Suns * 1031;
                    foreach (float e in BandEdges) h = h * 16777619 ^ (int)(e * 10f);
                    return h;
                }
            }
        }

        // Back to the island's authored winter (a new walk, or a save with no snow of its own)
        public static void Reset()
        {
            Seconds = 0; WeatherOffset = 0; lastStep = 0f;
            if (!Loaded) return;
            for (int b = 0; b < Bands; b++) { Base[b] = AuthoredBase(b); Fresh[b] = 0f; Net[b] = 0f; wet[b] = 0f; newness[b] = 0f; }
            CrownReset();
            nextCover = 0f;
        }

        // The island's heights (decimetres, a point every 'size' metres from 'left', 'near'), for whoever works the land's
        // shape out (FarShadow.cs: the mountain's shadow). The climate map's own array, not a copy: read it, never write.
        internal static bool Land(out float left, out float near, out float size, out int across, out int down, out ushort[] heights, out float highest)
        {
            left = x0; near = z0; size = cell; across = cw; down = cd; heights = elev; highest = maxElev;
            return Loaded && elev != null && cw > 1 && cd > 1;
        }

        // The snowpack's state, for the save and for the other players
        public static void Write(System.IO.BinaryWriter w)
        {
            w.Write(Layout); w.Write(Seconds); w.Write(Bands);
            for (int b = 0; b < Bands; b++) { w.Write(Base[b]); w.Write(Fresh[b]); w.Write(Net[b]); }
        }
        // false (and nothing changed) when it is of another layout
        public static bool Read(System.IO.BinaryReader r)
        {
            int layout = r.ReadInt32(); double seconds = r.ReadDouble(); int n = r.ReadInt32();
            if (layout != Layout || n != Bands) return false;
            var v = new float[n * 3];
            for (int i = 0; i < v.Length; i++) v[i] = r.ReadSingle();
            for (int b = 0; b < n; b++) { Base[b] = v[b * 3]; Fresh[b] = v[b * 3 + 1]; Net[b] = v[b * 3 + 2]; }
            Seconds = seconds;
            nextCover = 0f;
            return true;
        }
        // Reads a snowpack without taking it: whether it is of this layout and the same as this PC's (tests)
        public static bool ReadCheck(System.IO.BinaryReader r)
        {
            int layout = r.ReadInt32(); r.ReadDouble(); int n = r.ReadInt32();
            if (layout != Layout || n != Bands) return false;
            for (int i = 0; i < n * 3; i++) r.ReadSingle();
            return true;
        }
        // The 64 m block of the climate's map a point lies in (-1 off it), and its ground's fingerprint
        public static uint FingerprintAt(float x, float z)
        {
            if (!Loaded || prints == null) return 0u;
            int bi = (int)Math.Floor((x - x0) / (blockCells * cell)), bj = (int)Math.Floor((z - z0) / (blockCells * cell));
            return Fingerprint(bi, bj);
        }

        public static uint Fingerprint(int bi, int bj) => prints == null || bi < 0 || bj < 0 || bi >= bw || bj >= bd ? 0u : prints[bj * bw + bi];
        public static float BlockSize => blockCells * cell;

        public static void Load()
        {
            if (Loaded) return;
            try
            {
                string file = Path.Combine(Path.GetDirectoryName(typeof(SnowClimate).Assembly.Location), "WinterIsle.snowclimate");
                if (!File.Exists(file)) { State = "no WinterIsle.snowclimate beside the plugin"; return; }
                using (var r = new BinaryReader(File.OpenRead(file)))
                {
                    if (new string(r.ReadChars(4)) != "BWSC") { State = "not a climate file"; return; }
                    int version = r.ReadInt32();
                    if (version != 1) { State = "climate file version " + version + " (want 1)"; return; }
                    x0 = r.ReadSingle(); z0 = r.ReadSingle(); cell = r.ReadSingle(); cw = r.ReadInt32(); cd = r.ReadInt32();
                    blockCells = r.ReadInt32(); bw = r.ReadInt32(); bd = r.ReadInt32();
                    maxElev = r.ReadSingle(); int nb = r.ReadInt32();
                    for (int i = 0; i <= nb; i++) r.ReadSingle();      // the build's bands (the same as BandEdges since 2026-11-29)
                    edges = new float[BandEdges.Length]; for (int i = 0; i < BandEdges.Length; i++) edges[i] = BandEdges[i];
                    edges[edges.Length - 1] = Math.Max(maxElev, BandEdges[BandEdges.Length - 2] + 1f);
                    r.ReadSingle(); r.ReadSingle();      // the wind's way (the build has used it already)
                    int n = cw * cd;
                    elev = new ushort[n]; for (int i = 0; i < n; i++) elev[i] = r.ReadUInt16();
                    slope = r.ReadBytes(n); aspect = r.ReadBytes(n); canopy = r.ReadBytes(n);
                    exposure = new sbyte[n]; for (int i = 0; i < n; i++) exposure[i] = r.ReadSByte();
                    lee = new sbyte[n]; for (int i = 0; i < n; i++) lee[i] = r.ReadSByte();
                    flags = r.ReadBytes(n);
                    prints = new uint[bw * bd]; for (int i = 0; i < prints.Length; i++) prints[i] = r.ReadUInt32();
                }
                band = new byte[cw * cd];
                for (int i = 0; i < band.Length; i++) band[i] = (byte)BandOf(i);
                for (int b = 0; b < Bands; b++) { Base[b] = AuthoredBase(b); Fresh[b] = 0f; Net[b] = 0f; }
                CrownReset();
                Loaded = true;
                State = "loaded: " + cw + " x " + cd + " points of " + cell + " m, highest " + maxElev.ToString("0") + " m";
                Plugin.L.LogInfo("Winter Walk: snow climate " + State);
            }
            catch (Exception e) { State = "failed: " + e.GetType().Name + ": " + e.Message; Plugin.L.LogWarning("Winter Walk: snow climate " + State); }
        }

        static int HeightBand(float h)
        {
            for (int i = 1; i < edges.Length - 1; i++) if (h < edges[i]) return Mathf.Min(i - 1, Heights - 1);
            return Heights - 1;
        }
        // 0 sheltered under firs, 1 lee, 2 open, 3 windward
        static int LieOf(int i) => canopy[i] > 128 ? 0 : lee[i] > 25 ? 1 : lee[i] < -25 || exposure[i] > 15 ? 3 : 2;
        // 0 a slope turned from the sun (over 10 degrees, falling to the north, +z), 1 level ground and every other slope
        static int SunOf(int i) { float a = aspect[i] / 256f * 360f; float sz = (float)Math.Sin(a * Math.PI / 180.0); return slope[i] > 10 && sz > 0.3f ? 0 : 1; }
        static int BandOf(int i) => (HeightBand(elev[i] / 10f) * Lies + LieOf(i)) * Suns + SunOf(i);
        static int HeightOfBand(int b) => b / (Lies * Suns);
        static int LieOfBand(int b) => (b / Suns) % Lies;
        static int SunOfBand(int b) => b % Suns;

        // The island's authored winter cover: thin on the shore, deep on the mountain (millimetres)
        static float AuthoredBase(int b)
        {
            float h = (edges[HeightOfBand(b)] + edges[HeightOfBand(b) + 1]) * 0.5f;
            float depth = Mathf.Lerp(60f, 600f, Mathf.Clamp01(h / Mathf.Max(1f, maxElev * 0.6f)));
            if (LieOfBand(b) == 0) depth *= 0.6f;      // less under the crowns
            if (LieOfBand(b) == 3) depth *= 0.75f;     // scoured on windward ground
            return depth;
        }

        // How the snowfall falls on each kind of ground, and how the sun melts it
        static float DepositFactor(int b) { switch (LieOfBand(b)) { case 0: return 0.45f; case 1: return 1.4f; case 3: return 0.6f; default: return 1f; } }
        static float MeltFactor(int b)
        {
            float h = (edges[HeightOfBand(b)] + edges[HeightOfBand(b) + 1]) * 0.5f;
            float lapse = Mathf.Clamp01(1f - h / 320f);           // no thaw on the high pistes
            float aspectF = SunOfBand(b) == 1 ? 1f : 0.35f;       // shaded north faces thaw slowly
            float shade = LieOfBand(b) == 0 ? 0.35f : 1f;
            return lapse * aspectF * shade;
        }

        // A point's band (or -1 off the map or off the land)
        static int CellAt(float x, float z) { int ci = Mathf.RoundToInt((x - x0) / cell), cj = Mathf.RoundToInt((z - z0) / cell); return ci < 0 || cj < 0 || ci >= cw || cj >= cd ? -1 : cj * cw + ci; }
        public static bool OnLand(float x, float z) { if (!Loaded) return false; int c = CellAt(x, z); return c >= 0 && (flags[c] & 1) != 0; }
        public static int FlagsAt(float x, float z) { if (!Loaded) return 0; int c = CellAt(x, z); return c < 0 ? 0 : flags[c]; }
        public static int ShelterAt(float x, float z) { if (!Loaded) return 0; int c = CellAt(x, z); return c < 0 ? 0 : canopy[c]; }      // the firs' crowns over a point (0..255)

        // The snowpack's net change at a point (millimetres), smoothed between the four nearest points' bands
        public static float NetAt(float x, float z) => Sample(x, z, Net);
        // The cover at a point (millimetres of snow over the ground: 0 is bare)
        public static float CoverAt(float x, float z) { if (!Loaded) return 300f; return Mathf.Max(0f, Sample(x, z, Base) + Sample(x, z, Fresh)) * (1f - ScorchAt(x, z)); }
        public static float FreshAt(float x, float z) => Sample(x, z, Fresh) * (1f - ScorchAt(x, z));
        // (fire) The snowpack at a point whatever a fire has done to it (mm): what there is for a fire to boil off. CoverAt says
        // "none" of scorched ground, which is the very ground that steams (MonsterFire.Steam's callers ask this, and ScorchAt)
        public static float PackAt(float x, float z) { if (!Loaded) return 300f; return Mathf.Max(0f, Sample(x, z, Base) + Sample(x, z, Fresh)); }      // (fire)

        // ---- ground a fire has scorched (the monster: DinoDriver.Monster.cs) ----
        // A fire melts the snow where it burns, whatever the weather: each point of the map keeps the time until which it
        // is scorched (this PC's clock). The cover drawn there (the ground's snow, the snow on things, the drifts) is taken
        // away and the ground left wet; over the last ScorchFade seconds the snow comes back. Drawn only: the snowpack's
        // bands, the save and what friends are sent know nothing of it (every PC scorches the same places from the
        // monster's orders).
        public static float ScorchFade = 240f;
        public static int Scorches;
        static float[] scorchUntil; static float scorchLast;
        public static void Scorch(float x, float z, float radius, float seconds)
        {
            if (!Loaded || seconds <= 0f) return;
            if (scorchUntil == null) scorchUntil = new float[cw * cd];
            float now = Time.unscaledTime;
            int r = (int)(radius / cell) + 1, ci = Mathf.RoundToInt((x - x0) / cell), cj = Mathf.RoundToInt((z - z0) / cell);
            for (int j = cj - r; j <= cj + r; j++)
                for (int i = ci - r; i <= ci + r; i++)
                {
                    if (i < 0 || j < 0 || i >= cw || j >= cd) continue;
                    float dx = x0 + i * cell - x, dz = z0 + j * cell - z, d = (float)Math.Sqrt(dx * dx + dz * dz);
                    if (d > radius + cell * 0.5f) continue;
                    // (the rim comes back first)
                    float until = now + seconds - ScorchFade * 0.8f * Math.Min(1f, d / Math.Max(radius, 1f));
                    if (until > scorchUntil[j * cw + i]) scorchUntil[j * cw + i] = until;
                }
            if (now + seconds > scorchLast) scorchLast = now + seconds;
            Scorches++;
            nextCover = Math.Min(nextCover, now + 0.3f);
        }
        static float ScorchOf(int c, float now)
        {
            float left = scorchUntil[c] - now;
            return left <= 0f ? 0f : left >= ScorchFade ? 1f : left / ScorchFade;
        }
        // how scorched a point is now, 0..1
        public static float ScorchAt(float x, float z)
        {
            if (scorchUntil == null || Time.unscaledTime > scorchLast) return 0f;
            int c = CellAt(x, z);
            return c < 0 ? 0f : ScorchOf(c, Time.unscaledTime);
        }

        // ---- the lie of the land, for whatever walks it (the monster) ----
        public static float ElevAt(float x, float z) { if (!Loaded) return 0f; int c = CellAt(x, z); return c < 0 || (flags[c] & 1) == 0 ? -1f : elev[c] / 10f; }      // -1: sea, or off the map
        public static int SlopeAt(float x, float z) { if (!Loaded) return 0; int c = CellAt(x, z); return c < 0 ? 0 : slope[c]; }
        // a place on land no higher than 'top' and no steeper than 'steep' degrees, clear of what is built, at random
        public static bool RandomLand(System.Random random, float top, int steep, out float x, out float z)
        {
            x = z = 0f;
            if (!Loaded) return false;
            for (int attempt = 0; attempt < 200; attempt++)
            {
                int c = random.Next(cw * cd);
                if ((flags[c] & 1) == 0 || (flags[c] & (2 | 4)) != 0 || elev[c] / 10f > top || elev[c] / 10f < 3f || slope[c] > steep) continue;
                x = x0 + (c % cw) * cell; z = z0 + (c / cw) * cell;
                return true;
            }
            return false;
        }
        // How old the snow's surface is at a point, 0 fresh powder .. 1 old wet snow (BwmCover.hlsl's BwmSnowAge)
        public static float AgeAt(float x, float z)
        {
            if (!Loaded) return 0f;
            Crown(CrownBandAt(x, z), Time.time, out float amount, out _, out _, out _);
            return Mathf.Clamp01((0.85f - amount) / 0.6f);
        }
        public static float WetAt(float x, float z) => Loaded ? Mathf.Clamp01(Sample(x, z, wet)) : 0f;      // how wet the snow is there: melting now (0..1)

        static float Sample(float x, float z, float[] values)
        {
            if (!Loaded) return 0f;
            float fx = (x - x0) / cell, fz = (z - z0) / cell;
            int i = Mathf.FloorToInt(fx), j = Mathf.FloorToInt(fz);
            float tx = fx - i, tz = fz - j;
            float v00 = V(i, j, values), v10 = V(i + 1, j, values), v01 = V(i, j + 1, values), v11 = V(i + 1, j + 1, values);
            return (v00 * (1f - tx) + v10 * tx) * (1f - tz) + (v01 * (1f - tx) + v11 * tx) * tz;
        }
        static float V(int i, int j, float[] values)
        {
            i = Mathf.Clamp(i, 0, cw - 1); j = Mathf.Clamp(j, 0, cd - 1);
            return values[band[j * cw + i]];
        }

        // Once a second: the weather's step
        public static void Tick()
        {
            if (!Loaded) return;
            float now = Time.unscaledTime;
            if (Paused) { lastStep = 0f; return; }
            if (TestReset) { TestReset = false; double keep = WeatherOffset; Reset(); WeatherOffset = keep; return; }
            if (lastStep == 0f) { lastStep = now; return; }
            float dt = now - lastStep;
            if (dt < 1f) return;
            lastStep = now;
            float real = Mathf.Min(dt, 10f);
            dt = Mathf.Min(dt, 10f) * Rate;
            Seconds += dt;
            float storm = WeatherDriver.Blizzard;
            float clouded = WeatherDriver.Cloud * (ForceSun >= 0f ? 1f - Mathf.Clamp01(ForceSun) : 1f);      // (a sun held for a test is a clear sky: no light snow meanwhile)
            Snowing = Mathf.Clamp01(storm + clouded * (LightMmPerMin / StormMmPerMin));
            float hour = 12f;
            try { Enviro.EnviroManager env = Enviro.EnviroManager.instance; if (env != null && env.Time != null) hour = env.Time.Settings.timeOfDay; } catch (Exception) { }
            float daylight = Mathf.Clamp01(Mathf.Sin((hour - 6f) / 12f * Mathf.PI));      // 0 at 6 h and 18 h, 1 at noon
            Sun = ForceSun >= 0f ? Mathf.Clamp01(ForceSun) : daylight * (1f - Mathf.Clamp01(WeatherDriver.Cloud * 0.8f + storm)) ;
            float minutes = dt / 60f;
            float fall = (storm * StormMmPerMin + clouded * LightMmPerMin * (1f - storm)) * minutes;
            float thaw = Sun * MeltMmPerMin * minutes;
            for (int b = 0; b < Bands; b++)
            {
                float add = fall * DepositFactor(b);
                float sub = thaw * MeltFactor(b);
                float before = Base[b] + Fresh[b];
                Fresh[b] += add;
                float fromFresh = Mathf.Min(Fresh[b], sub);
                Fresh[b] -= fromFresh;
                float fromBase = Mathf.Min(Base[b], sub - fromFresh);
                Base[b] -= fromBase;
                Fresh[b] = Mathf.Min(Fresh[b], 1500f);      // (a metre and a half of fresh snow at most)
                Net[b] += Base[b] + Fresh[b] - before;      // (what the pack really gained or lost: not what the cap cut off)
                // wet while it melts (in about three minutes), drying in about six once it stops
                float wetTo = sub > 0.0005f * minutes * 60f ? 1f : 0f;
                wet[b] += (wetTo - wet[b]) * Math.Min(1f, minutes / (wetTo > wet[b] ? 3f : 6f));
                // new while snow falls on it, settling whatever the sun does
                float fresher = newness[b] + add / Math.Max(1f, PowderFillMm) - newness[b] * Math.Min(1f, minutes / Math.Max(0.5f, PowderSettleMinutes));
                newness[b] = fresher < 0f ? 0f : fresher > 1f ? 1f : fresher;
            }
            // the firs' crowns: filled by snowfall and rime out of the sun, emptied by it (the less the higher they stand,
            // and on ground turned from it)
            CrownHold(Time.time, Math.Max(0.05f, real * Time.timeScale));
            float cloudSnow = Mathf.Clamp01(clouded) * (1f - storm);
            float gain = (storm / CrownFillStorm + cloudSnow / CrownFillCloud + (1f - Sun) / CrownFillFrost) * dt;
            CrownGainPerSecond = gain / Math.Max(0.001f, real);
            for (int c = 0; c < Canopies; c++)
            {
                int h = c / Suns;
                float lapse = Mathf.Clamp01(1f - (edges[h] + edges[h + 1]) * 0.5f / 320f);
                float side = c % Suns == 1 ? 1f : 0.35f;
                load[c] = Mathf.Clamp01(load[c] + gain - Sun * lapse * side * dt / CrownMelt);
                turn[c] += (storm / TurnStorm + cloudSnow / TurnCloud) * dt;
            }
            // the drifts: melted down by the sun (slower than the crowns, and as the snowpack is by height, the way the
            // ground faces and the crowns' shade), built up by storms where the wind lays snow down
            for (int b = 0; b < Bands; b++)
            {
                float build = (storm + cloudSnow * 0.08f) * DepositFactor(b) * 0.5f / DriftFill;
                drift[b] = Mathf.Clamp(drift[b] + build * dt - Sun * MeltFactor(b) * dt / DriftMelt, 0f, 1.5f);
            }
            State = "weather " + (Seconds / 60.0).ToString("0.0") + " min: snowing " + Snowing.ToString("0.00") + ", sun " + Sun.ToString("0.00") + "; fresh on open lowland " + Fresh[(0 * Lies + 2) * Suns].ToString("0") + " mm, on high pistes " + Fresh[((Heights - 1) * Lies + 2) * Suns].ToString("0") + " mm; base at the shore " + Base[(0 * Lies + 2) * Suns + 1].ToString("0") + " mm; firs hold " + load[1].ToString("0.00") + " on the low sunny ground, " + load[Canopies - 2].ToString("0.00") + " high up; drifts " + drift[(0 * Lies + 2) * Suns + 1].ToString("0.00") + " at the shore; surface new " + newness[(0 * Lies + 2) * Suns + 1].ToString("0.00") + " on open lowland, " + newness[((Heights - 1) * Lies + 2) * Suns + 1].ToString("0.00") + " high up";
        }

        // ---- the cover, as the shaders see it (BwmCover.hlsl) ----
        // Every CoverEvery seconds the bands are drawn over the 8 m map into a small texture: r the cover and g the fresh
        // snow (0 to 1020 mm), b how wet the ground is (melting lately, where the snow is thin), a each point's canopy
        // band. Off the land, the shore's band.
        // Sixteen bits a channel since 2026-12-21 (0.016 mm a step). At eight a step was 4 mm, and a band has one value:
        // the ground's shader shows the heath through snow thinner than 50 mm, so in a thaw the heath's edge jumped about
        // every half minute, over every point of the band at once. (Eight bits again, with their 4 mm steps, on a graphics
        // card that will not make the wider texture; CoverFine false draws the old steps into the wide one, to compare.)
        public static float CoverEvery = 2f;
        public static bool CoverOff;                    // for tests: the shaders draw the authored winter
        public static bool CoverFine = true;            // for tests: false rounds the cover to the 4 mm steps it had until 2026-12-21
        public static bool CoverDrawn => coverOn;       // the cover texture is with the shaders
        static Texture2D coverTex; static ushort[] coverWords; static byte[] coverBytes; static GCHandle coverPin; static int coverUpload;
        static bool coverWide;                          // the cover texture has sixteen bits a channel
        static Texture2D cover2Tex; static byte[] cover2Bytes; static GCHandle cover2Pin;
        static ushort Word(float share) { int w = (int)(share * 65535f + 0.5f); return (ushort)(w < 0 ? 0 : w > 65535 ? 65535 : w); }
        static float nextCover; static bool coverOn;
        public static void CoverSoon() { nextCover = 0f; }
        public static void DrawCover(bool walk)
        {
            bool want = walk && Loaded && !CoverOff;
            if (!want) { if (coverOn) { Shader.SetGlobalFloat("_BwmCover", 0f); Shader.SetGlobalFloat("_BwmCover2", 0f); coverOn = false; } return; }
            float now = Time.unscaledTime;
            if (coverOn && now < nextCover) return;
            nextCover = now + CoverEvery;
            if (coverTex == null)
            {
                coverWide = false;
                try
                {
                    coverTex = new Texture2D(cw, cd, TextureFormat.RGBA64, false, true);
                    coverWide = coverTex.format == TextureFormat.RGBA64;
                    if (!coverWide) { UnityEngine.Object.Destroy(coverTex); coverTex = null; }
                }
                catch (Exception) { coverTex = null; coverWide = false; }
                if (coverTex == null)
                {
                    coverTex = new Texture2D(cw, cd, TextureFormat.RGBA32, false, true);
                    Plugin.L.LogInfo("Winter Walk: the snow cover's texture has eight bits a channel here (the sixteen-bit one could not be made): a thaw moves in 4 mm steps");
                }
                coverTex.name = "Winter Walk snow cover";
                coverTex.wrapMode = TextureWrapMode.Clamp;
                coverTex.filterMode = FilterMode.Bilinear;
                coverTex.hideFlags = HideFlags.HideAndDontSave;
                coverWords = new ushort[cw * cd * 4];
                coverBytes = new byte[cw * cd * 4 * (coverWide ? 2 : 1)];      // (wide: only for the slow way of sending it)
                cover2Tex = new Texture2D(cw, cd, TextureFormat.RGBA32, false, true);
                cover2Tex.name = "Winter Walk snow on things";
                cover2Tex.wrapMode = TextureWrapMode.Clamp;
                cover2Tex.filterMode = FilterMode.Bilinear;
                cover2Tex.hideFlags = HideFlags.HideAndDontSave;
                cover2Bytes = new byte[cw * cd * 4];
            }
            // each band's three values, then every point takes its band's
            var r = new ushort[Bands]; var g = new ushort[Bands]; var bl = new ushort[Bands];
            for (int b = 0; b < Bands; b++)
            {
                float cover = Base[b] + Fresh[b];
                if (cover < 0f) cover = 0f;
                float fresh = Math.Max(0f, Fresh[b]);
                float thin = cover <= 20f ? 1f : cover >= 80f ? 0f : 1f - (cover - 20f) / 60f;
                if (!CoverFine) { cover = (float)Math.Floor(cover / 4f + 0.5f) * 4f; fresh = (float)Math.Floor(fresh / 4f + 0.5f) * 4f; }
                r[b] = Word(cover / 1020f);
                g[b] = Word(fresh / 1020f);
                bl[b] = Word(wet[b] * thin);
            }
            int shore = (0 * Lies + 2) * Suns + 1;
            // the snow on things (BwmCover.hlsl): r the crowns' load of each canopy band (the surface snow), g the drifts'
            // state / 1.5, b how wet the snow is (melting now, at any depth)
            var crownByte = new byte[Canopies];
            float shown = Time.time;
            for (int c = 0; c < Canopies; c++) { Crown(c, shown, out float amount, out _, out _, out _); crownByte[c] = (byte)(Mathf.Clamp01(amount) * 255f + 0.5f); }
            // (...and a how new the surface is, in steps of 1 / 254: a full 255 is what this texture held before it knew, which the shader reads as 0)
            var dr = new byte[Bands]; var wt = new byte[Bands]; var nw = new byte[Bands];
            for (int b = 0; b < Bands; b++)
            {
                dr[b] = (byte)(Mathf.Clamp(drift[b], 0f, 1.5f) / 1.5f * 255f + 0.5f); wt[b] = (byte)(Mathf.Clamp01(wet[b]) * 255f + 0.5f);
                nw[b] = (byte)(Mathf.Clamp01(ForceNew >= 0f ? ForceNew : newness[b]) * 254f + 0.5f);
            }
            bool scorched = scorchUntil != null && now <= scorchLast;
            for (int c = 0, k = 0; c < band.Length; c++, k += 4)
            {
                int b = (flags[c] & 1) != 0 ? band[c] : shore;
                int canopy = CrownBandOfCell(c);
                coverWords[k] = r[b]; coverWords[k + 1] = g[b]; coverWords[k + 2] = bl[b]; coverWords[k + 3] = (ushort)(canopy * 257);      // (the firs read the band as a * 255: BwmCanopy.hlsl)
                cover2Bytes[k] = crownByte[canopy]; cover2Bytes[k + 1] = dr[b]; cover2Bytes[k + 2] = wt[b]; cover2Bytes[k + 3] = nw[b];
                if (!scorched || scorchUntil[c] <= now) continue;
                // scorched by a fire: the snow gone from the ground and from things, the ground wet
                float s = ScorchOf(c, now), keep = 1f - s;
                byte wetByte = (byte)(s * 255f);
                ushort wetWord = (ushort)(s * 65535f);
                coverWords[k] = (ushort)(coverWords[k] * keep); coverWords[k + 1] = (ushort)(coverWords[k + 1] * keep);
                if (wetWord > coverWords[k + 2]) coverWords[k + 2] = wetWord;
                cover2Bytes[k] = (byte)(cover2Bytes[k] * keep); cover2Bytes[k + 1] = (byte)(cover2Bytes[k + 1] * keep);
                if (wetByte > cover2Bytes[k + 2]) cover2Bytes[k + 2] = wetByte;
            }
            // (a card with only the eight-bit texture: each value to its nearest byte, which is the 4 mm step there was)
            if (!coverWide) for (int q = 0; q < coverBytes.Length; q++) coverBytes[q] = (byte)((coverWords[q] + 128) / 257);
            if (scorched) nextCover = Math.Min(nextCover, now + 1f);      // (the snow's return is drawn every second)
            if (coverUpload <= 1)
            {
                try
                {
                    if (!coverPin.IsAllocated) coverPin = coverWide ? GCHandle.Alloc(coverWords, GCHandleType.Pinned) : GCHandle.Alloc(coverBytes, GCHandleType.Pinned);
                    if (!cover2Pin.IsAllocated) cover2Pin = GCHandle.Alloc(cover2Bytes, GCHandleType.Pinned);
                    coverTex.LoadRawTextureData(coverPin.AddrOfPinnedObject(), coverWide ? coverWords.Length * 2 : coverBytes.Length);
                    cover2Tex.LoadRawTextureData(cover2Pin.AddrOfPinnedObject(), cover2Bytes.Length);
                    coverUpload = 1;
                }
                catch (Exception) { coverUpload = 2; }
            }
            if (coverUpload == 2)
            {
                if (coverWide) Buffer.BlockCopy(coverWords, 0, coverBytes, 0, coverBytes.Length);
                coverTex.LoadRawTextureData(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>(coverBytes));
                cover2Tex.LoadRawTextureData(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>(cover2Bytes));
            }
            coverTex.Apply(false, false);
            cover2Tex.Apply(false, false);
            if (!coverOn)
            {
                float su = 1f / (cell * cw), sv = 1f / (cell * cd);
                Shader.SetGlobalTexture("_BwmCoverTex", coverTex);
                Shader.SetGlobalVector("_BwmCoverParams", new Vector4(su, 0.5f / cw - x0 * su, sv, 0.5f / cd - z0 * sv));
                Shader.SetGlobalVector("_BwmCoverSize", new Vector4(cw, cd, 0f, 0f));
                Shader.SetGlobalFloat("_BwmCover", 1f);
                Shader.SetGlobalTexture("_BwmCover2Tex", cover2Tex);
                Shader.SetGlobalFloat("_BwmCover2", 1f);
                coverOn = true;
            }
        }

        // For the companion: what the snow is at a point
        public static string Probe(float x, float z)
        {
            if (!Loaded) return State;
            int c = CellAt(x, z);
            if (c < 0) return "off the map";
            int b = band[c];
            Crown(CrownBandOfCell(c), Time.time, out float crown, out float crownChange, out double crownClock, out _);
            return "drift " + drift[b].ToString("0.00") + "; crown band " + CrownBandOfCell(c) + ": load " + crown.ToString("0.000") + " (" + (crownChange * 1000f).ToString("0.00") + "/1000 s), clock " + crownClock.ToString("0.000") + "; band " + b + " (height " + HeightOfBand(b) + ", lie " + LieOfBand(b) + ", sun " + SunOfBand(b) + "): cover " + CoverAt(x, z).ToString("0") + " mm (base " + Base[b].ToString("0") + ", fresh " + Fresh[b].ToString("0") + "), net " + Net[b].ToString("0") + " mm; flags " + flags[c] + ", canopy " + canopy[c] + ", exposure " + exposure[c] + ", lee " + lee[c];
        }
        public static float ProbeX, ProbeZ;
        public static string ProbeHere => Probe(ProbeX, ProbeZ);
    }
}
