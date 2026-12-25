// Prop Hunt (a scenery pack: no gourd): a big warehouse on the summit's third lobe (WinterIslePuzzle.PropHuntSpot; the
// user, 2026-12-09: "a 'prop-hunt' minigame where one player signs up as the seeker (and is blinded for 60s) while the
// other players assume the appearance of common warehouse objects ... in a large warehouse at the summit. The hunter
// gets n + 1 tries to guess, where n is the number of players. If he fails, hiders win"; 2026-12-10: "Transform the
// warehouse into a much larger, much denser, highly detailed environment. The ceiling should be higher, there should be
// some verticality to the level (i.e., ways for players to get to different heights within the warehouse)").
//
// The building: a steel portal-frame shed 52 x 50 m, 20 m to the eaves and 22.6 to the ridge, on the lobe's level ground
// (it is level 48 to 100 m out from the summit and about 52 m across: the island is not changed; a concrete plinth shows
// where the ground falls away at the back corners). Its doorway faces the summit. Four levels:
//   - the floor: five double rows of 9.6 m pallet racking in the middle, the docks, packing benches, a conveyor, a forklift,
//     the seeker's booth, a Christmas tree; under the mezzanines bulk storage, a cage, a break room, lockers, a tool cage;
//   - L1 at 5 m: the back mezzanine (full width) and the side block's first floor (the glazed office, archive shelving);
//   - L2 at 10 m: the back tier and the side block's top (archive, Christmas storage);
//   - L3 at 15 m: catwalks hung from the roof, along the right wall and across over the racking, with a platform.
// The ways up: a ramp along the right wall to L1 (11 degrees), and four straight steel stairs (20 degrees: players climb
// that, and not 35 to 45): floor to L1 by the side block, L1 to L2 on the back mezzanine, L2 to L3 up the right wall, and
// L3 down to L2 over the side block, so the levels make a loop. A stair's steps are drawn only: players walk on a smooth
// hidden slope under them ("Warehouse Solid", collider only), as the Crystal Cavern's walkway does. Every edge over the
// floor is railed, low enough to jump over (RailH; the user, 2026-12-24: "make the railings in the warehouse shorter so players
// can jump over them, and so they can crawl under shelves"): what stops a player is as high as what they see. Until then an
// unseen wall 1.7 m high kept everyone in. (A fall over 4 m still dazes a player, and they drop what they hold: from one tier
// of a pick module to the next is 2.5 m.) The railings' colliders are "Hunt Clear Rails", which the seeker's guess looks through.
//
// About 900 warehouse things in 24 kinds ("Hunt Prop <Kind> <n>": an empty with a box collider each; what you see of them is
// merged with the others in its cell), on the racks' first four levels, on the floor, on every deck and the catwalks, so
// every kind has look-alikes; one model of each kind under the switched-off "Hunt Kinds/<Kind>", which Winter Walk copies to
// dress a hider. The kinds' models are drawn the same way as the merged things (same material, flat faces, no shadow),
// so a disguise is not the odd one out. Inside, everything is drawn with BWM/Picture lit as a room (_Indoor 1), not by
// the sun and the sky's blue, in cells about 13 x 12.5 x 5 m so each picks its own four nearest lamps. Beside the doorway
// the seeker's booth (no door: the seeker's screen is held dark and the host keeps them in it), with the board "SEEKER"
// and, on its back wall, the button players press use on ("Seeker Plate", an empty: its scale is its box; only from inside
// the hut, "Seeker Booth Room"), and over the front nine
// lamps ("Hunt Lamp k On" / "Off"). "Indoors Warehouse" (the whole shell) stops the snowfall (MineDriver) and is the
// round's "inside" (PropHunt.cs). "Prop Hunt Control" (PropHuntControl.cs) carries the round's messages.
//
// Coordinates: local metres, x across the building (+x on the right of someone walking in at the doorway... facing the
// back wall, +x is on their left: the ramp and the booth are on the +x side), +z towards the doorway (the summit),
// heights over the root's level (the floor's top is F).
using System.Collections.Generic;
using Bwm;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class PropHuntPuzzle : PuzzleDef
{
    public override string Name => "PropHunt";
    public override int PuzzleType => 2;
    public override Vector2 Footprint => new Vector2(60f, 62f);
    // the building's middle, 75 m out from the summit along the lobe's line (the lobe's own middle is 72 m out)
    public const float Out = 75f;
    public static Vector2 Site { get { Vector2 s = WinterIslePuzzle.Summit; return s + (WinterIslePuzzle.PropHuntSpot - s).normalized * Out; } }
    public override Vector2? FixedSite => Site;
    // the doorway (local +z) faces the summit's middle
    public override float Yaw { get { Vector2 d = WinterIslePuzzle.Summit - Site; return Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; } }

    // (the floor's top is 0.75 m over the lobe's ground: the island's drifts, grass and a rock under the footprint, which
    // the island planted round the first, smaller warehouse, stood through a floor 0.25 m up; what still would is covered)
    const float F = 0.75f, HW = 26f, HD = 25f, E = 20f, Ridge = 2.6f, WT = 0.3f, DoorHalf = 5f, DoorTop = 8f;
    const float L1 = F + 5f, L2 = F + 10f, L3 = F + 15f;
    const float Grade = 0.36f;      // every stair: 20 degrees
    static readonly float Run = 5f / Grade;      // a stair's run for 5 m of rise (13.9 m)
    // (the order is the network's: Winter Walk's PropHunt.Kinds must be the same list)
    public static readonly string[] Kinds = { "Small Box", "Big Box", "Crate", "Drum", "Barrel", "Cone", "Pallets", "Extinguisher", "Bin", "Trolley", "Paint Tins", "Ladder",
        "Cable Reel", "Gas Bottle", "Tyres", "Toolbox", "Bucket", "Sacks", "Jerry Can", "Present", "Filing Cabinet", "Office Chair", "Pallet Jack", "Wrapped Pallet",
        "IBC Tank", "Roll Cage", "Bale", "Water Cooler", "Floor Fan", "Safety Barrier" };
    // The two pick modules where the pallet racking stood (2026-12-12, the user: "Redesign the warehouse to have more of
    // tiered mezzanine structure throughout; players can't easily access the tall storage racks, making them somewhat
    // pointless"): each 13 m across, three double rows of shelving with walkways at four tiers. Across a module: an outer
    // walkway (1.4 m), a row (2.2: two racks back to back, each 1 m deep, facing out), an aisle (1.8), a row, an aisle, a
    // row, an outer walkway. Along it: a back walkway (z -12.6 to -11.2), six bays of 2.8 m (to z 5.6), a front walkway (to
    // 7.0) and the stair tower (to 9.9). Grated walkways at F + 2.5, 5, 7.5 and 10 over the walkways and aisles below; the
    // top one covers the whole module (its roof). Every band of 2.5 m has two shelves on each rack face, the lower level
    // with the walkway, so every shelf is in a hider's reach. (2026-12-10, the user, of the old racking: the middle row went
    // and the equipment bay stands where it was: it still does, between the modules.)
    static readonly float[] ModX = { -16f, 5.8f };      // each module's west edge
    const float ModW = 13f, MZ0 = -11.2f, MBay = 2.8f, MWalk = 1.4f, MRow = 2.2f, MAisle = 1.8f; const int MBays = 6;
    const float MZ1 = MZ0 + MBays * MBay;               // the bays' front end (5.6)
    const float MBack = MZ0 - MWalk, MFront = MZ1 + MWalk;      // the walkways' outer edges (-12.6, 7.0)
    const float TierH = 2.5f, ShelfUp = 1.4f, TopY = F + 4f * TierH;      // a band's height, its upper shelf, the roof (F + 10)
    // (ShelfUp less a beam of 0.13 leaves 1.27 m under a band's upper shelf: a crouched player is 1.15 m tall. At 1.2, until
    // 2026-12-24, it left 1.07 and nobody could get under.) Two bays in three of each row hold goods as they fall; the third is
    // kept bare on both faces at every level a player walks on, so there is always a way to crawl through a row
    static bool CrawlBay(int row, int level, int bay) => (bay + row + level) % 3 == 1;
    const float RailH = 0.6f;      // every railing's height: a jump lifts a player 1.03 m
    static float TierY(int t) => F + t * TierH;         // t 1..4: the walkways' tops (t 0: the floor)
    static float RowX(int m, int r) => ModX[m] + MWalk + MRow / 2f + r * (MRow + MAisle);
    static float AisleX(int m, int a) => ModX[m] + MWalk + MRow + MAisle / 2f + a * (MRow + MAisle);
    // the stair towers: flights in two bands before the front walkway, switching back at landings 1.4 m long
    static readonly float[] StairX = { -13.2f, 8.6f };   // where each tower's flights start (its west landing is 1.4 m west of it)
    const float BandA0 = 7.1f, BandA1 = 8.45f, BandB0 = 8.55f, BandB1 = 9.9f, Landing = 1.4f;
    static readonly float Flight = TierH / Grade;        // a flight's run for one band (6.94 m)
    // the terraces up the right wall (where the ramp was): three steps, each 2.5 m higher, z -14 (the back mezzanine) to 4
    const float Step1X = 18.8f, Step2X = 21.1f, Step3X = 23.4f, StepWall = HW - 0.35f, StepZ0 = -14f, StepZ1 = 4f;

    // ---- the texture array's layers (tools/warehouse_art.py writes them in this order; the build checks its list)
    const int LWhite = 0, LConcrete = 1, LConcreteWall = 2, LLiner = 3, LPaint = 4, LUpright = 5, LGalv = 6, LGrating = 7, LChecker = 8, LHazard = 9, LChip = 10, LRubber = 11,
        LPlastic = 12, LCard = 13, LWood = 14, LFilm = 15, LFabric = 16, LBrushed = 17, LCarpet = 18, LBlock = 19, LGrp = 20, LPaper = 21, LDecal = 22, LSack = 23;
    static readonly string[] LayerNames = { "white", "concrete_floor", "concrete_wall", "liner_sheet", "paint_steel", "rack_upright", "galvanised", "grating", "checker_plate",
        "hazard_stripes", "chipboard_deck", "rubber", "plastic", "cardboard", "wood", "stretch_film", "fabric", "brushed_metal", "carpet_tile", "blockwork", "grp_panel",
        "wrapping_paper", "decals", "sacking" };
    // each layer's repeat in metres, whether its grain runs along a face's long edge, and the decals' places (from the JSON)
    static Vector2[] tileM = new Vector2[24];
    static bool[] grainL = new bool[24];
    static readonly Dictionary<string, Vector4> decalRect = new Dictionary<string, Vector4>();

    // A surface: a layer and its tint (a plain colour is painted steel of that colour)
    struct Sf
    {
        public int layer; public Color tint;
        public Sf(int layer, Color tint) { this.layer = layer; this.tint = tint; }
        public static implicit operator Sf(Color c) => new Sf(LPaint, c);
    }

    // colours as they should look (vertex colours are read as linear)
    static Color C(float r, float g, float b) => Kit.Dry(new Color(r, g, b).linear);      // indoors
    static Color S(float r, float g, float b) => new Color(r, g, b).linear;      // outdoors: takes snow where it faces up
    static Color Lin(float r, float g, float b) => Kit.Dry(new Color(r, g, b).linear);
    static Sf On(int layer, float k = 1f) => new Sf(layer, Kit.Dry(new Color(k, k, k)));      // a full-colour layer, k its brightness
    static Sf On(int layer, float r, float g, float bl) => new Sf(layer, C(r, g, bl));        // a tinted layer
    static readonly Sf Concrete = On(LConcrete), ConcreteDark = new Sf(LWhite, C(0.16f, 0.16f, 0.16f)), Lining = On(LLiner, 0.9f, 0.91f, 0.9f), Upstand = On(LConcreteWall);
    static readonly Sf Steel = On(LPaint, 0.3f, 0.34f, 0.38f), SteelLight = On(LPaint, 0.62f, 0.65f, 0.68f), Galv = On(LGalv, 0.9f, 0.91f, 0.92f);
    static readonly Sf Upright = On(LUpright, 0.13f, 0.3f, 0.62f), RackBeam = On(LPaint, 0.96f, 0.46f, 0.08f), WireDeck = On(LGrating, 0.78f, 0.8f, 0.82f);
    static readonly Sf Yellow = On(LPaint, 0.98f, 0.78f, 0.08f), Black = On(LPaint, 0.08f, 0.08f, 0.09f), White = On(LWhite, 0.93f, 0.93f, 0.92f), Red = On(LPaint, 0.78f, 0.1f, 0.08f), Green = On(LPaint, 0.12f, 0.55f, 0.25f);
    static readonly Sf Grating = On(LGrating, 0.72f, 0.74f, 0.76f), Mezz = On(LChip), WallPaint = On(LBlock, 0.9f, 0.88f, 0.82f), Wood = On(LWood), BoothBlue = On(LPaint, 0.18f, 0.32f, 0.6f);
    static readonly Sf UprightPaint = On(LPaint, 0.13f, 0.3f, 0.62f), Hazard = On(LHazard), Checker = On(LChecker, 0.75f, 0.77f, 0.8f), Rubber = On(LRubber, 0.1f, 0.1f, 0.1f), FloorPaint = On(LWhite, 1f, 1f, 1f);
    static readonly Sf Carpet = On(LCarpet, 0.34f, 0.38f, 0.47f), Brushed = On(LBrushed, 0.8f, 0.81f, 0.83f), Card = On(LCard), Film = On(LFilm, 0.86f, 0.89f, 0.92f), Grp = On(LGrp, 0.92f, 0.95f, 1f);

    enum M { In, Room, Things, Glow }
    PuzzleBuilder b;
    System.Random random;
    Material matShell, matIn, matGlow;
    readonly Dictionary<int, MeshBuilder> cells = new Dictionary<int, MeshBuilder>();
    MeshBuilder shell, solid, clear, plinth;
    readonly List<(float x0, float x1, float z0, float z1, float y)> roofs = new List<(float, float, float, float, float)>();
    int lightNo, decoys;

    public override void Build(PuzzleBuilder builder)
    {
        b = builder;
        random = new System.Random(7177);
        // (meshes of earlier builds that this one does not make again would stay in the folder: clear it)
        foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/Puzzles/PropHunt/Meshes" }))
            UnityEditor.AssetDatabase.DeleteAsset(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
        cells.Clear(); roofs.Clear(); count.Clear(); geo.Clear(); decoyBoxes.Clear(); shelves.Clear(); lamps.Clear(); lightNo = 0; decoys = 0;
        shell = new MeshBuilder(); solid = new MeshBuilder(); clear = new MeshBuilder(); plinth = new MeshBuilder();
        b.ClearGround(60f, 62f, 0f, 2f);
        b.DebugTeleport(0f, HD + 6f, F + 0.5f);
        matShell = IsleKit.Snowy(b);
        LoadLayers(out Texture2DArray albedo, out Texture2DArray normals);
        matIn = b.ShaderMaterial("BWM/Warehouse", "Warehouse Inside", m =>
        {
            m.SetTexture("_Albedo", albedo); m.SetTexture("_Normals", normals);
            m.SetFloat("_NormalStrength", 1f); m.SetFloat("_Shine", 1f);
        });
        matGlow = b.ShaderMaterial("BWM/FairyLight", "Hunt Lamp Glow", m => { m.SetFloat("_Twinkle", 0.02f); m.SetFloat("_Glow", 2.6f); m.SetFloat("_Speed", 1f); });

        // the decks (the daylight's bake asks what is under them)
        roofs.Add((-HW, HW, -HD, -14f, L1)); roofs.Add((-HW, -17f, -14f, 10f, L1));
        roofs.Add((-HW, HW, -HD, -18f, L2)); roofs.Add((-HW, -17f, -18f, 10f, L2));

        Ground();
        Outside();
        Steelwork();
        PickModules();
        Mezzanines();
        Ways();
        Terraces();
        Rooms();
        FrontZone();
        EquipmentBay();
        Services();
        Lamps();
        Christmas();
        Booth();
        Panel();
        Things();
        Finish();
    }

    // ---------------------------------------------------------------- building blocks

    MeshBuilder Cell(M m, Vector3 at)
    {
        int ix = Mathf.Clamp(Mathf.FloorToInt((at.x + HW) / 13f), 0, 3), iz = Mathf.Clamp(Mathf.FloorToInt((at.z + HD) / 12.5f), 0, 3);
        int iy = Mathf.Clamp(Mathf.FloorToInt((at.y - F + 0.4f) / 5f), 0, 3);
        int key = (((int)m * 4 + iy) * 4 + iz) * 4 + ix;
        if (!cells.TryGetValue(key, out MeshBuilder mb)) cells[key] = mb = new MeshBuilder();
        return mb;
    }

    void Box(M m, float x, float y, float z, float sx, float sy, float sz, Sf s, float yaw = 0f)
    {
        var foot = new Vector3(x, y, z);
        TBox(Cell(m, foot), foot, new Vector3(sx, sy, sz), s, yaw);
    }
    void Solid(float x, float y, float z, float sx, float sy, float sz, float yaw = 0f) => Kit.AddBox(solid, new Vector3(x, y, z), new Vector3(sx, sy, sz), Color.white, yaw);
    void Both(M m, float x, float y, float z, float sx, float sy, float sz, Sf s, float yaw = 0f) { Box(m, x, y, z, sx, sy, sz, s, yaw); Solid(x, y, z, sx, sy, sz, yaw); }
    void ShellBox(float x, float y, float z, float sx, float sy, float sz, Color c, float yaw = 0f) => Kit.AddBox(shell, new Vector3(x, y, z), new Vector3(sx, sy, sz), c, yaw);
    void Glow(float x, float y, float z, float sx, float sy, float sz, Color c, float yaw = 0f) => Kit.AddGlow(Cell(M.Glow, new Vector3(x, y, z)), new Vector3(x, y, z), new Vector3(sx, sy, sz), yaw, c, (float)random.NextDouble() * 6f);
    void Line(M m, Vector3 a, Vector3 c0, float w, float d, Sf s) => Beam(Cell(m, (a + c0) * 0.5f), a, c0, w, d, s);
    // a label, a sign, a print: one of the decal layer's pictures on a w x h quad centred at c, its right and up along
    // 'right' and 'upv', seen from cross(upv, right)
    void Decal(M m, Vector3 c, Vector3 right, Vector3 upv, float w, float h, string name) => Pic(Cell(m, c), c, right, upv, w, h, name);

    // ---------------------------------------------------------------- textured building blocks
    // Every face carries its layer (the second UV) and its place in the layer (the first UV, in repeats: metres over the
    // layer's size), worked out in the shape's own frame, so a thing's texture goes where the thing goes and a hider's
    // disguise (the same triangles) matches the real ones.

    static Vector2 UV(int layer, float u, float v) { Vector2 t = tileM[layer]; return new Vector2(u / t.x, v / t.y); }

    // A box (AddBox's shape and faces): u along each side's bottom edge (as seen from outside: not mirrored) and v up;
    // a layer with grain turns it so u runs along the face's longer edge
    static void TBox(MeshBuilder mb, Vector3 foot, Vector3 size, Sf s, float yaw = 0f)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        float hx = size.x / 2f, hz = size.z / 2f, h = size.y;
        int L = s.layer; bool g = grainL[L]; Color c = s.tint;
        mb.Tag = L;
        var lo = new[] { new Vector2(-hx, -hz), new Vector2(hx, -hz), new Vector2(hx, hz), new Vector2(-hx, hz) };
        Vector3 P(Vector2 p, float y) => foot + q * new Vector3(p.x, y, p.y);
        for (int i = 0; i < 4; i++)
        {
            Vector2 a = lo[i], bq = lo[(i + 1) % 4], e = (bq - a).normalized;
            float ua = Vector2.Dot(a, e), ub = Vector2.Dot(bq, e), len = Mathf.Abs(ub - ua);
            bool swap = g && h > len;
            Vector2 W(float along, float up) => swap ? UV(L, up, along) : UV(L, along, up);
            mb.QuadUV(P(a, 0f), P(bq, 0f), P(bq, h), P(a, h), W(ua, 0f), W(ub, 0f), W(ub, h), W(ua, h), c, c, c, c);
        }
        bool swapTop = g && size.z > size.x;
        Vector2 T(Vector2 p) => swapTop ? UV(L, p.y, p.x) : UV(L, p.x, p.y);
        mb.QuadUV(P(lo[0], h), P(lo[1], h), P(lo[2], h), P(lo[3], h), T(lo[0]), T(lo[1]), T(lo[2]), T(lo[3]), c, c, c, c);
        mb.QuadUV(P(lo[0], 0f), P(lo[3], 0f), P(lo[2], 0f), P(lo[1], 0f), T(lo[0]), T(lo[3]), T(lo[2]), T(lo[1]), c, c, c, c);
    }

    // a flat face's place in a layer: u along its longest edge, v across, both from 'origin' (shared by the shape's faces)
    static void FaceQuad(MeshBuilder mb, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 origin, Sf s)
    {
        Vector3 n = Vector3.Cross(p1 - p0, p3 - p0);
        if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(p2 - p1, p0 - p1);
        n.Normalize();
        Vector3 e = p1 - p0, e2 = p2 - p1, e3 = p3 - p2, e4 = p0 - p3;
        Vector3 best = e;
        foreach (Vector3 x in new[] { e2, e3, e4 }) if (x.sqrMagnitude > best.sqrMagnitude) best = x;
        Vector3 u = (best - n * Vector3.Dot(best, n)).normalized, v = Vector3.Cross(n, u);
        int L = s.layer; mb.Tag = L;
        Vector2 W(Vector3 p) => UV(L, Vector3.Dot(p - origin, u), Vector3.Dot(p - origin, v));
        mb.QuadUV(p0, p1, p2, p3, W(p0), W(p1), W(p2), W(p3), s.tint, s.tint, s.tint, s.tint);
    }
    static void FaceTri(MeshBuilder mb, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 origin, Vector3 uAxis, Vector3 vAxis, Sf s)
    {
        int L = s.layer; mb.Tag = L;
        Vector2 W(Vector3 p) => UV(L, Vector3.Dot(p - origin, uAxis), Vector3.Dot(p - origin, vAxis));
        mb.TriUV(p0, p1, p2, W(p0), W(p1), W(p2), s.tint);
    }

    // a picture of the decal layer on a quad (as Decal)
    static void Pic(MeshBuilder mb, Vector3 c, Vector3 right, Vector3 upv, float w, float h, string name)
    {
        if (!decalRect.TryGetValue(name, out Vector4 r)) throw new System.Exception("The warehouse's decals have no " + name);
        Vector3 hr = right.normalized * (w * 0.5f), hu = upv.normalized * (h * 0.5f);
        Color col = Kit.Dry(Color.white);
        mb.Tag = LDecal;
        mb.QuadUV(c - hr - hu, c + hr - hu, c + hr + hu, c - hr + hu, new Vector2(r.x, r.y), new Vector2(r.z, r.y), new Vector2(r.z, r.w), new Vector2(r.x, r.w), col, col, col, col);
    }

    // A mesh from a builder with its corners shared where position, normal, colour, layer and texture place agree: the
    // builder gives every triangle its own three, which for flat faces is a third more than they need. Tangents for the
    // normal maps are worked out after.
    static Mesh Welded(MeshBuilder mb)
    {
        Mesh m = mb.ToMesh();
        Vector3[] v = m.vertices, n = m.normals; Color[] c = m.colors; Vector2[] uv = m.uv, tag = m.uv2; int[] t = m.triangles;
        bool tags = tag != null && tag.Length == v.Length;
        var map = new Dictionary<(int, int, int, int, int, int, int, int, int, int, int, int), int>();
        var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nc = new List<Color>(); var nu = new List<Vector2>(); var nt = new List<Vector2>();
        var remap = new int[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            int layer = tags ? Mathf.RoundToInt(tag[i].x) : 0;
            var key = (Mathf.RoundToInt(v[i].x * 2000f), Mathf.RoundToInt(v[i].y * 2000f), Mathf.RoundToInt(v[i].z * 2000f), Mathf.RoundToInt(n[i].x * 500f), Mathf.RoundToInt(n[i].y * 500f), Mathf.RoundToInt(n[i].z * 500f),
                Mathf.RoundToInt(c[i].r * 1000f) * 1024 + layer, Mathf.RoundToInt(c[i].g * 1000f), Mathf.RoundToInt(c[i].b * 1000f), Mathf.RoundToInt(uv[i].x * 8192f), Mathf.RoundToInt(uv[i].y * 8192f), Mathf.RoundToInt(c[i].a * 100f));
            if (!map.TryGetValue(key, out int j)) { j = nv.Count; map[key] = j; nv.Add(v[i]); nn.Add(n[i]); nc.Add(c[i]); nu.Add(uv[i]); nt.Add(new Vector2(layer, 0f)); }
            remap[i] = j;
        }
        for (int i = 0; i < t.Length; i++) t[i] = remap[t[i]];
        m.Clear();
        m.indexFormat = nv.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        m.SetVertices(nv); m.SetNormals(nn); m.SetColors(nc); m.SetUVs(0, nu); m.SetUVs(1, nt); m.SetTriangles(t, 0);
        m.RecalculateTangents();
        m.RecalculateBounds();
        return m;
    }

    // an upright band round something round (its outside only: a hoop, a label)
    static void Band(MeshBuilder mb, Vector3 foot, float r, float h, Sf s, int seg = 12) => Frustum(mb, foot, r, r, h, s, seg, false, false);

    // a six-faced solid from its four lower and four upper corners, in AddBox's order (so its faces wind the same way)
    static void Hexa(MeshBuilder mb, Vector3[] lo, Vector3[] hi, Sf s)
    {
        Vector3 o = lo[0];
        for (int i = 0; i < 4; i++) FaceQuad(mb, lo[i], lo[(i + 1) % 4], hi[(i + 1) % 4], hi[i], o, s);
        FaceQuad(mb, hi[0], hi[1], hi[2], hi[3], o, s);
        FaceQuad(mb, lo[0], lo[3], lo[2], lo[1], o, s);
    }

    // a bar from a to b, w across and d deep (its middle on the line)
    static void Beam(MeshBuilder mb, Vector3 a, Vector3 b, float w, float d, Sf s)
    {
        Vector3 dir = (b - a).normalized;
        Vector3 side = Vector3.Cross(Vector3.up, dir);
        if (side.sqrMagnitude < 1e-6f) side = Vector3.right; else side.Normalize();
        Vector3 up = Vector3.Cross(dir, side);
        Vector3 sd = side * (w * 0.5f), u = up * (d * 0.5f);
        Hexa(mb, new[] { a - sd - u, a + sd - u, b + sd - u, b - sd - u }, new[] { a - sd + u, a + sd + u, b + sd + u, b - sd + u }, s);
    }

    // a sloping slab: its top from a to b (the middle of each end), w wide, t thick
    static void Ramp(MeshBuilder mb, Vector3 a, Vector3 b, float w, float t, Sf s)
    {
        Vector3 flat = b - a; flat.y = 0f;
        Vector3 sd = Vector3.Cross(Vector3.up, flat.normalized) * (w * 0.5f), dn = Vector3.down * t;
        Hexa(mb, new[] { a - sd + dn, a + sd + dn, b + sd + dn, b - sd + dn }, new[] { a - sd, a + sd, b + sd, b - sd }, s);
    }

    // a round bar from a to b: u round it, v along it
    static void Tube(MeshBuilder mb, Vector3 a, Vector3 b, float r, Sf s, int seg = 10, bool caps = true)
    {
        Vector3 d = (b - a).normalized; float len = (b - a).magnitude;
        Vector3 x = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized, y = Vector3.Cross(d, x);
        int L = s.layer; Color c = s.tint;
        for (int i = 0; i < seg; i++)
        {
            float a0 = 2f * Mathf.PI * i / seg, a1 = 2f * Mathf.PI * (i + 1) / seg;
            Vector3 r0 = (x * Mathf.Cos(a0) + y * Mathf.Sin(a0)) * r, r1 = (x * Mathf.Cos(a1) + y * Mathf.Sin(a1)) * r;
            mb.Tag = L;
            mb.QuadUV(a + r0, b + r0, b + r1, a + r1, UV(L, a0 * r, 0f), UV(L, a0 * r, len), UV(L, a1 * r, len), UV(L, a1 * r, 0f), c, c, c, c);
            if (caps) { FaceTri(mb, b, b + r0, b + r1, b, x, y, s); FaceTri(mb, a, a + r1, a + r0, a, x, y, s); }
        }
    }

    // an upright round thing narrowing from r0 at its foot to r1 at h: u round it, v up
    static void Frustum(MeshBuilder mb, Vector3 foot, float r0, float r1, float h, Sf s, int seg = 16, bool top = true, bool bottom = false)
    {
        Vector3 up = foot + Vector3.up * h;
        int L = s.layer; Color c = s.tint; float rm = (r0 + r1) * 0.5f;
        for (int i = 0; i < seg; i++)
        {
            float a0 = 2f * Mathf.PI * i / seg, a1 = 2f * Mathf.PI * (i + 1) / seg;
            var u0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)); var u1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            mb.Tag = L;
            mb.QuadUV(foot + u0 * r0, foot + u1 * r0, up + u1 * r1, up + u0 * r1, UV(L, a0 * rm, 0f), UV(L, a1 * rm, 0f), UV(L, a1 * rm, h), UV(L, a0 * rm, h), c, c, c, c);
            if (top) FaceTri(mb, up, up + u1 * r1, up + u0 * r1, up, Vector3.right, Vector3.forward, s);
            if (bottom) FaceTri(mb, foot, foot + u0 * r0, foot + u1 * r0, foot, Vector3.right, Vector3.forward, s);
        }
    }
    // a round slab (Kit.AddDisc's shape, textured)
    static void Disc(MeshBuilder mb, Vector3 foot, float r, float h, Sf s, int seg = 24) => Frustum(mb, foot, r, r, h, s, seg, true, false);

    // an upright ring (a tyre, a hoop): outer radius ro, inner ri
    static void Ring(MeshBuilder mb, Vector3 foot, float ro, float ri, float h, Sf s, int seg = 18)
    {
        Vector3 up = foot + Vector3.up * h;
        int L = s.layer; Color c = s.tint;
        Vector3 X = Vector3.right, Z = Vector3.forward;
        for (int i = 0; i < seg; i++)
        {
            float a0 = 2f * Mathf.PI * i / seg, a1 = 2f * Mathf.PI * (i + 1) / seg;
            var u0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)); var u1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            mb.Tag = L;
            mb.QuadUV(foot + u0 * ro, foot + u1 * ro, up + u1 * ro, up + u0 * ro, UV(L, a0 * ro, 0f), UV(L, a1 * ro, 0f), UV(L, a1 * ro, h), UV(L, a0 * ro, h), c, c, c, c);
            mb.QuadUV(foot + u1 * ri, foot + u0 * ri, up + u0 * ri, up + u1 * ri, UV(L, a1 * ri, 0f), UV(L, a0 * ri, 0f), UV(L, a0 * ri, h), UV(L, a1 * ri, h), c, c, c, c);
            FaceTri(mb, up + u0 * ri, up + u1 * ro, up + u0 * ro, up, X, Z, s); FaceTri(mb, up + u0 * ri, up + u1 * ri, up + u1 * ro, up, X, Z, s);
            FaceTri(mb, foot + u0 * ri, foot + u0 * ro, foot + u1 * ro, foot, X, Z, s); FaceTri(mb, foot + u0 * ri, foot + u1 * ro, foot + u1 * ri, foot, X, Z, s);
        }
    }

    // ---------------------------------------------------------------- the texture array, from tools/warehouse_art.py
    static float Num(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    void LoadLayers(out Texture2DArray albedo, out Texture2DArray normals)
    {
        const string dir = "Assets/Textures/Warehouse/";
        string json = System.IO.Path.Combine(Application.dataPath, "Textures/Warehouse/WarehouseLayers.json");
        if (!System.IO.File.Exists(json)) throw new System.Exception("No warehouse textures in " + dir + ": run tools\\warehouse_art.py");
        string text = System.IO.File.ReadAllText(json);
        // the bracketed (or braced) value after a key, brackets balanced
        string After(string key, char open, char close)
        {
            int at = text.IndexOf("\"" + key + "\"");
            if (at < 0) throw new System.Exception("WarehouseLayers.json has no " + key);
            int s = text.IndexOf(open, at), depth = 0;
            for (int i = s; i < text.Length; i++)
            {
                if (text[i] == open) depth++;
                else if (text[i] == close && --depth == 0) return text.Substring(s + 1, i - s - 1);
            }
            throw new System.Exception("WarehouseLayers.json's " + key + " is not closed");
        }
        var names = new List<string>();
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(After("names", '[', ']'), "\"([^\"]*)\"")) names.Add(m.Groups[1].Value);
        if (names.Count != LayerNames.Length) throw new System.Exception("WarehouseLayers.json has " + names.Count + " layers, not " + LayerNames.Length);
        for (int i = 0; i < names.Count; i++) if (names[i] != LayerNames[i]) throw new System.Exception("WarehouseLayers.json's layer " + i + " is " + names[i] + ", not " + LayerNames[i]);
        string num = "\\s*([-+0-9.eE]+)\\s*";
        int k = 0;
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(After("metres", '[', ']'), "\\[" + num + "," + num + "\\]"))
            if (k < 24) tileM[k++] = new Vector2(Mathf.Max(0.01f, Num(m.Groups[1].Value)), Mathf.Max(0.01f, Num(m.Groups[2].Value)));
        if (k != 24) throw new System.Exception("WarehouseLayers.json has " + k + " sizes");
        k = 0;
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(After("grain", '[', ']'), "(true|false)")) if (k < 24) grainL[k++] = m.Value == "true";
        decalRect.Clear();
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(After("decals", '{', '}'), "\"([^\"]+)\"\\s*:\\s*\\[" + num + "," + num + "," + num + "," + num + "\\]"))
            decalRect[m.Groups[1].Value] = new Vector4(Num(m.Groups[2].Value), Num(m.Groups[3].Value), Num(m.Groups[4].Value), Num(m.Groups[5].Value));
        int columns = Mathf.RoundToInt(Num(System.Text.RegularExpressions.Regex.Match(text, "\"columns\"" + "\\s*:" + num).Groups[1].Value));
        int rows = Mathf.RoundToInt(Num(System.Text.RegularExpressions.Regex.Match(text, "\"rows\"" + "\\s*:" + num).Groups[1].Value));
        albedo = ImportArray(dir + "WarehouseAlbedo.png", columns, rows, true);
        normals = ImportArray(dir + "WarehouseNormals.png", columns, rows, false);
    }

    // a grid of layers imported as a texture array (Unity slices it left to right, top to bottom), mipmapped, anisotropic
    static Texture2DArray ImportArray(string path, int columns, int rows, bool srgb)
    {
        var imp = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.TextureImporter;
        if (imp == null) { UnityEditor.AssetDatabase.ImportAsset(path); imp = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.TextureImporter; }
        if (imp == null) throw new System.Exception("No " + path + ": run tools\\warehouse_art.py");
        var st = new UnityEditor.TextureImporterSettings();
        imp.ReadTextureSettings(st);
        bool change = st.textureShape != UnityEditor.TextureImporterShape.Texture2DArray || st.flipbookColumns != columns || st.flipbookRows != rows || st.sRGBTexture != srgb
            || st.textureType != UnityEditor.TextureImporterType.Default || st.alphaIsTransparency || !st.mipmapEnabled || st.aniso != 8 || st.wrapMode != TextureWrapMode.Repeat || st.filterMode != FilterMode.Trilinear;
        var pc = imp.GetPlatformTextureSettings("Standalone");
        if (!pc.overridden || pc.format != UnityEditor.TextureImporterFormat.BC7 || pc.maxTextureSize < 8192 || imp.npotScale != UnityEditor.TextureImporterNPOTScale.None) change = true;
        if (change)
        {
            st.textureType = UnityEditor.TextureImporterType.Default;
            st.textureShape = UnityEditor.TextureImporterShape.Texture2DArray;
            st.flipbookColumns = columns; st.flipbookRows = rows;
            st.sRGBTexture = srgb; st.alphaIsTransparency = false; st.alphaSource = UnityEditor.TextureImporterAlphaSource.FromInput;
            st.mipmapEnabled = true; st.aniso = 8; st.wrapMode = TextureWrapMode.Repeat; st.filterMode = FilterMode.Trilinear;
            imp.SetTextureSettings(st);
            imp.maxTextureSize = 8192;
            imp.npotScale = UnityEditor.TextureImporterNPOTScale.None;      // (the grid is 6144 wide: scaled, every layer would be resampled)
            pc.overridden = true; pc.format = UnityEditor.TextureImporterFormat.BC7; pc.maxTextureSize = 8192;
            imp.SetPlatformTextureSettings(pc);
            imp.SaveAndReimport();
        }
        var tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2DArray>(path);
        if (tex == null) throw new System.Exception(path + " did not import as a texture array");
        return tex;
    }

    void Paint(float x0, float z0, float x1, float z1, float w, Sf c, float lift = 0.006f)
    {
        float len = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0));
        int n = Mathf.Max(1, Mathf.CeilToInt(len / 6f));
        float yaw = Mathf.Atan2(x1 - x0, z1 - z0) * Mathf.Rad2Deg;
        for (int i = 0; i < n; i++)
        {
            float ta = (i + 0.5f) / n;
            Box(M.In, Mathf.Lerp(x0, x1, ta), F, Mathf.Lerp(z0, z1, ta), w, lift, len / n + 0.002f, c, yaw);
        }
    }

    // a railing along a level edge from a to b (a.y the floor's top): yellow posts, rails and toe board you see, and a thin
    // wall as high as they are, which the seeker's guess looks through
    void Rail(Vector3 a, Vector3 c0)
    {
        float len = (c0 - a).magnitude;
        if (len < 0.2f) return;
        int pieces = Mathf.Max(1, Mathf.CeilToInt(len / 6f));
        for (int p = 0; p < pieces; p++)
        {
            Vector3 pa = Vector3.Lerp(a, c0, p / (float)pieces), pb = Vector3.Lerp(a, c0, (p + 1f) / pieces);
            Line(M.In, pa + Vector3.up * (RailH - 0.03f), pb + Vector3.up * (RailH - 0.03f), 0.055f, 0.055f, Yellow);
            Line(M.In, pa + Vector3.up * (RailH * 0.55f), pb + Vector3.up * (RailH * 0.55f), 0.04f, 0.04f, Yellow);
            Line(M.In, pa + Vector3.up * 0.08f, pb + Vector3.up * 0.08f, 0.02f, 0.15f, Yellow);
        }
        int posts = Mathf.Max(2, Mathf.CeilToInt(len / 1.5f) + 1);
        for (int p = 0; p < posts; p++) { Vector3 at = Vector3.Lerp(a, c0, p / (posts - 1f)); Box(M.In, at.x, at.y, at.z, 0.06f, RailH, 0.06f, Yellow); }
        Beam(clear, a + Vector3.up * (RailH / 2f), c0 + Vector3.up * (RailH / 2f), 0.08f, RailH, Color.white);
    }

    // ...and along a slope (a ramp's side, a stair's)
    void SlopeRail(Vector3 a, Vector3 c0)
    {
        Vector3 flat = c0 - a; flat.y = 0f;
        int pieces = Mathf.Max(1, Mathf.CeilToInt(flat.magnitude / 6f));
        for (int p = 0; p < pieces; p++)
        {
            Vector3 pa = Vector3.Lerp(a, c0, p / (float)pieces), pb = Vector3.Lerp(a, c0, (p + 1f) / pieces);
            Line(M.In, pa + Vector3.up * (RailH - 0.03f), pb + Vector3.up * (RailH - 0.03f), 0.05f, 0.05f, Yellow);
            Line(M.In, pa + Vector3.up * (RailH * 0.5f), pb + Vector3.up * (RailH * 0.5f), 0.04f, 0.04f, Yellow);
        }
        int posts = Mathf.Max(2, Mathf.CeilToInt(flat.magnitude / 1.6f) + 1);
        for (int p = 0; p < posts; p++) { Vector3 at = Vector3.Lerp(a, c0, p / (posts - 1f)); Box(M.In, at.x, at.y - 0.1f, at.z, 0.05f, RailH + 0.1f, 0.05f, Yellow); }
        Beam(clear, a + Vector3.up * (RailH / 2f), c0 + Vector3.up * (RailH / 2f), 0.08f, RailH, Color.white);
    }

    // A straight steel stair from 'bottom' (the lower floor, at the foot of its first step) to 'top' (the upper floor's
    // edge), w wide: grated treads you see, and under them the smooth slope you walk on (a step a player catches on stops
    // them). The slope lies half a riser over the nosings' line, so feet sink or float a few centimetres at most.
    void Stair(Vector3 bottom, Vector3 top, float w, bool railLeft = true, bool railRight = true)
    {
        Vector3 flat = top - bottom; float rise = flat.y; flat.y = 0f; float run = flat.magnitude; Vector3 dir = flat / run;
        Vector3 side = Vector3.Cross(Vector3.up, dir);
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        int n = Mathf.CeilToInt(rise / 0.2f); float r = rise / n, g = run / n;
        for (int k = 1; k <= n; k++)
        {
            Vector3 at = bottom + dir * ((k - 0.5f) * g) + Vector3.up * (k * r - 0.05f);
            Box(M.In, at.x, at.y, at.z, w - 0.12f, 0.05f, g + 0.02f, Grating, yaw);
            Vector3 nose = bottom + dir * ((k - 1f) * g + 0.04f) + Vector3.up * (k * r - 0.048f);
            Box(M.In, nose.x, nose.y, nose.z, w - 0.12f, 0.052f, 0.07f, Yellow, yaw);
        }
        Vector3 p0 = bottom + Vector3.up * r, p1 = top - dir * g;      // the nosings' line
        foreach (int sgn in new[] { -1, 1 })
        {
            Vector3 o = side * (sgn * w * 0.5f);
            Line(M.In, p0 + o - Vector3.up * 0.18f, top + o - Vector3.up * 0.18f, 0.06f, 0.3f, Steel);      // the stringer
            if (sgn < 0 ? !railLeft : !railRight) { Beam(clear, p0 + o * 1.06f + Vector3.up * 0.85f, top + o * 1.06f + Vector3.up * 0.85f, 0.08f, 1.7f, Color.white); continue; }
            SlopeRail(p0 + o, p1 + o);
            Rail(p1 + o, top + o);
        }
        // the slope walked on, then level to the floor's edge
        Vector3 a = bottom - dir * (g * 0.5f), e = bottom + dir * (run - g * 0.5f) + Vector3.up * rise;
        Ramp(solid, a, e, w, 0.3f, Color.white);
        Kit.AddBox(solid, e + dir * (g * 0.25f + 0.05f) - Vector3.up * 0.3f, new Vector3(w, 0.3f, g * 0.5f + 0.1f), Color.white, yaw);
    }

    // a steel deck: one slab a cell, joists under it, and the slab walked on
    void Deck(float x0, float x1, float z0, float z1, float y, Sf c, bool joists = true)
    {
        for (float x = x0; x < x1 - 0.01f; x += 6.5f)
            for (float z = z0; z < z1 - 0.01f; z += 6.25f)
            {
                float xe = Mathf.Min(x + 6.5f, x1), ze = Mathf.Min(z + 6.25f, z1);
                Box(M.In, (x + xe) / 2f, y - 0.14f, (z + ze) / 2f, xe - x, 0.14f, ze - z, c);
                if (!joists) continue;
                for (float jx = x + 0.75f; jx < xe; jx += 1.5f) Box(M.In, jx, y - 0.4f, (z + ze) / 2f, 0.1f, 0.26f, ze - z - 0.05f, Steel);
            }
        Solid((x0 + x1) / 2f, y - 0.2f, (z0 + z1) / 2f, x1 - x0, 0.2f, z1 - z0);      // (0.2: the light's grid has a point 0.25 under every deck)
    }

    // A lamp inside: its light is baked into the volume (BakeLight: 'kind' 0 bare, all round; 1 a high-bay, down from its
    // reflector; 2 a tube under a deck or a ceiling, mostly down; 'power' and 'range' are the bake's), and a marker for
    // RoomLights ('what': colour, range, intensity) whose real light, "baked", lights players and not our surfaces
    // (its powers measured in the game, 2026-12-10: four times these made everything within a few metres of a lamp white)
    struct BakeLamp { public Vector3 at; public Color colour; public float power, range; public int kind; }
    readonly List<BakeLamp> lamps = new List<BakeLamp>();
    void Lamp(float x, float y, float z, string what, int kind, float power, float range)
    {
        b.Empty("Room Light Warehouse " + (lightNo++) + " baked " + what, x, z, y, false);
        Color col = new Color(1f, 0.78f, 0.5f);
        if (what.StartsWith("cold")) col = new Color(0.88f, 0.93f, 1f);
        else if (what.Length >= 6 && int.TryParse(what.Substring(0, 6), System.Globalization.NumberStyles.HexNumber, null, out int hex))
            col = new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f);
        lamps.Add(new BakeLamp { at = new Vector3(x, y, z), colour = col.linear, power = power, range = range, kind = kind });
    }
    // a fitting whose lamp is out (a dark patch): drawn, not lit
    void DeadLamp() { lightNo++; }

    // ---------------------------------------------------------------- the ground, the shell

    void Ground()
    {
        // the plinth the building stands on, of dressed stone (at the back corners the ground falls away 9 m and its face shows)
        Kit.AddBox(plinth, new Vector3(0f, -12f, 0f), new Vector3(2f * HW + 0.9f, 12f + F - 0.12f, 2f * HD + 0.9f), S(0.62f, 0.6f, 0.57f));
        Solid(0f, -12f, 0f, 2f * HW + 0.9f, 12f + F, 2f * HD + 0.9f);
        // an apron before the doorway and the second dock, out to the summit (only where the ground is level: beyond 16 m
        // either side it falls away), its last 3 m a ramp down to the snow
        Kit.AddBox(plinth, new Vector3(0f, F - 8f, HD + 2.1f), new Vector3(32f, 8f - 0.03f, 3.4f), S(0.6f, 0.6f, 0.6f));
        Solid(0f, F - 8f, HD + 2.1f, 32f, 8f - 0.03f, 3.4f);
        Ramp(plinth, new Vector3(0f, F - 0.03f, HD + 3.8f), new Vector3(0f, -0.08f, HD + 6.8f), 32f, 3f, S(0.6f, 0.6f, 0.6f));
        Ramp(solid, new Vector3(0f, F - 0.03f, HD + 3.8f), new Vector3(0f, -0.08f, HD + 6.8f), 32f, 3f, Color.white);
        // the floor, a slab a cell, with joints painted on a 6.5 x 6.25 m grid
        for (int i = 0; i < 8; i++)
            for (int j = 0; j < 8; j++)
                Box(M.In, -HW + 3.25f + i * 6.5f, F - 0.12f, -HD + 3.125f + j * 6.25f, 6.5f, 0.12f, 6.25f, Concrete);
        for (int i = 1; i < 8; i++) Paint(-HW + i * 6.5f, -HD + 0.3f, -HW + i * 6.5f, HD - 0.3f, 0.025f, ConcreteDark, 0.002f);
        for (int j = 1; j < 8; j++) Paint(-HW + 0.3f, -HD + j * 6.25f, HW - 0.3f, -HD + j * 6.25f, 0.025f, ConcreteDark, 0.002f);
        // yellow lines round the pick modules and across the front, the green walkway from the doorway to the west module's stair
        foreach (float mx in ModX)
        {
            float x0 = mx - 0.2f, x1 = mx + ModW + 0.2f, z0 = MBack - 0.2f, z1 = BandB1 + 0.2f;
            Paint(x0, z0, x1, z0, 0.1f, Yellow); Paint(x0, z1, x1, z1, 0.1f, Yellow);
            Paint(x0, z0, x0, z1, 0.1f, Yellow); Paint(x1, z0, x1, z1, 0.1f, Yellow);
        }
        Paint(-15f, 11.4f, 19.5f, 11.4f, 0.1f, Yellow, 0.007f);
        Paint(-4.35f, HD - 0.4f, -4.35f, 12.05f, 0.08f, Green, 0.008f); Paint(-4.35f, 12.05f, -14.75f, 12.05f, 0.08f, Green, 0.008f); Paint(-14.75f, 12.05f, -14.75f, 9.5f, 0.08f, Green, 0.008f);
        Paint(-3.25f, HD - 0.4f, -3.25f, 13.15f, 0.08f, Green, 0.008f); Paint(-3.25f, 13.15f, -15.85f, 13.15f, 0.08f, Green, 0.008f); Paint(-15.85f, 13.15f, -15.85f, 9.5f, 0.08f, Green, 0.008f);
        for (float z = 12.9f; z < 24f; z += 1.2f) Paint(-4.3f, z, -3.3f, z, 0.25f, Green, 0.008f);
        // the docks' bays (white) and the hatched ground at the ramp's foot (yellow and black)
        foreach (float dx in new[] { -20f, -12f })
        {
            Paint(dx - 1.7f, 12.2f, dx - 1.7f, HD - 0.5f, 0.08f, White, 0.007f); Paint(dx + 1.7f, 12.2f, dx + 1.7f, HD - 0.5f, 0.08f, White, 0.007f);
            Paint(dx - 1.7f, 12.2f, dx + 1.7f, 12.2f, 0.08f, White, 0.007f);
        }
        Box(M.In, 19.7f, F, 11.9f, 1.6f, 0.006f, 1.4f, Hazard);      // (before the terraces' stair)
        // the equipment bay's outline, and its charging bay's (where the middle row of racking stood)
        Paint(-2.55f, -11.6f, 5.35f, -11.6f, 0.1f, Yellow, 0.007f); Paint(-2.55f, 9.2f, 5.35f, 9.2f, 0.1f, Yellow, 0.007f);
        Paint(-2.55f, -11.6f, -2.55f, 9.2f, 0.1f, Yellow, 0.007f); Paint(5.35f, -11.6f, 5.35f, 9.2f, 0.1f, Yellow, 0.007f);
        Box(M.In, 1.4f, F, 7.9f, 7.8f, 0.005f, 2.4f, new Sf(LPaint, C(0.22f, 0.5f, 0.3f)));      // the charging bay's green floor
    }

    void Outside()
    {
        Color clad = S(0.34f, 0.42f, 0.5f), ribC = S(0.3f, 0.37f, 0.45f), trim = S(0.92f, 0.92f, 0.9f), baseC = S(0.5f, 0.5f, 0.49f), roofC = S(0.3f, 0.31f, 0.33f);
        Color panel = S(0.78f, 0.86f, 0.9f), shutter = S(0.66f, 0.69f, 0.72f), canopy = S(0.76f, 0.12f, 0.1f);
        float top = F + E;
        // the side walls: cladding, ribs, a band of translucent panels high up, a concrete upstand
        foreach (int sx in new[] { -1, 1 })
        {
            float x = sx * HW;
            ShellBox(x, F, 0f, WT, E, 2f * HD, clad); Solid(x, F, 0f, WT, E, 2f * HD);
            ShellBox(x + sx * 0.03f, F + 15.6f, 0f, WT, 2.6f, 2f * HD - 1f, panel);
            ShellBox(x + sx * 0.05f, F - 0.12f, 0f, WT, 1.35f, 2f * HD + 0.3f, baseC);
            for (float z = -HD + 0.25f; z < HD; z += 0.5f)
            {
                ShellBox(x + sx * (WT / 2f + 0.025f), F + 1.23f, z, 0.05f, 15.6f - 1.23f, 0.1f, ribC);
                ShellBox(x + sx * (WT / 2f + 0.025f), F + 18.2f, z, 0.05f, E - 18.2f, 0.1f, ribC);
            }
            ShellBox(x + sx * 0.1f, top - 0.25f, 0f, 0.35f, 0.3f, 2f * HD + 1.6f, trim);      // the gutter
            foreach (int sz in new[] { -1, 1 })
            {
                ShellBox(x + sx * 0.12f, F - 0.12f, sz * (HD + 0.1f), 0.45f, E + 0.1f, 0.45f, trim);      // a corner trim
                ShellBox(x + sx * 0.4f, F, sz * (HD - 1.2f), 0.14f, top - 0.3f - F, 0.14f, trim);       // a downpipe
            }
        }
        // the front wall (towards the summit): the doorway, two dock shutters (closed), the gable
        var openings = new List<(float x0, float x1, float top, bool shut)> { (-21.8f, -18.2f, 4.6f, true), (-13.8f, -10.2f, 4.6f, true), (-DoorHalf, DoorHalf, DoorTop, false) };
        foreach (int sz in new[] { -1, 1 })
        {
            float z = sz * HD;
            float at = -HW;
            var ops = sz > 0 ? openings : new List<(float, float, float, bool)> { (-1.8f, -0.2f, 2.3f, true) };      // the back: a fire door
            foreach (var op in ops)
            {
                if (op.Item1 > at) { ShellBox((at + op.Item1) / 2f, F, z, op.Item1 - at, E, WT, clad); Solid((at + op.Item1) / 2f, F, z, op.Item1 - at, E, WT); }
                float mid = (op.Item1 + op.Item2) / 2f, wdt = op.Item2 - op.Item1;
                ShellBox(mid, F + op.Item3, z, wdt, E - op.Item3, WT, clad); Solid(mid, F + op.Item3, z, wdt, E - op.Item3, WT);
                if (op.Item4)
                {
                    bool fire = sz < 0;
                    ShellBox(mid, F, z - sz * 0.06f, wdt, op.Item3, 0.12f, fire ? S(0.15f, 0.5f, 0.25f) : shutter); Solid(mid, F, z, wdt, op.Item3, WT);
                    if (!fire) for (float y = F + 0.3f; y < F + op.Item3; y += 0.3f) ShellBox(mid, y, z + sz * 0.01f, wdt - 0.05f, 0.03f, 0.14f, ribC);
                    ShellBox(mid, F + op.Item3, z + sz * 0.2f, wdt + 0.6f, 0.25f, 0.4f, trim);      // its head
                    if (!fire) foreach (int s2 in new[] { -1, 1 }) ShellBox(mid + s2 * (wdt / 2f + 0.25f), F, z + sz * 0.3f, 0.35f, 1.1f, 0.35f, S(0.08f, 0.08f, 0.08f));      // bumpers
                }
                at = op.Item2;
            }
            if (at < HW) { ShellBox((at + HW) / 2f, F, z, HW - at, E, WT, clad); Solid((at + HW) / 2f, F, z, HW - at, E, WT); }
            {
                float u = -HW - 0.15f;
                foreach (var op in ops) { if (op.Item1 > u) ShellBox((u + op.Item1) / 2f, F - 0.12f, z + sz * 0.05f, op.Item1 - u, 1.35f, WT, baseC); u = op.Item2; }
                ShellBox((u + HW + 0.15f) / 2f, F - 0.12f, z + sz * 0.05f, HW + 0.15f - u, 1.35f, WT, baseC);
            }
            for (float x = -HW + 0.25f; x < HW; x += 0.5f)
            {
                bool inOpening = false;
                foreach (var op in ops) if (x > op.Item1 - 0.1f && x < op.Item2 + 0.1f) inOpening = true;
                float from = F + 1.23f;
                if (inOpening) foreach (var op in ops) if (x > op.Item1 - 0.1f && x < op.Item2 + 0.1f) from = F + op.Item3 + 0.25f;
                ShellBox(x, from, z + sz * (WT / 2f + 0.025f), 0.1f, top - from, 0.05f, ribC);
            }
            // the gable over the eaves, in two halves
            foreach (int sx in new[] { -1, 1 })
            {
                Vector3 e0 = new Vector3(sx * HW, top, z), e1 = new Vector3(0f, top, z), r1 = new Vector3(0f, top + Ridge, z);
                Vector3 t = new Vector3(0f, 0f, WT / 2f);
                Vector3 lo0 = sx < 0 ? e0 : e1, lo1 = sx < 0 ? e1 : e0, hi0 = sx < 0 ? e0 : r1, hi1 = sx < 0 ? r1 : e0;
                Hexa(shell, new[] { lo0 - t, lo1 - t, lo1 + t, lo0 + t }, new[] { hi0 - t, hi1 - t, hi1 + t, hi0 + t }, clad);
            }
        }
        // the roof: two slopes with a ridge along z, roof lights, a ridge cap and vents
        foreach (int sx in new[] { -1, 1 })
        {
            float xe = sx * (HW + 0.8f), ye = top + Ridge * (1f - Mathf.Abs(xe) / HW);
            Ramp(shell, new Vector3(xe, ye + 0.3f, 0f), new Vector3(0f, top + Ridge + 0.3f, 0f), 2f * HD + 1.6f, 0.3f, roofC);
            foreach (float z in new[] { -18.75f, -6.25f, 6.25f, 18.75f })
            {
                float xa = sx * 22f, xb = sx * 4f;
                Ramp(shell, new Vector3(xa, top + Ridge * (1f - 22f / HW) + 0.34f, z), new Vector3(xb, top + Ridge * (1f - 4f / HW) + 0.34f, z), 1.4f, 0.05f, panel);
            }
        }
        Beam(shell, new Vector3(0f, top + Ridge + 0.36f, -HD - 0.8f), new Vector3(0f, top + Ridge + 0.36f, HD + 0.8f), 0.7f, 0.14f, trim);
        for (float z = -18f; z <= 18f; z += 9f) { ShellBox(0f, top + Ridge + 0.4f, z, 1.4f, 0.7f, 1.4f, trim); ShellBox(0f, top + Ridge + 1.1f, z, 1.7f, 0.12f, 1.7f, roofC); }
        // the canopy over the doorway and its ties, bollards before the docks and the doorway
        ShellBox(0f, F + DoorTop + 0.6f, HD + 1.9f, 2f * DoorHalf + 2.4f, 0.3f, 3.8f, canopy);
        foreach (int s2 in new[] { -1, 1 }) Beam(shell, new Vector3(s2 * (DoorHalf + 0.8f), F + DoorTop + 0.85f, HD + 3.5f), new Vector3(s2 * (DoorHalf + 0.8f), F + DoorTop + 2.5f, HD + 0.2f), 0.08f, 0.08f, trim);
        foreach (float x in new[] { -21.4f, -18.6f, -13.4f, -10.6f, -DoorHalf - 0.5f, DoorHalf + 0.5f })
        {
            Frustum(shell, new Vector3(x, F, HD + 1.2f), 0.12f, 0.12f, 1.1f, S(0.95f, 0.78f, 0.08f), 10);
            Frustum(shell, new Vector3(x, F + 0.8f, HD + 1.2f), 0.125f, 0.125f, 0.12f, S(0.08f, 0.08f, 0.08f), 10);
        }
        // lamps over the doors (lit at night)
        foreach (float x in new[] { -20f, -12f, 0f })
        {
            float y = x == 0f ? F + DoorTop + 0.45f : F + 5.3f;
            ShellBox(x, y, HD + 0.3f, 0.5f, 0.18f, 0.45f, S(0.2f, 0.2f, 0.22f));
            Glow(x, y - 0.02f, HD + 0.35f, 0.4f, 0.03f, 0.3f, new Color(1f, 0.85f, 0.6f));
            b.Empty("Room Light Warehouse " + (lightNo++) + " Night FFD8A0 9.0 3.5", x, HD + 1.2f, y - 0.4f, false);      // (outside: not baked)
        }
        // the name board (2026-12-10, the user: "reposition the sign so that its higher up and easier to see with lights
        // around its border"): 11 m wide, its foot 3 m over the canopy so it shows from the apron's foot and from the
        // summit, on a dark framed backing that stands off the cladding, with warm marquee bulbs round its edge
        const float signW = 11f, signH = 11f / 3.5f, signY = F + 11f;      // (the painting is 1400 x 400)
        ShellBox(0f, signY - 0.32f, HD + 0.26f, signW + 0.64f, signH + 0.64f, 0.12f, S(0.13f, 0.13f, 0.14f));
        ShellBox(0f, signY - 0.38f, HD + 0.27f, signW + 0.8f, 0.06f, 0.16f, S(0.75f, 0.6f, 0.25f));       // a gilt rail under it
        IsleKit.PaintedWords(b, "Prop Hunt Board", "PropHunt", 0f, HD + 0.335f, 0f, signW, signY, signH, false);
        {
            float bx = signW / 2f + 0.16f, by0 = signY - 0.16f, by1 = signY + signH + 0.16f, bz = HD + 0.36f;
            var border = new List<Vector3> { new Vector3(-bx, by0, bz), new Vector3(bx, by0, bz), new Vector3(bx, by1, bz), new Vector3(-bx, by1, bz), new Vector3(-bx, by0, bz) };
            Kit.LightString(b, "Sign Lights", border, 0f, 0.24f, false, false, 407, new[] { new Color(1f, 0.82f, 0.52f) });
        }
    }

    void Steelwork()
    {
        float top = F + E;
        // nine portal frames: columns, rafters with haunches, the apex
        for (int k = 0; k <= 8; k++)
        {
            float z = -HD + 0.5f + k * (2f * HD - 1f) / 8f;
            foreach (int sx in new[] { -1, 1 })
            {
                float x = sx * (HW - 0.55f);
                for (float y = F; y < top - 0.7f; y += 5f)
                {
                    float h = Mathf.Min(5f, top - 0.7f - y);
                    Box(M.In, x, y, z, 0.36f, h, 0.06f, Steel);                    // the web
                    foreach (int s2 in new[] { -1, 1 }) Box(M.In, x + s2 * 0.2f, y, z, 0.04f, h, 0.32f, Steel);      // the flanges
                }
                Box(M.In, x, F, z, 0.7f, 0.04f, 0.6f, SteelLight);
                Vector3 a = new Vector3(x + sx * 0.1f, top - 0.75f, z), r = new Vector3(0f, top + Ridge - 0.75f, z);
                Line(M.In, a, Vector3.Lerp(a, r, 0.5f), 0.3f, 0.75f, Steel);
                Line(M.In, Vector3.Lerp(a, r, 0.5f), r, 0.3f, 0.65f, Steel);
                Line(M.In, a + new Vector3(-sx * 0.15f, -1.4f, 0f), Vector3.Lerp(a, r, 0.12f) + Vector3.down * 0.3f, 0.28f, 0.35f, Steel);      // the haunch
            }
            Box(M.In, 0f, top + Ridge - 1.4f, z, 1.2f, 0.9f, 0.34f, Steel);
        }
        // purlins under the roof, and the roof's lining over them (light panels where the roof lights are)
        for (float xa = 1.5f; xa < HW - 0.5f; xa += 3f)
            foreach (int sx in new[] { -1, 1 })
            {
                float y = top + Ridge * (1f - xa / HW) - 0.3f;
                for (int k = 0; k < 8; k++)
                {
                    float z0 = -HD + 0.3f + k * 6.3f, z1 = Mathf.Min(z0 + 6.3f, HD - 0.3f);
                    Line(M.In, new Vector3(sx * xa, y, z0), new Vector3(sx * xa, y, z1), 0.08f, 0.22f, SteelLight);
                }
            }
        foreach (int sx in new[] { -1, 1 })
            for (int i = 0; i < 4; i++)
                for (int k = 0; k < 4; k++)
                {
                    float xa = sx * (HW - 0.35f) * (1f - i / 4f), xb = sx * (HW - 0.35f) * (1f - (i + 1) / 4f);
                    float z0 = -HD + 0.3f + k * 12.35f, z1 = z0 + 12.35f;
                    Vector3 pa = new Vector3(xa, top + Ridge * (1f - Mathf.Abs(xa) / HW) - 0.02f, (z0 + z1) / 2f), pb = new Vector3(xb, top + Ridge * (1f - Mathf.Abs(xb) / HW) - 0.02f, (z0 + z1) / 2f);
                    Ramp(Cell(M.In, (pa + pb) / 2f), pa, pb, z1 - z0, 0.03f, Lining);
                }
        foreach (int sx in new[] { -1, 1 })
            foreach (float z in new[] { -18.75f, -6.25f, 6.25f, 18.75f })
            {
                Vector3 pa = new Vector3(sx * 22f, top + Ridge * (1f - 22f / HW) - 0.06f, z), pb = new Vector3(sx * 4f, top + Ridge * (1f - 4f / HW) - 0.06f, z);
                for (int s = 0; s < 3; s++)
                {
                    Vector3 qa = Vector3.Lerp(pa, pb, s / 3f), qb = Vector3.Lerp(pa, pb, (s + 1f) / 3f);
                    Ramp(Cell(M.In, (qa + qb) / 2f), qa, qb, 1.3f, 0.02f, Grp);
                }
            }
        // the walls' lining (light panels over a concrete upstand), and the gables' inside
        for (int k = 0; k < 8; k++)
        {
            float z = -HD + 3.125f + k * 6.25f;
            foreach (int sx in new[] { -1, 1 })
            {
                float x = sx * (HW - 0.2f);
                Box(M.In, x, F, z, 0.04f, 1.2f, 6.25f, Upstand);
                for (float y = F + 1.2f; y < top - 0.01f; y += 5f) Box(M.In, x, y, z, 0.03f, Mathf.Min(5f, top - y), 6.24f, Lining);
                Box(M.In, x - sx * 0.02f, F + 15.6f, z, 0.02f, 2.6f, 6.2f, Grp);      // the band of light panels
            }
        }
        var fronts = new[] { (-21.8f, -18.2f, 4.6f), (-13.8f, -10.2f, 4.6f), (-DoorHalf, DoorHalf, DoorTop) };
        var backs = new[] { (-1.8f, -0.2f, 2.3f) };
        foreach (int sz in new[] { -1, 1 })
        {
            float z = sz * (HD - 0.2f);
            var ops = sz > 0 ? fronts : backs;
            for (int i = 0; i < 8; i++)
            {
                float x0 = -HW + i * 6.5f, x1 = x0 + 6.5f;
                LinePanel(x0, x1, F, F + 1.2f, z, Upstand, ops);
                for (float y = F + 1.2f; y < top - 0.01f; y += 5f) LinePanel(x0, x1, y, Mathf.Min(y + 5f, top), z, Lining, ops);
            }
            foreach (int sx in new[] { -1, 1 })
            {
                Vector3 e0 = new Vector3(sx * (HW - 0.2f), top, z), e1 = new Vector3(0f, top, z), r1 = new Vector3(0f, top + Ridge - 0.03f, z);
                Vector3 t = new Vector3(0f, 0f, 0.015f);
                Vector3 lo0 = sx < 0 ? e0 : e1, lo1 = sx < 0 ? e1 : e0, hi0 = sx < 0 ? e0 : r1, hi1 = sx < 0 ? r1 : e0;
                Hexa(Cell(M.In, new Vector3(sx * 10f, top + 1f, z)), new[] { lo0 - t, lo1 - t, lo1 + t, lo0 + t }, new[] { hi0 - t, hi1 - t, hi1 + t, hi0 + t }, Lining);
            }
        }
        // bracing in the end bays of the side walls
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
            {
                float x = sx * (HW - 0.32f), z0 = sz * (HD - 0.5f), z1 = sz * (HD - 6.7f);
                for (float y = F + 2f; y < top - 4f; y += 4.5f)
                {
                    Line(M.In, new Vector3(x, y, z0), new Vector3(x, y + 4.5f, z1), 0.04f, 0.04f, Steel);
                    Line(M.In, new Vector3(x, y + 4.5f, z0), new Vector3(x, y, z1), 0.04f, 0.04f, Steel);
                }
            }
    }

    // a panel of a wall's lining from x0 to x1 and y0 to y1, less the openings (from, to, head over the floor)
    void LinePanel(float x0, float x1, float y0, float y1, float z, Sf col, (float o0, float o1, float oh)[] ops)
    {
        float at = x0;
        foreach (var op in ops)
        {
            if (op.o1 <= x0 || op.o0 >= x1) continue;
            float oa = Mathf.Max(op.o0, x0), oc = Mathf.Min(op.o1, x1), otop = F + op.oh;
            if (oa > at) Box(M.In, (at + oa) / 2f, y0, z, oa - at, y1 - y0, 0.03f, col);
            if (otop < y1) { float yb = Mathf.Max(y0, otop); Box(M.In, (oa + oc) / 2f, yb, z, oc - oa, y1 - yb, 0.03f, col); }
            at = oc;
        }
        if (at < x1) Box(M.In, (at + x1) / 2f, y0, z, x1 - at, y1 - y0, 0.03f, col);
    }

    // ---------------------------------------------------------------- the pick modules

    // the racks' shelves: two a band, the lower level with the walkways (the floor's band: the floor itself, then ShelfUp)
    static readonly float[] ShelfY = { F + ShelfUp, F + 2.5f, F + 2.5f + ShelfUp, F + 5f, F + 5f + ShelfUp, F + 7.5f, F + 7.5f + ShelfUp };
    // how tall a thing may be on the shelf at y (under the next shelf's beams, or the roof's deck)
    static float ShelfClear(float y)
    {
        if (y > TopY - TierH + ShelfUp - 0.01f) return TopY - 0.25f - y;      // the top shelf, under the roof
        bool lower = Mathf.Repeat(y - F + 0.01f, TierH) < 0.6f;              // a band's lower shelf (the floor's, or with a walkway)
        return (lower ? ShelfUp : TierH - ShelfUp) - 0.18f;
    }

    void PickModules()
    {
        for (int m = 0; m < ModX.Length; m++)
        {
            float x0 = ModX[m], x1 = x0 + ModW;
            // the racks: three double rows, each face's uprights at every bay's end, beams and wire decks at every shelf
            for (int r = 0; r < 3; r++)
            {
                float rc = RowX(m, r);
                foreach (int side in new[] { -1, 1 })
                {
                    float xf = rc + side * 1.05f, xb = rc + side * 0.1f, xm = rc + side * 0.575f;
                    for (int k = 0; k <= MBays; k++)
                    {
                        float z = MZ0 + k * MBay;
                        foreach (float x in new[] { xf, xb })
                        {
                            Box(M.In, x, F, z, 0.09f, 4.93f, 0.08f, Upright); Box(M.In, x, F + 4.93f, z, 0.09f, TopY - 0.14f - F - 4.93f, 0.08f, Upright);
                            Box(M.In, x, F, z, 0.2f, 0.02f, 0.16f, Upright);
                            Solid(x, F, z, 0.09f, TopY - 0.14f - F, 0.08f);
                        }
                        for (float y = F + 0.3f; y < TopY - 2.2f; y += 1.8f) Line(M.In, new Vector3(xf, y, z), new Vector3(xb, y + 1.8f, z), 0.03f, 0.03f, UprightPaint);
                        foreach (float y in new[] { F + 0.3f, TopY - 0.45f }) Line(M.In, new Vector3(xf, y, z), new Vector3(xb, y, z), 0.03f, 0.03f, UprightPaint);
                    }
                    foreach (float y in ShelfY)
                    {
                        for (int k = 0; k < MBays; k++)
                        {
                            float zc = MZ0 + (k + 0.5f) * MBay;
                            foreach (float x in new[] { xf, xb }) Box(M.In, x, y - 0.13f, zc, 0.06f, 0.13f, MBay - 0.08f, RackBeam);
                            Box(M.In, xm, y - 0.03f, zc, 0.93f, 0.03f, MBay - 0.1f, WireDeck);
                            Decal(M.In, new Vector3(xf + side * 0.032f, y - 0.065f, zc - 0.7f), new Vector3(0f, 0f, side), Vector3.up, 0.16f, 0.08f, "location_label");
                        }
                        Solid(xm, y - 0.13f, (MZ0 + MZ1) / 2f, 1.0f, 0.13f, MZ1 - MZ0);
                    }
                }
                // row spacers, and the guards across both ends on the floor
                for (int k = 0; k <= MBays; k++) for (float y = F + 2f; y < TopY - 1f; y += 2.5f) Box(M.In, rc, y, MZ0 + k * MBay, 0.24f, 0.04f, 0.04f, UprightPaint);
                foreach (float z in new[] { MZ0 - 0.1f, MZ1 + 0.1f })
                {
                    Both(M.In, rc, F, z, MRow, 0.4f, 0.14f, Hazard);
                    foreach (int s2 in new[] { -1, 1 }) Box(M.In, rc + s2 * 1.05f, F, z, 0.12f, 0.42f, 0.18f, Yellow);
                }
            }

            // posts along the outer edges and the back, up to the roof's deck
            var posts = new List<(float x, float z)>();
            foreach (float px in new[] { x0 + 0.08f, x1 - 0.08f })
            {
                posts.Add((px, MBack + 0.08f)); posts.Add((px, MFront - 0.08f));
                for (int k = 0; k <= MBays; k++) posts.Add((px, MZ0 + k * MBay));
            }
            for (int r = 0; r < 3; r++) posts.Add((RowX(m, r), MBack + 0.08f));
            foreach (var (px, pz) in posts)
            {
                Box(M.In, px, F, pz, 0.14f, TopY - 0.14f - F, 0.14f, SteelLight);
                Box(M.In, px, F, pz, 0.3f, 0.02f, 0.3f, Steel);
                Box(M.In, px, F, pz, 0.18f, 1.0f, 0.18f, Hazard);
                Solid(px, F, pz, 0.14f, TopY - 0.14f - F, 0.14f);
            }

            // the walkways: at each tier over the outer walkways, the aisles and both ends; the roof over the whole module
            for (int t = 1; t <= 3; t++)
            {
                float y = TierY(t);
                Deck(x0, x0 + MWalk, MZ0, MZ1, y, Grating);
                Deck(x1 - MWalk, x1, MZ0, MZ1, y, Grating);
                for (int a = 0; a < 2; a++) { float ac = AisleX(m, a); Deck(ac - MAisle / 2f, ac + MAisle / 2f, MZ0, MZ1, y, Grating); }
                Deck(x0, x1, t == 2 ? StepZ0 : MBack, MZ0, y, Grating);      // (at L1's height the back walkway runs on to the back mezzanine)
                Deck(x0, x1, MZ1, MFront, y, Grating);
            }
            Deck(x0, x1, MBack, MFront, TopY, Grating, false);
            for (int a = 0; a < 2; a++) { float ac = AisleX(m, a); for (float z = MBack + 1.5f; z < MFront; z += 3f) Box(M.In, ac, TopY - 0.4f, z, MAisle - 0.1f, 0.26f, 0.1f, Steel); }
            if (m == 0)
            {
                // the west module joins the side block at L1 and L2
                Deck(-17f, x0, StepZ0, MFront, TierY(2), Grating, false);
                Deck(-17f, x0, MBack, MFront, TopY, Grating, false);
            }
            else
            {
                // the east module's roof has a bridge to the back tier (L2)
                float bc = AisleX(1, 0), bw = MAisle / 2f;
                Deck(bc - bw, bc + bw, -18f, MBack, TopY, Grating, false);
                Rail(new Vector3(bc - bw + 0.03f, TopY, -17.95f), new Vector3(bc - bw + 0.03f, TopY, MBack));
                Rail(new Vector3(bc + bw - 0.03f, TopY, -17.95f), new Vector3(bc + bw - 0.03f, TopY, MBack));
                Line(M.In, new Vector3(bc, TopY - 0.25f, -18f), new Vector3(bc, TopY - 0.25f, MBack), MAisle - 0.2f, 0.12f, Steel);
            }

            // the stair tower: flights switching back from the floor to the roof, landings at alternate ends
            float sa = StairX[m], sb = sa + Flight, za = (BandA0 + BandA1) / 2f, zb = (BandB0 + BandB1) / 2f, wa = BandA1 - BandA0;
            Stair(new Vector3(sa, F, zb), new Vector3(sb, TierY(1), zb), wa);
            Stair(new Vector3(sb, TierY(1), za), new Vector3(sa, TierY(2), za), wa);
            Stair(new Vector3(sa, TierY(2), zb), new Vector3(sb, TierY(3), zb), wa);
            Stair(new Vector3(sb, TierY(3), za), new Vector3(sa, TopY, za), wa);
            foreach (int t in new[] { 1, 3 })
            {
                float y = TierY(t);
                Deck(sb, sb + Landing, MFront, BandB1, y, Grating, false);
                Rail(new Vector3(sb + Landing - 0.03f, y, MFront), new Vector3(sb + Landing - 0.03f, y, BandB1));
                Rail(new Vector3(sb, y, BandB1 - 0.03f), new Vector3(sb + Landing, y, BandB1 - 0.03f));
            }
            foreach (int t in new[] { 2, 4 })
            {
                float y = TierY(t);
                Deck(sa - Landing, sa, MFront, BandB1, y, Grating, false);
                Rail(new Vector3(sa - Landing + 0.03f, y, MFront), new Vector3(sa - Landing + 0.03f, y, BandB1));
                Rail(new Vector3(sa - Landing, y, BandB1 - 0.03f), new Vector3(sa, y, BandB1 - 0.03f));
                if (t == 4) Rail(new Vector3(sa, y, BandB0), new Vector3(sa, y, BandB1));      // (no flight leaves the top landing in the front band)
            }
            foreach (float px in new[] { sa - Landing + 0.08f, sb + Landing - 0.08f })
                foreach (float pz in new[] { MFront + 0.08f, BandB1 - 0.08f })
                {
                    float top = (px < sa ? TopY : TierY(3)) - 0.14f;
                    Box(M.In, px, F, pz, 0.12f, top - F, 0.12f, SteelLight); Solid(px, F, pz, 0.12f, top - F, 0.12f);
                }

            // the railings: round every tier's open edges (where nothing joins it), round the roof
            for (int t = 1; t <= 4; t++)
            {
                float y = TierY(t), zBack = t == 2 ? StepZ0 : MBack;
                bool filler = m == 0 && (t == 2 || t == 4);
                float xWest = filler ? -17f : x0;
                if (!filler) Rail(new Vector3(x0 + 0.03f, y, zBack), new Vector3(x0 + 0.03f, y, MFront));
                if (m == 1 && t == 1) Rail(new Vector3(x1 - 0.03f, y, StepZ1), new Vector3(x1 - 0.03f, y, MFront));      // (the terraces' first step joins it)
                else Rail(new Vector3(x1 - 0.03f, y, zBack), new Vector3(x1 - 0.03f, y, MFront));
                if (t == 1 || t == 3) Rail(new Vector3(x0, y, MBack + 0.03f), new Vector3(x1, y, MBack + 0.03f));
                if (t == 4)
                {
                    if (m == 1) { float bc = AisleX(1, 0); Rail(new Vector3(x0, y, MBack + 0.03f), new Vector3(bc - MAisle / 2f, y, MBack + 0.03f)); Rail(new Vector3(bc + MAisle / 2f, y, MBack + 0.03f), new Vector3(x1, y, MBack + 0.03f)); }
                    else Rail(new Vector3(xWest, y, MBack + 0.03f), new Vector3(x1, y, MBack + 0.03f));
                }
                // the front: open where this tier's landing joins it
                float o0 = t % 2 == 1 ? sb : sa - Landing, o1 = t % 2 == 1 ? sb + Landing : sa;
                Rail(new Vector3(xWest, y, MFront - 0.03f), new Vector3(o0, y, MFront - 0.03f));
                Rail(new Vector3(o1, y, MFront - 0.03f), new Vector3(x1, y, MFront - 0.03f));
            }

            // over each aisle, on the roof's front, the aisle's board: its letter on both faces
            for (int a = 0; a < 2; a++)
            {
                float ac = AisleX(m, a);
                int letter = m * 2 + a;
                Both(M.In, ac, TopY + 1.15f, MFront - 0.12f, 1.1f, 0.85f, 0.06f, new[] { Red, Green, BoothBlue, Yellow }[letter]);
                foreach (int s in new[] { -1, 1 }) Box(M.In, ac + s * 0.5f, TopY, MFront - 0.12f, 0.06f, 1.15f, 0.06f, Steel);
                string dec = new[] { "aisle_a", "aisle_b", "aisle_c", "aisle_d" }[letter];
                Decal(M.In, new Vector3(ac, TopY + 1.575f, MFront - 0.12f + 0.032f), Vector3.left, Vector3.up, 0.6f, 0.6f, dec);
                Decal(M.In, new Vector3(ac, TopY + 1.575f, MFront - 0.12f - 0.032f), Vector3.right, Vector3.up, 0.6f, 0.6f, dec);
            }
        }
    }

    // ---------------------------------------------------------------- mezzanines, ramp, stairs, catwalks

    void Mezzanines()
    {
        // L1: the back mezzanine, the side block's first floor; L2: the back tier, the side block's top
        Deck(-HW + 0.35f, HW - 0.35f, -HD + 0.35f, -14f, L1, Mezz);
        Deck(-HW + 0.35f, -17f, -14f, 10f, L1, Mezz);
        Deck(-HW + 0.35f, HW - 0.35f, -HD + 0.35f, -18f, L2, Mezz);
        Deck(-HW + 0.35f, -17f, -18f, 10f, L2, Mezz);
        // their columns and main beams
        foreach (float x in new[] { -17f, -11f, -5f, 1f, 7f, 13f, 19f })
            foreach (float z in new[] { -19.6f, -14.25f }) Column(x, z, F, L1 - 0.42f);
        foreach (float z in new[] { -8f, -2f, 4f, 9.75f }) Column(-17.25f, z, F, L1 - 0.42f);
        foreach (float x in new[] { -17f, -11f, -5f, 1f, 7f, 13f, 19f, 22.8f }) Column(x, -18.25f, L1, L2 - 0.42f);
        foreach (float z in new[] { -12f, -6f, 0f, 6f, 9.75f }) Column(-17.25f, z, L1, L2 - 0.42f);
        foreach (float y in new[] { L1, L2 })
        {
            float z = y == L1 ? -14.25f : -18.25f;
            for (float x = -HW + 0.4f; x < HW - 0.5f; x += 6.5f) Box(M.In, Mathf.Min(x + 3.25f, HW - 3.6f), y - 0.62f, z, 6.5f, 0.48f, 0.25f, Steel);
            for (float zz = z; zz < 10f; zz += 6f) Box(M.In, -17.25f, y - 0.62f, Mathf.Min(zz + 3f, 7f), 0.25f, 0.48f, 6f, Steel);
            if (y == L1) for (float x = -HW + 0.4f; x < HW - 0.5f; x += 6.5f) Box(M.In, Mathf.Min(x + 3.25f, HW - 3.6f), y - 0.62f, -19.6f, 6.5f, 0.48f, 0.25f, Steel);
        }
        // the decks' edges: railings, open where the pick modules' walkways, the terraces and their stair join them
        float bx0 = ModX[0] + ModW, bx1 = ModX[1];      // (between the modules)
        float bridge0 = AisleX(1, 0) - MAisle / 2f, bridge1 = AisleX(1, 0) + MAisle / 2f;      // (the east module's roof's bridge)
        Rail(new Vector3(bx0, L1, -13.95f), new Vector3(bx1, L1, -13.95f));
        Rail(new Vector3(Step1X, L1, -13.95f), new Vector3(19.6f, L1, -13.95f));
        Rail(new Vector3(Step3X, L1, -13.95f), new Vector3(StepWall, L1, -13.95f));
        Rail(new Vector3(-17.05f, L1, MFront), new Vector3(-17.05f, L1, 9.95f));
        Rail(new Vector3(-25.7f, L1, 9.95f), new Vector3(-17.05f, L1, 9.95f));
        Rail(new Vector3(-17f, L2, -17.95f), new Vector3(-14.55f, L2, -17.95f));
        Rail(new Vector3(-12.85f, L2, -17.95f), new Vector3(bridge0, L2, -17.95f));
        Rail(new Vector3(bridge1, L2, -17.95f), new Vector3(24.15f, L2, -17.95f));
        Rail(new Vector3(-17.05f, L2, -17.9f), new Vector3(-17.05f, L2, MBack));
        Rail(new Vector3(-17.05f, L2, MFront), new Vector3(-17.05f, L2, 9.95f));
        Rail(new Vector3(-25.7f, L2, 9.95f), new Vector3(-17.05f, L2, 9.95f));
        // edge plates along the open edges (the decks' ends seen from below)
        Box(M.In, (bx0 + bx1) / 2f, L1 - 0.45f, -14.0f, bx1 - bx0, 0.45f, 0.05f, Yellow);
        Box(M.In, (Step3X + StepWall) / 2f, L1 - 0.45f, -14.0f, StepWall - Step3X, 0.45f, 0.05f, Yellow);
        Box(M.In, -17.0f, L1 - 0.45f, (MFront + 10f) / 2f, 0.05f, 0.45f, 10f - MFront, Yellow);
        Box(M.In, (-17f + bridge0) / 2f, L2 - 0.45f, -18.0f, bridge0 + 17f, 0.45f, 0.05f, Yellow);
        Box(M.In, (bridge1 + 26f) / 2f, L2 - 0.45f, -18.0f, 26f - bridge1, 0.45f, 0.05f, Yellow);
        Box(M.In, -17.0f, L2 - 0.45f, (-18f + MBack) / 2f, 0.05f, 0.45f, MBack + 18f, Yellow);
        Box(M.In, -17.0f, L2 - 0.45f, (MFront + 10f) / 2f, 0.05f, 0.45f, 10f - MFront, Yellow);
    }

    void Column(float x, float z, float y0, float y1)
    {
        Box(M.In, x, y0, z, 0.3f, y1 - y0, 0.3f, SteelLight);
        Box(M.In, x, y0, z, 0.5f, 0.03f, 0.5f, Steel);
        Solid(x, y0, z, 0.3f, y1 - y0, 0.3f);
        if (y0 < F + 0.1f) Box(M.In, x, y0, z, 0.34f, 1.2f, 0.34f, Hazard);      // its guard's wrap
    }

    void Ways()
    {
        // the stairs (the floor's ways up are the pick modules' towers and the terraces): L1 to L2 on the back mezzanine,
        // L2 to L3 up the right wall, L3 to L2 over the side block
        Stair(new Vector3(1f, L1, -17.2f), new Vector3(1f - Run, L2, -17.2f), 1.4f);
        Deck(-14.55f, 1f - Run, -17.95f, -16.45f, L2, Mezz, false);
        Rail(new Vector3(-14.55f, L2, -16.45f), new Vector3(1f - Run, L2, -16.45f));
        Rail(new Vector3(-14.55f, L2, -17.95f), new Vector3(-14.55f, L2, -16.45f));
        Column(-14.4f, -16.6f, L1, L2 - 0.3f);

        Stair(new Vector3(24.9f, L2, -19f), new Vector3(24.9f, L3, -19f + Run), 1.4f, true, false);
        Stair(new Vector3(-20.5f, L2, -Run), new Vector3(-20.5f, L3, 0f), 1.4f);

        // L3: the catwalk up the right wall (from the stair's head to over the docks), the one across over the racking,
        // and a platform on it; hung from the roof's rafters
        Catwalk(23.2f, 25.7f, -19f + Run, 14f);
        Catwalk(-21.2f, 23.2f, 0f, 1.8f);
        Catwalk(-2f, 3f, -2.2f, 0f);
        Catwalk(-2f, 3f, 1.8f, 4f);
        // its railings
        Rail(new Vector3(23.2f, L3, -19f + Run), new Vector3(23.2f, L3, 0f));
        Rail(new Vector3(23.2f, L3, 1.8f), new Vector3(23.2f, L3, 14f));
        Rail(new Vector3(23.2f, L3, 14f), new Vector3(25.7f, L3, 14f));
        Rail(new Vector3(-19.8f, L3, 0f), new Vector3(-2f, L3, 0f));
        Rail(new Vector3(3f, L3, 0f), new Vector3(23.2f, L3, 0f));
        Rail(new Vector3(-21.2f, L3, 1.8f), new Vector3(-2f, L3, 1.8f));
        Rail(new Vector3(3f, L3, 1.8f), new Vector3(23.2f, L3, 1.8f));
        Rail(new Vector3(-21.2f, L3, 0f), new Vector3(-21.2f, L3, 1.8f));
        Rail(new Vector3(-2f, L3, -2.2f), new Vector3(3f, L3, -2.2f)); Rail(new Vector3(-2f, L3, 4f), new Vector3(3f, L3, 4f));
        Rail(new Vector3(-2f, L3, -2.2f), new Vector3(-2f, L3, 0f)); Rail(new Vector3(3f, L3, -2.2f), new Vector3(3f, L3, 0f));
        Rail(new Vector3(-2f, L3, 1.8f), new Vector3(-2f, L3, 4f)); Rail(new Vector3(3f, L3, 1.8f), new Vector3(3f, L3, 4f));
        Rail(new Vector3(23.2f, L3, -19f + Run), new Vector3(24.15f, L3, -19f + Run));      // (beside the stair's head)
    }

    void Catwalk(float x0, float x1, float z0, float z1)
    {
        Deck(x0, x1, z0, z1, L3, Grating, false);
        // its frame and the grating's bars
        bool alongZ = z1 - z0 > x1 - x0;
        float len = alongZ ? z1 - z0 : x1 - x0;
        for (float t = 0.3f; t < len; t += 0.35f)
        {
            if (alongZ) Box(M.In, (x0 + x1) / 2f, L3 - 0.01f, z0 + t, x1 - x0 - 0.1f, 0.012f, 0.03f, Steel);
            else Box(M.In, x0 + t, L3 - 0.01f, (z0 + z1) / 2f, 0.03f, 0.012f, z1 - z0 - 0.1f, Steel);
        }
        float top = F + E;
        for (float t = 1f; t < len; t += 4f)
            foreach (int s in new[] { 0, 1 })
            {
                float x = alongZ ? (s == 0 ? x0 + 0.05f : x1 - 0.05f) : x0 + t, z = alongZ ? z0 + t : (s == 0 ? z0 + 0.05f : z1 - 0.05f);
                float yTop = top + Ridge * (1f - Mathf.Abs(x) / HW) - 0.5f;
                Box(M.In, x, L3 - 0.4f, z, 0.03f, yTop - L3 + 0.4f, 0.03f, Steel);      // a hanger to the roof
                Box(M.In, alongZ ? (x0 + x1) / 2f : x, L3 - 0.45f, alongZ ? z : (z0 + z1) / 2f, alongZ ? x1 - x0 : 0.1f, 0.12f, alongZ ? 0.1f : z1 - z0, Steel);
            }
    }

    // ---------------------------------------------------------------- the terraces up the right wall (where the ramp was)
    // Three steps of 2.5 m between the east module and the wall, z -14 (the back mezzanine) to 4: the first level with the
    // module's first tier and joined to it, the second level with L1 and running into it, the third (under the catwalk) with
    // a balcony at its front. Each is a deck on columns with its riser's face over the one below; the floor runs on under
    // them. A stair from the floor to the first step, one up the first step to L1, one up the second step to the balcony.
    // Shelving stands against every riser and the wall.
    const float BalconyX = 21.8f, BalconyZ = -6.5f + 6.944f;      // (the balcony's west edge; its back, where the stair up the second step arrives)

    void Terraces()
    {
        float y1 = TierY(1), y2 = TierY(2), y3 = TierY(3);
        Deck(Step1X, Step2X, StepZ0, StepZ1, y1, Mezz);
        Deck(Step2X, Step3X, StepZ0, StepZ1, y2, Mezz);
        Deck(Step3X, StepWall, StepZ0, StepZ1, y3, Mezz);
        Deck(BalconyX, Step3X, BalconyZ, StepZ1, y3, Mezz, false);
        // the risers: a step's face over the one below
        Both(M.In, Step2X, y1, (StepZ0 + StepZ1) / 2f, 0.06f, y2 - y1, StepZ1 - StepZ0, SteelLight);
        Both(M.In, Step3X, y2, (StepZ0 + StepZ1) / 2f, 0.06f, y3 - y2, StepZ1 - StepZ0, SteelLight);
        foreach (float x in new[] { Step2X, Step3X })
            for (float z = StepZ0 + 1.5f; z < StepZ1; z += 3f) Box(M.In, x - 0.04f, x == Step2X ? y1 : y2, z, 0.03f, TierH - 0.05f, 0.1f, Steel);      // its stiffeners
        // the columns under them
        foreach (float z in new[] { -13.8f, -8f, -2f, 3.8f })
        {
            Column(21.25f, z, F, y2 - 0.2f);
            Column(23.55f, z, F, y3 - 0.2f);
            Column(25.45f, z, F, y3 - 0.2f);
        }
        Column(18.95f, -13.8f, F, y1 - 0.2f);

        // the stairs: floor to the first step, the first step up to L1, the second step up to the balcony
        Stair(new Vector3(19.7f, F, StepZ1 + Flight), new Vector3(19.7f, y1, StepZ1), 1.4f);
        Stair(new Vector3(20.3f, y1, StepZ0 + Flight), new Vector3(20.3f, y2, StepZ0), 1.4f);
        Stair(new Vector3(22.55f, y2, -6.5f), new Vector3(22.55f, y3, BalconyZ), 1.4f);

        // the railings: the open fronts, the backs over L1's edge and the floor under it, each step's edge over the one below
        Rail(new Vector3(20.4f, y1, StepZ1 - 0.03f), new Vector3(Step2X, y1, StepZ1 - 0.03f));
        Rail(new Vector3(Step1X, y1, StepZ0 + 0.03f), new Vector3(19.6f, y1, StepZ0 + 0.03f));
        Rail(new Vector3(Step1X + 0.03f, y1, StepZ0), new Vector3(Step1X + 0.03f, y1, MBack));
        Rail(new Vector3(Step2X, y2, StepZ1 - 0.03f), new Vector3(Step3X, y2, StepZ1 - 0.03f));
        Rail(new Vector3(Step2X + 0.03f, y2, StepZ0), new Vector3(Step2X + 0.03f, y2, StepZ1));
        Rail(new Vector3(BalconyX, y3, StepZ1 - 0.03f), new Vector3(StepWall, y3, StepZ1 - 0.03f));
        Rail(new Vector3(Step3X, y3, StepZ0 + 0.03f), new Vector3(StepWall, y3, StepZ0 + 0.03f));
        Rail(new Vector3(Step3X + 0.03f, y3, StepZ0), new Vector3(Step3X + 0.03f, y3, BalconyZ));
        Rail(new Vector3(BalconyX + 0.03f, y3, BalconyZ), new Vector3(BalconyX + 0.03f, y3, StepZ1));

        // shelving against the risers and the wall (Things fills it)
        foreach (float z in new[] { -5.2f, -2.8f, -0.4f, 2.0f }) Shelving(20.83f, z, y1, 90f, 2.2f, M.In);
        foreach (float z in new[] { -12.8f, -10.4f, -8.0f }) Shelving(23.13f, z, y2, 90f, 2.2f, M.In);
        foreach (float z in new[] { -12.8f, -10.4f, -8.0f, -5.6f, -3.2f, -0.8f, 1.6f }) Shelving(25.38f, z, y3, 90f, 2.2f, M.In);
    }

    // ---------------------------------------------------------------- rooms: under and on the side block, the cages

    void Rooms()
    {
        const float wallTop = L1 - 0.42f;
        float wh = wallTop - F;
        // the side block's floor: walls along x = -17.5 (the break room's window, the lockers' opening, the cage's mesh),
        // and between the rooms
        RoomWall(-17.5f, 3f, -17.5f, 10f, F, wh, (4.5f, 8f, 1.0f, 2.3f));
        RoomWall(-17.5f, -5f, -17.5f, 3f, F, wh, (-1.3f, 0.3f, 0f, 2.4f));
        RoomWall(-25.8f, 10f, -17.5f, 10f, F, wh, (-21.3f, -20.0f, 0f, 2.3f));
        RoomWall(-25.8f, 3f, -17.5f, 3f, F, wh, null);
        RoomWall(-25.8f, -5f, -17.5f, -5f, F, wh, null);
        Cage(-17.5f, -14f, -17.5f, -5f, F, 3.4f, (-10f, -8.8f));
        Cage(-25.8f, -14f, -17.5f, -14f, F, 3.4f, null);

        // the break room (x -25.8..-17.5, z 3..10)
        Box(M.Room, -21.6f, F, 6.5f, 8.2f, 0.01f, 6.9f, On(LPlastic, 0.72f, 0.66f, 0.56f));
        Both(M.Room, -21.5f, F, 6.3f, 2.4f, 0.74f, 1.0f, On(LPlastic, 0.85f, 0.83f, 0.78f));
        foreach (float x in new[] { -22.4f, -20.6f }) Box(M.Room, x, F, 6.3f, 0.06f, 0.72f, 0.06f, Steel);
        Both(M.Room, -25.35f, F, 6.5f, 0.6f, 0.92f, 4.2f, On(LWood, 0.8f));      // the counter
        Box(M.Room, -25.35f, F + 0.92f, 6.5f, 0.64f, 0.04f, 4.24f, On(LPlastic, 0.82f, 0.8f, 0.76f));
        Box(M.Room, -25.4f, F + 0.95f, 5.4f, 0.4f, 0.3f, 0.5f, Brushed);      // the microwave
        Box(M.Room, -25.4f, F + 0.95f, 7.2f, 0.2f, 0.25f, 0.18f, C(0.15f, 0.15f, 0.15f));      // a kettle
        Box(M.Room, -25.6f, F + 1.5f, 6.5f, 0.3f, 0.7f, 4.2f, On(LWood, 0.85f));        // cupboards
        Both(M.Room, -25.35f, F, 3.6f, 0.7f, 1.85f, 0.7f, On(LBrushed, 0.88f, 0.88f, 0.9f));      // the fridge
        foreach (float x in new[] { -19.3f, -18.3f })
        {
            Both(M.Room, x, F, 9.4f, 0.9f, 1.85f, 0.8f, x < -19f ? C(0.75f, 0.12f, 0.12f) : C(0.15f, 0.3f, 0.65f));      // vending machines
            Glow(x - 0.1f, F + 0.9f, 9.0f - 0.01f, 0.5f, 0.75f, 0.02f, new Color(0.9f, 0.95f, 1f));
        }
        Both(M.Room, -24.5f, F, 9.6f, 0.35f, 1.0f, 0.35f, On(LPlastic, 0.9f, 0.9f, 0.92f));
        Tube(Cell(M.Room, new Vector3(-24.5f, F + 1.2f, 9.6f)), new Vector3(-24.5f, F + 1.0f, 9.6f), new Vector3(-24.5f, F + 1.45f, 9.6f), 0.13f, On(LPlastic, 0.55f, 0.75f, 0.95f), 12);
        Box(M.Room, -21.5f, F + 1.3f, 3.08f, 2.2f, 1.1f, 0.04f, On(LCard, 0.8f));      // the notice board (cork)
        for (int i = 0; i < 9; i++) Decal(M.Room, new Vector3(-22.4f + (i % 3) * 0.75f, F + 1.56f + (i / 3) * 0.32f, 3.105f), Vector3.left, Vector3.up, 0.24f, i % 3 == 1 ? 0.24f : 0.17f, new[] { "pallet_label", "warning", "shipping_label" }[i % 3]);
        Decal(M.Room, new Vector3(-19.2f, F + 1.75f, 3.07f), Vector3.left, Vector3.up, 0.3f, 0.3f, "first_aid");
        Both(M.Room, -19.2f, F + 1.2f, 3.13f, 0.32f, 0.24f, 0.12f, new Sf(LPlastic, C(0.15f, 0.55f, 0.25f)));      // its box
        Tube(Cell(M.Room, new Vector3(-17.6f, F + 3.2f, 7f)), new Vector3(-17.58f, F + 3.2f, 7f), new Vector3(-17.62f, F + 3.2f, 7f), 0.22f, White, 16);      // a clock
        Glow(-21.6f, wallTop - 0.08f, 6.5f, 1.2f, 0.04f, 0.6f, new Color(1f, 0.92f, 0.8f));
        Lamp(-21.6f, wallTop - 0.5f, 6.5f, "FFD8A8 6.5 1.1", 2, 16f, 9f);

        // the lockers (z -5..3): lockers along the back wall and the cross wall, a bench
        for (float z = -4.6f; z < 2.6f; z += 0.42f) Locker(-25.5f, z, 90f);
        for (float x = -24.6f; x < -18.4f; x += 0.42f) Locker(x, 2.6f, 180f);
        Both(M.Room, -21.5f, F, -1f, 3f, 0.45f, 0.4f, Wood);
        Glow(-21.6f, wallTop - 0.08f, -1f, 1.2f, 0.04f, 0.4f, new Color(0.95f, 0.97f, 1f));
        Lamp(-21.6f, wallTop - 0.5f, -1f, "cold 6.5 1.0", 2, 11f, 9f);

        // the tool cage (z -14..-5): shelving, a bench with a vice, a pegboard
        foreach (float z in new[] { -12.7f, -10.3f, -7.9f }) Shelving(-25.4f, z, F, 90f, 2.2f, M.In);
        Both(M.In, -20.5f, F, -13.5f, 3f, 0.9f, 0.8f, Wood);
        Box(M.In, -19.6f, F + 0.9f, -13.5f, 0.2f, 0.2f, 0.25f, Steel);
        Box(M.In, -20.5f, F + 1.2f, -13.92f, 2.8f, 1.2f, 0.03f, On(LCard, 0.95f));      // the pegboard (hardboard)
        for (int i = 0; i < 12; i++) Box(M.In, -21.7f + (i % 6) * 0.45f, F + 1.4f + (i / 6) * 0.5f, -13.89f, 0.05f, 0.3f, 0.03f, i % 3 == 0 ? Red : Steel);
        Lamp(-21.5f, wallTop - 0.5f, -9.5f, "cold 7.0 1.0", 2, 9f, 9f);

        // under the back mezzanine: a cage of valuables
        Cage(7f, -19.8f, 17f, -19.8f, F, 3.4f, (11.5f, 12.7f));
        Cage(7f, -24.6f, 7f, -19.8f, F, 3.4f, null);
        Cage(17f, -24.6f, 17f, -19.8f, F, 3.4f, null);
        for (float x = 8f; x < 16.5f; x += 2.4f) Shelving(x, -24.2f, F, 0f, 2.2f, M.In);
        // (these two stand over island grass and a rock that would otherwise come through the floor)
        Both(M.In, 25.35f, F, -9.5f, 0.8f, 1.9f, 2.4f, C(0.6f, 0.63f, 0.66f));
        for (int i = 0; i < 3; i++) { Box(M.In, 24.94f, F + 0.3f + i * 0.55f, -9.5f, 0.02f, 0.45f, 2.2f, C(0.66f, 0.69f, 0.72f)); Box(M.In, 24.92f, F + 0.5f + i * 0.55f, -10.4f, 0.02f, 0.1f, 0.05f, Black); }
        Box(M.In, 24.93f, F + 1.5f, -9.0f, 0.01f, 0.12f, 0.2f, Yellow);
        Both(M.In, 21.8f, F, -16.3f, 1.9f, 1.25f, 1.4f, C(0.2f, 0.42f, 0.7f));
        Box(M.In, 21.8f, F + 1.25f, -16.3f, 1.6f, 0.08f, 1.1f, C(0.25f, 0.27f, 0.3f));
        Tube(Cell(M.In, new Vector3(21.8f, F + 0.6f, -16.3f)), new Vector3(20.84f, F + 0.65f, -16.3f), new Vector3(20.83f, F + 0.65f, -16.3f), 0.42f, C(0.15f, 0.15f, 0.16f), 16);
        Tube(Cell(M.In, new Vector3(22.4f, F + 1.5f, -16.3f)), new Vector3(22.4f, F + 1.3f, -16.5f), new Vector3(22.4f, F + 1.3f, -16.1f), 0.25f, C(0.75f, 0.2f, 0.12f), 12);
        // electrical panels and conduit on the back wall
        for (float x = -12f; x < -3f; x += 1.1f) { Both(M.In, x, F + 0.4f, -HD + 0.45f, 0.9f, 1.9f, 0.35f, C(0.62f, 0.64f, 0.66f)); Box(M.In, x - 0.25f, F + 1.5f, -HD + 0.63f, 0.06f, 0.2f, 0.02f, Black); }
        for (float x = -12f; x < -3f; x += 1.1f) Box(M.In, x, F + 2.3f, -HD + 0.35f, 0.06f, wallTop - F - 2.4f, 0.06f, Galv);

        // the office on the side block's first floor (x -25.8..-19.5, z 1..10), glazed towards the floor
        float ow = L2 - 0.42f - L1;
        RoomWall(-19.5f, 1f, -19.5f, 9.9f, L1, ow, (1.6f, 2.8f, 0f, 2.3f), (3.4f, 9.5f, 1.0f, 3.1f));
        RoomWall(-25.8f, 9.9f, -19.5f, 9.9f, L1, ow, (-25f, -20.2f, 1.0f, 3.1f));
        RoomWall(-25.8f, 1f, -19.5f, 1f, L1, ow, null);
        Box(M.Room, -22.65f, L1, 5.45f, 6.3f, 0.01f, 8.9f, Carpet);      // carpet
        foreach (float z in new[] { 3.2f, 5.6f, 8f })
        {
            Both(M.Room, -22.2f, L1, z, 0.8f, 0.74f, 1.6f, On(LPlastic, 0.78f, 0.7f, 0.55f));
            Box(M.Room, -22.45f, L1 + 0.74f, z, 0.04f, 0.36f, 0.55f, C(0.1f, 0.1f, 0.12f));      // a screen
            Glow(-22.42f, L1 + 0.8f, z, 0.005f, 0.27f, 0.48f, new Color(0.55f, 0.75f, 1f));
            Box(M.Room, -22.0f, L1 + 0.74f, z, 0.15f, 0.02f, 0.45f, C(0.2f, 0.2f, 0.22f));
        }
        Box(M.Room, -25.75f, L1 + 1.0f, 5.5f, 0.03f, 1.2f, 2.4f, White);      // a whiteboard
        Box(M.Room, -25.72f, L1 + 1.6f, 5.0f, 0.01f, 0.05f, 0.9f, C(0.2f, 0.4f, 0.85f));
        foreach (float px in new[] { -24.2f, -21f }) { Frustum(Cell(M.Room, new Vector3(px, L1, 1.5f)), new Vector3(px, L1, 1.5f), 0.2f, 0.25f, 0.45f, On(LPlastic, 0.6f, 0.35f, 0.2f), 12); for (int i = 0; i < 6; i++) Box(M.Room, px + Mathf.Cos(i) * 0.15f, L1 + 0.45f, 1.5f + Mathf.Sin(i) * 0.15f, 0.12f, 0.6f + (i % 3) * 0.2f, 0.12f, C(0.15f, 0.45f, 0.2f), i * 30f); }
        foreach (float z in new[] { 3.5f, 7.5f }) { Glow(-22.65f, L2 - 0.5f, z, 1.4f, 0.04f, 0.7f, new Color(1f, 0.94f, 0.82f)); Lamp(-22.65f, L2 - 0.9f, z, "FFD8A8 7.0 1.1", 2, 15f, 10f); }
        // the open part of the first floor: archive shelving and a copier
        for (float z = -13.4f; z < 0f; z += 2.6f) Shelving(-25.4f, z, L1, 90f, 2.4f, M.In);
        // the back tier's archive shelving along the back wall
        for (float x = -24f; x < 22f; x += 2.6f) if (x < -1f || x > 3f) Shelving(x, -24.4f, L2, 0f, 2.2f, M.In);
        Both(M.In, -23.3f, L1, 0.25f, 0.9f, 1.1f, 0.7f, On(LPlastic, 0.85f, 0.85f, 0.83f));      // a copier (clear of the shelving's end)
        Lamp(-21.5f, L2 - 0.9f, -7f, "cold 8.0 1.2", 2, 10f, 10f);
    }

    // a wall from (x0, z0) to (x1, z1) on the floor at y, h high, 0.12 thick, with openings (along the wall: from, to, sill, head)
    void RoomWall(float x0, float z0, float x1, float z1, float y, float h, params (float a, float c, float sill, float head)[] openings)
    {
        bool alongZ = Mathf.Abs(z1 - z0) > Mathf.Abs(x1 - x0);
        float s0 = alongZ ? z0 : x0, s1 = alongZ ? z1 : x1;
        var ops = new List<(float a, float c, float sill, float head)>();
        if (openings != null) foreach (var op in openings) if (op.c > op.a) ops.Add(op);
        ops.Sort((p, q) => p.a.CompareTo(q.a));
        float at = s0;
        void Part(float a, float c, float y0, float y1)
        {
            if (c - a < 0.01f || y1 - y0 < 0.01f) return;
            float m = (a + c) / 2f;
            float x = alongZ ? x0 : m, z = alongZ ? m : z0;
            Both(M.Room, x, y0, z, alongZ ? 0.12f : c - a, y1 - y0, alongZ ? c - a : 0.12f, WallPaint);
        }
        foreach (var op in ops)
        {
            Part(at, op.a, y, y + h);
            Part(op.a, op.c, y, y + op.sill);
            Part(op.a, op.c, y + op.head, y + h);
            if (op.sill > 0.1f)
            {
                // a window's frame and mullions
                float m = (op.a + op.c) / 2f, x = alongZ ? x0 : m, z = alongZ ? m : z0;
                Box(M.Room, x, y + op.sill, z, alongZ ? 0.18f : op.c - op.a, 0.05f, alongZ ? op.c - op.a : 0.18f, White);
                for (float t = op.a; t <= op.c + 0.01f; t += Mathf.Max(0.6f, (op.c - op.a) / Mathf.Max(1, Mathf.Round((op.c - op.a) / 1.2f))))
                    Box(M.Room, alongZ ? x0 : t, y + op.sill, alongZ ? t : z0, 0.06f, op.head - op.sill, 0.06f, White);
            }
            at = op.c;
        }
        Part(at, s1, y, y + h);
    }

    // a wire-mesh cage wall from (x0, z0) to (x1, z1), with a doorway (from, to along it)
    void Cage(float x0, float z0, float x1, float z1, float y, float h, (float a, float c)? door)
    {
        bool alongZ = Mathf.Abs(z1 - z0) > Mathf.Abs(x1 - x0);
        float s0 = Mathf.Min(alongZ ? z0 : x0, alongZ ? z1 : x1), s1 = Mathf.Max(alongZ ? z0 : x0, alongZ ? z1 : x1);
        Sf wire = Galv, post = On(LPaint, 0.25f, 0.4f, 0.3f);
        for (float t = s0; t <= s1 + 0.01f; t += 0.2f)
        {
            if (door.HasValue && t > door.Value.a && t < door.Value.c) continue;
            Box(M.In, alongZ ? x0 : t, y, alongZ ? t : z0, 0.015f, h, 0.015f, (Mathf.Abs((t - s0) % 1.2f) < 0.1f) ? post : wire);
        }
        for (float hh = y + 0.1f; hh < y + h; hh += 0.4f)
        {
            float a = s0;
            foreach (var seg in door.HasValue ? new[] { (s0, door.Value.a), (door.Value.c, s1) } : new[] { (s0, s1) })
            {
                if (seg.Item2 - seg.Item1 < 0.05f) continue;
                float m = (seg.Item1 + seg.Item2) / 2f;
                Box(M.In, alongZ ? x0 : m, hh, alongZ ? m : z0, alongZ ? 0.012f : seg.Item2 - seg.Item1, 0.012f, alongZ ? seg.Item2 - seg.Item1 : 0.012f, wire);
            }
        }
        foreach (var seg in door.HasValue ? new[] { (s0, door.Value.a), (door.Value.c, s1) } : new[] { (s0, s1) })
        {
            if (seg.Item2 - seg.Item1 < 0.05f) continue;
            float m = (seg.Item1 + seg.Item2) / 2f;
            Box(M.In, alongZ ? x0 : m, y + h - 0.05f, alongZ ? m : z0, alongZ ? 0.06f : seg.Item2 - seg.Item1, 0.06f, alongZ ? seg.Item2 - seg.Item1 : 0.06f, post);
            Solid(alongZ ? x0 : m, y, alongZ ? m : z0, alongZ ? 0.06f : seg.Item2 - seg.Item1, h, alongZ ? seg.Item2 - seg.Item1 : 0.06f);
        }
    }

    void Locker(float x, float z, float yaw)
    {
        Color body = C(0.32f, 0.45f, 0.62f);
        Vector3 at = new Vector3(x, F, z);
        Both(M.Room, x, F, z, 0.4f, 1.85f, 0.48f, body, yaw);
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 front = q * new Vector3(0f, 0f, 0.245f);
        for (int i = 0; i < 3; i++) TBox(Cell(M.Room, at), at + front + Vector3.up * (1.45f + i * 0.06f), new Vector3(0.24f, 0.015f, 0.01f), C(0.2f, 0.28f, 0.4f), yaw);
        TBox(Cell(M.Room, at), at + front + q * new Vector3(0.14f, 0f, 0f) + Vector3.up * 1.0f, new Vector3(0.03f, 0.12f, 0.02f), Steel, yaw);
    }

    // a steel shelving unit on the floor at baseY (2 m high, 0.5 deep, 'len' long, four shelves) facing yaw: Things puts
    // things on its shelves
    void Shelving(float x, float z, float baseY, float yaw, float len, M m)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
            {
                Vector3 p = new Vector3(x, baseY, z) + q * new Vector3(sx * len / 2f, 0f, sz * 0.24f);
                Box(m, p.x, p.y, p.z, 0.04f, 2.0f, 0.04f, C(0.25f, 0.27f, 0.3f), yaw);
            }
        for (int i = 0; i < 4; i++) { Box(m, x, baseY + 0.12f + i * 0.6f, z, len, 0.025f, 0.5f, C(0.6f, 0.62f, 0.64f), yaw); Solid(x, baseY + 0.12f + i * 0.6f, z, len, 0.025f, 0.5f, yaw); }
        // (posts and shelves only: one closed box round the unit hid the things on its shelves from both a hider's use and a
        // seeker's guess, which stop at the first collider)
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
            {
                Vector3 pp = new Vector3(x, baseY, z) + q * new Vector3(sx * len / 2f, 0f, sz * 0.24f);
                Solid(pp.x, pp.y, pp.z, 0.05f, 2.0f, 0.05f, yaw);
            }
        shelves.Add((x, z, yaw, len, baseY));
    }
    readonly List<(float x, float z, float yaw, float len, float y)> shelves = new List<(float, float, float, float, float)>();

    // ---------------------------------------------------------------- the front: booth, docks, packing, forklift

    void FrontZone()
    {
        // the doorway: the shutter's drum and guides, striped jambs
        Both(M.In, 0f, F + DoorTop + 0.1f, HD - 0.7f, 2f * DoorHalf + 0.8f, 0.85f, 0.85f, Galv);
        foreach (int s in new[] { -1, 1 })
        {
            Box(M.In, s * (DoorHalf + 0.1f), F, HD - 0.4f, 0.16f, DoorTop, 0.2f, Steel);
            Box(M.In, s * (DoorHalf + 0.3f), F, HD - 0.32f, 0.22f, 1.5f, 0.22f, Hazard);      // the jamb's guard
        }
        // the docks: levellers in the floor, a control box and lights beside each shutter
        foreach (float dx in new[] { -20f, -12f })
        {
            // the shutter's inside: galvanised slats, the bottom rail, its guides (outside it is the shell's)
            Box(M.In, dx, F, HD - 0.15f, 3.6f, 4.6f, 0.02f, Galv);
            for (float y = F + 0.25f; y < F + 4.5f; y += 0.25f) Box(M.In, dx, y, HD - 0.165f, 3.58f, 0.025f, 0.012f, On(LGalv, 0.7f, 0.72f, 0.74f));
            Box(M.In, dx, F, HD - 0.17f, 3.6f, 0.12f, 0.025f, Rubber);
            foreach (int s2 in new[] { -1, 1 }) Box(M.In, dx + s2 * 1.83f, F, HD - 0.16f, 0.08f, 4.7f, 0.025f, Steel);
            Box(M.In, dx, F + 4.6f, HD - 0.35f, 3.9f, 0.5f, 0.45f, Galv);      // its drum's box
            Box(M.In, dx, F, HD - 1.6f, 2.4f, 0.02f, 2.7f, Checker);      // the leveller
            Box(M.In, dx, F, HD - 2.96f, 2.4f, 0.025f, 0.08f, Hazard);
            Both(M.In, dx + 2.25f, F + 1f, HD - 0.4f, 0.4f, 0.55f, 0.25f, On(LPaint, 0.62f, 0.64f, 0.66f));
            Decal(M.In, new Vector3(dx + 2.25f, F + 1.42f, HD - 0.53f), Vector3.left, Vector3.up, 0.12f, 0.12f, "warning");
            foreach (int s2 in new[] { -1, 1 }) Both(M.In, dx + s2 * 1.55f, F, HD - 0.3f, 0.32f, 1.0f, 0.22f, Rubber);      // the bumpers
            foreach (float y in new[] { 1.4f, 1.2f }) Glow(dx + 2.15f, F + y, HD - 0.53f, 0.07f, 0.07f, 0.01f, y > 1.3f ? new Color(1f, 0.15f, 0.1f) : new Color(0.2f, 1f, 0.3f));
            Box(M.In, dx - 2.3f, F + 2.4f, HD - 0.4f, 0.35f, 0.7f, 0.2f, Black);
            Glow(dx - 2.3f, F + 2.8f, HD - 0.51f, 0.16f, 0.16f, 0.01f, new Color(1f, 0.15f, 0.1f));
            Glow(dx - 2.3f, F + 2.5f, HD - 0.51f, 0.16f, 0.16f, 0.01f, new Color(0.2f, 1f, 0.3f));
        }
        // packing: two benches with screens and rolls, a roller conveyor
        foreach (float x in new[] { 7.5f, 12f })
        {
            Both(M.In, x, F, 13.4f, 2.6f, 0.9f, 1.0f, Wood);
            foreach (int s in new[] { -1, 1 }) Box(M.In, x + s * 1.2f, F + 0.9f, 13.0f, 0.05f, 1.2f, 0.05f, Steel);
            Box(M.In, x, F + 2.05f, 13.0f, 2.6f, 0.05f, 0.4f, Steel);
            Box(M.In, x - 0.6f, F + 0.9f, 13.2f, 0.45f, 0.32f, 0.04f, Black);
            Glow(x - 0.6f, F + 0.95f, 13.23f, 0.38f, 0.22f, 0.005f, new Color(0.5f, 0.8f, 1f));
            Tube(Cell(M.In, new Vector3(x + 0.5f, F + 2.2f, 13f)), new Vector3(x - 0.3f, F + 2.3f, 13.0f), new Vector3(x + 1.0f, F + 2.3f, 13.0f), 0.12f, Card, 12);
            Box(M.In, x + 0.7f, F + 0.9f, 13.6f, 0.3f, 0.12f, 0.12f, C(0.3f, 0.3f, 0.32f));
        }
        for (float x = 3f; x < 17f; x += 2.8f)
        {
            float xe = Mathf.Min(x + 2.8f, 17f);
            foreach (int s in new[] { -1, 1 }) Box(M.In, (x + xe) / 2f, F + 0.75f, 15.8f + s * 0.34f, xe - x, 0.12f, 0.05f, Steel);
            for (float rx = x + 0.12f; rx < xe; rx += 0.25f) Tube(Cell(M.In, new Vector3(rx, F + 0.85f, 15.8f)), new Vector3(rx, F + 0.84f, 15.5f), new Vector3(rx, F + 0.84f, 16.1f), 0.035f, Galv, 8, false);
            foreach (int s in new[] { -1, 1 }) Box(M.In, x + 0.1f, F, 15.8f + s * 0.3f, 0.05f, 0.75f, 0.05f, Steel);
        }
        Solid(10f, F, 15.8f, 14f, 0.88f, 0.75f);
        Forklift(9f, 20.5f, 205f);
        // a pallet wrapper: turntable, mast, a roll of film
        Both(M.In, 14.2f, F, 21.6f, 1.7f, 0.1f, 1.7f, Steel);
        Frustum(Cell(M.In, new Vector3(14.2f, F, 21.6f)), new Vector3(14.2f, F + 0.1f, 21.6f), 0.8f, 0.8f, 0.04f, Checker, 20);
        Both(M.In, 15.4f, F, 22.6f, 0.3f, 2.6f, 0.3f, On(LPaint, 0.9f, 0.4f, 0.1f));
        Tube(Cell(M.In, new Vector3(15.2f, F + 1.2f, 22.4f)), new Vector3(15.15f, F + 0.9f, 22.4f), new Vector3(15.15f, F + 1.5f, 22.4f), 0.07f, Film, 10);
    }

    void Forklift(float x, float z, float yaw)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 o = new Vector3(x, F, z);
        Sf body = On(LPaint, 0.95f, 0.72f, 0.08f), dark = On(LPaint, 0.12f, 0.12f, 0.13f), mast = On(LPaint, 0.25f, 0.26f, 0.28f), tyre = Rubber;
        MeshBuilder mb = Cell(M.In, o);
        void P(float lx, float ly, float lz, float sx, float sy, float sz, Sf c) => TBox(mb, o + q * new Vector3(lx, ly, lz), new Vector3(sx, sy, sz), c, yaw);
        P(0f, 0.25f, 0f, 1.1f, 0.75f, 2.0f, body);
        P(0f, 0.25f, -1.05f, 1.1f, 0.85f, 0.45f, mast);      // the counterweight
        P(0f, 1.0f, -0.2f, 0.5f, 0.12f, 0.5f, tyre);        // the seat
        P(0f, 1.12f, -0.42f, 0.5f, 0.5f, 0.1f, tyre);
        P(0f, 0.3f, -1.285f, 1.0f, 0.5f, 0.02f, Hazard);    // the counterweight's stripes
        foreach (int s in new[] { -1, 1 }) Pic(mb, o + q * new Vector3(s * 0.553f, 0.75f, 0.4f), q * new Vector3(0f, 0f, s), Vector3.up, 0.26f, 0.26f, "warning");
        Glow(o.x + (q * Vector3.forward).x * -0.6f, F + 2.28f, o.z + (q * Vector3.forward).z * -0.6f, 0.12f, 0.1f, 0.12f, new Color(1f, 0.55f, 0.1f));      // the beacon
        foreach (int s in new[] { -1, 1 })
        {
            P(s * 0.5f, 1.0f, 0.6f, 0.06f, 1.2f, 0.06f, dark);       // the guard's posts
            P(s * 0.5f, 1.0f, -0.75f, 0.06f, 1.2f, 0.06f, dark);
            P(s * 0.35f, 0.05f, 1.15f, 0.12f, 2.9f, 0.12f, mast);    // the mast
            P(s * 0.25f, 0.08f, 1.7f, 0.12f, 0.05f, 1.1f, mast);     // a fork
            P(s * 0.25f, 0.08f, 1.22f, 0.12f, 0.8f, 0.05f, mast);
            Vector3 w = o + q * new Vector3(s * 0.62f, 0.32f, 0.7f), w2 = o + q * new Vector3(s * 0.45f, 0.26f, -0.75f);
            Tube(mb, w, w + q * new Vector3(s * 0.22f, 0f, 0f), 0.32f, tyre, 14);
            Tube(mb, w + q * new Vector3(s * 0.005f, 0f, 0f), w + q * new Vector3(s * 0.225f, 0f, 0f), 0.16f, Steel, 10);      // the hubs
            Tube(mb, w2, w2 + q * new Vector3(s * 0.18f, 0f, 0f), 0.26f, tyre, 14);
        }
        P(0f, 2.2f, -0.08f, 1.06f, 0.06f, 1.45f, dark);      // the guard's roof
        P(0f, 0.95f, 1.15f, 0.82f, 0.2f, 0.12f, mast);
        P(0f, 1.15f, 0.42f, 0.06f, 0.4f, 0.06f, dark);       // the steering column
        Kit.AddBox(solid, o + q * new Vector3(0f, 0f, 0.1f), new Vector3(1.4f, 2.25f, 2.6f), Color.white, yaw);
    }

    // ---------------------------------------------------------------- the equipment bay (where the middle row stood)
    // x -3.4..5.4, z -11.6..9.2 under the catwalk's platform: the charging bay with a reach truck and an order picker at
    // their chargers, a scissor lift raised under the platform, a cardboard baler, a ride-on scrubber, a rolling stair by
    // the racks; Things() stages pallets, tanks and cages in its front lanes and bales by the baler

    void EquipmentBay()
    {
        // the chargers: a steel frame along the bay's back, three chargers on it, their cables down to the trucks
        float cz = 8.95f;
        foreach (float x in new[] { -2.6f, 1f, 4.6f }) { Both(M.In, x, F, cz, 0.08f, 1.9f, 0.08f, Steel); Box(M.In, x, F, cz, 0.22f, 0.02f, 0.22f, Steel); }
        Box(M.In, 1f, F + 1.0f, cz, 7.3f, 0.06f, 0.4f, Galv);
        Box(M.In, 1f, F + 1.9f, cz, 7.3f, 0.08f, 0.08f, Steel);
        foreach (float x in new[] { -1.5f, 1f, 3.4f })
        {
            Both(M.In, x, F + 1.06f, cz, 0.6f, 0.75f, 0.36f, On(LPaint, 0.22f, 0.26f, 0.32f));
            Box(M.In, x, F + 1.06f + 0.75f, cz, 0.62f, 0.03f, 0.38f, On(LPaint, 0.15f, 0.15f, 0.16f));
            Decal(M.In, new Vector3(x - 0.12f, F + 1.5f, cz - 0.181f), Vector3.right, Vector3.up, 0.2f, 0.2f, "warning");
            Glow(x + 0.17f, F + 1.62f, cz - 0.185f, 0.05f, 0.05f, 0.01f, new Color(0.2f, 1f, 0.3f));
            Glow(x + 0.17f, F + 1.52f, cz - 0.185f, 0.05f, 0.05f, 0.01f, new Color(1f, 0.6f, 0.1f));
            // the cable, in a sag to the floor and along it
            var cab = Cell(M.In, new Vector3(x, F + 0.6f, cz - 0.6f));
            Vector3 c0 = new Vector3(x + 0.2f, F + 1.06f, cz - 0.1f), c1 = new Vector3(x + 0.25f, F + 0.35f, cz - 0.35f), c2 = new Vector3(x + 0.3f, F + 0.03f, cz - 0.9f), c3 = new Vector3(x + 0.1f, F + 0.03f, cz - 1.5f);
            Tube(cab, c0, c1, 0.018f, Rubber, 6); Tube(cab, c1, c2, 0.018f, Rubber, 6); Tube(cab, c2, c3, 0.018f, Rubber, 6);
        }
        ReachTruck(-1.5f, 7.1f, 180f);
        OrderPicker(3.4f, 7.2f, 180f);
        ScissorLift(1f, 1.1f, 90f);
        Baler(-1.6f, -5.1f, 90f);
        Scrubber(4.1f, -3.4f, 20f);
        RollingStair(-1.45f, 4.0f, -90f);
        // the staging lanes' marks and their numbers on the floor
        foreach (float x in new[] { -2.4f, 0.2f, 2.8f, 5.4f }) Paint(x, -11.6f, x, -7.6f, 0.08f, White, 0.008f);
        Paint(-2.4f, -7.6f, 5.4f, -7.6f, 0.08f, White, 0.008f);
        int lane = 0;
        foreach (float x in new[] { -1.1f, 1.5f, 4.1f }) Decal(M.In, new Vector3(x, F + 0.009f, -7.95f), Vector3.right, Vector3.forward, 0.32f, 0.16f, lane++ % 2 == 0 ? "location_label" : "pallet_label");
    }

    void ReachTruck(float x, float z, float yaw)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 o = new Vector3(x, F, z);
        MeshBuilder mb = Cell(M.In, o);
        Sf body = On(LPaint, 0.92f, 0.42f, 0.1f), dark = On(LPaint, 0.13f, 0.13f, 0.14f), mast = On(LPaint, 0.22f, 0.23f, 0.25f);
        void P(float lx, float ly, float lz, float sx, float sy, float sz, Sf c) => TBox(mb, o + q * new Vector3(lx, ly, lz), new Vector3(sx, sy, sz), c, yaw);
        P(0f, 0.12f, -0.5f, 1.25f, 1.15f, 1.1f, body);              // the chassis and battery
        P(0f, 1.27f, -0.5f, 1.25f, 0.05f, 1.1f, dark);
        P(0.3f, 0.12f, 0.15f, 0.65f, 1.0f, 0.3f, body);              // the cab's side
        P(-0.32f, 0.35f, 0.05f, 0.5f, 0.06f, 0.5f, Checker);         // the floor plate the driver stands on
        P(-0.32f, 1.05f, -0.15f, 0.4f, 0.12f, 0.35f, Rubber);         // the hip pad
        P(0.15f, 1.12f, 0.12f, 0.35f, 0.18f, 0.25f, dark);            // the controls
        foreach (int s in new[] { -1, 1 })
        {
            P(s * 0.58f, 0.1f, -0.95f, 0.06f, 2.15f, 0.06f, dark);   // the overhead guard's posts
            P(s * 0.58f, 0.1f, 0.25f, 0.06f, 2.15f, 0.06f, dark);
            P(s * 0.48f, 0.03f, 0.95f, 0.16f, 0.16f, 1.25f, body);   // the outriggers
            P(s * 0.38f, 0.2f, 0.5f, 0.12f, 3.4f, 0.14f, mast);     // the mast
            P(s * 0.22f, 0.45f, 1.05f, 0.1f, 0.045f, 1.0f, mast);   // the forks, lifted a little
            P(s * 0.22f, 0.45f, 0.58f, 0.1f, 0.7f, 0.045f, mast);
            Vector3 lw = o + q * new Vector3(s * 0.48f, 0.08f, 1.45f);
            Tube(mb, lw - q * new Vector3(0.06f, 0f, 0f), lw + q * new Vector3(0.06f, 0f, 0f), 0.08f, Rubber, 10);
        }
        P(0f, 2.25f, -0.35f, 1.2f, 0.06f, 1.3f, dark);                // the overhead guard
        P(0f, 0.95f, 0.55f, 0.85f, 0.15f, 0.1f, mast);
        P(0f, 3.4f, 0.5f, 0.88f, 0.12f, 0.16f, mast);
        Vector3 dw = o + q * new Vector3(0f, 0.17f, -0.85f);
        Tube(mb, dw - q * new Vector3(0.1f, 0f, 0f), dw + q * new Vector3(0.1f, 0f, 0f), 0.17f, Rubber, 12);
        P(0f, 0.45f, -1.056f, 1.1f, 0.4f, 0.01f, Hazard);
        foreach (int s in new[] { -1, 1 }) Pic(mb, o + q * new Vector3(s * 0.627f, 0.85f, -0.5f), q * new Vector3(0f, 0f, s), Vector3.up, 0.22f, 0.22f, "warning");
        Kit.AddBox(solid, o + q * new Vector3(0f, 0f, -0.2f), new Vector3(1.35f, 2.3f, 1.8f), Color.white, yaw);
        Kit.AddBox(solid, o + q * new Vector3(0f, 0f, 1.0f), new Vector3(1.15f, 0.5f, 1.0f), Color.white, yaw);
    }

    void OrderPicker(float x, float z, float yaw)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 o = new Vector3(x, F, z);
        MeshBuilder mb = Cell(M.In, o);
        Sf body = On(LPaint, 0.16f, 0.36f, 0.68f), dark = On(LPaint, 0.13f, 0.13f, 0.14f), mast = On(LPaint, 0.75f, 0.77f, 0.8f);
        void P(float lx, float ly, float lz, float sx, float sy, float sz, Sf c) => TBox(mb, o + q * new Vector3(lx, ly, lz), new Vector3(sx, sy, sz), c, yaw);
        P(0f, 0.1f, -0.55f, 1.0f, 1.0f, 0.9f, body);                  // the base and battery
        foreach (int s in new[] { -1, 1 })
        {
            P(s * 0.3f, 0.1f, -0.05f, 0.12f, 4.2f, 0.12f, mast);     // the mast
            P(s * 0.38f, 0.03f, 0.6f, 0.14f, 0.13f, 1.1f, body);     // the outriggers
            P(s * 0.47f, 1.6f, 0.35f, 0.04f, 1.0f, 0.04f, Yellow);   // the platform's cage
            P(s * 0.47f, 2.55f, 0.35f, 0.04f, 0.04f, 0.75f, Yellow);
        }
        P(0f, 1.5f, 0.35f, 0.98f, 0.1f, 0.8f, Checker);               // the operator's platform, raised
        P(0f, 1.6f, 0.75f, 0.98f, 1.0f, 0.04f, Yellow);
        P(0f, 2.55f, 0.75f, 0.98f, 0.04f, 0.04f, Yellow);
        P(0f, 2.1f, 0.05f, 0.5f, 0.3f, 0.2f, dark);                    // the controls
        P(0f, 4.3f, -0.05f, 0.7f, 0.1f, 0.14f, mast);
        P(0f, 3.3f, 0.35f, 1.0f, 0.05f, 0.85f, dark);                  // the overhead guard
        Kit.AddBox(solid, o + q * new Vector3(0f, 0f, 0f), new Vector3(1.1f, 2.6f, 2.0f), Color.white, yaw);
    }

    void ScissorLift(float x, float z, float yaw)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 o = new Vector3(x, F, z);
        MeshBuilder mb = Cell(M.In, o);
        Sf body = On(LPaint, 0.95f, 0.5f, 0.08f), arm = On(LPaint, 0.15f, 0.15f, 0.16f);
        void P(float lx, float ly, float lz, float sx, float sy, float sz, Sf c) => TBox(mb, o + q * new Vector3(lx, ly, lz), new Vector3(sx, sy, sz), c, yaw);
        const float top = 3.2f;
        P(0f, 0.12f, 0f, 1.15f, 0.36f, 2.3f, body);                    // the chassis
        P(0f, 0.48f, 0.85f, 0.6f, 0.2f, 0.5f, arm);                   // the controls' box
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
            {
                Vector3 w = o + q * new Vector3(sx * 0.52f, 0.15f, sz * 0.78f);
                Tube(mb, w - q * new Vector3(0.07f, 0f, 0f), w + q * new Vector3(0.07f, 0f, 0f), 0.15f, Rubber, 12);
            }
        // the scissor: four stages of crossed arms each side
        float y0 = 0.5f, step = (top - y0) / 4f;
        foreach (int sx in new[] { -1, 1 })
            for (int k = 0; k < 4; k++)
            {
                float ya = y0 + k * step, yb = ya + step;
                Beam(mb, o + q * new Vector3(sx * 0.48f, ya, -0.95f), o + q * new Vector3(sx * 0.48f, yb, 0.95f), 0.06f, 0.1f, arm);
                Beam(mb, o + q * new Vector3(sx * 0.42f, ya, 0.95f), o + q * new Vector3(sx * 0.42f, yb, -0.95f), 0.06f, 0.1f, arm);
            }
        P(0f, top, 0f, 1.2f, 0.12f, 2.4f, Checker);                    // the platform
        foreach (int sx in new[] { -1, 1 })
        {
            P(sx * 0.57f, top + 0.12f, 0f, 0.04f, 1.0f, 0.04f, Yellow);
            P(sx * 0.57f, top + 1.1f, 0f, 0.04f, 0.04f, 2.36f, Yellow);
            P(sx * 0.57f, top + 0.6f, 0f, 0.03f, 0.03f, 2.36f, Yellow);
            P(0f, top + 1.1f, sx * 1.17f, 1.14f, 0.04f, 0.04f, Yellow);
            P(0f, top + 0.6f, sx * 1.17f, 1.14f, 0.03f, 0.03f, Yellow);
            foreach (int sz in new[] { -1, 1 }) P(sx * 0.57f, top + 0.12f, sz * 1.17f, 0.045f, 1.0f, 0.045f, Yellow);
            P(0f, top + 0.12f, sx * 1.17f, 1.14f, 0.12f, 0.015f, Yellow);   // toe boards
            P(sx * 0.57f, top + 0.12f, 0f, 0.015f, 0.12f, 2.34f, Yellow);
        }
        foreach (int s in new[] { -1, 1 }) Pic(mb, o + q * new Vector3(s * 0.578f, 0.3f, 0.3f), q * new Vector3(0f, 0f, s), Vector3.up, 0.24f, 0.24f, "warning");
        Kit.AddBox(solid, o, new Vector3(1.2f, top + 0.12f, 2.4f), Color.white, yaw);
    }

    void Baler(float x, float z, float yaw)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 o = new Vector3(x, F, z);
        MeshBuilder mb = Cell(M.In, o);
        Sf body = On(LPaint, 0.2f, 0.42f, 0.3f), dark = On(LPaint, 0.12f, 0.12f, 0.13f);
        void P(float lx, float ly, float lz, float sx, float sy, float sz, Sf c) => TBox(mb, o + q * new Vector3(lx, ly, lz), new Vector3(sx, sy, sz), c, yaw);
        P(0f, 0f, 0f, 1.7f, 2.6f, 1.2f, body);                          // the chamber
        P(0f, 0f, 0.6f, 1.6f, 0.08f, 0.05f, Hazard);
        P(0f, 0.15f, 0.62f, 1.5f, 1.3f, 0.04f, On(LPaint, 0.25f, 0.5f, 0.36f));      // the lower door
        P(0f, 1.6f, 0.62f, 1.5f, 0.85f, 0.04f, On(LPaint, 0.25f, 0.5f, 0.36f));      // the loading gate, its grille
        for (int i = 0; i < 6; i++) P(-0.6f + i * 0.24f, 1.7f, 0.645f, 0.05f, 0.65f, 0.01f, dark);
        foreach (int s in new[] { -1, 1 }) { P(s * 0.84f, 0f, 0.2f, 0.12f, 3.4f, 0.14f, body); }      // the ram's frame
        P(0f, 3.3f, 0.2f, 1.82f, 0.25f, 0.3f, body);
        Tube(mb, o + q * new Vector3(0f, 2.6f, 0.2f), o + q * new Vector3(0f, 3.3f, 0.2f), 0.11f, Brushed, 12);      // the ram
        P(0.6f, 1.1f, 0.66f, 0.3f, 0.4f, 0.12f, On(LPaint, 0.62f, 0.64f, 0.66f));     // its control box
        Glow(o.x + (q * new Vector3(0.53f, 1.38f, 0.725f)).x, F + 1.38f, o.z + (q * new Vector3(0.53f, 1.38f, 0.725f)).z, 0.05f, 0.05f, 0.01f, new Color(0.2f, 1f, 0.3f), yaw);
        Glow(o.x + (q * new Vector3(0.67f, 1.38f, 0.725f)).x, F + 1.38f, o.z + (q * new Vector3(0.67f, 1.38f, 0.725f)).z, 0.05f, 0.05f, 0.01f, new Color(1f, 0.15f, 0.1f), yaw);
        Pic(mb, o + q * new Vector3(-0.3f, 0.85f, 0.645f), q * new Vector3(1f, 0f, 0f), Vector3.up, 0.42f, 0.42f, "recycle");
        Pic(mb, o + q * new Vector3(0.6f, 1.75f, 0.645f), q * new Vector3(1f, 0f, 0f), Vector3.up, 0.18f, 0.18f, "warning");
        Kit.AddBox(solid, o + q * new Vector3(0f, 0f, 0.05f), new Vector3(1.95f, 3.55f, 1.35f), Color.white, yaw);
    }

    void Scrubber(float x, float z, float yaw)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 o = new Vector3(x, F, z);
        MeshBuilder mb = Cell(M.In, o);
        Sf body = On(LPlastic, 0.95f, 0.78f, 0.12f), grey = On(LPlastic, 0.3f, 0.31f, 0.33f);
        void P(float lx, float ly, float lz, float sx, float sy, float sz, Sf c) => TBox(mb, o + q * new Vector3(lx, ly, lz), new Vector3(sx, sy, sz), c, yaw);
        P(0f, 0.12f, 0f, 0.85f, 0.75f, 1.35f, body);                   // the tanks
        P(0f, 0.04f, 0.55f, 0.95f, 0.14f, 0.45f, grey);                // the brush deck
        P(0f, 0.02f, -0.76f, 0.9f, 0.08f, 0.12f, Rubber);              // the squeegee
        P(0f, 0.87f, -0.25f, 0.45f, 0.1f, 0.45f, Rubber);              // the seat
        P(0f, 0.97f, -0.45f, 0.45f, 0.4f, 0.08f, Rubber);
        P(0f, 0.87f, 0.45f, 0.18f, 0.35f, 0.12f, grey);                // the steering column
        Ring(mb, o + q * new Vector3(0f, 1.24f, 0.4f), 0.18f, 0.15f, 0.03f, Rubber, 14);
        Disc(mb, o + q * new Vector3(0.25f, 0.87f, 0.25f), 0.07f, 0.04f, grey, 10);      // the tank's cap
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 w = o + q * new Vector3(s * 0.43f, 0.15f, -0.45f);
            Tube(mb, w - q * new Vector3(0.05f, 0f, 0f), w + q * new Vector3(0.05f, 0f, 0f), 0.15f, Rubber, 12);
        }
        Kit.AddBox(solid, o, new Vector3(0.95f, 1.2f, 1.6f), Color.white, yaw);
    }

    // a rolling platform stair (8 treads to a platform at 2 m), parked by the racks
    void RollingStair(float x, float z, float yaw)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 o = new Vector3(x, F, z);
        MeshBuilder mb = Cell(M.In, o);
        void P(float lx, float ly, float lz, float sx, float sy, float sz, Sf c) => TBox(mb, o + q * new Vector3(lx, ly, lz), new Vector3(sx, sy, sz), c, yaw);
        for (int k = 1; k <= 8; k++) P(0f, k * 0.25f - 0.03f, -0.9f + k * 0.2f, 0.7f, 0.03f, 0.24f, Grating);
        P(0f, 1.97f, 1.0f, 0.7f, 0.05f, 0.6f, Grating);
        foreach (int s in new[] { -1, 1 })
        {
            Beam(mb, o + q * new Vector3(s * 0.37f, 0.05f, -0.9f), o + q * new Vector3(s * 0.37f, 2.0f, 0.7f), 0.04f, 0.12f, Yellow);
            Beam(mb, o + q * new Vector3(s * 0.37f, 1.0f, -0.9f), o + q * new Vector3(s * 0.37f, 2.95f, 0.7f), 0.035f, 0.035f, Yellow);      // its handrail
            P(s * 0.37f, 0f, 1.25f, 0.05f, 3.0f, 0.05f, Yellow);
            P(s * 0.37f, 0f, 0.75f, 0.05f, 2.0f, 0.05f, Yellow);
            P(s * 0.37f, 2.95f, 1.0f, 0.04f, 0.04f, 0.5f, Yellow);
            foreach (float zz in new[] { -0.85f, 1.2f }) { Vector3 w = o + q * new Vector3(s * 0.37f, 0.06f, zz); Tube(mb, w - q * new Vector3(0.025f, 0f, 0f), w + q * new Vector3(0.025f, 0f, 0f), 0.06f, Rubber, 10); }
        }
        P(0f, 2.95f, 1.27f, 0.74f, 0.04f, 0.04f, Yellow);
        Kit.AddBox(solid, o + q * new Vector3(0f, 0f, 0.2f), new Vector3(0.85f, 2.0f, 2.3f), Color.white, yaw);
    }

    // ---------------------------------------------------------------- services: sprinklers, ducts, trays, fans

    void Services()
    {
        float top = F + E;
        Color sprink = C(0.82f, 0.1f, 0.08f);
        // sprinkler mains along the building, branches across, heads on them
        foreach (float x in new[] { -15f, -5f, 5f, 15f })
        {
            float y = top + Ridge * (1f - Mathf.Abs(x) / HW) - 1.1f;
            for (int k = 0; k < 8; k++) { float z0 = -HD + 0.6f + k * 6.1f; Tube(Cell(M.In, new Vector3(x, y, z0 + 3f)), new Vector3(x, y, z0), new Vector3(x, y, z0 + 6.1f), 0.06f, sprink, 8, false); }
        }
        for (float z = -HD + 3.1f; z < HD - 1f; z += 6.25f)
            for (int i = 0; i < 8; i++)
            {
                float xa = -HW + 1f + i * 6.25f, xb = xa + 6.25f, xm = (xa + xb) / 2f;
                float y = top + Ridge * (1f - Mathf.Abs(xm) / HW) - 1.3f;
                Tube(Cell(M.In, new Vector3(xm, y, z)), new Vector3(xa, y, z), new Vector3(xb, y, z), 0.025f, sprink, 6, false);
                for (float hx = xa + 1f; hx < xb; hx += 2f) Box(M.In, hx, y - 0.1f, z, 0.04f, 0.08f, 0.04f, C(0.8f, 0.7f, 0.3f));
            }
        // a round duct along the back and left walls, with outlets
        for (int i = 0; i < 8; i++)
        {
            float xa = -HW + 1.5f + i * 6.1f, xb = xa + 6.1f;
            Tube(Cell(M.In, new Vector3((xa + xb) / 2f, 17f, -HD + 1.2f)), new Vector3(xa, F + 16.8f, -HD + 1.2f), new Vector3(xb, F + 16.8f, -HD + 1.2f), 0.45f, Galv, 14, false);
            Box(M.In, (xa + xb) / 2f, F + 16.1f, -HD + 1.2f, 0.5f, 0.3f, 0.5f, SteelLight);
        }
        for (int i = 0; i < 7; i++)
        {
            float za = -HD + 1.2f + i * 6.5f, zb = za + 6.5f;
            Tube(Cell(M.In, new Vector3(-HW + 1.2f, 17f, (za + zb) / 2f)), new Vector3(-HW + 1.2f, F + 16.8f, za), new Vector3(-HW + 1.2f, F + 16.8f, zb), 0.45f, Galv, 14, false);
        }
        // cable trays over the racking
        foreach (float x in new[] { -5f, 7f })
            for (int k = 0; k < 4; k++)
            {
                float z0 = -12f + k * 6f;
                Box(M.In, x, F + 12.8f, z0 + 3f, 0.4f, 0.03f, 6f, Galv);
                foreach (int s in new[] { -1, 1 }) Box(M.In, x + s * 0.2f, F + 12.8f, z0 + 3f, 0.02f, 0.1f, 6f, Galv);
                Box(M.In, x, F + 12.83f, z0 + 3f, 0.3f, 0.05f, 6f, Black);
            }
        // three big ceiling fans
        foreach (var (fx, fz) in new[] { (-9f, 9.5f), (9f, 9.5f), (0f, -8.5f) })
        {
            float y = F + 18.6f, yTop = top + Ridge * (1f - Mathf.Abs(fx) / HW) - 0.6f;
            Box(M.In, fx, y + 0.2f, fz, 0.08f, yTop - y - 0.2f, 0.08f, Steel);
            Frustum(Cell(M.In, new Vector3(fx, y, fz)), new Vector3(fx, y - 0.1f, fz), 0.35f, 0.2f, 0.35f, C(0.2f, 0.2f, 0.22f), 14, true, true);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f + 15f, ar = a * Mathf.Deg2Rad;
                Box(M.In, fx + Mathf.Sin(ar) * 2.2f, y, fz + Mathf.Cos(ar) * 2.2f, 0.26f, 0.03f, 3.7f, Brushed, a);
                Box(M.In, fx + Mathf.Sin(ar) * 4.05f, y - 0.02f, fz + Mathf.Cos(ar) * 4.05f, 0.27f, 0.07f, 0.06f, C(0.95f, 0.75f, 0.1f), a);
            }
        }
        // fire hose reels on the columns, extinguisher boards, exit signs over the fire doors, heaters high up
        foreach (float z in new[] { -12.5f, 6.25f })
            foreach (int sx in new[] { -1, 1 })
            {
                float x = sx * (HW - 0.95f);
                Tube(Cell(M.In, new Vector3(x, F + 1.5f, z)), new Vector3(x, F + 1.5f, z - 0.1f), new Vector3(x, F + 1.5f, z + 0.1f), 0.35f, Red, 16);
                Tube(Cell(M.In, new Vector3(x, F + 1.5f, z)), new Vector3(x, F + 1.5f, z - 0.12f), new Vector3(x, F + 1.5f, z + 0.12f), 0.15f, C(0.9f, 0.85f, 0.2f), 12);
            }
        Glow(-1f, F + 2.6f, -HD + 0.42f, 0.74f, 0.29f, 0.04f, new Color(0.2f, 1f, 0.35f));
        Glow(HW - 0.42f, F + 2.6f, 8.5f, 0.04f, 0.29f, 0.74f, new Color(0.2f, 1f, 0.35f));      // (the side door: z 8.5, before the terraces)
        Decal(M.In, new Vector3(-1f, F + 2.745f, -HD + 0.445f), Vector3.left, Vector3.up, 0.66f, 0.24f, "exit_sign");
        Decal(M.In, new Vector3(HW - 0.445f, F + 2.745f, 8.5f), Vector3.back, Vector3.up, 0.66f, 0.24f, "exit_sign");
        // the extinguishers' signs on the walls over them
        foreach (float x in new[] { -6.1f, 6.1f }) Decal(M.In, new Vector3(x, F + 1.9f, HD - 0.22f), Vector3.right, Vector3.up, 0.25f, 0.25f, "extinguisher_sign");
        Decal(M.In, new Vector3(-2.6f, F + 1.9f, -HD + 0.22f), Vector3.left, Vector3.up, 0.25f, 0.25f, "extinguisher_sign");
        Decal(M.In, new Vector3(HW - 0.22f, F + 1.9f, 10.2f), Vector3.back, Vector3.up, 0.25f, 0.25f, "extinguisher_sign");
        Box(M.In, HW - 0.3f, F, 8.5f, 0.1f, 2.3f, 1.4f, C(0.15f, 0.5f, 0.25f));      // the side fire door (inside)
        Box(M.In, -1f, F, -HD + 0.3f, 1.4f, 2.3f, 0.1f, C(0.15f, 0.5f, 0.25f));
        foreach (float z in new[] { -15f, 0f, 15f }) foreach (int sx in new[] { -1, 1 }) Box(M.In, sx * (HW - 0.5f), F + 12f, z, 0.5f, 0.7f, 1.4f, C(0.85f, 0.45f, 0.12f));
    }

    // ---------------------------------------------------------------- lamps

    void Lamps()
    {
        // (2026-12-10, the user: "lighting should also be enhanced as well so there are some darker corners of the
        // warehouse": fewer lamps than before, some fittings out, and the light baked with its shadows)
        float top = F + E;
        // high-bays hung at 13 m: over the pick modules' roofs, the terraces, the equipment bay and the front; (x, z, lit)
        var bays = new List<(float x, float z, bool lit)>
        {
            (-12.5f, -6f, true), (-6.5f, 3f, true), (9.3f, -6f, true), (15.3f, 3f, true),
            (20f, -10f, true), (22.5f, -1f, true),
            (-1f, -8f, true), (3f, -8f, true), (1f, -1.5f, true), (-1f, 5f, true), (3f, 5f, false),
            (-12f, 15f, true), (0f, 15f, true), (12f, 15f, true), (-12f, 21.5f, false), (0f, 21.5f, true), (12f, 21.5f, true),
        };
        foreach (var (x, z, lit) in bays)
        {
            float y = F + 13f, yTop = top + Ridge * (1f - Mathf.Abs(x) / HW) - 0.4f;
            Box(M.In, x, y + 0.35f, z, 0.03f, yTop - y - 0.35f, 0.03f, Steel);
            Frustum(Cell(M.In, new Vector3(x, y, z)), new Vector3(x, y, z), 0.45f, 0.14f, 0.38f, Brushed, 16, true, false);
            Box(M.In, x, y + 0.38f, z, 0.32f, 0.22f, 0.32f, On(LPaint, 0.3f, 0.32f, 0.35f));      // the driver's box
            if (!lit) { Box(M.In, x, y - 0.005f, z, 0.6f, 0.01f, 0.6f, On(LGrp, 0.5f, 0.52f, 0.55f)); DeadLamp(); continue; }
            Glow(x, y + 0.01f, z, 0.62f, 0.03f, 0.62f, new Color(1f, 0.98f, 0.92f));
            Lamp(x, y - 0.4f, z, "cold 19.0 8.5", 1, 95f, 26f);
        }
        // tubes under the pick modules' walkways: two along each aisle and one over each outer walkway, every tier (one in
        // five out); under the stair towers' upper landings; under the terraces' steps
        var tubes = new List<(float x, float y, float z, bool lit)>();
        int count5 = 0;
        for (int m = 0; m < ModX.Length; m++)
            for (int t = 1; t <= 4; t++)
            {
                float y = TierY(t);
                var spots = new List<(float x, float z)> { (AisleX(m, 0), -6.5f), (AisleX(m, 0), 2.3f), (AisleX(m, 1), -6.5f), (AisleX(m, 1), 2.3f), (ModX[m] + 0.4f, -2.1f), (ModX[m] + ModW - 0.4f, -2.1f) };
                foreach (var (x, z) in spots) tubes.Add((x, y, z, (count5++ * 7 + t * 3 + m) % 5 != 2));
            }
        for (int m = 0; m < ModX.Length; m++) { tubes.Add((StairX[m] + Flight + Landing / 2f, TierY(3), 8.5f, true)); tubes.Add((StairX[m] - Landing / 2f, TopY, 8.5f, m == 1)); }
        foreach (var (x, y, z, lit) in new[] { (20f, TierY(1), -10f, true), (20f, TierY(1), -3f, false), (20f, TierY(1), 2f, true), (22.6f, TierY(2), -9f, true), (22.6f, TierY(2), -1f, true), (24.9f, TierY(3), -9f, false), (24.9f, TierY(3), -1f, true) })
            tubes.Add((x, y, z, lit));
        foreach (var (x, y, z, lit) in tubes)
        {
            Box(M.In, x, y - 0.21f, z, 0.16f, 0.07f, 1.5f, On(LPaint, 0.85f, 0.86f, 0.87f));
            if (!lit) { DeadLamp(); continue; }
            Glow(x, y - 0.23f, z, 0.12f, 0.04f, 1.4f, new Color(0.95f, 0.98f, 1f));
            Lamp(x, y - 0.45f, z, "cold 6.5 1.0", 2, 6f, 9f);
        }
        // tubes under the decks (some out: the back corners are dark)
        foreach (var (x, lit) in new[] { (-20f, false), (-12f, true), (-4f, true), (4f, true), (12f, false), (20f, false) })
        {
            Box(M.In, x, L1 - 0.56f, -17f, 1.5f, 0.07f, 0.16f, On(LPaint, 0.85f, 0.86f, 0.87f));
            if (!lit) { DeadLamp(); continue; }
            Glow(x, L1 - 0.6f, -17f, 1.4f, 0.05f, 0.12f, new Color(0.95f, 0.98f, 1f));
            Lamp(x, L1 - 0.9f, -17f, "cold 9.0 1.5", 2, 9f, 11f);
        }
        foreach (var (x, lit) in new[] { (-18f, false), (-6f, true), (6f, false), (18f, true) })
        {
            Box(M.In, x, L2 - 0.56f, -21.5f, 1.5f, 0.07f, 0.16f, On(LPaint, 0.85f, 0.86f, 0.87f));
            if (!lit) { DeadLamp(); continue; }
            Glow(x, L2 - 0.6f, -21.5f, 1.4f, 0.05f, 0.12f, new Color(0.95f, 0.98f, 1f));
            Lamp(x, L2 - 0.9f, -21.5f, "cold 8.5 1.2", 2, 8f, 11f);
        }
        // the back tier and the side block's top, from lamps on the rafters
        foreach (var (x, z) in new[] { (-4f, -21.5f), (16f, -21.5f), (-21.5f, -4f) })
        {
            Box(M.In, x, L2 + 4.6f, z, 0.5f, 0.2f, 0.5f, Brushed);
            Glow(x, L2 + 4.59f, z, 0.4f, 0.02f, 0.4f, new Color(1f, 0.98f, 0.92f));
            Lamp(x, L2 + 4.2f, z, "cold 10.0 2.0", 1, 16f, 16f);
        }
        // small lamps over the catwalks
        foreach (var (x, z) in new[] { (24.4f, 4f), (10f, 0.9f), (-8f, 0.9f), (-16f, 0.9f) })
        {
            Box(M.In, x, L3 + 3.3f, z, 0.25f, 0.14f, 0.25f, Brushed);
            Glow(x, L3 + 3.29f, z, 0.2f, 0.02f, 0.2f, new Color(1f, 0.96f, 0.88f));
            Lamp(x, L3 + 3.0f, z, "cold 7.5 1.1", 1, 7f, 10f);
        }
        Lamp(-21.5f, L1 + 3f, -9f, "cold 7.0 1.0", 2, 8f, 10f);
    }

    // ---------------------------------------------------------------- Christmas

    void Christmas()
    {
        // light strings along the front's gable, the canopy, the railings of the mezzanines and the modules' roofs, the catwalk
        float top = F + E;
        Kit.LightString(b, "Gable Lights", new List<Vector3> { new Vector3(-HW - 0.2f, top + 0.1f, HD + 0.4f), new Vector3(0f, top + Ridge + 0.15f, HD + 0.4f), new Vector3(HW + 0.2f, top + 0.1f, HD + 0.4f) }, 0.3f, 0.6f, false, false, 401);
        Kit.LightString(b, "Canopy Lights", new List<Vector3> { new Vector3(-DoorHalf - 1.2f, F + DoorTop + 0.55f, HD + 3.75f), new Vector3(DoorHalf + 1.2f, F + DoorTop + 0.55f, HD + 3.75f) }, 0.05f, 0.4f, false, false, 402);
        Kit.LightString(b, "Mezzanine Lights", new List<Vector3> { new Vector3(ModX[0] + ModW, L1 + RailH + 0.05f, -13.9f), new Vector3(ModX[1], L1 + RailH + 0.05f, -13.9f) }, 0.35f, 0.5f, false, false, 403);
        Kit.LightString(b, "Office Lights", new List<Vector3> { new Vector3(-25.6f, L1 + RailH + 0.05f, 9.9f), new Vector3(-17f, L1 + RailH + 0.05f, 9.9f), new Vector3(-17f, L1 + RailH + 0.05f, MFront) }, 0.3f, 0.5f, false, false, 404);
        for (int m = 0; m < ModX.Length; m++)      // along each module's roof's front, round its top landing
        {
            float y = TopY + RailH + 0.05f, sa = StairX[m];
            Kit.LightString(b, "Pick Tower Lights " + (m + 1) + "W", new List<Vector3> { new Vector3(m == 0 ? -17f : ModX[m], y, MFront - 0.03f), new Vector3(sa - Landing, y, MFront - 0.03f),
                new Vector3(sa - Landing, y, BandB1 - 0.03f), new Vector3(sa, y, BandB1 - 0.03f), new Vector3(sa, y, BandB0) }, 0.25f, 0.5f, false, false, 407 + 2 * m);
            Kit.LightString(b, "Pick Tower Lights " + (m + 1) + "E", new List<Vector3> { new Vector3(sa, y, MFront - 0.03f), new Vector3(ModX[m] + ModW, y, MFront - 0.03f) }, 0.25f, 0.5f, false, false, 408 + 2 * m);
        }
        Kit.LightString(b, "Catwalk Lights", new List<Vector3> { new Vector3(-19.8f, L3 + RailH + 0.05f, 1.85f), new Vector3(-2f, L3 + RailH + 0.05f, 1.85f) }, 0.35f, 0.55f, false, false, 405);
        // the tree by the docks, dressed, a star on top, lights round it
        var tree = Cell(M.In, new Vector3(-7.5f, F + 1f, 20f));
        Frustum(tree, new Vector3(-7.5f, F, 20f), 0.55f, 0.5f, 0.5f, On(LPlastic, 0.55f, 0.15f, 0.12f), 14);
        tree.Tag = LWhite;
        Kit.AddPine(tree, new Vector3(-7.5f, F + 0.4f, 20f), 5.4f, 77);
        var balls = new System.Random(5);
        Color[] orn = { C(0.9f, 0.1f, 0.1f), C(0.95f, 0.8f, 0.2f), C(0.2f, 0.4f, 0.9f), C(0.95f, 0.95f, 0.95f) };
        for (int i = 0; i < 46; i++)
        {
            float t = (float)balls.NextDouble(), a = (float)balls.NextDouble() * 6.283f, h = 0.9f + t * 4.4f, r = (1f - t) * 1.6f + 0.15f;
            Tube(tree, new Vector3(-7.5f + Mathf.Cos(a) * r, F + h, 20f + Mathf.Sin(a) * r), new Vector3(-7.5f + Mathf.Cos(a) * r, F + h + 0.12f, 20f + Mathf.Sin(a) * r), 0.06f, orn[i % orn.Length], 8);
        }
        tree.Tag = LWhite;
        Kit.AddStar(tree, new Vector3(-7.5f, F + 6.05f, 20f), 0.38f, 0.1f, C(1f, 0.85f, 0.25f));
        var spiral = new List<Vector3>();
        for (int i = 0; i <= 28; i++) { float t = i / 28f, a = t * 6.283f * 3.5f, r = (1f - t) * 1.75f + 0.2f; spiral.Add(new Vector3(-7.5f + Mathf.Cos(a) * r, F + 0.9f + t * 4.6f, 20f + Mathf.Sin(a) * r)); }
        Kit.LightString(b, "Tree Lights", spiral, 0.02f, 0.3f, false, false, 406);
        // the wreath over the sign (2026-12-10, the user: "update the wreath to look more realistic")
        Wreath(new Vector3(0f, WreathY, HD + 0.47f), 1.8f);
    }

    // ---------------------------------------------------------------- the wreath
    const float WreathY = F + 17.35f;      // its middle (the sign's lights' top is at F + 14.3, the eaves at F + 20)

    // a quad seen from 'outward' (whichever way its corners run)
    static void QuadOut(MeshBuilder mb, Vector3 c0, Vector3 c1, Vector3 c2, Vector3 c3, Vector3 outward, Color col)
    {
        if (Vector3.Dot(Vector3.Cross(c3 - c0, c1 - c0), outward) >= 0f) mb.Quad(c0, c1, c2, c3, col);
        else mb.Quad(c0, c3, c2, c1, col);
    }

    // a ring of tube round 'c' in the wall's plane (x, y), facing +z: major radius R, the tube's radius r
    static void Torus(MeshBuilder mb, Vector3 c, float R, float r, int segU, int segV, Color col)
    {
        Vector3 P(int i, int j)
        {
            float a = 2f * Mathf.PI * i / segU, t = 2f * Mathf.PI * j / segV;
            var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            return c + radial * (R + r * Mathf.Cos(t)) + Vector3.forward * (r * Mathf.Sin(t));
        }
        for (int i = 0; i < segU; i++)
            for (int j = 0; j < segV; j++)
            {
                Vector3 p00 = P(i, j), p10 = P(i + 1, j), p11 = P(i + 1, j + 1), p01 = P(i, j + 1);
                float a = 2f * Mathf.PI * (i + 0.5f) / segU;
                Vector3 ringPoint = c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R;
                QuadOut(mb, p00, p10, p11, p01, (p00 + p11) * 0.5f - ringPoint, col);
            }
    }

    // a flat slab from 'a' along 'u' (len long), its broad faces square to 'v' (t thick, towards v), w0 wide at a and w1 at
    // its far end: a ribbon's piece
    static void Slab(MeshBuilder mb, Vector3 a, Vector3 u, Vector3 v, float len, float w0, float w1, float t, Color col)
    {
        u = u.normalized; v = (v - u * Vector3.Dot(v, u)).normalized;
        Vector3 w = Vector3.Cross(u, v);
        Vector3 P(float x, float y, float z) => a + u * x + v * y + w * z;
        Vector3[] lo = { P(0f, 0f, -w0 / 2f), P(len, 0f, -w1 / 2f), P(len, 0f, w1 / 2f), P(0f, 0f, w0 / 2f) };
        Vector3[] hi = { P(0f, t, -w0 / 2f), P(len, t, -w1 / 2f), P(len, t, w1 / 2f), P(0f, t, w0 / 2f) };
        Vector3 mid = P(len / 2f, t / 2f, 0f);
        for (int i = 0; i < 4; i++) QuadOut(mb, lo[i], lo[(i + 1) % 4], hi[(i + 1) % 4], hi[i], (lo[i] + hi[(i + 1) % 4]) * 0.5f - mid, col);
        QuadOut(mb, hi[0], hi[1], hi[2], hi[3], v, col);
        QuadOut(mb, lo[0], lo[1], lo[2], lo[3], -v, col);
    }

    // A fir wreath on the cladding, facing out: a dark core under some 1,500 needle sprays in five greens, all wired in
    // leaning the same way round the ring as a real one is, the ones on its top dusted with snow (they take the shell's
    // snow; the rest are dry); pine cones, holly berries, gold and red baubles, a velvet bow with two loops and two tails at
    // its foot, warm lights wound through it (lit at night), and the hook and cord it hangs from
    void Wreath(Vector3 c, float R)
    {
        MeshBuilder mb = shell;
        var rnd = new System.Random(1225);
        float Rf(float lo, float hi) => lo + (float)rnd.NextDouble() * (hi - lo);
        Color Dry(float r, float g, float bl) => Kit.Dry(new Color(r, g, bl).linear);
        Color[] greens = { Dry(0.06f, 0.22f, 0.1f), Dry(0.08f, 0.28f, 0.13f), Dry(0.11f, 0.31f, 0.19f), Dry(0.05f, 0.17f, 0.09f), Dry(0.15f, 0.34f, 0.15f) };
        const float r = 0.33f;
        Torus(mb, c, R, r * 0.72f, 56, 8, greens[3]);
        // the sprigs: needle sprays tapering to their tips (two crossed blades), from round the front and sides of the tube
        for (int i = 0; i < 1500; i++)
        {
            float a = Rf(0f, 2f * Mathf.PI), phi = Rf(-0.7f, Mathf.PI + 0.7f);      // round the ring; round the tube, outer edge over the front to the inner
            var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            var tangent = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
            Vector3 n = radial * Mathf.Cos(phi) + Vector3.forward * Mathf.Sin(phi);
            Vector3 p = c + radial * R + n * (r * Rf(0.45f, 0.75f));
            Vector3 dir = (tangent * Rf(0.7f, 1.1f) + n * Rf(0.25f, 0.6f) + new Vector3(Rf(-0.25f, 0.25f), Rf(-0.25f, 0.25f), Rf(-0.15f, 0.15f))).normalized;
            float len = Rf(0.2f, 0.34f);
            bool top = radial.y > 0.55f && n.y > 0.35f;      // facing up on the ring's top: a little snow lies there
            Color g = greens[rnd.Next(greens.Length)];
            if (top && rnd.NextDouble() < 0.6) g = new Color(g.r, g.g, g.b, 1f);
            Vector3 across = Vector3.Cross(dir, n).normalized;
            Slab(mb, p, dir, n, len, 0.085f, 0.02f, 0.012f, g);
            Slab(mb, p + dir * (len * 0.08f), dir, across, len * 0.85f, 0.06f, 0.015f, 0.01f, g);
        }
        // pine cones: a stack of scales narrowing to a tip, lying in the greenery
        Color cone = Dry(0.36f, 0.22f, 0.11f), coneDark = Dry(0.22f, 0.13f, 0.07f);
        for (int k = 0; k < 9; k++)
        {
            float a = (k * 40f + 13f + Rf(-8f, 8f)) * Mathf.Deg2Rad;
            var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            var tangent = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
            Vector3 p = c + radial * (R + Rf(-0.12f, 0.12f)) + Vector3.forward * (r * 0.85f);
            Vector3 d = (tangent * (k % 2 == 0 ? 1f : -1f) + radial * Rf(-0.4f, 0.4f)).normalized;
            for (int s2 = 0; s2 < 5; s2++)
                Kit.AddBall(mb, p + d * (s2 * 0.045f), 0.075f - s2 * 0.011f, s2 % 2 == 0 ? cone : coneDark);
        }
        // holly berries in threes, baubles
        Color berry = Dry(0.72f, 0.04f, 0.05f);
        for (int k = 0; k < 14; k++)
        {
            float a = (k * 25.7f + Rf(-6f, 6f)) * Mathf.Deg2Rad;
            var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            Vector3 p = c + radial * (R + Rf(-0.18f, 0.18f)) + Vector3.forward * (r * 0.95f);
            for (int s2 = 0; s2 < 3; s2++) Kit.AddBall(mb, p + new Vector3(Mathf.Cos(s2 * 2.1f), Mathf.Sin(s2 * 2.1f), 0f) * 0.04f, 0.032f, berry);
        }
        Color[] baubles = { Dry(0.85f, 0.65f, 0.2f), Dry(0.62f, 0.05f, 0.07f), Dry(0.9f, 0.72f, 0.28f) };
        for (int k = 0; k < 8; k++)
        {
            float a = (k * 45f + 30f) * Mathf.Deg2Rad;
            if (Mathf.Sin(a) < -0.8f) continue;      // (not behind the bow)
            var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            Kit.AddBall(mb, c + radial * (R + Rf(-0.1f, 0.15f)) + Vector3.forward * (r * 0.8f), 0.075f, baubles[k % baubles.Length]);
        }
        // the bow at its foot: a knot, two loops (each a puffed ribbon, out and back), two tails with cut ends
        Color velvet = Dry(0.56f, 0.03f, 0.05f), velvetDark = Dry(0.38f, 0.02f, 0.04f);
        Vector3 knot = c + new Vector3(0f, -R, r + 0.04f);
        foreach (int s2 in new[] { -1, 1 })
        {
            Vector3 out1 = new Vector3(s2 * 0.95f, 0.32f, 0.1f);
            Slab(mb, knot + new Vector3(0f, 0.03f, 0.05f), out1, new Vector3(-0.15f * s2, 0.1f, 1f), 0.46f, 0.11f, 0.26f, 0.025f, velvet);      // the loop's front
            Slab(mb, knot + new Vector3(0f, -0.03f, -0.02f), out1 + new Vector3(0f, 0.1f, -0.15f), new Vector3(0.1f * s2, -0.05f, 1f), 0.44f, 0.1f, 0.24f, 0.02f, velvetDark);      // its back
            Slab(mb, knot + new Vector3(s2 * 0.38f, 0.12f, 0.02f), new Vector3(0f, 1f, 0f), new Vector3(s2, 0f, 0.4f), 0.2f, 0.24f, 0.24f, 0.02f, velvet);      // its far end
            Vector3 tail = new Vector3(s2 * 0.42f, -1f, 0.18f);
            Slab(mb, knot + new Vector3(s2 * 0.04f, -0.05f, 0.03f), tail, new Vector3(0f, 0.15f, 1f), 0.62f, 0.12f, 0.13f, 0.015f, velvet);
            Vector3 tipBase = knot + new Vector3(s2 * 0.04f, -0.05f, 0.03f) + tail.normalized * 0.62f;
            foreach (int c2 in new[] { -1, 1 })      // the swallow-tail cut
                Slab(mb, tipBase + Vector3.Cross(tail.normalized, Vector3.forward) * (c2 * 0.033f), tail, new Vector3(0f, 0.15f, 1f), 0.08f, 0.06f, 0.012f, 0.015f, velvet);
        }
        Kit.AddBox(mb, knot + new Vector3(0f, -0.07f, 0.02f), new Vector3(0.15f, 0.15f, 0.1f), velvet);
        // the cord and hook it hangs from
        Beam(mb, c + new Vector3(0f, R + r * 0.6f, 0f), new Vector3(0f, F + E - 0.6f, HD + 0.25f), 0.025f, 0.025f, velvet);
        Kit.AddBox(mb, new Vector3(0f, F + E - 0.7f, HD + 0.22f), new Vector3(0.08f, 0.12f, 0.08f), Dry(0.3f, 0.3f, 0.32f));
        // warm lights wound through it
        var wind = new List<Vector3>();
        for (int k = 0; k <= 36; k++)
        {
            float a = 2f * Mathf.PI * k / 36f, t = a * 6f;      // round the ring six times round the tube
            if (k == 36) { wind.Add(wind[0]); break; }
            var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            wind.Add(c + radial * (R + r * 0.9f * Mathf.Cos(t)) + Vector3.forward * (r * (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t)))));
        }
        Kit.LightString(b, "Wreath Lights", wind, 0f, 0.2f, false, false, 408, new[] { new Color(1f, 0.85f, 0.55f) });
    }

    // ---------------------------------------------------------------- the seeker's booth, its board, plate and lamps

    void Booth()
    {
        const float bx = 20f, bz = 20.5f, bw = 4f, bd = 3.6f, bh = 3f;      // its middle, width, depth, height; open to -x
        Both(M.In, bx, F, bz - bd / 2f, bw, bh, 0.15f, BoothBlue);
        Both(M.In, bx, F, bz + bd / 2f, bw, bh, 0.15f, BoothBlue);
        Both(M.In, bx + bw / 2f, F, bz, 0.15f, bh, bd, BoothBlue);
        Both(M.In, bx - bw / 2f, F, bz - bd / 2f + 0.6f, 0.15f, bh, 1.2f, BoothBlue);
        Both(M.In, bx - bw / 2f, F, bz + bd / 2f - 0.6f, 0.15f, bh, 1.2f, BoothBlue);
        Both(M.In, bx - bw / 2f, F + 2.2f, bz, 0.15f, bh - 2.2f, bd, BoothBlue);
        Both(M.In, bx, F + bh, bz, bw + 0.2f, 0.12f, bd + 0.2f, BoothBlue);
        Box(M.In, bx, F, bz + bd / 2f - 0.4f, 1.6f, 0.45f, 0.5f, Wood);      // a bench to wait on, clear of the button
        Lamp(bx + 0.5f, F + 2.6f, bz, "FFD8A8 3.5 0.4", 0, 2.5f, 5f);
        b.Empty("Seeker Booth Inside", bx + 0.6f, bz, F + 0.1f, false);
        IsleKit.PaintedWords(b, "Seeker Board", "Seeker", bx, bz - bd / 2f - 0.09f, 180f, 2.2f, F + 1.2f, 0.72f, false, 0f, true);
        // the hut's room, and the button that starts a round as the seeker, on the back wall facing the way in (the user,
        // 2026-12-16: "should be in the hut, not clicking on the 'seeker' logo"): a red cap on a yellow collar on a dark plate
        const float wall = bx + bw / 2f - 0.075f, by = F + 1.35f;
        Both(M.In, wall - 0.02f, by - 0.35f, bz, 0.04f, 0.7f, 0.7f, On(LPaint, 0.15f, 0.16f, 0.18f));
        var cap = Cell(M.In, new Vector3(wall, by, bz));
        Tube(cap, new Vector3(wall - 0.04f, by, bz), new Vector3(wall - 0.1f, by, bz), 0.24f, Yellow, 20);
        Tube(cap, new Vector3(wall - 0.1f, by, bz), new Vector3(wall - 0.2f, by, bz), 0.18f, Red, 20);
        Piece plate = b.Empty("Seeker Plate", wall - 0.12f, bz, by, false);
        plate.Transform.rotation = b.Root.transform.rotation;
        plate.Transform.localScale = new Vector3(0.3f, 0.8f, 0.8f);
        Piece room = b.Empty("Seeker Booth Room", bx, bz, F + bh / 2f, false);
        room.Transform.rotation = b.Root.transform.rotation;
        room.Transform.localScale = new Vector3(bw + 0.2f, bh, bd);
        for (int k = 1; k <= 9; k++)
        {
            float x = bx - 1.6f + (k - 1) * 0.4f, y = F + 2.3f;
            var off = new MeshBuilder();
            Kit.AddBall(off, Vector3.zero, 0.13f, Kit.Dry(new Color(0.12f, 0.12f, 0.12f)));
            Piece offPiece = b.MeshPiece("Hunt Lamp " + k + " Off", off.ToMesh(), matIn, false);
            offPiece.Transform.position = b.WorldPoint(x, bz - bd / 2f - 0.15f, y, false);
            var on = new MeshBuilder();
            Kit.AddGlow(on, Vector3.zero, new Vector3(0.24f, 0.24f, 0.24f), 0f, new Color(1f, 0.92f, 0.75f), k * 0.3f);
            Piece onPiece = b.MeshPiece("Hunt Lamp " + k + " On", on.ToMesh(), matGlow, false);
            onPiece.Transform.position = b.WorldPoint(x, bz - bd / 2f - 0.15f, y, false);
            onPiece.Go.SetActive(false);
        }
    }

    // ---------------------------------------------------------------- the round's switches, its clock, the rules (2026-12-12)
    // The user: "ten minute rounds after the blind time expires by default, with configurable switches within the warehouse
    // to change how the game works", and "If hiders sit for more than 120s, there should be a faint outline around them
    // until they move 10m or more. This is also a toggleable option." (Since 2026-12-24 a ping they give every 60 s instead, PropHunt.cs.) Beside the booth, a board of three buttons, each
    // named over it with its lamps under the name: the seek time (5, 10, 15, 20 minutes: lamps lit up to the choice), what
    // a wrong guess costs (nothing, the default, or 30 s off the clock: one lamp of two), the camper's ping (lit: on). A press
    // between rounds turns the setting on (PropHunt.cs: the empty "Hunt Switch <name>" is the button, its scale its box).
    // Over the booth the clock: MM:SS, seven segments a digit ("Hunt Clock d a" to "g"; PropHunt.cs lights them). Left of
    // the switches the rules' board (BoardReader shows the rules to whoever presses use on it). "Hunt Sounds", switched
    // off, holds the ping (tools\huntsound.py) on a source PropHunt.cs copies.
    void Panel()
    {
        const float pz = 18.75f, px = 16.3f, pw = 2.9f, y0 = F + 0.8f, y1 = F + 2.6f;
        foreach (int s in new[] { -1, 1 }) Both(M.In, px + s * (pw / 2f + 0.05f), F, pz + 0.03f, 0.1f, y1 + 0.1f - F, 0.1f, Steel);
        Both(M.In, px, y0, pz + 0.03f, pw, y1 - y0, 0.06f, On(LPaint, 0.15f, 0.16f, 0.18f));
        Box(M.In, px, y1, pz + 0.03f, pw + 0.3f, 0.06f, 0.14f, Steel);
        var cols = new (string name, string key, int many, int first)[] { ("Seek", "HuntSeekTime", 4, 1), ("Miss", "HuntMisses", 2, 0), ("Ping", "HuntPing", 1, 1) };
        for (int i = 0; i < cols.Length; i++)
        {
            var (name, key, many, first) = cols[i];
            float cx = px - 0.95f + i * 0.95f;      // (a reader facing the board looks along +z: -x is their left, the first switch's side)
            IsleKit.PaintedWords(b, "Hunt Switch " + name + " Board", key, cx, pz - 0.005f, 180f, 0.85f, F + 2.12f, 0.28f, false, 0f, true);
            for (int j = 0; j < many; j++)
            {
                float lx = cx + (j - (many - 1) / 2f) * 0.19f, ly = F + 1.86f;
                Box(M.In, lx, ly - 0.06f, pz - 0.02f, 0.13f, 0.12f, 0.04f, On(LPaint, 0.08f, 0.08f, 0.08f));      // the lens, dark
                var on = new MeshBuilder();
                Kit.AddGlow(on, Vector3.zero, new Vector3(0.1f, 0.1f, 0.03f), 0f, new Color(1f, 0.92f, 0.75f), i + j * 0.4f);
                Piece lamp = b.MeshPiece("Hunt Set " + name + " " + (first + j), on.ToMesh(), matGlow, false);
                lamp.Transform.position = b.WorldPoint(lx, pz - 0.055f, ly, false);
                lamp.Go.SetActive(false);
            }
            // the button: a red cap on a yellow collar
            var cap = Cell(M.In, new Vector3(cx, F + 1.35f, pz));
            Tube(cap, new Vector3(cx, F + 1.35f, pz), new Vector3(cx, F + 1.35f, pz - 0.05f), 0.15f, Yellow, 16);
            Tube(cap, new Vector3(cx, F + 1.35f, pz - 0.05f), new Vector3(cx, F + 1.35f, pz - 0.12f), 0.11f, Red, 16);
            Piece sw = b.Empty("Hunt Switch " + name, cx, pz - 0.1f, F + 1.35f, false);
            sw.Transform.rotation = b.Root.transform.rotation * Quaternion.Euler(0f, 180f, 0f);
            sw.Transform.localScale = new Vector3(0.7f, 0.6f, 0.3f);
        }

        // the clock over the booth's front: four digits of seven segments (dark red when off), a colon
        const float cz = 18.6f, cy = F + 3.62f, hw = 0.17f, hh = 0.3f, th = 0.065f;
        Both(M.In, 20f, F + 3.12f, cz + 0.08f, 2.3f, 1.0f, 0.12f, On(LPaint, 0.07f, 0.07f, 0.08f));
        Box(M.In, 20f, F + 4.12f, cz + 0.08f, 2.4f, 0.05f, 0.18f, Steel);
        Color led = new Color(1f, 0.3f, 0.12f);
        float[] dx = { 19.15f, 19.62f, 20.38f, 20.85f };
        var segs = new (char s, float u, float v, bool flat)[] { ('a', 0f, hh, true), ('b', hw, hh / 2f, false), ('c', hw, -hh / 2f, false), ('d', 0f, -hh, true), ('e', -hw, -hh / 2f, false), ('f', -hw, hh / 2f, false), ('g', 0f, 0f, true) };
        for (int d = 0; d < 4; d++)
            foreach (var (sc, u, v, flat) in segs)
            {
                Vector3 size = flat ? new Vector3(2f * hw - 0.05f, th, 0.02f) : new Vector3(th, hh - 0.05f, 0.02f);
                float x = dx[d] + u, y = cy + v;
                Box(M.In, x, y - size.y / 2f, cz + 0.015f, size.x, size.y, 0.01f, On(LPaint, 0.16f, 0.06f, 0.05f));
                var mb = new MeshBuilder();
                Kit.AddGlow(mb, Vector3.zero, size, 0f, led, d * 0.7f);
                Piece seg = b.MeshPiece("Hunt Clock " + d + " " + sc, mb.ToMesh(), matGlow, false);
                seg.Transform.position = b.WorldPoint(x, cz, y, false);
            }
        foreach (float v in new[] { 0.12f, -0.12f }) Glow(20f, cy + v, cz, 0.06f, 0.06f, 0.02f, led);

        // the ping. Its seeker must hear which way it comes from (no spread) and how far off it is, over a hall 52 m by 50
        const string pingPath = "Assets/Audio/Hunt/HuntPing.wav";
        var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(pingPath);
        if (clip == null) throw new System.Exception("PropHunt: " + pingPath + " is missing (python tools/huntsound.py makes it)");
        var sounds = new GameObject("Hunt Sounds"); sounds.transform.SetParent(b.Root.transform, false);
        var ping = new GameObject("Hunt Sound Ping"); ping.transform.SetParent(sounds.transform, false);
        var source = ping.AddComponent<AudioSource>();
        source.clip = clip; source.loop = false; source.playOnAwake = false; source.volume = 1f;
        source.spatialBlend = 1f; source.dopplerLevel = 0f; source.spread = 0f; source.priority = 60;
        source.rolloffMode = AudioRolloffMode.Logarithmic; source.minDistance = 6f; source.maxDistance = 120f;
        sounds.SetActive(false);

        // the rules' board, left of the switches: its name and players painted, the rules for whoever reads it
        Texture2D Load(string path)
        {
            var imp = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.TextureImporter;
            if (imp == null) return null;
            if (imp.wrapMode != TextureWrapMode.Clamp || !imp.mipmapEnabled || imp.alphaIsTransparency || imp.maxTextureSize < 1024)
            { imp.wrapMode = TextureWrapMode.Clamp; imp.mipmapEnabled = true; imp.alphaIsTransparency = false; imp.maxTextureSize = 1024; imp.SaveAndReimport(); }
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        Texture2D plateTex = Load("Assets/Textures/HowTo/PropHunt.png"), rulesTex = Load("Assets/Textures/HowToRules/PropHunt.png");
        if (plateTex == null || rulesTex == null) { Debug.Log("[BWM] Prop Hunt: no rules board (tools/howto_art.py paints it from docs/puzzle-variety/howto.json)"); return; }
        const float bxm = 13.35f, bwid = 1.8f, bfoot = F + 0.95f, btop = F + 2.15f;
        // (a piece of its own, not one with the warehouse: it goes when the host has the hint posts off, BoardReader.cs)
        var frame = new MeshBuilder(); Color steel = new Color(0.34f, 0.36f, 0.4f).linear, back = new Color(0.15f, 0.16f, 0.18f).linear;
        foreach (int s in new[] { -1, 1 }) Kit.AddBox(frame, new Vector3(s * (bwid / 2f + 0.08f), F, 0.03f), new Vector3(0.1f, btop + 0.15f - F, 0.1f), steel);
        Kit.AddBox(frame, new Vector3(0f, bfoot - 0.06f, 0.03f), new Vector3(bwid + 0.12f, btop - bfoot + 0.12f, 0.06f), back);
        Material framePaint = b.ShaderMaterial("BWM/Picture", "How To Frame", mat => { mat.SetFloat("_Indoor", 1f); mat.SetFloat("_Shine", 0.1f); });
        b.MeshPiece("How To Frame", frame.ToMesh(), framePaint).Transform.position = b.WorldPoint(bxm, pz, 0f, false);
        var face = new MeshBuilder();
        Color white = Color.white;
        face.QuadUV(new Vector3(-bwid / 2f, bfoot, -0.006f), new Vector3(bwid / 2f, bfoot, -0.006f), new Vector3(bwid / 2f, btop, -0.006f), new Vector3(-bwid / 2f, btop, -0.006f),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), white, white, white, white);
        Material platePaint = b.ShaderMaterial("BWM/Picture", "How To", mat => { mat.SetTexture("_MainTex", plateTex); mat.SetFloat("_Indoor", 1f); mat.SetFloat("_Shine", 0.15f); mat.SetFloat("_Cull", 0f); });
        Material rulesPaint = b.ShaderMaterial("BWM/Picture", "How To Rules", mat => { mat.SetTexture("_MainTex", rulesTex); mat.SetFloat("_Indoor", 1f); mat.SetFloat("_Shine", 0.15f); mat.SetFloat("_Cull", 0f); });
        b.MeshPiece("How To Board", face.ToMesh(), platePaint, false).Transform.position = b.WorldPoint(bxm, pz, 0f, false);
        Piece rulesPiece = b.MeshPiece("How To Rules", face.ToMesh(), rulesPaint, false);
        rulesPiece.Transform.position = b.WorldPoint(bxm, pz, 0f, false);
        rulesPiece.Go.SetActive(false);
    }

    // ---------------------------------------------------------------- the things

    sealed class KindGeo { public Vector3[] v; public Color[] c; public Vector2[] uv, tag; public int[] t; public Bounds bounds; }
    readonly Dictionary<string, KindGeo> geo = new Dictionary<string, KindGeo>();
    readonly Dictionary<string, int> count = new Dictionary<string, int>();
    readonly List<BoxCollider> decoyBoxes = new List<BoxCollider>();

    // Every thing must be reachable by a ray: a hider's use and a seeker's guess both stop at the first collider they meet
    // (a closed box round each shelving unit once hid every thing on its shelves). From 1.6 m out on four sides and from
    // above, the first collider met (the railings' see-through walls left out) must be the thing itself on at least one.
    int Unreachable(out string examples)
    {
        Physics.SyncTransforms();
        int bad = 0; var names = new List<string>();
        Quaternion turn = b.Root.transform.rotation;
        var dirs = new[] { new Vector3(1.6f, 0.25f, 0f), new Vector3(-1.6f, 0.25f, 0f), new Vector3(0f, 0.25f, 1.6f), new Vector3(0f, 0.25f, -1.6f), new Vector3(0.3f, 2.5f, 0.2f) };
        foreach (BoxCollider box in decoyBoxes)
        {
            Vector3 c = box.bounds.center;
            bool seen = false;
            foreach (Vector3 d in dirs)
            {
                Vector3 from = c + turn * d, dir = (c - from).normalized;
                float best = 1e9f; Collider first = null;
                foreach (RaycastHit h in Physics.RaycastAll(from, dir, (c - from).magnitude + 0.3f, ~0, QueryTriggerInteraction.Ignore))
                    if (h.collider != null && !h.collider.name.StartsWith("Hunt Clear", System.StringComparison.Ordinal) && h.distance < best) { best = h.distance; first = h.collider; }
                if (first == box) { seen = true; break; }
            }
            if (!seen) { bad++; if (names.Count < 15) { Vector3 at = b.Root.transform.InverseTransformPoint(c); names.Add(box.name + " (" + at.x.ToString("0.0") + ", " + at.y.ToString("0.0") + ", " + at.z.ToString("0.0") + ")"); } }
        }
        examples = string.Join(", ", names);
        return bad;
    }

    KindGeo Geo(string kind)
    {
        if (geo.TryGetValue(kind, out KindGeo g)) return g;
        var mb = new MeshBuilder();
        KindMesh(mb, kind);
        Mesh m = mb.ToMesh();
        Vector2[] tags = m.uv2;
        if (tags == null || tags.Length != m.vertexCount) tags = new Vector2[m.vertexCount];
        g = new KindGeo { v = m.vertices, c = m.colors, uv = m.uv, tag = tags, t = m.triangles, bounds = m.bounds };
        Object.DestroyImmediate(m);
        return geo[kind] = g;
    }

    // the kind's triangles added to a mesh, turned and moved (a disguise's model is made this way too: the same faces)
    static void Place(MeshBuilder mb, KindGeo g, Vector3 at, float yaw)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        for (int i = 0; i + 2 < g.t.Length; i += 3)
        {
            int a = g.t[i], b1 = g.t[i + 1], c2 = g.t[i + 2];
            mb.Tag = Mathf.RoundToInt(g.tag[a].x);
            mb.TriUV(at + q * g.v[a], at + q * g.v[b1], at + q * g.v[c2], g.uv[a], g.uv[b1], g.uv[c2], g.c[a]);
        }
    }

    void Decoy(string kind, float x, float y, float z, float yaw)
    {
        KindGeo g = Geo(kind);
        var at = new Vector3(x, y, z);
        Place(Cell(M.Things, at + Vector3.up * 0.3f), g, at, yaw);
        count.TryGetValue(kind, out int n); count[kind] = ++n;
        var go = new GameObject("Hunt Prop " + kind + " " + n);
        go.transform.SetParent(b.Root.transform, false);
        go.transform.position = b.WorldPoint(x, z, y, false);
        go.transform.rotation = b.Root.transform.rotation * Quaternion.Euler(0f, yaw, 0f);
        var box = go.AddComponent<BoxCollider>();
        box.center = g.bounds.center; box.size = g.bounds.size;
        decoyBoxes.Add(box);
        decoys++;
    }

    float R(float a, float c) => a + (float)random.NextDouble() * (c - a);
    float Square() => random.Next(4) * 90f + R(-4f, 4f);
    string Pick(string[] pool) => pool[random.Next(pool.Length)];
    bool Chance(double p) => random.NextDouble() < p;

    static readonly string[] Small = { "Small Box", "Small Box", "Paint Tins", "Toolbox", "Bucket", "Jerry Can", "Gas Bottle", "Present", "Tyres", "Drum", "Barrel", "Small Box" };
    static readonly string[] Middle = { "Big Box", "Crate", "Sacks", "Cable Reel", "Drum", "Barrel", "Tyres", "Present", "Big Box" };
    static readonly string[] Floor = { "Barrel", "Drum", "Cone", "Pallets", "Extinguisher", "Bin", "Trolley", "Ladder", "Crate", "Big Box", "Small Box", "Paint Tins", "Cable Reel", "Gas Bottle", "Tyres", "Bucket", "Sacks", "Jerry Can", "Pallet Jack", "Wrapped Pallet",
        "IBC Tank", "Roll Cage", "Bale", "Floor Fan", "Safety Barrier", "Water Cooler" };

    // the kinds' sizes, from their models: a shelf takes only what fits under the one above it
    float Tall(string kind) => Geo(kind).bounds.max.y;
    float Wide(string kind) { Vector3 sz = Geo(kind).bounds.size; return Mathf.Max(sz.x, sz.z); }
    string Fit(string[] pool, float high, float wide)
    {
        for (int i = 0; i < 10; i++) { string k = Pick(pool); if (Tall(k) <= high && Wide(k) <= wide) return k; }
        return null;
    }
    // ...and lying along a rack's bay (turned 90: its own z across the rack, at most 'deep')
    string FitAlong(string[] pool, float high, float deep, float along)
    {
        for (int i = 0; i < 10; i++) { string k = Pick(pool); Vector3 sz = Geo(k).bounds.size; if (Tall(k) <= high && sz.z <= deep && sz.x <= along) return k; }
        return null;
    }

    // a rack bay's shelf: one of a few loads, along z (the bay is 2.8 long, 0.95 deep), what fits under the shelf above
    void BayLoad(float xm, float y, float zc, float high)
    {
        double r = random.NextDouble();
        if (r < 0.46) return;      // bare
        if (r < 0.54)
        {
            string k = FitAlong(new[] { "Wrapped Pallet", "IBC Tank", "Bale", "Pallets" }, high, 1.05f, 1.32f);
            if (k == null) return;
            Decoy(k, xm, y, zc - 0.68f, 90f + R(-2f, 2f));
            if (Chance(0.7)) { string k2 = FitAlong(new[] { k, "Wrapped Pallet", "Bale" }, high, 1.05f, 1.32f); if (k2 != null) Decoy(k2, xm, y, zc + 0.68f, 90f + R(-2f, 2f)); }
        }
        else if (r < 0.8)
        {
            foreach (float dz in new[] { -0.9f, 0f, 0.9f })
            {
                if (Chance(0.38)) continue;
                string k = Fit(Small, high, 0.82f);
                if (k == null) continue;
                Decoy(k, xm + R(-0.1f, 0.1f), y, zc + dz + R(-0.06f, 0.06f), Square());
                if (k == "Small Box" && 2f * Tall(k) + 0.02f <= high && Chance(0.4)) Decoy("Small Box", xm + R(-0.06f, 0.06f), y + Tall(k) + 0.01f, zc + dz + R(-0.04f, 0.04f), Square());
            }
        }
        else
        {
            foreach (float dz in new[] { -0.66f, 0.66f })
            {
                if (Chance(0.2)) continue;
                string k = Fit(Middle, high, 0.92f);
                if (k != null) Decoy(k, xm, y, zc + dz, k == "Sacks" || k == "Big Box" ? 90f + R(-3f, 3f) : Square());
            }
        }
    }

    // things set down round (cx, cz), at least 1.25 m apart (or one could stand inside another and never be found)
    void Cluster(float cx, float cz, float y, float rx, float rz, int many, string[] pool = null)
    {
        pool = pool ?? Floor;
        string main = Pick(pool);
        var placed = new List<Vector2>();
        for (int i = 0; i < many; i++)
        {
            string k = Chance(0.6) ? main : Pick(pool);
            for (int tries = 0; tries < 8; tries++)
            {
                var at = new Vector2(cx + R(-rx, rx), cz + R(-rz, rz));
                bool clear = true;
                foreach (Vector2 o in placed) if ((o - at).magnitude < 1.25f) clear = false;
                if (!clear) continue;
                placed.Add(at);
                Decoy(k, at.x, y, at.y, Square());
                break;
            }
        }
    }

    void Things()
    {
        // ---- the pick modules' racks: every shelf of every face (the floor's band on the floor itself)
        for (int m = 0; m < ModX.Length; m++)
            for (int r = 0; r < 3; r++)
                foreach (int side in new[] { -1, 1 })
                {
                    float xm = RowX(m, r) + side * 0.575f;
                    for (int k = 0; k < MBays; k++)
                    {
                        float zc = MZ0 + (k + 0.5f) * MBay;
                        if (!CrawlBay(r, 0, k)) BayLoad(xm, F, zc, ShelfUp - 0.18f);
                        for (int i = 0; i < ShelfY.Length; i++)      // (every other one is level with a walkway)
                            if (i % 2 == 0 || !CrawlBay(r, (i + 1) / 2, k)) BayLoad(xm, ShelfY[i] + 0.012f, zc, ShelfClear(ShelfY[i]));
                    }
                }
        // ...their walkways: a few small things against the outer rails (the aisles kept clear), more at the back's corners
        string[] railSide = { "Bucket", "Paint Tins", "Toolbox", "Small Box", "Jerry Can", "Extinguisher", "Gas Bottle", "Cone" };
        for (int m = 0; m < ModX.Length; m++)
        {
            float x0 = ModX[m], x1 = x0 + ModW;
            for (int t = 0; t <= 3; t++)
            {
                float y = t == 0 ? F : TierY(t);
                foreach (float x in new[] { x0 + 0.32f, x1 - 0.32f })
                    for (int k = 0; k < MBays; k++)
                        if (Chance(0.28)) { string kk = Fit(railSide, 1.2f, 0.5f); if (kk != null) Decoy(kk, x, y, MZ0 + (k + 0.5f) * MBay + R(-0.6f, 0.6f), Square()); }
                foreach (float x in new[] { x0 + 0.55f, x1 - 0.55f })
                    if (Chance(0.5)) { string kk = Fit(Floor, 1.6f, 0.75f); if (kk != null) Decoy(kk, x, y, MBack + 0.42f, Square()); }
                if (t == 0) for (int r = 0; r < 3; r++) if (Chance(0.4)) Decoy(Pick(new[] { "Cone", "Trolley", "Pallet Jack", "Ladder", "Bucket", "Extinguisher", "Bin" }), RowX(m, r) + R(-0.5f, 0.5f), F, MBack + 0.4f, Square());
            }
            // the back walkway's run on to the mezzanine, and the roof: goods in clusters (off the landing and the bridge)
            Cluster(x0 + 6.5f, -13.35f, TierY(2), 5.2f, 0.25f, 4);
            foreach (var (fx, fz) in new[] { (2.6f, -9.4f), (9.9f, -9.4f), (6.3f, -3.6f), (2.6f, 1.9f), (10.3f, 2.4f) })
            {
                bool bridge = m == 1 && fx < 3f && fz < -5f;      // (the east roof's bridge to L2 leaves over aisle a's end: its way kept clear)
                Cluster(x0 + (bridge ? 1.3f : fx), fz, TopY, bridge ? 0.6f : 1.5f, bridge ? 1.4f : 1.1f, random.Next(3, 6));
            }
        }

        // ---- the terraces: a few things on the first step and the balcony, their shelving (below), the floor under them
        Decoy(Fit(Floor, 1.5f, 0.9f) ?? "Drum", 19.3f, TierY(1), 1.0f, Square());
        Decoy(Fit(Floor, 1.5f, 0.9f) ?? "Barrel", 19.3f, TierY(1), -3.5f, Square());
        Decoy(Fit(railSide, 1.2f, 0.5f) ?? "Bucket", 22.2f, TierY(3), 3.5f, Square());
        string[] underLow = { "Drum", "Barrel", "Bin", "Sacks", "Tyres", "Gas Bottle", "Bucket", "Jerry Can", "Crate", "Big Box", "Cable Reel" };
        foreach (float x in new[] { 22.4f, 24.5f })
            for (float z = -12.6f; z < 3.4f; z += 1.4f)
            {
                if (Mathf.Abs(z + 8f) < 0.8f || Mathf.Abs(z + 2f) < 0.7f || Chance(0.3)) continue;
                string k = x < 23f && Chance(0.3) ? Pick(new[] { "Roll Cage", "IBC Tank", "Ladder", "Wrapped Pallet" }) : Pick(underLow);
                Decoy(k, x + R(-0.12f, 0.12f), F, z, Square());
            }
        foreach (float z in new[] { -12f, -9f, -5f, 0f, 2.5f }) if (Chance(0.6)) Decoy(Fit(underLow, 1.3f, 0.9f) ?? "Bucket", 20.1f, F, z + R(-0.3f, 0.3f), Square());

        // ---- the shelving units (cages, archive, office): three things a shelf, some shelves bare
        foreach (var s in shelves)
        {
            Quaternion q = Quaternion.Euler(0f, s.yaw, 0f);
            for (int i = 0; i < 4; i++)
            {
                if (Chance(0.15)) continue;
                float y = s.y + 0.12f + i * 0.6f + 0.025f;
                int many = Mathf.Max(1, Mathf.FloorToInt(s.len / 0.75f));
                for (int j = 0; j < many; j++)
                {
                    if (Chance(0.25)) continue;
                    float along = -s.len / 2f + (j + 0.5f) * s.len / many;
                    Vector3 p = new Vector3(s.x, 0f, s.z) + q * new Vector3(along, 0f, 0f);
                    string k = Pick(i < 3 ? new[] { "Small Box", "Small Box", "Toolbox", "Bucket", "Small Box" } : new[] { "Small Box", "Present", "Paint Tins", "Jerry Can", "Toolbox" });
                    Decoy(k, p.x, y, p.z, s.yaw + random.Next(2) * 180f + R(-4f, 4f));
                }
            }
        }

        // ---- the floor: by the racks' ends, along the walls, the docks' bays, the packing, under the decks
        // the docks' bays: pallets of goods, boxes in stacks
        foreach (float dx in new[] { -20f, -12f })
            for (float z = 13.3f; z < 23.5f; z += 1.6f)
            {
                double r = random.NextDouble();
                if (r < 0.4) Decoy("Wrapped Pallet", dx + R(-0.2f, 0.2f), F, z, R(-3f, 3f));
                else if (r < 0.6) { Decoy("Pallets", dx, F, z, R(-3f, 3f)); }
                else if (r < 0.8) { Decoy("Big Box", dx - 0.45f, F, z, Square()); Decoy("Big Box", dx + 0.5f, F, z, Square()); if (Chance(0.5)) Decoy("Big Box", dx, F + 0.7f, z, Square()); }
                else { Decoy("Crate", dx - 0.55f, F, z, Square()); Decoy("Small Box", dx + 0.6f, F, z, Square()); }
            }
        // the packing benches and the conveyor
        foreach (float x in new[] { 7.5f, 12f }) { Decoy("Small Box", x + 0.2f, F + 0.9f, 13.5f, Square()); Decoy(Chance(0.5) ? "Present" : "Small Box", x + 0.85f, F + 0.9f, 13.3f, Square()); Decoy("Toolbox", x - 1f, F + 0.9f, 13.6f, Square()); }
        for (float x = 3.6f; x < 16.5f; x += R(1.0f, 1.8f)) Decoy(Chance(0.2) ? "Present" : "Small Box", x, F + 0.9f, 15.8f + R(-0.05f, 0.05f), Square());
        // along the front wall (not before the docks, the doorway or the booth)
        for (float x = -9.6f; x < 16f; x += R(1.2f, 2.4f))
        {
            if (x > -5.5f && x < 5.5f || Mathf.Abs(Mathf.Abs(x) - 6.1f) < 0.9f) continue;      // (the doorway; the extinguishers beside it)
            Decoy(Pick(new[] { "Bin", "Drum", "Barrel", "Gas Bottle", "Extinguisher", "Cone", "Pallets", "Tyres", "Cable Reel", "Sacks", "Pallet Jack" }), x, F, HD - 1.1f, Square());
        }
        // the open floor's clusters before the pick modules
        foreach (var (cx, cz) in new[] { (-9.5f, 11.0f), (-0.5f, 10.3f), (15.9f, 11.6f), (5f, 11.4f) })
            Cluster(cx, cz, F, 1.4f, cx < -9f ? 0.6f : 0.9f, random.Next(3, 7));
        // the equipment bay: its staging lanes, bales by the baler, barriers round the scissor lift, a fan by the chargers
        foreach (float x in new[] { -1.1f, 1.5f, 4.1f })
            foreach (float z in new[] { -10.6f, -8.85f })
            {
                if (Chance(0.15)) continue;
                string k = Pick(new[] { "IBC Tank", "Wrapped Pallet", "Roll Cage", "Pallets", "Bale", "IBC Tank", "Wrapped Pallet" });
                Decoy(k, x + R(-0.08f, 0.08f), F, z, k == "Roll Cage" ? Square() : R(-3f, 3f));
            }
        Decoy("Bale", 0.9f, F, -5.7f, 90f + R(-3f, 3f)); Decoy("Bale", 0.9f, F, -4.6f, 90f + R(-3f, 3f)); Decoy("Bale", 0.9f, F + 0.8f, -5.15f, 90f + R(-4f, 4f));
        Decoy("Bale", 2.2f, F, -5.4f, R(-4f, 4f));
        foreach (var (x, z, yaw) in new[] { (-0.95f, 1.1f, 90f), (3.0f, 1.1f, 90f), (1f, -0.25f, 0f), (1f, 2.45f, 0f) }) Decoy("Safety Barrier", x, F, z, yaw + R(-4f, 4f));
        Decoy("Floor Fan", 4.6f, F, 6.1f, 200f); Decoy("Floor Fan", -2.2f, F, -1.5f, 80f);
        Decoy("Water Cooler", -16.75f, F, 11.2f, 90f); Decoy("Water Cooler", 25.0f, F, 11.4f, -90f); Decoy("Water Cooler", 3f, L1, -15.2f, 180f);
        // on the scissor lift's platform, on the chargers' shelf between the chargers, along the bay's edges, by the baler
        foreach (var (x, z) in new[] { (0.3f, 0.9f), (1.4f, 1.3f), (1.9f, 0.8f) }) Decoy(Pick(new[] { "Toolbox", "Paint Tins", "Bucket", "Jerry Can", "Small Box" }), x, F + 3.32f, z, Square());
        foreach (float x in new[] { -0.25f, 2.2f, 4.3f }) Decoy(Pick(new[] { "Toolbox", "Jerry Can", "Bucket", "Small Box" }), x, F + 1.06f, 8.95f, Square());
        foreach (float z in new[] { -6.2f, -1.6f, -0.4f, 2.6f, 3.6f }) Decoy(Pick(new[] { "Drum", "Barrel", "Gas Bottle", "Bin", "Jerry Can", "Cone", "Bucket" }), 4.6f, F, z + R(-0.1f, 0.1f), Square());
        foreach (float z in new[] { -2.7f, -0.4f, 0.6f }) Decoy(Pick(new[] { "Bin", "Cone", "Gas Bottle", "Drum", "Sacks", "Tyres" }), -2.2f, F, z + R(-0.1f, 0.1f), Square());
        foreach (float x in new[] { -1.3f, -0.4f, 0.5f }) Decoy("Big Box", x, F, -3.5f + R(-0.1f, 0.1f), Square());
        Decoy("Small Box", -0.4f, F + 0.7f, -3.5f, Square()); Decoy("Roll Cage", 2.8f, F, -6.6f, 90f); Decoy("Roll Cage", 3.7f, F, -6.6f, 90f);
        // more by the docks' outer edge, and two cages before the terraces' stair
        foreach (float z in new[] { 13.6f, 15.0f, 16.4f, 17.8f }) Decoy(Pick(new[] { "Roll Cage", "IBC Tank", "Wrapped Pallet", "Bale", "Pallets" }), -16.4f + R(-0.1f, 0.1f), F, z, R(-3f, 3f));
        Decoy("Roll Cage", 19.4f, F, 13.0f, 90f); Decoy("Roll Cage", 19.4f, F, 14.0f, 90f);
        // under the back mezzanine: bulk storage in rows (not in the cage, before the panels or under the stair)
        for (float x = -24.5f; x < 19f; x += 1.3f)
            foreach (float z in new[] { -23.6f, -22.2f, -16.2f })
            {
                if (x > 6.5f && x < 17.5f && z < -19f) continue;
                if (x > -12.6f && x < 0.5f && z < -23f) continue;
                if (x < -16.5f && z > -17f) continue;
                if (Chance(0.2)) continue;
                string k = Pick(new[] { "Drum", "Barrel", "Crate", "Pallets", "Wrapped Pallet", "Sacks", "Tyres", "Cable Reel", "Big Box", "Drum" });
                Decoy(k, x + R(-0.15f, 0.15f), F, z, k == "Wrapped Pallet" || k == "Pallets" ? R(-2f, 2f) : Square());
                if ((k == "Crate" || k == "Big Box") && Chance(0.45)) Decoy(k, x, F + (k == "Crate" ? 0.8f : 0.7f), z, Square());
            }
        // the side block's rooms: chairs round the table, a bin; the cage's floor; the lockers' bench
        foreach (var (x, z, yaw) in new[] { (-22.6f, 5.6f, 0f), (-20.4f, 5.6f, 0f), (-22.6f, 7.1f, 180f), (-20.4f, 7.1f, 180f) }) Decoy("Office Chair", x, F, z, yaw + R(-15f, 15f));
        Decoy("Bin", -18.2f, F, 3.6f, 90f); Decoy("Bucket", -24.6f, F, 4.2f, 0f);
        for (int i = 0; i < 6; i++) Decoy(Pick(new[] { "Toolbox", "Gas Bottle", "Jerry Can", "Ladder", "Cable Reel", "Bucket", "Paint Tins" }), R(-23.5f, -18.6f), F, R(-12.4f, -6.2f), Square());
        Decoy("Bin", -18.3f, F, -4.4f, 0f);

        // ---- L1: the back mezzanine's goods (presents to send, sacks, packing), the side block's office and archive
        for (float x = -24.5f; x < 25f; x += 1.15f)
            foreach (float z in new[] { -24.0f, -22.6f, -20.6f })
            {
                if (Chance(0.22)) continue;
                if (x > -0.5f && x < 2.5f) continue;       // the way to the stair up
                string k = Pick(new[] { "Present", "Present", "Big Box", "Small Box", "Sacks", "Crate", "Present", "Wrapped Pallet", "Filing Cabinet", "Bin" });
                Decoy(k, x + R(-0.1f, 0.1f), L1, z, k == "Sacks" || k == "Wrapped Pallet" ? 90f + R(-3f, 3f) : Square());
                if ((k == "Present" || k == "Small Box") && Chance(0.5)) Decoy(Chance(0.6) ? "Present" : "Small Box", x + R(-0.08f, 0.08f), L1 + (k == "Present" ? 0.5f : 0.4f), z, Square());
            }
        foreach (float x in new[] { -12f, -6f, 6.5f, 12.5f })
        {
            Both(M.In, x, L1, -15.6f, 2.4f, 0.9f, 1f, C(0.7f, 0.58f, 0.4f));
            Decoy("Small Box", x - 0.6f, L1 + 0.9f, -15.6f, Square()); if (Chance(0.6)) Decoy("Present", x + 0.5f, L1 + 0.9f, -15.5f, Square());
            if (Chance(0.7)) Decoy("Office Chair", x + R(-0.6f, 0.6f), L1, -14.7f, 180f + R(-20f, 20f));
        }
        // the office: chairs at the desks, cabinets along the wall, a bin, presents under its tree
        foreach (float z in new[] { 3.2f, 5.6f, 8f }) Decoy("Office Chair", -21.25f, L1, z + 0.1f, -90f + R(-25f, 25f));
        for (float z = 2.2f; z < 9.5f; z += 0.55f) if (z < 4.2f || z > 6.8f) Decoy("Filing Cabinet", -25.45f, L1, z, 90f);
        Decoy("Bin", -20f, L1, 9.3f, 0f); Decoy("Office Chair", -24f, L1, 3.6f, 30f);
        var otree = Cell(M.Room, new Vector3(-20.3f, L1 + 1f, 8.9f));
        otree.Tag = LWhite;
        Kit.AddPine(otree, new Vector3(-20.3f, L1 + 0.25f, 8.9f), 1.8f, 31);
        Frustum(otree, new Vector3(-20.3f, L1, 8.9f), 0.22f, 0.2f, 0.3f, C(0.55f, 0.15f, 0.12f), 10);
        Decoy("Present", -20.9f, L1, 8.3f, 20f); Decoy("Present", -19.9f, L1, 8.2f, -10f);
        // the archive's floor
        for (float z = -13f; z < 0f; z += R(1.2f, 2.2f)) Decoy(Pick(new[] { "Filing Cabinet", "Big Box", "Small Box", "Office Chair", "Bin", "Present" }), R(-20.8f, -18.2f), L1, z, Square());

        // ---- L2: the back tier (archive, old furniture, decorations in store) and the side block's top
        for (float x = -16f; x < 22f; x += R(1.1f, 2f))
        {
            if (x > -15f && x < -12.5f) continue;      // the stair's head
            if (x > AisleX(1, 0) - 1.6f && x < AisleX(1, 0) + 1.6f) continue;      // the east module's bridge
            string k = Pick(new[] { "Filing Cabinet", "Office Chair", "Present", "Sacks", "Big Box", "Ladder", "Bin", "Bucket", "Small Box", "Crate", "Tyres" });
            Decoy(k, x, L2, R(-21.2f, -19.4f), Square());
        }
        for (float z = -16f; z < 9f; z += R(1.1f, 1.9f))
        {
            if (z > -15f && z < 1f && Chance(0.5)) continue;
            if (z < 0.8f || z > 6.4f) Decoy(Pick(new[] { "Present", "Present", "Sacks", "Big Box", "Crate", "Ladder", "Paint Tins", "Small Box", "Cable Reel" }), R(-25.2f, -22.3f), L2, z, Square());
            if (Chance(0.4)) Decoy(Pick(new[] { "Present", "Small Box", "Big Box", "Bucket" }), R(-19.2f, -17.8f), L2, z + 0.4f, Square());
        }
        // the spare Christmas tree lying in store
        var spare = Cell(M.In, new Vector3(-24f, L2 + 0.5f, 5f));
        for (int i = 0; i < 7; i++) Tube(spare, new Vector3(-24f, L2 + 0.55f, 1.5f + i * 0.6f), new Vector3(-24f, L2 + 0.55f, 2.1f + i * 0.6f), 0.55f - i * 0.07f, C(0.1f, 0.32f, 0.16f), 10);

        // ---- L3: a few things on the catwalks and the platform
        foreach (var (x, z) in new[] { (-1.4f, -1.6f), (0.2f, -1.6f), (2.3f, -1.4f), (-1.4f, 3.4f), (2.4f, 3.3f), (1f, 3.4f) }) Decoy(Pick(new[] { "Toolbox", "Bucket", "Cable Reel", "Paint Tins", "Jerry Can", "Extinguisher", "Small Box" }), x, L3, z, Square());
        for (float z = -3f; z < 13.5f; z += R(2.2f, 3.6f)) if (z < -0.5f || z > 2.5f) Decoy(Pick(new[] { "Toolbox", "Bucket", "Paint Tins", "Jerry Can", "Extinguisher", "Small Box" }), 25.25f, L3, z, Square());
        foreach (float x in new[] { -16f, -9f, 9f, 17f }) Decoy(Pick(new[] { "Toolbox", "Bucket", "Extinguisher" }), x, L3, 0.3f, Square());

        // ---- presents round the big tree, extinguishers by the doors and the stairs, cones at the ramp's foot
        for (int i = 0; i < 7; i++) { float a = i * 0.9f + 0.3f; Decoy("Present", -7.5f + Mathf.Cos(a) * R(1.3f, 1.9f), F, 20f + Mathf.Sin(a) * R(1.3f, 1.9f), R(0f, 90f)); }
        foreach (var (x, z) in new[] { (-6.1f, HD - 0.8f), (6.1f, HD - 0.8f), (-16.6f, 12.6f), (21.1f, 12.4f), (-2.6f, -HD + 0.9f), (HW - 0.9f, 10.2f) }) Decoy("Extinguisher", x, F, z, Square());
        foreach (float x in new[] { 21f, 22.4f, 23.8f, 25.2f }) Decoy("Cone", x, F, 14.9f, Square());
    }

    // ---------------------------------------------------------------- putting it together

    void Finish()
    {
        // the colliders first: the light's bake casts its shadows against them
        Piece sp = b.MeshPiece("Warehouse Solid", Welded(solid), matIn, true); sp.Go.GetComponent<MeshRenderer>().enabled = false;
        Piece cp = b.MeshPiece("Hunt Clear Rails", Welded(clear), matIn, true); cp.Go.GetComponent<MeshRenderer>().enabled = false;
        var clearCollider = cp.Go.GetComponent<Collider>();
        if (clearCollider != null) clearCollider.enabled = false;      // (see-through: casts no shadow)
        var watch = System.Diagnostics.Stopwatch.StartNew();
        BakeLight(out Texture3D lightA, out Texture3D lightB, out Texture3D lightC, out Vector3 vMin, out Vector3 vSize);
        if (clearCollider != null) clearCollider.enabled = true;
        Transform rootT = b.Root.transform;
        matIn.SetTexture("_LightA", lightA); matIn.SetTexture("_LightB", lightB);
        matIn.SetTexture("_LightC", lightC); matIn.SetFloat("_Floor0", Floor0);      // (the contact shade, and the faint light it never takes: 2026-12-21)
        matIn.SetVector("_VolOrigin", rootT.position); matIn.SetVector("_VolAxisX", rootT.right); matIn.SetVector("_VolAxisZ", rootT.forward);
        matIn.SetVector("_VolMin", vMin); matIn.SetVector("_VolSize", vSize);
        matIn.SetFloat("_LightMax", LightMax); matIn.SetFloat("_SkyMax", SkyMax); matIn.SetFloat("_SkyLevel", 0.6f);
        UnityEditor.EditorUtility.SetDirty(matIn);
        double bakeSeconds = watch.Elapsed.TotalSeconds;

        // the cells' meshes (indoors: no shadows; the shell casts them), the shell
        int pieces = 0, verts = 0;
        foreach (var kv in cells)
        {
            if (kv.Value.VertexCount == 0) continue;
            M m = (M)(kv.Key / 64);
            Material mat = m == M.Glow ? matGlow : matIn;
            Mesh cellMesh = Welded(kv.Value);
            verts += cellMesh.vertexCount;
            Piece p = b.MeshPiece("Warehouse " + m + " " + (kv.Key % 64), cellMesh, mat, false);
            var mr = p.Go.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            // (culled beyond about 580 m whatever is in the cell: one size for every cell, so no cell of things goes before
            // another, or before a disguise, which has no LOD; from inside nothing is over 80 m away)
            var lods = p.Go.AddComponent<LODGroup>();
            lods.SetLODs(new[] { new LOD(0.03f, new Renderer[] { mr }) });
            lods.RecalculateBounds();
            lods.size = 20f;
            pieces++;
        }
        b.MeshPiece("Warehouse Plinth", Welded(plinth), b.ShaderMaterial("BWM/Snowy", "Warehouse Plinth", m => Kit.SetStone(m, 1f, true)), false);
        Mesh shellMesh = Welded(shell);
        verts += shellMesh.vertexCount;
        b.MeshPiece("Warehouse Shell", shellMesh, matShell, false);

        // the kinds' models (one each, switched off), drawn as the merged things are
        var kindRoot = new GameObject("Hunt Kinds");
        kindRoot.transform.SetParent(b.Root.transform, false);
        foreach (string kind in Kinds)
        {
            var mb = new MeshBuilder();
            Place(mb, Geo(kind), Vector3.zero, 0f);
            Mesh kindMesh = Welded(mb);
            Mesh mesh = b.SaveMesh("Hunt Kind " + kind, kindMesh);
            var proto = new GameObject(kind);
            proto.transform.SetParent(kindRoot.transform, false);
            proto.AddComponent<MeshFilter>().sharedMesh = mesh;
            var pr = proto.AddComponent<MeshRenderer>();
            pr.sharedMaterial = matIn; pr.shadowCastingMode = ShadowCastingMode.Off;
        }
        kindRoot.SetActive(false);

        // meshes that are only drawn are not kept readable (a readable mesh is also kept in main memory), as the island's
        var read = new HashSet<Mesh>();
        foreach (MeshCollider mc in b.Root.GetComponentsInChildren<MeshCollider>(true)) if (mc.sharedMesh != null) read.Add(mc.sharedMesh);
        foreach (ParticleSystem ps in b.Root.GetComponentsInChildren<ParticleSystem>(true))
        {
            if (ps.shape.mesh != null) read.Add(ps.shape.mesh);
            var psr = ps.GetComponent<ParticleSystemRenderer>();
            if (psr != null && psr.mesh != null) read.Add(psr.mesh);
        }
        int drawnOnly = 0;
        var seen = new HashSet<Mesh>();
        foreach (MeshFilter mf in b.Root.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh m = mf.sharedMesh;
            if (m == null || !seen.Add(m) || read.Contains(m)) continue;
            if (!UnityEditor.AssetDatabase.Contains(m) || !UnityEditor.AssetDatabase.GetAssetPath(m).StartsWith("Assets/Puzzles/PropHunt/")) continue;
            var so = new UnityEditor.SerializedObject(m);
            var readable = so.FindProperty("m_IsReadable");
            if (readable == null) continue;
            readable.boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            UnityEditor.EditorUtility.SetDirty(m);
            drawnOnly++;
        }

        // the indoor box (the whole shell, to the ridge) and the link Winter Walk's round rides on
        Piece indoors = b.Empty("Indoors Warehouse", 0f, 0f, F + (E + Ridge) / 2f, false);
        indoors.Transform.localScale = new Vector3(2f * HW - 0.3f, E + Ridge, 2f * HD - 0.3f);
        b.AddCustomScript(b.Empty("Prop Hunt Control", 0f, 0f, F, false), "PropHuntControl");

        int unreachable = Unreachable(out string unreachableNames);
        Debug.Log("[BWM] Prop Hunt: " + unreachable + " of " + decoys + " things no ray reaches" + (unreachable > 0 ? ": " + unreachableNames : ""));
        var kinds = new List<string>();
        foreach (var kv in count) kinds.Add(kv.Key + " " + kv.Value);
        Debug.Log("[BWM] Prop Hunt: " + decoys + " things in " + count.Count + " kinds (" + string.Join(", ", kinds) + "); " + pieces + " cell meshes, " + verts + " vertices (" + drawnOnly + " meshes only drawn); " + lightNo + " room lights (" + lamps.Count + " lit), their light baked in " + bakeSeconds.ToString("0.0") + " s: " + bakeNote);
    }

    // ---------------------------------------------------------------- the light, baked into a volume
    // A grid of points every Vox metres over the inside. Each lamp lights every point it can see (a ray to it against the
    // warehouse's colliders: decks, racks' uprights and shelves, walls, things), as a real light falls off (power over the
    // distance squared, eased to nothing at its range), its fitting aiming it (a high-bay down in a cone, a tube mostly
    // down). A soft fill follows (the direct light blurred over some metres, a sixth of it: what the floor and walls would
    // bounce; and a faint light everywhere),
    // then how much daylight reaches each point from the roof lights, the walls' light bands and the doorway (every other
    // point, shared). Points inside something solid (rays from them meet a face from behind) take their neighbours' light.
    // Stored: A rgb the light (square-rooted, over LightMax), A a the daylight (square-rooted, over SkyMax); B rgb the way
    // most of it comes from (root space), B a how much of it comes from that way. BWM/Warehouse reads them.
    // Since 2026-12-21: A is in half floats (in 8 bits the square root of the faint light everywhere was code 20 of 255, and
    // the next code 9 % brighter: steps in the dark corners, which the game's auto-exposure lifts), and a third volume, C,
    // holds how open each point is: 14 rays of 2 m all round it (the six axes and the eight diagonals), 1 where five or fewer
    // meet something (a point by one flat surface: a floor, a wall), 0 where all do. The shader darkens the soft, bounced
    // share of the light by it (contact shade: under racks and pallets, in corners), with a live strength.
    const float Vox = 0.5f, LightMax = 4f, SkyMax = 4f, FillShare = 0.16f, Floor0 = 0.025f;
    string bakeNote = "";

    void BakeLight(out Texture3D texA, out Texture3D texB, out Texture3D texC, out Vector3 vMin, out Vector3 vSize)
    {
        vMin = new Vector3(-HW, F - 0.5f, -HD);
        int nx = Mathf.CeilToInt(2f * HW / Vox), ny = Mathf.CeilToInt((E + Ridge + 0.6f) / Vox), nz = Mathf.CeilToInt(2f * HD / Vox);
        vSize = new Vector3(nx * Vox, ny * Vox, nz * Vox);
        int n = nx * ny * nz;
        Transform root = b.Root.transform;
        Physics.SyncTransforms();
        var local = new Vector3[n]; var world = new Vector3[n];
        for (int k = 0; k < nz; k++) for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++)
        {
            int id = i + nx * (j + ny * k);
            local[id] = vMin + new Vector3((i + 0.5f) * Vox, (j + 0.5f) * Vox, (k + 0.5f) * Vox);
            world[id] = root.TransformPoint(local[id]);
        }
        long rays = 0;
        // rays in batches, on worker threads; 'hit' says whether each met something (and how far, and from which side)
        void Cast(List<Vector3> from, List<Vector3> dir, List<float> len, bool backfaces, bool[] hit, float[] dist, bool[] behind)
        {
            int m = from.Count; rays += m;
            if (m == 0) return;
            const int Chunk = 262144;
            var qp = new QueryParameters(~0, false, QueryTriggerInteraction.Ignore, backfaces);
            var cmds = new Unity.Collections.NativeArray<RaycastCommand>(Mathf.Min(m, Chunk), Unity.Collections.Allocator.TempJob);
            var res = new Unity.Collections.NativeArray<RaycastHit>(Mathf.Min(m, Chunk), Unity.Collections.Allocator.TempJob);
            for (int s0 = 0; s0 < m; s0 += Chunk)
            {
                int cnt = Mathf.Min(Chunk, m - s0);
                for (int r = 0; r < cmds.Length; r++)
                    cmds[r] = r < cnt ? new RaycastCommand(from[s0 + r], dir[s0 + r], qp, len[s0 + r]) : new RaycastCommand(Vector3.zero, Vector3.up, qp, 0f);
                RaycastCommand.ScheduleBatch(cmds, res, 64, 1).Complete();
                for (int r = 0; r < cnt; r++)
                {
                    RaycastHit h = res[r];
                    bool any = h.collider != null;
                    hit[s0 + r] = any;
                    if (dist != null) dist[s0 + r] = any ? h.distance : len[s0 + r];
                    if (behind != null) behind[s0 + r] = any && Vector3.Dot(h.normal, dir[s0 + r]) > 0f;
                }
            }
            cmds.Dispose(); res.Dispose();
        }

        // 1. which points are inside something
        var valid = new bool[n];
        {
            var dirs = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            var from = new List<Vector3>(n * 6); var dir = new List<Vector3>(n * 6); var len = new List<float>(n * 6);
            for (int id = 0; id < n; id++) foreach (Vector3 d in dirs) { from.Add(world[id]); dir.Add(root.TransformDirection(d)); len.Add(Vox * 0.9f); }
            // (a face met from behind: a ray that takes back faces stops sooner than one that does not)
            var hitT = new bool[from.Count]; var distT = new float[from.Count]; var hitF = new bool[from.Count]; var distF = new float[from.Count];
            Cast(from, dir, len, true, hitT, distT, null);
            Cast(from, dir, len, false, hitF, distF, null);
            for (int id = 0; id < n; id++)
            {
                int inside = 0;
                for (int d = 0; d < 6; d++) { int r = id * 6 + d; if (hitT[r] && (!hitF[r] || distF[r] > distT[r] + 0.002f)) inside++; }
                valid[id] = inside == 0;
            }
        }

        // 2. the lamps
        var light = new Vector3[n]; var way = new Vector3[n]; var amount = new float[n];
        foreach (BakeLamp lp in lamps)
        {
            Vector3 lw = root.TransformPoint(lp.at);
            var ids = new List<int>(); var from = new List<Vector3>(); var dir = new List<Vector3>(); var len = new List<float>(); var power = new List<float>();
            for (int id = 0; id < n; id++)
            {
                if (!valid[id]) continue;
                Vector3 d = local[id] - lp.at;
                float d2 = d.sqrMagnitude;
                if (d2 > lp.range * lp.range) continue;
                float dl = Mathf.Sqrt(d2);
                Vector3 l = dl > 1e-4f ? d / dl : Vector3.down;      // from the lamp to the point
                // (a high-bay's reflector throws its light down in a cone: little reaches far across the floor or the walls)
                float down = Mathf.Max(0f, -l.y);
                float aim = lp.kind == 1 ? 0.03f + 0.97f * down * down * Mathf.Sqrt(down) : lp.kind == 2 ? 0.15f + 0.85f * down : 1f;
                float fade = Mathf.Clamp01(1f - (d2 * d2) / (lp.range * lp.range * lp.range * lp.range));
                float e = lp.power * aim / Mathf.Max(d2, 0.36f) * fade * fade;
                if (e < 0.004f) continue;
                ids.Add(id); power.Add(e);
                Vector3 toLamp = (lw - world[id]);
                float tl = toLamp.magnitude;
                from.Add(world[id]); dir.Add(toLamp / Mathf.Max(tl, 1e-4f)); len.Add(Mathf.Max(0f, tl - 0.35f));
            }
            var hit = new bool[ids.Count];
            Cast(from, dir, len, false, hit, null, null);
            for (int r = 0; r < ids.Count; r++)
            {
                if (hit[r]) continue;
                int id = ids[r]; float e = power[r];
                light[id] += new Vector3(lp.colour.r, lp.colour.g, lp.colour.b) * e;
                way[id] += (lp.at - local[id]).normalized * e;
                amount[id] += e;
            }
        }

        // 3. the fill: the direct light blurred (only over points that are not inside things), a third of it
        var fill = new Vector3[n]; var wsum = new float[n];
        for (int id = 0; id < n; id++) if (valid[id]) { fill[id] = light[id]; wsum[id] = 1f; }
        int[] size = { nx, ny, nz };
        for (int pass = 0; pass < 3; pass++)
            for (int axis = 0; axis < 3; axis++)
            {
                const int rad = 5;
                var f2 = new Vector3[n]; var w2 = new float[n];
                int stride = axis == 0 ? 1 : axis == 1 ? nx : nx * ny, len = size[axis];
                for (int id = 0; id < n; id++)
                {
                    int c = axis == 0 ? id % nx : axis == 1 ? (id / nx) % ny : id / (nx * ny);
                    Vector3 acc = Vector3.zero; float wa = 0f;
                    for (int o = -rad; o <= rad; o++)
                    {
                        int cc = c + o;
                        if (cc < 0 || cc >= len) continue;
                        int j2 = id + o * stride;
                        acc += fill[j2]; wa += wsum[j2];
                    }
                    f2[id] = acc; w2[id] = wa;
                }
                // (normalised: the sums stand for averages weighted by the valid points within reach)
                for (int id = 0; id < n; id++) { float k = 1f / (2 * rad + 1); fill[id] = f2[id] * k; wsum[id] = w2[id] * k; }
            }
        // (and a faint light everywhere, so even the darkest corner shows shapes: a hider there is hard to see, not invisible)
        for (int id = 0; id < n; id++) fill[id] = (wsum[id] > 1e-4f ? fill[id] / wsum[id] * FillShare : Vector3.zero) + new Vector3(Floor0, Floor0, Floor0 * 1.08f);

        // 3b. how open each point is (the contact shade's volume): rays of 2 m all round it
        var open = new float[n];
        {
            const float Reach = 2f;
            var dirs = new List<Vector3> { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) dirs.Add(new Vector3(sx, sy, sz).normalized);
            var worldDirs = new List<Vector3>();
            foreach (Vector3 d in dirs) worldDirs.Add(root.TransformDirection(d));
            var ids = new List<int>(); var from = new List<Vector3>(); var dir = new List<Vector3>(); var len = new List<float>();
            for (int id = 0; id < n; id++)
            {
                if (!valid[id]) continue;
                ids.Add(id);
                foreach (Vector3 d in worldDirs) { from.Add(world[id]); dir.Add(d); len.Add(Reach); }
            }
            var hit = new bool[from.Count];
            Cast(from, dir, len, false, hit, null, null);
            var raw = new float[n];
            for (int r = 0; r < ids.Count; r++)
            {
                int hits = 0;
                for (int d = 0; d < worldDirs.Count; d++) if (hit[r * worldDirs.Count + d]) hits++;
                raw[ids[r]] = Mathf.Clamp01((worldDirs.Count - hits) / 9f);      // (five of the fourteen meet a flat floor or wall beside the point: that is open)
            }
            // (softened over the six neighbours: a ray meets something or it does not, and the points are half a metre apart)
            for (int id = 0; id < n; id++)
            {
                if (!valid[id]) continue;
                int i = id % nx, j = (id / nx) % ny, k = id / (nx * ny);
                float acc = raw[id] * 2f, wt = 2f;
                foreach (var (di, dj, dk) in new[] { (1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1) })
                {
                    int ii = i + di, jj = j + dj, kk = k + dk;
                    if (ii < 0 || jj < 0 || kk < 0 || ii >= nx || jj >= ny || kk >= nz) continue;
                    int o = ii + nx * (jj + ny * kk);
                    if (!valid[o]) continue;
                    acc += raw[o]; wt += 1f;
                }
                open[id] = acc / wt;
            }
        }

        // 4. daylight, every other point: from points on the roof lights, the light bands and the doorway
        var sky = new float[n];
        {
            float top = F + E;
            var src = new List<(Vector3 at, Vector3 normal, float weight)>();
            foreach (int sx in new[] { -1, 1 })
                foreach (float z in new[] { -18.75f, -6.25f, 6.25f, 18.75f })
                    for (float x = 5.8f; x < 21f; x += 3.6f)
                        src.Add((new Vector3(sx * x, top + Ridge * (1f - x / HW) - 0.12f, z), Vector3.down, 3.0f * 3.6f * 1.3f));
            foreach (int sx in new[] { -1, 1 })
                for (float z = -HD + 3.125f; z < HD; z += 6.25f)
                    src.Add((new Vector3(sx * (HW - 0.3f), F + 16.9f, z), new Vector3(-sx, 0f, 0f), 0.6f * 6.25f * 2.6f));
            for (int a = 0; a < 3; a++) for (int c = 0; c < 3; c++)
                src.Add((new Vector3(-DoorHalf + (a + 0.5f) * 2f * DoorHalf / 3f, F + (c + 0.5f) * DoorTop / 3f, HD - 0.1f), Vector3.back, 0.5f * (2f * DoorHalf * DoorTop) / 9f));
            var ids = new List<int>(); var wts = new List<float>(); var from = new List<Vector3>(); var dir = new List<Vector3>(); var len = new List<float>();
            for (int k = 0; k < nz; k += 2) for (int j = 0; j < ny; j += 2) for (int i = 0; i < nx; i += 2)
            {
                int id = i + nx * (j + ny * k);
                if (!valid[id]) continue;
                foreach (var sr in src)
                {
                    Vector3 d = local[id] - sr.at; float d2 = Mathf.Max(d.sqrMagnitude, 1f), dl = Mathf.Sqrt(d2);
                    float cos = Vector3.Dot(sr.normal, d / dl);
                    if (cos <= 0f) continue;
                    float e = sr.weight * cos / d2;
                    if (e < 0.002f) continue;
                    Vector3 sw = root.TransformPoint(sr.at), to = sw - world[id];
                    float tl = to.magnitude;
                    ids.Add(id); wts.Add(e); from.Add(world[id]); dir.Add(to / tl); len.Add(Mathf.Max(0f, tl - 0.3f));
                }
            }
            var hit = new bool[ids.Count];
            Cast(from, dir, len, false, hit, null, null);
            var coarse = new float[n];
            for (int r = 0; r < ids.Count; r++) if (!hit[r]) coarse[ids[r]] += wts[r];
            // spread to the points between (each takes its nearest computed neighbours' mean)
            for (int k = 0; k < nz; k++) for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++)
            {
                int id = i + nx * (j + ny * k);
                float acc = 0f; int cnt = 0;
                for (int dk = 0; dk <= (k % 2); dk++) for (int dj = 0; dj <= (j % 2); dj++) for (int di = 0; di <= (i % 2); di++)
                {
                    int ii = i - (i % 2) + 2 * di, jj = j - (j % 2) + 2 * dj, kk = k - (k % 2) + 2 * dk;
                    if (ii >= nx || jj >= ny || kk >= nz) continue;
                    int c2 = ii + nx * (jj + ny * kk);
                    if (!valid[c2]) continue;
                    acc += coarse[c2]; cnt++;
                }
                sky[id] = cnt > 0 ? acc / cnt : 0f;
            }
        }

        // 5. points inside things take the mean of their neighbours that are not, outwards until all are filled
        var known = (bool[])valid.Clone();
        for (int round = 0; round < 40; round++)
        {
            var add = new List<int>();
            for (int id = 0; id < n; id++)
            {
                if (known[id]) continue;
                int i = id % nx, j = (id / nx) % ny, k = id / (nx * ny);
                Vector3 L = Vector3.zero, Wv = Vector3.zero, Fl = Vector3.zero; float A = 0f, S2 = 0f, O2 = 0f; int c = 0;
                foreach (var (di, dj, dk) in new[] { (1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1) })
                {
                    int ii = i + di, jj = j + dj, kk = k + dk;
                    if (ii < 0 || jj < 0 || kk < 0 || ii >= nx || jj >= ny || kk >= nz) continue;
                    int o = ii + nx * (jj + ny * kk);
                    if (!known[o]) continue;
                    L += light[o]; Wv += way[o]; Fl += fill[o]; A += amount[o]; S2 += sky[o]; O2 += open[o]; c++;
                }
                if (c == 0) continue;
                light[id] = L / c; way[id] = Wv / c; fill[id] = Fl / c; amount[id] = A / c; sky[id] = S2 / c; open[id] = O2 / c;
                add.Add(id);
            }
            if (add.Count == 0) break;
            foreach (int id in add) known[id] = true;
        }

        // 6. into the three textures
        var a16 = new ushort[n * 4]; var b8 = new Color32[n]; var c8 = new byte[n];
        double openSum = 0.0;
        int insides = 0; float brightest = 0f, mean = 0f; int lit = 0;
        for (int id = 0; id < n; id++)
        {
            if (!valid[id]) insides++;
            Vector3 L = light[id] + fill[id];
            float fillLum = (fill[id].x + fill[id].y + fill[id].z) / 3f;
            float total = amount[id] + fillLum;
            Vector3 w = way[id];
            float from = total > 1e-5f ? Mathf.Clamp01(w.magnitude / total) : 0f;
            Vector3 d = w.sqrMagnitude > 1e-10f ? w.normalized : Vector3.up;
            // (square-rooted over its range as before, so the shader reads it as it did; as a half float, not a byte)
            ushort E16(float v, float max) => Mathf.FloatToHalf(Mathf.Sqrt(Mathf.Clamp01(v / max)));
            a16[id * 4] = E16(L.x, LightMax); a16[id * 4 + 1] = E16(L.y, LightMax); a16[id * 4 + 2] = E16(L.z, LightMax); a16[id * 4 + 3] = E16(sky[id], SkyMax);
            c8[id] = (byte)Mathf.Clamp(Mathf.RoundToInt(open[id] * 255f), 0, 255);
            if (valid[id]) openSum += open[id];
            b8[id] = new Color32((byte)Mathf.RoundToInt((d.x * 0.5f + 0.5f) * 255f), (byte)Mathf.RoundToInt((d.y * 0.5f + 0.5f) * 255f), (byte)Mathf.RoundToInt((d.z * 0.5f + 0.5f) * 255f), (byte)Mathf.RoundToInt(from * 255f));
            if (valid[id]) { float lum = (L.x + L.y + L.z) / 3f; brightest = Mathf.Max(brightest, lum); mean += lum; lit++; }
        }
        Texture3D Make(string name, Color32[] px)
        {
            var t = new Texture3D(nx, ny, nz, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.SetPixels32(px);
            t.Apply(false, false);
            string path = "Assets/Puzzles/PropHunt/" + name + ".asset";
            if (UnityEditor.AssetDatabase.LoadAssetAtPath<Object>(path) != null) UnityEditor.AssetDatabase.DeleteAsset(path);
            UnityEditor.AssetDatabase.CreateAsset(t, path);
            return t;
        }
        Texture3D MakeRaw<T>(string name, TextureFormat format, T[] data) where T : struct
        {
            var t = new Texture3D(nx, ny, nz, format, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.SetPixelData(data, 0);
            t.Apply(false, false);
            string path = "Assets/Puzzles/PropHunt/" + name + ".asset";
            if (UnityEditor.AssetDatabase.LoadAssetAtPath<Object>(path) != null) UnityEditor.AssetDatabase.DeleteAsset(path);
            UnityEditor.AssetDatabase.CreateAsset(t, path);
            return t;
        }
        texA = MakeRaw("Warehouse Light A", TextureFormat.RGBAHalf, a16);
        texB = Make("Warehouse Light B", b8);
        texC = MakeRaw("Warehouse Light C", TextureFormat.R8, c8);
        bakeNote = nx + " x " + ny + " x " + nz + " points (" + insides + " inside things), " + (rays / 1000000.0).ToString("0.0") + " M rays, light mean " + (mean / Mathf.Max(1, lit)).ToString("0.00") + ", brightest " + brightest.ToString("0.0")
            + ", open " + (openSum / Mathf.Max(1, lit)).ToString("0.00") + " on average";
    }

    // ---------------------------------------------------------------- the kinds' models, each with its foot at the origin

    static void B(MeshBuilder mb, float x, float y, float z, float sx, float sy, float sz, Sf c, float yaw = 0f) => TBox(mb, new Vector3(x, y, z), new Vector3(sx, sy, sz), c, yaw);

    static void KindMesh(MeshBuilder mb, string kind)
    {
        Sf card = On(LCard), cardDark = On(LCard, 0.78f), tape = new Sf(LFilm, Lin(0.78f, 0.6f, 0.36f)), label = On(LWhite, 0.93f, 0.93f, 0.9f), ink = On(LWhite, 0.1f, 0.1f, 0.1f);
        Sf wood = On(LWood), woodDark = On(LWood, 0.66f), woodLight = On(LWood, 1.08f);
        Sf steel = Brushed, dark = On(LPaint, 0.15f, 0.15f, 0.16f), rubber = Rubber, red = On(LPaint, 0.78f, 0.1f, 0.07f), redDark = On(LPaint, 0.52f, 0.07f, 0.05f);
        Sf galv = On(LGalv, 0.9f, 0.91f, 0.92f), whitePlastic = On(LPlastic, 0.93f, 0.93f, 0.9f);
        // a picture on a face: n is the face's outward normal (one of the box's axes), c its middle
        void P(Vector3 c, Vector3 n, float w, float h, string name)
        {
            Vector3 up = Mathf.Abs(n.y) > 0.9f ? Vector3.forward : Vector3.up;
            Vector3 right = Vector3.Cross(n, up);      // so that cross(up, right) is n: seen from outside, not mirrored
            Pic(mb, c + n * 0.002f, right, up, w, h, name);
        }
        switch (kind)
        {
            case "Small Box":
                B(mb, 0f, 0f, 0f, 0.5f, 0.4f, 0.5f, card);
                B(mb, 0f, 0.4f, 0f, 0.085f, 0.004f, 0.505f, tape);
                foreach (int s in new[] { -1, 1 }) B(mb, 0f, 0.27f, s * 0.2515f, 0.085f, 0.13f, 0.004f, tape);
                B(mb, 0f, 0.399f, 0f, 0.505f, 0.003f, 0.006f, cardDark);
                P(new Vector3(0.25f, 0.15f, 0.06f), Vector3.right, 0.2f, 0.14f, "shipping_label");
                P(new Vector3(0f, 0.17f, 0.25f), Vector3.forward, 0.26f, 0.13f, "brand_stamp");
                P(new Vector3(-0.25f, 0.2f, -0.1f), Vector3.left, 0.12f, 0.12f, "this_way_up");
                break;
            case "Big Box":
                B(mb, 0f, 0f, 0f, 0.9f, 0.7f, 0.7f, card);
                foreach (float x in new[] { -0.25f, 0.25f }) { B(mb, x, 0.7f, 0f, 0.09f, 0.004f, 0.705f, tape); foreach (int s in new[] { -1, 1 }) B(mb, x, 0.55f, s * 0.3515f, 0.09f, 0.15f, 0.004f, tape); }
                B(mb, 0f, 0.699f, 0f, 0.905f, 0.003f, 0.006f, cardDark);
                foreach (int s in new[] { -1, 1 }) B(mb, s * 0.4515f, 0.55f, 0f, 0.004f, 0.05f, 0.2f, ink);      // hand holes
                P(new Vector3(0.45f, 0.26f, 0.12f), Vector3.right, 0.22f, 0.16f, "shipping_label");
                P(new Vector3(-0.45f, 0.3f, 0f), Vector3.left, 0.2f, 0.2f, "fragile");
                P(new Vector3(0f, 0.3f, 0.35f), Vector3.forward, 0.5f, 0.25f, "brand_stamp");
                P(new Vector3(0.2f, 0.33f, -0.35f), Vector3.back, 0.14f, 0.14f, "this_way_up");
                break;
            case "Crate":
                B(mb, 0f, 0f, 0f, 0.95f, 0.78f, 0.95f, woodDark);
                foreach (float y in new[] { 0.02f, 0.28f, 0.54f })
                    foreach (int s in new[] { -1, 1 })
                    {
                        B(mb, 0f, y, s * 0.49f, 0.94f, 0.23f, 0.03f, wood);
                        B(mb, s * 0.49f, y, 0f, 0.03f, 0.23f, 0.94f, woodLight);
                    }
                foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) B(mb, sx * 0.485f, 0f, sz * 0.485f, 0.07f, 0.8f, 0.07f, woodDark);
                for (int i = 0; i < 5; i++) B(mb, 0f, 0.78f, -0.4f + i * 0.2f, 1.0f, 0.03f, 0.18f, wood);
                foreach (int s in new[] { -1, 1 }) B(mb, s * 0.3f, 0.81f, 0f, 0.08f, 0.02f, 0.98f, woodDark);
                P(new Vector3(0f, 0.43f, 0.505f), Vector3.forward, 0.2f, 0.2f, "this_way_up");
                P(new Vector3(0.505f, 0.45f, 0f), Vector3.right, 0.24f, 0.18f, "pallet_label");
                break;
            case "Drum":
            {
                Sf blue = On(LPlastic, 0.14f, 0.34f, 0.74f), blueDark = On(LPlastic, 0.1f, 0.25f, 0.56f);
                Disc(mb, Vector3.zero, 0.29f, 0.88f, blue, 16);
                foreach (float y in new[] { 0.28f, 0.58f }) Band(mb, new Vector3(0f, y, 0f), 0.3f, 0.035f, blueDark, 16);
                Ring(mb, new Vector3(0f, 0.86f, 0f), 0.296f, 0.25f, 0.035f, blueDark, 16);
                Disc(mb, new Vector3(0.14f, 0.88f, 0f), 0.045f, 0.025f, whitePlastic, 10);
                Disc(mb, new Vector3(-0.14f, 0.88f, 0.06f), 0.035f, 0.02f, whitePlastic, 10);
                Pic(mb, new Vector3(0.297f, 0.44f, 0f), Vector3.forward, Vector3.up, 0.15f, 0.15f, "warning");
                break;
            }
            case "Barrel":
                Disc(mb, Vector3.zero, 0.29f, 0.9f, red, 16);
                foreach (float y in new[] { 0.28f, 0.6f }) Band(mb, new Vector3(0f, y, 0f), 0.302f, 0.04f, redDark, 16);
                Ring(mb, new Vector3(0f, 0.875f, 0f), 0.297f, 0.26f, 0.03f, redDark, 16);
                Band(mb, new Vector3(0f, 0f, 0f), 0.296f, 0.03f, redDark, 16);
                Pic(mb, new Vector3(0.297f, 0.44f, 0f), Vector3.forward, Vector3.up, 0.2f, 0.2f, "flammable");
                Disc(mb, new Vector3(0.15f, 0.9f, 0f), 0.04f, 0.02f, steel, 10);
                break;
            case "Cone":
            {
                Sf orange = On(LPlastic, 1f, 0.42f, 0.05f), band = On(LPlastic, 0.95f, 0.95f, 0.93f);
                B(mb, 0f, 0f, 0f, 0.42f, 0.035f, 0.42f, rubber);
                B(mb, 0f, 0.035f, 0f, 0.34f, 0.02f, 0.34f, rubber);
                Frustum(mb, new Vector3(0f, 0.05f, 0f), 0.16f, 0.035f, 0.66f, orange, 14);
                Band(mb, new Vector3(0f, 0.3f, 0f), 0.116f, 0.08f, band, 14);
                Band(mb, new Vector3(0f, 0.45f, 0f), 0.088f, 0.06f, band, 14);
                break;
            }
            case "Pallets":
                for (int p = 0; p < 3; p++)
                {
                    float y = p * 0.144f;
                    foreach (float z in new[] { -0.45f, 0f, 0.45f }) B(mb, 0f, y, z, 1.2f, 0.022f, 0.1f, wood);
                    foreach (float x in new[] { -0.55f, 0f, 0.55f }) foreach (float z in new[] { -0.45f, 0f, 0.45f }) B(mb, x, y + 0.022f, z, 0.12f, 0.078f, 0.1f, woodDark);
                    foreach (float z in new[] { -0.45f, 0f, 0.45f }) B(mb, 0f, y + 0.1f, z, 1.2f, 0.022f, 0.1f, wood);
                    for (int i = 0; i < 7; i++) B(mb, -0.55f + i * 0.1833f, y + 0.122f, 0f, 0.1f, 0.022f, 1.0f, woodLight);
                }
                break;
            case "Extinguisher":
                Disc(mb, Vector3.zero, 0.085f, 0.52f, red, 12);
                Frustum(mb, new Vector3(0f, 0.52f, 0f), 0.085f, 0.03f, 0.05f, red, 12);
                B(mb, 0f, 0.565f, 0f, 0.05f, 0.06f, 0.05f, steel);
                B(mb, 0.035f, 0.6f, 0f, 0.12f, 0.012f, 0.03f, dark);
                B(mb, 0.045f, 0.635f, 0f, 0.13f, 0.012f, 0.03f, dark);
                B(mb, -0.02f, 0.595f, 0.03f, 0.03f, 0.03f, 0.008f, label);
                Beam(mb, new Vector3(0.03f, 0.59f, 0f), new Vector3(0.095f, 0.2f, 0f), 0.022f, 0.022f, rubber);
                B(mb, 0.095f, 0.12f, 0f, 0.03f, 0.09f, 0.03f, dark);
                Pic(mb, new Vector3(0f, 0.28f, 0.087f), Vector3.left, Vector3.up, 0.1f, 0.14f, "pallet_label");
                break;
            case "Bin":
            {
                Sf green = On(LPlastic, 0.12f, 0.4f, 0.18f), greenDark = On(LPlastic, 0.09f, 0.3f, 0.13f);
                Hexa(mb, new[] { new Vector3(-0.26f, 0.06f, -0.31f), new Vector3(0.26f, 0.06f, -0.31f), new Vector3(0.26f, 0.06f, 0.31f), new Vector3(-0.26f, 0.06f, 0.31f) },
                         new[] { new Vector3(-0.3f, 1.0f, -0.36f), new Vector3(0.3f, 1.0f, -0.36f), new Vector3(0.3f, 1.0f, 0.36f), new Vector3(-0.3f, 1.0f, 0.36f) }, green);
                B(mb, 0f, 1.0f, -0.01f, 0.64f, 0.05f, 0.79f, greenDark);
                B(mb, 0f, 1.05f, 0.36f, 0.3f, 0.025f, 0.04f, greenDark);
                B(mb, 0f, 0.97f, -0.405f, 0.6f, 0.06f, 0.07f, greenDark);
                Tube(mb, new Vector3(-0.27f, 0.95f, -0.43f), new Vector3(0.27f, 0.95f, -0.43f), 0.02f, dark, 8);
                foreach (int s in new[] { -1, 1 }) { Tube(mb, new Vector3(s * 0.27f, 0.1f, -0.3f), new Vector3(s * 0.33f, 0.1f, -0.3f), 0.1f, rubber, 12); Tube(mb, new Vector3(s * 0.27f, 0.1f, -0.3f), new Vector3(s * 0.335f, 0.1f, -0.3f), 0.045f, dark, 8); }
                Tube(mb, new Vector3(-0.27f, 0.1f, -0.3f), new Vector3(0.27f, 0.1f, -0.3f), 0.015f, dark, 6);
                B(mb, 0f, 0f, 0.24f, 0.4f, 0.06f, 0.08f, greenDark);
                // the sticker on its front (the face leans: a little off it)
                Pic(mb, new Vector3(0f, 0.58f, 0.343f), Vector3.left, new Vector3(0f, 1f, 0.05f), 0.22f, 0.22f, "recycle");
                break;
            }
            case "Trolley":
                foreach (int s in new[] { -1, 1 })
                {
                    Beam(mb, new Vector3(s * 0.21f, 0.1f, -0.06f), new Vector3(s * 0.2f, 1.25f, -0.16f), 0.035f, 0.035f, dark);
                    Tube(mb, new Vector3(s * 0.25f, 0.11f, -0.12f), new Vector3(s * 0.31f, 0.11f, -0.12f), 0.11f, rubber, 14);
                    Tube(mb, new Vector3(s * 0.25f, 0.11f, -0.12f), new Vector3(s * 0.32f, 0.11f, -0.12f), 0.05f, steel, 10);
                    B(mb, s * 0.27f, 1.24f, -0.16f, 0.08f, 0.045f, 0.045f, rubber);
                }
                foreach (float y in new[] { 0.4f, 0.75f, 1.1f }) B(mb, 0f, y, -0.07f - y * 0.08f, 0.42f, 0.03f, 0.03f, dark);
                B(mb, 0f, 0.03f, 0.08f, 0.44f, 0.02f, 0.28f, Checker);
                B(mb, 0f, 1.25f, -0.16f, 0.5f, 0.03f, 0.03f, dark);
                Tube(mb, new Vector3(-0.25f, 0.11f, -0.12f), new Vector3(0.25f, 0.11f, -0.12f), 0.015f, dark, 6);
                break;
            case "Paint Tins":
                for (int i = 0; i < 3; i++)
                {
                    float y = i * 0.19f;
                    Disc(mb, new Vector3(0f, y, 0f), 0.14f, 0.18f, steel, 14);
                    Band(mb, new Vector3(0f, y + 0.035f, 0f), 0.142f, 0.1f, new[] { On(LPaint, 0.8f, 0.15f, 0.12f), On(LPaint, 0.15f, 0.35f, 0.8f), On(LPaint, 0.92f, 0.88f, 0.75f) }[i], 14);
                    Ring(mb, new Vector3(0f, y + 0.175f, 0f), 0.141f, 0.115f, 0.012f, On(LBrushed, 0.45f, 0.46f, 0.48f), 14);
                    Beam(mb, new Vector3(-0.138f, y + 0.16f, 0f), new Vector3(-0.06f, y + 0.205f, 0f), 0.008f, 0.008f, dark);
                    Beam(mb, new Vector3(-0.06f, y + 0.205f, 0f), new Vector3(0.06f, y + 0.205f, 0f), 0.008f, 0.008f, dark);
                    Beam(mb, new Vector3(0.06f, y + 0.205f, 0f), new Vector3(0.138f, y + 0.16f, 0f), 0.008f, 0.008f, dark);
                }
                break;
            case "Ladder":
            {
                Sf alu = On(LBrushed, 0.86f, 0.87f, 0.89f);
                foreach (int s in new[] { -1, 1 })
                {
                    Beam(mb, new Vector3(s * 0.25f, 0f, 0.26f), new Vector3(s * 0.21f, 1.7f, 0.05f), 0.06f, 0.03f, alu);
                    Beam(mb, new Vector3(s * 0.23f, 0f, -0.36f), new Vector3(s * 0.21f, 1.68f, -0.02f), 0.05f, 0.025f, alu);
                    Beam(mb, new Vector3(s * 0.22f, 0.75f, -0.19f), new Vector3(s * 0.22f, 0.75f, 0.17f), 0.012f, 0.02f, dark);
                    B(mb, s * 0.25f, 0f, 0.26f, 0.07f, 0.03f, 0.05f, rubber);
                    B(mb, s * 0.23f, 0f, -0.36f, 0.06f, 0.03f, 0.05f, rubber);
                }
                foreach (float h in new[] { 0.35f, 0.7f, 1.05f, 1.4f }) B(mb, 0f, h, 0.26f - 0.21f * h / 1.7f, 0.44f, 0.03f, 0.13f, Checker);
                B(mb, 0f, 1.7f, 0.02f, 0.52f, 0.08f, 0.28f, On(LPlastic, 0.85f, 0.2f, 0.1f));
                break;
            }
            case "Cable Reel":
                foreach (int s in new[] { -1, 1 })
                {
                    Tube(mb, new Vector3(s * 0.26f, 0.5f, 0f), new Vector3(s * 0.3f, 0.5f, 0f), 0.5f, woodLight, 16);
                    for (int i = 0; i < 6; i++) { float a = i * 60f * Mathf.Deg2Rad; B(mb, s * 0.305f, 0.5f + Mathf.Sin(a) * 0.3f, Mathf.Cos(a) * 0.3f, 0.012f, 0.03f, 0.03f, galv); }
                    B(mb, s * 0.305f, 0.44f, 0f, 0.01f, 0.12f, 0.12f, galv);
                    B(mb, s * 0.305f, 0.01f, 0f, 0.012f, 0.98f, 0.06f, woodDark);
                }
                Tube(mb, new Vector3(-0.26f, 0.5f, 0f), new Vector3(0.26f, 0.5f, 0f), 0.36f, rubber, 16, false);
                for (float x = -0.18f; x < 0.2f; x += 0.12f) Tube(mb, new Vector3(x - 0.008f, 0.5f, 0f), new Vector3(x + 0.008f, 0.5f, 0f), 0.364f, On(LRubber, 0.16f, 0.16f, 0.17f), 16, false);
                break;
            case "Gas Bottle":
            {
                Sf green = On(LPaint, 0.18f, 0.45f, 0.3f);
                Disc(mb, Vector3.zero, 0.13f, 1.0f, green, 14);
                Frustum(mb, new Vector3(0f, 1.0f, 0f), 0.13f, 0.05f, 0.1f, green, 14);
                Disc(mb, new Vector3(0f, 1.1f, 0f), 0.035f, 0.06f, steel, 10);
                B(mb, 0f, 1.15f, 0f, 0.05f, 0.06f, 0.05f, On(LBrushed, 0.85f, 0.65f, 0.3f));
                Ring(mb, new Vector3(0f, 1.1f, 0f), 0.085f, 0.07f, 0.12f, dark, 12);
                Band(mb, new Vector3(0f, 0f, 0f), 0.134f, 0.05f, dark, 14);
                Band(mb, new Vector3(0f, 0.92f, 0f), 0.132f, 0.06f, dark, 14);
                Pic(mb, new Vector3(0.134f, 0.74f, 0f), Vector3.forward, Vector3.up, 0.12f, 0.12f, "flammable");
                Pic(mb, new Vector3(-0.134f, 0.74f, 0f), Vector3.back, Vector3.up, 0.09f, 0.12f, "pallet_label");
                break;
            }
            case "Tyres":
                for (int i = 0; i < 3; i++)
                {
                    float y = i * 0.22f;
                    Ring(mb, new Vector3(0f, y, 0f), 0.34f, 0.2f, 0.21f, rubber, 16);
                    Band(mb, new Vector3(0f, y + 0.075f, 0f), 0.343f, 0.06f, On(LRubber, 0.14f, 0.14f, 0.14f), 16);
                    Ring(mb, new Vector3(0f, y + 0.03f, 0f), 0.199f, 0.17f, 0.15f, On(LPaint, 0.6f, 0.62f, 0.64f), 16);
                }
                break;
            case "Toolbox":
                B(mb, 0f, 0f, 0f, 0.52f, 0.18f, 0.24f, red);
                B(mb, 0f, 0.18f, 0f, 0.53f, 0.06f, 0.25f, redDark);
                B(mb, 0f, 0.178f, 0f, 0.535f, 0.006f, 0.255f, dark);
                foreach (int s in new[] { -1, 1 }) { B(mb, s * 0.15f, 0.14f, 0.122f, 0.04f, 0.06f, 0.012f, steel); B(mb, s * 0.11f, 0.24f, 0f, 0.02f, 0.04f, 0.02f, dark); }
                B(mb, 0f, 0.275f, 0f, 0.24f, 0.025f, 0.03f, rubber);
                break;
            case "Bucket":
            {
                Sf yellow = On(LPlastic, 0.95f, 0.75f, 0.1f);
                Frustum(mb, Vector3.zero, 0.13f, 0.16f, 0.3f, yellow, 14, true, true);
                Disc(mb, new Vector3(0f, 0.3f, 0f), 0.15f, 0.002f, On(LPaint, 0.25f, 0.28f, 0.3f), 14);
                Ring(mb, new Vector3(0f, 0.28f, 0f), 0.166f, 0.15f, 0.025f, On(LPlastic, 0.8f, 0.6f, 0.08f), 14);
                Beam(mb, new Vector3(-0.162f, 0.27f, 0f), new Vector3(-0.08f, 0.39f, 0f), 0.01f, 0.01f, steel);
                Beam(mb, new Vector3(-0.08f, 0.39f, 0f), new Vector3(0.08f, 0.39f, 0f), 0.025f, 0.025f, dark);
                Beam(mb, new Vector3(0.08f, 0.39f, 0f), new Vector3(0.162f, 0.27f, 0f), 0.01f, 0.01f, steel);
                break;
            }
            case "Sacks":
            {
                Sf sack = On(LSack, 0.86f, 0.8f, 0.66f), seam = On(LSack, 0.66f, 0.6f, 0.48f), stripe = On(LPlastic, 0.7f, 0.15f, 0.12f);
                void Sack(float x, float y, float z, float yaw)
                {
                    Quaternion q = Quaternion.Euler(0f, yaw, 0f);
                    Vector3 o = new Vector3(x, y, z);
                    TBox(mb, o, new Vector3(0.72f, 0.14f, 0.44f), sack, yaw);
                    TBox(mb, o + Vector3.up * 0.14f, new Vector3(0.64f, 0.035f, 0.36f), sack, yaw);
                    foreach (int s in new[] { -1, 1 }) TBox(mb, o + q * new Vector3(s * 0.362f, 0.02f, 0f), new Vector3(0.012f, 0.1f, 0.4f), seam, yaw);
                    TBox(mb, o + Vector3.up * 0.175f, new Vector3(0.1f, 0.003f, 0.3f), stripe, yaw);
                }
                Sack(0f, 0f, -0.23f, 0f); Sack(0f, 0f, 0.23f, 0f); Sack(0f, 0.175f, 0f, 90f);
                Pic(mb, new Vector3(0f, 0.3525f, 0.17f), Vector3.right, Vector3.forward, 0.24f, 0.12f, "brand_stamp");
                break;
            }
            case "Jerry Can":
            {
                Sf can = On(LPaint, 0.72f, 0.12f, 0.08f), canDark = On(LPaint, 0.5f, 0.08f, 0.05f);
                B(mb, 0f, 0f, 0f, 0.17f, 0.46f, 0.35f, can);
                foreach (int s in new[] { -1, 1 })
                {
                    Beam(mb, new Vector3(s * 0.088f, 0.07f, -0.13f), new Vector3(s * 0.088f, 0.38f, 0.13f), 0.04f, 0.012f, canDark);
                    Beam(mb, new Vector3(s * 0.088f, 0.38f, -0.13f), new Vector3(s * 0.088f, 0.07f, 0.13f), 0.04f, 0.012f, canDark);
                }
                foreach (float z in new[] { -0.13f, -0.04f, 0.05f }) B(mb, 0f, 0.46f, z, 0.03f, 0.06f, 0.025f, can);
                B(mb, 0f, 0.52f, -0.04f, 0.035f, 0.025f, 0.22f, can);
                Beam(mb, new Vector3(0f, 0.45f, 0.12f), new Vector3(0f, 0.55f, 0.16f), 0.05f, 0.05f, dark);
                B(mb, 0f, 0.0f, 0f, 0.175f, 0.02f, 0.355f, canDark);
                break;
            }
            case "Present":
            {
                Sf paper = On(LPaper), gold = new Sf(LBrushed, Lin(0.95f, 0.75f, 0.3f));
                B(mb, 0f, 0f, 0f, 0.6f, 0.5f, 0.6f, paper);
                B(mb, 0f, 0f, 0f, 0.08f, 0.505f, 0.605f, gold);
                B(mb, 0f, 0f, 0f, 0.605f, 0.505f, 0.08f, gold);
                foreach (int s in new[] { -1, 1 })
                {
                    Beam(mb, new Vector3(s * 0.02f, 0.53f, 0f), new Vector3(s * 0.15f, 0.62f, 0.03f), 0.055f, 0.1f, gold);
                    Beam(mb, new Vector3(0f, 0.508f, s * 0.02f), new Vector3(s * 0.1f, 0.505f, s * 0.16f), 0.045f, 0.008f, gold);
                }
                B(mb, 0f, 0.5f, 0f, 0.08f, 0.07f, 0.08f, gold);
                break;
            }
            case "Filing Cabinet":
            {
                Sf grey = On(LPaint, 0.6f, 0.62f, 0.64f), front = On(LPaint, 0.68f, 0.7f, 0.72f);
                B(mb, 0f, 0f, 0f, 0.47f, 1.32f, 0.62f, grey);
                B(mb, 0f, 0f, 0f, 0.47f, 0.04f, 0.6f, dark);
                for (int i = 0; i < 4; i++)
                {
                    float y = 0.05f + i * 0.315f;
                    B(mb, 0f, y, 0.311f, 0.43f, 0.29f, 0.014f, front);
                    B(mb, 0f, y + 0.19f, 0.322f, 0.14f, 0.025f, 0.02f, steel);
                    B(mb, 0f, y + 0.24f, 0.32f, 0.08f, 0.03f, 0.006f, label);
                }
                B(mb, 0f, 1.32f, 0f, 0.48f, 0.01f, 0.63f, grey);
                break;
            }
            case "Office Chair":
            {
                Sf fabric = On(LFabric, 0.16f, 0.26f, 0.5f), fabricLight = On(LFabric, 0.2f, 0.32f, 0.6f), base1 = On(LPlastic, 0.12f, 0.12f, 0.13f);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 72f * Mathf.Deg2Rad;
                    var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                    Beam(mb, new Vector3(0f, 0.1f, 0f), d * 0.32f + Vector3.up * 0.075f, 0.05f, 0.04f, base1);
                    Disc(mb, d * 0.32f, 0.03f, 0.055f, rubber, 8);
                }
                Disc(mb, new Vector3(0f, 0.08f, 0f), 0.05f, 0.05f, base1, 10);
                Disc(mb, new Vector3(0f, 0.1f, 0f), 0.026f, 0.32f, steel, 10);
                B(mb, 0f, 0.41f, 0f, 0.22f, 0.05f, 0.22f, base1);
                B(mb, 0f, 0.46f, 0f, 0.48f, 0.08f, 0.46f, fabric);
                B(mb, 0f, 0.54f, 0.01f, 0.44f, 0.03f, 0.42f, fabricLight);
                B(mb, 0f, 0.62f, -0.22f, 0.44f, 0.52f, 0.06f, fabric);
                B(mb, 0f, 0.65f, -0.19f, 0.38f, 0.44f, 0.02f, fabricLight);
                Beam(mb, new Vector3(0f, 0.46f, -0.12f), new Vector3(0f, 0.66f, -0.25f), 0.05f, 0.03f, base1);
                foreach (int s in new[] { -1, 1 }) { B(mb, s * 0.25f, 0.47f, 0f, 0.03f, 0.18f, 0.04f, base1); B(mb, s * 0.25f, 0.65f, 0.02f, 0.06f, 0.025f, 0.24f, base1); }
                break;
            }
            case "Pallet Jack":
            {
                Sf jack = On(LPaint, 0.85f, 0.22f, 0.08f);
                foreach (int s in new[] { -1, 1 })
                {
                    B(mb, s * 0.27f, 0.03f, 0.15f, 0.16f, 0.06f, 1.15f, jack);
                    B(mb, s * 0.27f, 0f, 0.66f, 0.08f, 0.05f, 0.1f, On(LPlastic, 0.2f, 0.2f, 0.22f));
                    Tube(mb, new Vector3(s * 0.13f, 0.08f, -0.5f), new Vector3(s * 0.06f, 0.08f, -0.5f), 0.08f, rubber, 12);
                }
                B(mb, 0f, 0.03f, -0.48f, 0.7f, 0.12f, 0.2f, jack);
                Disc(mb, new Vector3(0f, 0.15f, -0.5f), 0.07f, 0.25f, steel, 12);
                B(mb, 0f, 0.4f, -0.5f, 0.12f, 0.08f, 0.12f, jack);
                Beam(mb, new Vector3(0f, 0.45f, -0.5f), new Vector3(0f, 1.15f, -0.75f), 0.05f, 0.05f, jack);
                B(mb, 0f, 1.15f, -0.77f, 0.32f, 0.04f, 0.04f, rubber);
                foreach (int s in new[] { -1, 1 }) B(mb, s * 0.15f, 1.05f, -0.74f, 0.03f, 0.13f, 0.03f, dark);
                break;
            }
            case "Wrapped Pallet":
            {
                Sf wrap = Film, seam = new Sf(LFilm, Lin(0.7f, 0.74f, 0.78f));
                foreach (float z in new[] { -0.45f, 0f, 0.45f }) B(mb, 0f, 0f, z, 1.2f, 0.022f, 0.1f, wood);
                foreach (float x in new[] { -0.55f, 0f, 0.55f }) foreach (float z in new[] { -0.45f, 0f, 0.45f }) B(mb, x, 0.022f, z, 0.12f, 0.078f, 0.1f, woodDark);
                for (int i = 0; i < 7; i++) B(mb, -0.55f + i * 0.1833f, 0.1f, 0f, 0.1f, 0.044f, 1.0f, woodLight);
                B(mb, 0f, 0.144f, 0f, 1.16f, 1.0f, 0.98f, wrap);
                foreach (float y in new[] { 0.47f, 0.8f }) B(mb, 0f, 0.144f + y - 0.15f, 0f, 1.166f, 0.012f, 0.986f, seam);
                B(mb, 0f, 1.144f, 0f, 1.18f, 0.02f, 1.0f, card);
                foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) B(mb, sx * 0.58f, 0.144f, sz * 0.49f, 0.05f, 1.0f, 0.05f, cardDark);
                P(new Vector3(0.583f, 0.7f, 0.18f), Vector3.right, 0.21f, 0.15f, "pallet_label");
                P(new Vector3(0f, 0.66f, 0.49f), Vector3.forward, 0.21f, 0.15f, "shipping_label");
                break;
            }
            case "IBC Tank":
            {
                // a 1000 litre tank: a milky plastic bottle in a galvanised cage on a steel pallet
                Sf tank = On(LPlastic, 0.9f, 0.9f, 0.85f);
                B(mb, 0f, 0f, 0f, 1.2f, 0.06f, 1.0f, galv);
                foreach (float x in new[] { -0.55f, 0f, 0.55f }) B(mb, x, 0.06f, 0f, 0.1f, 0.08f, 1.0f, galv);
                B(mb, 0f, 0.14f, 0f, 1.2f, 0.03f, 1.0f, galv);
                B(mb, 0f, 0.17f, 0f, 1.08f, 0.94f, 0.9f, tank);
                Disc(mb, new Vector3(0f, 1.11f, 0f), 0.15f, 0.04f, On(LPlastic, 0.2f, 0.2f, 0.22f), 14);
                foreach (int s in new[] { -1, 1 })
                {
                    for (float t = -0.5f; t <= 0.51f; t += 0.2f) { B(mb, t, 0.17f, s * 0.47f, 0.025f, 0.99f, 0.025f, galv); B(mb, s * 0.57f, 0.17f, t * 0.86f, 0.025f, 0.99f, 0.025f, galv); }
                    foreach (float y in new[] { 0.45f, 0.8f, 1.15f }) { B(mb, 0f, y, s * 0.47f, 1.16f, 0.025f, 0.025f, galv); B(mb, s * 0.57f, y, 0f, 0.025f, 0.025f, 0.96f, galv); }
                }
                B(mb, 0f, 0.2f, 0.46f, 0.16f, 0.1f, 0.1f, dark);      // the outlet valve
                Tube(mb, new Vector3(0f, 0.25f, 0.5f), new Vector3(0f, 0.25f, 0.6f), 0.04f, dark, 10);
                P(new Vector3(0.541f, 0.6f, 0.1f), Vector3.right, 0.2f, 0.2f, "warning");
                break;
            }
            case "Roll Cage":
            {
                // a wheeled cage of wire mesh, its front a gate
                B(mb, 0f, 0.11f, 0f, 0.8f, 0.05f, 0.7f, galv);
                foreach (int sx in new[] { -1, 1 })
                    foreach (int sz in new[] { -1, 1 })
                    {
                        Vector3 w = new Vector3(sx * 0.33f, 0.055f, sz * 0.28f);
                        Tube(mb, w - new Vector3(0.015f, 0f, 0f), w + new Vector3(0.015f, 0f, 0f), 0.055f, rubber, 8);
                        B(mb, sx * 0.39f, 0.16f, sz * 0.34f, 0.025f, 1.64f, 0.025f, galv);
                    }
                foreach (int s in new[] { -1, 1 })
                {
                    for (float t = -0.24f; t < 0.25f; t += 0.08f) B(mb, s * 0.39f, 0.16f, t, 0.012f, 1.62f, 0.012f, galv);      // the sides
                    foreach (float y in new[] { 0.6f, 1.1f, 1.79f }) B(mb, s * 0.39f, y, 0f, 0.02f, 0.02f, 0.7f, galv);
                }
                for (float t = -0.3f; t < 0.31f; t += 0.1f) B(mb, t, 0.16f, -0.34f, 0.012f, 1.62f, 0.012f, galv);      // the back
                foreach (float y in new[] { 0.6f, 1.1f, 1.79f }) B(mb, 0f, y, -0.34f, 0.8f, 0.02f, 0.02f, galv);
                for (float t = -0.3f; t < 0.31f; t += 0.15f) B(mb, t, 0.2f, 0.345f, 0.012f, 1.5f, 0.012f, galv);      // the gate
                foreach (float y in new[] { 0.2f, 0.95f, 1.7f }) B(mb, 0f, y, 0.345f, 0.76f, 0.02f, 0.02f, galv);
                B(mb, 0f, 1.12f, 0.36f, 0.3f, 0.05f, 0.02f, On(LPlastic, 0.95f, 0.75f, 0.1f));      // its strap
                break;
            }
            case "Bale":
            {
                // cardboard pressed into a block and strapped: the layers show on its sides
                for (int i = 0; i < 8; i++) B(mb, 0f, i * 0.1f, 0f, 1.1f - (i % 3) * 0.008f, 0.1f, 0.75f - (i % 2) * 0.01f, On(LCard, 0.72f + (i * 37 % 5) * 0.06f));
                foreach (float x in new[] { -0.35f, 0f, 0.35f })
                {
                    B(mb, x, 0.8f, 0f, 0.025f, 0.004f, 0.77f, ink);
                    foreach (int s in new[] { -1, 1 }) B(mb, x, 0f, s * 0.381f, 0.025f, 0.804f, 0.004f, ink);
                }
                P(new Vector3(0.552f, 0.45f, 0.1f), Vector3.right, 0.22f, 0.11f, "brand_stamp");
                break;
            }
            case "Water Cooler":
            {
                B(mb, 0f, 0f, 0f, 0.33f, 0.98f, 0.33f, whitePlastic);
                B(mb, 0f, 0.98f, 0f, 0.31f, 0.06f, 0.31f, On(LPlastic, 0.78f, 0.79f, 0.8f));
                Disc(mb, new Vector3(0f, 1.04f, 0f), 0.135f, 0.32f, On(LPlastic, 0.45f, 0.65f, 0.9f), 16);      // the bottle
                Frustum(mb, new Vector3(0f, 1.36f, 0f), 0.135f, 0.05f, 0.08f, On(LPlastic, 0.45f, 0.65f, 0.9f), 16);
                B(mb, 0f, 0.62f, 0.17f, 0.2f, 0.18f, 0.02f, dark);              // the alcove's back and its taps
                foreach (int s in new[] { -1, 1 }) B(mb, s * 0.05f, 0.72f, 0.19f, 0.03f, 0.05f, 0.03f, s < 0 ? On(LPlastic, 0.2f, 0.4f, 0.9f) : red);
                B(mb, 0f, 0.6f, 0.2f, 0.18f, 0.02f, 0.06f, On(LPlastic, 0.3f, 0.3f, 0.32f));
                break;
            }
            case "Floor Fan":
            {
                // a drum fan in its frame on wheels
                Sf body = On(LPaint, 0.22f, 0.24f, 0.27f);
                Vector3 c = new Vector3(0f, 0.48f, 0f);
                Tube(mb, c - new Vector3(0f, 0f, 0.1f), c + new Vector3(0f, 0f, 0.1f), 0.33f, body, 20, false);
                Tube(mb, c + new Vector3(0f, 0f, 0.095f), c - new Vector3(0f, 0f, 0.095f), 0.31f, body, 20, false);      // (its inside, facing in)
                Tube(mb, c - new Vector3(0f, 0f, 0.09f), c - new Vector3(0f, 0f, 0.08f), 0.31f, body, 20, true);       // the motor's plate
                for (int i = 0; i < 6; i++) { float a = i * 30f * Mathf.Deg2Rad; foreach (int s in new[] { -1, 1 }) Beam(mb, c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.31f + Vector3.forward * s * 0.1f, c - new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.31f + Vector3.forward * s * 0.1f, 0.006f, 0.006f, steel); }
                for (int i = 0; i < 3; i++) { float a = (i * 120f + 15f) * Mathf.Deg2Rad; Beam(mb, c, c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.27f, 0.01f, 0.12f, On(LPaint, 0.55f, 0.57f, 0.6f)); }
                Disc(mb, c - new Vector3(0f, 0.05f, 0f), 0.06f, 0.1f, body, 12);
                foreach (int s in new[] { -1, 1 })
                {
                    Beam(mb, new Vector3(s * 0.36f, 0.08f, 0f), new Vector3(s * 0.36f, 0.48f, 0f), 0.04f, 0.04f, steel);
                    B(mb, s * 0.36f, 0.04f, 0f, 0.06f, 0.04f, 0.4f, steel);
                    foreach (int sz in new[] { -1, 1 }) Tube(mb, new Vector3(s * 0.36f - 0.012f, 0.04f, sz * 0.17f), new Vector3(s * 0.36f + 0.012f, 0.04f, sz * 0.17f), 0.04f, rubber, 8);
                }
                Beam(mb, new Vector3(-0.36f, 0.08f, 0f), new Vector3(0.36f, 0.08f, 0f), 0.03f, 0.03f, steel);
                break;
            }
            case "Safety Barrier":
            {
                // a folding barrier: red and white boards on A-frame legs
                Sf redP = On(LPlastic, 0.82f, 0.12f, 0.1f), whiteP = On(LPlastic, 0.95f, 0.95f, 0.93f), legs = On(LPlastic, 0.95f, 0.78f, 0.1f);
                foreach (float y in new[] { 0.35f, 0.82f })
                    for (int i = 0; i < 6; i++) B(mb, -0.5f + i * 0.2f, y, 0f, 0.2f, 0.15f, 0.03f, i % 2 == 0 ? redP : whiteP);
                foreach (int s in new[] { -1, 1 })
                {
                    Beam(mb, new Vector3(s * 0.62f, 0f, -0.25f), new Vector3(s * 0.62f, 1.0f, 0f), 0.045f, 0.03f, legs);
                    Beam(mb, new Vector3(s * 0.62f, 0f, 0.25f), new Vector3(s * 0.62f, 1.0f, 0f), 0.045f, 0.03f, legs);
                    B(mb, s * 0.62f, 0f, 0f, 0.06f, 0.03f, 0.58f, rubber);
                }
                break;
            }
        }
    }
}
