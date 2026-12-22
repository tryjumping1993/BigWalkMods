// The log cabins, drawn in detail (2026-12-11; the user: "significant visual upgrades for all generated models for
// dinosaurs, monsters, planes, buildings, and so forth"). Every house on the island is one of these: the hamlet's, the
// lodge and its hut, the mine's lamp house.
//
// What is solid, where players sit and where the lamps hang (CabinInside) is exactly what it was: the boxes are added in
// the same order with the same sizes (the old cabin was built beside each new one and compared in the island's build of
// that day: all twelve houses the same; only the woodpile's box is new, added last). What changed is only what is drawn:
// hewn logs with
// chinking and ringed ends crossing at the corners, windows set into the walls with frames, sills, cross bars and
// shutters, a board-and-batten gable with a small window, a tin or shake roof with fascias, a ridge cap, rafters and
// icicles, a stone chimney, fieldstones round the footing, a plank door hung open, a hood over the doorway, a wreath and
// a garland of lights, a woodpile; inside, plank floors, a stone fireplace with a fire, stockings and candles, a braided
// rug, an upholstered armchair, a log bed with a patchwork quilt, a turned table with stools, a shelf of books, a tiered
// tree with tinsel, baubles and presents, a garland, a picture, snowshoes, and lanterns where the lamps are.
//
// The fire burns (2026-12-21; the user: "the snow and fire effects can be made much more striking and believable"). Every
// hearth was three glowing boxes and every candle one, with a steady lamp: the fires players stand a metre from in twelve
// houses. Now flames stand along the hearth's top log and on each candle's wick (AddFlame: thin shells one in another, as
// the jetpack's exhaust is built, drawn with BWM/JetFlame), over a bed of small coals that breathe out of step; the
// hearth's lamp flickers (Winter Walk's RoomLights and FireDriver know it by "Hearth" in its name); and an empty on the
// chimney's pot tells Winter Walk where its smoke rises. FitCabinFire makes the pieces (Kit.FitCabin calls it). None of it
// is solid, and the cabin's own run of random numbers is not touched: every stone and plank is where it was.
using System.Collections.Generic;
using UnityEngine;

namespace Bwm
{
    public static partial class Kit
    {
        // A window in a cabin's front wall: its middle across the wall (x, as AddCabin's frame), its width, and its
        // bottom and top (y over the cabin's foot). In the log wall the bottom and top go to the nearest joints between
        // logs; above the wall's top it is a window in the gable.
        public struct CabinWindow
        {
            public float x, width, y0, y1;
            public CabinWindow(float x, float width, float y0, float y1) { this.x = x; this.width = width; this.y0 = y0; this.y1 = y1; }
        }

        // ---- the fire in a house (2026-12-21) ----
        // What burns in a cabin, kept beside its CabinInside from AddCabin to FitCabinFire: the hearth's flames, the candles',
        // the coals, and where its chimney's pot is (all in AddCabin's own coordinates)
        sealed class CabinFire
        {
            public readonly MeshBuilder flames = new MeshBuilder(), candles = new MeshBuilder(), coals = new MeshBuilder();
            public Vector3 chimney; public bool smokes;
        }
        static readonly Dictionary<CabinInside, CabinFire> cabinFires = new Dictionary<CabinInside, CabinFire>();

        // A small flame for BWM/JetFlame (a hearth, a candle, a chiminea): thin skins one in another round the line up from
        // 'foot', 'height' tall and 'radius' at its belly, its tip carried 'lean' aside. The shader reads the colours as it does
        // the jetpack's (ItemModels.JetpackFlame): r how far along the flame, g which skin from the hottest out, b round it, a
        // a number of its own ('own', 0..1: flames beside each other should differ)
        public static void AddFlame(MeshBuilder mb, Vector3 foot, float height, float radius, Vector3 lean, float own, int shells = 3)
        {
            for (int k = 0; k < shells; k++)
            {
                float g = shells > 1 ? k / (float)(shells - 1) : 0f, r = radius * Mathf.Lerp(0.42f, 1f, g), len = height * Mathf.Lerp(0.6f, 1f, g), o = (own + g * 0.23f) % 1f;
                Shapes.Surface(mb, (u, v) =>
                {
                    // narrow where it leaves the fuel, a belly a quarter up, drawn out to a point
                    float a = v * 2f * Mathf.PI;
                    float w = r * (u < 0.25f ? Mathf.Lerp(0.55f, 1f, Mathf.Sin(u / 0.25f * Mathf.PI * 0.5f)) : Mathf.Pow(Mathf.Max(0f, 1f - (u - 0.25f) / 0.75f), 0.8f));
                    return foot + Vector3.up * (len * u) + lean * (u * u) + new Vector3(Mathf.Cos(a) * w, 0f, Mathf.Sin(a) * w);
                }, 10, 10, (u, v) => new Color(u, g, v, o), (u, v) => foot + Vector3.up * (len * u) + lean * (u * u));
            }
        }

        // The materials of a wood fire's flames and of a candle's (BWM/JetFlame; its defaults are the jetpack's exhaust): slower,
        // cooler, with no jet's beads, the tip swaying rather than whipping; a candle steadier still, blue at the wick
        public static Material HearthFlame(PuzzleBuilder b) => b.ShaderMaterial("BWM/JetFlame", "Hearth Flame", m =>
        {
            m.SetFloat("_Bright", 2.0f); m.SetFloat("_Cover", 0.5f); m.SetFloat("_Stream", 2.6f); m.SetFloat("_Flutter", 0.035f);
            m.SetFloat("_Cells", 2.5f); m.SetFloat("_Beads", 0f); m.SetFloat("_Cool", 0.22f); m.SetFloat("_TearFrom", 0.45f); m.SetFloat("_Whip", 0.2f);
        });
        public static Material CandleFlame(PuzzleBuilder b) => b.ShaderMaterial("BWM/JetFlame", "Candle Flame", m =>
        {
            m.SetFloat("_Bright", 2.6f); m.SetFloat("_Cover", 0.25f); m.SetFloat("_Stream", 1.6f); m.SetFloat("_Flutter", 0.004f);
            m.SetFloat("_Cells", 1.2f); m.SetFloat("_Beads", 0f); m.SetFloat("_Cool", 0.05f); m.SetFloat("_TearFrom", 0.6f); m.SetFloat("_Whip", 0.25f); m.SetFloat("_Base", 0.5f);
        });

        // The fire in a cabin, for whoever builds it (Kit.FitCabin calls this): the hearth's flames and the candles' as pieces
        // of their own, the coals with a slow, deep-breathing BWM/FairyLight, and an empty "Chimney Smoke <name>" on the
        // chimney's pot, from which Winter Walk lets a wisp of smoke rise (FireLights.cs's FireDriver). Named "Hearth ...", not
        // "Cabin ...": Winter Walk's BuildingFire takes every "Cabin ..." with a renderer for a building. Drawn only: no colliders.
        public static void FitCabinFire(PuzzleBuilder b, CabinInside inside, string name, Vector3 rootPos)
        {
            if (!cabinFires.TryGetValue(inside, out CabinFire blaze)) return;
            cabinFires.Remove(inside);
            if (blaze.flames.VertexCount > 0) b.MeshPiece("Hearth Fire " + name, blaze.flames.ToMesh(), HearthFlame(b), false);
            if (blaze.candles.VertexCount > 0) b.MeshPiece("Hearth Candles " + name, blaze.candles.ToMesh(), CandleFlame(b), false);
            if (blaze.coals.VertexCount > 0)
                b.MeshPiece("Hearth Coals " + name, blaze.coals.ToMesh(), b.ShaderMaterial("BWM/FairyLight", "Hearth Coals", m => { m.SetFloat("_Twinkle", 0.7f); m.SetFloat("_Glow", 2.4f); m.SetFloat("_Speed", 0.9f); }), false);
            if (blaze.smokes)
            {
                var smoke = new GameObject("Chimney Smoke " + name);
                smoke.transform.SetParent(b.Root.transform, false);
                smoke.transform.position = rootPos + blaze.chimney;
            }
        }

