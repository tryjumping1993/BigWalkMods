// Prop Hunt (a scenery pack: no gourd): a big warehouse on the summit's third lobe (WinterIslePuzzle.PropHuntSpot; the
// user, 2026-12-09: "a 'prop-hunt' minigame where one player signs up as the seeker (and is blinded for 60s) while the
// other players assume the appearance of common warehouse objects ... in a large warehouse at the summit. The hunter
// gets n + 1 tries to guess, where n is the number of players. If he fails, hiders win").
//
// The building: a steel shed 44 x 30 m and 11 m high, its big doorway facing the summit, five aisles of pallet racking,
// a loading dock, a packing corner and a small office; about 150 warehouse things in 12 kinds ("Hunt Prop <Kind> <n>",
// each with a box collider) on the floor, in clusters and on the low shelves, so every kind has look-alikes; one model of
// each kind under the switched-off "Hunt Kinds/<Kind>", which Winter Walk copies to dress a hider. Beside the doorway the
// seeker's booth (no door: the seeker's screen is held dark and the host keeps them in it), with the board "SEEKER" and
// the plate players press use on ("Seeker Plate", an empty: its box is measured in Winter Walk), and over it nine lamps
// ("Hunt Lamp k On" / "Off", Winter Walk shows one or the other). "Indoors Warehouse" stops the snowfall (MineDriver).
// The round itself is Winter Walk's PropHunt.cs; "Prop Hunt Control" (PropHuntControl.cs) carries its messages.
//
// Coordinates: local metres, x across the building, +z towards the doorway (the summit), heights over the floor's top.
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public sealed class PropHuntPuzzle : PuzzleDef
{
    public override string Name => "PropHunt";
    public override int PuzzleType => 2;
    public override Vector2 Footprint => new Vector2(52f, 44f);
    public override Vector2? FixedSite => WinterIslePuzzle.PropHuntSpot;
    // the doorway (local +z) faces the summit's middle
    public override float Yaw { get { Vector2 d = WinterIslePuzzle.Summit - WinterIslePuzzle.PropHuntSpot; return Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; } }

    const float Floor = 0.25f, HalfW = 22f, HalfD = 15f, Eave = 11f, WallT = 0.3f, DoorHalf = 4.5f, DoorTop = 6.5f;
    public static readonly string[] Kinds = { "Small Box", "Big Box", "Crate", "Drum", "Barrel", "Cone", "Pallets", "Extinguisher", "Bin", "Trolley", "Paint Tins", "Ladder" };

    static readonly Color Concrete = Kit.Dry(new Color(0.46f, 0.46f, 0.47f));
    static readonly Color Cladding = new Color(0.55f, 0.6f, 0.64f);
    static readonly Color CladIn = Kit.Dry(new Color(0.62f, 0.64f, 0.66f));
    static readonly Color Steel = Kit.Dry(new Color(0.24f, 0.27f, 0.3f));
    static readonly Color Rack = Kit.Dry(new Color(0.9f, 0.42f, 0.08f).linear);
    static readonly Color Beam = Kit.Dry(new Color(0.1f, 0.3f, 0.6f).linear);
    static readonly Color Ply = Kit.Dry(new Color(0.7f, 0.58f, 0.4f).linear);
    static readonly Color Line = Kit.Dry(new Color(0.95f, 0.8f, 0.1f).linear);

    PuzzleBuilder b;
    System.Random random;

    public override void Build(PuzzleBuilder builder)
    {
        b = builder;
        random = new System.Random(7177);
        b.ClearGround(52f, 44f, 0f, 1.5f);
        b.DebugTeleport(0f, HalfD + 6f, Floor + 0.5f);
        Material snowy = IsleKit.Snowy(b), bare = IsleKit.Bare(b);

        // ---- the floor (the pad: the island draws its ground just under its top) and the apron before the doorway ----
        var pad = new MeshBuilder();
        Kit.AddBox(pad, new Vector3(0f, -1.5f, 0f), new Vector3(2f * HalfW + 2f, 1.5f + Floor, 2f * HalfD + 2f), Concrete);
        Kit.AddBox(pad, new Vector3(0f, -1.5f, HalfD + 5f), new Vector3(16f, 1.5f + Floor - 0.02f, 8f), new Color(0.5f, 0.5f, 0.52f));      // the apron takes snow
        OnRoot("Pad", pad, snowy);
        // aisle lines painted on the floor
        var paint = new MeshBuilder();
        for (int r = 0; r < 6; r++)
        {
            float x = -19.25f + r * 7f;
            Kit.AddBox(paint, new Vector3(x, Floor, -4.5f), new Vector3(0.1f, 0.012f, 18f), Line);
        }
        Kit.AddBox(paint, new Vector3(0f, Floor, 6f), new Vector3(40f, 0.012f, 0.1f), Line);
        OnRoot("Floor Lines", paint, bare, false);

        // ---- the shell: walls, the doorway, the roof, the steel frame ----
        var shell = new MeshBuilder();      // outside faces: snow on what faces up
        var inside = new MeshBuilder();     // the frame and inner lining: no snow
        float top = Floor + Eave;
        Kit.AddBox(shell, new Vector3(0f, Floor, -HalfD), new Vector3(2f * HalfW + WallT, Eave, WallT), Cladding);
        foreach (int side in new[] { -1, 1 })
            Kit.AddBox(shell, new Vector3(side * HalfW, Floor, 0f), new Vector3(WallT, Eave, 2f * HalfD), Cladding);
        float sideLen = HalfW - DoorHalf;
        foreach (int side in new[] { -1, 1 })
            Kit.AddBox(shell, new Vector3(side * (DoorHalf + sideLen / 2f), Floor, HalfD), new Vector3(sideLen + WallT / 2f, Eave, WallT), Cladding);
        Kit.AddBox(shell, new Vector3(0f, Floor + DoorTop, HalfD), new Vector3(2f * DoorHalf, Eave - DoorTop, WallT), Cladding);
        // the roof: a low pitch, ridge along x
        Kit.AddBox(shell, new Vector3(0f, top, 0f), new Vector3(2f * HalfW + 1.2f, 0.35f, 2f * HalfD + 1.2f), new Color(0.42f, 0.44f, 0.47f));
        Kit.AddBox(shell, new Vector3(0f, top + 0.35f, 0f), new Vector3(2f * HalfW + 1.2f, 0.5f, 3f), new Color(0.4f, 0.42f, 0.45f));
        // a canopy over the doorway, the dock's bumpers
        Kit.AddBox(shell, new Vector3(0f, Floor + DoorTop + 0.6f, HalfD + 1.6f), new Vector3(2f * DoorHalf + 2f, 0.25f, 3.2f), new Color(0.78f, 0.12f, 0.1f));
        foreach (int side in new[] { -1, 1 }) Kit.AddBox(shell, new Vector3(side * (DoorHalf + 0.3f), Floor, HalfD + 0.25f), new Vector3(0.4f, 0.8f, 0.3f), Kit.Dry(new Color(0.08f, 0.08f, 0.08f)));
        // inside: portal frames every 7.5 m, purlins, a lining a little inside the cladding (the cladding's inside faces
        // would otherwise be the outside's colour)
        for (float z = -HalfD + 0.4f; z <= HalfD - 0.3f; z += 7.4f)
        {
            foreach (int side in new[] { -1, 1 }) Kit.AddBox(inside, new Vector3(side * (HalfW - 0.45f), Floor, z), new Vector3(0.45f, Eave - 0.05f, 0.35f), Steel);
            Kit.AddBox(inside, new Vector3(0f, top - 0.75f, z), new Vector3(2f * HalfW - 0.9f, 0.7f, 0.3f), Steel);
        }
        for (float x = -HalfW + 3f; x < HalfW - 1f; x += 6f) Kit.AddBox(inside, new Vector3(x, top - 0.3f, 0f), new Vector3(0.18f, 0.25f, 2f * HalfD - 0.6f), Steel);
        Kit.AddBox(inside, new Vector3(0f, Floor, -HalfD + 0.18f), new Vector3(2f * HalfW - 0.4f, Eave - 0.05f, 0.04f), CladIn);
        foreach (int side in new[] { -1, 1 })
        {
            Kit.AddBox(inside, new Vector3(side * (HalfW - 0.18f), Floor, 0f), new Vector3(0.04f, Eave - 0.05f, 2f * HalfD - 0.4f), CladIn);
            Kit.AddBox(inside, new Vector3(side * (DoorHalf + sideLen / 2f), Floor, HalfD - 0.18f), new Vector3(sideLen - 0.2f, Eave - 0.05f, 0.04f), CladIn);
        }
        Kit.AddBox(inside, new Vector3(0f, top - 0.02f, 0f), new Vector3(2f * HalfW - 0.4f, 0.02f, 2f * HalfD - 0.4f), CladIn);      // the ceiling's underside
        OnRoot("Warehouse Shell", shell, snowy);
        OnRoot("Warehouse Frame", inside, bare);

        // ---- racking: five double rows from the back wall towards the doorway ----
        var racks = new MeshBuilder();
        float[] levels = { Floor + 0.12f, Floor + 2.2f, Floor + 4.3f };
        var shelfSpots = new List<Vector3>();
        for (int r = 0; r < 5; r++)
        {
            float x = -14f + r * 7f;
            const float z0 = -13.4f, z1 = 3.4f;
            for (float z = z0; z <= z1 + 0.01f; z += 2.8f)
                foreach (float dx in new[] { -0.55f, 0.55f })
                    Kit.AddBox(racks, new Vector3(x + dx, Floor, z), new Vector3(0.09f, 6.4f, 0.09f), Rack);
            foreach (float y in levels)
            {
                if (y > Floor + 1f)
                {
                    foreach (float dx in new[] { -0.55f, 0.55f }) Kit.AddBox(racks, new Vector3(x + dx, y - 0.14f, (z0 + z1) / 2f), new Vector3(0.08f, 0.14f, z1 - z0), Beam);
                    Kit.AddBox(racks, new Vector3(x, y - 0.03f, (z0 + z1) / 2f), new Vector3(1.2f, 0.03f, z1 - z0), Ply);
                }
                for (float z = z0 + 1.4f; z < z1; z += 2.8f) shelfSpots.Add(new Vector3(x, y, z));
            }
        }
        OnRoot("Racking", racks, bare);

        // ---- the office (a box room with a window) and the packing tables ----
        var office = new MeshBuilder();
        Color officeWall = Kit.Dry(new Color(0.85f, 0.83f, 0.78f));
        Kit.AddBox(office, new Vector3(-21.6f + 3f, Floor, 9f - 3f), new Vector3(6f, 3f, 0.15f), officeWall);
        Kit.AddBox(office, new Vector3(-21.6f + 6f, Floor, 9f + 0.5f), new Vector3(0.15f, 3f, 7f), officeWall);
        Kit.AddBox(office, new Vector3(-21.6f + 3f, Floor + 3f, 9.5f), new Vector3(6.2f, 0.15f, 7.2f), officeWall);
        Kit.AddBox(office, new Vector3(-21.6f + 1.5f, Floor, 9f - 3f), new Vector3(3f, 1.1f, 0.18f), officeWall);      // below the window
        foreach (float x in new[] { 9f, 13f })
        {
            Kit.AddBox(office, new Vector3(x, Floor, 10f), new Vector3(2.4f, 0.9f, 1.1f), Kit.Dry(new Color(0.55f, 0.42f, 0.28f)));
            Kit.AddBox(office, new Vector3(x, Floor + 0.9f, 10f), new Vector3(2.5f, 0.05f, 1.2f), Kit.Dry(new Color(0.75f, 0.62f, 0.42f)));
        }
        OnRoot("Office", office, bare);

        // ---- the seeker's booth, inside to the right of the doorway; its board and the tries lamps ----
        var booth = new MeshBuilder();
        Color boothWall = Kit.Dry(new Color(0.18f, 0.32f, 0.6f));
        const float bx = 17.5f, bz = 11.5f, bw = 4f, bd = 3.6f, bh = 3f;      // its middle, width, depth, height; open to -x
        Kit.AddBox(booth, new Vector3(bx, Floor, bz - bd / 2f), new Vector3(bw, bh, 0.15f), boothWall);
        Kit.AddBox(booth, new Vector3(bx, Floor, bz + bd / 2f), new Vector3(bw, bh, 0.15f), boothWall);
        Kit.AddBox(booth, new Vector3(bx + bw / 2f, Floor, bz), new Vector3(0.15f, bh, bd), boothWall);
        Kit.AddBox(booth, new Vector3(bx - bw / 2f, Floor, bz - bd / 2f + 0.6f), new Vector3(0.15f, bh, 1.2f), boothWall);
        Kit.AddBox(booth, new Vector3(bx - bw / 2f, Floor, bz + bd / 2f - 0.6f), new Vector3(0.15f, bh, 1.2f), boothWall);
        Kit.AddBox(booth, new Vector3(bx - bw / 2f, Floor + 2.2f, bz), new Vector3(0.15f, bh - 2.2f, bd), boothWall);
        Kit.AddBox(booth, new Vector3(bx, Floor + bh, bz), new Vector3(bw + 0.2f, 0.12f, bd + 0.2f), boothWall);
        OnRoot("Seeker Booth", booth, bare);
        b.Empty("Seeker Booth Inside", bx + 0.6f, bz, Floor + 0.1f, false);
        // the board on the booth's side facing the floor (its -z wall's outer face) and the plate players press use on
        IsleKit.PaintedWords(b, "Seeker Board", "Seeker", bx, bz - bd / 2f - 0.09f, 180f, 2.2f, Floor + 1.2f, 0.72f, false, 0f, true);
        Piece plate = b.Empty("Seeker Plate", bx, bz - bd / 2f - 0.1f, Floor + 1.56f, false);
        plate.Transform.rotation = b.Root.transform.rotation * Quaternion.Euler(0f, 180f, 0f);
        plate.Transform.localScale = new Vector3(2.3f, 0.8f, 0.3f);
        // nine lamps in a row over the board: "Hunt Lamp k On" glows, "Hunt Lamp k Off" is a dark disc
        var lampsOff = new MeshBuilder();
        for (int k = 1; k <= 9; k++)
        {
            float x = bx - 1.6f + (k - 1) * 0.4f, y = Floor + 2.3f;
            var off = new MeshBuilder();
            Kit.AddBall(off, Vector3.zero, 0.13f, Kit.Dry(new Color(0.12f, 0.12f, 0.12f)));
            Piece offPiece = b.MeshPiece("Hunt Lamp " + k + " Off", off.ToMesh(), bare, false);
            offPiece.Transform.position = b.WorldPoint(x, bz - bd / 2f - 0.15f, y, false);
            var on = new MeshBuilder();
            Kit.AddGlow(on, Vector3.zero, new Vector3(0.24f, 0.24f, 0.24f), 0f, new Color(1f, 0.92f, 0.75f), k * 0.3f);
            Piece onPiece = b.MeshPiece("Hunt Lamp " + k + " On", on.ToMesh(), b.ShaderMaterial("BWM/FairyLight", "Hunt Lamp Glow", m => { m.SetFloat("_Twinkle", 0.02f); m.SetFloat("_Glow", 2.6f); m.SetFloat("_Speed", 1f); }), false);
            onPiece.Transform.position = b.WorldPoint(x, bz - bd / 2f - 0.15f, y, false);
            onPiece.Go.SetActive(false);
        }

        // ---- the sign over the doorway, lights, the indoor box ----
        IsleKit.PaintedWords(b, "Prop Hunt Board", "PropHunt", 0f, HalfD + 0.2f, 0f, 5.6f, Floor + DoorTop + 1.3f, 1.6f, false);
        for (int i = 0; i < 12; i++)
        {
            float x = -15f + (i % 4) * 10f, z = -10f + (i / 4) * 9f;
            b.Empty("Room Light Warehouse " + i + " cold 14.0 1.5", x, z, top - 0.8f, false);
        }
        Piece indoors = b.Empty("Indoors Warehouse", 0f, 0f, Floor + Eave / 2f, false);
        indoors.Transform.localScale = new Vector3(2f * HalfW, Eave, 2f * HalfD);
        Kit.LightString(b, "Eave Lights", new List<Vector3> { new Vector3(-HalfW - 0.4f, top + 0.1f, HalfD + 0.4f), new Vector3(HalfW + 0.4f, top + 0.1f, HalfD + 0.4f) }, 0.06f, 0.6f, false, false, 401);
        Kit.LightString(b, "Canopy Lights", new List<Vector3> { new Vector3(-DoorHalf - 1f, Floor + DoorTop + 0.55f, HalfD + 3.2f), new Vector3(DoorHalf + 1f, Floor + DoorTop + 0.55f, HalfD + 3.2f) }, 0.05f, 0.4f, false, false, 402);

        // ---- the kinds' models (one each, switched off) and the decoys ----
        var kindRoot = new GameObject("Hunt Kinds");
        kindRoot.transform.SetParent(b.Root.transform, false);
        var meshes = new Dictionary<string, Mesh>();
        Material things = b.ShaderMaterial("BWM/Snowy", "Hunt Things", m => m.SetFloat("_SnowLine", 2f));
        foreach (string kind in Kinds)
        {
            var mb = new MeshBuilder();
            KindMesh(mb, kind);
            Mesh mesh = b.SaveMesh("Hunt Kind " + kind, mb.ToMesh());
            meshes[kind] = mesh;
            var proto = new GameObject(kind);
            proto.transform.SetParent(kindRoot.transform, false);
            proto.AddComponent<MeshFilter>().sharedMesh = mesh;
            proto.AddComponent<MeshRenderer>().sharedMaterial = things;
        }
        kindRoot.SetActive(false);

        var count = new Dictionary<string, int>();
        void Decoy(string kind, float x, float z, float y, float yaw)
        {
            count.TryGetValue(kind, out int n); count[kind] = ++n;
            var go = new GameObject("Hunt Prop " + kind + " " + n);
            go.transform.SetParent(b.Root.transform, false);
            go.transform.position = b.WorldPoint(x, z, y, false);
            go.transform.rotation = b.Root.transform.rotation * Quaternion.Euler(0f, yaw, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = meshes[kind];
            go.AddComponent<MeshRenderer>().sharedMaterial = things;
            var box = go.AddComponent<BoxCollider>();
            box.center = meshes[kind].bounds.center; box.size = meshes[kind].bounds.size;
        }
        float R(float a, float c) => a + (float)random.NextDouble() * (c - a);
        float Square() => random.Next(4) * 90f + R(-4f, 4f);
        // shelves: boxes, crates, tins, drums (every shelf spot gets one or two)
        string[] shelfKinds = { "Small Box", "Big Box", "Small Box", "Crate", "Paint Tins", "Drum" };
        foreach (Vector3 s in shelfSpots)
        {
            int many = random.Next(1, 3);
            for (int i = 0; i < many; i++) Decoy(shelfKinds[random.Next(shelfKinds.Length)], s.x + R(-0.25f, 0.25f), s.z + (many == 1 ? 0f : i == 0 ? -0.6f : 0.6f), s.y, Square());
        }
        // the floor: clusters along the aisles' ends, the dock, the packing corner and against the walls
        var floorSpots = new List<Vector2>();
        for (int r = 0; r < 6; r++) for (float z = -12f; z <= 3f; z += 3.2f) floorSpots.Add(new Vector2(-17.5f + r * 7f, z));      // in the aisles, by the racks
        for (float x = -18f; x <= 14f; x += 4f) floorSpots.Add(new Vector2(x, 7.5f));      // across the front
        for (float z = -13f; z <= 5f; z += 3f) { floorSpots.Add(new Vector2(-20.3f, z)); floorSpots.Add(new Vector2(20.3f, z)); }      // along the side walls
        for (float x = -20f; x <= 20f; x += 3.5f) floorSpots.Add(new Vector2(x, -14f));      // along the back wall
        string[] floorKinds = { "Barrel", "Drum", "Cone", "Pallets", "Extinguisher", "Bin", "Trolley", "Ladder", "Crate", "Big Box", "Small Box", "Paint Tins" };
        int k2 = 0;
        foreach (Vector2 f in floorSpots)
        {
            string kind = floorKinds[(k2++ + random.Next(3)) % floorKinds.Length];
            if (kind == "Ladder") { Decoy(kind, f.x, f.y, Floor, Square()); continue; }
            Decoy(kind, f.x + R(-0.3f, 0.3f), f.y + R(-0.3f, 0.3f), Floor, Square());
            if (random.NextDouble() < 0.35) Decoy(kind, f.x + R(0.7f, 1.1f), f.y + R(-0.4f, 0.4f), Floor, Square());      // look-alikes side by side
        }
        int total = 0; foreach (var kv in count) total += kv.Value;
        Debug.Log("[BWM] Prop Hunt: " + total + " decoys in " + count.Count + " kinds; " + shelfSpots.Count + " shelf spots");

        // ---- the link Winter Walk's round rides on ----
        b.AddCustomScript(b.Empty("Prop Hunt Control", 0f, 0f, Floor, false), "PropHuntControl");
    }

    static void AddBoxL(MeshBuilder mb, Vector3 foot, Vector3 size, Color c, float yaw = 0f) => Kit.AddBox(mb, foot, size, Lin(c), yaw);
    static void AddDiscL(MeshBuilder mb, Vector3 foot, float r, float h, Color c, int seg = 24) => Kit.AddDisc(mb, foot, r, h, Lin(c), seg);
    static Color Lin(Color c) { Color l = c.linear; l.a = c.a; return l; }

    Piece OnRoot(string name, MeshBuilder mb, Material material, bool collider = true)
    {
        Piece piece = b.MeshPiece(name, mb.ToMesh(), material, collider);
        piece.Transform.position = b.WorldPoint(0f, 0f, 0f, false);
        return piece;
    }

    // one kind's model, its foot at the origin
    static void KindMesh(MeshBuilder mb, string kind)
    {
        // (vertex colours are read as linear: the kinds' colours below are written as they should look)
        Color card = new Color(0.66f, 0.5f, 0.32f), tape = new Color(0.8f, 0.68f, 0.45f), wood = new Color(0.6f, 0.45f, 0.28f), dark = new Color(0.4f, 0.29f, 0.18f);
        switch (kind)
        {
            case "Small Box":
                AddBoxL(mb, Vector3.zero, new Vector3(0.5f, 0.4f, 0.5f), card);
                AddBoxL(mb, new Vector3(0f, 0.4f, 0f), new Vector3(0.08f, 0.005f, 0.51f), tape);
                break;
            case "Big Box":
                AddBoxL(mb, Vector3.zero, new Vector3(0.9f, 0.7f, 0.7f), card);
                AddBoxL(mb, new Vector3(0f, 0.7f, 0f), new Vector3(0.1f, 0.005f, 0.71f), tape);
                break;
            case "Crate":
                AddBoxL(mb, Vector3.zero, new Vector3(1f, 0.8f, 1f), wood);
                foreach (float y in new[] { 0.05f, 0.7f }) foreach (int s in new[] { -1, 1 })
                {
                    AddBoxL(mb, new Vector3(0f, y, s * 0.505f), new Vector3(1.01f, 0.08f, 0.02f), dark);
                    AddBoxL(mb, new Vector3(s * 0.505f, y, 0f), new Vector3(0.02f, 0.08f, 1.01f), dark);
                }
                break;
            case "Drum":
                AddDiscL(mb, Vector3.zero, 0.3f, 0.88f, new Color(0.15f, 0.35f, 0.75f), 20);
                AddDiscL(mb, new Vector3(0.12f, 0.88f, 0f), 0.05f, 0.03f, new Color(0.9f, 0.9f, 0.9f), 10);
                break;
            case "Barrel":
                AddDiscL(mb, Vector3.zero, 0.3f, 0.9f, new Color(0.7f, 0.12f, 0.08f), 20);
                foreach (float y in new[] { 0.3f, 0.6f }) AddDiscL(mb, new Vector3(0f, y, 0f), 0.31f, 0.03f, new Color(0.45f, 0.08f, 0.05f), 20);
                break;
            case "Cone":
                AddBoxL(mb, Vector3.zero, new Vector3(0.42f, 0.04f, 0.42f), new Color(0.15f, 0.15f, 0.15f));
                for (int i = 0; i < 8; i++)
                {
                    float r = Mathf.Lerp(0.16f, 0.04f, i / 7f);
                    AddDiscL(mb, new Vector3(0f, 0.04f + i * 0.08f, 0f), r, 0.08f, i == 3 || i == 4 ? new Color(0.95f, 0.95f, 0.95f) : new Color(1f, 0.45f, 0.05f), 14);
                }
                break;
            case "Pallets":
                for (int p = 0; p < 3; p++)
                {
                    float y = p * 0.15f;
                    foreach (float x in new[] { -0.5f, 0f, 0.5f }) AddBoxL(mb, new Vector3(x, y, 0f), new Vector3(0.1f, 0.1f, 1f), wood);
                    for (float z = -0.45f; z <= 0.46f; z += 0.15f) AddBoxL(mb, new Vector3(0f, y + 0.1f, z), new Vector3(1.2f, 0.03f, 0.1f), new Color(0.72f, 0.58f, 0.38f));
                }
                break;
            case "Extinguisher":
                AddDiscL(mb, Vector3.zero, 0.09f, 0.5f, new Color(0.8f, 0.08f, 0.06f), 14);
                AddDiscL(mb, new Vector3(0f, 0.5f, 0f), 0.04f, 0.08f, new Color(0.15f, 0.15f, 0.15f), 10);
                AddBoxL(mb, new Vector3(0.06f, 0.56f, 0f), new Vector3(0.14f, 0.03f, 0.04f), new Color(0.15f, 0.15f, 0.15f));
                break;
            case "Bin":
                AddBoxL(mb, new Vector3(0f, 0.06f, 0f), new Vector3(0.6f, 0.95f, 0.72f), new Color(0.12f, 0.4f, 0.18f));
                AddBoxL(mb, new Vector3(0f, 1.01f, -0.02f), new Vector3(0.64f, 0.05f, 0.78f), new Color(0.1f, 0.32f, 0.14f));
                foreach (int s in new[] { -1, 1 }) AddDiscL(mb, new Vector3(s * 0.26f, 0f, 0.3f), 0.08f, 0.06f, new Color(0.1f, 0.1f, 0.1f), 10);
                break;
            case "Trolley":
                foreach (int s in new[] { -1, 1 }) AddBoxL(mb, new Vector3(s * 0.22f, 0.1f, 0f), new Vector3(0.04f, 1.25f, 0.04f), new Color(0.2f, 0.2f, 0.22f));
                for (float y = 0.4f; y < 1.3f; y += 0.4f) AddBoxL(mb, new Vector3(0f, y, 0f), new Vector3(0.44f, 0.03f, 0.03f), new Color(0.2f, 0.2f, 0.22f));
                AddBoxL(mb, new Vector3(0f, 0.05f, 0.14f), new Vector3(0.44f, 0.02f, 0.28f), new Color(0.2f, 0.2f, 0.22f));
                foreach (int s in new[] { -1, 1 }) AddDiscL(mb, new Vector3(s * 0.26f, 0f, -0.06f), 0.11f, 0.06f, new Color(0.08f, 0.08f, 0.08f), 12);
                break;
            case "Paint Tins":
                for (int i = 0; i < 3; i++) AddDiscL(mb, new Vector3(0f, i * 0.19f, 0f), 0.14f, 0.18f, i == 1 ? new Color(0.85f, 0.85f, 0.88f) : new Color(0.72f, 0.74f, 0.78f), 14);
                break;
            case "Ladder":
                foreach (int s in new[] { -1, 1 }) AddBoxL(mb, new Vector3(s * 0.25f, 0f, 0f), new Vector3(0.05f, 1.8f, 0.12f), new Color(0.75f, 0.76f, 0.78f));
                for (float y = 0.3f; y < 1.8f; y += 0.3f) AddBoxL(mb, new Vector3(0f, y, 0f), new Vector3(0.5f, 0.04f, 0.1f), new Color(0.75f, 0.76f, 0.78f));
                AddBoxL(mb, new Vector3(0f, 1.8f, 0f), new Vector3(0.56f, 0.06f, 0.16f), new Color(0.85f, 0.2f, 0.1f));
                break;
        }
    }
}
