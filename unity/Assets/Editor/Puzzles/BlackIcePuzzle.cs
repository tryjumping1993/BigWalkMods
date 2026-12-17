// Black Ice (the ice island, 2026-12-16): "blindly navigating icy paths with the help of your friends".
//
// A field of 99 plates of ice, 9 by 11, over a pit. Only a winding way of 26 plates or more holds, dealt afresh by the host at the start;
// every other plate gives way. The walker wears the blindfold (the turnstile lets nobody on without it, and whoever takes it off is put out).
// Two watch towers stand beside the field, each with a map of it on a table, but the west tower's map shows the way in the odd rows only and the
// east tower's in the even ones: the two guides have to hand the walker over to each other at every row. (With two players both maps show it all.)
// A fall puts the walker back on the bank they set out from; the third fall deals the way afresh. The field has to be crossed three times, there,
// back and there, each time by a new way. No clock. Jetpacks and hookshots do not help: a crossing counts only plate by plate.
//
// Winter Walk's IcePuzzles.BlackIce.cs plays it, by these names: "Black Field" (the first plate's middle, its frame the field's), "Plate n" (0..98, row
// by row from the south), "Map W n" / "Map E n", "Black Cross k", "Black Life k", "Black South" / "Black North" (the banks). Metres from the root, +z north.
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public sealed class BlackIcePuzzle : PuzzleDef
{
    public override string Name => "BlackIce";
    public override bool Underground => true;
    public override float? FixedHeight => IceIsle.Level;
    public override Vector2? FixedSite => IceIsle.Middle + IceIsle.BlackIce;
    public override Vector2 Footprint => new Vector2(52f, 60f);

    const int Cols = 9, RowsN = 11;
    const float C = 1.9f, Z0 = -7f, Top = 3f, TowerX = 15f, TowerZ = 2.5f, Deck = 6.2f;
    static float X(int c) => (c - 4) * C;
    static float Z(int r) => Z0 + r * C;

    public override void Build(PuzzleBuilder b)
    {
        var k = new IceKit(b, "black"); b.DebugTeleport(-4f, -24f, 1.5f);
        float x1 = 4.5f * C, zs = Z0 - C / 2f, zn = Z(10) + C / 2f, south = zs - 3.2f, north = zn + 3.2f; const float T = 0.6f;

        // the basin: the pit's walls and floor, the two banks
        var basin = new MeshBuilder(); Color wall = IceKit.Pale;
        IceKit.Block(basin, -x1 - T, -x1, -0.8f, Top, south, north, wall); IceKit.Block(basin, x1, x1 + T, -0.8f, Top, south, north, wall);
        IceKit.Block(basin, -x1, x1, -0.8f, Top, south, zs, wall); IceKit.Block(basin, -x1, x1, -0.8f, Top, zn, north, wall);
        k.Put("Black Basin", basin, k.ice);
        var floor = new MeshBuilder(); IceKit.Block(floor, -x1, x1, -0.8f, 0.05f, zs, zn, IceKit.Dark); var random = new System.Random(8);
        for (int i = 0; i < 60; i++) IceIsle.Spire(floor, new Vector3(-x1 + 0.5f + (float)random.NextDouble() * (2f * x1 - 1f), 0f, zs + 0.5f + (float)random.NextDouble() * (zn - zs - 1f)), Vector3.up + new Vector3((float)random.NextDouble() - 0.5f, 0f, (float)random.NextDouble() - 0.5f) * 0.7f, 0.25f + 0.5f * (float)random.NextDouble(), 0.12f, i, IceKit.Dark, 0f);
        k.Put("Black Pit", floor, k.deep);
        // posts of ice under the field's corners of plates, so that a plate rests on something
        var stilts = new MeshBuilder();
        for (int r = 0; r <= RowsN; r++) for (int c = 0; c <= Cols; c++) IceIsle.Icicle(stilts, new Vector3(-x1 + c * C, Top - 0.2f, zs + r * C), 2.9f, 0.16f, r * 10 + c, IceKit.Dark);
        k.Put("Black Stilts", stilts, k.deep, false);

        // the plates: three cuts of ice, all alike to the eye
        var plates = new Mesh[3];
        for (int v = 0; v < 3; v++) { var mb = new MeshBuilder(); IceKit.Cut(mb, new Vector3(0f, -0.16f, 0f), new Vector3(C - 0.05f, 0.16f, C - 0.05f), 0.035f, new Color(0.86f, 1f, 1.06f, 0f)); plates[v] = b.SaveMesh("Plate " + v, mb.ToMesh()); }
        Piece field = k.Mark("Black Field", new Vector3(X(0), Top, Z(0)), Quaternion.identity, Vector3.one);
        for (int r = 0; r < RowsN; r++) for (int c = 0; c < Cols; c++)
        {
            Piece p = k.Thing("Plate " + (r * Cols + c), plates[(r * 7 + c * 3) % 3], k.plate, new Vector3(X(c), Top, Z(r)), Quaternion.Euler(0f, 90f * ((r * 5 + c) % 4), 0f), false);
            BoxCollider box = p.Go.AddComponent<BoxCollider>(); box.size = new Vector3(C, 0.16f, C); box.center = new Vector3(0f, -0.08f, 0f);
        }

        // rails round it all; the turnstile in the south bank's, up a flight of stairs from a porch
        var look = new MeshBuilder(); var solid = new MeshBuilder(); Vector3 V(float x, float z, float y = Top) => new Vector3(x, y, z); float ex = x1 + T / 2f; Color rc = IceKit.Clear; const float GateX = 4.2f, Gap = 1.07f;
        IceKit.Rail(look, solid, V(-ex, south + 0.1f), V(-ex, north - 0.1f), 2.2f, rc); IceKit.Rail(look, solid, V(ex, south + 0.1f), V(ex, north - 0.1f), 2.2f, rc); IceKit.Rail(look, solid, V(-ex, north - 0.1f), V(ex, north - 0.1f), 2.2f, rc);
        IceKit.Rail(look, solid, V(-ex, south + 0.1f), V(GateX - Gap, south + 0.1f), 2.4f, rc); IceKit.Rail(look, solid, V(GateX + Gap, south + 0.1f), V(ex, south + 0.1f), 2.4f, rc);
        var porch = new MeshBuilder(); float pz = south - 2.8f; IceKit.Block(porch, GateX - 2.4f, GateX + 2.4f, -0.8f, Top, pz, south, wall); k.Put("Black Porch", porch, k.ice);
        IceKit.Rail(look, solid, V(GateX - 2.35f, south), V(GateX - 2.35f, pz), 1.1f, rc); IceKit.Rail(look, solid, V(GateX + 2.35f, south), V(GateX + 2.35f, pz), 1.1f, rc); IceKit.Rail(look, solid, V(GateX - 2.35f, pz), V(GateX - 1.1f, pz), 1.1f, rc); IceKit.Rail(look, solid, V(GateX + 1.1f, pz), V(GateX + 2.35f, pz), 1.1f, rc);
        var steps = new MeshBuilder(); k.Stairs("Black Stairs", steps, V(GateX, pz - 5.6f, 0f), V(GateX, pz), 2f, IceKit.Pale);
        IceKit.Block(look, GateX - Gap - 0.15f, GateX + Gap + 0.15f, Top + 2.32f, Top + 2.6f, south - 0.05f, south + 0.25f, rc);
        Piece gate = IsleKit.BlindGate(b, GateX, south + 0.1f, 0f, Top, false);
        IsleKit.BlindfoldHook(b, GateX - 2f, south - 1.4f, 90f, Top, false); IsleKit.BlindfoldHook(b, GateX + 2f, south - 1.4f, -90f, Top, false, " Two");

        // the towers, west and east: a deck, a table with the map, stairs on the outer side
        foreach (float s in new[] { -1f, 1f })
        {
            string w = s < 0f ? "W" : "E"; float tx = s * TowerX; var t = new MeshBuilder();
            foreach (float px in new[] { -1.8f, 1.8f }) foreach (float pzz in new[] { -1.8f, 1.8f }) IceIsle.Spire(t, new Vector3(tx + px, -0.8f, TowerZ + pzz), Vector3.up, Deck + 0.75f, 0.42f, (int)(px * 10f + pzz * 3f + s), IceKit.Pale, 0f);
            IceKit.Block(t, tx - 2.2f, tx + 2.2f, Deck - 0.3f, Deck, TowerZ - 2.2f, TowerZ + 2.2f, IceKit.Pale);
            float outer = tx + s * 3.1f; IceKit.Block(t, Mathf.Min(outer - 0.9f, outer + 0.9f), Mathf.Max(outer - 0.9f, outer + 0.9f), Deck - 0.3f, Deck, TowerZ - 0.3f, TowerZ + 2.2f, IceKit.Pale);
            k.Put("Black Tower " + w, t, k.ice);
            k.Stairs("Black Tower Stairs " + w, steps, new Vector3(outer, 0f, TowerZ - 0.3f - 10.8f), new Vector3(outer, Deck, TowerZ - 0.3f), 1.8f, IceKit.Pale);
            float inner = tx - s * 2.1f, back = tx + s * 2.1f;
            IceKit.Rail(look, solid, V(inner, TowerZ - 2.1f, Deck), V(inner, TowerZ + 2.1f, Deck), 1.0f, rc); IceKit.Rail(look, solid, V(inner, TowerZ - 2.1f, Deck), V(back, TowerZ - 2.1f, Deck), 1.0f, rc);
            IceKit.Rail(look, solid, V(inner, TowerZ + 2.1f, Deck), V(outer + s * 0.85f, TowerZ + 2.1f, Deck), 1.0f, rc); IceKit.Rail(look, solid, V(outer + s * 0.85f, TowerZ + 2.1f, Deck), V(outer + s * 0.85f, TowerZ - 0.3f, Deck), 1.0f, rc); IceKit.Rail(look, solid, V(back, TowerZ - 2.1f, Deck), V(back, TowerZ - 0.35f, Deck), 1.0f, rc);

            // the map: the field in small, lying as the field lies, tilted to whoever stands behind it
            const float cell = 0.125f; Quaternion tilt = Quaternion.Euler(0f, 0f, -s * 34f); Vector3 mid = new Vector3(tx - s * 1.45f, Deck + 1.12f, TowerZ);
            var table = new MeshBuilder(); Kit.AddBox(table, new Vector3(mid.x, Deck, mid.z), new Vector3(0.5f, 0.7f, 1.2f), IsleKit.DarkWood); k.Put("Black Table " + w, table, k.bare);
            var board = new MeshBuilder(); Kit.AddBox(board, new Vector3(0f, -0.06f, 0f), new Vector3(cell * 9f + 0.16f, 0.05f, cell * 11f + 0.1f), new Color(0.07f, 0.1f, 0.15f, 0f));
            for (int r = 0; r < RowsN; r++)
            {
                for (int c = 0; c < Cols; c++) Kit.AddBox(board, new Vector3((c - 4) * cell, -0.01f, (r - 5) * cell), new Vector3(cell - 0.012f, 0.008f, cell - 0.012f), new Color(0.2f, 0.27f, 0.36f, 0f));
                foreach (float e in new[] { -1f, 1f }) Kit.AddBox(board, new Vector3(e * (cell * 4.5f + 0.04f), -0.01f, (r - 5) * cell), new Vector3(0.05f, 0.014f, cell - 0.02f), IceKit.Rows[r % 5]);
            }
            k.Thing("Black Map " + w, b.SaveMesh("Black Map " + w, board.ToMesh()), k.bare, mid, tilt, true);
            var lit = new MeshBuilder(); Kit.AddBox(lit, Vector3.zero, new Vector3(cell - 0.02f, 0.014f, cell - 0.02f), new Color(0.35f, 0.95f, 1f)); Mesh tile = b.SaveMesh("Map Tile " + w, lit.ToMesh());
            for (int n = 0; n < Cols * RowsN; n++) k.Thing("Map " + w + " " + n, tile, k.crystal, mid + tilt * new Vector3((n % Cols - 4) * cell, 0f, (n / Cols - 5) * cell), tilt, false).Go.SetActive(false);
            b.Empty("Room Light Night Black " + w + " A8DCFF 7 1.1", tx, TowerZ, Deck + 2.6f, false);
        }
        k.Put("Black Steps", steps, k.ice, false);

        // posts in five colours along both sides, a row each, as on the maps' edges
        var posts = new MeshBuilder();
        for (int r = 0; r < RowsN; r++) foreach (float s in new[] { -1f, 1f }) { Kit.AddBox(posts, new Vector3(s * (ex + 0.28f), Top - 0.4f, Z(r)), new Vector3(0.2f, 3.1f, 0.2f), IceKit.Rows[r % 5]); Kit.AddDisc(posts, new Vector3(s * (ex + 0.28f), Top + 2.7f, Z(r)), 0.2f, 0.14f, IceKit.Rows[r % 5], 12); }
        k.Put("Black Posts", posts, k.bare, false);

        // over the north bank an arch with three stars for the crossings and, under them, three flames for the falls left
        var arch = new MeshBuilder(); float az = north - 0.1f; foreach (float s in new[] { -1f, 1f }) IceIsle.Spire(arch, new Vector3(s * 4.2f, Top - 0.5f, az), Vector3.up - Vector3.right * s * 0.06f, 5.8f, 0.5f, s < 0f ? 5 : 6, IceKit.Pale, 0f);
        IceKit.Block(arch, -4.1f, 4.1f, Top + 3.1f, Top + 4.6f, az - 0.15f, az + 0.15f, IceKit.Pale); k.Put("Black Arch", arch, k.firm);
        for (int i = 0; i < 3; i++)
        {
            float x = (1 - i) * 1.9f; var off = new MeshBuilder(); Kit.AddStar(off, new Vector3(x, Top + 4.05f, az - 0.2f), 0.4f, 0.08f, new Color(0.16f, 0.22f, 0.3f)); k.Put("Black Cross Off " + i, off, k.bare, false);
            var on = new MeshBuilder(); Kit.AddStar(on, Vector3.zero, 0.43f, 0.1f, new Color(1f, 0.8f, 0.3f)); k.Thing("Black Cross " + i, b.SaveMesh("Black Cross " + i, on.ToMesh()), k.crystal, new Vector3(x, Top + 4.05f, az - 0.21f), Quaternion.identity, false).Go.SetActive(false);
            var life = new MeshBuilder(); Kit.AddGlow(life, Vector3.zero, new Vector3(0.3f, 0.36f, 0.12f), 0f, new Color(0.5f, 0.9f, 1f), i * 0.3f); k.Thing("Black Life " + i, b.SaveMesh("Black Life " + i, life.ToMesh()), k.glow, new Vector3(x, Top + 3.4f, az - 0.22f), Quaternion.identity, false);
        }
        k.Put("Black Rails", look, k.deep, false); k.Put("Black Rails Solid", solid, k.ice).Go.GetComponent<MeshRenderer>().enabled = false;
        k.Mark("Black South", V(0f, zs - 1.5f, Top), Quaternion.identity, Vector3.one); k.Mark("Black North", V(0f, zn + 1.5f, Top), Quaternion.Euler(0f, 180f, 0f), Vector3.one);

        // nobody on the field or its banks without the blindfold (BlindWatch)
        Piece putOut = b.Empty("Put Out", GateX, pz - 7.6f, 0.2f, false); putOut.Transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        Component watch = b.AddCustomScript(b.Empty("Blind Watch", 0f, 0f, 0f, false), "BlindWatch");
        Sdk.Set(watch, "boxMin", new Vector3(-x1 - 0.2f, 0.2f, south + 0.35f)); Sdk.Set(watch, "boxMax", new Vector3(x1 + 0.2f, Top + 2.0f, north)); Sdk.Set(watch, "putOut", putOut.Transform); Sdk.Add(watch, "gates", gate.Transform);
        Sdk.Set(watch, "gateSkip", 1.2f); Sdk.Set(watch, "cooldown", 1.5f); Sdk.Set(watch, "interval", 0.25f); Sdk.Set(watch, "dropHeld", true); Sdk.Set(watch, "onlyWhileRunning", false);

        IsleKit.StartCorner(b, -6f, -19.5f, 0f, true, 0f, false);
        Kit.LightRing(b, "Site Lights", 0f, 0f, 46f, 52f, 2.8f, false, 501);
    }
}
