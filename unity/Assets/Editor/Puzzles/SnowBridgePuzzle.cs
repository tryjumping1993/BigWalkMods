// Snow Bridge (2026-12-17; the user: "Rework snow bridge to require at least two players, one that has information regarding how symbol marked (using the
// game's original set of symbols) blocks need to be placed in the slots before the bridges come up"). Two high banks of packed snow face each other
// across two gullies, with an iced stone pier between them; the gourd waits in its vice on the far bank. Beside each gap is a cradle of three slots.
// Eight snow blocks, each marked with one of the base game's own peg symbols, lie about: five on the near bank, three on the pier. When the three
// right blocks lie in a cradle, each in its right slot, its span rises and stays. The first span wants three of the near bank's; the second wants three
// of what is left, one of them at least carried over the first span.
//
// Which blocks, in which order, is painted up in one place: on the wall of the lookout, a hut on the ground beside the gullies, open on the side that
// looks away from them. Its board is a map of the crossing, the near bank at its foot. The symbols are on it only while somebody stands in the hut; left
// empty for four seconds, they are dealt anew, and nothing in a cradle is judged meanwhile. So it takes one who reads and one who carries, in earshot
// of each other, with nobody shut in and no clock. Three wrong blocks go back to where they lay: each guess costs a carry. From three players on, more hands.
// The symbols are a set the game's players know (its peg pictures), all in one dark ink: told by their shapes, not by colour.
//
// Winter Walk plays it (winterwalk\IcePuzzles.Bridge.cs; the orders are dealt in IceRules.cs, BridgeOrders), by these names, children of the root:
// "Snow Block k" (1 to 8, items; 1 to 5 the near bank's), "Bridge Slot s" (0 to 2 the first cradle's from the left, 3 to 5 the second's: where a block's
// middle comes to lie), "Bridge Filled s" (that slot's square on the cradle's sign, alight), "Cradle Glow c", "First Span", "Second Span", "Bridge Lookout" (a box),
// "Bridge Cell s" (a slot's place on the board), "Bridge Mark k" (block k + 1's symbol there), "Bridge Plan Span c". It wins when somebody stands on the far bank with both spans up.
//
// Only the spans lead to the pier and the far bank. Both, like the near bank, stand 3.6 m sheer above the pad on every side, and only the near bank has
// stairs: a jump lifts 1.03 m. Each gully is 5.4 m across: a sprint (3.5 m/s) and a jump carry 3.2 m, 3.6 m from the top of a block. The gullies' floors
// are the pad itself, open at both ends, so whoever falls in walks out and round to the near stairs. (Jetpacks and hookshots reach anything; no win without the spans.)
//
// A block that gets where nobody can fetch it is laid back on the plank yard on the near bank (ItemReturn, in PuzzleScripts): from the far bank's top, from a
// span's deck (the game pins a prop that has stopped, so a block left on a span may hang in the air when the span goes), from the top of a sign, from further
// than about 25 m off or 4 m under the site. One thrown on to the pier before the first span is up, Winter Walk lays back.
//
// (Until that day: any three of six plain blocks raised a span, for one player or more. Before the user's rules of 2026-11-24: the Survey Party.)
//
// Coordinates are local metres, x east and z north in the puzzle's own frame (+z from the near bank towards the far
// bank); heights are from the root's level (the pad's top, the gullies' floor); Up is the top of the banks and the
// pier. Parts face their local +z; yaw 180 faces -z.
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public sealed class SnowBridgePuzzle : PuzzleDef
{
    public override string Name => "SnowBridge";
    public override Vector2 Footprint => new Vector2(30f, 38f);
    public override Vector2? FixedSite => new Vector2(-816f, -825f);      // release S, 2026-11-29: moved from -3003, -2178 (ground the half-size island no longer has; tools/sites/resite.py)
    // Local +z points west (towards the cliff) and +x north: the gullies' open ends run north and south along the
    // shelf, not towards the cliff, and the near bank and its stairs face the West Cliffs station to the east.
    public override float Yaw => -90f;

    const float Up = 3.6f;                 // banks and pier top
    const float Lip = 7.2f;                // the banks' lips are at z = -Lip and z = +Lip
    const float PierHalf = 1.8f;           // the pier's faces are at z = -PierHalf and +PierHalf: each gully is 5.4 m across
    const float SpanHalf = 1.2f;           // a span's deck is 2.4 m wide
    const float BlockSize = 0.5f;
    const float PlankHigh = 0.08f;         // the plank yard and the pallet
    // The cradles: both east of the spans, the first at the near bank's lip, the second at the pier's far edge
    const float CradleX = 2.6f, Cradle1Z = -8.4f, Cradle2Z = 0.8f;
    const float CradleLong = 2.4f, CradleDeep = 1.0f;      // the trough inside the kerb
    const float SignBehind = 0.8f;         // a cradle's sign stands this far beyond its middle, towards the gap
    const float YardX = -2.5f, YardZ = -12.3f;             // where a strayed block is laid down again
    const float SlotWide = CradleLong / 3f;
    const int Blocks = 8, NearBlocks = 5;
    // the lookout: its inside, a hut on the pad east of the gullies, open to the east; its board on the west wall, read looking west
    const float HutX0 = 9.2f, HutX1 = 12.0f, HutZ0 = -5.9f, HutZ1 = -1.7f, HutHigh = 2.55f, BoardZ = (HutZ0 + HutZ1) / 2f, CellSize = 0.36f;
    static readonly float[] RowY = { 0.83f, 1.47f };       // the near bank's and the pier's rows on the board
    // the base game's peg pictures by column and row of its sheet: one whole set of its nine but for the plain stroke
    static readonly Vector2Int[] Pictures = { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(0, 2), new Vector2Int(1, 2), new Vector2Int(2, 2) };
    static readonly Color Ink = new Color(0.02f, 0.05f, 0.16f);

    static readonly Color SnowBlock = new Color(0.92f, 0.94f, 0.98f);
    static readonly Color IcedStone = new Color(0.62f, 0.70f, 0.78f);
    static readonly Color SpanDeck = new Color(0.88f, 0.92f, 0.98f);
    static readonly Color Warm = new Color(1f, 0.92f, 0.75f);
    // BWM/Snow is the ground's shader and reads a vertex colour as ground, not as paint: red 1 is fresh snow, green
    // bare earth, blue sand, and alpha how hollow the place is (0.5 level). Steep faces it draws as rock, except in a
    // hollow (alpha under 0.47), where snow collects: so a block's sides are snow as well as its top.
    static readonly Color LooseSnow = new Color(1f, 0f, 0f, 0.25f);

    PuzzleBuilder b;
    IceKit k;

    public override void Build(PuzzleBuilder builder)
    {
        b = builder;
        k = new IceKit(b, "bridge");
        b.ClearGround(30f, 38f);
        b.DebugTeleport(10f, -15.7f);      // on the ground at the foot of the near stairs
        // Winter Walk's jetpacks do not fire over the whole crossing, well past the banks, stairs and pier
        IsleKit.CalmAir(b, "Snow Bridge", 1.5f, -3f, new Vector3(46f, 120f, 50f), 0f, -10f, false);

        Material snowy = IsleKit.Snowy(b), bare = IsleKit.Bare(b);
        var works = new MeshBuilder();      // snow lies on its tops
        Kit.Recording = new List<(Vector3 foot, Vector3 size, Color c, float yaw)>();
        var paint = new MeshBuilder();      // planks, the cradles' floors, the signs' squares: never under snow
        BuildNearBank(works, paint);
        BuildPier(works, paint);
        BuildFarBank(works);
        Cradle(works, paint, Cradle1Z);
        Cradle(works, paint, Cradle2Z);
        b.MeshPiece("Snow Bridge Works", works.ToMesh(), snowy);
        worksRecorded = Kit.Recording; Kit.Recording = null;
        BuildLookout(paint);
        b.MeshPiece("Snow Bridge Paint", paint.ToMesh(), bare);

        // ---- the spans: switched off in the built scene, and only Winter Walk switches them ----
        Piece span1 = Span("First Span", -Lip, -PierHalf, snowy);
        Piece span2 = Span("Second Span", PierHalf, Lip, snowy);
        span1.Go.SetActive(false);
        span2.Go.SetActive(false);

        for (int i = 0; i < 4; i++)      // soft drifts in the gullies, 0.5 m high and 2.7 m from either wall
        {
            float x = i % 2 == 0 ? -3.2f : 3.2f, z = (i < 2 ? -1f : 1f) * (PierHalf + Lip) / 2f;
            b.MeshPiece("Soft Snow " + (i + 1), Kit.Mound(1.8f, 0.5f, 2201 + i, 8, 20), b.ShaderMaterial("BWM/Snowy", "Drift"), true)
                .Transform.position = b.WorldPoint(x, z, 0f, false);
        }

        BuildBlocks();
        CradleParts(0, Cradle1Z);
        CradleParts(1, Cradle2Z);
        BuildBoard();

        // ---- the Start Switch and its Live Light at the head of the near stairs ----
        P("Switch Start", 3.0f, -16.8f + 0.173f, Up + 1.25f, 0f, "Switch Start");
        P("Live Light", 3.0f, -16.8f + 0.1f, Up + 1.42f, 0f, "Live Light");
        IsleKit.HowTo(b, 3.0f - 1.6f, -16.8f, 0f, Up, false);
        IsleKit.StartCap(b, 3.0f - 1.6f, -16.8f, 0f, Up, false);

        // ---- the gourd on the far bank ----
        P("Gourd Vice", 0f, 11.0f, Up + 0.45f, 180f, "Gourd Vice");
        P("Pillow", -1.6f, 11.0f, Up + 0.13f, 0f, "Pillow");
        P("Confetti", 1.6f, 11.0f, Up + 0.2f, 0f, "Confetti");

        BuildReturns();
        BuildLights();
    }

    // ================================================================ geometry helpers

    // An axis-aligned block from its low and high corners (heights from the root's level)
    static void Block(MeshBuilder mb, float x0, float x1, float h0, float h1, float z0, float z1, Color c)
        => Kit.AddBox(mb, new Vector3((x0 + x1) / 2f, h0, (z0 + z1) / 2f), new Vector3(x1 - x0, h1 - h0, z1 - z0), c);

    // A low deck of bare planks on a bank's or the pier's top, 'count' of them side by side
    static void Planks(MeshBuilder mb, float x0, float x1, float z0, float z1, int count)
    {
        float wide = (x1 - x0) / count;
        for (int i = 0; i < count; i++)
            Block(mb, x0 + i * wide, x0 + (i + 1) * wide, Up, Up + PlankHigh, z0, z1, i % 2 == 0 ? IsleKit.Wood : IsleKit.DarkWood);
    }

    // ================================================================ structures

    void BuildNearBank(MeshBuilder mb, MeshBuilder paint)
    {
        // the pad: one level slab for the whole site, sunk 1.5 m; its top is the gullies' floor
        Block(mb, -15f, 15f, -1.5f, 0f, -19f, 19f, SnowBlock);
        // the near bank, sheer on every side
        Block(mb, -5f, 5f, 0f, Up, -17.5f, -Lip, SnowBlock);
        // the only stairs of the crossing: on +x, from the ground up to the near bank's top
        StairsUp(mb, 5f, 8.6f, -16.5f, -14.9f, 12);
        Block(mb, 2.87f, 3.13f, Up, Up + 1.5f, -16.9f, -16.7f, IsleKit.Wood);        // Start Post
        // the plank yard: blocks 1 to 5 lie in a row along its far edge, and strayed blocks come back to its middle
        Planks(paint, -4.4f, -0.8f, -13.6f, -10.1f, 7);
    }

    void BuildPier(MeshBuilder mb, MeshBuilder paint)
    {
        Block(mb, -4f, 4f, 0f, Up, -PierHalf, PierHalf, IcedStone);
        Planks(paint, -3.75f, -1.5f, 0.3f, 1.3f, 5);      // the pallet under blocks 6 to 8, west of the second span's end
    }

    void BuildFarBank(MeshBuilder mb)
    {
        Block(mb, -5f, 5f, 0f, Up, Lip, 13.0f, SnowBlock);                             // no stairs: the second span is the only way up
        Block(mb, -0.55f, 0.55f, Up, Up + 0.45f, 10.45f, 11.55f, IsleKit.Stone);      // Gourd Stone
    }

    // Stone steps from the bank's side at x0 (highest) out to x1 (lowest), 'count' of them, between z0 and z1, each
    // solid to the ground. Rises are Up / (count + 1): 0.28 m for twelve, the last step 0.28 below the bank top.
    static void StairsUp(MeshBuilder mb, float x0, float x1, float z0, float z1, int count)
    {
        float tread = (x1 - x0) / count;
        for (int s = 0; s < count; s++)
            Block(mb, x0 + s * tread, x0 + (s + 1) * tread, 0f, Up * (count - s) / (count + 1f), z0, z1, IsleKit.Stone);
    }

    // A cradle on a top, its middle at (CradleX, cz): a trough 2.4 x 1.0 m with a pale floor inside a low timber kerb,
    // and beyond it, at the edge of the gap, its sign on two posts, facing back over the trough (-z): a dark board
    // with three white squares (one over each slot, alight while a block lies in it), the plate its lamp hangs on, and a beam across the posts.
    // The board's top is 2.2 m up and the beam's 2.9 m: out of reach even from two stacked blocks.
    static void Cradle(MeshBuilder works, MeshBuilder paint, float cz)
    {
        float x0 = CradleX - CradleLong / 2f, x1 = CradleX + CradleLong / 2f, z0 = cz - CradleDeep / 2f, z1 = cz + CradleDeep / 2f;
        const float kerb = 0.1f, kerbHigh = 0.14f;
        Block(works, x0 - kerb, x1 + kerb, Up, Up + kerbHigh, z0 - kerb, z0, IsleKit.DarkWood);
        Block(works, x0 - kerb, x1 + kerb, Up, Up + kerbHigh, z1, z1 + kerb, IsleKit.DarkWood);
        Block(works, x0 - kerb, x0, Up, Up + kerbHigh, z0, z1, IsleKit.DarkWood);
        Block(works, x1, x1 + kerb, Up, Up + kerbHigh, z0, z1, IsleKit.DarkWood);
        Block(paint, x0, x1, Up, Up + 0.02f, z0, z1, IsleKit.Ice);
        for (int i = 1; i < 3; i++)      // (painted, not built up: a kerb between the slots would hold a dropped block askew)
            Block(paint, x0 + i * SlotWide - 0.03f, x0 + i * SlotWide + 0.03f, Up + 0.02f, Up + 0.026f, z0, z1, IsleKit.DarkWood);

        float sign = cz + SignBehind;
        foreach (float post in new[] { x0 - 0.04f, x1 + 0.04f })
            Block(works, post - 0.06f, post + 0.06f, Up, Up + 2.8f, sign - 0.06f, sign + 0.06f, IsleKit.Wood);
        Block(works, x0 + 0.02f, x1 - 0.02f, Up + 1.5f, Up + 2.2f, sign - 0.04f, sign + 0.04f, IsleKit.Board);
        Block(works, CradleX - 0.3f, CradleX + 0.3f, Up + 2.2f, Up + 2.8f, sign - 0.04f, sign + 0.04f, IsleKit.Board);      // the lamp's plate
        Block(works, x0 - 0.16f, x1 + 0.16f, Up + 2.8f, Up + 2.9f, sign - 0.1f, sign + 0.1f, IsleKit.DarkWood);
        for (int i = -1; i <= 1; i++)
            Block(paint, CradleX + i * 0.7f - 0.22f, CradleX + i * 0.7f + 0.22f, Up + 1.63f, Up + 2.07f, sign - 0.052f, sign - 0.04f, SnowBlock);
    }

    // A span: a solid snow deck 2.4 m wide from one lip to the other, its top level with both, with low cream kerbs
    Piece Span(string name, float z0, float z1, Material snowy)
    {
        var mb = new MeshBuilder();
        Block(mb, -SpanHalf, SpanHalf, Up - 0.35f, Up, z0, z1, SpanDeck);
        Block(mb, -SpanHalf, -SpanHalf + 0.12f, Up, Up + 0.3f, z0, z1, IsleKit.Cream);
        Block(mb, SpanHalf - 0.12f, SpanHalf, Up, Up + 0.3f, z0, z1, IsleKit.Cream);
        return b.MeshPiece(name, mb.ToMesh(), snowy);
    }

    // ================================================================ parts and wiring

    Piece P(string prefab, float x, float z, float h, float yaw, string name) => b.Part(prefab, x, z, h, yaw, false).Named(name);

    // The eight snow blocks: half-metre cubes for the hands only (b.Item keeps them off belts and out of backpacks), back at their places on every
    // reload, each with its symbol on all six sides. Blocks 1 to 5 in a row on the near bank's yard, 6 to 8 on the pier's pallet.
    void BuildBlocks()
    {
        Material snow = b.ShaderMaterial("BWM/Snow", "Snow", m => m.SetFloat("_Loose", 1f));
        for (int i = 0; i < Blocks; i++)
        {
            bool near = i < NearBlocks;
            float x = near ? -4.05f + i * 0.72f : -3.35f + (i - NearBlocks) * 0.72f, z = near ? -10.55f : 0.8f;
            var cube = new MeshBuilder();
            IceKit.Cut(cube, new Vector3(0f, -BlockSize / 2f, 0f), Vector3.one * BlockSize, 0.03f, LooseSnow);
            Piece block = b.Item("Snow Block " + (i + 1), cube.ToMesh(), snow, x, z, Up + PlankHigh + BlockSize / 2f + 0.02f, 2f, false);
            Sdk.Set(block.Component("PuzzleItem"), "savesOnReload", false);
            var picture = new MeshBuilder();
            const float face = BlockSize / 2f + 0.004f, size = BlockSize * 0.84f;
            for (int s = 0; s < 4; s++) { Quaternion q = Quaternion.Euler(0f, s * 90f, 0f); IceKit.Symbol(picture, Pictures[i], Ink, q * new Vector3(0f, 0f, face), q, size); }
            IceKit.Symbol(picture, Pictures[i], Ink, new Vector3(0f, face, 0f), Quaternion.Euler(-90f, 180f, 0f), size);
            IceKit.Symbol(picture, Pictures[i], Ink, new Vector3(0f, -face, 0f), Quaternion.Euler(90f, 180f, 0f), size);
            k.Thing("Symbol", b.SaveMesh("Snow Block Symbol " + (i + 1), picture.ToMesh()), k.symbols, Vector3.zero, Quaternion.identity, false, block.Transform);
        }
    }

    // A thing that glows, at a place in the root's frame, switched off
    void Glow(string name, Vector3 at, Vector3 size, Color c)
    {
        var mb = new MeshBuilder(); Kit.AddGlow(mb, Vector3.zero, size, 0f, c, 0f);
        k.Thing(name, b.SaveMesh(name, mb.ToMesh()), k.glow, at, Quaternion.identity, false).Go.SetActive(false);
    }

    // A cradle's slots, its sign's three lit squares and its lamp: marks and glows that Winter Walk reads and switches
    void CradleParts(int number, float cz)
    {
        float sign = cz + SignBehind;
        for (int i = 0; i < 3; i++)
        {
            b.Empty("Bridge Slot " + (number * 3 + i), CradleX + (i - 1) * SlotWide, cz, Up + 0.02f + BlockSize / 2f, false);
            Glow("Bridge Filled " + (number * 3 + i), new Vector3(CradleX + (i - 1) * 0.7f, Up + 1.85f, sign - 0.056f), new Vector3(0.46f, 0.46f, 0.012f), new Color(0.9f, 0.5f, 0.12f));
        }
        Glow("Cradle Glow " + number, new Vector3(CradleX, Up + 2.5f, sign - 0.07f), new Vector3(0.36f, 0.36f, 0.08f), new Color(0.06f, 0.75f, 0.14f));
    }

    // ================================================================ the lookout

    // A hut of logs on the pad, open to the east, its back to the crossing: a window each side of the board looks at the banks
    const float HutT = 0.22f, WindowLow = 1.0f, WindowHigh = 1.95f;
    static readonly Vector2[] Windows = { new Vector2(HutZ0 + 0.3f, HutZ0 + 1.02f), new Vector2(HutZ1 - 1.02f, HutZ1 - 0.3f) };
    void BuildLookout(MeshBuilder paint)
    {
        const float T = HutT, sill = WindowLow, head = WindowHigh;
        Color w = Kit.Dry(IsleKit.Wood); var works = new MeshBuilder();      // (its inside takes no snow; the outside is drawn in DrawBuildings)
        float a0 = Windows[0].x, a1 = Windows[0].y, b0 = Windows[1].x, b1 = Windows[1].y;
        Block(works, HutX0 - T, HutX0, 0f, HutHigh, HutZ0 - T, a0, w); Block(works, HutX0 - T, HutX0, 0f, HutHigh, a1, b0, w); Block(works, HutX0 - T, HutX0, 0f, HutHigh, b1, HutZ1 + T, w);
        foreach (var (z0, z1) in new[] { (a0, a1), (b0, b1) }) { Block(works, HutX0 - T, HutX0, 0f, sill, z0, z1, w); Block(works, HutX0 - T, HutX0, head, HutHigh, z0, z1, w); }
        Block(works, HutX0, HutX1, 0f, HutHigh, HutZ0 - T, HutZ0, w); Block(works, HutX0, HutX1, 0f, HutHigh, HutZ1, HutZ1 + T, w);
        Block(works, HutX1 - 0.2f, HutX1, HutHigh - 0.25f, HutHigh, HutZ0, HutZ1, Kit.Dry(IsleKit.DarkWood));      // the beam over the open side
        Block(works, HutX0 - T - 0.35f, HutX1 + 0.5f, HutHigh, HutHigh + 0.16f, HutZ0 - T - 0.35f, HutZ1 + T + 0.35f, IsleKit.DarkWood);
        Block(works, HutX0 - T - 0.2f, HutX1 + 0.3f, HutHigh + 0.16f, HutHigh + 0.3f, BoardZ - 0.35f, BoardZ + 0.35f, IsleKit.DarkWood);
        Block(paint, HutX0, HutX1, 0f, 0.03f, HutZ0, HutZ1, IsleKit.Wood);
        b.MeshPiece("Bridge Lookout Hut", works.ToMesh(), IsleKit.Snowy(b));
    }

    // a place on the board: 'right' of its middle for who reads it, 'up' from the floor, 'out' from the wall
    static Vector3 OnBoard(float right, float up, float outward) => new Vector3(HutX0 + outward, up, BoardZ + right);
    static float CellRight(int slot) => 0.01f + slot * 0.4f;

    // The board: the crossing seen from above, the near bank at its foot and the far bank with its gourd at its head, the spans' places between them and the three
    // slots of each cradle to their right, as they lie. The symbols come and go (Winter Walk)
    void BuildBoard()
    {
        var mb = new MeshBuilder();
        void Slab(float r0, float r1, float y0, float y1, float out0, float out1, Color c) => Block(mb, HutX0 + out0, HutX0 + out1, y0, y1, BoardZ + r0, BoardZ + r1, c);
        Slab(-1.14f, 1.14f, 0.5f, 2.2f, 0.0f, 0.05f, IsleKit.DarkWood);
        Slab(-1.08f, 1.08f, 0.56f, 2.14f, 0.05f, 0.06f, new Color(0.16f, 0.24f, 0.36f));
        Slab(-1.02f, 1.02f, 0.6f, 1.07f, 0.06f, 0.07f, SnowBlock);      // the near bank
        Slab(-1.02f, 1.02f, 1.24f, 1.71f, 0.06f, 0.07f, IcedStone);     // the pier
        Slab(-1.02f, 1.02f, 1.88f, 2.1f, 0.06f, 0.07f, SnowBlock);      // the far bank
        Slab(-0.58f, -0.42f, 1.92f, 2.06f, 0.07f, 0.085f, IsleKit.Gold);      // its gourd
        for (int c = 0; c < 2; c++)
            for (int i = 0; i < 3; i++)
            {
                float r = CellRight(i), y = RowY[c], h = CellSize / 2f;
                Slab(r - h - 0.015f, r + h + 0.015f, y - h - 0.015f, y + h + 0.015f, 0.07f, 0.075f, IsleKit.DarkWood);
                Slab(r - h, r + h, y - h, y + h, 0.075f, 0.08f, IsleKit.Cream);
                b.Empty("Bridge Cell " + (c * 3 + i), 0f, 0f, 0f, false).Transform.localPosition = OnBoard(r, y, 0.086f);
            }
        k.Put("Bridge Board", mb, k.bare, false);
        for (int c = 0; c < 2; c++) Glow("Bridge Plan Span " + c, OnBoard(-0.5f, c == 0 ? 1.155f : 1.795f, 0.075f), new Vector3(0.02f, 0.2f, 0.3f), new Color(0.06f, 0.75f, 0.14f));
        for (int i = 0; i < Blocks; i++)
        {
            var m = new MeshBuilder(); IceKit.Symbol(m, Pictures[i], Ink, Vector3.zero, Quaternion.Euler(0f, 90f, 0f), CellSize * 0.92f);
            k.Thing("Bridge Mark " + i, b.SaveMesh("Bridge Mark " + i, m.ToMesh()), k.symbols, OnBoard(CellRight(i % 3), RowY[0], 0.086f), Quaternion.identity, false).Go.SetActive(false);
        }
        k.Mark("Bridge Lookout", new Vector3((HutX0 + HutX1) / 2f, 1.2f, BoardZ), Quaternion.identity, new Vector3(HutX1 - HutX0 + 0.1f, 2.8f, HutZ1 - HutZ0));
        b.Empty("Room Light Bridge Lookout FFD9A8 5.0 1.1", HutX0 + 1.6f, BoardZ, 2.2f, false);
    }

    // ================================================================ strayed blocks come back

    // An empty that ItemReturn reads as a catching box. The script's box is one unit in the empty's own frame, from
    // (-0.5, 0, -0.5) to (0.5, 1, 0.5), so the empty stands at the middle of the box's floor and its scale is the
    // box's size. A block whose middle stays in a box for the script's delay, in nobody's hands, is sent home.
    void Catch(string name, float x0, float x1, float h0, float h1, float z0, float z1)
        => b.Empty(name, (x0 + x1) / 2f, (z0 + z1) / 2f, h0, false).Transform.localScale = new Vector3(x1 - x0, h1 - h0, z1 - z0);

    void Return(Piece holder, string boxPrefix, Piece home, float delay)
    {
        Component back = b.AddCustomScript(holder, "ItemReturn");
        Sdk.Set(back, "itemPrefix", "Snow Block ");
        Sdk.Set(back, "boxPrefix", boxPrefix);
        Sdk.Set(back, "boxMin", new Vector3(-0.5f, 0f, -0.5f));
        Sdk.Set(back, "boxMax", new Vector3(0.5f, 1f, 0.5f));
        Sdk.Set(back, "home", home.Transform);
        Sdk.Set(back, "spread", 0.8f);
        Sdk.Set(back, "delay", delay);
    }

    void BuildReturns()
    {
        // home: over the open middle of the yard, clear of the row of four
        Piece home = b.Empty("Block Home", YardX, YardZ, Up + PlankHigh + 0.5f, false);

        // ---- always: the far bank's top, both spans' decks, anything higher than a stack of four on any top (a
        // sign's board or beam, a lamp), far off the site, far under it ----
        Return(b.Empty("Block Return", YardX, YardZ, Up + 2f, false), "Block Catch ", home, 5f);
        Catch("Block Catch Far Bank", -5.1f, 5.1f, Up, Up + 3f, Lip - 0.05f, 13.1f);
        Catch("Block Catch Span 1", -SpanHalf - 0.1f, SpanHalf + 0.1f, Up - 0.1f, Up + 3f, -Lip + 0.05f, -PierHalf - 0.05f);
        Catch("Block Catch Span 2", -SpanHalf - 0.1f, SpanHalf + 0.1f, Up - 0.1f, Up + 3f, PierHalf + 0.05f, Lip - 0.05f);
        Catch("Block Catch High", -5.1f, 5.1f, Up + 2.3f, Up + 12f, -17.6f, 13.1f);
        const float far = 600f, low = -400f, high = 800f;
        Catch("Block Catch Off Site 1", -far, -24f, low, high, -far, far);
        Catch("Block Catch Off Site 2", 24f, far, low, high, -far, far);
        Catch("Block Catch Off Site 3", -24f, 24f, low, high, -far, -28f);
        Catch("Block Catch Off Site 4", -24f, 24f, low, high, 24f, far);
        Catch("Block Catch Below", -24f, 24f, low, -4f, -28f, 24f);
    }

    // ================================================================ lights

    void BuildLights()
    {
        float h = Up + 1.0f, lip = Lip + 0.25f, edge = PierHalf - 0.15f;
        Kit.LightString(b, "Near Lights", new List<Vector3> { new Vector3(-4.8f, h, -17.2f), new Vector3(-4.8f, h, -13.95f), new Vector3(-4.8f, h, -10.7f),
            new Vector3(-4.8f, h, -lip), new Vector3(-3.05f, h, -lip), new Vector3(-1.3f, h, -lip) }, 0.4f, 0.5f, false, true, 31);
        Kit.LightString(b, "Near East Lights", new List<Vector3> { new Vector3(4.8f, h, -14.2f), new Vector3(4.8f, h, -10.9f), new Vector3(4.8f, h, -7.6f) }, 0.4f, 0.5f, false, true, 32);
        Kit.LightString(b, "Pier West Lights", new List<Vector3> { new Vector3(-1.3f, h, -edge), new Vector3(-3.85f, h, -edge), new Vector3(-3.85f, h, edge), new Vector3(-1.3f, h, edge) }, 0.4f, 0.5f, false, true, 33);
        Kit.LightString(b, "Pier East Lights", new List<Vector3> { new Vector3(1.3f, h, -edge), new Vector3(3.85f, h, -edge), new Vector3(3.85f, h, 0f) }, 0.4f, 0.5f, false, true, 34);
        Kit.LightString(b, "Far Lip West Lights", new List<Vector3> { new Vector3(-4.8f, h, lip), new Vector3(-3.05f, h, lip), new Vector3(-1.3f, h, lip) }, 0.4f, 0.5f, false, true, 36);
        Kit.LightString(b, "Far Lip East Lights", new List<Vector3> { new Vector3(1.3f, h, lip), new Vector3(3.05f, h, lip), new Vector3(4.8f, h, lip) }, 0.4f, 0.5f, false, true, 37);
        Kit.LightRing(b, "Site Lights", 0f, -2f, 28f, 34f, 2.6f, false, 21);
    }

    // ---- drawn by hand (2026-12-11): the bridge's works in the stuff they are built of (snow walls as cut blocks,
    // timber as logs, stone as fieldstone) ----
    List<(Vector3 foot, Vector3 size, Color c, float yaw)> worksRecorded;
    public override bool DressBuildings => false;
    public override void DrawBuildings(PuzzleBuilder b, Buildings.Hand h)
    {
        if (worksRecorded != null) { h.BoxesByColour(worksRecorded, Vector3.zero, 0f, 1.2f); h.WallDetails(worksRecorded, Vector3.zero, 0f, 1.2f); }
        // the lookout, outside only
        h.Frame(Vector3.zero, 0f);
        h.Logs('x', HutX0 - HutT, -1, HutZ0 - HutT, HutZ1 + HutT, 0f, HutHigh, true, true, new Vector4(Windows[0].x, Windows[0].y, WindowLow, WindowHigh), new Vector4(Windows[1].x, Windows[1].y, WindowLow, WindowHigh));
        h.Logs('z', HutZ0 - HutT, -1, HutX0 - HutT, HutX1, 0f, HutHigh); h.Logs('z', HutZ1 + HutT, 1, HutX0 - HutT, HutX1, 0f, HutHigh);
        foreach (Vector2 o in Windows) h.Trim('x', HutX0 - HutT, -1, o.x, o.y, WindowLow, WindowHigh, IsleKit.Red, 0.2f);
    }
}
