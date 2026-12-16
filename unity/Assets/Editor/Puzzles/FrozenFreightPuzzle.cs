// Frozen Freight (the ice island, 2026-12-16): "pushing ice blocks of proper symbol into the right places (the blocks can only be pushed in four
// directions depending on what sides the player has access to), and only one player can know where the blocks need to pushed by viewing a
// top-down map of the grid in an isolated room that they have to communicate the information to another player who is also isolated from the
// puzzle, but can communicate information. The other players move the blocks."
//
// A walled yard of 9 by 8 cells of 2 m with ten pillars, and six great blocks of ice, each with its own symbol. A press of use on a block from the cell
// beside it pushes it one cell straight away, if the cell beyond is free. Nothing in the yard says where a block belongs. The map room (shut in, sound-proof)
// has the yard's plan on its wall with every symbol in its place; its microphone plays in the relay room only. The relay room (shut in as well) sees neither, hears the map
// room and the yard, and speaks to the yard. In a lobby of two the map room's line goes to the yard itself. A block home lights its mark on the plan. A block
// in a corner is lost: the red button by the gate sets the blocks back where they stood. Every deal can be solved (it is dealt backwards from its solution: winterwalk\IceRules.cs).
//
// Winter Walk's IcePuzzles.Freight.cs plays it, by these names: "Freight Yard" (cell 0's middle on the floor; cells of 2 m along its x and z), "Freight Pillar n",
// "Freight Entrance n", "Freight Block k", "Freight Plan" (cell 0 on the plan; its cells PlanCell apart along its x and y), "Freight Mark k", "Freight Home k", "Freight Reset" (a box).
using Bwm;
using UnityEngine;

public sealed class FrozenFreightPuzzle : PuzzleDef
{
    public override string Name => "FrozenFreight";
    public override bool Underground => true;
    public override float? FixedHeight => IceIsle.Level;
    public override Vector2? FixedSite => IceIsle.Middle + IceIsle.Freight;
    public override Vector2 Footprint => new Vector2(60f, 54f);

    const int Cols = 9, RowsN = 8; const float C = 2f, Z0 = -11f, PlanCell = 0.24f, MapX = -7.5f, RelayX = 7.5f, RoomZ = 13.2f;
    static readonly string[] Plan = { "..#...#..", ".........", "#..#.#..#", ".........", "..#...#..", ".........", "#..#.#..#", "........." };      // (row 0, the south, first; tools/tests/Ice.cs has it too)
    static float X(int c) => (c - 4) * C;
    static float Z(int r) => Z0 + r * C;

