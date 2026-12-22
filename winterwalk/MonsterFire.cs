// Winter Walk: fire (the monster's breath, the fires it leaves, the trees it sets alight), as SnowSpray draws snow:
// every tongue of flame, billow of smoke and spark is a particle this PC simulates itself (plain arrays) and draws
// instanced with the Dinosaurs pack's "Monster Fire" quad (BWM/Fire: the matrix is the particle, see the shader's head).
// DinoDriver.Monster.cs says where the breath goes and where its fires burn on; the burning trees are Dresser's
// (Dresser.Fire.cs). All of it is this PC's own picture: what burns is the same everywhere (the host's orders), each
// flame is not.
//
// What makes it a blaze (2026-12-07; the user: "a glorious, detailed blaze that looks like a focused bonfire"):
//  - a flame is a tongue, two to three times as long as wide, standing along the way it moves, cut out of scrolling
//    noise by the shader (this file makes the noise: MakeNoise), white-hot low in its heart, red and sooty at its tip;
//  - a fire is built like a bonfire (Bonfire): tongues standing on the ground that lean in to the middle, taller in the
//    middle, tongues breaking away above them, sparks carried up, smoke over it all, lit from below;
//  - the breath is a tight hot core inside a ragged sheath, with licks peeling off along it and sparks thrown ahead;
//  - smoke is drawn first, flames over it, sparks last (three materials, one render queue apart: instanced batches are
//    otherwise sorted by distance, batch by batch).
//
// 2026-12-21 (the user: "the snow and fire effects can be made much more striking and believable"):
//  - rooted tongues: a flame lit on the ground, a roof or a wall keeps its foot where it was lit, and is drawn from that
//    foot to where its head has flown, so it stands on its fuel and stretches as it rises; it lets go only once it is 1.9
//    times its length. (Each quad used to float up whole: a bonfire was a fountain of leaves.) The tongues that "break
//    away above", and a tree's, stay free;
//  - smoke has a tone of its own (soot from a building, grey from wood, white steam) and takes the wind the snow falls on
//    (SnowFall.WindNow; it had its own, and only in a blizzard), widening fast at first and slowly after;
//  - steam (Steam): white billows where fire meets snow: thrown out along the ground under the breath's strike, boiling
//    off round a young bonfire, off a fir as it catches, and thinly off the scorched ground for a while after. Only where
//    snow lay and nothing had burnt it bare already, which whoever asks decides (DinoDriver: before the scorch);
//  - sparks cool to red, flare, and one in six is a long ember that rides the fire's heat up and drifts downwind for
//    seconds; their jitter no longer goes with the frame rate;
//  - flames and puffs are drawn far to near (they cover what is behind them, so order shows), by a counting sort;
//  - every fire's light is FireLights' now (this file only says where and how strong), and the tick is FireDriver's, last
//    in the frame, whether or not the monster is about; chimneys' smoke comes through here too (Chimney);
//  - the noise has mips; near the cap of particles lingering fires thin out first.
//
// Tests: get?path=WinterWalk.MonsterFire.State ; set ...TestBonfire=true (a bonfire TestAhead metres before this
// player, of TestRadius, on this PC alone) ; the look, live: Bright, Heat, BreakUp, Cover (1 each), Soft (how softly things
// meet what is behind them; 0: hard edges), Air (how far the air carries them; 0: not), Glare (white heat added to a
// flame's heart; 0 as it ships), SteamAmount, NoRoots, NoSort ; Amount.
using System;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering;

namespace WinterWalk
{
    public static class MonsterFire
    {
        public static float Amount = 1f;
        public static bool Off;
        public static string State = "not started";
        public static int Made;
        public static float SeeFar = 700f;      // no fire is simulated further from the camera than this
        public static float Bright = 1f, Heat = 1f, BreakUp = 1f, Cover = 1f;      // BWM/Fire's _BwmFireTune
        public static float NightBoost = 0.35f;       // (the shader keeps 0.62 of a flame's brightness at night; this gives some back: 0.84)
        public static float BuildingFierce = 1f;      // live: how many flames a building alight throws (BuildingFire.cs)
        public static float Soft = 1f, Air = 1f, Glare = 0f;      // BWM/Fire's _BwmFireTune2: soft edges (0: hard), the air's carry (0: none), white heat added to a flame's heart
        public static float SteamAmount = 1f;         // live: the steam where fire meets snow (0: none)
        public static bool NoRoots, NoSort;           // tests: tongues float free as they did; particles drawn in any order
        public static bool TestBonfire;
        public static float TestRadius = 3f, TestAhead = 16f, TestStrength = 1f, TestDrop = 1.35f;

        const int Max = 7000, Batch = 1023;
        const byte Jet = 0, Flame = 1, Smoke = 2, Ember = 3;
        const float Foot = 0.24f;      // a flame on the ground stands this far up its length: its widest part (a third up) is at the ground, its foot under it
        static readonly float[] px = new float[Max], py = new float[Max], pz = new float[Max], vx = new float[Max], vy = new float[Max], vz = new float[Max];
        static readonly float[] age = new float[Max], life = new float[Max], s0 = new float[Max], s1 = new float[Max], h0 = new float[Max], h1 = new float[Max], alpha = new float[Max];
        static readonly float[] el = new float[Max], sd = new float[Max];      // how long it is in widths; a number of its own
        static readonly float[] rx = new float[Max], ry = new float[Max], rz = new float[Max];      // a rooted tongue's foot
        static readonly bool[] rooted = new bool[Max];
        static readonly float[] tn = new float[Max], rs = new float[Max];      // smoke: its tone (0 soot, 0.5 wood smoke, 1 steam) and how fast it rises (0: by its tone); a spark: tn 1 is a long ember
        static readonly byte[] kind = new byte[Max];
        static int count;
        internal static bool Bound => mesh != null && material != null;
        internal static void Clear() { count = 0; fires = 0; }
        // for the debug log's mark: every particle's place and size
        internal static void Each(Action<float, float, float, float> f) { for (int i = 0; i < count; i++) f(px[i], py[i], pz[i], Math.Max(s0[i], s1[i])); }
        static readonly System.Random random = new System.Random();
        static float R() => (float)random.NextDouble();
        static float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
        static float lod = 1f;
        static int N(float rate, float dt) { float n = rate * dt * Amount * much * lod; int whole = (int)n; return whole + (R() < n - whole ? 1 : 0); }

        static Mesh mesh; static Material material, smokeMaterial, sparkMaterial;
        static Texture2D noise;
        static Il2CppStructArray<Matrix4x4>[] batches;
        static float cx, cy, cz, fwdX, fwdY, fwdZ = 1f, much = 1f, room = 1f, nextState; static bool haveCamera;
        static bool testPlaced, testSnow; static float testX, testY, testZ, testSince;
        static int fires, sparks;
        // (far to near: a counting sort on the distance along the camera's way)
        const int Buckets = 1024;
        static readonly int[] order = new int[Max], sorted = new int[Max], bucket = new int[Buckets + 1];
        static readonly short[] keyOf = new short[Max];

