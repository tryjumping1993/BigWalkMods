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
// floor is railed; the railings' colliders are 1.7 m high so nobody hops over and falls 5 to 15 m (a fall over 4 m dazes a
// player and they drop what they hold), and they are "Hunt Clear Rails", which the seeker's guess looks through.
//
// About 900 warehouse things in 24 kinds ("Hunt Prop <Kind> <n>": an empty with a box collider each; what you see of them is
// merged with the others in its cell), on the racks' first four levels, on the floor, on every deck and the catwalks, so
// every kind has look-alikes; one model of each kind under the switched-off "Hunt Kinds/<Kind>", which Winter Walk copies to
// dress a hider. The kinds' models are drawn the same way as the merged things (same material, flat faces, no shadow),
// so a disguise is not the odd one out. Inside, everything is drawn with BWM/Picture lit as a room (_Indoor 1), not by
// the sun and the sky's blue, in cells about 13 x 12.5 x 5 m so each picks its own four nearest lamps. Beside the doorway
// the seeker's booth (no door: the seeker's screen is held dark and the host keeps them in it), with the board "SEEKER"
// and the plate players press use on ("Seeker Plate", an empty: its box is measured in Winter Walk), and over it nine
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
        "Cable Reel", "Gas Bottle", "Tyres", "Toolbox", "Bucket", "Sacks", "Jerry Can", "Present", "Filing Cabinet", "Office Chair", "Pallet Jack", "Wrapped Pallet" };
    static readonly float[] RackRows = { -11f, -5f, 1f, 7f, 13f };
    const float RackZ0 = -11.2f, Bay = 2.8f; const int Bays = 7;
    static readonly float[] RackLevels = { F, F + 2.3f, F + 4.5f, F + 6.7f, F + 8.9f };

    // colours as they should look (vertex colours are read as linear)
    static Color C(float r, float g, float b) => Kit.Dry(new Color(r, g, b).linear);      // indoors
    static Color S(float r, float g, float b) => new Color(r, g, b).linear;      // outdoors: takes snow where it faces up
    static Color Lin(float r, float g, float b) => Kit.Dry(new Color(r, g, b).linear);
    static readonly Color Concrete = C(0.6f, 0.6f, 0.58f), ConcreteDark = C(0.4f, 0.4f, 0.39f), Lining = C(0.84f, 0.86f, 0.87f), Upstand = C(0.56f, 0.56f, 0.54f);
    static readonly Color Steel = C(0.3f, 0.34f, 0.38f), SteelLight = C(0.62f, 0.65f, 0.68f), Galv = C(0.7f, 0.72f, 0.74f);
    static readonly Color Upright = C(0.13f, 0.3f, 0.62f), RackBeam = C(0.96f, 0.46f, 0.08f), WireDeck = C(0.55f, 0.57f, 0.6f);
    static readonly Color Yellow = C(0.98f, 0.78f, 0.08f), Black = C(0.07f, 0.07f, 0.08f), White = C(0.93f, 0.93f, 0.92f), Red = C(0.78f, 0.1f, 0.08f), Green = C(0.12f, 0.55f, 0.25f);
    static readonly Color Grating = C(0.44f, 0.47f, 0.5f), Mezz = C(0.5f, 0.53f, 0.55f), WallPaint = C(0.88f, 0.86f, 0.8f), Wood = C(0.62f, 0.47f, 0.3f), BoothBlue = C(0.18f, 0.32f, 0.6f);

    enum M { In, Room, Things, Glow }
    PuzzleBuilder b;
    System.Random random;
    Material matShell, matIn, matRoom, matThings, matGlow;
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
        cells.Clear(); roofs.Clear(); count.Clear(); geo.Clear(); decoyBoxes.Clear(); shelves.Clear(); lightNo = 0; decoys = 0;
        shell = new MeshBuilder(); solid = new MeshBuilder(); clear = new MeshBuilder(); plinth = new MeshBuilder();
        b.ClearGround(60f, 62f, 0f, 2f);
        b.DebugTeleport(0f, HD + 6f, F + 0.5f);
        matShell = IsleKit.Snowy(b);
        Material Indoor(string name, Color room, float level) => b.ShaderMaterial("BWM/Picture", name, m =>
        {
            m.SetFloat("_Indoor", 1f); m.SetColor("_RoomColor", room); m.SetFloat("_RoomLevel", level);
            m.SetVector("_RoomDir", new Vector4(0.2f, 1f, 0.35f, 0f)); m.SetFloat("_Shine", 0.05f);
        });
        matIn = Indoor("Warehouse Inside", new Color(0.98f, 0.97f, 0.95f), 0.58f);
        matRoom = Indoor("Warehouse Rooms", new Color(1f, 0.88f, 0.72f), 0.66f);
        matThings = Indoor("Hunt Things", new Color(0.98f, 0.97f, 0.95f), 0.58f);
        matGlow = b.ShaderMaterial("BWM/FairyLight", "Hunt Lamp Glow", m => { m.SetFloat("_Twinkle", 0.02f); m.SetFloat("_Glow", 2.6f); m.SetFloat("_Speed", 1f); });

        // the decks first, so what stands under them is shaded
        roofs.Add((-HW, HW, -HD, -14f, L1)); roofs.Add((-HW, -17f, -14f, 10f, L1));
        roofs.Add((-HW, HW, -HD, -18f, L2)); roofs.Add((-HW, -17f, -18f, 10f, L2));

        Ground();
        Outside();
        Steelwork();
        Racking();
        Mezzanines();
        Ways();
        Rooms();
        FrontZone();
        Services();
        Lamps();
        Christmas();
        Booth();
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

    // a little darker under a deck (the room's light comes from above)
    Color Dim(Color c, Vector3 at)
    {
        foreach (var r in roofs)
            if (at.x > r.x0 && at.x < r.x1 && at.z > r.z0 && at.z < r.z1 && at.y < r.y - 0.5f) return new Color(c.r * 0.78f, c.g * 0.78f, c.b * 0.8f, c.a);
        return c;
    }

    void Box(M m, float x, float y, float z, float sx, float sy, float sz, Color c, float yaw = 0f)
    {
        var foot = new Vector3(x, y, z);
        Kit.AddBox(Cell(m, foot), foot, new Vector3(sx, sy, sz), m == M.Things || m == M.Glow ? c : Dim(c, foot + Vector3.up * (sy * 0.5f)), yaw);
    }
    void Solid(float x, float y, float z, float sx, float sy, float sz, float yaw = 0f) => Kit.AddBox(solid, new Vector3(x, y, z), new Vector3(sx, sy, sz), Color.white, yaw);
    void Both(M m, float x, float y, float z, float sx, float sy, float sz, Color c, float yaw = 0f) { Box(m, x, y, z, sx, sy, sz, c, yaw); Solid(x, y, z, sx, sy, sz, yaw); }
    void ShellBox(float x, float y, float z, float sx, float sy, float sz, Color c, float yaw = 0f) => Kit.AddBox(shell, new Vector3(x, y, z), new Vector3(sx, sy, sz), c, yaw);
    void Glow(float x, float y, float z, float sx, float sy, float sz, Color c, float yaw = 0f) => Kit.AddGlow(Cell(M.Glow, new Vector3(x, y, z)), new Vector3(x, y, z), new Vector3(sx, sy, sz), yaw, c, (float)random.NextDouble() * 6f);
    void Line(M m, Vector3 a, Vector3 c0, float w, float d, Color c) => Beam(Cell(m, (a + c0) * 0.5f), a, c0, w, d, m == M.Things ? c : Dim(c, (a + c0) * 0.5f));

    // A mesh from a builder with its corners shared where position, normal, colour and texture place agree: the builder
    // gives every triangle its own three, which for flat faces is a third more than they need.
    static Mesh Welded(MeshBuilder mb)
    {
        Mesh m = mb.ToMesh();
        Vector3[] v = m.vertices, n = m.normals; Color[] c = m.colors; Vector2[] uv = m.uv; int[] t = m.triangles;
        var map = new Dictionary<(int, int, int, int, int, int, int, int, int, int, int), int>();
        var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nc = new List<Color>(); var nu = new List<Vector2>();
        var remap = new int[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            var key = (Mathf.RoundToInt(v[i].x * 2000f), Mathf.RoundToInt(v[i].y * 2000f), Mathf.RoundToInt(v[i].z * 2000f), Mathf.RoundToInt(n[i].x * 500f), Mathf.RoundToInt(n[i].y * 500f), Mathf.RoundToInt(n[i].z * 500f),
                Mathf.RoundToInt(c[i].r * 1000f), Mathf.RoundToInt(c[i].g * 1000f), Mathf.RoundToInt(c[i].b * 1000f), Mathf.RoundToInt(uv[i].x * 100f), Mathf.RoundToInt(uv[i].y * 100f));
            if (!map.TryGetValue(key, out int j)) { j = nv.Count; map[key] = j; nv.Add(v[i]); nn.Add(n[i]); nc.Add(c[i]); nu.Add(uv[i]); }
            remap[i] = j;
        }
        for (int i = 0; i < t.Length; i++) t[i] = remap[t[i]];
        m.Clear();
        m.indexFormat = nv.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        m.SetVertices(nv); m.SetNormals(nn); m.SetColors(nc); m.SetUVs(0, nu); m.SetTriangles(t, 0);
        m.RecalculateBounds();
        return m;
    }

    // an upright band round something round (its outside only: a hoop, a label)
    static void Band(MeshBuilder mb, Vector3 foot, float r, float h, Color c, int seg = 12) => Frustum(mb, foot, r, r, h, c, seg, false, false);

    // a six-faced solid from its four lower and four upper corners, in AddBox's order (so its faces wind the same way)
    static void Hexa(MeshBuilder mb, Vector3[] lo, Vector3[] hi, Color c)
    {
        for (int i = 0; i < 4; i++) mb.Quad(lo[i], lo[(i + 1) % 4], hi[(i + 1) % 4], hi[i], c);
        mb.Tri(hi[0], hi[3], hi[2], c); mb.Tri(hi[0], hi[2], hi[1], c);
        mb.Tri(lo[0], lo[1], lo[2], c); mb.Tri(lo[0], lo[2], lo[3], c);
    }

    // a bar from a to b, w across and d deep (its middle on the line)
    static void Beam(MeshBuilder mb, Vector3 a, Vector3 b, float w, float d, Color c)
    {
        Vector3 dir = (b - a).normalized;
        Vector3 side = Vector3.Cross(Vector3.up, dir);
        if (side.sqrMagnitude < 1e-6f) side = Vector3.right; else side.Normalize();
        Vector3 up = Vector3.Cross(dir, side);
        Vector3 s = side * (w * 0.5f), u = up * (d * 0.5f);
        Hexa(mb, new[] { a - s - u, a + s - u, b + s - u, b - s - u }, new[] { a - s + u, a + s + u, b + s + u, b - s + u }, c);
    }

    // a sloping slab: its top from a to b (the middle of each end), w wide, t thick
    static void Ramp(MeshBuilder mb, Vector3 a, Vector3 b, float w, float t, Color c)
    {
        Vector3 flat = b - a; flat.y = 0f;
        Vector3 s = Vector3.Cross(Vector3.up, flat.normalized) * (w * 0.5f), dn = Vector3.down * t;
        Hexa(mb, new[] { a - s + dn, a + s + dn, b + s + dn, b - s + dn }, new[] { a - s, a + s, b + s, b - s }, c);
    }

    // a round bar from a to b
    static void Tube(MeshBuilder mb, Vector3 a, Vector3 b, float r, Color c, int seg = 10, bool caps = true)
    {
        Vector3 d = (b - a).normalized;
        Vector3 x = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized, y = Vector3.Cross(d, x);
        for (int i = 0; i < seg; i++)
        {
            float a0 = 2f * Mathf.PI * i / seg, a1 = 2f * Mathf.PI * (i + 1) / seg;
            Vector3 r0 = (x * Mathf.Cos(a0) + y * Mathf.Sin(a0)) * r, r1 = (x * Mathf.Cos(a1) + y * Mathf.Sin(a1)) * r;
            mb.Quad(a + r0, b + r0, b + r1, a + r1, c);
            if (caps) { mb.Tri(b, b + r0, b + r1, c); mb.Tri(a, a + r1, a + r0, c); }
        }
    }

    // an upright round thing narrowing from r0 at its foot to r1 at h
    static void Frustum(MeshBuilder mb, Vector3 foot, float r0, float r1, float h, Color c, int seg = 16, bool top = true, bool bottom = false)
    {
        Vector3 up = foot + Vector3.up * h;
        for (int i = 0; i < seg; i++)
        {
            float a0 = 2f * Mathf.PI * i / seg, a1 = 2f * Mathf.PI * (i + 1) / seg;
            var u0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)); var u1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            mb.Quad(foot + u0 * r0, foot + u1 * r0, up + u1 * r1, up + u0 * r1, c);
            if (top) mb.Tri(up, up + u1 * r1, up + u0 * r1, c);
            if (bottom) mb.Tri(foot, foot + u0 * r0, foot + u1 * r0, c);
        }
    }

    // an upright ring (a tyre, a hoop): outer radius ro, inner ri
    static void Ring(MeshBuilder mb, Vector3 foot, float ro, float ri, float h, Color c, int seg = 18)
    {
        Vector3 up = foot + Vector3.up * h;
        for (int i = 0; i < seg; i++)
        {
            float a0 = 2f * Mathf.PI * i / seg, a1 = 2f * Mathf.PI * (i + 1) / seg;
            var u0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)); var u1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            mb.Quad(foot + u0 * ro, foot + u1 * ro, up + u1 * ro, up + u0 * ro, c);
            mb.Quad(foot + u1 * ri, foot + u0 * ri, up + u0 * ri, up + u1 * ri, c);
            mb.Tri(up + u0 * ri, up + u1 * ro, up + u0 * ro, c); mb.Tri(up + u0 * ri, up + u1 * ri, up + u1 * ro, c);
            mb.Tri(foot + u0 * ri, foot + u0 * ro, foot + u1 * ro, c); mb.Tri(foot + u0 * ri, foot + u1 * ro, foot + u1 * ri, c);
        }
    }

    void Paint(float x0, float z0, float x1, float z1, float w, Color c, float lift = 0.006f)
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

    // a railing along a level edge from a to b (a.y the floor's top): yellow posts, rails and toe board you see, and a
    // 1.7 m wall you cannot see that keeps players from hopping over (and that the seeker's guess looks through)
    void Rail(Vector3 a, Vector3 c0)
    {
        float len = (c0 - a).magnitude;
        if (len < 0.2f) return;
        int pieces = Mathf.Max(1, Mathf.CeilToInt(len / 6f));
        for (int p = 0; p < pieces; p++)
        {
            Vector3 pa = Vector3.Lerp(a, c0, p / (float)pieces), pb = Vector3.Lerp(a, c0, (p + 1f) / pieces);
            Line(M.In, pa + Vector3.up * 1.1f, pb + Vector3.up * 1.1f, 0.055f, 0.055f, Yellow);
            Line(M.In, pa + Vector3.up * 0.55f, pb + Vector3.up * 0.55f, 0.04f, 0.04f, Yellow);
            Line(M.In, pa + Vector3.up * 0.08f, pb + Vector3.up * 0.08f, 0.02f, 0.15f, Yellow);
        }
        int posts = Mathf.Max(2, Mathf.CeilToInt(len / 1.5f) + 1);
        for (int p = 0; p < posts; p++) { Vector3 at = Vector3.Lerp(a, c0, p / (posts - 1f)); Box(M.In, at.x, at.y, at.z, 0.06f, 1.12f, 0.06f, Yellow); }
        Beam(clear, a + Vector3.up * 0.85f, c0 + Vector3.up * 0.85f, 0.08f, 1.7f, Color.white);
    }

    // ...and along a slope (a ramp's side, a stair's)
    void SlopeRail(Vector3 a, Vector3 c0)
    {
        Vector3 flat = c0 - a; flat.y = 0f;
        int pieces = Mathf.Max(1, Mathf.CeilToInt(flat.magnitude / 6f));
        for (int p = 0; p < pieces; p++)
        {
            Vector3 pa = Vector3.Lerp(a, c0, p / (float)pieces), pb = Vector3.Lerp(a, c0, (p + 1f) / pieces);
            Line(M.In, pa + Vector3.up * 1.0f, pb + Vector3.up * 1.0f, 0.05f, 0.05f, Yellow);
            Line(M.In, pa + Vector3.up * 0.5f, pb + Vector3.up * 0.5f, 0.04f, 0.04f, Yellow);
        }
        int posts = Mathf.Max(2, Mathf.CeilToInt(flat.magnitude / 1.6f) + 1);
        for (int p = 0; p < posts; p++) { Vector3 at = Vector3.Lerp(a, c0, p / (posts - 1f)); Box(M.In, at.x, at.y - 0.1f, at.z, 0.05f, 1.12f, 0.05f, Yellow); }
        Beam(clear, a + Vector3.up * 0.85f, c0 + Vector3.up * 0.85f, 0.08f, 1.7f, Color.white);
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
    void Deck(float x0, float x1, float z0, float z1, float y, Color c, bool joists = true)
    {
        for (float x = x0; x < x1 - 0.01f; x += 6.5f)
            for (float z = z0; z < z1 - 0.01f; z += 6.25f)
            {
                float xe = Mathf.Min(x + 6.5f, x1), ze = Mathf.Min(z + 6.25f, z1);
                Box(M.In, (x + xe) / 2f, y - 0.14f, (z + ze) / 2f, xe - x, 0.14f, ze - z, c);
                if (!joists) continue;
                for (float jx = x + 0.75f; jx < xe; jx += 1.5f) Box(M.In, jx, y - 0.4f, (z + ze) / 2f, 0.1f, 0.26f, ze - z - 0.05f, Steel);
            }
        Solid((x0 + x1) / 2f, y - 0.3f, (z0 + z1) / 2f, x1 - x0, 0.3f, z1 - z0);
    }

    // (powers measured in the game, 2026-12-10: four times these made everything within a few metres of a lamp white)
    void Lamp(float x, float y, float z, string what) => b.Empty("Room Light Warehouse " + (lightNo++) + " " + what, x, z, y, false);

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
        // yellow lines round the racking and across the front, the green walkway from the doorway to the stair
        float rx0 = RackRows[0] - 2.4f, rx1 = RackRows[RackRows.Length - 1] + 2.4f, rz0 = RackZ0 - 1.2f, rz1 = RackZ0 + Bays * Bay + 1.2f;
        Paint(rx0, rz0, rx1, rz0, 0.1f, Yellow); Paint(rx0, rz1, rx1, rz1, 0.1f, Yellow);
        Paint(rx0, rz0, rx0, rz1, 0.1f, Yellow); Paint(rx1, rz0, rx1, rz1, 0.1f, Yellow);
        Paint(-15f, 11.4f, 19.5f, 11.4f, 0.1f, Yellow, 0.007f);
        foreach (float off in new[] { -0.55f, 0.55f })
        {
            Paint(-3.8f + off, HD - 0.4f, -3.8f + off, 12.6f + off, 0.08f, Green, 0.008f);
            Paint(-3.8f + off, 12.6f + off, -15.4f, 12.6f + off, 0.08f, Green, 0.008f);
        }
        for (float z = 12.9f; z < 24f; z += 1.2f) Paint(-4.3f, z, -3.3f, z, 0.25f, Green, 0.008f);
        // the docks' bays (white) and the hatched ground at the ramp's foot (yellow and black)
        foreach (float dx in new[] { -20f, -12f })
        {
            Paint(dx - 1.7f, 12.2f, dx - 1.7f, HD - 0.5f, 0.08f, White, 0.007f); Paint(dx + 1.7f, 12.2f, dx + 1.7f, HD - 0.5f, 0.08f, White, 0.007f);
            Paint(dx - 1.7f, 12.2f, dx + 1.7f, 12.2f, 0.08f, White, 0.007f);
        }
        Box(M.In, 23f, F, 13.4f, 5f, 0.005f, 2.6f, Black);
        for (float x = 20.8f; x < 25.6f; x += 0.7f) Box(M.In, x, F, 13.4f, 0.22f, 0.007f, 2.9f, Yellow, 35f);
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
        foreach (int s2 in new[] { -1, 1 }) Beam(shell, new Vector3(s2 * (DoorHalf + 0.8f), F + DoorTop + 0.85f, HD + 3.5f), new Vector3(s2 * (DoorHalf + 0.8f), F + DoorTop + 3.4f, HD + 0.2f), 0.08f, 0.08f, trim);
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
            Lamp(x, y - 0.4f, HD + 1.2f, "Night FFD8A0 9.0 3.5");
        }
        IsleKit.PaintedWords(b, "Prop Hunt Board", "PropHunt", 0f, HD + 0.2f, 0f, 9f, F + DoorTop + 1.5f, 2.6f, false);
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
                    Ramp(Cell(M.In, (qa + qb) / 2f), qa, qb, 1.3f, 0.02f, C(0.95f, 0.97f, 1f));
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
                for (float y = F + 1.2f; y < top - 0.01f; y += 5f) Box(M.In, x, y, z, 0.03f, Mathf.Min(5f, top - y), 6.24f, y > F + 15f && y < F + 18.3f ? C(0.92f, 0.96f, 0.98f) : Lining);
                Box(M.In, x - sx * 0.02f, F + 15.6f, z, 0.02f, 2.6f, 6.2f, C(0.95f, 0.98f, 1f));      // the band of light panels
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
    void LinePanel(float x0, float x1, float y0, float y1, float z, Color col, (float o0, float o1, float oh)[] ops)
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

    // ---------------------------------------------------------------- racking

    void Racking()
    {
        float z1 = RackZ0 + Bays * Bay;
        foreach (float x0 in RackRows)
        {
            foreach (int side in new[] { -1, 1 })
            {
                float xf = x0 + side * 1.1f, xb = x0 + side * 0.1f, xm = x0 + side * 0.6f;
                for (int k = 0; k <= Bays; k++)
                {
                    float z = RackZ0 + k * Bay;
                    foreach (float x in new[] { xf, xb })
                    {
                        Box(M.In, x, F, z, 0.09f, 4.8f, 0.08f, Upright); Box(M.In, x, F + 4.8f, z, 0.09f, 4.8f, 0.08f, Upright);
                        Box(M.In, x, F, z, 0.2f, 0.02f, 0.16f, Upright);
                        Solid(x, F, z, 0.09f, 9.6f, 0.08f);
                    }
                    for (float y = F + 0.3f; y < F + 9.3f; y += 1.8f) Line(M.In, new Vector3(xf, y, z), new Vector3(xb, y + 1.8f, z), 0.03f, 0.03f, Upright);
                    foreach (float y in new[] { F + 0.3f, F + 9.3f }) Line(M.In, new Vector3(xf, y, z), new Vector3(xb, y, z), 0.03f, 0.03f, Upright);
                }
                for (int li = 1; li < RackLevels.Length; li++)
                {
                    float y = RackLevels[li];
                    for (int k = 0; k < Bays; k++)
                    {
                        float zc = RackZ0 + (k + 0.5f) * Bay;
                        foreach (float x in new[] { xf, xb }) Box(M.In, x, y - 0.13f, zc, 0.06f, 0.13f, Bay - 0.08f, RackBeam);
                        Box(M.In, xm, y - 0.03f, zc, 0.98f, 0.03f, Bay - 0.1f, WireDeck);
                        Box(M.In, xf + side * 0.04f, y - 0.11f, zc - 0.7f, 0.01f, 0.08f, 0.16f, White);      // a location label
                    }
                    Solid(xm, y - 0.13f, (RackZ0 + z1) / 2f, 1.1f, 0.13f, z1 - RackZ0);
                }
                // the top: plastic totes in their cages, one a bay
                for (int k = 0; k < Bays; k++) Tote(xm, RackLevels[4], RackZ0 + (k + 0.5f) * Bay);
            }
            // row spacers and the guards at both ends
            for (int k = 0; k <= Bays; k++) for (float y = F + 2f; y < F + 9f; y += 3f) Box(M.In, x0, y, RackZ0 + k * Bay, 0.24f, 0.04f, 0.04f, Upright);
            foreach (float z in new[] { RackZ0 - 0.3f, z1 + 0.3f })
            {
                Both(M.In, x0, F, z, 2.5f, 0.4f, 0.16f, Yellow);
                for (float x = x0 - 1.1f; x < x0 + 1.2f; x += 0.55f) Box(M.In, x, F + 0.1f, z + (z > 0f ? 0.081f : -0.081f), 0.25f, 0.2f, 0.004f, Black);
                Box(M.In, x0, F + 9.75f, z, 2.3f, 0.7f, 0.05f, new[] { Red, Green, BoothBlue, Yellow, C(0.55f, 0.2f, 0.6f) }[System.Array.IndexOf(RackRows, x0)]);      // the aisle's colour, high up
            }
        }
    }

    void Tote(float x, float y, float z)
    {
        Box(M.In, x, y, z, 0.98f, 0.13f, 1.18f, C(0.3f, 0.3f, 0.32f));
        Box(M.In, x, y + 0.13f, z, 0.9f, 0.95f, 1.1f, C(0.9f, 0.91f, 0.86f));
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 }) Box(M.In, x + sx * 0.47f, y + 0.13f, z + sz * 0.57f, 0.03f, 1.0f, 0.03f, Galv);
        foreach (float h in new[] { 0.45f, 0.8f, 1.12f })
        {
            foreach (int sx in new[] { -1, 1 }) Box(M.In, x + sx * 0.47f, y + h, z, 0.025f, 0.025f, 1.16f, Galv);
            foreach (int sz in new[] { -1, 1 }) Box(M.In, x, y + h, z + sz * 0.57f, 0.96f, 0.025f, 0.025f, Galv);
        }
        Box(M.In, x, y + 1.08f, z, 0.24f, 0.05f, 0.24f, C(0.2f, 0.4f, 0.75f));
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
        // the decks' edges: railings
        Rail(new Vector3(-17f, L1, -13.95f), new Vector3(20.4f, L1, -13.95f));
        Rail(new Vector3(-17.05f, L1, -13.9f), new Vector3(-17.05f, L1, -3.65f));
        Rail(new Vector3(-17.05f, L1, -1.85f), new Vector3(-17.05f, L1, 9.95f));
        Rail(new Vector3(-25.7f, L1, 9.95f), new Vector3(-17.05f, L1, 9.95f));
        Rail(new Vector3(-17f, L2, -17.95f), new Vector3(-14.55f, L2, -17.95f));
        Rail(new Vector3(-12.85f, L2, -17.95f), new Vector3(24.15f, L2, -17.95f));
        Rail(new Vector3(-17.05f, L2, -17.9f), new Vector3(-17.05f, L2, 9.95f));
        Rail(new Vector3(-25.7f, L2, 9.95f), new Vector3(-17.05f, L2, 9.95f));
        // edge plates along the open edges (the decks' ends seen from below)
        Box(M.In, 1.7f, L1 - 0.45f, -14.0f, 37.4f, 0.45f, 0.05f, Yellow);
        Box(M.In, -17.0f, L1 - 0.45f, -2f, 0.05f, 0.45f, 24f, Yellow);
        Box(M.In, 4.5f, L2 - 0.45f, -18.0f, 43f, 0.45f, 0.05f, Yellow);
        Box(M.In, -17.0f, L2 - 0.45f, -4f, 0.05f, 0.45f, 28f, Yellow);
    }

    void Column(float x, float z, float y0, float y1)
    {
        Box(M.In, x, y0, z, 0.3f, y1 - y0, 0.3f, SteelLight);
        Box(M.In, x, y0, z, 0.5f, 0.03f, 0.5f, Steel);
        Solid(x, y0, z, 0.3f, y1 - y0, 0.3f);
        if (y0 < F + 0.1f) for (int i = 0; i < 4; i++) Box(M.In, x, y0 + i * 0.3f, z, 0.34f, 0.15f, 0.34f, i % 2 == 0 ? Yellow : Black);
    }

    void Ways()
    {
        // the ramp up the right wall to the back mezzanine (11 degrees), on columns, railed on its open side
        Vector3 ra = new Vector3(23f, F, 12f), rb = new Vector3(23f, L1, -14f);
        for (int i = 0; i < 4; i++)
        {
            Vector3 pa = Vector3.Lerp(ra, rb, i / 4f), pb = Vector3.Lerp(ra, rb, (i + 1) / 4f);
            Ramp(Cell(M.In, (pa + pb) / 2f), pa, pb, 5f, 0.3f, Concrete);
            Ramp(Cell(M.In, (pa + pb) / 2f), pa + new Vector3(-2.42f, 0.006f, 0f), pb + new Vector3(-2.42f, 0.006f, 0f), 0.14f, 0.01f, Yellow);
            Line(M.In, pa + new Vector3(-2.45f, -0.45f, 0f), pb + new Vector3(-2.45f, -0.45f, 0f), 0.12f, 0.35f, Steel);
        }
        for (float z = 11.2f; z > -13.5f; z -= 0.9f)
        {
            float h = Mathf.Lerp(F, L1, (12f - z) / 26f);
            Box(M.In, 23.2f, h - 0.012f, z, 4.4f, 0.02f, 0.07f, ConcreteDark);
        }
        Ramp(solid, ra + new Vector3(0f, 0f, 0.3f), rb, 5f, 0.35f, Color.white);
        foreach (float z in new[] { -9f, -3f, 3f })
        {
            float h = Mathf.Lerp(F, L1, (12f - z) / 26f);
            foreach (float x in new[] { 20.75f, 25.25f }) { Box(M.In, x, F, z, 0.2f, h - 0.3f - F, 0.2f, SteelLight); Solid(x, F, z, 0.2f, h - 0.3f - F, 0.2f); }
        }
        SlopeRail(new Vector3(20.5f, F + 0.06f, 11.6f), new Vector3(20.5f, L1, -13.95f));

        // the stairs: floor to L1 by the side block, L1 to L2 on the back mezzanine, L2 to L3 up the right wall, L3 to L2 over the side block
        Stair(new Vector3(-16.2f, F, 12f), new Vector3(-16.2f, L1, 12f - Run), 1.4f);
        Deck(-17f, -15.5f, -3.65f, 12f - Run, L1, Mezz, false);
        Rail(new Vector3(-17f, L1, -3.6f), new Vector3(-15.45f, L1, -3.6f));
        Rail(new Vector3(-15.45f, L1, -3.6f), new Vector3(-15.45f, L1, 12f - Run));
        Column(-15.6f, -3.45f, F, L1 - 0.3f);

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
        Box(M.Room, -21.6f, F, 6.5f, 8.2f, 0.01f, 6.9f, C(0.72f, 0.66f, 0.56f));
        Both(M.Room, -21.5f, F, 6.3f, 2.4f, 0.74f, 1.0f, C(0.85f, 0.83f, 0.78f));
        foreach (float x in new[] { -22.4f, -20.6f }) Box(M.Room, x, F, 6.3f, 0.06f, 0.72f, 0.06f, Steel);
        Both(M.Room, -25.35f, F, 6.5f, 0.6f, 0.92f, 4.2f, C(0.55f, 0.42f, 0.3f));      // the counter
        Box(M.Room, -25.35f, F + 0.92f, 6.5f, 0.64f, 0.04f, 4.24f, C(0.82f, 0.8f, 0.76f));
        Box(M.Room, -25.4f, F + 0.95f, 5.4f, 0.4f, 0.3f, 0.5f, C(0.85f, 0.85f, 0.85f));      // the microwave
        Box(M.Room, -25.4f, F + 0.95f, 7.2f, 0.2f, 0.25f, 0.18f, C(0.15f, 0.15f, 0.15f));      // a kettle
        Box(M.Room, -25.6f, F + 1.5f, 6.5f, 0.3f, 0.7f, 4.2f, C(0.6f, 0.46f, 0.32f));        // cupboards
        Both(M.Room, -25.35f, F, 3.6f, 0.7f, 1.85f, 0.7f, C(0.88f, 0.88f, 0.9f));      // the fridge
        foreach (float x in new[] { -19.3f, -18.3f })
        {
            Both(M.Room, x, F, 9.4f, 0.9f, 1.85f, 0.8f, x < -19f ? C(0.75f, 0.12f, 0.12f) : C(0.15f, 0.3f, 0.65f));      // vending machines
            Glow(x - 0.1f, F + 0.9f, 9.0f - 0.01f, 0.5f, 0.75f, 0.02f, new Color(0.9f, 0.95f, 1f));
        }
        Both(M.Room, -24.5f, F, 9.6f, 0.35f, 1.0f, 0.35f, C(0.9f, 0.9f, 0.92f));
        Tube(Cell(M.Room, new Vector3(-24.5f, F + 1.2f, 9.6f)), new Vector3(-24.5f, F + 1.0f, 9.6f), new Vector3(-24.5f, F + 1.45f, 9.6f), 0.13f, C(0.55f, 0.75f, 0.95f), 12);
        Box(M.Room, -21.5f, F + 1.3f, 3.08f, 2.2f, 1.1f, 0.04f, C(0.62f, 0.45f, 0.28f));      // the notice board
        for (int i = 0; i < 9; i++) Box(M.Room, -22.4f + (i % 3) * 0.75f, F + 1.45f + (i / 3) * 0.32f, 3.11f, 0.28f, 0.22f, 0.01f, new[] { White, C(1f, 0.95f, 0.6f), C(0.75f, 0.9f, 1f) }[i % 3]);
        Tube(Cell(M.Room, new Vector3(-17.6f, F + 3.2f, 7f)), new Vector3(-17.58f, F + 3.2f, 7f), new Vector3(-17.62f, F + 3.2f, 7f), 0.22f, White, 16);      // a clock
        Glow(-21.6f, wallTop - 0.08f, 6.5f, 1.2f, 0.04f, 0.6f, new Color(1f, 0.92f, 0.8f));
        Lamp(-21.6f, wallTop - 0.5f, 6.5f, "FFD8A8 6.5 1.1");

        // the lockers (z -5..3): lockers along the back wall and the cross wall, a bench
        for (float z = -4.6f; z < 2.6f; z += 0.42f) Locker(-25.5f, z, 90f);
        for (float x = -24.6f; x < -18.4f; x += 0.42f) Locker(x, 2.6f, 180f);
        Both(M.Room, -21.5f, F, -1f, 3f, 0.45f, 0.4f, Wood);
        Glow(-21.6f, wallTop - 0.08f, -1f, 1.2f, 0.04f, 0.4f, new Color(0.95f, 0.97f, 1f));
        Lamp(-21.6f, wallTop - 0.5f, -1f, "cold 6.5 1.0");

        // the tool cage (z -14..-5): shelving, a bench with a vice, a pegboard
        foreach (float z in new[] { -12.7f, -10.3f, -7.9f }) Shelving(-25.4f, z, F, 90f, 2.2f, M.In);
        Both(M.In, -20.5f, F, -13.5f, 3f, 0.9f, 0.8f, Wood);
        Box(M.In, -19.6f, F + 0.9f, -13.5f, 0.2f, 0.2f, 0.25f, Steel);
        Box(M.In, -20.5f, F + 1.2f, -13.92f, 2.8f, 1.2f, 0.03f, C(0.7f, 0.58f, 0.4f));
        for (int i = 0; i < 12; i++) Box(M.In, -21.7f + (i % 6) * 0.45f, F + 1.4f + (i / 6) * 0.5f, -13.89f, 0.05f, 0.3f, 0.03f, i % 3 == 0 ? Red : Steel);
        Lamp(-21.5f, wallTop - 0.5f, -9.5f, "cold 7.0 1.0");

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
        Box(M.Room, -22.65f, L1, 5.45f, 6.3f, 0.01f, 8.9f, C(0.32f, 0.36f, 0.45f));      // carpet
        foreach (float z in new[] { 3.2f, 5.6f, 8f })
        {
            Both(M.Room, -22.2f, L1, z, 0.8f, 0.74f, 1.6f, C(0.78f, 0.7f, 0.55f));
            Box(M.Room, -22.45f, L1 + 0.74f, z, 0.04f, 0.36f, 0.55f, C(0.1f, 0.1f, 0.12f));      // a screen
            Glow(-22.42f, L1 + 0.8f, z, 0.005f, 0.27f, 0.48f, new Color(0.55f, 0.75f, 1f));
            Box(M.Room, -22.0f, L1 + 0.74f, z, 0.15f, 0.02f, 0.45f, C(0.2f, 0.2f, 0.22f));
        }
        Box(M.Room, -25.75f, L1 + 1.0f, 5.5f, 0.03f, 1.2f, 2.4f, White);      // a whiteboard
        Box(M.Room, -25.72f, L1 + 1.6f, 5.0f, 0.01f, 0.05f, 0.9f, C(0.2f, 0.4f, 0.85f));
        foreach (float px in new[] { -24.2f, -21f }) { Frustum(Cell(M.Room, new Vector3(px, L1, 1.5f)), new Vector3(px, L1, 1.5f), 0.2f, 0.25f, 0.45f, C(0.6f, 0.35f, 0.2f), 12); for (int i = 0; i < 6; i++) Box(M.Room, px + Mathf.Cos(i) * 0.15f, L1 + 0.45f, 1.5f + Mathf.Sin(i) * 0.15f, 0.12f, 0.6f + (i % 3) * 0.2f, 0.12f, C(0.15f, 0.45f, 0.2f), i * 30f); }
        foreach (float z in new[] { 3.5f, 7.5f }) { Glow(-22.65f, L2 - 0.5f, z, 1.4f, 0.04f, 0.7f, new Color(1f, 0.94f, 0.82f)); Lamp(-22.65f, L2 - 0.9f, z, "FFD8A8 7.0 1.1"); }
        // the open part of the first floor: archive shelving and a copier
        for (float z = -13.4f; z < 0f; z += 2.6f) Shelving(-25.4f, z, L1, 90f, 2.4f, M.In);
        // the back tier's archive shelving along the back wall
        for (float x = -24f; x < 22f; x += 2.6f) if (x < -1f || x > 3f) Shelving(x, -24.4f, L2, 0f, 2.2f, M.In);
        Both(M.In, -24.9f, L1, 0.1f, 0.9f, 1.1f, 0.7f, C(0.85f, 0.85f, 0.83f));      // a copier
        Lamp(-21.5f, L2 - 0.9f, -7f, "cold 8.0 1.2");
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
        Color wire = C(0.55f, 0.58f, 0.6f), post = C(0.25f, 0.4f, 0.3f);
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
        for (int i = 0; i < 3; i++) Kit.AddBox(Cell(M.Room, at), at + front + Vector3.up * (1.45f + i * 0.06f), new Vector3(0.24f, 0.015f, 0.01f), C(0.2f, 0.28f, 0.4f), yaw);
        Kit.AddBox(Cell(M.Room, at), at + front + q * new Vector3(0.14f, 0f, 0f) + Vector3.up * 1.0f, new Vector3(0.03f, 0.12f, 0.02f), Steel, yaw);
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
        Both(M.In, 0f, F + DoorTop + 0.1f, HD - 0.7f, 2f * DoorHalf + 0.8f, 0.85f, 0.85f, C(0.66f, 0.69f, 0.72f));
        foreach (int s in new[] { -1, 1 })
        {
            Box(M.In, s * (DoorHalf + 0.1f), F, HD - 0.4f, 0.16f, DoorTop, 0.2f, Steel);
            for (int i = 0; i < 6; i++) Box(M.In, s * (DoorHalf + 0.3f), F + i * 0.25f, HD - 0.32f, 0.22f, 0.25f, 0.22f, i % 2 == 0 ? Yellow : Black);
        }
        // the docks: levellers in the floor, a control box and lights beside each shutter
        foreach (float dx in new[] { -20f, -12f })
        {
            Box(M.In, dx, F, HD - 1.6f, 2.4f, 0.02f, 2.7f, SteelLight);
            Box(M.In, dx, F, HD - 2.96f, 2.4f, 0.025f, 0.08f, Yellow);
            Both(M.In, dx + 2.25f, F + 1f, HD - 0.4f, 0.4f, 0.55f, 0.25f, C(0.62f, 0.64f, 0.66f));
            foreach (float y in new[] { 1.4f, 1.2f }) Glow(dx + 2.15f, F + y, HD - 0.53f, 0.07f, 0.07f, 0.01f, y > 1.3f ? new Color(1f, 0.15f, 0.1f) : new Color(0.2f, 1f, 0.3f));
            Box(M.In, dx - 2.3f, F + 2.4f, HD - 0.4f, 0.35f, 0.7f, 0.2f, Black);
            Glow(dx - 2.3f, F + 2.8f, HD - 0.51f, 0.16f, 0.16f, 0.01f, new Color(1f, 0.15f, 0.1f));
            Glow(dx - 2.3f, F + 2.5f, HD - 0.51f, 0.16f, 0.16f, 0.01f, new Color(0.2f, 1f, 0.3f));
        }
        // packing: two benches with screens and rolls, a roller conveyor
        foreach (float x in new[] { 7.5f, 12f })
        {
            Both(M.In, x, F, 13.4f, 2.6f, 0.9f, 1.0f, C(0.7f, 0.58f, 0.4f));
            foreach (int s in new[] { -1, 1 }) Box(M.In, x + s * 1.2f, F + 0.9f, 13.0f, 0.05f, 1.2f, 0.05f, Steel);
            Box(M.In, x, F + 2.05f, 13.0f, 2.6f, 0.05f, 0.4f, Steel);
            Box(M.In, x - 0.6f, F + 0.9f, 13.2f, 0.45f, 0.32f, 0.04f, Black);
            Glow(x - 0.6f, F + 0.95f, 13.23f, 0.38f, 0.22f, 0.005f, new Color(0.5f, 0.8f, 1f));
            Tube(Cell(M.In, new Vector3(x + 0.5f, F + 2.2f, 13f)), new Vector3(x - 0.3f, F + 2.3f, 13.0f), new Vector3(x + 1.0f, F + 2.3f, 13.0f), 0.12f, C(0.85f, 0.75f, 0.55f), 12);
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
        Frustum(Cell(M.In, new Vector3(14.2f, F, 21.6f)), new Vector3(14.2f, F + 0.1f, 21.6f), 0.8f, 0.8f, 0.04f, C(0.3f, 0.3f, 0.32f), 20);
        Both(M.In, 15.4f, F, 22.6f, 0.3f, 2.6f, 0.3f, C(0.9f, 0.4f, 0.1f));
        Tube(Cell(M.In, new Vector3(15.2f, F + 1.2f, 22.4f)), new Vector3(15.15f, F + 0.9f, 22.4f), new Vector3(15.15f, F + 1.5f, 22.4f), 0.07f, C(0.85f, 0.9f, 0.95f), 10);
    }

    void Forklift(float x, float z, float yaw)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 o = new Vector3(x, F, z);
        Color body = C(0.95f, 0.72f, 0.08f), dark = C(0.12f, 0.12f, 0.13f), mast = C(0.25f, 0.26f, 0.28f);
        MeshBuilder mb = Cell(M.In, o);
        void P(float lx, float ly, float lz, float sx, float sy, float sz, Color c) => Kit.AddBox(mb, o + q * new Vector3(lx, ly, lz), new Vector3(sx, sy, sz), c, yaw);
        P(0f, 0.25f, 0f, 1.1f, 0.75f, 2.0f, body);
        P(0f, 0.25f, -1.05f, 1.1f, 0.85f, 0.45f, mast);      // the counterweight
        P(0f, 1.0f, -0.2f, 0.5f, 0.12f, 0.5f, dark);        // the seat
        P(0f, 1.12f, -0.42f, 0.5f, 0.5f, 0.1f, dark);
        foreach (int s in new[] { -1, 1 })
        {
            P(s * 0.5f, 1.0f, 0.6f, 0.06f, 1.2f, 0.06f, dark);       // the guard's posts
            P(s * 0.5f, 1.0f, -0.75f, 0.06f, 1.2f, 0.06f, dark);
            P(s * 0.35f, 0.05f, 1.15f, 0.12f, 2.9f, 0.12f, mast);    // the mast
            P(s * 0.25f, 0.08f, 1.7f, 0.12f, 0.05f, 1.1f, mast);     // a fork
            P(s * 0.25f, 0.08f, 1.22f, 0.12f, 0.8f, 0.05f, mast);
            Vector3 w = o + q * new Vector3(s * 0.62f, 0.32f, 0.7f), w2 = o + q * new Vector3(s * 0.45f, 0.26f, -0.75f);
            Tube(mb, w, w + q * new Vector3(s * 0.22f, 0f, 0f), 0.32f, dark, 14);
            Tube(mb, w2, w2 + q * new Vector3(s * 0.18f, 0f, 0f), 0.26f, dark, 14);
        }
        P(0f, 2.2f, -0.08f, 1.06f, 0.06f, 1.45f, dark);      // the guard's roof
        P(0f, 0.95f, 1.15f, 0.82f, 0.2f, 0.12f, mast);
        P(0f, 1.15f, 0.42f, 0.06f, 0.4f, 0.06f, dark);       // the steering column
        Kit.AddBox(solid, o + q * new Vector3(0f, 0f, 0.1f), new Vector3(1.4f, 2.25f, 2.6f), Color.white, yaw);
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
                Box(M.In, fx + Mathf.Sin(ar) * 2.2f, y, fz + Mathf.Cos(ar) * 2.2f, 0.26f, 0.03f, 3.7f, C(0.85f, 0.86f, 0.88f), a);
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
        Glow(-1f, F + 2.6f, -HD + 0.42f, 0.7f, 0.25f, 0.04f, new Color(0.2f, 1f, 0.35f));
        Glow(HW - 0.42f, F + 2.6f, -8f, 0.04f, 0.25f, 0.7f, new Color(0.2f, 1f, 0.35f));
        Box(M.In, HW - 0.3f, F, -8f, 0.1f, 2.3f, 1.4f, C(0.15f, 0.5f, 0.25f));      // the side fire door (inside)
        Box(M.In, -1f, F, -HD + 0.3f, 1.4f, 2.3f, 0.1f, C(0.15f, 0.5f, 0.25f));
        foreach (float z in new[] { -15f, 0f, 15f }) foreach (int sx in new[] { -1, 1 }) Box(M.In, sx * (HW - 0.5f), F + 12f, z, 0.5f, 0.7f, 1.4f, C(0.85f, 0.45f, 0.12f));
    }

    // ---------------------------------------------------------------- lamps

    void Lamps()
    {
        // high-bays over the aisles and the front, hung at 13 m
        var bays = new List<(float x, float z)>();
        foreach (float x in new[] { -8f, -2f, 4f, 10f }) foreach (float z in new[] { -9f, -4f, 6f }) bays.Add((x, z));
        foreach (float x in new[] { -14.3f, 16.4f }) foreach (float z in new[] { -6f, 4f }) bays.Add((x, z));
        foreach (float x in new[] { -12f, 0f, 12f }) foreach (float z in new[] { 14.5f, 21f }) bays.Add((x, z));
        float top = F + E;
        foreach (var (x, z) in bays)
        {
            float y = F + 13f, yTop = top + Ridge * (1f - Mathf.Abs(x) / HW) - 0.4f;
            Box(M.In, x, y + 0.35f, z, 0.03f, yTop - y - 0.35f, 0.03f, Steel);
            Frustum(Cell(M.In, new Vector3(x, y, z)), new Vector3(x, y, z), 0.45f, 0.14f, 0.38f, SteelLight, 16, true, false);
            Glow(x, y + 0.01f, z, 0.62f, 0.03f, 0.62f, new Color(1f, 0.98f, 0.92f));
            Lamp(x, y - 0.4f, z, "cold 19.0 8.5");
        }
        // tubes under the decks
        foreach (float x in new[] { -20f, -12f, -4f, 4f, 12f, 20f }) { Glow(x, L1 - 0.6f, -19.6f + 2.6f, 1.4f, 0.05f, 0.12f, new Color(0.95f, 0.98f, 1f)); Lamp(x, L1 - 0.9f, -17f, "cold 9.0 1.5"); }
        foreach (float x in new[] { -18f, -6f, 6f, 18f }) { Glow(x, L2 - 0.6f, -21.5f, 1.4f, 0.05f, 0.12f, new Color(0.95f, 0.98f, 1f)); Lamp(x, L2 - 0.9f, -21.5f, "cold 8.5 1.2"); }
        foreach (float x in new[] { -10f, 4f, 18f }) Lamp(x, F + 14f, -16f, "cold 13.0 3.5");
        foreach (float x in new[] { -18f, -4f, 10f, 22f }) Lamp(x, L2 + 5f, -21.5f, "cold 10.0 2.0");
        foreach (float z in new[] { -10f, 3f }) Lamp(-21.5f, L2 + 5f, z, "cold 10.0 2.0");
        foreach (var (x, z) in new[] { (24.4f, 6f), (24.4f, -3f), (10f, 0.9f), (-8f, 0.9f), (-19f, 0.9f) }) Lamp(x, L3 + 3.2f, z, "cold 7.5 1.1");
        Lamp(-21.5f, L1 + 3f, -14f + 5f, "cold 7.0 1.0");
    }

    // ---------------------------------------------------------------- Christmas

    void Christmas()
    {
        // light strings along the front's gable, the canopy, the mezzanines' railings and the catwalk
        float top = F + E;
        Kit.LightString(b, "Gable Lights", new List<Vector3> { new Vector3(-HW - 0.2f, top + 0.1f, HD + 0.4f), new Vector3(0f, top + Ridge + 0.15f, HD + 0.4f), new Vector3(HW + 0.2f, top + 0.1f, HD + 0.4f) }, 0.3f, 0.6f, false, false, 401);
        Kit.LightString(b, "Canopy Lights", new List<Vector3> { new Vector3(-DoorHalf - 1.2f, F + DoorTop + 0.55f, HD + 3.75f), new Vector3(DoorHalf + 1.2f, F + DoorTop + 0.55f, HD + 3.75f) }, 0.05f, 0.4f, false, false, 402);
        Kit.LightString(b, "Mezzanine Lights", new List<Vector3> { new Vector3(-17f, L1 + 1.15f, -13.9f), new Vector3(1f, L1 + 1.15f, -13.9f), new Vector3(20.3f, L1 + 1.15f, -13.9f) }, 0.35f, 0.5f, false, false, 403);
        Kit.LightString(b, "Office Lights", new List<Vector3> { new Vector3(-17f, L1 + 1.15f, -13.8f), new Vector3(-17f, L1 + 1.15f, -3.7f) }, 0.3f, 0.5f, false, false, 404);
        Kit.LightString(b, "Catwalk Lights", new List<Vector3> { new Vector3(-19.8f, L3 + 1.15f, 1.85f), new Vector3(-2f, L3 + 1.15f, 1.85f) }, 0.35f, 0.55f, false, false, 405);
        // the tree by the docks, dressed, a star on top, lights round it
        var tree = Cell(M.In, new Vector3(-7.5f, F + 1f, 20f));
        Frustum(tree, new Vector3(-7.5f, F, 20f), 0.55f, 0.5f, 0.5f, C(0.55f, 0.15f, 0.12f), 14);
        Kit.AddPine(tree, new Vector3(-7.5f, F + 0.4f, 20f), 5.4f, 77);
        var balls = new System.Random(5);
        Color[] orn = { C(0.9f, 0.1f, 0.1f), C(0.95f, 0.8f, 0.2f), C(0.2f, 0.4f, 0.9f), C(0.95f, 0.95f, 0.95f) };
        for (int i = 0; i < 46; i++)
        {
            float t = (float)balls.NextDouble(), a = (float)balls.NextDouble() * 6.283f, h = 0.9f + t * 4.4f, r = (1f - t) * 1.6f + 0.15f;
            Tube(tree, new Vector3(-7.5f + Mathf.Cos(a) * r, F + h, 20f + Mathf.Sin(a) * r), new Vector3(-7.5f + Mathf.Cos(a) * r, F + h + 0.12f, 20f + Mathf.Sin(a) * r), 0.06f, orn[i % orn.Length], 8);
        }
        Kit.AddStar(tree, new Vector3(-7.5f, F + 6.05f, 20f), 0.38f, 0.1f, C(1f, 0.85f, 0.25f));
        var spiral = new List<Vector3>();
        for (int i = 0; i <= 28; i++) { float t = i / 28f, a = t * 6.283f * 3.5f, r = (1f - t) * 1.75f + 0.2f; spiral.Add(new Vector3(-7.5f + Mathf.Cos(a) * r, F + 0.9f + t * 4.6f, 20f + Mathf.Sin(a) * r)); }
        Kit.LightString(b, "Tree Lights", spiral, 0.02f, 0.3f, false, false, 406);
        // a wreath on the gable
        var wreath = shell;
        for (int i = 0; i < 18; i++)
        {
            float a0 = i * 20f * Mathf.Deg2Rad, a1 = (i + 1) * 20f * Mathf.Deg2Rad;
            Vector3 c0 = new Vector3(0f, F + DoorTop + 6.6f, HD + 0.3f);
            Tube(wreath, c0 + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * 1.2f, c0 + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * 1.2f, 0.25f, Kit.Dry(new Color(0.08f, 0.32f, 0.14f).linear), 8);
        }
        Kit.AddBox(wreath, new Vector3(0f, F + DoorTop + 5.2f, HD + 0.55f), new Vector3(0.5f, 0.35f, 0.2f), Kit.Dry(new Color(0.8f, 0.1f, 0.1f).linear));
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
        Box(M.In, bx + 0.6f, F, bz, 0.5f, 0.45f, 1.6f, Wood);      // a bench to wait on
        Lamp(bx + 0.5f, F + 2.6f, bz, "FFD8A8 3.5 0.4");
        b.Empty("Seeker Booth Inside", bx + 0.6f, bz, F + 0.1f, false);
        IsleKit.PaintedWords(b, "Seeker Board", "Seeker", bx, bz - bd / 2f - 0.09f, 180f, 2.2f, F + 1.2f, 0.72f, false, 0f, true);
        Piece plate = b.Empty("Seeker Plate", bx, bz - bd / 2f - 0.1f, F + 1.56f, false);
        plate.Transform.rotation = b.Root.transform.rotation * Quaternion.Euler(0f, 180f, 0f);
        plate.Transform.localScale = new Vector3(2.3f, 0.8f, 0.3f);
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

    // ---------------------------------------------------------------- the things

    sealed class KindGeo { public Vector3[] v; public Color[] c; public int[] t; public Bounds bounds; }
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
            if (!seen) { bad++; if (names.Count < 15) names.Add(box.name); }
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
        g = new KindGeo { v = m.vertices, c = m.colors, t = m.triangles, bounds = m.bounds };
        Object.DestroyImmediate(m);
        return geo[kind] = g;
    }

    // the kind's triangles added to a mesh, turned and moved (a disguise's model is made this way too: the same faces)
    static void Place(MeshBuilder mb, KindGeo g, Vector3 at, float yaw)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        for (int i = 0; i + 2 < g.t.Length; i += 3)
            mb.Tri(at + q * g.v[g.t[i]], at + q * g.v[g.t[i + 1]], at + q * g.v[g.t[i + 2]], g.c[g.t[i]]);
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
    static readonly string[] Floor = { "Barrel", "Drum", "Cone", "Pallets", "Extinguisher", "Bin", "Trolley", "Ladder", "Crate", "Big Box", "Small Box", "Paint Tins", "Cable Reel", "Gas Bottle", "Tyres", "Bucket", "Sacks", "Jerry Can", "Pallet Jack", "Wrapped Pallet" };

    // a rack bay's level: one of a few loads, along z (the bay is 2.8 long, 1 deep)
    void BayLoad(float xm, float y, float zc)
    {
        double r = random.NextDouble();
        if (r < 0.12) { Decoy("Wrapped Pallet", xm, y, zc - 0.68f, 90f + R(-2f, 2f)); if (Chance(0.8)) Decoy("Wrapped Pallet", xm, y, zc + 0.68f, 90f + R(-2f, 2f)); }
        else if (r < 0.24) { string k = Chance(0.5) ? "Crate" : "Pallets"; Decoy(k, xm, y, zc - 0.7f, k == "Pallets" ? 90f : Square()); if (Chance(0.75)) Decoy(k, xm, y, zc + 0.7f, k == "Pallets" ? 90f : Square()); }
        else if (r < 0.68)
        {
            foreach (float dz in new[] { -0.9f, 0f, 0.9f })
            {
                if (Chance(0.18)) continue;
                string k = Pick(Small);
                Decoy(k, xm + R(-0.15f, 0.15f), y, zc + dz + R(-0.08f, 0.08f), Square());
                if (k == "Small Box" && Chance(0.4)) Decoy("Small Box", xm + R(-0.1f, 0.1f), y + 0.4f, zc + dz + R(-0.05f, 0.05f), Square());
            }
        }
        else if (r < 0.9) { foreach (float dz in new[] { -0.66f, 0.66f }) if (!Chance(0.15)) { string k = Pick(Middle); Decoy(k, xm, y, zc + dz, k == "Sacks" || k == "Big Box" ? 90f + R(-3f, 3f) : Square()); } }
    }

    void Things()
    {
        // ---- the racks' first four levels
        foreach (float x0 in RackRows)
            foreach (int side in new[] { -1, 1 })
                for (int li = 0; li < 4; li++)
                    for (int k = 0; k < Bays; k++)
                        BayLoad(x0 + side * 0.6f, RackLevels[li] + (li == 0 ? 0f : 0.012f), RackZ0 + (k + 0.5f) * Bay);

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
        float rz1 = RackZ0 + Bays * Bay;
        foreach (float x0 in RackRows)
            foreach (float z in new[] { RackZ0 - 1.2f, rz1 + 1.2f })
                if (Chance(0.7)) Decoy(Pick(new[] { "Cone", "Trolley", "Pallet Jack", "Ladder", "Bucket", "Extinguisher", "Bin" }), x0 + R(-0.6f, 0.6f), F, z, Square());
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
        // along the walls (not before the docks, the doorway, the booth, the ramp or the side block)
        for (float z = -13f; z < 11f; z += R(1.1f, 2.2f)) Decoy(Pick(Floor), -14.4f + R(-0.2f, 0.4f), F, z, Square());
        for (float x = -9.6f; x < 16f; x += R(1.2f, 2.4f))
        {
            if (x > -5.5f && x < 5.5f) continue;
            Decoy(Pick(new[] { "Bin", "Drum", "Barrel", "Gas Bottle", "Extinguisher", "Cone", "Pallets", "Tyres", "Cable Reel", "Sacks", "Pallet Jack" }), x, F, HD - 1.1f, Square());
        }
        // the open floor's clusters before the racks
        foreach (var (cx, cz) in new[] { (-9f, 11.8f), (-0.5f, 10.3f), (16f, 9.5f), (17.5f, -4f), (17.6f, 4f), (-14.4f, -12.8f), (5f, 11.4f) })
        {
            int many = random.Next(3, 7);
            string main = Pick(Floor);
            for (int i = 0; i < many; i++) Decoy(Chance(0.6) ? main : Pick(Floor), cx + R(-1.2f, 1.2f), F, cz + R(-0.8f, 0.8f), Square());
        }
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
        // under the ramp, where it is high enough to get to
        for (float z = -12.5f; z < 2f; z += R(1.0f, 1.8f)) Decoy(Pick(new[] { "Drum", "Barrel", "Bin", "Sacks", "Tyres", "Gas Bottle", "Ladder", "Bucket", "Jerry Can" }), R(21.4f, 24.1f), F, z, Square());
        // the side block's rooms: chairs round the table, a bin; the cage's floor; the lockers' bench
        foreach (var (x, z, yaw) in new[] { (-22.6f, 5.6f, 0f), (-20.4f, 5.6f, 0f), (-22.6f, 7.1f, 180f), (-20.4f, 7.1f, 180f) }) Decoy("Office Chair", x, F, z, yaw + R(-15f, 15f));
        Decoy("Bin", -18.2f, F, 3.6f, 90f); Decoy("Bucket", -24.6f, F, 4.2f, 0f);
        for (int i = 0; i < 6; i++) Decoy(Pick(new[] { "Toolbox", "Gas Bottle", "Jerry Can", "Ladder", "Cable Reel", "Bucket", "Paint Tins" }), R(-23.5f, -18.6f), F, R(-12.4f, -6.2f), Square());
        Decoy("Bin", -18.3f, F, -4.4f, 0f);

        // ---- L1: the back mezzanine's goods (presents to send, sacks, packing), the side block's office and archive
        for (float x = -24.5f; x < 20f; x += 1.15f)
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
        Kit.AddPine(otree, new Vector3(-20.3f, L1 + 0.25f, 8.9f), 1.8f, 31);
        Frustum(otree, new Vector3(-20.3f, L1, 8.9f), 0.22f, 0.2f, 0.3f, C(0.55f, 0.15f, 0.12f), 10);
        Decoy("Present", -20.9f, L1, 8.3f, 20f); Decoy("Present", -19.9f, L1, 8.2f, -10f);
        // the archive's floor
        for (float z = -13f; z < 0f; z += R(1.2f, 2.2f)) Decoy(Pick(new[] { "Filing Cabinet", "Big Box", "Small Box", "Office Chair", "Bin", "Present" }), R(-20.8f, -18.2f), L1, z, Square());

        // ---- L2: the back tier (archive, old furniture, decorations in store) and the side block's top
        for (float x = -16f; x < 22f; x += R(1.1f, 2f))
        {
            if (x > -15f && x < -12.5f) continue;      // the stair's head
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
        foreach (var (x, z) in new[] { (-6.1f, HD - 0.8f), (6.1f, HD - 0.8f), (-15.2f, 12.6f), (19.6f, 12.4f), (-2.6f, -HD + 0.9f), (HW - 0.9f, -6.6f) }) Decoy("Extinguisher", x, F, z, Square());
        foreach (float x in new[] { 21f, 22.4f, 23.8f, 25.2f }) Decoy("Cone", x, F, 14.9f, Square());
    }

    // ---------------------------------------------------------------- putting it together

    void Finish()
    {
        // the cells' meshes (indoors: no shadows; the shell casts them), the shell, the colliders
        int pieces = 0, verts = 0;
        foreach (var kv in cells)
        {
            if (kv.Value.VertexCount == 0) continue;
            M m = (M)(kv.Key / 64);
            Material mat = m == M.In ? matIn : m == M.Room ? matRoom : m == M.Things ? matThings : matGlow;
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
        Piece sp = b.MeshPiece("Warehouse Solid", Welded(solid), matIn, true); sp.Go.GetComponent<MeshRenderer>().enabled = false;
        Piece cp = b.MeshPiece("Hunt Clear Rails", Welded(clear), matIn, true); cp.Go.GetComponent<MeshRenderer>().enabled = false;

        // the kinds' models (one each, switched off), drawn as the merged things are
        var kindRoot = new GameObject("Hunt Kinds");
        kindRoot.transform.SetParent(b.Root.transform, false);
        foreach (string kind in Kinds)
        {
            var mb = new MeshBuilder();
            Place(mb, Geo(kind), Vector3.zero, 0f);
            Mesh mesh = b.SaveMesh("Hunt Kind " + kind, Welded(mb));
            var proto = new GameObject(kind);
            proto.transform.SetParent(kindRoot.transform, false);
            proto.AddComponent<MeshFilter>().sharedMesh = mesh;
            var pr = proto.AddComponent<MeshRenderer>();
            pr.sharedMaterial = matThings; pr.shadowCastingMode = ShadowCastingMode.Off;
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
        Debug.Log("[BWM] Prop Hunt: " + decoys + " things in " + count.Count + " kinds (" + string.Join(", ", kinds) + "); " + pieces + " cell meshes, " + verts + " vertices (" + drawnOnly + " meshes only drawn); " + lightNo + " room lights");
    }

    // ---------------------------------------------------------------- the kinds' models, each with its foot at the origin

    static void B(MeshBuilder mb, float x, float y, float z, float sx, float sy, float sz, Color c, float yaw = 0f) => Kit.AddBox(mb, new Vector3(x, y, z), new Vector3(sx, sy, sz), c, yaw);

    static void KindMesh(MeshBuilder mb, string kind)
    {
        Color card = Lin(0.66f, 0.5f, 0.32f), cardDark = Lin(0.52f, 0.39f, 0.24f), tape = Lin(0.82f, 0.7f, 0.48f), label = Lin(0.93f, 0.93f, 0.9f), ink = Lin(0.1f, 0.1f, 0.1f);
        Color wood = Lin(0.62f, 0.47f, 0.3f), woodDark = Lin(0.4f, 0.29f, 0.18f), woodLight = Lin(0.74f, 0.6f, 0.4f);
        Color steel = Lin(0.62f, 0.64f, 0.67f), dark = Lin(0.15f, 0.15f, 0.16f), rubber = Lin(0.07f, 0.07f, 0.07f), red = Lin(0.78f, 0.1f, 0.07f), redDark = Lin(0.52f, 0.07f, 0.05f);
        switch (kind)
        {
            case "Small Box":
                B(mb, 0f, 0f, 0f, 0.5f, 0.4f, 0.5f, card);
                B(mb, 0f, 0.4f, 0f, 0.085f, 0.004f, 0.505f, tape);
                foreach (int s in new[] { -1, 1 }) B(mb, 0f, 0.27f, s * 0.2515f, 0.085f, 0.13f, 0.004f, tape);
                B(mb, 0f, 0.399f, 0f, 0.505f, 0.003f, 0.006f, cardDark);
                B(mb, 0.2515f, 0.11f, 0.06f, 0.004f, 0.14f, 0.2f, label);
                for (int i = 0; i < 5; i++) B(mb, 0.2535f, 0.13f, 0.0f + i * 0.025f, 0.002f, 0.05f, 0.008f + (i % 2) * 0.006f, ink);
                break;
            case "Big Box":
                B(mb, 0f, 0f, 0f, 0.9f, 0.7f, 0.7f, card);
                foreach (float x in new[] { -0.25f, 0.25f }) { B(mb, x, 0.7f, 0f, 0.09f, 0.004f, 0.705f, tape); foreach (int s in new[] { -1, 1 }) B(mb, x, 0.55f, s * 0.3515f, 0.09f, 0.15f, 0.004f, tape); }
                B(mb, 0f, 0.699f, 0f, 0.905f, 0.003f, 0.006f, cardDark);
                B(mb, -0.4515f, 0.42f, 0f, 0.004f, 0.16f, 0.16f, red);
                B(mb, 0.4515f, 0.15f, 0.1f, 0.004f, 0.18f, 0.26f, label);
                for (int i = 0; i < 6; i++) B(mb, 0.4535f, 0.18f, 0.02f + i * 0.03f, 0.002f, 0.07f, 0.01f + (i % 3) * 0.005f, ink);
                foreach (int s in new[] { -1, 1 }) B(mb, s * 0.4515f, 0.55f, 0f, 0.004f, 0.05f, 0.2f, cardDark);      // hand holes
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
                B(mb, 0f, 0.4f, 0.506f, 0.3f, 0.2f, 0.004f, Lin(0.25f, 0.2f, 0.15f));      // a stencilled mark
                break;
            case "Drum":
            {
                Color blue = Lin(0.14f, 0.34f, 0.74f), blueDark = Lin(0.1f, 0.25f, 0.56f);
                Kit.AddDisc(mb, Vector3.zero, 0.29f, 0.88f, blue, 14);
                foreach (float y in new[] { 0.28f, 0.58f }) Band(mb, new Vector3(0f, y, 0f), 0.3f, 0.035f, blueDark, 14);
                Ring(mb, new Vector3(0f, 0.86f, 0f), 0.296f, 0.25f, 0.035f, blueDark, 14);
                Kit.AddDisc(mb, new Vector3(0.14f, 0.88f, 0f), 0.045f, 0.025f, Lin(0.9f, 0.9f, 0.9f), 10);
                Kit.AddDisc(mb, new Vector3(-0.14f, 0.88f, 0.06f), 0.035f, 0.02f, Lin(0.9f, 0.9f, 0.9f), 10);
                break;
            }
            case "Barrel":
                Kit.AddDisc(mb, Vector3.zero, 0.29f, 0.9f, red, 14);
                foreach (float y in new[] { 0.28f, 0.6f }) Band(mb, new Vector3(0f, y, 0f), 0.302f, 0.04f, redDark, 14);
                Ring(mb, new Vector3(0f, 0.875f, 0f), 0.297f, 0.26f, 0.03f, redDark, 14);
                Band(mb, new Vector3(0f, 0f, 0f), 0.296f, 0.03f, redDark, 14);
                B(mb, 0.286f, 0.36f, 0f, 0.012f, 0.2f, 0.16f, label);
                B(mb, 0.29f, 0.42f, 0f, 0.006f, 0.08f, 0.08f, Lin(0.95f, 0.6f, 0.1f), 45f);
                Kit.AddDisc(mb, new Vector3(0.15f, 0.9f, 0f), 0.04f, 0.02f, steel, 10);
                break;
            case "Cone":
            {
                Color orange = Lin(1f, 0.42f, 0.05f);
                B(mb, 0f, 0f, 0f, 0.42f, 0.035f, 0.42f, dark);
                B(mb, 0f, 0.035f, 0f, 0.34f, 0.02f, 0.34f, dark);
                Frustum(mb, new Vector3(0f, 0.05f, 0f), 0.16f, 0.035f, 0.66f, orange, 12);
                Band(mb, new Vector3(0f, 0.3f, 0f), 0.116f, 0.08f, label, 12);
                Band(mb, new Vector3(0f, 0.45f, 0f), 0.088f, 0.06f, label, 12);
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
                Kit.AddDisc(mb, Vector3.zero, 0.085f, 0.52f, red, 10);
                Frustum(mb, new Vector3(0f, 0.52f, 0f), 0.085f, 0.03f, 0.05f, red, 10);
                B(mb, 0f, 0.565f, 0f, 0.05f, 0.06f, 0.05f, steel);
                B(mb, 0.035f, 0.6f, 0f, 0.12f, 0.012f, 0.03f, dark);
                B(mb, 0.045f, 0.635f, 0f, 0.13f, 0.012f, 0.03f, dark);
                B(mb, -0.02f, 0.595f, 0.03f, 0.03f, 0.03f, 0.008f, label);
                Beam(mb, new Vector3(0.03f, 0.59f, 0f), new Vector3(0.095f, 0.2f, 0f), 0.022f, 0.022f, dark);
                B(mb, 0.095f, 0.12f, 0f, 0.03f, 0.09f, 0.03f, dark);
                B(mb, 0f, 0.2f, 0.084f, 0.1f, 0.16f, 0.006f, label);
                break;
            case "Bin":
            {
                Color green = Lin(0.12f, 0.4f, 0.18f), greenDark = Lin(0.09f, 0.3f, 0.13f);
                Hexa(mb, new[] { new Vector3(-0.26f, 0.06f, -0.31f), new Vector3(0.26f, 0.06f, -0.31f), new Vector3(0.26f, 0.06f, 0.31f), new Vector3(-0.26f, 0.06f, 0.31f) },
                         new[] { new Vector3(-0.3f, 1.0f, -0.36f), new Vector3(0.3f, 1.0f, -0.36f), new Vector3(0.3f, 1.0f, 0.36f), new Vector3(-0.3f, 1.0f, 0.36f) }, green);
                B(mb, 0f, 1.0f, -0.01f, 0.64f, 0.05f, 0.79f, greenDark);
                B(mb, 0f, 1.05f, 0.36f, 0.3f, 0.025f, 0.04f, greenDark);
                B(mb, 0f, 0.97f, -0.405f, 0.6f, 0.06f, 0.07f, greenDark);
                Tube(mb, new Vector3(-0.27f, 0.95f, -0.43f), new Vector3(0.27f, 0.95f, -0.43f), 0.02f, dark, 8);
                foreach (int s in new[] { -1, 1 }) Tube(mb, new Vector3(s * 0.27f, 0.1f, -0.3f), new Vector3(s * 0.33f, 0.1f, -0.3f), 0.1f, rubber, 12);
                Tube(mb, new Vector3(-0.27f, 0.1f, -0.3f), new Vector3(0.27f, 0.1f, -0.3f), 0.015f, dark, 6);
                B(mb, 0f, 0f, 0.24f, 0.4f, 0.06f, 0.08f, greenDark);
                B(mb, 0f, 0.55f, 0.338f, 0.22f, 0.22f, 0.004f, label);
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
                B(mb, 0f, 0.03f, 0.08f, 0.44f, 0.02f, 0.28f, steel);
                B(mb, 0f, 1.25f, -0.16f, 0.5f, 0.03f, 0.03f, dark);
                Tube(mb, new Vector3(-0.25f, 0.11f, -0.12f), new Vector3(0.25f, 0.11f, -0.12f), 0.015f, dark, 6);
                break;
            case "Paint Tins":
                for (int i = 0; i < 3; i++)
                {
                    float y = i * 0.19f;
                    Kit.AddDisc(mb, new Vector3(0f, y, 0f), 0.14f, 0.18f, steel, 12);
                    Band(mb, new Vector3(0f, y + 0.035f, 0f), 0.142f, 0.1f, new[] { Lin(0.8f, 0.15f, 0.12f), Lin(0.15f, 0.35f, 0.8f), Lin(0.92f, 0.88f, 0.75f) }[i], 12);
                    Ring(mb, new Vector3(0f, y + 0.175f, 0f), 0.141f, 0.115f, 0.012f, Lin(0.45f, 0.46f, 0.48f), 12);
                    Beam(mb, new Vector3(-0.138f, y + 0.16f, 0f), new Vector3(-0.06f, y + 0.205f, 0f), 0.008f, 0.008f, dark);
                    Beam(mb, new Vector3(-0.06f, y + 0.205f, 0f), new Vector3(0.06f, y + 0.205f, 0f), 0.008f, 0.008f, dark);
                    Beam(mb, new Vector3(0.06f, y + 0.205f, 0f), new Vector3(0.138f, y + 0.16f, 0f), 0.008f, 0.008f, dark);
                }
                break;
            case "Ladder":
            {
                Color alu = Lin(0.76f, 0.77f, 0.79f);
                foreach (int s in new[] { -1, 1 })
                {
                    Beam(mb, new Vector3(s * 0.25f, 0f, 0.26f), new Vector3(s * 0.21f, 1.7f, 0.05f), 0.06f, 0.03f, alu);
                    Beam(mb, new Vector3(s * 0.23f, 0f, -0.36f), new Vector3(s * 0.21f, 1.68f, -0.02f), 0.05f, 0.025f, alu);
                    Beam(mb, new Vector3(s * 0.22f, 0.75f, -0.19f), new Vector3(s * 0.22f, 0.75f, 0.17f), 0.012f, 0.02f, dark);
                    B(mb, s * 0.25f, 0f, 0.26f, 0.07f, 0.03f, 0.05f, rubber);
                    B(mb, s * 0.23f, 0f, -0.36f, 0.06f, 0.03f, 0.05f, rubber);
                }
                foreach (float h in new[] { 0.35f, 0.7f, 1.05f, 1.4f }) B(mb, 0f, h, 0.26f - 0.21f * h / 1.7f, 0.44f, 0.03f, 0.13f, alu);
                B(mb, 0f, 1.7f, 0.02f, 0.52f, 0.08f, 0.28f, Lin(0.85f, 0.2f, 0.1f));
                break;
            }
            case "Cable Reel":
                foreach (int s in new[] { -1, 1 })
                {
                    Tube(mb, new Vector3(s * 0.26f, 0.5f, 0f), new Vector3(s * 0.3f, 0.5f, 0f), 0.5f, woodLight, 14);
                    for (int i = 0; i < 6; i++) { float a = i * 60f * Mathf.Deg2Rad; B(mb, s * 0.305f, 0.5f + Mathf.Sin(a) * 0.3f, Mathf.Cos(a) * 0.3f, 0.012f, 0.03f, 0.03f, steel); }
                    B(mb, s * 0.305f, 0.44f, 0f, 0.01f, 0.12f, 0.12f, dark);
                    B(mb, s * 0.305f, 0.01f, 0f, 0.012f, 0.98f, 0.06f, woodDark);
                }
                Tube(mb, new Vector3(-0.26f, 0.5f, 0f), new Vector3(0.26f, 0.5f, 0f), 0.36f, Lin(0.12f, 0.12f, 0.13f), 14, false);
                for (float x = -0.18f; x < 0.2f; x += 0.12f) Tube(mb, new Vector3(x - 0.008f, 0.5f, 0f), new Vector3(x + 0.008f, 0.5f, 0f), 0.364f, Lin(0.2f, 0.2f, 0.21f), 14, false);
                break;
            case "Gas Bottle":
            {
                Color green = Lin(0.18f, 0.45f, 0.3f);
                Kit.AddDisc(mb, Vector3.zero, 0.13f, 1.0f, green, 12);
                Frustum(mb, new Vector3(0f, 1.0f, 0f), 0.13f, 0.05f, 0.1f, green, 12);
                Kit.AddDisc(mb, new Vector3(0f, 1.1f, 0f), 0.035f, 0.06f, steel, 10);
                B(mb, 0f, 1.15f, 0f, 0.05f, 0.06f, 0.05f, Lin(0.75f, 0.6f, 0.25f));
                Ring(mb, new Vector3(0f, 1.1f, 0f), 0.085f, 0.07f, 0.12f, dark, 12);
                Band(mb, new Vector3(0f, 0f, 0f), 0.134f, 0.05f, dark, 12);
                Band(mb, new Vector3(0f, 0.72f, 0f), 0.133f, 0.14f, label, 12);
                Band(mb, new Vector3(0f, 0.92f, 0f), 0.132f, 0.06f, dark, 12);
                break;
            }
            case "Tyres":
                for (int i = 0; i < 3; i++)
                {
                    float y = i * 0.22f;
                    Ring(mb, new Vector3(0f, y, 0f), 0.34f, 0.2f, 0.21f, rubber, 14);
                    Band(mb, new Vector3(0f, y + 0.075f, 0f), 0.343f, 0.06f, Lin(0.12f, 0.12f, 0.12f), 14);
                    Ring(mb, new Vector3(0f, y + 0.03f, 0f), 0.199f, 0.17f, 0.15f, steel, 14);
                }
                break;
            case "Toolbox":
                B(mb, 0f, 0f, 0f, 0.52f, 0.18f, 0.24f, red);
                B(mb, 0f, 0.18f, 0f, 0.53f, 0.06f, 0.25f, redDark);
                B(mb, 0f, 0.178f, 0f, 0.535f, 0.006f, 0.255f, dark);
                foreach (int s in new[] { -1, 1 }) { B(mb, s * 0.15f, 0.14f, 0.122f, 0.04f, 0.06f, 0.012f, steel); B(mb, s * 0.11f, 0.24f, 0f, 0.02f, 0.04f, 0.02f, dark); }
                B(mb, 0f, 0.275f, 0f, 0.24f, 0.025f, 0.03f, dark);
                break;
            case "Bucket":
            {
                Color yellow = Lin(0.95f, 0.75f, 0.1f);
                Frustum(mb, Vector3.zero, 0.13f, 0.16f, 0.3f, yellow, 12, true, true);
                Kit.AddDisc(mb, new Vector3(0f, 0.3f, 0f), 0.15f, 0.002f, Lin(0.25f, 0.28f, 0.3f), 12);
                Ring(mb, new Vector3(0f, 0.28f, 0f), 0.166f, 0.15f, 0.025f, Lin(0.8f, 0.6f, 0.08f), 12);
                Beam(mb, new Vector3(-0.162f, 0.27f, 0f), new Vector3(-0.08f, 0.39f, 0f), 0.01f, 0.01f, dark);
                Beam(mb, new Vector3(-0.08f, 0.39f, 0f), new Vector3(0.08f, 0.39f, 0f), 0.025f, 0.025f, dark);
                Beam(mb, new Vector3(0.08f, 0.39f, 0f), new Vector3(0.162f, 0.27f, 0f), 0.01f, 0.01f, dark);
                break;
            }
            case "Sacks":
            {
                Color sack = Lin(0.78f, 0.7f, 0.52f), seam = Lin(0.6f, 0.53f, 0.38f), stripe = Lin(0.7f, 0.15f, 0.12f);
                void Sack(float x, float y, float z, float yaw)
                {
                    Quaternion q = Quaternion.Euler(0f, yaw, 0f);
                    Vector3 o = new Vector3(x, y, z);
                    Kit.AddBox(mb, o, new Vector3(0.72f, 0.14f, 0.44f), sack, yaw);
                    Kit.AddBox(mb, o + Vector3.up * 0.14f, new Vector3(0.64f, 0.035f, 0.36f), sack, yaw);
                    foreach (int s in new[] { -1, 1 }) Kit.AddBox(mb, o + q * new Vector3(s * 0.362f, 0.02f, 0f), new Vector3(0.012f, 0.1f, 0.4f), seam, yaw);
                    Kit.AddBox(mb, o + Vector3.up * 0.175f, new Vector3(0.1f, 0.003f, 0.3f), stripe, yaw);
                }
                Sack(0f, 0f, -0.23f, 0f); Sack(0f, 0f, 0.23f, 0f); Sack(0f, 0.175f, 0f, 90f);
                break;
            }
            case "Jerry Can":
            {
                Color can = Lin(0.72f, 0.12f, 0.08f), canDark = Lin(0.5f, 0.08f, 0.05f);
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
                Color paper = Lin(0.76f, 0.1f, 0.12f), gold = Lin(0.95f, 0.78f, 0.3f);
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
                Color grey = Lin(0.6f, 0.62f, 0.64f), front = Lin(0.68f, 0.7f, 0.72f);
                B(mb, 0f, 0f, 0f, 0.47f, 1.32f, 0.62f, grey);
                B(mb, 0f, 0f, 0f, 0.47f, 0.04f, 0.6f, dark);
                for (int i = 0; i < 4; i++)
                {
                    float y = 0.05f + i * 0.315f;
                    B(mb, 0f, y, 0.311f, 0.43f, 0.29f, 0.014f, front);
                    B(mb, 0f, y + 0.19f, 0.322f, 0.14f, 0.025f, 0.02f, dark);
                    B(mb, 0f, y + 0.24f, 0.32f, 0.08f, 0.03f, 0.006f, label);
                }
                B(mb, 0f, 1.32f, 0f, 0.48f, 0.01f, 0.63f, grey);
                break;
            }
            case "Office Chair":
            {
                Color fabric = Lin(0.16f, 0.26f, 0.5f), fabricLight = Lin(0.2f, 0.32f, 0.6f);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 72f * Mathf.Deg2Rad;
                    var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                    Beam(mb, new Vector3(0f, 0.1f, 0f), d * 0.32f + Vector3.up * 0.075f, 0.05f, 0.04f, dark);
                    Kit.AddDisc(mb, d * 0.32f, 0.03f, 0.055f, rubber, 8);
                }
                Kit.AddDisc(mb, new Vector3(0f, 0.08f, 0f), 0.05f, 0.05f, dark, 10);
                Kit.AddDisc(mb, new Vector3(0f, 0.1f, 0f), 0.026f, 0.32f, steel, 10);
                B(mb, 0f, 0.41f, 0f, 0.22f, 0.05f, 0.22f, dark);
                B(mb, 0f, 0.46f, 0f, 0.48f, 0.08f, 0.46f, fabric);
                B(mb, 0f, 0.54f, 0.01f, 0.44f, 0.03f, 0.42f, fabricLight);
                B(mb, 0f, 0.62f, -0.22f, 0.44f, 0.52f, 0.06f, fabric);
                B(mb, 0f, 0.65f, -0.19f, 0.38f, 0.44f, 0.02f, fabricLight);
                Beam(mb, new Vector3(0f, 0.46f, -0.12f), new Vector3(0f, 0.66f, -0.25f), 0.05f, 0.03f, dark);
                foreach (int s in new[] { -1, 1 }) { B(mb, s * 0.25f, 0.47f, 0f, 0.03f, 0.18f, 0.04f, dark); B(mb, s * 0.25f, 0.65f, 0.02f, 0.06f, 0.025f, 0.24f, dark); }
                break;
            }
            case "Pallet Jack":
            {
                Color jack = Lin(0.85f, 0.22f, 0.08f);
                foreach (int s in new[] { -1, 1 })
                {
                    B(mb, s * 0.27f, 0.03f, 0.15f, 0.16f, 0.06f, 1.15f, jack);
                    B(mb, s * 0.27f, 0f, 0.66f, 0.08f, 0.05f, 0.1f, dark);
                    Tube(mb, new Vector3(s * 0.13f, 0.08f, -0.5f), new Vector3(s * 0.06f, 0.08f, -0.5f), 0.08f, rubber, 12);
                }
                B(mb, 0f, 0.03f, -0.48f, 0.7f, 0.12f, 0.2f, jack);
                Kit.AddDisc(mb, new Vector3(0f, 0.15f, -0.5f), 0.07f, 0.25f, steel, 12);
                B(mb, 0f, 0.4f, -0.5f, 0.12f, 0.08f, 0.12f, jack);
                Beam(mb, new Vector3(0f, 0.45f, -0.5f), new Vector3(0f, 1.15f, -0.75f), 0.05f, 0.05f, jack);
                B(mb, 0f, 1.15f, -0.77f, 0.32f, 0.04f, 0.04f, dark);
                foreach (int s in new[] { -1, 1 }) B(mb, s * 0.15f, 1.05f, -0.74f, 0.03f, 0.13f, 0.03f, dark);
                break;
            }
            case "Wrapped Pallet":
            {
                Color wrap = Lin(0.78f, 0.82f, 0.86f), seam = Lin(0.66f, 0.7f, 0.74f);
                foreach (float z in new[] { -0.45f, 0f, 0.45f }) B(mb, 0f, 0f, z, 1.2f, 0.022f, 0.1f, wood);
                foreach (float x in new[] { -0.55f, 0f, 0.55f }) foreach (float z in new[] { -0.45f, 0f, 0.45f }) B(mb, x, 0.022f, z, 0.12f, 0.078f, 0.1f, woodDark);
                for (int i = 0; i < 7; i++) B(mb, -0.55f + i * 0.1833f, 0.1f, 0f, 0.1f, 0.044f, 1.0f, woodLight);
                B(mb, 0f, 0.144f, 0f, 1.16f, 1.0f, 0.98f, wrap);
                foreach (float y in new[] { 0.47f, 0.8f }) B(mb, 0f, 0.144f + y - 0.15f, 0f, 1.166f, 0.012f, 0.986f, seam);
                foreach (float x in new[] { -0.2f, 0.2f }) B(mb, x, 0.144f, 0f, 0.012f, 1.0f, 0.986f, seam);
                B(mb, 0f, 0.144f, 0f, 1.166f, 1.0f, 0.012f, seam);
                B(mb, 0f, 1.144f, 0f, 1.18f, 0.02f, 1.0f, card);
                foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) B(mb, sx * 0.58f, 0.144f, sz * 0.49f, 0.05f, 1.0f, 0.05f, cardDark);
                B(mb, 0.585f, 0.65f, 0.2f, 0.004f, 0.2f, 0.14f, label);
                break;
            }
        }
    }
}