        // A log cabin that can be walked into (the user, 2026-11-28: "all of the houses around the winter isle can be
        // entered and they feature cozy christmas decorations and a few pieces of furniture one might expect to find in a
        // cabin"). 'foot' is the middle of its floor at ground level (the floor is 0.3 m above it); size is width (x) by
        // depth (z); it faces +z by yaw; its doorway is open, with a ramp up to it. Everything under the roof is Kit.Dry:
        // no snow indoors. Returns what the builder needs to make it solid (Kit.FitCabin). 'front' replaces the one window
        // in its front wall and the small one in its gable (the lodge's rows of windows).
        public static CabinInside AddCabin(MeshBuilder mb, MeshBuilder glow, Vector3 foot, Vector2 size, float yaw, int seed, CabinWindow[] front = null)
        {
            int startVerts = mb.VertexCount;
            var inside = new CabinInside();
            var random = new System.Random(seed * 131 + 7);
            float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
            // what burns in it (FitCabinFire), with numbers of its own: the cabin's own run above is not touched by the fire
            var blaze = new CabinFire(); cabinFires[inside] = blaze;
            var fireRandom = new System.Random(seed * 977 + 5);
            float FR(float a, float b) => a + (b - a) * (float)fireRandom.NextDouble();
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 P(float x, float y, float z) => foot + turn * new Vector3(x, y, z);
            Vector3 X = turn * Vector3.right, Z = turn * Vector3.forward, U = Vector3.up;
            Quaternion Q(float spin) => turn * Quaternion.Euler(0f, spin, 0f);
            // a box by the middle of its foot, in the cabin's frame
            void Bev(float x, float y, float z, float sx, float sy, float sz, Color c, float bevel = 0f, float spin = 0f)
                => Shapes.Bevel(mb, P(x, y + sy / 2f, z), new Vector3(sx, sy, sz), bevel, c, Q(spin));
            void Solid(float x, float y, float z, float sx, float sy, float sz, float spin = 0f)
                => inside.boxes.Add(new CabinBox { centre = P(x, y + sy / 2f, z), size = new Vector3(sx, sy, sz), turn = Q(spin) });

            // ---- colours ----
            var logs = new Color(R(0.32f, 0.42f), R(0.21f, 0.27f), R(0.12f, 0.16f));
            int roofKind = random.Next(3);      // 0 red tin, 1 green tin, 2 cedar shakes
            Color roofColour = roofKind == 0 ? new Color(0.5f, 0.13f, 0.11f) : roofKind == 1 ? new Color(0.17f, 0.29f, 0.2f) : new Color(0.42f, 0.3f, 0.2f);
            Color trim = roofKind == 2 ? new Color(0.3f, 0.2f, 0.13f) : new Color(0.88f, 0.85f, 0.76f);
            Color shutter = roofKind == 0 ? new Color(0.13f, 0.3f, 0.19f) : roofKind == 1 ? new Color(0.58f, 0.13f, 0.11f) : new Color(0.2f, 0.32f, 0.5f);
            var stone = new Color(0.45f, 0.46f, 0.48f);
            Color cutWood = Dry(new Color(0.74f, 0.58f, 0.4f));
            Color chink = Dry(new Color(0.62f, 0.58f, 0.5f)), chinkIn = Dry(new Color(0.4f, 0.35f, 0.28f));
            Color LogColour() => Dry(new Color(logs.r * R(0.86f, 1.12f), logs.g * R(0.86f, 1.1f), logs.b * R(0.85f, 1.1f)));
            Color StoneColour() { float k = R(0.78f, 1.18f); return new Color(stone.r * k * R(0.96f, 1.08f), stone.g * k, stone.b * k * R(0.93f, 1.03f)); }
            var green = new Color(0.1f, 0.34f, 0.16f); var red = new Color(0.8f, 0.1f, 0.1f); var gold = new Color(0.95f, 0.75f, 0.2f); var white = new Color(0.93f, 0.92f, 0.88f);
            Color[] bulbs = { new Color(1f, 0.25f, 0.2f), new Color(0.3f, 1f, 0.4f), new Color(1f, 0.8f, 0.3f), new Color(0.4f, 0.6f, 1f) };
            Color ice = Dry(new Color(0.8f, 0.9f, 0.98f)), iron = Dry(new Color(0.13f, 0.13f, 0.14f)), brass = Dry(new Color(0.78f, 0.6f, 0.25f));
            var planks = Dry(new Color(0.46f, 0.33f, 0.2f));
            var frame = Dry(Shapes.Shade(logs, 0.6f));
            var wood = Dry(new Color(0.4f, 0.27f, 0.16f));
            var warm = new Color(1f, 0.72f, 0.36f);
            var pane = new Color(0.16f, 0.22f, 0.32f);      // (daylight through frosted glass, seen from inside: the glow material brightens it)
            // ---- sizes (as they always were: the solid parts depend on them) ----
            float w = size.x, d = size.y, wallH = 2.6f, ridge = wallH + w * 0.55f;
            const float T = 0.22f, FloorY = 0.3f, DoorHalf = 0.6f, Ext = 0.26f, Bulge = 0.14f;
            float doorX = -w * 0.18f;
            float course = (wallH - FloorY) / 8f, lintel = FloorY + 7f * course;
            float inL = -w / 2f + T, inR = w / 2f - T, inB = -d / 2f + T, inF = d / 2f - T;
            float Joint(float y) => FloorY + Mathf.Clamp(Mathf.Round((y - FloorY) / course), 0f, 8f) * course;
            const float O = 0.5f;
            float eaveY = wallH - O * 0.9f, apexY = ridge + 0.15f, run = w / 2f + O, rise = apexY - eaveY, slope = rise / run;
            float RoofTop(float x) => eaveY + (run - Mathf.Abs(x)) * slope;
            float GableTop(float x) => wallH + (ridge - wallH) * (1f - Mathf.Abs(x) / (w / 2f));
            float fz = -d * 0.2f, fx = inR - 0.3f;
            float cx = inR - 0.85f, cz = inB + 0.85f;      // the tree's place, in the back right corner
            // ---- the footing: stone, sunk into the slope, fieldstones round its top ----
            Shapes.Bevel(mb, P(0f, -2f + 1.14f, 0f), new Vector3(w + 0.4f, 2.28f, d + 0.4f), 0.04f, Shapes.Shade(stone, 0.78f), turn);
            Solid(0f, -2f, 0f, w + 0.4f, 2.28f, d + 0.4f);
            foreach (var (mid, along, outward, len, isFront) in new[]
            {
                (P(0f, 0f, d / 2f + 0.2f), X, Z, w + 0.4f, true), (P(0f, 0f, -d / 2f - 0.2f), -X, -Z, w + 0.4f, false),
                (P(-w / 2f - 0.2f, 0f, 0f), Z, -X, d + 0.4f, false), (P(w / 2f + 0.2f, 0f, 0f), -Z, X, d + 0.4f, false),
            })
                for (int row = 0; row < 2; row++)
                {
                    float s = -len / 2f + R(0.02f, 0.2f);
                    while (s < len / 2f - 0.12f)
                    {
                        float sw = Mathf.Min(R(0.26f, 0.5f), len / 2f - 0.02f - s), sh = R(0.13f, 0.19f);
                        float yc = row == 0 ? 0.27f - sh / 2f - R(0f, 0.015f) : 0.06f - sh / 2f - R(0f, 0.03f);
                        bool underRamp = isFront && Mathf.Abs(s + sw / 2f - doorX) < 0.85f;
                        if (!underRamp) Shapes.Stone(mb, mid + along * (s + sw / 2f) + U * yc, along, U, outward, sw - 0.02f, sh, R(0.025f, 0.05f), StoneColour());
                        s += sw + 0.012f;
                    }
                }
            // ---- the floor: boards over a dark sub-floor, a sill in the doorway ----
            Bev(0f, FloorY - 0.05f, 0f, w - 0.02f, 0.04f, d - 0.02f, Shapes.Shade(planks, 0.55f));
            {
                int boards = Mathf.Max(6, Mathf.RoundToInt((inR - inL) / 0.19f));
                float bw = (inR - inL) / boards;
                for (int k = 0; k < boards; k++)
                {
                    float x0 = inL + k * bw + 0.004f, x1 = inL + (k + 1) * bw - 0.004f, z = inB;
                    while (z < inF - 0.01f)
                    {
                        float z1 = Mathf.Min(inF, z + R(1.3f, 2.8f));
                        if (inF - z1 < 0.4f) z1 = inF;
                        Color c = Shapes.Shade(planks, R(0.8f, 1.12f));
                        Creature.SQuad(mb, P(x0, FloorY, z + 0.004f), P(x1, FloorY, z + 0.004f), P(x1, FloorY, z1 - 0.004f), P(x0, FloorY, z1 - 0.004f), U, U, U, U, c, c, c, c);
                        z = z1;
                    }
                }
            }
            Bev(doorX, FloorY - 0.03f, d / 2f - T / 2f, 2f * DoorHalf, 0.05f, T + 0.02f, Shapes.Shade(planks, 0.8f), 0.01f);
            // ---- the walls' openings: the doorway, and windows set into the logs ----
            // wall 0 the front (along x at z = d/2 - T/2, out +z), 1 the back, 2 the left (along z at x = -w/2 + T/2), 3 the right
            Vector3 WallPoint(int wall, float a, float y, float depth)
            {
                switch (wall)
                {
                    case 0: return P(a, y, d / 2f - T / 2f + depth);
                    case 1: return P(a, y, -d / 2f + T / 2f - depth);
                    case 2: return P(-w / 2f + T / 2f - depth, y, a);
                    default: return P(w / 2f - T / 2f + depth, y, a);
                }
            }
            Vector3 Out(int wall) => wall == 0 ? Z : wall == 1 ? -Z : wall == 2 ? -X : X;
            float HalfRun(int wall) => wall <= 1 ? w / 2f : d / 2f;
            Quaternion WallTurn(int wall) => Quaternion.LookRotation(Out(wall), U);
            // a board on a wall: middle (a along it, y up, depth out of its middle plane), size (along, up, out)
            void Board(int wall, float a, float y, float depth, float sa, float sy, float sd, Color c, float bevel = 0f)
                => Shapes.Bevel(mb, WallPoint(wall, a, y, depth), new Vector3(sa, sy, sd), bevel, c, WallTurn(wall));
            var openings = new List<(int wall, float a0, float a1, float y0, float y1, bool door)>
            {
                (0, doorX - DoorHalf, doorX + DoorHalf, FloorY, lintel, true),
            };
            var gableWindows = new List<CabinWindow>();
            void WallWindow(int wall, float a, float width, float y0, float y1)
            {
                float lo = -HalfRun(wall) + T + 0.12f, hi = HalfRun(wall) - T - 0.12f;
                float a0 = Mathf.Max(lo, a - width / 2f), a1 = Mathf.Min(hi, a + width / 2f);
                float j0 = Joint(y0), j1 = Joint(y1);
                if (a1 - a0 > 0.3f && j1 > j0) openings.Add((wall, a0, a1, j0, j1, false));
            }
            if (front == null)
            {
                WallWindow(0, w * 0.22f, 1.0f, 1.1f, 2.0f);
                float gy = wallH + (ridge - wallH) * 0.38f;
                gableWindows.Add(new CabinWindow(0f, 0.5f, gy - 0.25f, gy + 0.25f));
            }
            else
                foreach (CabinWindow cw in front)
                {
                    if (cw.y0 >= wallH - 0.01f) gableWindows.Add(cw);
                    else WallWindow(0, cw.x, cw.width, cw.y0, cw.y1);
                }
            float leftZ = d * 0.15f, rightZ = Mathf.Max(0f, fz + 1.45f);
            WallWindow(2, leftZ, 1.1f, 1.1f, 2.0f);
            WallWindow(3, rightZ, 1.1f, 1.1f, 2.0f);
            // ---- the log walls: eight courses of hewn logs, their ends crossing at the corners, chinked between ----
            for (int wall = 0; wall < 4; wall++)
                for (int c = 0; c < 8; c++)
                {
                    float yc = FloorY + (c + 0.5f) * course;
                    var cuts = new List<(float a0, float a1)>();
                    foreach (var op in openings) if (op.wall == wall && op.y0 < yc && op.y1 > yc) cuts.Add((op.a0, op.a1));
                    cuts.Sort((p, q) => p.a0.CompareTo(q.a0));
                    // (the front and back walls' ends stand out under the eaves, which come down low: the top courses'
                    // ends stop short of the roof)
                    float half = HalfRun(wall), reach = Ext;
                    if (wall <= 1) reach = Mathf.Clamp((RoofTop(w / 2f) - 0.04f - (yc + course * 0.5f)) / slope, 0f, Ext);
                    float from = -half - reach - R(-0.03f, 0.05f) * (reach / Ext);
                    var runs = new List<(float s0, float s1, bool c0, bool c1)>();
                    foreach (var cut in cuts) { runs.Add((from, cut.a0, runs.Count == 0, false)); from = cut.a1; }
                    runs.Add((from, half + reach + R(-0.03f, 0.05f) * (reach / Ext), runs.Count == 0, true));
                    foreach (var (s0, s1, c0, c1) in runs)
                    {
                        if (s1 - s0 < 0.05f) continue;
                        float hh = course * 0.5f * R(0.97f, 1.03f), hd = Bulge * R(0.95f, 1.04f);
                        Shapes.Log(mb, WallPoint(wall, s0, yc, 0f), WallPoint(wall, s1, yc, 0f), U, hh, hd, LogColour(), cutWood, c0, c1, 2.6f, 8);
                        // the chinking under it, on both faces, where it meets the log below (the ends past the corners
                        // need none)
                        if (c == 0) continue;
                        float k0 = Mathf.Max(s0, -half), k1 = Mathf.Min(s1, half);
                        if (k1 - k0 < 0.05f) continue;
                        float yj = FloorY + c * course;
                        foreach (int face in new[] { -1, 1 })
                        {
                            Vector3 n = Out(wall) * face;
                            Color ck = face > 0 ? chink : chinkIn;
                            Creature.SQuad(mb, WallPoint(wall, k0, yj - 0.03f, face * 0.085f), WallPoint(wall, k1, yj - 0.03f, face * 0.085f),
                                WallPoint(wall, k1, yj + 0.03f, face * 0.085f), WallPoint(wall, k0, yj + 0.03f, face * 0.085f), n, n, n, n, ck, ck, ck, ck);
                        }
                    }
                }
            // a plate along the top of each side wall, under the roof (the side walls' logs stop at the wall's height)
            foreach (int sg in new[] { -1, 1 })
                Bev(sg * (w / 2f - T / 2f), wallH - 0.03f, 0f, T + 0.04f, 0.06f, d + 0.1f, Dry(Shapes.Shade(logs, 0.8f)), 0.01f);

            // the walls, solid, as they were
            Solid(0f, FloorY, -d / 2f + T / 2f, w, wallH - FloorY, T);
            Solid(-w / 2f + T / 2f, FloorY, 0f, T, wallH - FloorY, d);
            Solid(w / 2f - T / 2f, FloorY, 0f, T, wallH - FloorY, d);
            Solid((-w / 2f + doorX - DoorHalf) / 2f, FloorY, d / 2f - T / 2f, doorX - DoorHalf + w / 2f, wallH - FloorY, T);
            Solid((doorX + DoorHalf + w / 2f) / 2f, FloorY, d / 2f - T / 2f, w / 2f - doorX - DoorHalf, wallH - FloorY, T);
            Solid(doorX, lintel, d / 2f - T / 2f, 2f * DoorHalf, wallH - lintel, T);
            // ---- the windows: a lining through the wall, casings, a sill, cross bars, the glass lit warm outside and
            //      pale inside, shutters where the wall has room ----
            var shutters = new List<(int wall, float a0, float a1)>();
            bool Clear(int wall, float a0, float a1, float y1, float self)
            {
                if (a0 < -HalfRun(wall) + 0.2f || a1 > HalfRun(wall) - 0.2f) return false;
                foreach (var op in openings) if (op.wall == wall && op.a0 != self && a1 > op.a0 - 0.13f && a0 < op.a1 + 0.13f) return false;
                foreach (var sh in shutters) if (sh.wall == wall && a1 > sh.a0 - 0.03f && a0 < sh.a1 + 0.03f) return false;
                // (the porch lamp beside the door, AddPorchLamp)
                if (wall == 0 && y1 > 1.95f && a1 > doorX + 0.62f && a0 < doorX + 1.08f) return false;
                return true;
            }
            foreach (var op in openings)
            {
                if (op.door) continue;
                int wl = op.wall;
                float wd = op.a1 - op.a0, ht = op.y1 - op.y0, am = (op.a0 + op.a1) / 2f, ym = (op.y0 + op.y1) / 2f;
                Board(wl, am, op.y1 - 0.02f, 0f, wd, 0.04f, T + 0.08f, frame);
                Board(wl, am, op.y0 + 0.02f, 0f, wd, 0.04f, T + 0.08f, frame);
                Board(wl, op.a0 + 0.02f, ym, 0f, 0.04f, ht, T + 0.08f, frame);
                Board(wl, op.a1 - 0.02f, ym, 0f, 0.04f, ht, T + 0.08f, frame);
                // outside: casings, a drip cap over them and a sill under, both of which take snow
                Board(wl, op.a0 - 0.04f, ym, Bulge + 0.015f, 0.08f, ht + 0.16f, 0.03f, trim);
                Board(wl, op.a1 + 0.04f, ym, Bulge + 0.015f, 0.08f, ht + 0.16f, 0.03f, trim);
                Board(wl, am, op.y1 + 0.04f, Bulge + 0.015f, wd + 0.16f, 0.08f, 0.03f, trim);
                Board(wl, am, op.y1 + 0.1f, Bulge + 0.035f, wd + 0.22f, 0.04f, 0.07f, trim);
                Board(wl, am, op.y0 - 0.045f, Bulge + 0.03f, wd + 0.26f, 0.05f, 0.17f, trim);
                // inside: casings and a stool
                Board(wl, op.a0 - 0.04f, ym, -Bulge - 0.015f, 0.08f, ht + 0.16f, 0.03f, frame);
                Board(wl, op.a1 + 0.04f, ym, -Bulge - 0.015f, 0.08f, ht + 0.16f, 0.03f, frame);
                Board(wl, am, op.y1 + 0.04f, -Bulge - 0.015f, wd + 0.16f, 0.08f, 0.03f, frame);
                Board(wl, am, op.y0 - 0.02f, -Bulge - 0.03f, wd + 0.16f, 0.04f, 0.1f, frame);
                // cross bars
                Color bar = Dry(trim);
                Board(wl, am, ym, 0f, 0.035f, ht, 0.05f, bar, 0.004f);
                Board(wl, am, ym, 0f, wd, 0.035f, 0.05f, bar, 0.004f);
                // the glass
                Vector3 glassSize = wl <= 1 ? new Vector3(wd, ht, 0.008f) : new Vector3(0.008f, ht, wd);
                // (2026-12-21: panes, not plain glowing slabs. Outside, the room's lamp behind the glass, on at its own moment
                // of the dusk with a share kept by day; inside, daylight by day and a dark pane by night: BWM/FairyLight)
                AddPanes(glow, WallPoint(wl, am, ym, 0.012f), glassSize, yaw, warm, R(0f, 1f), 3f);      // (lights-atmosphere)
                AddPanes(glow, WallPoint(wl, am, ym, -0.012f), glassSize, yaw, pane, R(0f, 1f), 5f);      // (lights-atmosphere)
                // shutters, open against the wall either side, each with two battens and a diamond cut in it
                float sw = wd / 2f + 0.02f;
                foreach (int side in new[] { -1, 1 })
                {
                    float sa0 = side < 0 ? op.a0 - 0.1f - sw : op.a1 + 0.1f, sa1 = sa0 + sw;
                    if (!Clear(wl, sa0, sa1, op.y1 + 0.02f, op.a0)) continue;
                    shutters.Add((wl, sa0, sa1));
                    float sm = (sa0 + sa1) / 2f;
                    Board(wl, sm, ym, Bulge + 0.035f, sw, ht + 0.04f, 0.03f, shutter, 0.006f);
                    foreach (float yy in new[] { ym - ht * 0.3f, ym + ht * 0.3f })
                        Board(wl, sm, yy, Bulge + 0.057f, sw - 0.06f, 0.07f, 0.016f, Shapes.Shade(shutter, 0.82f), 0.004f);
                    Vector3 n = Out(wl), dc = WallPoint(wl, sm, ym, Bulge + 0.051f);
                    Vector3 al = wl == 0 ? X : wl == 1 ? -X : wl == 2 ? Z : -Z;
                    Color hole = Shapes.Shade(shutter, 0.25f);
                    Creature.SQuad(mb, dc + U * 0.06f, dc + al * 0.04f, dc - U * 0.06f, dc - al * 0.04f, n, n, n, n, hole, hole, hole, hole);
                }
            }
            // ---- the doorway: its frame and casing, the door hung open inside, a ramp of boards up to it ----
            Board(0, doorX - DoorHalf - 0.04f, (FloorY + lintel) / 2f, 0f, 0.08f, lintel - FloorY, T + 0.08f, frame);
            Board(0, doorX + DoorHalf + 0.04f, (FloorY + lintel) / 2f, 0f, 0.08f, lintel - FloorY, T + 0.08f, frame);
            Board(0, doorX, lintel, 0f, 2f * DoorHalf + 0.16f, 0.08f, T + 0.08f, frame);
            Board(0, doorX - DoorHalf - 0.06f, (FloorY + lintel) / 2f + 0.05f, Bulge + 0.015f, 0.1f, lintel - FloorY + 0.1f, 0.03f, trim);
            Board(0, doorX + DoorHalf + 0.06f, (FloorY + lintel) / 2f + 0.05f, Bulge + 0.015f, 0.1f, lintel - FloorY + 0.1f, 0.03f, trim);
            Board(0, doorX, lintel + 0.09f, Bulge + 0.015f, 2f * DoorHalf + 0.22f, 0.1f, 0.03f, trim);
            {
                var doorWood = Dry(new Color(logs.r * 1.25f, logs.g * 1.2f, logs.b * 1.1f));
                float dw = 1.03f, dh = lintel - FloorY - 0.06f;
                // flat against the front wall inside if there is room, else standing ajar into the room
                bool flat = doorX - DoorHalf - 1.2f >= inL;
                Vector3 hinge = flat ? P(doorX - DoorHalf - 0.12f, FloorY + 0.02f, inF - 0.075f) : P(doorX - DoorHalf - 0.06f, FloorY + 0.02f, inF - 0.1f);
                Vector3 dA = flat ? -X : -Z, dN = flat ? -Z : X;
                Quaternion dr = Quaternion.LookRotation(dN, U);
                for (int k = 0; k < 5; k++)
                    Shapes.Bevel(mb, hinge + dA * ((k + 0.5f) * dw / 5f) + U * (dh / 2f), new Vector3(dw / 5f - 0.006f, dh, 0.045f), 0.006f, Shapes.Shade(doorWood, k % 2 == 0 ? 1f : 0.9f), dr);
                foreach (float y in new[] { 0.32f, dh - 0.36f })
                    Shapes.Bevel(mb, hinge + dA * (dw / 2f) + U * y + dN * 0.034f, new Vector3(dw - 0.08f, 0.11f, 0.024f), 0.005f, Shapes.Shade(doorWood, 0.84f), dr);
                Shapes.Beam(mb, hinge + dA * 0.12f + U * 0.38f + dN * 0.034f, hinge + dA * (dw - 0.12f) + U * (dh - 0.42f) + dN * 0.034f, dN, 0.1f, 0.024f, Shapes.Shade(doorWood, 0.8f));
                foreach (float y in new[] { 0.32f, dh - 0.36f })
                    Shapes.Bevel(mb, hinge + dA * 0.2f + U * y + dN * 0.05f, new Vector3(0.38f, 0.045f, 0.008f), 0.002f, iron, dr);
                Shapes.Torus(mb, hinge + dA * (dw - 0.13f) + U * 1.0f + dN * 0.05f, dN, 0.04f, 0.007f, iron, 10, 4);
            }
            {
                const float Run = 1.8f, Rise = 0.25f;      // (ending on the snow: at 2.8 and 0.7 its end lay 0.4 m under the settled ground, more on a slope; the clipping check of 2026-12-11)
                float len = Mathf.Sqrt(Run * Run + Rise * Rise), tilt = Mathf.Atan2(Rise, Run) * Mathf.Rad2Deg;
                inside.boxes.Add(new CabinBox { centre = P(doorX, FloorY - Rise / 2f - 0.05f, d / 2f + Run / 2f), size = new Vector3(1.5f, 0.1f, len), turn = turn * Quaternion.Euler(tilt, 0f, 0f) });
                Quaternion rt = turn * Quaternion.Euler(tilt, 0f, 0f);
                foreach (int sg in new[] { -1, 1 })
                    Shapes.Beam(mb, P(doorX + sg * 0.71f, FloorY - 0.1f, d / 2f + 0.02f), P(doorX + sg * 0.71f, FloorY - Rise - 0.1f, d / 2f + Run), rt * Vector3.up, 0.07f, 0.16f, Shapes.Shade(planks, 0.6f), 0.01f);
                const int Treads = 13;
                for (int k = 0; k < Treads; k++)
                {
                    float t = (k + 0.5f) / Treads;
                    Color c = Shapes.Shade(new Color(0.46f, 0.33f, 0.2f), R(0.78f, 1.05f));
                    Shapes.Bevel(mb, P(doorX, FloorY - t * Rise, d / 2f + t * Run) - rt * Vector3.up * 0.02f, new Vector3(1.5f, 0.04f, len / Treads - 0.014f), 0.006f, c, rt);
                }
            }
            // ---- the gables: boards and battens, a drip cap along their foot, a small window in the front one ----
            {
                var gableWood = Dry(new Color(Mathf.Min(1f, logs.r * 1.18f), logs.g * 1.1f, logs.b * 1.02f));
                foreach (int sg in new[] { -1, 1 })
                {
                    float zo = sg * d / 2f, zi = sg * (d / 2f - T);
                    Vector3 nOut = Z * sg;
                    int nb = Mathf.Max(8, Mathf.RoundToInt(w / 0.24f));
                    float bw2 = w / nb;
                    void Strip(float x0, float x1)
                    {
                        Color c = Shapes.Shade(gableWood, R(0.86f, 1.08f));
                        Creature.SQuad(mb, P(x0, wallH, zo), P(x1, wallH, zo), P(x1, GableTop(x1), zo), P(x0, GableTop(x0), zo), nOut, nOut, nOut, nOut, c, c, c, c);
                    }
                    for (int k = 0; k < nb; k++)
                    {
                        float x0 = -w / 2f + k * bw2, x1 = x0 + bw2;
                        if (x0 < 0f && x1 > 0f) { Strip(x0, 0f); Strip(0f, x1); } else Strip(x0, x1);
                    }
                    for (int k = 1; k < nb; k++)
                    {
                        float x = -w / 2f + k * bw2, top = GableTop(x) - 0.05f;
                        float lo = wallH + 0.08f, hi = top;
                        // (broken round a window in this gable)
                        var spans = new List<(float, float)> { (lo, hi) };
                        if (sg > 0)
                            foreach (CabinWindow gw in gableWindows)
                                if (Mathf.Abs(x - gw.x) < gw.width / 2f + 0.12f)
                                {
                                    var next = new List<(float, float)>();
                                    foreach (var (a, b2) in spans) { if (gw.y0 - 0.12f > a) next.Add((a, Mathf.Min(b2, gw.y0 - 0.12f))); if (gw.y1 + 0.16f < b2) next.Add((Mathf.Max(a, gw.y1 + 0.16f), b2)); }
                                    spans = next;
                                }
                        foreach (var (a, b2) in spans)
                            if (b2 - a > 0.12f) Shapes.Bevel(mb, P(x, (a + b2) / 2f, zo + sg * 0.012f), new Vector3(0.05f, b2 - a, 0.024f), 0f, Shapes.Shade(gableWood, 0.8f), turn);
                    }
                    Color inner = Dry(Shapes.Shade(gableWood, 0.82f));
                    Vector3 nIn = -nOut;
                    Creature.SQuad(mb, P(-w / 2f, wallH, zi), P(w / 2f, wallH, zi), P(0f, ridge, zi), P(0f, ridge, zi), nIn, nIn, nIn, nIn, inner, inner, inner, inner);
                    Bev(0f, wallH - 0.02f, sg * (d / 2f + 0.045f), w - 0.54f, 0.1f, 0.09f, trim, 0.01f);
                }
                // the gable's windows: glass lit warm outside and pale inside, casings, a cross, a sill
                foreach (CabinWindow gw in gableWindows)
                {
                    float wd = gw.width, ht = gw.y1 - gw.y0, ym = (gw.y0 + gw.y1) / 2f, zo = d / 2f, zi = d / 2f - T;
                    AddPanes(glow, P(gw.x, ym, zo + 0.02f), new Vector3(wd, ht, 0.02f), yaw, warm, R(0f, 1f), 3f);      // (lights-atmosphere) panes, as the windows below
                    AddPanes(glow, P(gw.x, ym, zi - 0.02f), new Vector3(wd, ht, 0.02f), yaw, pane, R(0f, 1f), 5f);      // (lights-atmosphere)
                    foreach (int sx in new[] { -1, 1 })
                    {
                        Shapes.Bevel(mb, P(gw.x + sx * (wd / 2f + 0.04f), ym, zo + 0.035f), new Vector3(0.08f, ht + 0.16f, 0.03f), 0.005f, trim, turn);
                        Shapes.Bevel(mb, P(gw.x, ym + sx * (ht / 2f + 0.04f), zo + 0.035f), new Vector3(wd + 0.16f, 0.08f, 0.03f), 0.005f, trim, turn);
                        Shapes.Bevel(mb, P(gw.x + sx * (wd / 2f + 0.04f), ym, zi - 0.03f), new Vector3(0.08f, ht + 0.16f, 0.02f), 0.004f, frame, turn);
                        Shapes.Bevel(mb, P(gw.x, ym + sx * (ht / 2f + 0.04f), zi - 0.03f), new Vector3(wd + 0.16f, 0.08f, 0.02f), 0.004f, frame, turn);
                    }
                    Shapes.Bevel(mb, P(gw.x, ym, zo + 0.04f), new Vector3(0.03f, ht, 0.02f), 0.003f, Dry(trim), turn);
                    Shapes.Bevel(mb, P(gw.x, ym, zo + 0.04f), new Vector3(wd, 0.03f, 0.02f), 0.003f, Dry(trim), turn);
                    Shapes.Bevel(mb, P(gw.x, gw.y0 - 0.1f, zo + 0.07f), new Vector3(wd + 0.24f, 0.045f, 0.13f), 0.006f, trim, turn);
                }
            }
            foreach (int sg in new[] { -1, 1 })
            {
                Solid(0f, wallH, sg * (d / 2f - T / 2f), w * 0.72f, (ridge - wallH) * 0.5f, T);
                Solid(0f, wallH + (ridge - wallH) * 0.5f, sg * (d / 2f - T / 2f), w * 0.34f, (ridge - wallH) * 0.5f, T);
            }
            // ---- the roof: tin with standing seams, or cedar shakes; fascias, rake boards, a ridge cap, boarded
            //      underneath with rafters, icicles along both eaves ----
            {
                float zEnd = d / 2f + O, slopeLen = Mathf.Sqrt(run * run + rise * rise);
                Color under = Dry(Shapes.Shade(logs, 0.75f));
                foreach (int sg in new[] { -1, 1 })
                {
                    Vector3 nrm = (U + X * (sg * slope)).normalized;      // the slope's normal
                    Vector3 down = (P(sg * run, eaveY, 0f) - P(0f, apexY, 0f)).normalized;      // down the slope
                    Vector3 S(float s, float z) => P(sg * run * (1f - s / slopeLen), eaveY + rise * (s / slopeLen), z);      // s up the slope from the eave
                    if (roofKind < 2)
                    {
                        Creature.SQuad(mb, S(0f, -zEnd), S(0f, zEnd), S(slopeLen, zEnd), S(slopeLen, -zEnd), nrm, nrm, nrm, nrm, roofColour, roofColour, roofColour, roofColour);
                        Color seam = Shapes.Shade(roofColour, 1.12f);
                        for (float z = -zEnd + 0.22f; z < zEnd - 0.1f; z += 0.42f)
                        {
                            Vector3 lift = nrm * 0.028f;
                            Vector3 nA = (-Z * 0.028f + nrm * 0.022f).normalized, nB = (Z * 0.028f + nrm * 0.022f).normalized;
                            Creature.SQuad(mb, S(0f, z - 0.022f), S(slopeLen - 0.05f, z - 0.022f), S(slopeLen - 0.05f, z) + lift, S(0f, z) + lift, nA, nA, nA, nA, seam, seam, seam, seam);
                            Creature.SQuad(mb, S(0f, z) + lift, S(slopeLen - 0.05f, z) + lift, S(slopeLen - 0.05f, z + 0.022f), S(0f, z + 0.022f), nB, nB, nB, nB, seam, seam, seam, seam);
                        }
                    }
                    else
                    {
                        // shakes in courses, each course's foot standing proud of the one below
                        const float Course = 0.3f, Lift = 0.024f;
                        for (float s0 = 0f; s0 < slopeLen - 0.01f; s0 += Course)
                        {
                            float s1 = Mathf.Min(slopeLen, s0 + Course);
                            float z = -zEnd;
                            while (z < zEnd - 0.01f)
                            {
                                float z1 = Mathf.Min(zEnd, z + R(0.5f, 1.0f));
                                if (zEnd - z1 < 0.15f) z1 = zEnd;
                                Color c = Shapes.Shade(roofColour, R(0.78f, 1.15f));
                                Vector3 lift = nrm * Lift, tiltN = (nrm - down * (Lift / Course)).normalized;
                                Creature.SQuad(mb, S(s0, z) + lift, S(s0, z1) + lift, S(s1, z1), S(s1, z), tiltN, tiltN, tiltN, tiltN, c, c, c, c);
                                Color foot2 = Dry(Shapes.Shade(c, 0.6f));
                                Creature.SQuad(mb, S(s0, z), S(s0, z1), S(s0, z1) + lift, S(s0, z) + lift, down, down, down, down, foot2, foot2, foot2, foot2);
                                z = z1;
                            }
                        }
                    }
                    AddRoofSnow(mb, S(0f, -zEnd), S(0f, zEnd), -down, nrm, slopeLen, 0.11f, seed, sg);      // (snow-things) the snow on the slope, with body and a lip at the eave: Kit.AddRoofSnow (draws no random number)
                    // underneath: boards running up the slope
                    Vector3 dn = -U * 0.18f;
                    for (float z = -zEnd; z < zEnd - 0.01f; z += 0.16f)
                    {
                        float z1 = Mathf.Min(zEnd, z + 0.16f);
                        Color c = Shapes.Shade(under, ((int)((z + zEnd) / 0.16f)) % 2 == 0 ? 1f : 0.9f);
                        Creature.SQuad(mb, S(0f, z) + dn, S(0f, z1) + dn, S(slopeLen, z1) + dn, S(slopeLen, z) + dn, -nrm, -nrm, -nrm, -nrm, c, c, c, c);
                    }
                    // the fascia along the eave, rake boards up both ends
                    Shapes.Bevel(mb, P(sg * (run + 0.02f), eaveY - 0.09f, 0f), new Vector3(0.04f, 0.23f, 2f * zEnd + 0.06f), 0.008f, trim, turn);
                    foreach (int e in new[] { -1, 1 })
                        Shapes.Beam(mb, S(0f, e * (zEnd + 0.02f)) + nrm * 0.02f - nrm * 0.11f + down * 0.04f, S(slopeLen, e * (zEnd + 0.02f)) + nrm * 0.02f - nrm * 0.11f, nrm, 0.04f, 0.24f, trim, 0.008f);
                    // rafters: tails under the eave, and inside from the wall's top up to the ridge
                    for (float z = -zEnd + 0.15f; z < zEnd - 0.1f; z += 0.65f)
                    {
                        bool inRoom = z > inB + 0.1f && z < inF - 0.1f;
                        Vector3 a = S(0.12f, z) + dn - nrm * 0.07f, b2 = S(inRoom ? slopeLen - 0.12f : (O + T) * slopeLen / run, z) + dn - nrm * 0.07f;
                        Shapes.Beam(mb, a, b2, nrm, 0.08f, 0.14f, Dry(Shapes.Shade(logs, 0.62f)));
                    }
                    // icicles from the fascia's foot
                    for (float z = -zEnd + R(0.03f, 0.15f); z < zEnd - 0.03f; z += R(0.12f, 0.42f))
                    {
                        float len = 0.04f + 0.42f * Mathf.Pow(R(0f, 1f), 2.4f);
                        Shapes.Icicle(mb, P(sg * (run + 0.025f), eaveY - 0.19f, z), len, 0.012f + len * 0.06f, ice);
                    }
                }
                Shapes.Cyl(mb, P(0f, apexY - 0.03f, -zEnd - 0.04f), P(0f, apexY - 0.03f, zEnd + 0.04f), 0.085f, 0.085f, Shapes.Shade(roofKind < 2 ? roofColour : trim, 0.85f), 8);
                foreach (int sg in new[] { -1, 1 })
                {
                    float run2 = w / 2f + O, rise2 = ridge + 0.15f - (wallH - O * 0.9f), len2 = Mathf.Sqrt(run2 * run2 + rise2 * rise2), tilt = Mathf.Atan2(rise2, run2) * Mathf.Rad2Deg;
                    inside.boxes.Add(new CabinBox { centre = P(sg * run2 / 2f, wallH - O * 0.9f + rise2 / 2f - 0.09f, 0f), size = new Vector3(len2, 0.18f, d + 2f * O), turn = turn * Quaternion.Euler(0f, 0f, -sg * tilt) });
                }
            }
            // ---- the chimney: a stone stack through the roof, a cap and a pot ----
            {
                float cx0 = w / 2f - 0.55f, top = ridge + 0.9f, foot2 = RoofTop(cx0 + 0.33f) - 0.12f;
                Bev(cx0, foot2, fz, 0.64f, top - foot2, 0.64f, Shapes.Shade(stone, 0.62f));
                foreach (var (fc, al, ou) in new[] { (P(cx0, 0f, fz + 0.32f), X, Z), (P(cx0, 0f, fz - 0.32f), -X, -Z), (P(cx0 + 0.32f, 0f, fz), -Z, X), (P(cx0 - 0.32f, 0f, fz), Z, -X) })
                    for (float y = foot2 + 0.02f; y < top - 0.12f; y += 0.22f)
                    {
                        float split = R(0.25f, 0.45f);
                        float hgt = Mathf.Min(0.2f, top - 0.02f - y);
                        Shapes.Stone(mb, fc + U * (y + hgt / 2f) + al * (-0.33f + split / 2f), al, U, ou, split - 0.015f, hgt - 0.015f, R(0.02f, 0.04f), StoneColour());
                        Shapes.Stone(mb, fc + U * (y + hgt / 2f) + al * (-0.33f + split + (0.66f - split) / 2f), al, U, ou, 0.66f - split - 0.015f, hgt - 0.015f, R(0.02f, 0.04f), StoneColour());
                    }
                Bev(cx0, top - 0.02f, fz, 0.84f, 0.1f, 0.84f, Shapes.Shade(stone, 0.95f), 0.02f);
                Shapes.Cyl(mb, P(cx0, top + 0.06f, fz), P(cx0, top + 0.38f, fz), 0.13f, 0.11f, Dry(new Color(0.55f, 0.3f, 0.2f)), 10, false, true, Dry(new Color(0.04f, 0.04f, 0.04f)));
                Shapes.Torus(mb, P(cx0, top + 0.38f, fz), U, 0.11f, 0.018f, Dry(new Color(0.5f, 0.28f, 0.18f)), 10, 4);
                blaze.chimney = P(cx0, top + 0.42f, fz); blaze.smokes = true;      // (its smoke rises from the pot: FitCabinFire)
            }
            // ---- the hood over the door: a little gabled roof on brackets, icicles along it ----
            {
                float hy = lintel + 0.42f, hw = 0.85f, hr = 0.32f, z0 = d / 2f + 0.03f, z1 = z0 + 0.85f;
                foreach (int sg in new[] { -1, 1 })
                {
                    Vector3 e0 = P(doorX + sg * hw, hy, z0), e1 = P(doorX + sg * hw, hy, z1), r0 = P(doorX, hy + hr, z0), r1 = P(doorX, hy + hr, z1);
                    Vector3 n = (U + X * (sg * hr / hw)).normalized, th = -U * 0.05f;
                    Creature.SQuad(mb, e0, e1, r1, r0, n, n, n, n, roofColour, roofColour, roofColour, roofColour);
                    Color uc = Dry(Shapes.Shade(logs, 0.8f));
                    Creature.SQuad(mb, e0 + th, e1 + th, r1 + th, r0 + th, -n, -n, -n, -n, uc, uc, uc, uc);
                    Shapes.Beam(mb, e1 + th * 0.5f + Z * 0.02f, r1 + th * 0.5f + Z * 0.02f, Z, 0.16f, 0.03f, trim, 0.005f);
                    Shapes.Beam(mb, P(doorX + sg * 0.66f, hy - 0.03f, z0), P(doorX + sg * 0.66f, hy - 0.03f, z1 - 0.06f), U, 0.07f, 0.08f, Dry(Shapes.Shade(logs, 0.7f)));
                    Shapes.Beam(mb, P(doorX + sg * 0.66f, lintel - 0.2f, z0), P(doorX + sg * 0.66f, hy - 0.06f, z1 - 0.2f), X, 0.07f, 0.07f, Dry(Shapes.Shade(logs, 0.7f)));
                    for (float z = z0 + 0.06f; z < z1; z += R(0.1f, 0.22f))
                        Shapes.Icicle(mb, P(doorX + sg * (hw + 0.01f), hy - 0.04f, z), 0.03f + 0.12f * Mathf.Pow(R(0f, 1f), 2f), 0.012f, ice);
                }
                // its gable, boarded, facing out
                Color gc = Dry(Shapes.Shade(logs, 1.15f));
                Creature.SQuad(mb, P(doorX - hw + 0.05f, hy - 0.02f, z1 - 0.03f), P(doorX + hw - 0.05f, hy - 0.02f, z1 - 0.03f), P(doorX, hy + hr - 0.06f, z1 - 0.03f), P(doorX, hy + hr - 0.06f, z1 - 0.03f), Z, Z, Z, Z, gc, gc, gc, gc);
                Shapes.Cyl(mb, P(doorX, hy + hr - 0.01f, z0), P(doorX, hy + hr - 0.01f, z1 + 0.03f), 0.035f, 0.035f, Shapes.Shade(roofKind < 2 ? roofColour : trim, 0.85f), 6);
            }
            // ---- a wreath over the door: a ring of greenery, berries, a red bow at its foot ----
            {
                Vector3 c = P(doorX, lintel + 0.17f, d / 2f + 0.1f);
                Shapes.Torus(mb, c, Z, 0.15f, 0.05f, Shapes.Shade(green, 0.85f), 16, 6);
                for (int k = 0; k < 16; k++)
                {
                    float a = 2f * Mathf.PI * (k + R(-0.3f, 0.3f)) / 16f;
                    Vector3 at = c + (X * Mathf.Cos(a) + U * Mathf.Sin(a)) * (0.15f + R(-0.04f, 0.04f)) + Z * R(0.02f, 0.05f);
                    Creature.Ellipsoid(mb, at, new Vector3(0.055f, 0.03f, 0.035f), Quaternion.LookRotation(Z, X * -Mathf.Sin(a) + U * Mathf.Cos(a)), q => Shapes.Shade(green, R(0.85f, 1.25f)), 6, 3);
                }
                for (int k = 0; k < 7; k++)
                {
                    float a = 2f * Mathf.PI * (k + 0.3f) / 7f;
                    Shapes.Ball(mb, c + (X * Mathf.Cos(a) + U * Mathf.Sin(a)) * 0.17f + Z * 0.065f, 0.018f, red, 6, 3);
                }
                Vector3 bow = c - U * 0.15f + Z * 0.07f;
                foreach (int sg in new[] { -1, 1 })
                {
                    Shapes.Torus(mb, bow + X * (sg * 0.045f), (Z + X * sg * 0.3f).normalized, 0.04f, 0.012f, red, 10, 4);
                    Shapes.Beam(mb, bow, bow + X * (sg * 0.05f) - U * 0.12f, Z, 0.035f, 0.008f, red);
                }
                Shapes.Ball(mb, bow, 0.02f, Shapes.Shade(red, 0.85f), 6, 3);
            }
            // ---- a garland of greenery and lights along the front wall's top, either side of the hood ----
            {
                int lightIndex = 0;
                foreach (var (x0, x1) in new[] { (-w / 2f + 0.3f, doorX - 0.95f), (doorX + 1.12f, w / 2f - 0.3f) })
                {
                    float span = x1 - x0;
                    if (span < 0.9f) continue;
                    int swags = Mathf.Max(1, Mathf.RoundToInt(span / 1.3f));
                    int pts = Mathf.Max(6, Mathf.RoundToInt(span / 0.1f));
                    var line = new Vector3[pts + 1]; var radii = new float[pts + 1];
                    for (int k = 0; k <= pts; k++)
                    {
                        float t = (float)k / pts, x = Mathf.Lerp(x0, x1, t);
                        float sag = Mathf.Abs(Mathf.Sin(t * Mathf.PI * swags)) * 0.15f;
                        line[k] = P(x, 2.55f - sag, d / 2f + 0.1f);
                        radii[k] = R(0.045f, 0.06f);
                    }
                    Creature.Tube(mb, line, radii, t => Shapes.Shade(green, 0.8f + 0.35f * Mathf.Abs(Mathf.Sin(t * 47f))), 6);
                    for (int k = 2; k < pts - 1; k += 3)
                        AddBulb(glow, line[k] - U * 0.06f + Z * 0.02f, 0.026f, bulbs[(lightIndex++) % 4], (lightIndex * 0.37f) % 1f);      // (lights-atmosphere) a bulb, not a glowing box
                    for (int s = 0; s <= swags; s++)
                    {
                        Vector3 nail = P(Mathf.Lerp(x0, x1, (float)s / swags), 2.56f, d / 2f + 0.13f);
                        Shapes.Ball(mb, nail + X * 0.03f, 0.03f, red, 6, 3); Shapes.Ball(mb, nail - X * 0.03f, 0.03f, red, 6, 3);
                    }
                }
            }
            // ---- a woodpile against the left wall, between the back corner and the window's shutter ----
            float pileZ1 = leftZ - 0.55f - 0.75f, pileZ0 = Mathf.Max(-d / 2f + 0.35f, pileZ1 - 2.6f), pileH = 1.0f;
            bool woodpile = pileZ1 - pileZ0 > 0.8f;
            if (woodpile)
            {
                float px = -w / 2f - 0.42f, face = -w / 2f - 0.65f;
                Bev(px, -0.5f, (pileZ0 + pileZ1) / 2f, 0.44f, pileH + 0.5f - 0.08f, pileZ1 - pileZ0, Dry(Shapes.Shade(logs, 0.35f)));
                foreach (float z in new[] { pileZ0 + 0.06f, pileZ1 - 0.06f })
                    Bev(px, -0.5f, z, 0.5f, pileH + 0.55f, 0.07f, Dry(Shapes.Shade(logs, 0.7f)), 0.01f);
                for (float y = 0.08f; y < pileH - 0.05f; y += 0.15f)
                    for (float z = pileZ0 + 0.17f + ((int)(y / 0.15f) % 2) * 0.07f; z < pileZ1 - 0.12f; z += R(0.15f, 0.19f))
                    {
                        float r = R(0.055f, 0.08f);
                        Shapes.LogEnd(mb, P(face - R(0f, 0.03f), y + R(-0.015f, 0.015f), z), -X, a => (Z * Mathf.Cos(a) + U * Mathf.Sin(a)) * r, Dry(Shapes.Shade(logs, 0.8f)), cutWood, 6, false);
                    }
                for (float z = pileZ0 + 0.2f; z < pileZ1 - 0.15f; z += 0.19f)      // the top row, round, under snow
                    Shapes.Cyl(mb, P(face + 0.02f, pileH - 0.02f, z), P(face + 0.44f, pileH - 0.02f, z), R(0.06f, 0.08f), R(0.06f, 0.08f), Shapes.Shade(logs, R(0.85f, 1.1f)), 6, true, false, cutWood);
            }
            // ---- inside: tie beams with lights along them, lanterns where the lamps hang ----
            int beams = Mathf.Max(2, Mathf.RoundToInt(d / 3f));
            bool beamOverLamp = false;
            for (int k = 0; k < beams; k++)
            {
                float z = -d / 2f + (k + 0.5f) * d / beams;
                if (Mathf.Abs(z) < 0.1f) beamOverLamp = true;
                Bev(0f, wallH - 0.16f, z, w - 2f * T, 0.16f, 0.16f, Dry(Shapes.Shade(logs, 0.7f)), 0.015f);
                for (int j = 0; j < Mathf.RoundToInt((w - 1f) / 0.45f); j++)
                    AddBulb(glow, P(-w / 2f + 0.6f + j * 0.45f, wallH - 0.22f, z + 0.1f), 0.034f, bulbs[(j + k) % 4], (j * 0.37f + k * 0.21f) % 1f);      // (lights-atmosphere) a bulb, not a glowing box
            }
            inside.lamp = P(0f, wallH - 0.5f, 0f);
            void Lantern(Vector3 at, float hangFrom)
            {
                Shapes.Cyl(mb, at + U * 0.17f, new Vector3(at.x, hangFrom, at.z), 0.008f, 0.008f, iron, 4, false, false);
                Shapes.Cyl(mb, at + U * 0.09f, at + U * 0.19f, 0.13f, 0.02f, iron, 8, true, false);
                Shapes.Cyl(mb, at - U * 0.1f, at - U * 0.08f, 0.1f, 0.1f, iron, 8);
                for (int k = 0; k < 4; k++)
                {
                    float a = Mathf.PI * (0.25f + 0.5f * k);
                    Vector3 off = (X * Mathf.Cos(a) + Z * Mathf.Sin(a)) * 0.085f;
                    Shapes.Cyl(mb, at + off - U * 0.08f, at + off + U * 0.09f, 0.008f, 0.008f, iron, 4, false, false);
                }
                AddPanes(glow, at, new Vector3(0.11f, 0.16f, 0.11f), yaw, new Color(1f, 0.8f, 0.45f), 0.5f, 4f, true);      // (lights-atmosphere) glass with its flame in it, lit at any hour: it hangs indoors
            }
            // ---- inside: the fireplace on the right wall, under the chimney ----
            var hearth = Dry(Shapes.Shade(stone, 0.9f)); var soot = Dry(new Color(0.06f, 0.05f, 0.05f));
            var mantelWood = Dry(Shapes.Shade(logs, 0.7f));
            void FaceStones(float x, float y0, float y1, float z0, float z1)      // stones on a face looking into the room (-x)
            {
                for (float y = y0; y < y1 - 0.06f; y += 0.18f)
                {
                    float hgt = Mathf.Min(0.17f, y1 - y - 0.01f), z = z0 + (((int)((y - y0) / 0.18f)) % 2) * R(-0.12f, 0f);
                    while (z < z1 - 0.06f)
                    {
                        float zz0 = Mathf.Max(z, z0), zz1 = Mathf.Min(z1, z + R(0.22f, 0.4f));
                        if (zz1 - zz0 > 0.06f) Shapes.Stone(mb, P(x, y + hgt / 2f, (zz0 + zz1) / 2f), Z, U, -X, zz1 - zz0 - 0.015f, hgt - 0.015f, R(0.015f, 0.03f), Dry(StoneColour()));
                        z = zz1;
                    }
                }
            }
            Bev(fx, FloorY, fz - 0.6f, 0.6f, 1.25f, 0.3f, hearth); Bev(fx, FloorY, fz + 0.6f, 0.6f, 1.25f, 0.3f, hearth);
            Bev(fx, FloorY + 0.85f, fz, 0.6f, 0.4f, 0.9f, hearth);
            FaceStones(fx - 0.3f, FloorY + 0.06f, FloorY + 1.25f, fz - 0.75f, fz - 0.45f);
            FaceStones(fx - 0.3f, FloorY + 0.06f, FloorY + 1.25f, fz + 0.45f, fz + 0.75f);
            FaceStones(fx - 0.3f, FloorY + 0.85f, FloorY + 1.25f, fz - 0.45f, fz + 0.45f);
            Bev(fx + 0.2f, FloorY, fz, 0.2f, 0.85f, 0.9f, soot);
            for (int k = -1; k <= 1; k++)      // the hearth stone, in three slabs
                Bev(fx - 0.1f, FloorY, fz + k * 0.57f, 0.8f, 0.06f, 0.55f, Dry(Shapes.Shade(stone, R(0.8f, 1f))), 0.01f);
            Bev(fx - 0.05f, FloorY + 1.25f, fz, 0.75f, 0.1f, 1.7f, mantelWood, 0.02f);
            float flueTop = RoofTop(fx + 0.05f - 0.25f) - 0.18f;
            Bev(fx + 0.05f, FloorY + 1.35f, fz, 0.5f, flueTop - FloorY - 1.35f, 0.7f, Dry(Shapes.Shade(stone, 0.65f)));
            FaceStones(fx - 0.2f, FloorY + 1.36f, flueTop, fz - 0.35f, fz + 0.35f);
            Solid(fx, FloorY, fz, 0.6f, 1.33f, 1.5f);
            inside.fire = P(fx - 0.7f, FloorY + 0.55f, fz);
            {
                // the fire: logs on andirons, embers and flames
                Color charred = Dry(new Color(0.16f, 0.1f, 0.07f));
                Shapes.Log(mb, P(fx - 0.06f, FloorY + 0.13f, fz - 0.32f), P(fx - 0.06f, FloorY + 0.13f, fz + 0.32f), U, 0.06f, 0.06f, charred, cutWood, true, true, 2f, 8);
                Shapes.Log(mb, P(fx + 0.06f, FloorY + 0.2f, fz - 0.3f), P(fx - 0.18f, FloorY + 0.24f, fz + 0.18f), U, 0.055f, 0.055f, Dry(new Color(0.24f, 0.15f, 0.09f)), cutWood, true, true, 2f, 8);
                foreach (int sg in new[] { -1, 1 })
                {
                    Shapes.Cyl(mb, P(fx - 0.22f, FloorY + 0.06f, fz + sg * 0.3f), P(fx - 0.22f, FloorY + 0.3f, fz + sg * 0.3f), 0.018f, 0.018f, iron, 6);
                    Shapes.Ball(mb, P(fx - 0.22f, FloorY + 0.32f, fz + sg * 0.3f), 0.03f, brass, 6, 3);
                    Shapes.Cyl(mb, P(fx - 0.22f, FloorY + 0.07f, fz + sg * 0.3f), P(fx + 0.12f, FloorY + 0.07f, fz + sg * 0.3f), 0.015f, 0.015f, iron, 4);
                }
                // The fire itself (2026-12-21; it was three glowing boxes: an orange one, a yellow one and a slab of "embers",
                // each twinkling as one bulb): flames standing along the top log, the tallest in the middle, their tips drawn
                // a little up the flue, over a bed of small coals that breathe out of step (pieces of their own: FitCabinFire)
                for (int fk = 0; fk < 7; fk++)
                {
                    float fAlong = fz - 0.27f + 0.09f * fk + FR(-0.02f, 0.02f), fTall = FR(0.24f, 0.4f) * (1f - 0.4f * Mathf.Abs(fk - 3) / 3f);
                    AddFlame(blaze.flames, P(fx - 0.05f + FR(-0.04f, 0.03f), FloorY + 0.19f + FR(0f, 0.04f), fAlong), fTall, FR(0.045f, 0.07f), turn * new Vector3(FR(0f, 0.03f), 0f, FR(-0.025f, 0.025f)), FR(0f, 1f));
                }
                for (int ck = 0; ck < 16; ck++)
                {
                    float fHeat = FR(0f, 1f);
                    AddGlow(blaze.coals, P(fx - 0.06f + FR(-0.13f, 0.1f), FloorY + 0.075f + FR(0f, 0.03f), fz + FR(-0.28f, 0.28f)), new Vector3(FR(0.03f, 0.06f), FR(0.02f, 0.035f), FR(0.03f, 0.07f)), yaw + FR(0f, 90f),
                        Color.Lerp(new Color(0.9f, 0.16f, 0.03f), new Color(1f, 0.55f, 0.14f), fHeat), FR(0f, 1f));
                }
            }
            for (int k = 0; k < 3; k++)      // stockings on the mantel, each with a cuff, a stripe and a foot
            {
                float z = fz - 0.5f + k * 0.5f, xs = fx - 0.44f;
                Color sc = Dry(k == 1 ? green : red), band = Dry(k == 1 ? red : white);
                Bev(xs, FloorY + 0.92f, z, 0.04f, 0.26f, 0.13f, sc);
                Bev(xs, FloorY + 0.86f, z + 0.045f, 0.04f, 0.1f, 0.22f, sc, 0.02f);
                Bev(xs, FloorY + 1.01f, z, 0.045f, 0.035f, 0.135f, band);
                Bev(xs, FloorY + 1.16f, z, 0.055f, 0.08f, 0.16f, Dry(white), 0.02f);
                Shapes.Torus(mb, P(xs + 0.01f, FloorY + 1.25f, z), X, 0.015f, 0.004f, brass, 8, 3);
            }
            {
                // a garland along the mantel with berries, two candles in brass holders
                var line = new Vector3[18]; var radii = new float[18];
                for (int k = 0; k < 18; k++)
                {
                    float t = k / 17f;
                    line[k] = P(fx - 0.33f, FloorY + 1.39f - (t < 0.06f || t > 0.94f ? 0.12f : 0f) + Mathf.Sin(t * 19f) * 0.01f, fz - 0.82f + t * 1.64f);
                    radii[k] = R(0.04f, 0.055f);
                }
                Creature.Tube(mb, line, radii, t => Dry(Shapes.Shade(green, 0.8f + 0.35f * Mathf.Abs(Mathf.Sin(t * 33f)))), 6);
                for (int k = 1; k < 17; k += 3) Shapes.Ball(mb, line[k] + P(-0.04f, 0.03f, 0f) - P(0f, 0f, 0f), 0.02f, Dry(red), 6, 3);
                foreach (float zc in new[] { fz - 0.55f, fz + 0.55f })
                {
                    Shapes.Cyl(mb, P(fx - 0.2f, FloorY + 1.35f, zc), P(fx - 0.2f, FloorY + 1.38f, zc), 0.05f, 0.04f, brass, 10);
                    Shapes.Cyl(mb, P(fx - 0.2f, FloorY + 1.38f, zc), P(fx - 0.2f, FloorY + 1.6f, zc), 0.025f, 0.025f, Dry(white), 8);
                    AddFlame(blaze.candles, P(fx - 0.2f, FloorY + 1.605f, zc), 0.065f, 0.013f, Vector3.zero, zc > fz ? 0.3f : 0.8f, 2);      // (a flame on its wick: it was a glowing box)
                }
                // a wreath on the chimney breast, a set of fire irons and a basket of logs
                if (flueTop - FloorY > 2.3f)
                {
                    Vector3 wc = P(fx - 0.24f, FloorY + 1.85f, fz);
                    Shapes.Torus(mb, wc, -X, 0.15f, 0.045f, Dry(Shapes.Shade(green, 0.9f)), 14, 5);
                    for (int k = 0; k < 6; k++) { float a = k * 1.047f; Shapes.Ball(mb, wc + (Z * Mathf.Cos(a) + U * Mathf.Sin(a)) * 0.16f - X * 0.04f, 0.017f, Dry(red), 6, 3); }
                    Shapes.Ball(mb, wc - U * 0.15f - X * 0.05f, 0.03f, Dry(red), 6, 3);
                }
                Vector3 stand = P(fx - 0.42f, FloorY, fz + 0.98f);
                Shapes.Cyl(mb, stand, stand + U * 0.02f, 0.1f, 0.1f, iron, 8);
                Shapes.Cyl(mb, stand, stand + U * 0.72f, 0.012f, 0.012f, iron, 5);
                Shapes.Ball(mb, stand + U * 0.74f, 0.025f, brass, 6, 3);
                for (int k = 0; k < 3; k++)
                {
                    float a = k * 2.094f;
                    Vector3 off = (X * Mathf.Cos(a) + Z * Mathf.Sin(a)) * 0.05f;
                    Shapes.Cyl(mb, stand + U * 0.66f + off, stand + U * 0.1f + off * 1.3f, 0.008f, 0.008f, iron, 4);
                }
                bool basket = new Vector2(fx - 0.42f - cx, fz - 1.0f - cz).magnitude > 0.95f;      // (not in the tree's boughs)
                if (basket) Bev(fx - 0.42f, FloorY, fz - 1.0f, 0.38f, 0.26f, 0.3f, Dry(new Color(0.45f, 0.32f, 0.18f)), 0.02f);
                for (int k = 0; basket && k < 4; k++)
                {
                    float r = R(0.045f, 0.06f);
                    Shapes.LogEnd(mb, P(fx - 0.42f + (k - 1.5f) * 0.085f, FloorY + 0.3f, fz - 1.0f - 0.16f), -Z, a => (X * Mathf.Cos(a) + U * Mathf.Sin(a)) * r, Dry(Shapes.Shade(logs, 0.8f)), cutWood, 7);
                    Shapes.Cyl(mb, P(fx - 0.42f + (k - 1.5f) * 0.085f, FloorY + 0.3f, fz - 1.16f), P(fx - 0.42f + (k - 1.5f) * 0.085f, FloorY + 0.3f, fz - 0.84f), r, r, Dry(Shapes.Shade(logs, 0.8f)), 7, false, false);
                }
            }
            // ---- inside: a braided rug before the fire, an armchair beside it ----
            {
                Vector3 rc = P(fx - 1.35f, FloorY + 0.006f, fz);
                Color[] bands = { Dry(new Color(0.55f, 0.1f, 0.1f)), Dry(new Color(0.85f, 0.75f, 0.55f)), Dry(new Color(0.2f, 0.35f, 0.22f)), Dry(new Color(0.6f, 0.14f, 0.12f)), Dry(new Color(0.75f, 0.65f, 0.45f)), Dry(new Color(0.4f, 0.08f, 0.08f)) };
                Shapes.Surface(mb, (u, v) => rc + (X * (Mathf.Cos(2f * Mathf.PI * v) * 0.72f) + Z * (Mathf.Sin(2f * Mathf.PI * v) * 0.92f)) * u, 5, 20,
                    (u, v) => bands[Mathf.Min(5, Mathf.RoundToInt(u * 5f))], (u, v) => rc - U);
            }
            float ax = Mathf.Max(inL + 1.2f, fx - 1.5f), az = Mathf.Min(inF - 0.9f, fz + 1.55f);
            Solid(ax, FloorY, az, 0.75f, 0.42f, 0.7f, 200f);
            inside.seats.Add((P(ax, FloorY + 0.42f, az), yaw + 200f, 0, 0.075f));
            {
                var cloth = Dry(new Color(0.16f, 0.3f, 0.2f));
                Quaternion cr = Q(200f);
                Vector3 C(float x, float y, float z) => P(ax, FloorY, az) + cr * new Vector3(x, y, z);
                foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                    Shapes.Cyl(mb, C(sx * 0.32f, 0f, sz * 0.28f), C(sx * 0.32f, 0.08f, sz * 0.28f), 0.025f, 0.03f, Dry(Shapes.Shade(logs, 0.6f)), 6);
                Shapes.Bevel(mb, C(0f, 0.2f, 0f), new Vector3(0.76f, 0.24f, 0.7f), 0.04f, cloth, cr);
                Shapes.Bevel(mb, C(0f, 0.37f, 0.04f), new Vector3(0.56f, 0.1f, 0.6f), 0.04f, Shapes.Shade(cloth, 1.12f), cr);
                Quaternion lean = cr * Quaternion.Euler(-10f, 0f, 0f);
                Shapes.Bevel(mb, C(0f, 0.66f, -0.28f), new Vector3(0.76f, 0.62f, 0.15f), 0.05f, cloth, lean);
                Shapes.Bevel(mb, C(0f, 0.67f, -0.19f), new Vector3(0.54f, 0.46f, 0.1f), 0.045f, Shapes.Shade(cloth, 1.1f), lean);
                foreach (int sx in new[] { -1, 1 })
                {
                    Shapes.Bevel(mb, C(sx * 0.33f, 0.32f, 0.02f), new Vector3(0.1f, 0.36f, 0.64f), 0.03f, cloth, cr);
                    Shapes.Cyl(mb, C(sx * 0.33f, 0.52f, -0.3f), C(sx * 0.33f, 0.52f, 0.34f), 0.07f, 0.07f, Shapes.Shade(cloth, 1.05f), 10);
                }
                var plaid = Dry(new Color(0.62f, 0.12f, 0.12f));
                Shapes.Bevel(mb, C(0.12f, 0.98f, -0.33f), new Vector3(0.42f, 0.04f, 0.18f), 0.015f, plaid, lean);
                Shapes.Bevel(mb, C(0.12f, 0.8f, -0.4f), new Vector3(0.42f, 0.34f, 0.025f), 0.01f, plaid, lean);
                for (int k = 0; k < 3; k++) Shapes.Bevel(mb, C(0.12f, 0.7f + k * 0.1f, -0.414f), new Vector3(0.42f, 0.02f, 0.003f), 0f, Dry(new Color(0.15f, 0.25f, 0.12f)), lean);
            }
            // ---- inside: the bed in the back left corner, logs, a patchwork quilt, pillows ----
            float bx = inL + 0.62f, bz = inB + 1.08f;
            Solid(bx, FloorY, bz, 1.1f, 0.34f, 2.05f);
            {
                var bedWood = Dry(Shapes.Shade(logs, 0.95f));
                foreach (int sx in new[] { -1, 1 })
                    foreach (int sz in new[] { -1, 1 })
                    {
                        float tall = sz < 0 ? 1.05f : 0.62f;
                        Shapes.Cyl(mb, P(bx + sx * 0.5f, FloorY, bz + sz * 0.97f), P(bx + sx * 0.5f, FloorY + tall, bz + sz * 0.97f), 0.055f, 0.05f, bedWood, 8);
                        Shapes.Ball(mb, P(bx + sx * 0.5f, FloorY + tall + 0.02f, bz + sz * 0.97f), 0.055f, bedWood, 8, 4);
                    }
                foreach (int sx in new[] { -1, 1 })
                    Shapes.Log(mb, P(bx + sx * 0.5f, FloorY + 0.22f, bz - 0.93f), P(bx + sx * 0.5f, FloorY + 0.22f, bz + 0.93f), U, 0.07f, 0.045f, bedWood, cutWood, false, false, 2f, 8);
                foreach (float y in new[] { 0.42f, 0.63f, 0.84f })
                    Shapes.Log(mb, P(bx - 0.46f, FloorY + y, bz - 0.97f), P(bx + 0.46f, FloorY + y, bz - 0.97f), U, 0.08f, 0.045f, Dry(Shapes.Shade(logs, R(0.85f, 1.05f))), cutWood, false, false, 2f, 8);
                Shapes.Log(mb, P(bx - 0.46f, FloorY + 0.42f, bz + 0.97f), P(bx + 0.46f, FloorY + 0.42f, bz + 0.97f), U, 0.07f, 0.045f, bedWood, cutWood, false, false, 2f, 8);
                Shapes.Bevel(mb, P(bx, FloorY + 0.33f, bz), new Vector3(0.94f, 0.18f, 1.86f), 0.05f, Dry(new Color(0.9f, 0.88f, 0.82f)), turn);
                Color[] patches = { Dry(new Color(0.7f, 0.12f, 0.1f)), Dry(new Color(0.18f, 0.36f, 0.22f)), Dry(new Color(0.88f, 0.82f, 0.68f)), Dry(new Color(0.48f, 0.08f, 0.1f)), Dry(new Color(0.8f, 0.62f, 0.25f)), Dry(new Color(0.22f, 0.3f, 0.5f)) };
                float q0 = bz - 0.42f, q1 = bz + 0.95f, qx = 0.5f, qy = FloorY + 0.43f;
                for (int i = 0; i < 4; i++)
                    for (int j = 0; j < 6; j++)
                    {
                        float x0 = bx - qx + i * (2f * qx / 4f), x1 = x0 + 2f * qx / 4f, z0 = q0 + j * (q1 - q0) / 6f, z1 = z0 + (q1 - q0) / 6f;
                        Color c = patches[(i * 7 + j * 3 + seed) % patches.Length];
                        Creature.SQuad(mb, P(x0, qy, z0), P(x1, qy, z0), P(x1, qy, z1), P(x0, qy, z1), U, U, U, U, c, c, c, c);
                    }
                Color drop = patches[seed % 2 == 0 ? 0 : 1];
                foreach (int sx in new[] { -1, 1 })
                {
                    Vector3 n = X * sx;
                    Creature.SQuad(mb, P(bx + sx * qx, qy, q0), P(bx + sx * qx, qy, q1), P(bx + sx * (qx + 0.01f), FloorY + 0.27f, q1), P(bx + sx * (qx + 0.01f), FloorY + 0.27f, q0), n, n, n, n, drop, drop, drop, drop);
                }
                Creature.SQuad(mb, P(bx - qx, qy, q1), P(bx + qx, qy, q1), P(bx + qx, FloorY + 0.27f, q1 + 0.01f), P(bx - qx, FloorY + 0.27f, q1 + 0.01f), Z, Z, Z, Z, drop, drop, drop, drop);
                Shapes.Bevel(mb, P(bx, qy + 0.012f, q0 + 0.05f), new Vector3(1.0f, 0.025f, 0.14f), 0.008f, Dry(white), turn);
                Shapes.Bevel(mb, P(bx, FloorY + 0.49f, bz - 0.7f), new Vector3(0.66f, 0.13f, 0.34f), 0.055f, Dry(white), turn * Quaternion.Euler(-12f, 0f, 0f));
                // a shelf over it: books, a jar, a little snowman
                Bev(inL + 0.13f, FloorY + 1.5f, bz, 0.24f, 0.04f, 1.3f, Dry(Shapes.Shade(logs, 0.7f)), 0.008f);
                foreach (float z in new[] { bz - 0.5f, bz + 0.5f })
                    Shapes.Beam(mb, P(inL + 0.01f, FloorY + 1.3f, z), P(inL + 0.22f, FloorY + 1.49f, z), Z, 0.03f, 0.04f, Dry(Shapes.Shade(logs, 0.6f)));
                Color[] spines = { Dry(new Color(0.55f, 0.1f, 0.1f)), Dry(new Color(0.15f, 0.3f, 0.2f)), Dry(new Color(0.2f, 0.25f, 0.45f)), Dry(new Color(0.45f, 0.3f, 0.15f)), Dry(new Color(0.8f, 0.72f, 0.55f)), Dry(new Color(0.35f, 0.08f, 0.1f)) };
                float bkz = bz - 0.6f;
                for (int k = 0; k < 9; k++)
                {
                    float th = R(0.03f, 0.06f), hb = R(0.17f, 0.25f);
                    bool leans = k >= 7;
                    Shapes.Bevel(mb, P(inL + 0.13f, FloorY + 1.54f + hb / 2f - (leans ? 0.02f : 0f), bkz + th / 2f + (leans ? 0.03f : 0f)), new Vector3(0.15f, hb, th), 0f, spines[(k + seed) % spines.Length], turn * Quaternion.Euler(leans ? 16f : 0f, 0f, 0f));
                    bkz += th + 0.004f + (leans ? 0.03f : 0f);
                }
                Shapes.Cyl(mb, P(inL + 0.13f, FloorY + 1.54f, bz + 0.05f), P(inL + 0.13f, FloorY + 1.67f, bz + 0.05f), 0.05f, 0.05f, Dry(new Color(0.75f, 0.82f, 0.85f)), 10);
                Shapes.Cyl(mb, P(inL + 0.13f, FloorY + 1.67f, bz + 0.05f), P(inL + 0.13f, FloorY + 1.69f, bz + 0.05f), 0.055f, 0.055f, Dry(red), 10);
                Vector3 sm = P(inL + 0.13f, FloorY + 1.54f, bz + 0.32f);
                Shapes.Ball(mb, sm + U * 0.075f, 0.075f, Dry(white), 10, 6); Shapes.Ball(mb, sm + U * 0.19f, 0.052f, Dry(white), 10, 6);
                Shapes.Cyl(mb, sm + U * 0.235f, sm + U * 0.3f, 0.035f, 0.035f, Dry(new Color(0.08f, 0.08f, 0.08f)), 8);
                Shapes.Cyl(mb, sm + U * 0.235f, sm + U * 0.243f, 0.055f, 0.055f, Dry(new Color(0.08f, 0.08f, 0.08f)), 8);
                Shapes.Cyl(mb, sm + U * 0.19f + X * 0.045f, sm + U * 0.19f + X * 0.1f, 0.012f, 0f, Dry(new Color(0.95f, 0.45f, 0.1f)), 6);
                Shapes.Torus(mb, sm + U * 0.145f, U, 0.045f, 0.012f, Dry(red), 10, 4);
            }
            // ---- inside: the table and two stools, towards the front left, clear of the door ----
            float tx = Mathf.Min(doorX + 1.9f, inR - 2.2f), tz = inF - 1.3f;
            if (w < 6.2f) { tx = inL + 1.0f; tz = 0.35f; }
            for (int k = -1; k <= 1; k++)
                Bev(tx, FloorY + 0.7f, tz + k * 0.25f, 1.1f, 0.06f, 0.24f, Shapes.Shade(wood, R(0.92f, 1.08f)), 0.008f);
            Bev(tx, FloorY + 0.6f, tz, 0.96f, 0.1f, 0.62f, Shapes.Shade(wood, 0.8f), 0.01f);
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
            {
                Shapes.Cyl(mb, P(tx + sx * 0.46f, FloorY, tz + sz * 0.29f), P(tx + sx * 0.46f, FloorY + 0.6f, tz + sz * 0.29f), 0.032f, 0.042f, wood, 8);
                Shapes.Torus(mb, P(tx + sx * 0.46f, FloorY + 0.18f, tz + sz * 0.29f), U, 0.036f, 0.012f, Shapes.Shade(wood, 0.9f), 8, 4);
            }
            Solid(tx, FloorY, tz, 1.1f, 0.76f, 0.75f);
            Bev(tx, FloorY + 0.76f, tz, 0.42f, 0.006f, 0.86f, Dry(red));
            foreach (int sx in new[] { -1, 1 }) Bev(tx + sx * 0.17f, FloorY + 0.766f, tz, 0.025f, 0.002f, 0.86f, Dry(white));
            Shapes.Cyl(mb, P(tx - 0.25f, FloorY + 0.766f, tz), P(tx - 0.25f, FloorY + 0.778f, tz), 0.13f, 0.14f, Dry(white), 14);
            Shapes.Cyl(mb, P(tx - 0.25f, FloorY + 0.778f, tz), P(tx - 0.25f, FloorY + 0.779f, tz), 0.08f, 0.08f, Dry(new Color(0.85f, 0.83f, 0.78f)), 12);
            Shapes.Cyl(mb, P(tx + 0.3f, FloorY + 0.766f, tz + 0.12f), P(tx + 0.3f, FloorY + 0.866f, tz + 0.12f), 0.045f, 0.045f, Dry(red), 10, true, true, Dry(new Color(0.3f, 0.15f, 0.08f)));
            Shapes.Torus(mb, P(tx + 0.35f, FloorY + 0.815f, tz + 0.12f), Z, 0.028f, 0.008f, Dry(red), 8, 4, -1.6f, 1.6f);
            Bev(tx + 0.3f, FloorY + 0.766f, tz - 0.2f, 0.26f, 0.02f, 0.16f, Dry(new Color(0.6f, 0.45f, 0.28f)), 0.006f);
            Creature.Ellipsoid(mb, P(tx + 0.3f, FloorY + 0.82f, tz - 0.2f), new Vector3(0.1f, 0.05f, 0.06f), turn, q => Dry(new Color(0.72f, 0.48f, 0.22f)), 10, 6);
            Shapes.Cyl(mb, P(tx + 0.05f, FloorY + 0.766f, tz - 0.2f), P(tx + 0.05f, FloorY + 0.786f, tz - 0.2f), 0.055f, 0.045f, brass, 10);
            Shapes.Cyl(mb, P(tx + 0.05f, FloorY + 0.786f, tz - 0.2f), P(tx + 0.05f, FloorY + 0.99f, tz - 0.2f), 0.027f, 0.027f, Dry(white), 8);
            AddFlame(blaze.candles, P(tx + 0.05f, FloorY + 0.985f, tz - 0.2f), 0.065f, 0.013f, Vector3.zero, 0.4f, 2);      // (the table candle's flame: it was a glowing box)
            foreach (int sg in new[] { -1, 1 })
            {
                float sx = tx + sg * 0.95f;
                Shapes.Cyl(mb, P(sx, FloorY + 0.405f, tz), P(sx, FloorY + 0.45f, tz), 0.19f, 0.19f, wood, 14);
                for (int k = 0; k < 3; k++)
                {
                    float a = k * 2.094f + 0.5f;
                    Vector3 off = X * Mathf.Cos(a) + Z * Mathf.Sin(a);
                    Shapes.Cyl(mb, P(sx, FloorY + 0.405f, tz) + off * 0.1f, P(sx, FloorY, tz) + off * 0.17f, 0.022f, 0.025f, Shapes.Shade(wood, 0.85f), 6);
                }
                Solid(sx, FloorY, tz, 0.36f, 0.45f, 0.36f);
                inside.seats.Add((P(sx, FloorY + 0.45f, tz), yaw - sg * 90f, sg < 0 ? 12 : 13, 0f));
            }
            // ---- inside: the Christmas tree in the back right corner, tinsel, baubles, presents round its foot ----
            {
                Shapes.Cyl(mb, P(cx, FloorY, cz), P(cx, FloorY + 0.24f, cz), 0.17f, 0.2f, Dry(new Color(0.62f, 0.1f, 0.1f)), 14, false, true, Dry(new Color(0.3f, 0.2f, 0.12f)));
                Shapes.Torus(mb, P(cx, FloorY + 0.24f, cz), U, 0.2f, 0.014f, brass, 14, 4);
                Shapes.Cyl(mb, P(cx, FloorY + 0.2f, cz), P(cx, FloorY + 1.6f, cz), 0.045f, 0.03f, Dry(new Color(0.3f, 0.2f, 0.12f)), 6);
                float[] tiers = { 0.62f, 0.5f, 0.38f, 0.26f, 0.14f };
                for (int k = 0; k < tiers.Length; k++)
                {
                    float yb = FloorY + 0.3f + k * 0.3f, yt = yb + 0.42f, rk = tiers[k], spin = R(0f, 6.28f);
                    Vector3 top = P(cx, yt, cz), axis = P(cx, yb + 0.1f, cz);
                    float Rim(float v) => rk * (1f + 0.13f * Mathf.Pow(Mathf.Abs(Mathf.Sin(v * Mathf.PI * 2f * 5.5f + spin)), 0.6f));
                    Vector3 Out2(float v) => X * Mathf.Cos(v * 2f * Mathf.PI + spin) + Z * Mathf.Sin(v * 2f * Mathf.PI + spin);
                    Shapes.Surface(mb, (u, v) => top + Out2(v) * (Rim(v) * u) + U * (-(yt - yb) * u - 0.06f * u * u),
                        2, 22, (u, v) => Dry(Shapes.Mix(Shapes.Shade(green, 0.7f), Shapes.Shade(green, 1.2f), u)), (u, v) => axis - U * 0.3f);
                    Shapes.Surface(mb, (u, v) => P(cx, yb + 0.1f, cz) + Out2(v) * (Rim(v) * u) - U * (0.16f * u),
                        1, 22, (u, v) => Dry(Shapes.Shade(green, 0.5f)), (u, v) => P(cx, yb + 0.5f, cz));
                }
                var tinsel = new Vector3[44]; var tr = new float[44];
                for (int k = 0; k < 44; k++)
                {
                    float t = k / 43f, y = FloorY + 0.35f + t * 1.35f, rr = 0.58f * (1f - t) + 0.08f, a = t * 3.6f * 2f * Mathf.PI;
                    tinsel[k] = P(cx + Mathf.Cos(a) * rr, y, cz + Mathf.Sin(a) * rr);
                    tr[k] = 0.014f;
                }
                Creature.Tube(mb, tinsel, tr, t => Dry(new Color(1f, 0.82f, 0.35f)), 4);
                Color[] baubleColours = { Dry(red), Dry(gold), Dry(new Color(0.85f, 0.88f, 0.92f)), Dry(new Color(0.2f, 0.35f, 0.85f)), Dry(new Color(0.7f, 0.12f, 0.45f)) };
                for (int k = 0; k < tiers.Length; k++)
                {
                    float y = FloorY + 0.3f + k * 0.3f;      // (the tier's foot: its tips hang 6 cm below)
                    for (int j = 0; j < 5; j++)
                    {
                        float a = j * 1.2566f + k * 0.7f;
                        if ((j + k) % 2 == 0)
                        {
                            Vector3 at = P(cx + Mathf.Cos(a) * tiers[k] * 0.9f, y - 0.11f, cz + Mathf.Sin(a) * tiers[k] * 0.9f);
                            Shapes.Ball(mb, at, 0.045f, baubleColours[(j + k * 2) % baubleColours.Length], 7, 4);
                            Shapes.Cyl(mb, at + U * 0.04f, at + U * 0.07f, 0.012f, 0.012f, brass, 5);
                        }
                        else AddBulb(glow, P(cx + Mathf.Cos(a) * tiers[k] * 0.98f, y - 0.05f, cz + Mathf.Sin(a) * tiers[k] * 0.98f), 0.027f, bulbs[(j + k) % 4], (j * 0.3f + k * 0.17f) % 1f);      // (lights-atmosphere) a bulb, not a glowing box
                    }
                }
                AddStar(mb, P(cx, FloorY + 0.3f + tiers.Length * 0.3f + 0.12f, cz), 0.13f, 0.04f, Dry(gold));
                (float x, float z, float s, Color c)[] gifts = { (-0.75f, 0.15f, 0.3f, red), (-0.55f, 0.6f, 0.24f, new Color(0.2f, 0.35f, 0.7f)), (0.05f, 0.8f, 0.34f, green), (-0.95f, 0.65f, 0.2f, gold) };
                foreach (var gift in gifts)
                {
                    Quaternion gr = Q(gift.x * 40f);
                    Color band = Dry(gift.c == gold ? red : gold);
                    Vector3 gc = P(cx + gift.x, FloorY + gift.s * 0.4f, cz + gift.z);
                    Shapes.Bevel(mb, gc, new Vector3(gift.s, gift.s * 0.8f, gift.s), 0.012f, Dry(gift.c), gr);
                    Shapes.Bevel(mb, gc, new Vector3(gift.s + 0.008f, gift.s * 0.8f + 0.008f, gift.s * 0.16f), 0f, band, gr);
                    Shapes.Bevel(mb, gc, new Vector3(gift.s * 0.16f, gift.s * 0.8f + 0.008f, gift.s + 0.008f), 0f, band, gr);
                    Vector3 knot = gc + U * (gift.s * 0.4f + 0.01f);
                    foreach (int sg in new[] { -1, 1 })
                        Shapes.Torus(mb, knot + gr * new Vector3(sg * 0.035f, 0.015f, 0f), gr * new Vector3(0f, 0.3f, 1f), 0.032f, 0.009f, band, 7, 3);
                    Shapes.Ball(mb, knot, 0.017f, band, 6, 3);
                }
            }
            Solid(cx, FloorY, cz, 0.7f, 1.7f, 0.7f);
            // ---- inside: a garland with red bows along the back wall, a picture under it, snowshoes on the left wall ----
            {
                int swags = Mathf.Max(2, Mathf.RoundToInt(w / 1.8f));
                int pts = Mathf.Max(12, Mathf.RoundToInt((inR - inL) / 0.12f));
                var line = new Vector3[pts + 1]; var radii = new float[pts + 1];
                for (int k = 0; k <= pts; k++)
                {
                    float u = (float)k / pts, x = Mathf.Lerp(inL + 0.15f, inR - 0.15f, u);
                    float sag = Mathf.Abs(Mathf.Sin(u * Mathf.PI * swags)) * 0.22f;
                    line[k] = P(x, FloorY + 2.05f - sag, inB + 0.08f);
                    radii[k] = R(0.05f, 0.07f);
                }
                Creature.Tube(mb, line, radii, t => Dry(Shapes.Shade(green, 0.8f + 0.3f * Mathf.Abs(Mathf.Sin(t * 61f)))), 6);
                for (int s = 0; s <= swags; s++)
                {
                    Vector3 at = P(Mathf.Lerp(inL + 0.15f, inR - 0.15f, (float)s / swags), FloorY + 2.05f, inB + 0.14f);
                    foreach (int sg in new[] { -1, 1 }) Shapes.Torus(mb, at + X * (sg * 0.04f), (Z + X * sg * 0.3f).normalized, 0.035f, 0.011f, Dry(red), 7, 3);
                    Shapes.Ball(mb, at, 0.02f, Dry(red), 6, 3);
                }
                // the picture: a framed painting of snowy mountains and firs, between the bed and the tree
                float px0 = bx + 0.62f, px1 = cx - 0.95f;
                if (px1 - px0 > 0.85f)
                {
                    float pxm = (px0 + px1) / 2f, py = FloorY + 1.45f, pz = inB + 0.02f;
                    foreach (int sg in new[] { -1, 1 })
                    {
                        Shapes.Bevel(mb, P(pxm + sg * 0.36f, py, pz + 0.02f), new Vector3(0.06f, 0.58f, 0.04f), 0.01f, Dry(new Color(0.5f, 0.36f, 0.16f)), turn);
                        Shapes.Bevel(mb, P(pxm, py + sg * 0.26f, pz + 0.02f), new Vector3(0.78f, 0.06f, 0.04f), 0.01f, Dry(new Color(0.5f, 0.36f, 0.16f)), turn);
                    }
                    Vector3 n = Z; float cz2 = pz + 0.015f;
                    Color sky = Dry(new Color(0.55f, 0.68f, 0.85f)), snow2 = Dry(new Color(0.92f, 0.93f, 0.96f)), rock = Dry(new Color(0.55f, 0.58f, 0.66f)), fir = Dry(new Color(0.12f, 0.3f, 0.18f));
                    Creature.SQuad(mb, P(pxm - 0.33f, py - 0.23f, cz2), P(pxm + 0.33f, py - 0.23f, cz2), P(pxm + 0.33f, py + 0.23f, cz2), P(pxm - 0.33f, py + 0.23f, cz2), n, n, n, n, sky, sky, sky, sky);
                    Creature.SQuad(mb, P(pxm - 0.33f, py - 0.1f, cz2 + 0.002f), P(pxm + 0.1f, py - 0.1f, cz2 + 0.002f), P(pxm - 0.1f, py + 0.17f, cz2 + 0.002f), P(pxm - 0.1f, py + 0.17f, cz2 + 0.002f), n, n, n, n, rock, rock, snow2, snow2);
                    Creature.SQuad(mb, P(pxm - 0.05f, py - 0.1f, cz2 + 0.003f), P(pxm + 0.33f, py - 0.1f, cz2 + 0.003f), P(pxm + 0.18f, py + 0.1f, cz2 + 0.003f), P(pxm + 0.18f, py + 0.1f, cz2 + 0.003f), n, n, n, n, rock, rock, snow2, snow2);
                    Creature.SQuad(mb, P(pxm - 0.33f, py - 0.23f, cz2 + 0.004f), P(pxm + 0.33f, py - 0.23f, cz2 + 0.004f), P(pxm + 0.33f, py - 0.1f, cz2 + 0.004f), P(pxm - 0.33f, py - 0.1f, cz2 + 0.004f), n, n, n, n, snow2, snow2, snow2, snow2);
                    foreach (float fxp in new[] { -0.22f, -0.12f, 0.15f, 0.24f })
                        Creature.SQuad(mb, P(pxm + fxp - 0.04f, py - 0.17f, cz2 + 0.005f), P(pxm + fxp + 0.04f, py - 0.17f, cz2 + 0.005f), P(pxm + fxp, py - 0.04f, cz2 + 0.005f), P(pxm + fxp, py - 0.04f, cz2 + 0.005f), n, n, n, n, fir, fir, fir, fir);
                }
                // snowshoes, crossed, on the left wall between its window and the front corner
                float s0 = leftZ + 0.7f, s1 = inF - 0.1f;
                if (s1 - s0 > 0.7f)
                {
                    float sz = (s0 + s1) / 2f, sy = FloorY + 1.45f, sxw = inL + 0.04f;
                    foreach (int sg in new[] { -1, 1 })
                    {
                        float a = sg * 0.32f;
                        Vector3 ax2 = U * Mathf.Cos(a) + Z * Mathf.Sin(a), side = Vector3.Cross(X, ax2).normalized;
                        Vector3 sc = P(sxw, sy, sz);
                        var ring = new Vector3[25]; var rr = new float[25];
                        for (int k = 0; k <= 24; k++)
                        {
                            float th = 2f * Mathf.PI * k / 24f, lx = Mathf.Cos(th) * 0.13f, ly = Mathf.Sin(th) * 0.34f;
                            if (ly < 0f) lx *= 1f + ly * 1.3f;      // drawn to a tail at the foot
                            ring[k] = sc + side * lx + ax2 * ly + X * (0.015f + sg * 0.012f);
                            rr[k] = 0.011f;
                        }
                        Creature.Tube(mb, ring, rr, t => Dry(new Color(0.55f, 0.4f, 0.22f)), 5);
                        for (int k = -2; k <= 2; k++)
                        {
                            float hl = 0.13f * Mathf.Sqrt(Mathf.Max(0f, 1f - (k * 0.1f / 0.34f) * (k * 0.1f / 0.34f))) * (k < 0 ? 1f + k * 0.1f * 1.3f : 1f);
                            Shapes.Beam(mb, sc + ax2 * (k * 0.1f) - side * hl + X * (0.012f + sg * 0.012f), sc + ax2 * (k * 0.1f) + side * hl + X * (0.012f + sg * 0.012f), X, 0.008f, 0.004f, Dry(new Color(0.35f, 0.22f, 0.12f)));
                        }
                        Shapes.Bevel(mb, sc + X * (0.03f + sg * 0.012f) + ax2 * 0.04f, new Vector3(0.12f, 0.08f, 0.02f), 0.006f, Dry(new Color(0.2f, 0.14f, 0.1f)), Quaternion.LookRotation(X, ax2));
                    }
                }
            }

            // bigger houses (the lodge): a long table with benches down the middle, two more lamps along the longer way
            if (w > 9f || d > 11f)
            {
                if (w >= d) { inside.more.Add(P(-w * 0.3f, wallH - 0.5f, 0f)); inside.more.Add(P(w * 0.3f, wallH - 0.5f, 0f)); }
                else { inside.more.Add(P(0f, wallH - 0.5f, -d * 0.3f)); inside.more.Add(P(0f, wallH - 0.5f, d * 0.3f)); }
                float lz = Mathf.Min(0f, inF - 4.5f) - (d > 11f ? 1.5f : 0f), ll = Mathf.Min(4.5f, w - 5f);
                for (int k = -1; k <= 1; k++) Bev(-0.5f, FloorY + 0.7f, lz + k * 0.3f, ll, 0.07f, 0.29f, Shapes.Shade(wood, R(0.92f, 1.08f)), 0.008f);
                Solid(-0.5f, FloorY, lz, ll, 0.77f, 0.9f);
                foreach (int sx in new[] { -1, 1 })
                {
                    Bev(-0.5f + sx * (ll / 2f - 0.2f), FloorY, lz, 0.1f, 0.7f, 0.12f, wood, 0.01f);
                    Bev(-0.5f + sx * (ll / 2f - 0.2f), FloorY, lz, 0.12f, 0.08f, 0.72f, wood, 0.01f);
                    Shapes.Beam(mb, P(-0.5f + sx * (ll / 2f - 0.2f), FloorY + 0.1f, lz - 0.3f), P(-0.5f + sx * (ll / 2f - 0.2f), FloorY + 0.66f, lz + 0.3f), X, 0.06f, 0.06f, Shapes.Shade(wood, 0.85f));
                }
                Bev(-0.5f, FloorY + 0.25f, lz, ll - 0.4f, 0.08f, 0.08f, Shapes.Shade(wood, 0.85f), 0.01f);
                Bev(-0.5f, FloorY + 0.77f, lz, ll * 0.9f, 0.006f, 0.3f, Dry(red));
                for (int k = 0; k < Mathf.FloorToInt(ll / 0.9f); k++)
                {
                    float x = -0.5f - ll / 2f + 0.45f + k * 0.9f;
                    Shapes.Cyl(mb, P(x, FloorY + 0.776f, lz + 0.3f), P(x, FloorY + 0.788f, lz + 0.3f), 0.12f, 0.13f, Dry(white), 12);
                    Shapes.Cyl(mb, P(x + 0.1f, FloorY + 0.776f, lz - 0.28f), P(x + 0.1f, FloorY + 0.87f, lz - 0.28f), 0.04f, 0.04f, Dry(k % 2 == 0 ? red : green), 8);
                }
                foreach (int sg in new[] { -1, 1 })
                {
                    Bev(-0.5f, FloorY + 0.38f, lz + sg * 0.8f, ll, 0.06f, 0.32f, wood, 0.01f);
                    Solid(-0.5f, FloorY, lz + sg * 0.8f, ll, 0.44f, 0.32f);
                    foreach (int sx in new[] { -1, 1 }) Bev(-0.5f + sx * (ll / 2f - 0.3f), FloorY, lz + sg * 0.8f, 0.1f, 0.38f, 0.28f, Shapes.Shade(wood, 0.88f), 0.01f);
                    for (int k = -1; k <= 1; k++) inside.seats.Add((P(-0.5f + k * ll * 0.3f, FloorY + 0.44f, lz + sg * 0.8f), yaw + (sg > 0 ? 180f : 0f), (k + sg & 1) == 0 ? 12 : 13, 0f));
                }
            }
            // the lanterns where the lamps hang: from a tie beam over them, or from the ridge
            Lantern(inside.lamp, beamOverLamp ? foot.y + wallH - 0.16f : foot.y + ridge - 0.05f);
            foreach (Vector3 more in inside.more) Lantern(more, foot.y + ridge - 0.05f - Mathf.Abs(Vector3.Dot(more - foot, X)) * slope);

            // the woodpile is solid too (added last: everything before it is as it was)
            if (woodpile) Solid(-w / 2f - 0.42f, 0f, (pileZ0 + pileZ1) / 2f, 0.44f, pileH, pileZ1 - pileZ0);

            Debug.Log("[BWM] Cabin " + seed + " (" + Sdk.F(w) + " x " + Sdk.F(d) + "): " + (mb.VertexCount - startVerts) + " vertices");
            return inside;
        }