        internal static void Use(Mesh quad, Material fire)
        {
            if (quad == null || fire == null) return;
            if (mesh == quad && material == fire && smokeMaterial != null) return;      // (bound already: FireDriver and the monster may both say)
            mesh = quad; material = fire; smokeMaterial = sparkMaterial = null;
            try { MakeNoise(); }
            catch (Exception e) { Plugin.L.LogWarning("Winter Walk: the fire's noise could not be made (" + e.GetType().Name + ": " + e.Message + "): flames will be plain"); }
            try
            {
                Shader.SetGlobalVector("_BwmFireTune", new Vector4(Bright, Heat, BreakUp, Cover));
                Shader.SetGlobalVector("_BwmFireTune2", new Vector4(Soft > 0f ? Soft : -1f, Air > 0f ? Air : -1f, Glare, 0f));
                smokeMaterial = new Material(fire); smokeMaterial.renderQueue = fire.renderQueue - 1; smokeMaterial.enableInstancing = true;
                sparkMaterial = new Material(fire); sparkMaterial.renderQueue = fire.renderQueue + 1; sparkMaterial.enableInstancing = true;
            }
            catch (Exception e) { smokeMaterial = sparkMaterial = null; Plugin.L.LogWarning("Winter Walk: the fire draws in one layer (" + e.GetType().Name + ": " + e.Message + ")"); }
        }
        internal static bool Near(float x, float z, float within) { float dx = x - cx, dz = z - cz; return haveCamera && dx * dx + dz * dz < within * within; }

        // ---- the noise the shader cuts its flames from: 256 px, tiling; r billows, g filaments, b fine grain, a a slow field ----
        static readonly float[] gradX = new float[16], gradY = new float[16];
        static float Corner(int ix, int iy, int period, int salt, float fx, float fy)
        {
            ix %= period; iy %= period;
            uint h;
            unchecked
            {
                h = (uint)(ix * 374761393 + iy * 668265263) ^ (uint)(salt * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
            }
            int g = (int)(h & 15u);
            return gradX[g] * fx + gradY[g] * fy;
        }
        static float Perlin(float x, float y, int period, int salt)
        {
            int ix = (int)x, iy = (int)y; float fx = x - ix, fy = y - iy;
            float sx = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f), sy = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f);
            float a = Corner(ix, iy, period, salt, fx, fy), b = Corner(ix + 1, iy, period, salt, fx - 1f, fy);
            float c = Corner(ix, iy + 1, period, salt, fx, fy - 1f), d = Corner(ix + 1, iy + 1, period, salt, fx - 1f, fy - 1f);
            return a + (b - a) * sx + (c - a) * sy + (a - b - c + d) * sx * sy;
        }
        static void MakeNoise()
        {
            if (noise == null)
            {
                const int S = 256;
                for (int g = 0; g < 16; g++) { gradX[g] = (float)Math.Cos(g * Math.PI / 8.0 + 0.2); gradY[g] = (float)Math.Sin(g * Math.PI / 8.0 + 0.2); }
                var bytes = new byte[S * S * 4];
                var field = new float[S * S];
                for (int c = 0; c < 4; c++)
                {
                    int first = c == 0 ? 4 : c == 1 ? 5 : c == 2 ? 12 : 3, octaves = c == 3 ? 3 : c == 2 ? 4 : 5;
                    double sum = 0.0, squares = 0.0;
                    for (int y = 0; y < S; y++)
                        for (int x = 0; x < S; x++)
                        {
                            float u = (x + 0.5f) / S, v = (y + 0.5f) / S, total = 0f, weight = 1f;
                            int period = first;
                            for (int o = 0; o < octaves; o++, period *= 2, weight *= 0.5f)
                            {
                                float value = Perlin(u * period, v * period, period, c * 17 + o);
                                if (c == 1) { value = 1f - 2.4f * Math.Abs(value); if (value < 0f) value = 0f; value *= value; }      // (ridges: thin bright filaments)
                                total += weight * value;
                            }
                            field[y * S + x] = total; sum += total; squares += (double)total * total;
                        }
                    // spread about a half (a sum of octaves keeps to the middle; the shader counts on 0.5 give or take 0.2)
                    float mean = (float)(sum / (S * S)), deviation = (float)Math.Sqrt(Math.Max(1e-9, squares / (S * S) - (double)mean * mean));
                    for (int k = 0; k < S * S; k++)
                    {
                        float v = 0.5f + (field[k] - mean) / deviation * 0.21f;
                        bytes[k * 4 + c] = (byte)(v <= 0f ? 0 : v >= 1f ? 255 : (int)(v * 255f + 0.5f));
                    }
                }
                // With its mips (2026-12-21: without them a far flame, tens of pixels of a 256 px noise, sparkled), each
                // made here from the one above by a box (it tiles, so its mips do) and loaded whole: the raw data of a
                // texture with a mip chain must be all of it (349,524 bytes), or the load throws
                int whole = 0;
                for (int size = S; size >= 1; size /= 2) whole += size * size * 4;
                var chain = new byte[whole];
                Array.Copy(bytes, chain, bytes.Length);
                int from = 0;
                for (int size = S; size > 1; size /= 2)
                {
                    int half = size / 2, to = from + size * size * 4;
                    for (int y = 0; y < half; y++)
                        for (int x = 0; x < half; x++)
                            for (int c = 0; c < 4; c++)
                            {
                                int a = from + ((y * 2) * size + x * 2) * 4 + c, b = a + size * 4;
                                chain[to + (y * half + x) * 4 + c] = (byte)((chain[a] + chain[a + 4] + chain[b] + chain[b + 4] + 2) / 4);
                            }
                    from = to;
                }
                // (made whole before it is kept: a texture left half made was handed to the shader on every later walk)
                var made = new Texture2D(S, S, TextureFormat.RGBA32, true, true);
                made.name = "Winter Walk fire noise";
                made.wrapMode = TextureWrapMode.Repeat;
                made.filterMode = FilterMode.Trilinear;
                made.hideFlags = HideFlags.HideAndDontSave;
                try { made.LoadRawTextureData(new Il2CppStructArray<byte>(chain)); }
                catch (Exception)
                {
                    GCHandle pin = GCHandle.Alloc(chain, GCHandleType.Pinned);
                    try { made.LoadRawTextureData(pin.AddrOfPinnedObject(), chain.Length); } finally { pin.Free(); }
                }
                made.Apply(false, true);
                noise = made;
            }
            Shader.SetGlobalTexture("_BwmFireNoise", noise);
        }