    public override void Build(PuzzleBuilder b)
    {
        var k = new IceKit(b, "freight"); b.DebugTeleport(-3f, -18f, 1.5f);
        float x1 = 4.5f * C, zs = Z0 - C / 2f, zn = Z(RowsN - 1) + C / 2f; const float T = 0.7f, High = 3.4f;

        // the yard: a floor of clear ice with the cells cut into it, walls of blocks, pillars
        var floor = new MeshBuilder(); IceKit.Block(floor, -x1, x1, -0.6f, 0.1f, zs, zn, new Color(0.8f, 0.98f, 1.05f, 0f)); k.Put("Freight Floor", floor, k.deep);
        var lines = new MeshBuilder(); Color groove = new Color(0.78f, 0.9f, 1f);
        for (int c = 0; c <= Cols; c++) IceKit.Block(lines, -x1 + c * C - 0.025f, -x1 + c * C + 0.025f, 0.09f, 0.108f, zs, zn, groove); for (int r = 0; r <= RowsN; r++) IceKit.Block(lines, -x1, x1, 0.09f, 0.107f, zs + r * C - 0.025f, zs + r * C + 0.025f, groove);
        k.Put("Freight Lines", lines, k.bare, false);
        var walls = new MeshBuilder(); Color w = IceKit.Pale; const float Gate = 0.95f;
        IceKit.Block(walls, -x1 - T, -x1, -0.8f, High, zs - T, zn + T, w); IceKit.Block(walls, x1, x1 + T, -0.8f, High, zs - T, zn + T, w); IceKit.Block(walls, -x1, x1, -0.8f, High, zn, zn + T, w);
        IceKit.Block(walls, -x1, -Gate, -0.8f, High, zs - T, zs, w); IceKit.Block(walls, Gate, x1, -0.8f, High, zs - T, zs, w); IceKit.Block(walls, -Gate, Gate, 2.6f, High, zs - T, zs, w);
        k.Put("Freight Walls", walls, k.ice);
        // (the yard's floor is 10 cm up, and a player does not climb an upright edge, however low: a slope through the gate)
        var sill = new MeshBuilder(); Vector3 s0 = new Vector3(-Gate, -0.03f, zs - T - 0.5f), s1 = new Vector3(Gate, -0.03f, zs - T - 0.5f), s2 = new Vector3(Gate, 0.105f, zs + 0.05f), s3 = new Vector3(-Gate, 0.105f, zs + 0.05f);
        IceIsle.Face(sill, s0, s1, s2, Vector3.up, IceKit.Pale); IceIsle.Face(sill, s0, s2, s3, Vector3.up, IceKit.Pale); k.Put("Freight Sill", sill, k.ice);
        var crest = new MeshBuilder(); var random = new System.Random(77);
        for (int i = 0; i < 46; i++)
        {
            float t = (float)random.NextDouble(); int side = random.Next(4); Vector3 p = side == 0 ? new Vector3(-x1 - T / 2f, High - 0.3f, Mathf.Lerp(zs, zn, t)) : side == 1 ? new Vector3(x1 + T / 2f, High - 0.3f, Mathf.Lerp(zs, zn, t)) : new Vector3(Mathf.Lerp(-x1, x1, t), High - 0.3f, side == 2 ? zn + T / 2f : zs - T / 2f);
            IceIsle.Spire(crest, p, Vector3.up + new Vector3((float)random.NextDouble() - 0.5f, 0f, (float)random.NextDouble() - 0.5f) * 0.5f, 0.7f + 1.3f * (float)random.NextDouble(), 0.2f + 0.16f * (float)random.NextDouble(), i, w);
        }
        k.Put("Freight Crest", crest, k.ice, false);
        k.Mark("Freight Yard", new Vector3(X(0), 0.1f, Z(0)), Quaternion.identity, Vector3.one);
        var pillars = new MeshBuilder();
        for (int r = 0; r < RowsN; r++) for (int c = 0; c < Cols; c++) if (Plan[r][c] == '#')
        {
            IceKit.Cut(pillars, new Vector3(X(c), -0.1f, Z(r)), new Vector3(1.86f, 2.5f, 1.86f), 0.14f, new Color(0.62f, 0.78f, 0.92f, 1f)); IceIsle.Spire(pillars, new Vector3(X(c), 2.2f, Z(r)), Vector3.up, 1.5f, 0.5f, r * 9 + c, new Color(0.62f, 0.78f, 0.92f, 1f));
            b.Empty("Freight Pillar " + (r * Cols + c), X(c), Z(r), 0.1f, false);
        }
        k.Put("Freight Pillars", pillars, k.ice); b.Empty("Freight Entrance 4", X(4), Z(0), 0.1f, false);

        // the blocks: 1.7 m of clear ice, its symbol on every side and on top
        Material block = IceIsle.Ice(b, "Ice Block", 2f, 0.8f, true, m => { m.SetFloat("_Cracks", 1.2f); m.SetFloat("_Light", 0.05f); });
        var cube = new MeshBuilder(); IceKit.Cut(cube, Vector3.zero, new Vector3(1.72f, 1.6f, 1.72f), 0.09f, new Color(0.95f, 1.05f, 1.1f, 0f)); Mesh cubeMesh = b.SaveMesh("Freight Block", cube.ToMesh());
        for (int i = 0; i < 6; i++)
        {
            Piece p = k.Thing("Freight Block " + i, cubeMesh, block, new Vector3(X(1 + i + (i > 2 ? 1 : 0)), 0.1f, Z(3)), Quaternion.identity, false);
            BoxCollider box = p.Go.AddComponent<BoxCollider>(); box.size = new Vector3(1.8f, 1.6f, 1.8f); box.center = new Vector3(0f, 0.8f, 0f);
            var sym = new MeshBuilder(); for (int s = 0; s < 4; s++) { Quaternion q = Quaternion.Euler(0f, s * 90f, 0f); IceKit.Symbol(sym, i, new Vector3(0f, 0.82f, 0f) + q * new Vector3(0f, 0f, 0.864f), q, 1.3f); }
            IceKit.Symbol(sym, i, new Vector3(0f, 1.604f, 0f), Quaternion.Euler(-90f, 180f, 0f), 1.3f);
            k.Thing("Symbol", b.SaveMesh("Freight Symbol " + i, sym.ToMesh()), k.symbols, Vector3.zero, Quaternion.identity, false, p.Transform);
        }

        // the button that sets the blocks back, on a post outside the gate
        var post = new MeshBuilder(); Kit.AddBox(post, new Vector3(2.1f, -0.2f, zs - T - 0.9f), new Vector3(0.34f, 1.25f, 0.34f), IsleKit.DarkWood); Kit.AddBox(post, new Vector3(2.1f, 1.05f, zs - T - 0.9f), new Vector3(0.5f, 0.07f, 0.5f), IsleKit.Gold); k.Put("Freight Post", post, k.bare);
        var knob = new MeshBuilder(); Kit.AddDisc(knob, new Vector3(2.1f, 1.12f, zs - T - 0.9f), 0.17f, 0.09f, new Color(0.85f, 0.1f, 0.08f), 20); k.Put("Freight Knob", knob, k.bare, false);
        k.Mark("Freight Reset", new Vector3(2.1f, 1.12f, zs - T - 0.9f), Quaternion.identity, new Vector3(0.62f, 0.5f, 0.62f));

        // the two rooms
        k.Room("Map Room", MapX, RoomZ, 2.3f, 2.1f, "BFE4FF"); k.Room("Relay Room", RelayX, RoomZ, 2.3f, 2.1f, "FFD9A8");
        float face = RoomZ + 2.1f - 0.05f; var plan = new MeshBuilder(); const float PlanY = 0.72f; Vector3 origin = new Vector3(MapX - 4f * PlanCell, PlanY, face - 0.03f);
        Kit.AddBox(plan, new Vector3(MapX, PlanY - PlanCell / 2f - 0.07f, face), new Vector3(PlanCell * 9f + 0.14f, PlanCell * 8f + 0.14f, 0.05f), IsleKit.Gold); Kit.AddBox(plan, new Vector3(MapX, PlanY - PlanCell / 2f - 0.02f, face - 0.012f), new Vector3(PlanCell * 9f + 0.04f, PlanCell * 8f + 0.04f, 0.05f), new Color(0.1f, 0.14f, 0.2f));
        for (int r = 0; r < RowsN; r++) for (int c = 0; c < Cols; c++)
            Kit.AddBox(plan, new Vector3(MapX + (c - 4) * PlanCell, PlanY + (r - 0.5f) * PlanCell + 0.008f, face - 0.022f), new Vector3(PlanCell - 0.016f, PlanCell - 0.016f, 0.05f), Plan[r][c] == '#' ? new Color(0.02f, 0.03f, 0.05f) : new Color(0.82f, 0.9f, 1f));
        Kit.AddBox(plan, new Vector3(MapX, PlanY - PlanCell / 2f - 0.065f, face - 0.03f), new Vector3(PlanCell, 0.05f, 0.05f), IsleKit.Red);      // (the gate)
        k.Put("Freight Plan Board", plan, k.bare, false);
        k.Mark("Freight Plan", origin + new Vector3(0f, 0f, -0.025f), Quaternion.identity, Vector3.one);
        for (int i = 0; i < 6; i++)
        {
            var m = new MeshBuilder(); IceKit.Symbol(m, i, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), PlanCell - 0.02f); k.Thing("Freight Mark " + i, b.SaveMesh("Freight Mark " + i, m.ToMesh()), k.symbols, origin + new Vector3(i * PlanCell, 0f, -0.03f), Quaternion.identity, false).Go.SetActive(false);
            var h = new MeshBuilder(); Kit.AddGlow(h, Vector3.zero, new Vector3(PlanCell - 0.004f, PlanCell - 0.004f, 0.006f), 0f, new Color(0.25f, 1f, 0.35f), 0f); k.Thing("Freight Home " + i, b.SaveMesh("Freight Home " + i, h.ToMesh()), k.glow, origin + new Vector3(i * PlanCell, 0f, -0.026f), Quaternion.identity, false).Go.SetActive(false);
        }