        // Sample cabins rendered high over the pack's root (a hamlet cabin, the lodge, the lamp house's size), outside from
        // five sides and inside from where the lamp hangs, into previews\Cabin-*.png; then taken away again. Only with
        // BWM_CLOSEUPS and BWM_CABINS set (any pack may call it: the Airfield's build does, being quick)
        public static void CabinCloseUps(PuzzleBuilder b)
        {
            if (string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("BWM_CLOSEUPS")) || string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("BWM_CABINS"))) return;
            Material snowy = b.ShaderMaterial("BWM/Snowy", "Snowy");
            Material glowMat = b.ShaderMaterial("BWM/FairyLight", "Lantern Glow", m => { m.SetFloat("_Twinkle", 0.12f); m.SetFloat("_Glow", 2.2f); m.SetFloat("_Speed", 3.1f); });
            var samples = new (string name, Vector2 size, float yaw, int seed, CabinWindow[] front)[]
            {
                ("Hamlet", new Vector2(7f, 8.5f), 20f, 3, null),
                ("Small", new Vector2(5f, 6.5f), 0f, 6061, null),
                ("Lodge", new Vector2(12f, 18f), 0f, 4401, LodgeFront()),
            };
            foreach (var s in samples)
            {
                var holder = new GameObject("Cabin Sample " + s.name);
                try
                {
                    holder.transform.position = b.Root.transform.position + Vector3.up * 400f;
                    var mb = new MeshBuilder(); var glow = new MeshBuilder();
                    CabinInside inside = AddCabin(mb, glow, Vector3.zero, s.size, s.yaw, s.seed, s.front);
                    AddPorchLamp(mb, glow, Vector3.zero, s.size, s.yaw);
                    foreach (var (part, mat) in new[] { (mb, snowy), (glow, glowMat) })
                    {
                        var go = new GameObject("Part"); go.transform.SetParent(holder.transform, false);
                        go.AddComponent<MeshFilter>().sharedMesh = part.ToMesh();
                        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                    }
                    Preview.CloseUps(holder, "Cabin-" + s.name);
                    Vector3 o = holder.transform.position;
                    Quaternion t = Quaternion.Euler(0f, s.yaw, 0f);
                    Vector3 lamp = o + inside.lamp;
                    float hw = s.size.x / 2f - 0.4f, hd = s.size.y / 2f - 0.4f;
                    Preview.Shot("Cabin-" + s.name + "-in-back", o + t * new Vector3(0f, 1.9f, hd), o + t * new Vector3(0f, 1.0f, -hd), 75f, lamp);
                    Preview.Shot("Cabin-" + s.name + "-in-front", o + t * new Vector3(hw * 0.3f, 1.9f, -hd), o + t * new Vector3(-hw * 0.3f, 1.0f, hd), 75f, lamp);
                    Preview.Shot("Cabin-" + s.name + "-in-fire", o + t * new Vector3(-hw, 1.6f, 0f), o + t * new Vector3(hw, 1.0f, -s.size.y * 0.2f), 75f, lamp);
                    Preview.Shot("Cabin-" + s.name + "-door", o + t * new Vector3(-s.size.x * 0.18f + 1.2f, 1.6f, s.size.y / 2f + 3.2f), o + t * new Vector3(-s.size.x * 0.18f, 2.0f, s.size.y / 2f), 60f);
                }
                finally { Object.DestroyImmediate(holder); }
            }
        }

        // The lodge's front (WinterIslePuzzle's lodge): six tall windows in the log wall, six small ones in the gable
        public static CabinWindow[] LodgeFront()
        {
            var list = new List<CabinWindow>();
            for (int wi = -3; wi <= 3; wi++)
            {
                if (wi == -1) continue;      // the door
                // (the two left of the door stand further left: the doorway is 1.2 m wide at -2.16)
                list.Add(new CabinWindow(wi == -3 ? -5.05f : wi == -2 ? -3.7f : wi * 1.6f, 1.1f, 1.0f, 2.0f));
                list.Add(new CabinWindow(wi * 1.0f, 0.7f, 4.15f, 5.05f));
            }
            return list.ToArray();
        }

        // A lamp on a cabin's front wall beside its door: an iron lantern with four panes and a peaked cap, hung from a
        // bracket with a scroll under it. Returns where its light is (as 'foot' is given), for the caller to make a lamp of
        public static Vector3 AddPorchLamp(MeshBuilder mb, MeshBuilder glow, Vector3 foot, Vector2 size, float yaw)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 at = foot + turn * new Vector3(-size.x * 0.18f + 0.85f, 2.2f, size.y / 2f + 0.22f);
            Vector3 X = turn * Vector3.right, Z = turn * Vector3.forward, U = Vector3.up;
            var iron = new Color(0.12f, 0.12f, 0.13f);
            Vector3 wall = at - Z * 0.19f;
            Shapes.Beam(mb, wall + U * 0.27f, at + U * 0.27f, U, 0.03f, 0.035f, iron, 0.004f);
            Shapes.Bevel(mb, wall + U * 0.2f, new Vector3(0.09f, 0.22f, 0.02f), 0.005f, iron, turn);
            Shapes.Torus(mb, wall + U * 0.17f + Z * 0.08f, X, 0.07f, 0.008f, iron, 10, 4, 0f, Mathf.PI * 1.5f);
            Shapes.Cyl(mb, at + U * 0.27f, at + U * 0.2f, 0.008f, 0.008f, iron, 4, false, false);
            Shapes.Cyl(mb, at + U * 0.12f, at + U * 0.2f, 0.15f, 0.02f, iron, 8, true, false);
            Shapes.Ball(mb, at + U * 0.215f, 0.02f, iron, 6, 3);
            Shapes.Bevel(mb, at + U * 0.12f, new Vector3(0.2f, 0.02f, 0.2f), 0.004f, iron, turn);
            Shapes.Bevel(mb, at - U * 0.12f, new Vector3(0.18f, 0.025f, 0.18f), 0.004f, iron, turn);
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                Shapes.Bevel(mb, at + X * (sx * 0.085f) + Z * (sz * 0.085f), new Vector3(0.014f, 0.24f, 0.014f), 0f, iron, turn);
            Shapes.Cyl(mb, at - U * 0.13f, at - U * 0.18f, 0.03f, 0f, iron, 6, true, false);
            // (2026-12-21: four panes with a flame in them, on at dusk; it was one box that glowed the same at noon and at midnight)
            AddPanes(glow, at, new Vector3(0.15f, 0.22f, 0.15f), yaw, new Color(1f, 0.78f, 0.42f), Mathf.Abs(foot.x * 0.37f + foot.z * 0.11f) % 1f, 4f);
            return at;
        }
    }
}