        // 'root': a tongue that keeps its foot where it is lit (the ground, a roof, a wall); 'tone' and 'rise' are a puff of
        // smoke's (its colour, 0 soot .. 0.5 wood smoke .. 1 steam; the speed it settles to rising at, 0: by its tone)
        static void Add(byte what, float x, float y, float z, float ux, float uy, float uz, float lifetime, float from, float to, float heatFrom, float heatTo, float a, float longer = 1f,
            bool root = false, float tone = 0.5f, float rise = 0f)
        {
            if (count >= Max) return;
            int k = count++;
            px[k] = x; py[k] = y; pz[k] = z; vx[k] = ux; vy[k] = uy; vz[k] = uz;
            age[k] = 0f; life[k] = lifetime; s0[k] = from; s1[k] = to; h0[k] = heatFrom; h1[k] = heatTo; alpha[k] = a; kind[k] = what;
            el[k] = longer; sd[k] = R();
            rooted[k] = false; tn[k] = tone; rs[k] = rise;
            if (root && !NoRoots)
            {
                // its foot: the lower end of the quad as it is born (it stands along the way it moves, and 2.2 m/s up)
                float ax = ux, ay = uy + 2.2f, az = uz, speed = (float)Math.Sqrt(ax * ax + ay * ay + az * az), half = from * longer * 0.5f;
                if (speed > 1e-3f) { rx[k] = x - ax / speed * half; ry[k] = y - ay / speed * half; rz[k] = z - az / speed * half; rooted[k] = true; }
            }
            Made++;
        }
        // A spark. One in six is a long ember: it rides the fire's heat up while it is hot, then drifts downwind for seconds,
        // cooling to red (the sim, below); 'cools' is the heat an ordinary one ends at (Mothra's scales stay gold)
        static void Spark(float x, float y, float z, float ux, float uy, float uz, float lifetime, float from, float to = 0.04f, float cools = 0.12f)
        {
            bool lasts = ++sparks % 6 == 0;
            Add(Ember, x, y, z, ux, uy, uz, lasts ? R(5f, 9f) : lifetime, from, to, 1f, lasts ? 0.05f : cools, 1f, 1f, false, lasts ? 1f : 0f);
        }