        // the lines: map room to relay room, relay room to yard, yard to relay room; in a lobby of two the map room speaks to the yard
        Piece Speaker(string n, float x, float z, float y, float yaw) => b.Part("Intercom Speaker", x, z, y, yaw, false).Named(n);
        Piece yard1 = Speaker("Yard Speaker West", -x1 + 0.1f, Z(5), 2.5f, 90f), yard2 = Speaker("Yard Speaker East", x1 - 0.1f, Z(2), 2.5f, -90f), relay = Speaker("Relay Speaker", RelayX, face, 1.95f, 180f);
        Piece Mic(string n, float x, float z, float yaw, params Piece[] to) { Piece m = b.Part("Intercom Mic", x, z, 1.25f, yaw, false).Named(n); foreach (Piece s in to) Sdk.Add(m.Component("PuzzleIntercom"), "speakers", s.Component("PuzzleIntercomSpeaker")); return m; }
        Piece two = IsleKit.Lobby(b, "Two", true, false, false), more = IsleKit.Lobby(b, "More", false, true, true);
        Mic("Map Mic Two", MapX - 2.26f, RoomZ, 90f, yard1, yard2).Under(two); Mic("Map Mic", MapX - 2.26f, RoomZ, 90f, relay).Under(more);
        Mic("Relay Mic", RelayX, face, 180f, yard1, yard2); Mic("Yard Mic", -3.2f, zs + 0.04f, 0f, relay);

        var tables = new MeshBuilder(); Kit.AddBox(tables, new Vector3(RelayX - 1.7f, 0.04f, RoomZ + 0.3f), new Vector3(0.8f, 0.8f, 1.6f), IsleKit.Wood); k.Put("Relay Table", tables, k.bare);
        IsleKit.StartCorner(b, -6f, -19f, 0f, true, 0f, false);
        Kit.LightRing(b, "Site Lights", 0f, -1f, 52f, 46f, 2.8f, false, 511);
    }
}
