// Snowball Range: four throwing stands in a row, each facing a basket of its own out on a fenced range, each with a bucket of snowballs that never runs
// out. As many stands are in play as there are players in the walk (the middle ones first; a pennant goes up over each): one basket a player. A ball in a
// basket lights its lamp for two seconds. When the lamps of all the baskets in play are lit at once, the round is done, and the baskets move: first they
// stand near and low, then further off and higher, then they slide from side to side. Three rounds win. A miss costs nothing, a finished round is never
// lost, and there is no clock but those two seconds: so the players count down and throw together.
//
// A ball counts only if it was let go from a stand: nobody walks out (the range is fenced, and a jump does not clear the fence) to drop one in. Each ball is back
// in its bucket about a second after it has come to rest: six lie in each, on a heap that is only for show. The baskets out of play sink into the ground.
// (The user, 2026-12-17: "This puzzle needs more going on. Make it for up to four players, with each player needing to throw it into the basket simultaneously
// (~2s fudge on the timing) before the puzzle succeeds. There should be different stands the players can throw some, with an infinite bucket of snowballs to pick
// from while they try." Asked, they chose a basket each by the group's size, and three rounds, harder each time. Until then: six baskets that each counted once, one
// bin of twelve balls. Before the user's rules of 2026-11-24: a walled range worked by a caller in a hut and a spotter behind glass.)
//
// Winter Walk plays it (winterwalk\IcePuzzles.Isle.cs, RangeGame; where the baskets stand in each round: IceRules.cs, RangeRules), by these names, children of the
// root: "Snowball n" (items, six a stand in order), "Range Basket k" (0 to 3, its origin the middle of its rim; a child "Lit"), "Range Flag k", "Range Floor" (the
// pad's top) and "Tally Bar Range".
//
// A basket is an open-topped box, a metre square inside and 0.6 m deep, its rim 2.6 to 3.3 m up: out of a jumping player's reach (hand 1.25 m, jump 1.0 m).
// Coordinates: local metres from the root, x east, z north (+z forward, out from the stands); heights above the pad's top (Floor above the root).
// Yaw: 0 faces +z, 180 -z, 90 +x, -90 -x.
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public sealed class SnowballRangePuzzle : PuzzleDef
{
    public override string Name => "SnowballRange";
    public override Vector2 Footprint => new Vector2(42f, 36f);
    public override Vector2? FixedSite => new Vector2(-1626f, -861f);      // release S, 2026-11-29: moved from -2418, -1620 (ground the half-size island no longer has; tools/sites/resite.py)

    const float Floor = 0.25f;          // top of the pad, above the root's level
    const float Y0 = -0.1f;             // posts start just under the pad top, so no crack shows at their foot
    const float Inner = 1.0f, Wall = 0.06f;           // a basket's inside, square, and its boards
    // the same numbers as RangeRules in winterwalk/IceRules.cs
    const int Lanes = 4, Each = 6;
    const float First = -8.8f, Apart = 5.2f, Line = -7.2f, Swing = 1.2f;
    static readonly float[] RestY = { 2.6f, 2.75f }, RestZ = { Line + 4.6f, Line + 5.1f }, SlideZ = { Line + 6.0f, Line + 6.5f };      // (even lanes, odd lanes)
    // the range: fenced on every side, the stands let into its near fence
    const float FenceX0 = -12.2f, FenceX1 = 10.2f, FenceZ1 = 5.4f, FenceHigh = 1.35f;
    const float StandHalf = 1.7f, StandDeep = 3.2f, CounterHigh = 0.95f;
    const float BucketR = 0.5f, BucketHigh = 0.62f, BucketX = 1.05f, BucketZ = Line - 0.95f;      // a stand's bucket, from its middle

    const float DepthBar = 0.101f + 0.01f;      // part-metrics.tsv: how far the bar's pivot stands in front of its back, plus 1 cm
    static readonly Color White = new Color(0.94f, 0.93f, 0.9f), Hoop = new Color(0.32f, 0.34f, 0.38f);
    static readonly Color[] LaneColour = { IsleKit.Red, new Color(0.15f, 0.5f, 0.25f), IsleKit.Gold, new Color(0.2f, 0.38f, 0.75f) };
    static float LaneX(int k) => First + Apart * k;

    PuzzleBuilder b;
    IceKit kit;

    // A block between two corners (local x, y above the pad top, z) added to a mesh being built
    static void Block(MeshBuilder mb, float x0, float x1, float y0, float y1, float z0, float z1, Color color)
        => Kit.AddBox(mb, new Vector3((x0 + x1) / 2f, y0, (z0 + z1) / 2f), new Vector3(x1 - x0, y1 - y0, z1 - z0), color);

    // A mesh built in pad-top coordinates, placed on the pad
    Piece OnPad(string name, MeshBuilder mb, Material material, bool collider = true)
    {
        Piece piece = b.MeshPiece(name, mb.ToMesh(), material, collider);
        piece.Transform.position = b.WorldPoint(0f, 0f, Floor, false);
        return piece;
    }
    Piece P(string prefab, float x, float z, float height, float yaw = 0f) => b.Part(prefab, x, z, Floor + height, yaw, false);
    Piece E(string name, float x, float z, float height) => b.Empty(name, x, z, Floor + height, false);

    public override void Build(PuzzleBuilder builder)
    {
        b = builder;
        kit = new IceKit(b, "range");
        b.ClearGround(42f, 36f);
        b.DebugTeleport(-1f, -11f, 2f);
        Material snowy = IsleKit.Snowy(b), bare = IsleKit.Bare(b);
        IsleKit.CalmAir(b, "Snowball Range", -1f, -0.5f, new Vector3(56f, 120f, 50f), 0f, Floor - 10f, false);

        // ---- the pad: one level slab, sunk 1.5 m so uneven ground never shows a gap ----
        var pad = new MeshBuilder();
        Block(pad, -21f, 19f, -1.75f, 0f, -17.5f, 16.5f, IsleKit.Stone);
        OnPad("Pad", pad, snowy);
        E("Range Floor", 0f, 0f, 0f);

        BuildStands(snowy, bare);
        BuildBaskets(snowy, bare);
        BuildFence(snowy);

        // ---- the score board beyond the range, facing the stands: one dot a round ----
        var board = new MeshBuilder();
        Block(board, -3.2f, -3.0f, Y0, 4.9f, 6.9f, 7.1f, IsleKit.Wood); Block(board, 1.0f, 1.2f, Y0, 4.9f, 6.9f, 7.1f, IsleKit.Wood);
        Block(board, -3.0f, 1.0f, 3.8f, 4.6f, 6.94f, 7.06f, IsleKit.Board);
        Block(board, -3.4f, 1.4f, 4.9f, 5.02f, 6.7f, 7.3f, IsleKit.DarkWood);
        OnPad("Score Board", board, snowy);
        P("Progress Bar", -1f, 6.94f - DepthBar, 4.2f, 180f).Named("Tally Bar Range").Set("PuzzleProgressBar", "total", 3);

        // ---- four lamp poles on the fence, so the baskets can be seen at night (Winter Walk's room lights), and lights between them ----
        var poles = new MeshBuilder();
        foreach (float x in new[] { FenceX0, FenceX1 }) foreach (float z in new[] { 3.0f, -5.5f }) Block(poles, x - 0.08f, x + 0.08f, Y0, 4.6f, z - 0.08f, z + 0.08f, IsleKit.DarkWood);
        OnPad("Range Poles", poles, snowy);
        E("Room Light 2 FFF1DC 16.0 1.3", FenceX0, 3f, 4.6f);
        E("Room Light 3 FFF1DC 16.0 1.3", FenceX1, 3f, 4.6f);
        float wire = Floor + 4.5f;
        Kit.LightString(b, "Range Lights", new List<Vector3>
        {
            new Vector3(FenceX0, wire, -5.5f), new Vector3(FenceX0, wire, 3f), new Vector3(-3.1f, Floor + 4.85f, 7f), new Vector3(1.1f, Floor + 4.85f, 7f),
            new Vector3(FenceX1, wire, 3f), new Vector3(FenceX1, wire, -5.5f),
        }, 0.35f, 0.5f, false, false, 223);

        // ---- the start corner behind the stands, facing south (the approach) ----
        IsleKit.StartCorner(b, 0f, -14.2f, 180f, true, Floor, false);
    }

    // The stands: a plank floor under an awning on four posts, a counter across its front on the throwing line, low boards down its sides, and the bucket on the thrower's right:
    // staves and two hoops, heaped with snowballs, six of them real
    void BuildStands(Material snowy, Material bare)
    {
        Material snow = b.ShaderMaterial("BWM/Snow", "Snow", m => m.SetFloat("_Loose", 1f));
        var heaps = new MeshBuilder();
        for (int k = 0; k < Lanes; k++)
        {
            float x = LaneX(k), back = Line - StandDeep; Color lane = LaneColour[k];
            var wood = new MeshBuilder(); var paint = new MeshBuilder();
            for (int i = 0; i < 8; i++) Block(paint, x - StandHalf + i * StandHalf / 4f + 0.008f, x - StandHalf + (i + 1) * StandHalf / 4f - 0.008f, 0f, 0.03f, back, Line, i % 2 == 0 ? IsleKit.Wood : IsleKit.Wood * 0.92f);
            // the counter: a boarded front in the lane's colour and white, and its top
            for (int i = 0; i < 10; i++) Block(paint, x - StandHalf + i * StandHalf / 5f, x - StandHalf + (i + 1) * StandHalf / 5f, Y0, CounterHigh, Line - 0.1f, Line, i % 2 == 0 ? lane : White);
            Block(wood, x - StandHalf - 0.06f, x + StandHalf + 0.06f, CounterHigh, CounterHigh + 0.06f, Line - 0.28f, Line + 0.06f, IsleKit.DarkWood);
            Block(wood, x - 0.8f, x + 0.8f, Y0, 0.42f, Line + 0.06f, Line + 0.5f, IsleKit.Wood);      // (a step up to it from the range: whoever hops over gets back)
            foreach (float side in new[] { -1f, 1f })
            {
                float sx = x + side * StandHalf;
                Block(wood, sx - 0.04f, sx + 0.04f, Y0, CounterHigh - 0.1f, Line - 1.9f, Line - 0.1f, IsleKit.Wood); Block(wood, sx - 0.06f, sx + 0.06f, CounterHigh - 0.1f, CounterHigh - 0.04f, Line - 1.94f, Line - 0.1f, IsleKit.DarkWood);
                foreach (float pz in new[] { Line - 1.94f, back }) Block(wood, sx - 0.07f, sx + 0.07f, Y0, 3.05f, pz - 0.07f, pz + 0.07f, IsleKit.DarkWood);
            }
            // the awning, over the back of the stand only: a ball thrown from the counter rises clear of it
            const int Strips = 8; float w = 2f * (StandHalf + 0.25f) / Strips;
            for (int i = 0; i < Strips; i++)
            {
                float x0 = x - StandHalf - 0.25f + i * w, x1 = x0 + w; Color c = i % 2 == 0 ? lane : White;
                Vector3 a = new Vector3(x0, 3.42f, back - 0.3f), d = new Vector3(x1, 3.42f, back - 0.3f), f = new Vector3(x1, 3.02f, Line - 1.5f), g = new Vector3(x0, 3.02f, Line - 1.5f);
                IceIsle.Face(paint, a, d, f, Vector3.up, c); IceIsle.Face(paint, a, f, g, Vector3.up, c); IceIsle.Face(paint, a, d, f, Vector3.down, c * 0.8f); IceIsle.Face(paint, a, f, g, Vector3.down, c * 0.8f);
                Vector3 drop = Vector3.down * 0.2f; float mid = (x0 + x1) / 2f; Vector3 tip = new Vector3(mid, 3.02f - 0.24f, Line - 1.5f);
                foreach (float s in new[] { -1f, 1f }) { IceIsle.Face(paint, g, f, f + drop * 0.6f, Vector3.forward * s, c); IceIsle.Face(paint, g, f + drop * 0.6f, g + drop * 0.6f, Vector3.forward * s, c); IceIsle.Face(paint, g + drop * 0.6f, f + drop * 0.6f, tip, Vector3.forward * s, c); }
            }
            Block(wood, x - StandHalf - 0.1f, x + StandHalf + 0.1f, 2.95f, 3.03f, Line - 1.98f, Line - 1.9f, IsleKit.DarkWood); Block(wood, x - StandHalf - 0.1f, x + StandHalf + 0.1f, 3.3f, 3.38f, back - 0.04f, back + 0.04f, IsleKit.DarkWood);
            foreach (float side in new[] { -1f, 1f }) Block(wood, x + side * StandHalf - 0.05f, x + side * StandHalf + 0.05f, 3.0f, 3.36f, back - 0.05f, back + 0.05f, IsleKit.DarkWood);

            // a lamp on an arm over the counter, shining out at the basket: from behind the stands its front was black at night
            Vector3 elbow = new Vector3(x - 0.9f, 3.72f, Line - 1.3f), head = new Vector3(x - 0.9f, 3.62f, Line - 0.6f);
            IceKit.Beam(wood, new Vector3(x - 0.9f, 2.99f, Line - 1.94f), elbow, 0.05f, Hoop); IceKit.Beam(wood, elbow, head, 0.05f, Hoop);
            Kit.AddDisc(wood, new Vector3(x - 0.9f, 3.5f, Line - 0.52f), 0.17f, 0.07f, lane, 16); Kit.AddDisc(wood, new Vector3(x - 0.9f, 3.57f, Line - 0.52f), 0.1f, 0.08f, lane, 16); Kit.AddBall(paint, new Vector3(x - 0.9f, 3.5f, Line - 0.5f), 0.07f, White);

            // the pennant that is up while the stand is in play, on the awning's front beam
            var flag = new MeshBuilder();
            Kit.AddBox(flag, Vector3.zero, new Vector3(0.05f, 1.15f, 0.05f), IsleKit.DarkWood);
            foreach (float s in new[] { -1f, 1f }) IceIsle.Face(flag, new Vector3(0.02f, 1.12f, 0f), new Vector3(0.02f, 0.62f, 0f), new Vector3(0.85f, 0.87f, 0f), Vector3.forward * s, lane);
            Kit.AddBall(flag, new Vector3(0f, 1.19f, 0f), 0.06f, IsleKit.Gold);
            kit.Thing("Range Flag " + k, b.SaveMesh("Range Flag " + k, flag.ToMesh()), bare, new Vector3(x - 0.35f, Floor + 3.0f, Line - 1.94f), Quaternion.identity, false).Go.SetActive(false);

            // the bucket
            float bx = x + BucketX, bz = BucketZ;
            const int Staves = 16;
            for (int i = 0; i < Staves; i++)
            {
                float a = 2f * Mathf.PI * i / Staves; float deg = 90f - a * Mathf.Rad2Deg;
                Kit.AddBox(wood, new Vector3(bx + Mathf.Cos(a) * BucketR, 0.03f, bz + Mathf.Sin(a) * BucketR), new Vector3(2f * Mathf.PI * BucketR / Staves + 0.012f, BucketHigh, 0.04f), i % 2 == 0 ? IsleKit.Wood : IsleKit.Wood * 0.88f, deg);
                foreach (float h in new[] { 0.12f, BucketHigh - 0.14f }) Kit.AddBox(wood, new Vector3(bx + Mathf.Cos(a) * (BucketR + 0.022f), h, bz + Mathf.Sin(a) * (BucketR + 0.022f)), new Vector3(2f * Mathf.PI * (BucketR + 0.03f) / Staves + 0.012f, 0.05f, 0.02f), Hoop, deg);
            }
            Kit.AddDisc(wood, new Vector3(bx, 0.03f, bz), BucketR - 0.02f, BucketHigh - 0.15f, IsleKit.DarkWood, 16);      // (what the balls lie on, hidden under the heap)
            OnPad("Stand " + (k + 1), wood, snowy); OnPad("Stand Paint " + (k + 1), paint, bare);

            // the heap: balls sunk to their waists, one proud in the middle, and the six real ones in a ring on them
            var random = new System.Random(70 + k); float lid = 0.03f + BucketHigh - 0.15f;
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2.39996f, r = 0.40f * Mathf.Sqrt((i + 0.5f) / 26f);
                Kit.AddBall(heaps, new Vector3(bx + Mathf.Cos(a) * r, lid + 0.005f + 0.02f * (float)random.NextDouble(), bz + Mathf.Sin(a) * r), 0.085f, White);
            }
            for (int i = 0; i < Each; i++)
            {
                float a = 2f * Mathf.PI * (i + 0.5f) / Each; int n = k * Each + i + 1;
                Piece ball = b.Item("Snowball " + n, Kit.AsLooseSnow(Kit.Ball(0.13f, 8, 12, 0.1f, 2200 + n)), snow, bx + Mathf.Cos(a) * 0.29f, bz + Mathf.Sin(a) * 0.29f, Floor + lid + 0.145f, 0.6f, false);
                Component item = ball.Component("PuzzleItem");
                Sdk.Set(item, "savesOnReload", false); Sdk.Set(item, "canBelt", true); Sdk.Set(item, "canBackpack", true);
            }
            E("Room Light Night " + (k + 1) + " FFE2B8 4.5 0.9", x, Line - 1.7f, 2.7f);
            E("Room Light Night Out " + (k + 1) + " FFF1DC 13.0 3.0", x - 0.9f, Line - 0.45f, 3.5f);      // (from the lamp on the arm below, at the basket's front)
        }
        OnPad("Bucket Heaps", heaps, bare, false);
        Kit.LightString(b, "Stand Lights", new List<Vector3> { new Vector3(LaneX(0) - 1.9f, Floor + 2.95f, Line - 1.45f), new Vector3(LaneX(0) + 1.9f, Floor + 2.95f, Line - 1.45f), new Vector3(LaneX(1) - 1.9f, Floor + 2.95f, Line - 1.45f), new Vector3(LaneX(1) + 1.9f, Floor + 2.95f, Line - 1.45f),
            new Vector3(LaneX(2) - 1.9f, Floor + 2.95f, Line - 1.45f), new Vector3(LaneX(2) + 1.9f, Floor + 2.95f, Line - 1.45f), new Vector3(LaneX(3) - 1.9f, Floor + 2.95f, Line - 1.45f), new Vector3(LaneX(3) + 1.9f, Floor + 2.95f, Line - 1.45f) }, 0.1f, 0.5f, false, false, 225);
    }

    // The baskets, each a thing of its own about the middle of its rim, its front towards the stands (-z): boards with a striped rim, two poles that run down into the ground
    // however high it stands, a target painted on its front in the lane's colour, and the ring round that which lights
    void BuildBaskets(Material snowy, Material bare)
    {
        for (int k = 0; k < Lanes; k++)
        {
            int odd = k % 2; const float half = Inner / 2f, outer = half + Wall, foot = -4.1f;
            var mb = new MeshBuilder();
            Block(mb, -outer, outer, -0.6f, 0f, -outer, -half, IsleKit.Wood); Block(mb, -outer, outer, -0.6f, 0f, half, outer, IsleKit.Wood);
            Block(mb, -outer, -half, -0.6f, 0f, -half, half, IsleKit.Wood); Block(mb, half, outer, -0.6f, 0f, -half, half, IsleKit.Wood);
            Block(mb, -outer, outer, -0.64f, -0.6f, -outer, outer, IsleKit.DarkWood);
            foreach (float side in new[] { -1f, 1f }) Block(mb, side * (outer + 0.08f) - 0.08f, side * (outer + 0.08f) + 0.08f, foot, -0.12f, -0.08f, 0.08f, IsleKit.DarkWood);
            Block(mb, -outer - 0.16f, outer + 0.16f, -0.72f, -0.64f, -0.07f, 0.07f, IsleKit.DarkWood);
            for (int side = 0; side < 4; side++)      // the rim's red and white bands
                for (int s = 0; s < 6; s++)
                {
                    Vector2 at = IsleKit.Turn(-outer + (s + 0.5f) * (2f * outer / 6f), outer - Wall / 2f, 90f * side);
                    Kit.AddBox(mb, new Vector3(at.x, -0.005f, at.y), new Vector3(2f * outer / 6f, 0.06f, Wall + 0.03f), s % 2 == 0 ? LaneColour[k] : White, 90f * side);
                }
            for (int r = 0; r < 3; r++) Disc(mb, new Vector3(0f, -0.31f, -outer - 0.006f - 0.004f * r), 0.24f - 0.075f * r, r % 2 == 0 ? LaneColour[k] : White);
            Piece basket = kit.Thing("Range Basket " + k, b.SaveMesh("Range Basket " + k, mb.ToMesh()), bare, new Vector3(LaneX(k), Floor + RestY[odd], RestZ[odd]), Quaternion.identity, true);

            // the ring that lights when a ball is in, on the front and on top of each corner
            var lit = new MeshBuilder(); Color glow = new Color(1f, 0.78f, 0.35f);
            for (int s = 0; s < 20; s++) { float a = 2f * Mathf.PI * s / 20f; Kit.AddGlow(lit, new Vector3(Mathf.Cos(a) * 0.268f, -0.31f + Mathf.Sin(a) * 0.268f, -outer - 0.02f), new Vector3(0.07f, 0.07f, 0.04f), 0f, glow, 0f); }
            foreach (float cx in new[] { -1f, 1f }) foreach (float cz in new[] { -1f, 1f }) Kit.AddGlow(lit, new Vector3(cx * (outer + 0.02f), 0.1f, cz * (outer + 0.02f)), new Vector3(0.13f, 0.13f, 0.13f), 45f, glow, 0f);
            kit.Thing("Lit", b.SaveMesh("Range Lit " + k, lit.ToMesh()), kit.glow, Vector3.zero, Quaternion.identity, false, basket.Transform).Go.SetActive(false);
        }
        // the rails the baskets slide along in the last round
        var rails = new MeshBuilder();
        for (int k = 0; k < Lanes; k++)
            for (int s = -1; s <= 1; s += 2) Block(rails, LaneX(k) - Swing - 0.9f, LaneX(k) + Swing + 0.9f, 0f, 0.05f, SlideZ[k % 2] + s * 0.16f - 0.04f, SlideZ[k % 2] + s * 0.16f + 0.04f, IsleKit.DarkWood);
        OnPad("Range Rails", rails, bare, false);
    }

    // a disc standing upright, facing -z
    static void Disc(MeshBuilder mb, Vector3 c, float r, Color colour)
    {
        const int N = 24;
        for (int s = 0; s < N; s++)
        {
            float a0 = 2f * Mathf.PI * s / N, a1 = 2f * Mathf.PI * (s + 1) / N;
            IceIsle.Face(mb, c, c + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * r, c + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * r, Vector3.back, colour);
        }
    }

    // The fence: posts with snow caps and three rails, higher than a jump lifts (1.03 m), with an unseen wall in it. The stands' counters close their own gaps
    void BuildFence(Material snowy)
    {
        var look = new MeshBuilder(); var solid = new MeshBuilder();
        void Run(float x0, float z0, float x1, float z1)
        {
            bool alongX = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0); float length = alongX ? x1 - x0 : z1 - z0; int n = Mathf.Max(1, Mathf.RoundToInt(length / 1.7f));
            for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(x0, x1, i / (float)n), z = Mathf.Lerp(z0, z1, i / (float)n); Block(look, x - 0.07f, x + 0.07f, Y0, FenceHigh, z - 0.07f, z + 0.07f, IsleKit.DarkWood); }
            foreach (float y in new[] { 0.3f, 0.72f, 1.14f }) { if (alongX) Block(look, x0, x1, y, y + 0.11f, z0 - 0.03f, z0 + 0.03f, IsleKit.Wood); else Block(look, x0 - 0.03f, x0 + 0.03f, y, y + 0.11f, z0, z1, IsleKit.Wood); }
            if (alongX) Block(solid, x0, x1, Y0, FenceHigh + 0.1f, z0 - 0.04f, z0 + 0.04f, Color.white); else Block(solid, x0 - 0.04f, x0 + 0.04f, Y0, FenceHigh + 0.1f, z0, z1, Color.white);
        }
        Run(FenceX0, Line, FenceX0, FenceZ1); Run(FenceX1, Line, FenceX1, FenceZ1); Run(FenceX0, FenceZ1, FenceX1, FenceZ1);
        float at = FenceX0;
        for (int k = 0; k < Lanes; k++) { Run(at, Line, LaneX(k) - StandHalf, Line); at = LaneX(k) + StandHalf; }
        Run(at, Line, FenceX1, Line);
        OnPad("Range Fence", look, snowy, false);
        OnPad("Range Fence Solid", solid, snowy).Go.GetComponent<MeshRenderer>().enabled = false;
    }

    // ---- drawn by hand: a little red tin gable over the score board ----
    public override bool DressBuildings => false;
    public override void DrawBuildings(PuzzleBuilder b, Buildings.Hand h)
    {
        h.Frame(new Vector3(0f, Floor, 0f), 0f);
        h.Gable('x', -3.45f, 1.45f, 6.65f, 7.35f, 5.04f, 0.25f, new Color(0.55f, 0.12f, 0.1f), IsleKit.Cream, IsleKit.DarkWood, 0.25f);
    }
}