        // far fires throw fewer flames
        static void Detail(float x, float z)
        {
            float dx = x - cx, dz = z - cz, d2 = dx * dx + dz * dz;
            lod = d2 > 420f * 420f ? 0.35f : d2 > 240f * 240f ? 0.6f : 1f;
        }
        // White steam where fire meets snow (2026-12-21): billows thrown out low along the ground from round a point, that
        // rise slowly and hang. Whoever calls decides that snow lay there (and that no earlier fire had burnt it bare): by the
        // time anything burns, the snowpack says "none" of the very place. It makes no sound of its own.
        internal static void Steam(float x, float y, float z, float radius, float rate, float dt, float thin = 1f)
        {
            if (Off || rate <= 0f || SteamAmount <= 0f || !Near(x, z, 260f)) return;
            Detail(x, z);
            int n = N(rate * SteamAmount * room, dt);
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, 6.2832f), r = radius * R(0.55f, 1.15f), c = (float)Math.Cos(a), s = (float)Math.Sin(a), fling = R(1.5f, 5f) * Math.Min(1f, radius / 4f);
                Add(Smoke, x + c * r, y + R(0.2f, 1.2f), z + s * r, c * fling, R(1.0f, 2.6f), s * fling,
                    R(1.6f, 3.2f), radius * R(0.3f, 0.5f), radius * R(0.9f, 1.5f), 0.1f, 0f, R(0.4f, 0.62f) * thin, 1f, false, 1f, 2.2f);
            }
            lod = 1f;
        }

        // A chimney's smoke (FireDriver: the packs' "Chimney Smoke ..." marks): a thin grey wisp that leaves slowly and leans
        // with the wind. No sound, no light
        internal static void Chimney(float x, float y, float z, float rate, float dt)
        {
            if (Off || !haveCamera) return;
            int n = N(rate, dt);
            for (int i = 0; i < n; i++)
                Add(Smoke, x + R(-0.06f, 0.06f), y + R(0f, 0.15f), z + R(-0.06f, 0.06f), R(-0.15f, 0.15f), R(0.9f, 1.5f), R(-0.15f, 0.15f),
                    R(6f, 10f), 0.35f, R(2.2f, 3.4f), 0f, 0f, R(0.16f, 0.26f), 1f, false, 0.6f, R(0.8f, 1.2f));
        }

        // The breath: a tight, hot core inside a ragged sheath, licks peeling off along it, sparks thrown ahead. 'key': whose
        // mouth (its light moves with it: FireLights)
        internal static Vector3 JetFrom, JetTo; internal static int JetFrame = -1000;      // (screen-passes) read-only: the breath's jet as it was last drawn, and in which frame (HeatHaze.cs, FireGlow.cs)
        internal static void Breath(Vector3 mouth, Vector3 target, float dt, int key = 0)
        {
            if (Off || !Near(mouth.x, mouth.z, SeeFar)) return;
            FireSound.Jet(mouth, target);
            JetFrom = mouth; JetTo = target; JetFrame = Time.frameCount;      // (screen-passes)
            FireLights.Add(mouth.x, mouth.y, mouth.z, 3f, 7f, 55f, key);
            float dx = target.x - mouth.x, dy = target.y - mouth.y, dz = target.z - mouth.z;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (dist < 1f) return;
            dx /= dist; dy /= dist; dz /= dist;
            Detail(mouth.x, mouth.z);
            int n = N(210f, dt);
            for (int i = 0; i < n; i++)
            {
                float speed = R(54f, 70f), spread = 0.026f;
                float ux = dx + R(-spread, spread), uy = dy + R(-spread, spread), uz = dz + R(-spread, spread);
                float back = R() * dt * speed;      // (spread along this frame's length of jet)
                Add(Jet, mouth.x + ux * back, mouth.y + uy * back, mouth.z + uz * back, ux * speed, uy * speed, uz * speed,
                    dist / speed * R(1.0f, 1.16f), R(1.2f, 1.8f), 3f + dist * R(0.045f, 0.065f), 1f, R(0.66f, 0.8f), 0.92f, R(2.6f, 3.3f));
            }
            n = N(150f, dt);
            for (int i = 0; i < n; i++)
            {
                float speed = R(40f, 58f), spread = 0.07f;
                float ux = dx + R(-spread, spread), uy = dy + R(-spread, spread), uz = dz + R(-spread, spread);
                float back = R() * dt * speed;
                Add(Jet, mouth.x + ux * back + R(-0.5f, 0.5f), mouth.y + uy * back + R(-0.5f, 0.5f), mouth.z + uz * back + R(-0.5f, 0.5f), ux * speed, uy * speed, uz * speed,
                    dist / speed * R(0.85f, 1.12f), R(1.6f, 2.4f), 4f + dist * R(0.08f, 0.12f), R(0.82f, 0.95f), R(0.3f, 0.45f), 0.82f, R(2.0f, 2.6f));
            }
            // licks that peel off the jet and curl up and away
            n = N(60f, dt);
            for (int i = 0; i < n; i++)
            {
                float along = R(0.12f, 0.92f), reach = along * dist, wide = 0.8f + reach * 0.045f, speed = R(12f, 24f);
                float w = wide * R(0.7f, 1.2f);
                Add(Flame, mouth.x + dx * reach + R(-wide, wide), mouth.y + dy * reach + R(-0.3f, 1f) * wide, mouth.z + dz * reach + R(-wide, wide),
                    dx * speed + R(-3.5f, 3.5f), dy * speed + R(2f, 6.5f), dz * speed + R(-3.5f, 3.5f), R(0.4f, 0.75f), w, w * 0.6f, R(0.7f, 0.9f), R(0.15f, 0.25f), 0.85f, R(2.2f, 3f));
            }
            n = N(44f, dt);
            for (int i = 0; i < n; i++)
            {
                float reach = R(0.05f, 0.8f) * dist, speed = R(22f, 44f);
                Spark(mouth.x + dx * reach + R(-1f, 1f), mouth.y + dy * reach + R(-1f, 1f), mouth.z + dz * reach + R(-1f, 1f),
                    dx * speed + R(-7f, 7f), dy * speed + R(-3f, 8f), dz * speed + R(-7f, 7f), R(0.7f, 1.6f), R(0.08f, 0.17f));
            }
            // (a thin haze over the jet: big soft billows, not many; small ones were dark spots beside it)
            n = N(12f, dt);
            for (int i = 0; i < n; i++)
            {
                float along = R(0.3f, 1f) * dist;
                Add(Smoke, mouth.x + dx * along + R(-2f, 2f), mouth.y + dy * along + R(2.5f, 6f), mouth.z + dz * along + R(-2f, 2f), dx * 6f, R(2f, 5f), dz * 6f, R(3f, 5f), R(4.5f, 6.5f), R(11f, 16f), 0.3f, 0f, R(0.22f, 0.34f), 1f, false, 0.3f);
            }
            lod = 1f;
        }

        // The mouth while it draws breath: flames licking round the jaws (also Mothra alight, a missile in flight). 'key':
        // whose (its light moves with it: FireLights)
        internal static void Kindle(Vector3 mouth, float dt, float strength, int key = 0)
        {
            if (Off || !Near(mouth.x, mouth.z, SeeFar)) return;
            FireSound.Charge(mouth, strength);
            FireLights.Add(mouth.x, mouth.y, mouth.z, 1.5f, 5f * strength, 45f, key);
            Detail(mouth.x, mouth.z);
            int n = N(55f * strength, dt);
            for (int i = 0; i < n; i++)
            {
                float w = R(0.7f, 1.5f);
                Add(Flame, mouth.x + R(-1.2f, 1.2f), mouth.y + R(-0.8f, 0.8f), mouth.z + R(-1.2f, 1.2f), R(-1.5f, 1.5f), R(1f, 4f), R(-1.5f, 1.5f), R(0.3f, 0.55f), w, w * 0.5f, 1f, 0.4f, 0.85f, R(1.8f, 2.6f));
            }
            n = N(18f * strength, dt);
            for (int i = 0; i < n; i++)
                Spark(mouth.x + R(-1f, 1f), mouth.y + R(-0.6f, 0.6f), mouth.z + R(-1f, 1f), R(-5f, 5f), R(-1f, 7f), R(-5f, 5f), R(0.5f, 1.2f), R(0.07f, 0.14f));
            lod = 1f;
        }

        // Mothra's scales (DinoDriver.Moth.cs): glittering golden motes streaming from her wings to where she aims, and a swirl
        // of them there; strength 0..1 (a little while she gathers them, all of it while she throws them)
        internal static void Scales(Vector3 from, Vector3 to, float spread, float dt, float strength)
        {
            if (Off || (!Near(from.x, from.z, SeeFar) && !Near(to.x, to.z, SeeFar))) return;
            Detail(to.x, to.z);
            float dx = to.x - from.x, dy = to.y - from.y, dz = to.z - from.z, len = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (len < 1f) return;
            float ux = dx / len, uy = dy / len, uz = dz / len, speed = 38f;
            int n = N(150f * strength, dt);
            for (int i = 0; i < n; i++)
            {
                float v = speed * R(0.8f, 1.2f);
                Add(Ember, from.x + R(-spread, spread), from.y + R(-spread, spread) * 0.5f, from.z + R(-spread, spread), ux * v + R(-3f, 3f), uy * v + R(-2f, 2f), uz * v + R(-3f, 3f),
                    len / v * R(0.9f, 1.15f), R(0.14f, 0.32f), 0.06f, 1f, 0.86f, 1f, 1f, false, 0f);
            }
            n = N(70f * strength, dt);
            for (int i = 0; i < n; i++)
                Add(Ember, to.x + R(-6f, 6f), to.y + R(-2f, 4f), to.z + R(-6f, 6f), R(-6f, 6f), R(-1f, 5f), R(-6f, 6f), R(0.8f, 1.7f), R(0.12f, 0.26f), 0.05f, 1f, 0.8f, 1f, 1f, false, 0f);
            lod = 1f;
        }

        // A bonfire: tongues standing on the ground that lean in to its middle, tallest there; tongues that break away
        // above them; sparks carried up; smoke over it. Strength 1 at its fiercest; shine: it throws its own light (not the
        // fire under the breath's strike, which has the strike's); fresh (0..1): it stands on snow it is still boiling off.
        internal static void Bonfire(float x, float y, float z, float radius, float strength, float dt, bool shine, float fresh = 0f)
        {
            if (Off || strength <= 0.01f || !Near(x, z, SeeFar)) return;
            FireSound.Burning(x, y + radius * 0.5f, z, strength, radius / 3f, false, false);
            Detail(x, z);
            fires++;
            float big = 0.55f + 0.45f * strength;
            int n = N(72f * strength * (0.5f + radius * 0.16f) * room, dt);
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, 6.2832f), u = R(), r = radius * u;      // (even in the radius, not the area: thickest in the middle)
                float ox = (float)Math.Cos(a) * r, oz = (float)Math.Sin(a) * r;
                float w = radius * R(0.42f, 0.72f) * (1.25f - 0.65f * u) * big, longer = R(2.0f, 2.8f), lean = R(0.25f, 0.6f);
                Add(Flame, x + ox, y + w * longer * Foot, z + oz, -ox * lean + R(-0.6f, 0.6f), R(2.2f, 4.4f) * (0.7f + 0.18f * radius), -oz * lean + R(-0.6f, 0.6f),
                    R(0.55f, 0.95f), w, w * R(0.55f, 0.8f), R(0.9f, 1f), R(0.25f, 0.4f), 0.9f, longer, true);
            }
            // its heart: broad, hot tongues in the middle that hold together
            n = N(22f * strength * (0.5f + radius * 0.16f) * room, dt);
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, 6.2832f), r = radius * 0.35f * R();
                float w = radius * R(0.7f, 1.0f) * big, longer = R(1.7f, 2.2f);
                Add(Flame, x + (float)Math.Cos(a) * r, y + w * longer * Foot, z + (float)Math.Sin(a) * r, R(-0.4f, 0.4f), R(2f, 3.5f) * (0.7f + 0.18f * radius), R(-0.4f, 0.4f),
                    R(0.5f, 0.8f), w, w * R(0.7f, 0.9f), 1f, R(0.5f, 0.62f), 0.92f, longer, true);
            }
            // the tips that tear off above them (these fly free)
            n = N(24f * strength * (0.5f + radius * 0.16f) * room, dt);
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, 6.2832f), r = radius * 0.42f * R();
                float w = radius * R(0.3f, 0.5f) * big, longer = R(2.2f, 3f);
                Add(Flame, x + (float)Math.Cos(a) * r, y + radius * R(1.2f, 2.4f) * big, z + (float)Math.Sin(a) * r, R(-0.9f, 0.9f), R(3f, 5.5f), R(-0.9f, 0.9f),
                    R(0.4f, 0.7f), w, w * 0.6f, R(0.7f, 0.9f), R(0.1f, 0.18f), 0.85f, longer);
            }
            n = N(30f * strength * room, dt);
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, 6.2832f), r = radius * 0.7f * R();
                Spark(x + (float)Math.Cos(a) * r, y + R(0.5f, 2.2f * radius), z + (float)Math.Sin(a) * r, R(-2.4f, 2.4f), R(5f, 13f), R(-2.4f, 2.4f), R(1.4f, 3.2f), R(0.07f, 0.16f));
            }
            n = N(11f * (0.35f + 0.65f * strength) * room, dt);      // (enough, and big enough, to be one plume: fewer and smaller, it was a string of puffs)
            for (int i = 0; i < n; i++)
            {
                // (from over the flames' tips, which stand about twice as tall since the tongues are rooted)
                float a = R(0f, 6.2832f), r = radius * 0.5f * R();
                Add(Smoke, x + (float)Math.Cos(a) * r, y + radius * R(3.2f, 4.6f) * big, z + (float)Math.Sin(a) * r, R(-0.8f, 0.8f), R(4f, 6.5f), R(-0.8f, 0.8f), R(4f, 7f), radius * R(1.1f, 1.6f), radius * R(3.4f, 5f), 0.4f * strength, 0f, R(0.4f, 0.6f), 1f, false, 0.5f);
            }
            if (fresh > 0.01f) Steam(x, y, z, radius * 1.2f, 5f * fresh, dt);
            if (shine) FireLights.Add(x, y + radius * 1.2f, z, radius, (2.2f + radius * 0.6f) * strength, 18f + radius * 5f);
            lod = 1f;
        }

        // Where the breath strikes the ground: a bonfire under it, and fire thrown out along the ground all round; and white
        // steam flung out low where it lands on snow (not twice on the same ground) or in the sea. Not from a burst in the
        // air (a missile's, the breath at Mothra)
        internal static void Ground(Vector3 at, float radius, float dt)
        {
            if (Off || !Near(at.x, at.z, SeeFar)) return;
            FireSound.Hit(at);
            Bonfire(at.x, at.y, at.z, radius * 0.62f, 1f, dt, false);
            FireLights.Add(at.x, at.y + 4f, at.z, 5f, 9f * radius / 7f, 60f);
            float land = SnowClimate.ElevAt(at.x, at.z);      // (-1: the sea)
            bool low = land < 0f ? at.y < 6f : at.y - land < 8f;
            if (low && (land < 0f || (SnowClimate.PackAt(at.x, at.z) >= 4f && SnowClimate.ScorchAt(at.x, at.z) < 0.5f)))
                Steam(at.x, at.y, at.z, radius, 9.5f, dt);      // (a third of what read as a white ball: it must not hide the flames, which is where this fire began)
            Detail(at.x, at.z);
            int n = N(46f, dt);
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, 6.2832f), r = radius * R(0.2f, 0.75f), fling = R(4f, 11f), w = R(1.4f, 2.8f), longer = R(1.8f, 2.4f);
                Add(Flame, at.x + (float)Math.Cos(a) * r, at.y + w * longer * Foot, at.z + (float)Math.Sin(a) * r, (float)Math.Cos(a) * fling, R(0.5f, 3f), (float)Math.Sin(a) * fling,
                    R(0.45f, 0.85f), w, w * 0.7f, R(0.85f, 1f), R(0.2f, 0.3f), 0.88f, longer, true);
            }
            n = N(36f, dt);
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, 6.2832f), r = radius * R(), fling = R(3f, 12f);
                Spark(at.x + (float)Math.Cos(a) * r, at.y + R(0.3f, 2f), at.z + (float)Math.Sin(a) * r, (float)Math.Cos(a) * fling, R(5f, 16f), (float)Math.Sin(a) * fling, R(1.2f, 2.8f), R(0.08f, 0.2f), 0.05f);
            }
            lod = 1f;
        }

        // A tree alight (strength 1 at its fiercest, falling as it burns out): tongues standing up from the boughs all over
        // the crown, the tallest over its top
        static void Tree(float x, float y, float z, float height, float radius, float dt, float strength)
        {
            float big = 0.55f + 0.45f * strength;
            int n = N((9f + height * 1.8f) * strength * room, dt);
            for (int i = 0; i < n; i++)
            {
                // (a crown is widest low down; the flames stand at its outside, where the boughs do not hide them)
                float up = R(0.08f, 0.95f), a = R(0f, 6.2832f), r = radius * (1.15f - up) * R(0.65f, 1.15f);
                float w = (0.8f + height * 0.11f) * R(0.7f, 1.3f) * big, longer = R(2.0f, 2.8f);
                Add(Flame, x + (float)Math.Cos(a) * r, y + height * up + w * longer * 0.3f, z + (float)Math.Sin(a) * r, R(-0.7f, 0.7f), R(1.5f, 4f), R(-0.7f, 0.7f),
                    R(0.5f, 0.95f), w, w * 0.6f, R(0.82f, 1f), R(0.2f, 0.35f), 0.88f, longer);
            }
            n = N((2f + height * 0.3f) * strength * room, dt);
            for (int i = 0; i < n; i++)
            {
                float w = (0.8f + height * 0.1f) * R(0.8f, 1.2f) * big, longer = R(2.6f, 3.4f);
                Add(Flame, x + R(-0.4f, 0.4f) * radius, y + height * R(0.7f, 1f) + w * longer * 0.3f, z + R(-0.4f, 0.4f) * radius, R(-0.8f, 0.8f), R(3f, 6.5f), R(-0.8f, 0.8f),
                    R(0.45f, 0.8f), w, w * 0.55f, R(0.75f, 0.95f), R(0.1f, 0.18f), 0.85f, longer);
            }
            n = N((1.2f + height * 0.13f) * (0.4f + strength) * room, dt);
            for (int i = 0; i < n; i++)
                Add(Smoke, x + R(-1f, 1f) * radius * 0.5f, y + height * R(0.9f, 1.4f), z + R(-1f, 1f) * radius * 0.5f, R(-0.6f, 0.6f), R(2.5f, 5f), R(-0.6f, 0.6f), R(3f, 6f), 1.8f + height * 0.22f, 4.5f + height * 0.65f, 0.35f * strength, 0f, R(0.3f, 0.5f), 1f, false, 0.5f);
            n = N((2.5f + height * 0.25f) * strength * room, dt);
            for (int i = 0; i < n; i++)
                Spark(x + R(-1f, 1f) * radius, y + height * R(0.3f, 1f), z + R(-1f, 1f) * radius, R(-3f, 3f), R(2f, 9f), R(-3f, 3f), R(1.5f, 3f), R(0.06f, 0.14f));
        }

        // A building alight (BuildingFire.cs; strength 1 at its fiercest, falling as it burns out; 'smoke' alone once it is
        // out), the whole of it ablaze (the user, 2026-12-12: "The entirety of the cabins should be set ablaze, not just a few
        // spots"; the first version threw 17 tongues a second from a cabin's roof, a few candles on its ridge): the roof
        // covered in flame, higher towards its middle as a ridge is, tall tongues standing over the ridge, every wall burning
        // from its foot to the eaves, fire pouring out of its doors and windows, sparks, and a thick plume. The box is the
        // building's, in the world; the eaves are taken half way up it.
        internal static void Building(float x0, float z0, float x1, float z1, float bottom, float top, float strength, float smoke, float dt)
        {
            float mx = (x0 + x1) * 0.5f, mz = (z0 + z1) * 0.5f;
            if (Off || !Near(mx, mz, SeeFar)) return;
            Detail(mx, mz);
            fires++;
            float wx = x1 - x0, wz = z1 - z0, h = Math.Max(1f, top - bottom), area = wx * wz, size = (float)Math.Sqrt(area), around = 2f * (wx + wz);
            float eave = bottom + h * 0.5f, big = 0.6f + 0.4f * strength, fl = Math.Min(size, 24f);
            if (strength > 0.01f)
            {
                // the roof, all of it
                int n = N((60f + area * 0.8f) * strength * BuildingFierce * room, dt);
                for (int i = 0; i < n; i++)
                {
                    float u = R(), v = R();
                    float middle = Math.Min(Math.Min(u, 1f - u), Math.Min(v, 1f - v)) * 2f;      // 0 at the eaves, 1 in the middle
                    float w = (1.2f + fl * 0.07f) * R(0.7f, 1.3f) * big, longer = R(2.0f, 2.8f);
                    Add(Flame, x0 + wx * u, eave + (top - eave) * (0.15f + 0.85f * middle) + w * longer * 0.25f, z0 + wz * v, R(-0.7f, 0.7f), R(1.8f, 4.4f), R(-0.7f, 0.7f),
                        R(0.55f, 1f), w, w * 0.6f, R(0.82f, 1f), R(0.2f, 0.35f), 0.9f, longer, true);
                }
                // tall tongues over the ridge
                n = N((8f + size * 0.8f) * strength * BuildingFierce, dt);
                for (int i = 0; i < n; i++)
                {
                    float w = (1.6f + fl * 0.1f) * R(0.8f, 1.2f) * big, longer = R(2.6f, 3.4f);
                    Add(Flame, x0 + wx * R(0.2f, 0.8f), top + w * longer * 0.15f, z0 + wz * R(0.2f, 0.8f), R(-0.8f, 0.8f), R(3.5f, 7f), R(-0.8f, 0.8f),
                        R(0.5f, 0.9f), w, w * 0.55f, R(0.75f, 0.95f), R(0.1f, 0.18f), 0.86f, longer);
                }
                // every wall, from its foot to the eaves: flames climbing it
                n = N(around * 2.2f * strength * BuildingFierce * room, dt);
                for (int i = 0; i < n; i++)
                {
                    int side = (int)(R() * 4f) & 3; float t = R();
                    float x = side == 0 ? x0 : side == 1 ? x1 : x0 + wx * t, z = side == 2 ? z0 : side == 3 ? z1 : z0 + wz * t;
                    float ox = side == 0 ? -1f : side == 1 ? 1f : 0f, oz = side == 2 ? -1f : side == 3 ? 1f : 0f;
                    float w = (1.0f + fl * 0.04f) * R(0.7f, 1.3f) * big, longer = R(2.0f, 2.8f);
                    Add(Flame, x + ox * 0.3f, bottom + (eave - bottom) * R(0.05f, 1f) + w * longer * 0.2f, z + oz * 0.3f, ox * R(0.2f, 1f) + R(-0.4f, 0.4f), R(2f, 4.5f), oz * R(0.2f, 1f) + R(-0.4f, 0.4f),
                        R(0.45f, 0.85f), w, w * 0.6f, R(0.85f, 1f), R(0.25f, 0.4f), 0.9f, longer, true);
                }
                // out of its doors and windows: big tongues leaning out
                n = N(around * 0.5f * strength * BuildingFierce, dt);
                for (int i = 0; i < n; i++)
                {
                    int side = (int)(R() * 4f) & 3; float t = R(0.15f, 0.85f);
                    float x = side == 0 ? x0 : side == 1 ? x1 : x0 + wx * t, z = side == 2 ? z0 : side == 3 ? z1 : z0 + wz * t;
                    float ox = side == 0 ? -1f : side == 1 ? 1f : 0f, oz = side == 2 ? -1f : side == 3 ? 1f : 0f;
                    float w = (1.3f + fl * 0.05f) * R(0.8f, 1.2f) * big, longer = R(2.2f, 3f);
                    Add(Flame, x + ox * 0.4f, bottom + (eave - bottom) * R(0.3f, 0.7f), z + oz * 0.4f, ox * R(1.5f, 3f) + R(-0.5f, 0.5f), R(1.5f, 3.5f), oz * R(1.5f, 3f) + R(-0.5f, 0.5f),
                        R(0.5f, 0.9f), w, w * 0.6f, R(0.9f, 1f), R(0.3f, 0.45f), 0.9f, longer);
                }
                n = N((20f + size * 2f) * strength * room, dt);
                for (int i = 0; i < n; i++)
                    Spark(x0 + wx * R(), bottom + h * R(0.4f, 1.1f), z0 + wz * R(), R(-3f, 3f), R(3f, 12f), R(-3f, 3f), R(1.5f, 3.2f), R(0.06f, 0.15f));
                FireLights.Add(mx, bottom + h * 0.7f, mz, size * 0.5f, Math.Max(3.2f + size * 0.1f, 0.7f * (size * 0.5f) * (size * 0.5f)) * strength, 45f + size * 1.4f);      // (a whole house ablaze is as bright at its walls as a bonfire at its edge: its power goes by its size squared. At 4 it lit the snow a few metres round and left the rest black, while the game's own rocks beside it blazed in the real light)
            }
            int s = N((4f + size * 0.5f) * Math.Min(1f, smoke) * room, dt);
            for (int i = 0; i < s; i++)
                Add(Smoke, x0 + wx * R(0.15f, 0.85f), top + R(0.5f, 2.5f), z0 + wz * R(0.15f, 0.85f), R(-0.7f, 0.7f), R(3f, 6f), R(-0.7f, 0.7f),
                    R(4f, 7f), 1.8f + size * 0.14f, 4.5f + size * 0.4f, 0.35f * strength, 0f, R(0.35f, 0.55f) * Math.Min(1f, smoke + 0.2f), 1f, false, 0.15f);      // (a house burns sooty)
            lod = 1f;
        }

        // one layer's particles: 0 smoke, 1 flames, 2 sparks. Smoke and flames cover what is behind them, so they are drawn
        // far to near (a counting sort on the distance along the camera's way, in steps of a hundred-and-fortieth of it:
        // 0.1 m at 16 m). Drawn in the order they lay in the arrays, a puff nearer than a flame could be painted under it,
        // and a particle changed its place in the order whenever another died: a flicker that was not the fire's
        static void Draw(int layer, Material with, ref int batch)
        {
            int listed = 0;
            for (int k = 0; k < count; k++)
            {
                byte what = kind[k];
                if ((what == Smoke ? 0 : what == Ember ? 2 : 1) == layer) order[listed++] = k;
            }
            if (listed == 0) return;
            int[] list = order;
            if (layer < 2 && !NoSort && listed > 1)
            {
                Array.Clear(bucket, 0, Buckets + 1);
                for (int i = 0; i < listed; i++)
                {
                    int k = order[i];
                    float d = (px[k] - cx) * fwdX + (py[k] - cy) * fwdY + (pz[k] - cz) * fwdZ;
                    int key = d <= 1f ? Buckets - 1 : Buckets - 1 - (int)(Math.Log(d) * 139.9);      // (1023 at a metre .. 0 at 1500 m)
                    if (key < 0) key = 0;
                    keyOf[k] = (short)key; bucket[key + 1]++;
                }
                for (int b = 0; b < Buckets; b++) bucket[b + 1] += bucket[b];
                for (int i = 0; i < listed; i++) { int k = order[i]; sorted[bucket[keyOf[k]]++] = k; }
                list = sorted;
            }
            int n = 0;
            Il2CppStructArray<Matrix4x4> array = batches[batch];
            for (int i = 0; i < listed; i++)
            {
                int k = list[i];
                byte what = kind[k];
                float t = age[k] / life[k];
                // (a puff widens fast at first, then slowly)
                float grown = what == Smoke ? 1f - (1f - t) * (1f - t) : t;
                float width = s0[k] + (s1[k] - s0[k]) * grown, heat = h0[k] + (h1[k] - h0[k]) * t;
                heat = heat < 0f ? 0f : heat > 1f ? 1f : heat;
                float a, ax = 0f, ay = width, az = 0f, mx = px[k], my = py[k], mz = pz[k];
                if (what == Smoke) a = alpha[k] * Math.Min(1f, age[k] / 0.3f) * (1f - t) * (float)Math.Sqrt(1f - t);
                else if (what == Ember)
                {
                    a = alpha[k] * (1f - t * t);
                    ax = vx[k] * 0.045f; ay = vy[k] * 0.045f; az = vz[k] * 0.045f;
                    if (ax * ax + ay * ay + az * az < width * width) { ax = 0f; ay = width; az = 0f; }
                }
                else
                {
                    // a tongue stands along the way it moves (a slow flame: upright); the shader breaks it up as it ages
                    a = alpha[k] * Math.Min(1f, age[k] / 0.06f) * Math.Min(1f, (1f - t) / 0.12f);
                    float ux = vx[k], uy = vy[k] + (what == Flame ? 2.2f : 0f), uz = vz[k];
                    float speed = (float)Math.Sqrt(ux * ux + uy * uy + uz * uz), length = width * el[k];
                    if (speed > 1e-3f) { ax = ux / speed * length; ay = uy / speed * length; az = uz / speed * length; } else ay = length;
                    if (rooted[k])
                    {
                        // its foot stays where it was lit; the tongue is drawn from it to where its head has got to, so it
                        // stretches as it rises. At 1.9 times its length it tears off: the foot follows
                        float hx = mx + ax * 0.5f, hy = my + ay * 0.5f, hz = mz + az * 0.5f;
                        float bx = hx - rx[k], by = hy - ry[k], bz = hz - rz[k], reach = (float)Math.Sqrt(bx * bx + by * by + bz * bz), most = length * 1.9f;
                        if (reach > most && reach > 1e-4f)
                        {
                            float keep = most / reach;
                            rx[k] = hx - bx * keep; ry[k] = hy - by * keep; rz[k] = hz - bz * keep;
                            bx *= keep; by *= keep; bz *= keep;
                        }
                        if (reach > 1e-4f) { ax = bx; ay = by; az = bz; mx = (hx + rx[k]) * 0.5f; my = (hy + ry[k]) * 0.5f; mz = (hz + rz[k]) * 0.5f; }
                    }
                }
                var mtx = new Matrix4x4();
                mtx.m00 = width; mtx.m10 = heat; mtx.m20 = sd[k];
                mtx.m01 = ax; mtx.m11 = ay; mtx.m21 = az;
                // (the shader breaks a flame up by its age: a jet holds together until it lands, or the breath stopped half way.
                // A puff of smoke carries its tone in the kind's fraction: 2.0 soot .. 2.4 steam)
                mtx.m02 = what == Jet ? t * t * t : t; mtx.m12 = what == Smoke ? 2f + 0.4f * (tn[k] < 0f ? 0f : tn[k] > 1f ? 1f : tn[k]) : what; mtx.m22 = Math.Max(a, 0.0001f);
                mtx.m03 = mx; mtx.m13 = my; mtx.m23 = mz; mtx.m33 = 1f;
                array[n++] = mtx;
                if (n < Batch) continue;
                Graphics.DrawMeshInstanced(mesh, 0, with, array, n, null, ShadowCastingMode.Off, false, 0, null, LightProbeUsage.Off, null);
                array = batches[++batch]; n = 0;
            }
            if (n == 0) return;
            Graphics.DrawMeshInstanced(mesh, 0, with, array, n, null, ShadowCastingMode.Off, false, 0, null, LightProbeUsage.Off, null);
            batch++;
        }

        // Once a frame, last in it (FireDriver.Late, whether or not the monster is about): the trees and buildings alight
        // throw their flames, every particle flies, and all are drawn
        internal static void Tick(Camera cam, double now, float dt)
        {
            haveCamera = cam != null;
            if (cam != null)
            {
                Vector3 c = cam.transform.position; cx = c.x; cy = c.y; cz = c.z;
                Vector3 f = cam.transform.forward; fwdX = f.x; fwdY = f.y; fwdZ = f.z;
            }
            int quality = Plugin.EffectsQuality != null ? Plugin.EffectsQuality.Value : 2;
            much = quality <= 1 ? 0.55f : quality >= 3 ? 1.4f : 1f;      // (never none: where the fire is matters to who stands there)
            if (Off || !haveCamera) { count = 0; fires = 0; State = Off ? "off" : "no camera"; FireSound.Tick(cx, cy, cz); return; }
            // (near the cap the fires that linger thin out, so the breath and whatever is new are whole)
            float full = count / (float)Max, crowd = full <= 0.6f ? 0f : full >= 0.92f ? 1f : (full - 0.6f) / 0.32f;
            room = 1f - crowd * crowd * (3f - 2f * crowd);

            if (TestBonfire)
            {
                if (!testPlaced)
                {
                    Vector3 f = cam.transform.forward; float flat = (float)Math.Sqrt(f.x * f.x + f.z * f.z);
                    if (flat < 1e-3f) { f = new Vector3(0f, 0f, 1f); flat = 1f; }
                    testX = cx + f.x / flat * TestAhead; testZ = cz + f.z / flat * TestAhead; testY = cy - TestDrop; testPlaced = true;
                    testSince = 0f; testSnow = SnowClimate.PackAt(testX, testZ) >= 4f && SnowClimate.ScorchAt(testX, testZ) < 0.5f;
                }
                testSince += dt;
                Bonfire(testX, testY, testZ, TestRadius, TestStrength, dt, true, testSnow ? Math.Max(0f, 1f - testSince / 8f) : 0f);
            }
            else testPlaced = false;

            // the trees alight near the camera
            int alight = 0;
            var burns = Dresser.Burns;
            for (int i = 0; i < burns.Count; i++)
            {
                Dresser.Burn b = burns[i];
                if (b.flatten || now < b.from) continue;
                float dx = b.x - cx, dz = b.z - cz, d2 = dx * dx + dz * dz;
                if (d2 > 320f * 320f) continue;
                if (now > b.flamesTo)
                {
                    // (burnt out: a wisp off the snag for a minute)
                    if (b.changed && b.height >= 3f && now < b.flamesTo + 60.0 && d2 < 150f * 150f) Chimney(b.x, b.y + b.height * 0.6f, b.z, 0.7f, dt);
                    continue;
                }
                float done = (float)((now - b.from) / (b.flamesTo - b.from));
                float strength = done < 0.15f ? done / 0.15f : done > 0.6f ? (1f - done) / 0.4f : 1f;
                strength = Math.Max(0.15f, strength);
                // (its light is every tree's own, and dies down with it: it was the nearest fire's alone, at one strength to the end)
                FireLights.Add(b.x, b.y + b.height * 0.6f, b.z, Math.Max(1.5f, b.height * 0.25f), 3.2f * strength, 22f + b.height * 1.5f);
                if (d2 > 150f * 150f && (i & 1) == 0) continue;      // (far off, every other tree's flames stand for both)
                Tree(b.x, b.y, b.z, now >= b.charAt ? b.height * 0.75f : b.height, b.radius, dt, strength);
                // (the snow in its crown flashes off as it catches)
                if (done < 0.12f && b.height >= 3f && SnowClimate.PackAt(b.x, b.z) >= 4f) Steam(b.x, b.y + b.height * 0.5f, b.z, Math.Max(1.2f, b.radius * 2f), 5f, dt);
                FireSound.Burning(b.x, b.y + b.height * 0.5f, b.z, strength, b.height / 10f, true, done < 0.12f);
                alight++;
            }
            BuildingFire.Tick(now, dt);
            FireSound.Tick(cx, cy, cz);

            // the air: the wind the snow falls on (smoke had its own, and only in a blizzard)
            float windX = SnowFall.WindNow.x, windZ = SnowFall.WindNow.z;
            // (a spark's jitter, the same at any frame rate: drawn once a frame as so much a second, it wandered twice as far at 30 fps as at 144)
            float kick = 7f * (float)Math.Sqrt(dt * 0.0167f);
            for (int k = count - 1; k >= 0; k--)
            {
                age[k] += dt;
                if (age[k] >= life[k])
                {
                    int last = --count;
                    px[k] = px[last]; py[k] = py[last]; pz[k] = pz[last]; vx[k] = vx[last]; vy[k] = vy[last]; vz[k] = vz[last];
                    age[k] = age[last]; life[k] = life[last]; s0[k] = s0[last]; s1[k] = s1[last]; h0[k] = h0[last]; h1[k] = h1[last]; alpha[k] = alpha[last]; kind[k] = kind[last];
                    el[k] = el[last]; sd[k] = sd[last];
                    rx[k] = rx[last]; ry[k] = ry[last]; rz[k] = rz[last]; rooted[k] = rooted[last]; tn[k] = tn[last]; rs[k] = rs[last];
                    continue;
                }
                switch (kind[k])
                {
                    case Jet: { float keep = (float)Math.Exp(-0.25f * dt); vx[k] *= keep; vy[k] = vy[k] * keep + 1.5f * dt; vz[k] *= keep; break; }
                    case Flame: { float keep = (float)Math.Exp(-1.2f * dt); vx[k] *= keep; vz[k] *= keep; vy[k] += 3.5f * dt; break; }
                    case Smoke:
                    {
                        // it takes up the wind, and settles to its own rise: steam hangs low, a chimney's wisp leaves slowly
                        float keep = (float)Math.Exp(-0.7f * dt);
                        bool steam = tn[k] > 0.75f;
                        float rise = rs[k] > 0f ? rs[k] : steam ? 2.2f : 4.5f;
                        vx[k] = (vx[k] - windX) * keep + windX; vz[k] = (vz[k] - windZ) * keep + windZ;
                        vy[k] += (rise - vy[k]) * Math.Min(1f, dt * (steam ? 1.5f : 1f));
                        break;
                    }
                    default:
                    {
                        float keep = (float)Math.Exp(-0.6f * dt);
                        if (tn[k] > 0.5f)
                        {
                            // a long ember: lifted while it is hot, then sinking slowly, carried by the wind
                            bool hot = age[k] < life[k] * 0.45f;
                            vx[k] = (vx[k] - windX) * keep + windX + R(-kick, kick) * 0.5f; vz[k] = (vz[k] - windZ) * keep + windZ + R(-kick, kick) * 0.5f;
                            vy[k] = vy[k] * keep + (hot ? 1.5f : -1f) * dt;
                        }
                        else { vx[k] = vx[k] * keep + R(-kick, kick); vz[k] = vz[k] * keep + R(-kick, kick); vy[k] = vy[k] * keep - 3f * dt; }
                        break;
                    }
                }
                px[k] += vx[k] * dt; py[k] += vy[k] * dt; pz[k] += vz[k] * dt;
            }
            if (count > 0 && mesh != null && material != null)
            {
                Shader.SetGlobalVector("_BwmFireTune", new Vector4(Bright * (1f + NightBoost * WeatherDriver.Night), Heat, BreakUp, Cover));
                Shader.SetGlobalVector("_BwmFireTune2", new Vector4(Soft > 0f ? Soft : -1f, Air > 0f ? Air : -1f, Glare, 0f));
                if (batches == null) { batches = new Il2CppStructArray<Matrix4x4>[(Max + Batch - 1) / Batch + 4]; for (int b = 0; b < batches.Length; b++) batches[b] = new Il2CppStructArray<Matrix4x4>(Batch); }
                int batch = 0;
                Draw(0, smokeMaterial != null ? smokeMaterial : material, ref batch);
                Draw(1, material, ref batch);
                Draw(2, sparkMaterial != null ? sparkMaterial : material, ref batch);
            }
            int burning = fires; fires = 0;
            if (Time.unscaledTime < nextState) return;
            nextState = Time.unscaledTime + 0.5f;
            State = count + " particles (" + Made + " made), " + burning + " fires on the ground, " + alight + " trees' flames drawn of " + Dresser.Burning + " alight"
                + (room < 0.99f ? ", thinned to " + room.ToString("0.00") : "")
                + (mesh == null ? "; no Monster Fire in the Dinosaurs pack" : "") + (noise == null ? "; no noise" : "") + (smokeMaterial == null ? "; one layer" : "");
        }
    }
}
