// La Carreta (a scenery pack): the summit's restaurant in the public build (the user, 2026-12-18: "For public release,
// change the restaurant at the summit to La Carreta ... Use images from Google to build out the space. Make it a build
// flag whether to have Cast Iron Pizza or La Carreta shown"; and on 2026-12-19, with their own photographs of the room:
// "Its a circular building with a conical roof, update the design in the game to be more accurate to the photos").
// La Carreta Mexican Restaurant of Madison Heights, Virginia, on Cast Iron Pizza's lot or its own (SummitTerrace.cs says
// which is built, and where). Everything is drawn in code (tools\carreta_art.py paints the atlas): no photograph is in
// the pack.
//  - The hall is round: sixteen bays, 12.6 m across inside, about a middle 0.6 m right of and 7.3 m behind the door's
//    line (RX, RZ), under a cone of clay barrel tiles with the stone chimney through its peak. The door keeps its place
//    on the path (x -2.9..-1.9 at z 0) in a small gabled porch that runs into the hall's wall (bay 0).
//  - Outside: cream stucco over a salmon base, a window in white frames in most bays with the blinds down behind the
//    glass, brown fascia, the cart painting folded over two bays by the side patio, the road sign on its pole, paper-bag
//    lanterns up the path.
//  - Inside, as the room is: a black padded ceiling rising to the middle, with a rosette wherever a lamp hangs; pine
//    posts between the bays, slatted blinds over every window, a dark header beam with a line of green light on it
//    (red over the bar); in the middle the great column of stacked fieldstone with a timber collar and an iron bull,
//    standing in a round island walled in stone under a cap of rough timber, heaped with snow: a little lit village,
//    wrapped presents, a paper tree, and a tall slim flocked Christmas tree against the stone. Punched-tin stars (gold
//    with coloured glass, silver, amber), rattan globes and copper tassel lamps hang at all heights.
//  - Seating: booths in the bays to the right of the door with serape cloth on their backs and black seats, two in
//    orange on the left and a waiting bench; small square tables on black pedestals round the island with ladder-back
//    chairs with red seats; rails of lashed logs wound with red tinsel.
//  - At the back, behind a straight partition from corner to corner: the kitchen (four bays), through a doorway and a
//    pass with heat lamps. In front of the partition on the left the bar: a plank front and dark top, stools, taps, two
//    slush machines, shelves of bottles, two televisions on the two kinds of football, a slatted screen at its end.
// Players can carry off two sizzling fajita skillets and a basket of chips.
// Working in a turned frame: Push / Hall move the shop's frame (o3, rgt, fwd, shopYaw) so that every helper written for
// the shop's own axes (S, TBox, Box, Glow, Seat's yaw) draws turned; Pop puts it back. In a bay's frame (Hall(bearing))
// the origin is the hall's middle, +z points out through the bay, +x to the right looking out.
using System.Collections.Generic;
using System.IO;
using Bwm;
using UnityEngine;

public abstract partial class SummitRestaurant
{
    // ---- La Carreta's own measures (the shop's frame is the pizzeria's: x right looking out of the door, z out) ----
    const float RX = 0.6f, RZ = -7.3f;                              // the hall's middle
    const float Bay = 22.5f, Bay0 = -28.3f;                         // sixteen bays; the bearing of the entrance's (0 = out of the front, 90 = to the right)
    const float RIn = 6.3f, WallT = 0.3f;                           // to the inside corners; the wall's thickness
    static readonly float ApIn = RIn * Mathf.Cos(Bay * 0.5f * Mathf.Deg2Rad), ApOut = ApIn + WallT, ROut = ApOut / Mathf.Cos(Bay * 0.5f * Mathf.Deg2Rad);
    static readonly float HalfIn = RIn * Mathf.Sin(Bay * 0.5f * Mathf.Deg2Rad), HalfOut = ROut * Mathf.Sin(Bay * 0.5f * Mathf.Deg2Rad);
    const float CEave = 3.3f, CCeilLow = 3.05f, CCeilHigh = 4.4f, CKitCeil = 2.8f, CColumn = 0.72f, IslandR = 1.55f;
    const float CSill = 0.95f, CHead = 2.25f, CWinHalf = 0.95f;     // the windows
    const float CPitch = 27f, CEaveOut = 0.65f;                     // the roof
    const float VL = -3.4f, VR = -1.4f, VIn = 0.2f, VCeil = 2.3f, VTop = 2.7f, VRidge = 3.25f;      // the porch: its outer sides, its side walls' thickness
    const float BackBearing = Bay0 + 9.5f * Bay;                    // the partition's middle: bays 8 to 11 behind it are the kitchen
    static readonly float PartD = RIn * Mathf.Cos(45f * Mathf.Deg2Rad);      // the partition's distance from the middle (and its half length)
    static readonly float REave = ROut + CEaveOut;
    static readonly Color CClay = B(184, 96, 58), CSalmon = B(222, 146, 118), CCream = B(250, 226, 162), CMango = B(226, 160, 84), CDusk = B(52, 44, 40);
    static readonly Color CBurgundy = B(132, 30, 42), COrange = B(222, 110, 44), CPine = Color.white, CDarkWood = B(64, 40, 28);
    static readonly Color CBrown = B(92, 60, 42), CTrim = B(240, 236, 226), CRope = B(196, 160, 110);
    static readonly Color[] CPaper = { B(236, 60, 130), B(250, 200, 40), B(40, 170, 190), B(60, 170, 80), B(240, 120, 30), B(140, 70, 180), B(220, 40, 50), B(250, 250, 244) };

    readonly MeshBuilder soft = new MeshBuilder();      // drawn only: hanging things, small table things, the island's dressing
    // the wall painting and the road sign's faces, each a mesh of its own: a mesh drawn forward takes four lights, and as
    // part of the building's one mesh neither was lit by its own lamps at night (the path's lanterns took the four places)
    readonly MeshBuilder mural = new MeshBuilder(), roadSign = new MeshBuilder();

    static float CeilAt(float r) => CCeilLow + (RIn + 0.12f - r) * (CCeilHigh - CCeilLow) / (RIn + 0.12f - CColumn);
    static float RoofAt(float r) => CEave + 0.08f + (ROut - r) * Mathf.Tan(CPitch * Mathf.Deg2Rad);
    static float HX(float r, float bearing) => RX + r * Mathf.Sin(bearing * Mathf.Deg2Rad);
    static float HZ(float r, float bearing) => RZ + r * Mathf.Cos(bearing * Mathf.Deg2Rad);
    Vector3 HP(float r, float bearing, float y) => S(HX(r, bearing), y, HZ(r, bearing));      // (in the shop's own frame only)
    // the shop's coordinates of a point given in the back frame (Hall(BackBearing): x along the partition, z out to it)
    static float KX(float lx, float lz) => RX + lx * Mathf.Cos(BackBearing * Mathf.Deg2Rad) + lz * Mathf.Sin(BackBearing * Mathf.Deg2Rad);
    static float KZ(float lx, float lz) => RZ - lx * Mathf.Sin(BackBearing * Mathf.Deg2Rad) + lz * Mathf.Cos(BackBearing * Mathf.Deg2Rad);

    // ---- turned frames ----
    readonly Stack<(Vector3, Vector3, Vector3, float)> frames = new Stack<(Vector3, Vector3, Vector3, float)>();
    // a frame at (x, y, z) of the one in use, turned 'turn' degrees clockwise seen from above
    void Push(float x, float y, float z, float turn)
    {
        if (frames.Count == 0) { baseO = o3; baseR = rgt; baseF = fwd; turned = true; }
        frames.Push((o3, rgt, fwd, shopYaw));
        float a = turn * Mathf.Deg2Rad;
        Vector3 o = o3 + rgt * x + up * y + fwd * z, f = fwd * Mathf.Cos(a) + rgt * Mathf.Sin(a), r = rgt * Mathf.Cos(a) - fwd * Mathf.Sin(a);
        o3 = o; fwd = f; rgt = r; shopYaw += turn;
    }
    void Pop()
    {
        var (o, r, f, yaw) = frames.Pop();
        o3 = o; rgt = r; fwd = f; shopYaw = yaw;
        if (frames.Count == 0) turned = false;
    }
    void Hall(float bearing) => Push(RX, 0f, RZ, bearing);                                         // (from the shop's own frame)
    void HallAt(float bearing, float radius) => Push(HX(radius, bearing), 0f, HZ(radius, bearing), bearing);
    // for the terrace's own things that stand against the round wall: 1 the bench under the window right of the porch,
    // 2 the bins behind the kitchen's corner
    void CarretaFrame(int which)
    {
        if (which == 1) HallAt(Bay0 + Bay, ApOut);
        else HallAt(Bay0 + 7f * Bay, ApOut + 1.4f);
    }

    // how far out a point of the shop's frame is, measured square to the nearest bay's wall (compare with ApIn, ApOut)
    static float Reach(float x, float z)
    {
        float u = x - RX, v = z - RZ, r = Mathf.Sqrt(u * u + v * v);
        float a = Mathf.Repeat(Mathf.Atan2(u, v) * Mathf.Rad2Deg - Bay0 + Bay * 0.5f, Bay) - Bay * 0.5f;
        return r * Mathf.Cos(a * Mathf.Deg2Rad);
    }
    static float BackZ(float x, float z) => (x - RX) * Mathf.Sin(BackBearing * Mathf.Deg2Rad) + (z - RZ) * Mathf.Cos(BackBearing * Mathf.Deg2Rad);
    // a rectangle of floor: 1 wholly in the hall's part (0 the dining room, 1 the kitchen), 0 wholly out, -1 across an edge
    static int HallCell(float xa, float xb, float za, float zb, int part)
    {
        float nx = Mathf.Clamp(RX, xa, xb) - RX, nz = Mathf.Clamp(RZ, za, zb) - RZ;
        if (nx * nx + nz * nz > (RIn + 0.02f) * (RIn + 0.02f)) return 0;
        bool allIn = true, allSide = true, anySide = false;
        for (int i = 0; i < 4; i++)
        {
            float x = (i & 1) == 0 ? xa : xb, z = (i & 2) == 0 ? za : zb;
            allIn &= Reach(x, z) <= ApIn + 0.24f;
            bool side = part == 0 ? BackZ(x, z) <= PartD : BackZ(x, z) >= PartD;
            allSide &= side; anySide |= side;
        }
        if (!anySide) return 0;
        return allIn && allSide ? 1 : -1;
    }
    static bool HallEdge(float x, float z, int part) => Reach(x, z) <= ApIn + 0.11f && (part == 0 ? BackZ(x, z) <= PartD : BackZ(x, z) >= PartD);

    // A level surface tiled over x0..x1, z0..z1 of the frame wherever 'where' says so (1 in, 0 out, -1 across the edge:
    // such a piece is cut finer, and the smallest kept if 'edge' takes its middle); 'below': a ceiling
    void TiledWhere(MeshBuilder mb, float y, float x0, float x1, float z0, float z1, string name, System.Func<float, float, float, float, int> where, System.Func<float, float, bool> edge, bool below = false, Color? tint = null)
    {
        float t = Mt(name);
        for (float tx = x0; tx < x1 - 0.001f; tx += t)
            for (float tz = z0; tz < z1 - 0.001f; tz += t)
                WhereCell(mb, y, tx, Mathf.Min(x1, tx + t), tz, Mathf.Min(z1, tz + t), tx, tz, t, name, where, edge, below, tint);
    }
    void WhereCell(MeshBuilder mb, float y, float xa, float xb, float za, float zb, float tx, float tz, float t, string name, System.Func<float, float, float, float, int> where, System.Func<float, float, bool> edge, bool below, Color? tint)
    {
        int w = where(xa, xb, za, zb);
        if (w == 0) return;
        float size = Mathf.Max(xb - xa, zb - za), xm = (xa + xb) * 0.5f, zm = (za + zb) * 0.5f;
        if (w == 1 ? size <= 0.61f : size <= 0.16f)
        {
            if (w != 1 && !edge(xm, zm)) return;
            if (below) Pic(mb, S(xm, y, zm), rgt, -fwd, xb - xa, zb - za, name, tint, false, (xa - tx) / t, (xb - tx) / t, (tz + t - zb) / t, (tz + t - za) / t);
            else Pic(mb, S(xm, y, zm), rgt, fwd, xb - xa, zb - za, name, tint, false, (xa - tx) / t, (xb - tx) / t, (za - tz) / t, (zb - tz) / t);
            return;
        }
        WhereCell(mb, y, xa, xm, za, zm, tx, tz, t, name, where, edge, below, tint);
        WhereCell(mb, y, xm, xb, za, zm, tx, tz, t, name, where, edge, below, tint);
        WhereCell(mb, y, xa, xm, zm, zb, tx, tz, t, name, where, edge, below, tint);
        WhereCell(mb, y, xm, xb, zm, zb, tx, tz, t, name, where, edge, below, tint);
    }

    // A cone's surface (or a level ring's) about the upright line through 'axis': from its outer ring (rA, at height yA)
    // in to its inner (rB at yB), tiled with 'name' up the slope and round it; seen from above, or 'below'
    void Cone(MeshBuilder mb, Vector3 axis, float rA, float yA, float rB, float yB, string name, Color? tint = null, bool below = false)
    {
        Vector4 r = R(name);
        float tile = Mt(name), run = rA - rB, rise = yB - yA, slope = Mathf.Sqrt(run * run + rise * rise);
        Color col = tint ?? White;
        int rings = Mathf.Max(1, Mathf.CeilToInt(slope / tile - 0.01f));
        for (int i = 0; i < rings; i++)
        {
            float f0 = Mathf.Min(1f, i * tile / slope), f1 = Mathf.Min(1f, (i + 1) * tile / slope);
            float ra = Mathf.Lerp(rA, rB, f0), rb = Mathf.Lerp(rA, rB, f1), ya = Mathf.Lerp(yA, yB, f0), yb = Mathf.Lerp(yA, yB, f1);
            int n = Mathf.Max(4, Mathf.RoundToInt(2f * Mathf.PI * ra / tile)), sub = Mathf.Max(1, Mathf.CeilToInt(40f / n));
            float v1 = (f1 - f0) * slope / tile;
            for (int j = 0; j < n * sub; j++)
            {
                float a0 = 2f * Mathf.PI * j / (n * sub), a1 = 2f * Mathf.PI * (j + 1) / (n * sub);
                Vector3 d0 = new Vector3(Mathf.Sin(a0), 0f, Mathf.Cos(a0)), d1 = new Vector3(Mathf.Sin(a1), 0f, Mathf.Cos(a1));
                float u0 = (j % sub) / (float)sub, u1 = (j % sub + 1) / (float)sub;
                Vector3 p00 = axis + d0 * ra + up * ya, p10 = axis + d1 * ra + up * ya, p11 = axis + d1 * rb + up * yb, p01 = axis + d0 * rb + up * yb;
                Vector3 nrm = ((d0 + d1).normalized * rise + up * run).normalized;
                if (below) nrm = -nrm;
                Color c = Shade(col, (p00 + p11) * 0.5f, nrm);
                QuadUVOut(mb, p00, p10, p11, p01, new Vector2(Mathf.Lerp(r.x, r.z, u0), r.y), new Vector2(Mathf.Lerp(r.x, r.z, u1), r.y),
                    new Vector2(Mathf.Lerp(r.x, r.z, u1), Mathf.Lerp(r.y, r.w, v1)), new Vector2(Mathf.Lerp(r.x, r.z, u0), Mathf.Lerp(r.y, r.w, v1)), c, nrm);
            }
        }
    }
    // an upright round wall about the line through 'axis', from y0 to y1, tiled; seen from outside
    void Drum(MeshBuilder mb, Vector3 axis, float radius, float y0, float y1, string name, Color? tint = null, int facets = 24)
    {
        Vector4 r = R(name);
        float tile = Mt(name);
        Color col = tint ?? White;
        int n = Mathf.Max(1, Mathf.RoundToInt(2f * Mathf.PI * radius / tile)), sub = Mathf.Max(1, Mathf.CeilToInt((float)facets / n));
        for (float ya = y0; ya < y1 - 0.001f; ya += tile)
        {
            float yb = Mathf.Min(y1, ya + tile), v1 = (yb - ya) / tile;
            for (int j = 0; j < n * sub; j++)
            {
                float a0 = 2f * Mathf.PI * j / (n * sub), a1 = 2f * Mathf.PI * (j + 1) / (n * sub);
                Vector3 d0 = new Vector3(Mathf.Sin(a0), 0f, Mathf.Cos(a0)), d1 = new Vector3(Mathf.Sin(a1), 0f, Mathf.Cos(a1));
                float u0 = (j % sub) / (float)sub, u1 = (j % sub + 1) / (float)sub;
                Vector3 p00 = axis + d0 * radius + up * ya, p10 = axis + d1 * radius + up * ya, p11 = axis + d1 * radius + up * yb, p01 = axis + d0 * radius + up * yb;
                Vector3 nrm = (d0 + d1).normalized;
                Color c = Shade(col, (p00 + p11) * 0.5f + nrm * 0.05f, nrm);
                QuadUVOut(mb, p00, p10, p11, p01, new Vector2(Mathf.Lerp(r.x, r.z, u0), r.y), new Vector2(Mathf.Lerp(r.x, r.z, u1), r.y),
                    new Vector2(Mathf.Lerp(r.x, r.z, u1), Mathf.Lerp(r.y, r.w, v1)), new Vector2(Mathf.Lerp(r.x, r.z, u0), Mathf.Lerp(r.y, r.w, v1)), c, nrm);
            }
        }
    }

    // a quad with a picture's coordinates, wound to be seen from 'outward'
    static void QuadUVOut(MeshBuilder mb, Vector3 c0, Vector3 c1, Vector3 c2, Vector3 c3, Vector2 u0, Vector2 u1, Vector2 u2, Vector2 u3, Color col, Vector3 outward)
    {
        if (Vector3.Dot(Vector3.Cross(c3 - c0, c1 - c0), outward) >= 0f) mb.QuadUV(c0, c1, c2, c3, u0, u1, u2, u3, col, col, col, col);
        else mb.QuadUV(c0, c3, c2, c1, u0, u3, u2, u1, col, col, col, col);
    }
    // a material's coordinates for a point 'a' metres along and 'y' metres up a wall, kept inside one repeat
    Vector2 WallUV(string name, float a, float y, float aBase, float yBase)
    {
        Vector4 r = R(name);
        float t = Mt(name);
        float u = Mathf.Clamp01((a - aBase) / t), v = Mathf.Clamp01((y - yBase) / t);
        return new Vector2(Mathf.Lerp(r.x, r.z, u), Mathf.Lerp(r.y, r.w, v));
    }
    // boards standing upright (the atlas has them running along u): a w x h wall piece centred at c, 'along' to the right
    void Upright(MeshBuilder mb, Vector3 c, Vector3 along, float w, float h, string name, Color? tint = null)
        => Tiled(mb, c, up, -along, h, w, name, tint);

    // a hanging star lantern of punched tin: a core with fourteen points, lit from inside (the glow mesh); with 'inset'
    // its eight shorter points are coloured glass
    void TinStar(Vector3 c, float radius, Color colour, float phase, float hang, Color? inset = null)
    {
        var dirs = new List<Vector3> { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
        foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) dirs.Add(new Vector3(sx, sy, sz).normalized);
        var uv = new Vector2(1f, phase);
        int k = 0;
        foreach (Vector3 d in dirs)
        {
            bool axis = k++ < 6;
            float reach = radius * (axis ? 1f : 0.72f), root = radius * 0.3f, half = radius * (axis ? 0.2f : 0.16f);
            Vector3 p1 = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized, p2 = Vector3.Cross(d, p1);
            Vector3 tip = c + d * reach, b0 = c + d * root;
            Vector3[] ring = { b0 + p1 * half, b0 + p2 * half, b0 - p1 * half, b0 - p2 * half };
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = ring[i], bq = ring[(i + 1) % 4];
                Color shade = Scale(axis || !inset.HasValue ? colour : inset.Value, 0.75f + 0.25f * ((i + k) % 2));
                if (Vector3.Dot(Vector3.Cross(tip - a, bq - a), (a + bq) * 0.5f - c) >= 0f) glow.QuadUV(a, bq, tip, tip, uv, uv, uv, uv, shade, shade, shade, shade);
                else glow.QuadUV(a, tip, tip, bq, uv, uv, uv, uv, shade, shade, shade, shade);
            }
        }
        Kit.AddGlow(glow, c, Vector3.one * radius * 0.5f, 30f, colour, phase);
        Strut(soft, c + up * radius, c + up * (radius + hang), 0.008f, 0.008f, Black);
    }

    // a rattan pendant lamp: a woven ball open underneath, a warm glow inside, its cord to the ceiling
    void RattanLamp(Vector3 c, float radius, float cord, bool marker)
    {
        var rs = new List<float>(); var ys = new List<float>();
        for (int i = 0; i <= 7; i++) { float a = Mathf.Lerp(-0.9f, 1.45f, i / 7f); rs.Add(radius * Mathf.Cos(a)); ys.Add(radius * Mathf.Sin(a)); }
        Lathe(soft, c, rs.ToArray(), ys.ToArray(), "woven", null, 12);
        Kit.AddGlow(glow, c + up * (-radius * 0.5f), new Vector3(radius * 0.9f, radius * 0.5f, radius * 0.9f), shopYaw, Warm, c.x + c.z);
        Strut(soft, c + up * radius, c + up * (radius + cord), 0.012f, 0.012f, Black);
        if (marker) Lamp(c - up * (radius + 0.1f), "FFC07A", 4.5f, 1.3f);
    }

    // chips in their basket and a bowl of salsa, on a table at 'at' (the table top)
    void ChipsAndSalsa(Vector3 at)
    {
        Lathe(soft, at, new[] { 0.09f, 0.13f }, new[] { 0f, 0.06f }, "pipe_iron", Black, 12);
        Disc(soft, at + up * 0.062f, up, fwd, 0.135f, "chips_top", null, 16);
        Vector3 bowl = at + Dir(0.2f, 0f, 0.1f);
        Lathe(soft, bowl, new[] { 0.035f, 0.065f }, new[] { 0f, 0.035f }, "white", B(240, 238, 232), 12);
        Disc(soft, bowl + up * 0.036f, up, fwd, 0.066f, "salsa_top", null, 14);
    }

    // a wooden chair with a red seat pad, at foot c, facing 'facing' (a world yaw); its seat for the game
    void CChair(Vector3 c, float facing)
    {
        Quaternion q = Quaternion.Euler(0f, facing, 0f);
        Color wood = B(96, 58, 36);
        foreach (var (dx, dz) in new[] { (-0.19f, -0.19f), (0.19f, -0.19f), (-0.19f, 0.19f), (0.19f, 0.19f) }) Strut(dine, c + q * new Vector3(dx, 0f, dz), c + q * new Vector3(dx * 0.95f, 0.44f, dz * 0.95f), 0.035f, 0.035f, wood);
        Kit.AddBox(dine, c + up * 0.42f, new Vector3(0.44f, 0.04f, 0.44f), wood, facing);
        Kit.AddBox(dine, c + up * 0.46f, new Vector3(0.4f, 0.035f, 0.4f), B(168, 34, 40), facing);
        foreach (int sd in new[] { -1, 1 }) Strut(dine, c + q * new Vector3(sd * 0.19f, 0.44f, -0.19f), c + q * new Vector3(sd * 0.19f, 1.0f, -0.23f), 0.035f, 0.035f, wood);
        foreach (float y in new[] { 0.66f, 0.92f }) Strut(dine, c + q * new Vector3(-0.19f, y, -0.215f), c + q * new Vector3(0.19f, y, -0.215f), 0.07f, 0.02f, wood, up);
        for (int k = -1; k <= 1; k++) Strut(dine, c + q * new Vector3(k * 0.1f, 0.66f, -0.213f), c + q * new Vector3(k * 0.1f, 0.92f, -0.225f), 0.03f, 0.015f, wood);
        Seat("Table Chair", c + up * 0.55f, facing, -0.06f, -0.03f);
    }


    // ================= build =================
    float entZL, entZR, entT0, entT1, entOZL, entOZR, entO0, entO1;      // where the porch runs into bay 0: see CPlan
    // what hangs from the ceiling: (distance from the middle, bearing, height, kind: 0 a tin star, 1 a rattan globe, 2 a
    // copper tassel lamp; size; tone of a star: 0..2 gold with red, green, blue glass, 3 silver, 4 amber, 5 gold with orange; a real lamp)
    static readonly (float r, float bearing, float y, int kind, float size, int tone, bool lamp)[] CHung =
    {
        (5.45f, Bay0 + 2f * Bay, 2.3f, 0, 0.2f, 0, false), (5.45f, Bay0 + 3f * Bay, 2.35f, 1, 0.2f, 0, true), (5.45f, Bay0 + 4f * Bay, 2.25f, 0, 0.22f, 4, false),
        (5.45f, Bay0 + 5f * Bay, 2.35f, 1, 0.2f, 0, true), (5.45f, Bay0 + 6f * Bay, 2.3f, 0, 0.2f, 2, false), (5.45f, Bay0 + 13f * Bay, 2.3f, 0, 0.21f, 1, true),
        (5.45f, Bay0 + 14f * Bay, 2.35f, 1, 0.2f, 0, false),
        (3.35f, 22f, 2.5f, 0, 0.26f, 5, true), (3.35f, 68f, 2.6f, 2, 0.2f, 0, false), (3.35f, 112f, 2.45f, 0, 0.24f, 1, true), (3.35f, 146f, 2.55f, 1, 0.22f, 0, false),
        (3.35f, 298f, 2.5f, 0, 0.25f, 2, true),
        (2.45f, 352f, 3.0f, 0, 0.3f, 0, false), (4.5f, 322f, 2.75f, 0, 0.18f, 3, false), (2.5f, 45f, 3.1f, 0, 0.16f, 1, false), (2.4f, 95f, 3.05f, 0, 0.2f, 3, false),
        (4.3f, 3f, 2.85f, 1, 0.24f, 0, false), (2.6f, 262f, 3.0f, 0, 0.22f, 4, false), (4.25f, 128f, 2.7f, 0, 0.17f, 0, false), (2.35f, 150f, 3.15f, 2, 0.18f, 0, false),
        (4.4f, 48f, 2.9f, 0, 0.15f, 3, false), (4.35f, 90f, 2.8f, 0, 0.19f, 5, false), (2.5f, 305f, 3.15f, 2, 0.17f, 0, false), (4.5f, 276f, 2.85f, 0, 0.16f, 0, false),
    };
    static readonly float[] CTables = { 22f, 68f, 112f, 146f, 298f };      // the tables round the island: their bearings
    const float CTableR = 3.35f;

    protected void BuildCarreta(PuzzleBuilder builder)
    {
        b = builder;
        carreta = true;
        ceilSplit = 0f; ceilFront = 3.5f; ceilBack = 3.5f;
        rootPos = b.Root.transform.position;
        string dir = "Assets/Textures/Carreta/";
        var importer = UnityEditor.AssetImporter.GetAtPath(dir + "CarretaAtlas.png") as UnityEditor.TextureImporter;
        var nimporter = UnityEditor.AssetImporter.GetAtPath(dir + "CarretaNormals.png") as UnityEditor.TextureImporter;
        if (importer == null || nimporter == null || !File.Exists(dir + "CarretaAtlas.json")) throw new System.Exception("No La Carreta atlas in " + dir + ": run tools\\carreta_art.py");
        // (anisotropic filtering since 2026-12-21: floors and table tops are seen at a shallow angle and blurred there)
        if (importer.wrapMode != TextureWrapMode.Clamp || importer.maxTextureSize < 4096 || importer.alphaIsTransparency || !importer.mipmapEnabled || importer.anisoLevel != 8)
        { importer.wrapMode = TextureWrapMode.Clamp; importer.maxTextureSize = 4096; importer.alphaIsTransparency = false; importer.mipmapEnabled = true; importer.anisoLevel = 8; importer.SaveAndReimport(); }
        if (nimporter.textureType != UnityEditor.TextureImporterType.NormalMap || nimporter.maxTextureSize < 4096 || nimporter.wrapMode != TextureWrapMode.Clamp || nimporter.anisoLevel != 8)
        { nimporter.textureType = UnityEditor.TextureImporterType.NormalMap; nimporter.maxTextureSize = 4096; nimporter.wrapMode = TextureWrapMode.Clamp; nimporter.anisoLevel = 8; nimporter.SaveAndReimport(); }
        var colours = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "CarretaAtlas.png");
        var normals = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "CarretaNormals.png");
        LoadAtlas(dir + "CarretaAtlas.json");

        snowy = IsleKit.Snowy(b); bare = IsleKit.Bare(b);
        System.Func<string, Color, float, Material> room = (name, light, level) => b.ShaderMaterial("BWM/Picture", name, m =>
        {
            m.SetTexture("_MainTex", colours); m.SetTexture("_NormalMap", normals); m.SetFloat("_Indoor", 1f);
            m.SetColor("_RoomColor", light); m.SetFloat("_RoomLevel", level); m.SetVector("_RoomDir", new Vector4(0.2f, 1f, 0.35f, 0f));
            m.SetFloat("_Lamps", 1f);      // every lamp of the hall lights it, not four to a mesh (2026-12-21: BwmRooms.hlsl, Winter Walk's RoomLights)
        });
        Material dining = room("Carreta Dining", new Color(1f, 0.85f, 0.68f), 0.62f);
        Material kitchen = room("Carreta Kitchen", new Color(0.95f, 0.97f, 1f), 0.8f);
        Material outside = b.ShaderMaterial("BWM/Picture", "Carreta Outside", m => { m.SetTexture("_MainTex", colours); m.SetTexture("_NormalMap", normals); m.SetFloat("_Indoor", 0f); m.SetFloat("_Lamps", 1f); });
        Material glowMat = b.ShaderMaterial("BWM/FairyLight", "Lantern Glow", m => { m.SetFloat("_Twinkle", 0.1f); m.SetFloat("_Glow", 1.8f); m.SetFloat("_Speed", 3.1f); });
        Material bulbMat = b.ShaderMaterial("BWM/FairyLight", "Carreta Bulbs", m => { m.SetFloat("_Twinkle", 0.04f); m.SetFloat("_Glow", 1.2f); m.SetFloat("_Speed", 2f); });
        Material glassMat = b.ShaderMaterial("BWM/Picture", "Carreta Glass", m =>
        {
            // (premultiplied since 2026-12-21, BwmPicture.shader: a pane's highlights and the sky it mirrors are not thinned by its own faintness)
            m.SetFloat("_AlphaMode", 1f); m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Indoor", 0f); m.renderQueue = 3000; m.SetFloat("_Lamps", 1f);
            m.SetFloat("_Cull", 0f); m.SetColor("_Tint", new Color(0.62f, 0.72f, 0.76f, 0.14f)); m.SetFloat("_Gloss", 0.95f); m.SetFloat("_Shine", 1.4f);
        });

        Vector2 front = At(ShopFront, 0f);
        // On the east terrace (both restaurants standing) the deck is raised over the ground: the island lowers its ground
        // under the south-west terrace only, and here the plateau's edge runs under the building, where the ground as drawn
        // swells a little above the summit's level before it falls away. A ramp at the terrace's head takes the path up.
        lift = 0f;
        if (SummitTerrace.IsBoth)
        {
            float high = rootPos.y;
            for (float u = TerraceFrom - 0.5f; u <= TerraceTo + 0.5f; u += 1f)
                for (float v = -TerraceHalf - 0.5f; v <= TerraceHalf + 0.5f; v += 1f)
                {
                    Vector2 w = At(u, v);
                    if (b.SurfaceAt(w.x, w.y, out float gy) && gy > high) high = gy;
                }
            lift = Mathf.Max(0.3f, high - rootPos.y + 0.14f);
            Debug.Log("[BWM] La Carreta: the east terrace (bearing " + Bearing + ", " + Sdk.F(TerraceFrom) + " to " + Sdk.F(TerraceTo) + " m out); the ground under it rises " + Sdk.F(high - rootPos.y) + " m over the summit's level, so its deck stands " + Sdk.F(lift) + " m up");
        }
        o3 = new Vector3(front.x, rootPos.y + lift, front.y);
        fwd = new Vector3(-Out.x, 0f, -Out.y);
        rgt = Vector3.Cross(Vector3.up, fwd).normalized;
        shopYaw = Bearing + 180f;

        CPlan();
        CHall();
        CPorch();
        CRoof();
        COutside();
        CIsland();
        CDining();
        CBar();
        CKitchen();
        if (frames.Count != 0) throw new System.Exception("La Carreta: a turned frame was left in use");
        Terrace();
        if (SummitTerrace.IsBoth)
        {
            // its own pad back to the plaza, on the forecourt's open side (the south-west terrace's is the disc golf pack's)
            Vector3 at = S(9.5f, 0f, Mathf.Min(2.6f, ShopFront - TerraceFrom - 1.6f));
            IsleKit.TeleportBooth(b, "Carreta", "Plaza", "ToPlaza", at.x, at.z, Mathf.Atan2(Side.x, Side.y) * Mathf.Rad2Deg, false, lift);
        }

        // for Winter Walk: where it does not snow, and where the room's own baked light is all the light there is
        var indoors = new GameObject("Indoors Carreta");
        indoors.transform.SetParent(b.Root.transform, false);
        indoors.transform.position = S(RX, 2.5f, RZ + 0.35f) + rootPos;
        indoors.transform.rotation = Quaternion.Euler(0f, shopYaw, 0f);
        indoors.transform.localScale = new Vector3(2f * ROut + 0.1f, 5.2f, 2f * ROut + 0.8f);

        b.MeshPiece("Carreta Shell", shell.ToMesh(), snowy, true);
        b.MeshPiece("Carreta Front", face.ToMesh(true), outside, true);
        b.MeshPiece("Carreta Paving", deck.ToMesh(true), outside, false);
        b.MeshPiece("Carreta Mural", mural.ToMesh(true), outside, false);
        b.MeshPiece("Carreta Sign", roadSign.ToMesh(true), outside, false);
        b.MeshPiece("Carreta Dining", dine.ToMesh(true), dining, true);
        b.MeshPiece("Carreta Dining Things", soft.ToMesh(true), dining, false);
        b.MeshPiece("Carreta Kitchen", kit.ToMesh(true), kitchen, true);
        b.MeshPiece("Carreta Lamps", glow.ToMesh(), glowMat, false);
        b.MeshPiece("Carreta Bulbs", bulbs.ToMesh(), bulbMat, false);
        Piece panes = b.MeshPiece("Carreta Glass", glass.ToMesh(), glassMat, true);
        panes.Go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        CItems();
        if (missing.Count > 0) Debug.LogWarning("[BWM] La Carreta: the atlas has no " + string.Join(", ", missing));
        Debug.Log("[BWM] La Carreta: a round hall " + Sdk.F(2f * ROut) + " m across on a terrace " + Sdk.F(TerraceTo - TerraceFrom) + " m out from the summit at bearing " + Bearing + ", floor at " + Sdk.F(rootPos.y + lift) + " m; " + lightMarkers + " lamps, " + seats + " seats");
    }

    // where a line x = const of the shop's frame meets bay 0's wall plane (at apothem 'ap'): its z; and how far along
    // that bay's wall the point is (the bay's own x)
    static float Bay0Z(float x, float ap) => RZ + (ap - (x - RX) * Mathf.Sin(Bay0 * Mathf.Deg2Rad)) / Mathf.Cos(Bay0 * Mathf.Deg2Rad);
    static float Bay0T(float x, float z) => (x - RX) * Mathf.Cos(Bay0 * Mathf.Deg2Rad) - (z - RZ) * Mathf.Sin(Bay0 * Mathf.Deg2Rad);

    // the entrance's lines, and the baked shading's lists (walls, what stands on the floor, where lamps hang)
    void CPlan()
    {
        entZL = Bay0Z(VL + VIn, ApIn); entZR = Bay0Z(VR - VIn, ApIn); entT0 = Bay0T(VL + VIn, entZL); entT1 = Bay0T(VR - VIn, entZR);
        entOZL = Bay0Z(VL, ApOut); entOZR = Bay0Z(VR, ApOut); entO0 = Bay0T(VL, entOZL); entO1 = Bay0T(VR, entOZR);
        for (int k = 0; k < 16; k++)
        {
            float b0 = Bay0 + (k - 0.5f) * Bay, b1 = b0 + Bay;
            walls.Add(new Vector4(HX(RIn, b0), HZ(RIn, b0), HX(RIn, b1), HZ(RIn, b1)));
            walls.Add(new Vector4(HX(IslandR, b0), HZ(IslandR, b0), HX(IslandR, b1), HZ(IslandR, b1)));
        }
        walls.Add(new Vector4(KX(-PartD, PartD), KZ(-PartD, PartD), KX(PartD, PartD), KZ(PartD, PartD)));
        walls.Add(new Vector4(VL + VIn, -0.3f, VL + VIn, entZL));
        walls.Add(new Vector4(VR - VIn, -0.3f, VR - VIn, entZR));
        foreach (int k in new[] { 2, 3, 4, 5, 6, 13, 14 }) blobs.Add(new Vector4(HX(5.5f, Bay0 + k * Bay), HZ(5.5f, Bay0 + k * Bay), 1.0f, 1.0f));
        foreach (float a in CTables) blobs.Add(new Vector4(HX(CTableR, a), HZ(CTableR, a), 0.75f, 0.75f));
        blobs.Add(new Vector4(KX(2.5f, 2.9f), KZ(2.5f, 2.9f), 1.8f, 0.6f));
        foreach (var l in CHung) if (l.lamp) pools.Add(new Vector2(HX(l.r, l.bearing), HZ(l.r, l.bearing)));
        pools.Add(new Vector2(HX(2.2f, Bay0), HZ(2.2f, Bay0)));
    }

    // a dining wall seen from the room: pine boards to the sills' height, mango stucco to the header's, dusk above;
    // 'along' runs to the right looking at it
    void CWall(Vector3 foot, Vector3 along, float length, float from, float top)
    {
        if (length < 0.02f) return;
        void band(float lo, float hi, bool boards, Color tint)
        {
            lo = Mathf.Max(lo, from); hi = Mathf.Min(hi, top);
            if (hi - lo < 0.005f) return;
            Vector3 c = foot + up * ((lo + hi) * 0.5f);
            if (boards) Upright(dine, c, along, length, hi - lo, "pine", tint);
            else Tiled(dine, c, along, up, length, hi - lo, "stucco", tint);
        }
        band(0f, CSill, true, CPine);
        band(CSill, CHead, false, CMango);
        band(CHead, 99f, false, CDusk);
    }
    // a stucco wall seen from outside: a salmon base, cream above
    void CExt(Vector3 foot, Vector3 along, float length, float from, float top)
    {
        if (length < 0.02f) return;
        if (from < 0.5f) Tiled(face, foot + up * ((from + Mathf.Min(0.5f, top)) * 0.5f), along, up, length, Mathf.Min(0.5f, top) - from, "stucco", CSalmon);
        if (top > 0.5f) Tiled(face, foot + up * ((Mathf.Max(0.5f, from) + top) * 0.5f), along, up, length, top - Mathf.Max(0.5f, from), "stucco", CCream);
    }
    // in a bay's frame: its wall from x0 to x1, inside and out
    void CInner(float x0, float x1, float from, float top) => CWall(S((x0 + x1) * 0.5f, 0f, ApIn), rgt, x1 - x0, from, top);
    void COuter(float x0, float x1, float from, float top) => CExt(S((x0 + x1) * 0.5f, 0f, ApOut), -rgt, x1 - x0, from, top);

    // ================= the hall: floors, ceilings, the sixteen bays, the partition =================
    void CHall()
    {
        Vector3 axis = S(RX, 0f, RZ);
        float x0 = RX - RIn - 0.3f, x1 = RX + RIn + 0.3f, z0 = RZ - RIn - 0.3f, z1 = RZ + RIn + 0.3f;
        shading = true;
        TiledWhere(dine, 0.005f, x0, x1, z0, z1, "saltillo", (a, c, d, e) => HallCell(a, c, d, e, 0), (x, z) => HallEdge(x, z, 0));
        TiledWhere(kit, 0.005f, x0, x1, z0, z1, "concrete", (a, c, d, e) => HallCell(a, c, d, e, 1), (x, z) => HallEdge(x, z, 1));
        TiledWhere(kit, CKitCeil, x0, x1, z0, z1, "white", (a, c, d, e) => HallCell(a, c, d, e, 1), (x, z) => HallEdge(x, z, 1), true, B(206, 206, 204));
        // the black padded ceiling, rising from the walls to the column
        Cone(dine, axis, RIn + 0.12f, CCeilLow, CColumn - 0.05f, CCeilHigh, "ceiling_tuft", null, true);
        shading = false;
        for (int k = 0; k < 16; k++) CBay(k);
        CPartition();
    }

    void CBay(int k)
    {
        float bearing = Bay0 + k * Bay, top = CCeilLow + 0.2f;
        bool kitchen = k >= 8 && k <= 11, window = k != 0 && k != 12 && !kitchen;
        Hall(bearing);
        shading = true;
        if (k == 0)
        {
            // the entrance: the porch's passage comes through this wall (CPorch)
            CInner(-HalfIn, entT0, 0f, top);
            CInner(entT1, HalfIn, 0f, top);
            CInner(entT0, entT1, VCeil, top);
        }
        else if (kitchen)
        {
            Tiled(kit, S(0f, 0.9f, ApIn), rgt, up, 2f * HalfIn, 1.8f, "tile_white");
            Tiled(kit, S(0f, (1.8f + CKitCeil) * 0.5f, ApIn), rgt, up, 2f * HalfIn, CKitCeil - 1.8f, "white", B(236, 232, 222));
        }
        else if (window)
        {
            CInner(-HalfIn, -CWinHalf, 0f, top);
            CInner(CWinHalf, HalfIn, 0f, top);
            CInner(-CWinHalf, CWinHalf, 0f, CSill);
            CInner(-CWinHalf, CWinHalf, CHead, top);
        }
        else CInner(-HalfIn, HalfIn, 0f, top);
        shading = false;
        if (k == 0)
        {
            COuter(-HalfOut, entO0, 0f, CEave);
            COuter(entO1, HalfOut, 0f, CEave);
            COuter(entO0, entO1, VCeil, CEave);
        }
        else if (window)
        {
            COuter(-HalfOut, -CWinHalf, 0f, CEave);
            COuter(CWinHalf, HalfOut, 0f, CEave);
            COuter(-CWinHalf, CWinHalf, 0f, CSill);
            COuter(-CWinHalf, CWinHalf, CHead, CEave);
        }
        else COuter(-HalfOut, HalfOut, 0f, CEave);
        if (k != 0) Kit.AddBox(shell, S(0f, 0.5f, ApOut + 0.02f), new Vector3(2f * HalfOut + 0.05f, 0.05f, 0.04f), Kit.Dry(Scale(CSalmon, 0.85f)), shopYaw);
        if (window) CWindow(k);
        if (!kitchen)
        {
            // the header beam from post to post, the line of light lying on it (green round the room, red by the bar)
            TBox(soft, 0f, CHead, ApIn - 0.06f, 2f * HalfIn + 0.02f, 0.2f, 0.12f, "timber", CDarkWood, null, 0f, true);
            bool bar = k >= 12 && k <= 13;
            Kit.AddGlow(bulbs, S(0f, CHead + 0.225f, ApIn - 0.05f), new Vector3(2f * HalfIn - 0.04f, 0.035f, 0.035f), shopYaw, bar ? new Color(1f, 0.16f, 0.12f) : new Color(0.2f, 1f, 0.35f), k * 0.21f);
        }
        if (k == 0)
        {
            // the way out, marked over the opening
            Vector3 c = S((entT0 + entT1) * 0.5f, VCeil + 0.2f, ApIn - 0.03f);
            Pic(soft, c, rgt, up, 0.5f, 0.24f, "exit_sign", new Color(1.3f, 1.3f, 1.3f));
            Kit.AddBox(soft, c + fwd * 0.02f - up * 0.14f, new Vector3(0.54f, 0.28f, 0.03f), B(30, 30, 32), shopYaw);
        }
        Pop();
        // the pine post at this bay's right-hand corner (none between two of the kitchen's bays)
        if (!kitchen || k == 11)
        {
            Hall(bearing + Bay * 0.5f);
            TBox(dine, 0f, 0f, RIn - 0.09f, 0.17f, CHead + 0.2f, 0.16f, "pine", Scale(CPine, 0.82f));
            Pop();
        }
    }

    // a window, in its bay's frame: slatted blinds let down inside (some drawn part of the way up), glass in the middle
    // of the wall, a white frame outside, its reveals, a stone sill outside and a pine board inside
    void CWindow(int k)
    {
        float mid = (CSill + CHead) * 0.5f, h = CHead - CSill, w = 2f * CWinHalf, zg = ApIn + 0.15f;
        bool raised = k % 4 == 1;
        float drop = raised ? h * 0.56f : h;
        shading = true;
        Tiled(dine, S(0f, CHead - drop * 0.5f, ApIn + 0.03f), rgt, up, w, drop, "blinds");
        shading = false;
        Tiled(face, S(0f, CHead - drop * 0.5f, ApIn + 0.09f), -rgt, up, w, drop, "blinds", Scale(White, 0.72f));
        Box(dine, 0f, CHead - drop - 0.02f, ApIn + 0.03f, w - 0.02f, 0.035f, 0.03f, B(150, 120, 84));
        Box(soft, 0f, CHead - 0.07f, ApIn - 0.005f, w + 0.04f, 0.07f, 0.07f, B(170, 138, 96));
        Pic(glass, S(0f, mid, zg), -rgt, up, w, h, "white");
        if (raised) Pic(glass, S(0f, mid, zg - 0.01f), rgt, up, w, h, "white");
        Vector4 wr = R("white");
        Vector2 uv = new Vector2((wr.x + wr.z) * 0.5f, (wr.y + wr.w) * 0.5f);
        Color reveal = Scale(CTrim, 0.9f), lining = B(150, 112, 76);
        foreach (int sd in new[] { -1, 1 })
        {
            TexQuadOut(face, S(sd * CWinHalf, CSill, ApOut), S(sd * CWinHalf, CSill, zg), S(sd * CWinHalf, CHead, zg), S(sd * CWinHalf, CHead, ApOut), uv, reveal, -rgt * sd);
            TexQuadOut(dine, S(sd * CWinHalf, CSill, ApIn), S(sd * CWinHalf, CSill, zg), S(sd * CWinHalf, CHead, zg), S(sd * CWinHalf, CHead, ApIn), uv, lining, -rgt * sd);
        }
        foreach (var (y, n) in new[] { (CSill, up), (CHead, -up) })
        {
            TexQuadOut(face, S(-CWinHalf, y, ApOut), S(CWinHalf, y, ApOut), S(CWinHalf, y, zg), S(-CWinHalf, y, zg), uv, reveal, n);
            TexQuadOut(dine, S(-CWinHalf, y, ApIn), S(CWinHalf, y, ApIn), S(CWinHalf, y, zg), S(-CWinHalf, y, zg), uv, lining, n);
        }
        float zf = ApOut - 0.06f;
        foreach (int sd in new[] { -1, 1 }) Strut(face, S(sd * (CWinHalf - 0.035f), CSill, zf), S(sd * (CWinHalf - 0.035f), CHead, zf), 0.07f, 0.07f, CTrim, fwd);
        foreach (float y in new[] { CSill + 0.035f, CHead - 0.035f }) Strut(face, S(-CWinHalf, y, zf), S(CWinHalf, y, zf), 0.07f, 0.07f, CTrim, fwd);
        Strut(face, S(0f, CSill, zf), S(0f, CHead, zf), 0.05f, 0.05f, CTrim, fwd);
        Strut(face, S(-CWinHalf, mid + 0.3f, zf), S(CWinHalf, mid + 0.3f, zf), 0.05f, 0.04f, CTrim, fwd);
        Kit.AddBox(shell, S(0f, CSill - 0.07f, ApOut + 0.05f), new Vector3(w + 0.2f, 0.07f, 0.16f), CTrim, shopYaw);
        TBox(dine, 0f, CSill - 0.04f, ApIn - 0.06f, w + 0.12f, 0.04f, 0.14f, "pine", Scale(CPine, 0.8f), null, 0f, true);
    }

    // the partition between the room and the kitchen, from the corner of bays 7 and 8 to that of bays 11 and 12: the bar's
    // plank wall on the left, the kitchen's doorway, the pass
    void CPartition()
    {
        Hall(BackBearing);
        float zd = PartD - 0.11f, zk = PartD + 0.11f, top = 3.75f;
        shading = true;
        Tiled(dine, S((0.6f + PartD) * 0.5f, top * 0.5f, zd), rgt, up, PartD - 0.6f, top, "counter_planks");
        CWall(S(0.15f, 0f, zd), rgt, 0.9f, 0f, top);
        CWall(S(-0.8f, 0f, zd), rgt, 1.0f, 2.1f, top);
        CWall(S(-1.6f, 0f, zd), rgt, 0.6f, 0f, top);
        CWall(S(-2.8f, 0f, zd), rgt, 1.8f, 0f, 1.05f);
        CWall(S(-2.8f, 0f, zd), rgt, 1.8f, 1.9f, top);
        CWall(S((-3.7f - PartD) * 0.5f, 0f, zd), rgt, PartD - 3.7f, 0f, top);
        void tiled(float xa, float xb, float from, float to)
        {
            float xm = (xa + xb) * 0.5f, w = xb - xa;
            if (from < 1.8f) Tiled(kit, S(xm, (from + Mathf.Min(1.8f, to)) * 0.5f, zk), -rgt, up, w, Mathf.Min(1.8f, to) - from, "tile_white");
            if (to > 1.8f) Tiled(kit, S(xm, (Mathf.Max(1.8f, from) + to) * 0.5f, zk), -rgt, up, w, to - Mathf.Max(1.8f, from), "white", B(236, 232, 222));
        }
        tiled(-PartD, -3.7f, 0f, CKitCeil); tiled(-3.7f, -1.9f, 0f, 1.05f); tiled(-3.7f, -1.9f, 1.9f, CKitCeil);
        tiled(-1.9f, -1.3f, 0f, CKitCeil); tiled(-1.3f, -0.3f, 2.1f, CKitCeil); tiled(-0.3f, PartD, 0f, CKitCeil);
        shading = false;
        Color lining = Scale(CPine, 0.85f);
        foreach (float x in new[] { -1.33f, -0.27f }) TBox(dine, x, 0f, PartD, 0.06f, 2.1f, 0.26f, "pine", lining);
        TBox(dine, -0.8f, 2.1f, PartD, 1.12f, 0.06f, 0.26f, "pine", lining, null, 0f, true);
        TBox(dine, -0.8f, 0f, PartD, 1.0f, 0.012f, 0.26f, "stainless");
        foreach (float x in new[] { -3.72f, -1.88f }) TBox(dine, x, 1.05f, PartD, 0.05f, 0.85f, 0.25f, "pine", lining);
        TBox(dine, -2.8f, 1.9f, PartD, 1.89f, 0.05f, 0.25f, "pine", lining, null, 0f, true);
        Pop();
    }

    // ================= the porch: the door in its place on the path, a passage into bay 0 =================
    void CPorch()
    {
        float xl = VL + VIn, xr = VR - VIn, xm = (VL + VR) * 0.5f;
        // outside: the sides back to the hall's wall, the front round the door, the gable
        CExt(S(VL, 0f, entOZL * 0.5f), -fwd, -entOZL, 0f, VTop);
        CExt(S(VR, 0f, entOZR * 0.5f), fwd, -entOZR, 0f, VTop);
        CExt(S((VL + DoorL) * 0.5f, 0f, 0f), -rgt, DoorL - VL, 0f, VTop);
        CExt(S((DoorR + VR) * 0.5f, 0f, 0f), -rgt, VR - DoorR, 0f, VTop);
        CExt(S((DoorL + DoorR) * 0.5f, 0f, 0f), -rgt, DoorR - DoorL, DoorTop + 0.08f, VTop);
        QuadUVOut(face, S(VL, VTop, 0f), S(VR, VTop, 0f), S(xm, VRidge, 0f), S(xm, VRidge, 0f), WallUV("stucco", 0f, 0f, 0f, 0f), WallUV("stucco", 2f, 0f, 0f, 0f),
            WallUV("stucco", 1f, 0.55f, 0f, 0f), WallUV("stucco", 1f, 0.55f, 0f, 0f), CCream, fwd);
        foreach (var (xa, xb) in new[] { (VL - 0.02f, DoorL), (DoorR, VR + 0.02f) })      // (the moulding, not across the doorway: a bar at knee height stops everybody)
            Kit.AddBox(shell, S((xa + xb) * 0.5f, 0.5f, 0.02f), new Vector3(xb - xa, 0.05f, 0.04f), Kit.Dry(Scale(CSalmon, 0.85f)), shopYaw);
        // inside: the passage's walls, floor and ceiling, through to the hall
        shading = true;
        CWall(S(xl, 0f, (-0.3f + entZL) * 0.5f), fwd, -0.3f - entZL, 0f, VCeil);
        CWall(S(xr, 0f, (-0.3f + entZR) * 0.5f), -fwd, -0.3f - entZR, 0f, VCeil);
        CWall(S((xl + DoorL) * 0.5f, 0f, -0.3f), rgt, DoorL - xl, 0f, VCeil);
        CWall(S((DoorR + xr) * 0.5f, 0f, -0.3f), rgt, xr - DoorR, 0f, VCeil);
        CWall(S((DoorL + DoorR) * 0.5f, 0f, -0.3f), rgt, DoorR - DoorL, DoorTop + 0.08f, VCeil);
        // (the passage's floor lies a hair under the hall's, which covers it wherever the two overlap)
        Tiled(dine, S((xl + xr) * 0.5f, 0.003f, (-0.3f + entZL - 0.3f) * 0.5f), rgt, fwd, xr - xl, -entZL, "saltillo");
        Tiled(dine, S((DoorL + DoorR) * 0.5f, 0.004f, -0.15f), rgt, fwd, DoorR - DoorL, 0.3f, "saltillo");
        {
            Vector4 cr = R("ceiling_black");
            Color c = Shade(White, S(xm, VCeil, -1f), -up);
            QuadUVOut(dine, S(xl, VCeil, -0.3f), S(xr, VCeil, -0.3f), S(xr, VCeil, entZR), S(xl, VCeil, entZL), new Vector2(cr.x, cr.y), new Vector2(cr.z, cr.y), new Vector2(cr.z, cr.w), new Vector2(cr.x, cr.w), c, -up);
        }
        shading = false;
        // the door: a pine frame through the wall, the leaf standing open along the passage, a wreath on it
        Color frame = Scale(CPine, 0.8f);
        foreach (float x in new[] { DoorL + 0.03f, DoorR - 0.03f }) TBox(face, x, 0f, -0.15f, 0.06f, DoorTop + 0.08f, 0.32f, "pine", frame);
        TBox(face, (DoorL + DoorR) * 0.5f, DoorTop, -0.15f, DoorR - DoorL, 0.08f, 0.32f, "pine", frame, null, 0f, true);
        {
            float x = DoorL + 0.08f, z0 = -0.3f, w = DoorR - DoorL - 0.12f, z1 = z0 - w, zm = (z0 + z1) * 0.5f;
            TBox(dine, x + 0.0225f, 0f, zm, 0.045f, DoorTop - 0.02f, w, "pine", Scale(CPine, 0.7f));
            Pic(dine, S(x + 0.047f, DoorTop * 0.5f, zm), fwd, up, w, DoorTop - 0.02f, "door_pine");
            Pic(dine, S(x - 0.002f, DoorTop * 0.5f, zm), -fwd, up, w, DoorTop - 0.02f, "door_pine", null, true);
            Ring(dine, S(x + 0.06f, 1.02f, z1 + 0.12f), rgt, 0.06f, 0.014f, Iron, 10);
            Wreath(S(x + 0.06f, 1.2f, zm), rgt, 0.2f);
        }
        // its roof: two planes of clay tiles under snow to a ridge over the door's line, running back into the cone
        {
            const float over = 0.22f, zf = 0.32f, zb = -2.3f;
            float fall = (VRidge - VTop) / (xm - VL), ye = VTop - over * fall, half = xm - VL + over, slope = Mathf.Sqrt(half * half + (VRidge - ye) * (VRidge - ye));
            foreach (int sd in new[] { -1, 1 })
            {
                Vector3 upv = (rgt * (-sd * half) + up * (VRidge - ye)).normalized, c = S(xm + sd * half * 0.5f, (ye + VRidge) * 0.5f, (zf + zb) * 0.5f);
                Tiled(face, c, fwd * sd, upv, zf - zb, slope, "roof_tile");
                Vector3 n = Vector3.Cross(upv, fwd * sd).normalized, hs = upv * (slope * 0.5f), hz = fwd * ((zf - zb) * 0.5f);
                Color snow = new Color(0.93f, 0.95f, 1f, 1f);
                QuadOut(shell, c - hs * 0.55f - hz + n * 0.08f, c - hs * 0.55f + hz + n * 0.08f, c + hs + hz + n * 0.08f, c + hs - hz + n * 0.08f, n, snow);
                QuadOut(shell, c - hs * 0.55f - hz, c - hs * 0.55f + hz, c - hs * 0.55f + hz + n * 0.08f, c - hs * 0.55f - hz + n * 0.08f, -upv, snow);
                QuadOut(shell, c - hs * 0.55f + hz, c + hs + hz, c + hs + hz + n * 0.08f, c - hs * 0.55f + hz + n * 0.08f, fwd, snow);
                Strut(shell, S(xm + sd * half, ye - 0.05f, zf), S(xm, VRidge - 0.05f, zf), 0.16f, 0.04f, Kit.Dry(CBrown), up);
                Strut(shell, S(xm + sd * half, ye - 0.06f, zf), S(xm + sd * half, ye - 0.06f, zb + 0.6f), 0.14f, 0.04f, Kit.Dry(CBrown), up);
            }
            // a lantern under the gable
            Kit.AddBox(shell, S(xm, VTop - 0.32f, 0.14f), new Vector3(0.04f, 0.3f, 0.04f), Iron, shopYaw);
            Glow(glow, xm, VTop - 0.5f, 0.14f, 0.18f, 0.24f, 0.18f, Warm, 0.6f);
            Lamp(S(xm, 2.2f, 0.9f), "FFAA5A", 4.5f, 1.1f);
        }
    }

    // ================= the roof: a cone of clay tiles under snow, the chimney through its peak =================
    void CRoof()
    {
        Vector3 axis = S(RX, 0f, RZ);
        float yE = RoofAt(REave), yC = RoofAt(0.75f), tan = Mathf.Tan(CPitch * Mathf.Deg2Rad);
        Cone(face, axis, REave, yE, 0.75f, yC, "roof_tile");
        System.Func<float, Vector3> dir = a => new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        System.Func<float, float, Vector3> on = (r, a) => axis + dir(a) * r + up * RoofAt(r);
        Color snow = new Color(0.93f, 0.95f, 1f, 1f), soffit = Kit.Dry(B(236, 230, 214)), fascia = Kit.Dry(CBrown);
        const int seg = 64;
        const float deep = 0.09f;
        // the snow lying on it: from a ragged line part of the way down to the chimney, a hand deep, with a lip
        System.Func<float, float> edge = a => REave * (0.63f + 0.05f * Mathf.Sin(a * 3f + 1f) + 0.03f * Mathf.Sin(a * 7f + 2f));
        for (int k = 0; k < seg; k++)
        {
            float a0 = 2f * Mathf.PI * k / seg, a1 = 2f * Mathf.PI * (k + 1) / seg;
            Vector3 n0 = (dir(a0) * tan + up).normalized, n1 = (dir(a1) * tan + up).normalized;
            Vector3 e0 = on(edge(a0), a0), e1 = on(edge(a1), a1), t0 = on(0.75f, a0), t1 = on(0.75f, a1);
            QuadOut(shell, e0 + n0 * deep, e1 + n1 * deep, t1 + n1 * deep, t0 + n0 * deep, up, snow);
            QuadOut(shell, e0, e1, e1 + n1 * deep, e0 + n0 * deep, dir((a0 + a1) * 0.5f), snow);
            // the soffit under the overhang, the fascia
            Vector3 d0 = dir(a0), d1 = dir(a1);
            float ys = yE - 0.12f;
            QuadOut(shell, axis + d0 * (ApOut - 0.05f) + up * ys, axis + d0 * REave + up * ys, axis + d1 * REave + up * ys, axis + d1 * (ApOut - 0.05f) + up * ys, -up, soffit);
            QuadOut(shell, axis + d0 * REave + up * (yE - 0.2f), axis + d1 * REave + up * (yE - 0.2f), axis + d1 * REave + up * (yE + 0.03f), axis + d0 * REave + up * (yE + 0.03f), dir((a0 + a1) * 0.5f), fascia);
        }
        // the chimney: the room's stone column come through, a slab on it
        Drum(face, axis, 0.82f, yC - 0.4f, yC + 1.35f, "stone_stack", null, 16);
        Kit.AddDisc(shell, axis + up * (yC + 1.35f), 0.98f, 0.12f, Granite, 16);
        // (2026-12-21) smoke rises from it: Winter Walk's FireDriver lets a grey wisp out of every "Chimney Smoke ..." mark
        var smokeAt = new GameObject("Chimney Smoke Carreta");
        smokeAt.transform.SetParent(b.Root.transform, false);
        smokeAt.transform.position = axis + up * (yC + 1.6f) + rootPos;
        // icicles round the front of the eave
        var random = new System.Random(11);
        for (float deg = -95f; deg < 95f; deg += 1.6f + 2.6f * (float)random.NextDouble())
        {
            float a = (shopYaw + Bay0 * 0.5f + deg) * Mathf.Deg2Rad, l = 0.12f + 0.3f * (float)random.NextDouble();
            Vector3 topp = axis + dir(a) * (REave + 0.01f) + up * (yE - 0.2f), side = Vector3.Cross(up, dir(a)) * 0.025f;
            QuadOut(shell, topp - side, topp + side, topp - up * l, topp - up * l, dir(a), new Color(0.85f, 0.92f, 1f, 1f));
            QuadOut(shell, topp - side, topp + side, topp - up * l, topp - up * l, -dir(a), new Color(0.85f, 0.92f, 1f, 1f));
        }
        // lights under the eave, all the way round but for the porch
        var posts = new List<Vector3>();
        for (int k = 0; k <= 15; k++)
        {
            float deg = Bay0 + Bay * 0.6f + k * (360f - Bay * 1.2f) / 15f;
            posts.Add(axis + dir((shopYaw + deg) * Mathf.Deg2Rad) * (REave + 0.05f) + up * (yE - 0.3f));
        }
        Kit.LightString(b, "Carreta Eave Lights", posts, 0.1f, 0.28f, false, false, 141);
    }

    // ================= outside: the painting, the road sign, lanterns, drifts =================
    void COutside()
    {
        // the cart painting over the side patio, folded over the corner of bays 11 and 12, a lamp on a swan neck over each half
        foreach (int k in new[] { 11, 12 })
        {
            Hall(Bay0 + k * Bay);
            float xc = k == 11 ? HalfOut - 1.05f : -HalfOut + 1.05f;
            Pic(mural, S(xc, 1.75f, ApOut + 0.012f), -rgt, up, 2.1f, 2.1f, "mural", null, false, k == 11 ? 0.5f : 0f, k == 11 ? 1f : 0.5f, 0f, 1f);
            Strut(shell, S(xc, 2.95f, ApOut), S(xc, 3.02f, ApOut + 0.45f), 0.025f, 0.025f, Iron);
            Lathe(face, S(xc, 2.9f, ApOut + 0.5f), new[] { 0.14f, 0.08f, 0.03f }, new[] { 0f, 0.1f, 0.14f }, "white", Iron, 10);
            Kit.AddGlow(glow, S(xc, 2.91f, ApOut + 0.5f), new Vector3(0.16f, 0.02f, 0.16f), shopYaw, Warm, k);
            Lamp(S(xc, 2.5f, ApOut + 1.3f), "FFD8A8", 5.5f, 1.6f);
            Pop();
        }
        // the road sign: a tall pole at the head of the terrace, the name on both faces, lit from a bar above each
        {
            float px = 1.7f, pz = Mathf.Min(16.3f, ShopFront - TerraceFrom - 1.1f), top = 6.2f, sw = 3.0f, sh = 1.5f;
            Kit.AddBox(shell, S(px, 0f, pz), new Vector3(0.5f, 0.25f, 0.5f), Granite, shopYaw);
            CylAlong(face, S(px, 0.2f, pz), S(px, top, pz), 0.11f, "pipe_iron", Black, 10);
            TBox(face, px, top - sh - 0.2f, pz, sw + 0.12f, sh + 0.12f, 0.16f, "white", B(24, 24, 26), null, 0f, true);
            Pic(roadSign, S(px, top - sh * 0.5f - 0.14f, pz + 0.082f), -rgt, up, sw, sh, "sign_pole");
            Pic(roadSign, S(px, top - sh * 0.5f - 0.14f, pz - 0.082f), rgt, up, sw, sh, "sign_pole");
            foreach (int sd in new[] { -1, 1 })
            {
                Strut(shell, S(px - sw * 0.4f, top + 0.12f, pz + sd * 0.4f), S(px + sw * 0.4f, top + 0.12f, pz + sd * 0.4f), 0.05f, 0.05f, Iron);
                foreach (float x in new[] { -sw * 0.4f, sw * 0.4f }) Strut(shell, S(px + x, top - 0.05f, pz), S(px + x, top + 0.12f, pz + sd * 0.4f), 0.025f, 0.025f, Iron);
                Glow(glow, px, top + 0.08f, pz + sd * 0.4f, sw * 0.7f, 0.02f, 0.04f, Warm, sd);
            }
            Lamp(S(px, top - 0.4f, pz + 1.1f), "FFE6C0", 5.0f, 1.8f);
            Lamp(S(px, top - 0.4f, pz - 1.1f), "FFE6C0", 5.0f, 1.8f);
        }
        // paper-bag lanterns up both sides of the path, a candle in each
        float head = ShopFront - TerraceFrom;      // (the terrace's head: 17.5 m out from the door, 3.5 on the east terrace)
        for (float z = 2.6f; z < head - 1.9f || z < 2.7f; z += 1.4f)
            foreach (float x in new[] { -3.42f, -1.38f })
            {
                Glow(glow, x, 0.13f, z, 0.17f, 0.22f, 0.12f, new Color(1f, 0.66f, 0.3f), x * 3f + z);
                Box(face, x, 0.24f, z, 0.175f, 0.012f, 0.125f, B(206, 170, 120));
            }
        if (lift > 0.2f)      // (and on the snow either side of the ramp's foot)
            foreach (float z in new[] { head + 1.6f, head + 3.2f, head + 4.8f })
                foreach (float x in new[] { -4.3f, -0.5f })
                {
                    Glow(glow, x, 0.13f - lift - 0.05f, z, 0.17f, 0.22f, 0.12f, new Color(1f, 0.66f, 0.3f), x * 3f + z);
                    Box(face, x, 0.24f - lift - 0.05f, z, 0.175f, 0.012f, 0.125f, B(206, 170, 120));
                }
        Lamp(S(-2.4f, 0.5f, Mathf.Min(6f, head - 0.6f)), "FFA850", 5.0f, 0.9f);
        Lamp(S(-2.4f, 0.5f, head > 13f ? 12f : head + 3f), "FFA850", 5.0f, 0.9f);
        // snow drifted against the wall round the back
        int drift = 0;
        foreach (float deg in new[] { Bay0 + 5f * Bay, Bay0 + 8f * Bay, Bay0 + 10f * Bay, Bay0 + 13f * Bay })
        {
            HallAt(deg, ApOut + 0.45f);
            Piece mound = b.MeshPiece("Carreta Drift " + (++drift), Kit.Mound(1.1f, 0.42f, 40 + drift), snowy, false);
            mound.Transform.position = S(0f, -0.05f, 0f) + rootPos;
            mound.Transform.rotation = Quaternion.Euler(0f, shopYaw + 90f, 0f);
            mound.Transform.localScale = new Vector3(0.7f, 1f, 1.9f);
            Pop();
        }
        // window spill: warm light on the snow in front
        HallAt(Bay0 + 2f * Bay, ApOut + 1.2f);
        Lamp(S(0f, 1.6f, 0f), "FFAA5A", 5.0f, 1.2f);
        Pop();
    }

    // ================= the middle: the stone column and its island =================
    static float SnowAt(float r) => 0.5f + (IslandR - 0.36f - r) / (IslandR - 0.36f - CColumn + 0.02f) * 0.18f;      // the island's snow

    void CIsland()
    {
        Vector3 axis = S(RX, 0f, RZ);
        shading = true;
        Drum(dine, axis, CColumn, 0f, CCeilHigh + 0.05f, "stone_stack", null, 18);
        Drum(dine, axis, IslandR, 0f, 0.46f, "stone_stack", null, 30);
        shading = false;
        // its cap of rough timber, bark on the outer edge
        Cone(dine, axis, IslandR + 0.06f, 0.5f, IslandR - 0.36f, 0.5f, "timber", B(176, 132, 90));
        Drum(dine, axis, IslandR + 0.06f, 0.43f, 0.5f, "bark", null, 30);
        var random = new System.Random(21);
        for (int k = 0; k < 30; k++)
        {
            float a0 = k * 12f, r0 = IslandR + 0.05f + 0.03f * (float)random.NextDouble();
            CylAlong(dine, HP(r0, a0 - 1f, 0.47f), HP(r0 + 0.02f, a0 + 13f, 0.47f), 0.04f + 0.014f * (float)random.NextDouble(), "bark");
        }
        // snow heaped up to the stone, in lumps
        Color snow = B(246, 248, 252);
        Cone(dine, axis, IslandR - 0.36f, 0.5f, CColumn - 0.02f, 0.68f, "white", snow);
        for (int k = 0; k < 16; k++)
        {
            float a = k * 23f + 9f, rr = 0.84f + 0.3f * (float)random.NextDouble();
            Kit.AddBall(soft, HP(rr, a, SnowAt(rr) - 0.03f), 0.07f + 0.05f * (float)random.NextDouble(), snow);
        }
        // the tall slim flocked tree against the column, looking at the door
        CTree(HP(1.12f, Bay0, SnowAt(1.12f) - 0.02f), 2.85f, 0.4f);
        Lamp(HP(2.2f, Bay0, 1.9f), "FFD9A6", 4.5f, 1.2f);
        // presents at its foot
        CPresent(1.2f, Bay0 + 24f, SnowAt(1.2f), 20f, 0.3f, 0.2f, 0.24f, B(190, 30, 40), true);
        CPresent(1.14f, Bay0 + 40f, SnowAt(1.14f), -30f, 0.22f, 0.26f, 0.22f, B(232, 186, 70), true);
        CPresent(1.24f, Bay0 - 23f, SnowAt(1.24f), 10f, 0.26f, 0.16f, 0.3f, B(190, 30, 40), true);
        CPresent(1.1f, Bay0 - 40f, SnowAt(1.1f), 50f, 0.2f, 0.2f, 0.2f, B(40, 130, 70), false);
        CPresent(1.3f, Bay0 + 6f, SnowAt(1.3f), -15f, 0.18f, 0.12f, 0.18f, B(232, 186, 70), false);
        // the little village round the rest of the island, its windows lit; bottle-brush trees between the houses
        Color[] wallsC = { B(232, 224, 206), B(190, 60, 50), B(214, 190, 140), B(120, 150, 170), B(236, 232, 226), B(170, 110, 70), B(200, 64, 56), B(226, 214, 180) };
        Color[] roofsC = { B(246, 248, 252), B(96, 60, 44), B(246, 248, 252), B(150, 50, 44), B(70, 90, 80), B(246, 248, 252), B(246, 248, 252), B(110, 70, 50) };
        for (int k = 0; k < 8; k++)
        {
            float deg = Bay0 + 62f + k * 34f, rr = 0.98f + 0.08f * (k % 2);
            float w = 0.2f + 0.05f * (k % 3), h = 0.14f + 0.04f * ((k + 1) % 3);
            CHouse(HP(rr, deg, SnowAt(rr) - 0.01f), shopYaw + deg + (k % 2 == 0 ? 12f : -14f), w, h, 0.18f, wallsC[k], roofsC[k], k == 3);
            Vector3 foot = HP(1.2f, deg + 17f, SnowAt(1.2f) - 0.01f);
            Lathe(soft, foot, new[] { 0.012f, 0.012f, 0.06f, 0.04f, 0.045f, 0.004f }, new[] { 0f, 0.03f, 0.03f, 0.09f, 0.09f, 0.2f }, "flock", null, 8);
        }
        // the folding paper tree with its baubles, on the side to the bar
        {
            Vector3 foot = HP(1.15f, Bay0 + 196f, SnowAt(1.15f) - 0.01f);
            var rs = new List<float>(); var ys = new List<float>();
            for (int i = 0; i < 9; i++) { float rr = 0.21f * (1f - i / 9.5f); rs.Add(rr); ys.Add(i * 0.07f); rs.Add(rr * 0.74f); ys.Add(i * 0.07f + 0.035f); }
            rs.Add(0.005f); ys.Add(0.66f);
            Lathe(soft, foot, rs.ToArray(), ys.ToArray(), "white", B(56, 150, 74), 12);
            Kit.AddBall(soft, foot + up * 0.71f, 0.06f, B(200, 28, 40));
            Kit.AddBall(soft, foot + up * 0.66f + Dir(0.07f, 0f, 0.03f), 0.05f, B(232, 186, 70));
            Kit.AddBall(soft, foot + up * 0.65f + Dir(-0.06f, 0f, -0.04f), 0.05f, B(40, 140, 76));
        }
        // the dark timber collar round the column's top, an iron bull on each face
        Hall(Bay0);
        {
            const float y0 = 3.28f, ch = 0.82f, half = 0.82f;
            Pic(soft, S(0f, y0 + ch * 0.5f, half), -rgt, up, 2f * half, ch, "collar_bull");
            Pic(soft, S(0f, y0 + ch * 0.5f, -half), rgt, up, 2f * half, ch, "collar_bull");
            Pic(soft, S(half, y0 + ch * 0.5f, 0f), fwd, up, 2f * half, ch, "collar_bull");
            Pic(soft, S(-half, y0 + ch * 0.5f, 0f), -fwd, up, 2f * half, ch, "collar_bull");
            Tiled(soft, S(0f, y0, 0f), rgt, -fwd, 2f * half, 2f * half, "wood_dark", B(96, 66, 46));
        }
        Pop();
    }

    // a flocked Christmas tree: tiers of white boughs, warm lights wound round it, baubles, red poinsettias, a star
    void CTree(Vector3 foot, float h, float radius)
    {
        CylAlong(soft, foot, foot + up * (h * 0.12f), 0.035f, "bark");
        const int tiers = 9;
        for (int i = 0; i < tiers; i++)
        {
            float t = i / (float)tiers, y0 = h * (0.08f + 0.86f * t), r0 = radius * (1f - 0.86f * t), th = h * 0.86f / tiers * 1.7f;
            Lathe(soft, foot + up * y0, new[] { r0 * 0.2f, r0, i == tiers - 1 ? 0.006f : r0 * 0.3f }, new[] { 0f, 0f, th }, "flock", null, 12);
        }
        System.Func<float, float> rAt = t => radius * (1f - 0.86f * t);
        for (int k = 0; k < 56; k++)
        {
            float t = k / 56f, a = k * 0.9f, rr = rAt(t) * 0.92f + 0.015f;
            GlowAt(bulbs, foot + up * (h * (0.1f + 0.84f * t)) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rr, 0.03f, 0.03f, 0.03f, Warm, k * 0.37f);
        }
        var random = new System.Random(6);
        Color[] balls = { B(214, 30, 110), B(200, 28, 40), B(232, 186, 70), B(214, 30, 110) };
        for (int k = 0; k < 28; k++)
        {
            float t = 0.04f + 0.84f * (float)random.NextDouble(), a = (float)random.NextDouble() * 6.283f, rr = rAt(t) * 0.9f;
            Kit.AddBall(soft, foot + up * (h * (0.1f + 0.84f * t)) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rr, 0.045f, balls[k % balls.Length]);
        }
        for (int k = 0; k < 7; k++)
        {
            float t = 0.1f + 0.7f * (float)random.NextDouble(), a = k * 0.9f + 0.4f, rr = rAt(t) * 0.95f + 0.02f;
            Vector3 n = new Vector3(Mathf.Cos(a), 0.2f, Mathf.Sin(a)).normalized, c = foot + up * (h * (0.1f + 0.84f * t)) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rr;
            Vector3 p1 = Vector3.Cross(n, up).normalized, p2 = Vector3.Cross(p1, n);
            for (int q = 0; q < 6; q++)
            {
                Vector3 d = p1 * Mathf.Cos(q * 1.047f) + p2 * Mathf.Sin(q * 1.047f);
                Strut(soft, c, c + d * 0.1f + n * 0.02f, 0.05f, 0.006f, Scale(B(206, 26, 36), 0.85f + 0.3f * (q % 2)), Vector3.Cross(n, d));
            }
            Kit.AddBox(soft, c + n * 0.015f - up * 0.012f, Vector3.one * 0.024f, Gold, 0f);
        }
        Kit.AddStar(soft, foot + up * (h + 0.1f), 0.12f, 0.03f, Gold);
    }

    // a little house of the village: walls, a pitched roof, lit windows either side of its door; a steeple for the church
    void CHouse(Vector3 foot, float yaw, float w, float h, float d, Color wall, Color roof, bool steeple)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 x = q * Vector3.right, z = q * Vector3.forward;
        Kit.AddBox(soft, foot, new Vector3(w, h, d), wall, yaw);
        float rise = w * 0.42f;
        Vector3 ridge = foot + up * (h + rise);
        foreach (int sd in new[] { -1, 1 })
        {
            Strut(soft, foot + up * (h - 0.01f) + x * (sd * (w * 0.5f + 0.02f)), ridge, d + 0.04f, 0.016f, roof, z);
            QuadOut(soft, foot + up * h - x * (w * 0.5f) + z * (sd * d * 0.5f), foot + up * h + x * (w * 0.5f) + z * (sd * d * 0.5f), ridge + z * (sd * d * 0.5f), ridge + z * (sd * d * 0.5f), z * sd, wall);
        }
        foreach (float dx in new[] { -0.28f, 0.28f })
            Kit.AddGlow(bulbs, foot + up * (h * 0.6f) + x * (dx * w) + z * (d * 0.5f + 0.004f), new Vector3(w * 0.2f, h * 0.32f, 0.008f), yaw, new Color(1f, 0.78f, 0.36f), dx + w * 7f);
        Kit.AddBox(soft, foot + z * (d * 0.5f + 0.002f), new Vector3(w * 0.18f, h * 0.5f, 0.008f), B(96, 52, 34), yaw);
        if (steeple)
        {
            Kit.AddBox(soft, foot + up * (h + rise * 0.3f) + z * (d * 0.2f), new Vector3(w * 0.32f, h * 0.9f, w * 0.32f), wall, yaw);
            Lathe(soft, foot + up * (h * 1.9f + rise * 0.3f) + z * (d * 0.2f), new[] { w * 0.26f, 0.004f }, new[] { 0f, w * 0.8f }, "white", roof, 4);
        }
    }

    // a wrapped present on the island: 'r' from the middle at 'bearing', turned 'turn'; in the printed paper, or plain
    void CPresent(float r, float bearing, float y, float turn, float w, float h, float d, Color ribbon, bool paper)
    {
        HallAt(bearing, r);
        Push(0f, y, 0f, turn);
        if (paper) TBox(soft, 0f, 0f, 0f, w, h, d, "gift_wrap");
        else Box(soft, 0f, 0f, 0f, w, h, d, B(196, 34, 44));
        Box(soft, 0f, 0f, 0f, w + 0.006f, h + 0.004f, 0.03f, ribbon);
        Box(soft, 0f, 0f, 0f, 0.03f, h + 0.004f, d + 0.006f, ribbon);
        foreach (int sd in new[] { -1, 1 }) Strut(soft, S(0f, h, 0f), S(sd * 0.06f, h + 0.05f, 0f), 0.03f, 0.012f, ribbon, fwd);
        Pop();
        Pop();
    }

    // ================= what hangs from the ceiling =================
    // a copper lamp of fringed tiers, like a fir cone, a warm light under it
    void CopperLamp(Vector3 c, float size, float toCeil)
    {
        var rs = new List<float>(); var ys = new List<float>();
        rs.Add(0.02f); ys.Add(-size * 1.4f);
        for (int i = 0; i < 6; i++)
        {
            float y = -size * 1.4f + i * size * 0.36f, r = size * (0.35f + 0.65f * Mathf.Sin(Mathf.PI * (i + 1) / 7.5f));
            rs.Add(r); ys.Add(y); rs.Add(r * 0.62f); ys.Add(y + size * 0.36f);
        }
        Lathe(soft, c, rs.ToArray(), ys.ToArray(), "copper", new Color(1f, 0.78f, 0.7f), 12);
        Kit.AddGlow(glow, c - up * (size * 1.45f), new Vector3(size * 0.5f, 0.03f, size * 0.5f), shopYaw, Warm, c.x + c.z);
        Strut(soft, c + up * (size * 0.76f), c + up * toCeil, 0.01f, 0.01f, Black);
    }

    void CHang()
    {
        Color gold = new Color(1f, 0.8f, 0.45f), silver = new Color(0.86f, 0.93f, 1f), amber = new Color(1f, 0.66f, 0.3f);
        Color?[] glassC = { new Color(1f, 0.22f, 0.18f), new Color(0.25f, 0.95f, 0.4f), new Color(0.3f, 0.5f, 1f), null, null, new Color(1f, 0.5f, 0.12f) };
        foreach (var l in CHung)
        {
            Vector3 c = HP(l.r, l.bearing, l.y);
            float ceil = CeilAt(l.r), phase = l.r * 3f + l.bearing * 0.07f;
            // the rosette on the ceiling it hangs from
            Lathe(soft, HP(l.r, l.bearing, ceil - 0.11f), new[] { 0.03f, 0.1f, 0.2f, 0.26f, 0.27f }, new[] { -0.02f, 0f, 0.025f, 0.05f, 0.22f }, "pipe_iron", B(84, 76, 68), 14);
            if (l.kind == 0) TinStar(c, l.size, l.tone == 3 ? silver : l.tone == 4 ? amber : gold, phase, ceil - l.y - l.size, glassC[l.tone]);
            else if (l.kind == 1) RattanLamp(c, l.size, ceil - l.y - l.size, false);
            else CopperLamp(c, l.size, ceil - l.y);
            if (l.lamp) Lamp(c - up * (l.size + 0.12f), l.kind == 0 ? "FFC98A" : "FFC07A", 4.5f, 1.0f);
        }
    }

    // a fir garland from a to b (b to the right of a, looking at the wall it hangs on), sagging: lights and baubles in it
    void Garland(Vector3 a, Vector3 bEnd, float sag, int seed)
    {
        const int n = 8;
        Color[] balls = { B(200, 28, 40), B(232, 186, 70), B(40, 130, 70) };
        Vector3 room = Vector3.Cross(up, (bEnd - a).normalized), last = a;
        for (int k = 1; k <= n; k++)
        {
            float t = k / (float)n;
            Vector3 p = Vector3.Lerp(a, bEnd, t) - up * (sag * 4f * t * (1f - t));
            CylAlong(soft, last, p, 0.05f, "flock", new Color(0.5f, 0.78f, 0.5f), 6);
            Vector3 m = (last + p) * 0.5f;
            if ((k + seed) % 2 == 0) Kit.AddBall(soft, m - up * 0.075f + room * 0.01f, 0.036f, balls[(k + seed) % 3]);
            GlowAt(bulbs, m + up * 0.03f + room * 0.045f, 0.022f, 0.022f, 0.022f, Warm, k * 0.7f + seed);
            last = p;
        }
    }

    // a sombrero hung flat on a wall (its crown towards 'n')
    void Sombrero(Vector3 c, Vector3 n, float s)
    {
        Color straw = B(240, 214, 150);
        Disc(soft, c + n * 0.02f, n, up, 0.36f * s, "woven", straw, 20);
        Ring(soft, c + n * 0.03f, n, 0.36f * s, 0.035f * s, B(190, 40, 44), 18);
        CylAlong(soft, c + n * 0.02f, c + n * (0.2f * s), 0.13f * s, "woven", straw, 12);
        Disc(soft, c + n * (0.2f * s), n, up, 0.11f * s, "woven", straw, 12);
        Ring(soft, c + n * 0.06f, n, 0.14f * s, 0.03f * s, B(40, 130, 80), 12);
    }

    // ================= seating =================
    // A booth's divider, on the line between two bays ('bearing'): a pine partition with a timber cap, and against it a
    // bench on its lower-bearing side ('low'), its higher ('high'), or both: black seats under serape cloth, or orange
    void CDivider(float bearing, bool low, bool high, bool serape)
    {
        Hall(bearing);
        const float z0 = 4.85f, z1 = 6.12f;
        float zm = (z0 + z1) * 0.5f, len = z1 - z0;
        Color pineDark = Scale(CPine, 0.78f);
        TBox(dine, 0f, 0f, zm, 0.09f, 1.2f, len, "pine", pineDark);
        TBox(dine, 0f, 1.2f, zm, 0.16f, 0.05f, len + 0.04f, "wood_dark", B(96, 66, 46));
        TBox(dine, 0f, 0f, z0 - 0.04f, 0.2f, 1.28f, 0.09f, "pine", pineDark);
        foreach (int s in new[] { -1, 1 })
        {
            if (s < 0 ? !low : !high) continue;
            TBox(dine, s * 0.265f, 0f, zm, 0.44f, 0.33f, len, "pine", pineDark);
            TBox(dine, s * 0.265f, 0.33f, zm, 0.44f, 0.12f, len - 0.02f, "vinyl", serape ? B(30, 30, 32) : COrange);
            Vector3 lo = S(s * 0.1f, 0.45f, zm), hi = S(s * 0.07f, 1.17f, zm), lean = (hi - lo).normalized;
            Strut(dine, lo, hi, len - 0.02f, 0.08f, serape ? B(60, 40, 30) : COrange, fwd);
            Tiled(dine, (lo + hi) * 0.5f + rgt * (s * 0.043f), fwd * s, lean, len - 0.02f, 0.72f, serape ? "serape" : "vinyl", serape ? (Color?)null : COrange);
            for (int k = 0; k < 2; k++) Seat("Booth Seat", S(s * 0.28f, 0.48f, z0 + 0.34f + k * 0.6f), shopYaw + s * 90f, -0.03f, 0.075f);
        }
        Pop();
    }
    // the table in a booth's bay: pine on a black pedestal, chips and salsa, the caddy at the wall's end
    void CBoothTable(float bearing)
    {
        Hall(bearing);
        const float zc = 5.52f;
        TBox(dine, 0f, 0.705f, zc, 0.7f, 0.04f, 1.2f, "pine", Scale(CPine, 0.9f), null, 0f, true);
        Cyl(dine, S(0f, 0f, zc), 0.05f, 0.705f, "pipe_iron", null, Black, 8);
        Cyl(dine, S(0f, 0f, zc), 0.26f, 0.03f, "pipe_iron", "pipe_iron", Black, 14);
        ChipsAndSalsa(S(-0.06f, 0.746f, zc - 0.25f));
        TBox(soft, 0f, 0.745f, zc + 0.47f, 0.12f, 0.1f, 0.1f, "stainless", null, null, 0.3f);
        Cyl(soft, S(0.13f, 0.745f, zc + 0.47f), 0.02f, 0.09f, "glass_plain", "stainless", B(240, 240, 240), 8);
        Cyl(soft, S(-0.13f, 0.745f, zc + 0.47f), 0.02f, 0.13f, "glass_plain", "white", B(190, 40, 30), 8);      // the hot sauce
        foreach (int sd in new[] { -1, 1 }) Pic(soft, S(sd * 0.2f, 0.747f, zc + 0.12f), rgt, fwd, 0.16f, 0.22f, "menu_cover");
        Pop();
    }
    // a small square table on a black pedestal, a ladder-back chair either side of it
    void CTable(float bearing, float r)
    {
        Hall(bearing);
        TBox(dine, 0f, 0.71f, r, 0.72f, 0.04f, 0.72f, "pine", Scale(CPine, 0.9f), null, 0f, true);
        Cyl(dine, S(0f, 0f, r), 0.045f, 0.71f, "pipe_iron", null, Black, 8);
        Box(dine, 0f, 0f, r, 0.56f, 0.03f, 0.08f, Black);
        Box(dine, 0f, 0f, r, 0.08f, 0.03f, 0.56f, Black);
        ChipsAndSalsa(S(-0.08f, 0.751f, r + 0.12f));
        Disc(soft, S(0.14f, 0.752f, r - 0.17f), up, fwd, 0.12f, "plate_top", null, 16);
        TBox(soft, 0f, 0.75f, r - 0.02f, 0.1f, 0.09f, 0.08f, "stainless", null, null, 0.3f);
        CChair(S(0.62f, 0f, r), shopYaw - 90f);
        CChair(S(-0.62f, 0f, r), shopYaw + 90f);
        Pop();
    }
    // a rail of logs lashed with rope and wound with red tinsel, between two posts (pack-local feet)
    void CLogRail(Vector3 a, Vector3 bEnd)
    {
        Vector3 along = (bEnd - a).normalized, side = Vector3.Cross(up, along);
        float len = (bEnd - a).magnitude;
        foreach (Vector3 p in new[] { a, bEnd })
        {
            CylAlong(dine, p, p + up * 1.04f, 0.065f, "bark");
            Disc(dine, p + up * 1.04f, up, along, 0.065f, "timber", B(190, 150, 104), 10);
        }
        CylAlong(dine, a + up * 0.92f - along * 0.14f, bEnd + up * 0.92f + along * 0.14f, 0.055f, "bark");
        CylAlong(dine, a + up * 0.24f, bEnd + up * 0.24f, 0.045f, "bark");
        CylAlong(soft, a + up * 0.3f + side * 0.05f, bEnd + up * 0.86f + side * 0.05f, 0.038f, "bark");
        CylAlong(soft, a + up * 0.86f - side * 0.05f, bEnd + up * 0.3f - side * 0.05f, 0.038f, "bark");
        foreach (Vector3 p in new[] { a, bEnd })
            foreach (float y in new[] { 0.24f, 0.92f })
                for (int k = -1; k <= 1; k++) Ring(soft, p + up * (y + k * 0.035f), up, 0.072f, 0.02f, CRope, 8);
        for (int k = -1; k <= 1; k++) Ring(soft, (a + bEnd) * 0.5f + up * 0.58f + along * (k * 0.03f), along, 0.075f, 0.02f, CRope, 8);
        // the tinsel, wound round the top rail
        int turns = Mathf.Max(2, Mathf.RoundToInt(len / 0.22f));
        Vector3 last = Vector3.zero;
        for (int k = 0; k <= turns * 6; k++)
        {
            float t = k / (float)(turns * 6), ang = k * Mathf.PI / 3f;
            Vector3 p = Vector3.Lerp(a, bEnd, t) + up * 0.92f + (up * Mathf.Cos(ang) + side * Mathf.Sin(ang)) * 0.075f;
            if (k > 0) Strut(soft, last, p, 0.035f, 0.035f, k % 2 == 0 ? B(206, 24, 36) : B(236, 60, 70));
            last = p;
        }
    }

    // ================= the dining room =================
    void CDining()
    {
        // booths to the right of the door (bays 2 to 6) in serape; on the left (bays 13 and 14) in orange, and a waiting
        // bench in bay 15 looking at the door
        for (int k = 2; k <= 7; k++) CDivider(Bay0 + (k - 0.5f) * Bay, k > 2, k < 7, true);
        for (int k = 2; k <= 6; k++) CBoothTable(Bay0 + k * Bay);
        for (int k = 13; k <= 15; k++) CDivider(Bay0 + (k - 0.5f) * Bay, k > 13, true, false);
        for (int k = 13; k <= 14; k++) CBoothTable(Bay0 + k * Bay);
        foreach (float a in CTables) CTable(a, CTableR);
        CLogRail(HP(2.5f, 315f, 0f), HP(4.25f, 315f, 0f));
        CLogRail(HP(2.5f, 45f, 0f), HP(4.2f, 45f, 0f));
        CHang();
        // fir garlands under the headers, poinsettias on some sills
        foreach (int k in new[] { 1, 2, 3, 4, 5, 6, 13, 14, 15 })
        {
            Hall(Bay0 + k * Bay);
            Garland(S(-HalfIn + 0.14f, CHead + 0.02f, ApIn - 0.16f), S(HalfIn - 0.14f, CHead + 0.02f, ApIn - 0.16f), 0.16f, k);
            if (k % 2 == 1) Poinsettia(S(0.55f, CSill, ApIn - 0.07f), 0.9f);
            Pop();
        }
        // ---- the host stand inside the door, facing it: pine, a glass shelf of sweets, a basket of menus, the specials
        //      board over it in its frame of bulbs ----
        Hall(Bay0 + Bay);
        Push(0f, 0f, 4.95f, -90f);
        {
            float x0 = -0.8f, x1 = 0.8f, zf = 0.3f, zb = -0.3f;
            TBox(dine, 0f, 0f, 0f, x1 - x0, 1.05f, zf - zb, "pine", CPine);
            TBox(dine, 0f, 1.05f, 0f, x1 - x0 + 0.08f, 0.04f, zf - zb + 0.08f, "pine", Scale(CPine, 0.75f));
            Box(dine, 0f, 0f, zf + 0.012f, x1 - x0, 0.12f, 0.02f, B(150, 34, 36));
            TBox(dine, x0 - 0.35f, 0f, 0f, 0.7f, 0.5f, zf - zb, "pine", CPine);
            Pic(glass, S(x0 - 0.35f, 0.82f, 0f), rgt, fwd, 0.66f, zf - zb - 0.06f, "white");
            foreach (var (dx, dye) in new[] { (-0.52f, B(236, 60, 130)), (-0.34f, B(250, 200, 40)), (-0.16f, B(60, 170, 80)) })
            {
                Lathe(soft, S(x0 + dx, 0.5f, 0f), new[] { 0.06f, 0.085f, 0.085f, 0.05f }, new[] { 0f, 0.03f, 0.13f, 0.17f }, "glass_plain", Color.Lerp(dye, White, 0.45f), 10, true, "stainless");
                for (int k = 0; k < 5; k++) Kit.AddBox(soft, S(x0 + dx + 0.03f * Mathf.Cos(k * 1.9f), 0.52f + 0.02f * k, 0.03f * Mathf.Sin(k * 1.9f)), Vector3.one * 0.03f, CPaper[(k * 3) % CPaper.Length], k * 31f);
            }
            Lathe(soft, S(x0 - 0.35f, 0.83f, -0.05f), new[] { 0.05f, 0.11f }, new[] { 0f, 0.05f }, "talavera", null, 12);
            TBox(soft, 0.45f, 1.09f, -0.05f, 0.42f, 0.12f, 0.3f, "woven");
            for (int k = 0; k < 5; k++) Pic(soft, S(0.31f + k * 0.07f, 1.28f, -0.05f), -fwd, up + rgt * 0.25f, 0.3f, 0.2f, "menu_cover");
            Poinsettia(S(-0.5f, 1.09f, 0f), 1.2f);
            Vector3 c = S(0f, 2.3f, 0f);
            TBox(soft, 0f, 1.82f, 0f, 1.02f, 0.96f, 0.05f, "white", B(120, 26, 28), null, 0f, true);
            Pic(soft, c + fwd * 0.027f, -rgt, up, 0.9f, 0.9f, "chalk_specials");
            Pic(soft, c - fwd * 0.027f, rgt, up, 0.9f, 0.9f, "chalk_specials");
            for (int k = 0; k < 28; k++)
            {
                float t = k / 28f * 4f; int side = (int)t; float f = t - side;
                float bx = side == 0 ? Mathf.Lerp(-0.48f, 0.48f, f) : side == 1 ? 0.48f : side == 2 ? Mathf.Lerp(0.48f, -0.48f, f) : -0.48f;
                float by = side == 0 ? 0.45f : side == 1 ? Mathf.Lerp(0.45f, -0.45f, f) : side == 2 ? -0.45f : Mathf.Lerp(-0.45f, 0.45f, f);
                foreach (int fs in new[] { -1, 1 }) GlowAt(bulbs, c + rgt * bx + up * by + fwd * (fs * 0.04f), 0.035f, 0.035f, 0.035f, Warm, k * 0.37f);
            }
            foreach (float dx in new[] { -0.4f, 0.4f }) Strut(soft, c + rgt * dx + up * 0.48f, c + rgt * dx + up * (CeilAt(4.95f) - 2.3f), 0.01f, 0.01f, Black);
            Lamp(c + fwd * 0.6f, "FFC88C", 3.5f, 1.2f);
        }
        Pop();
        Pop();
        // ---- the servers' station in bay 7: a pine cabinet with the tea urns and glasses; a tall clay jar of branches ----
        Hall(Bay0 + 7f * Bay);
        {
            float z = ApIn - 0.3f;
            TBox(dine, 0.25f, 0f, z, 1.3f, 0.86f, 0.5f, "pine", CPine);
            TBox(dine, 0.25f, 0.86f, z, 1.36f, 0.04f, 0.56f, "wood_dark", B(70, 50, 40));
            foreach (float x in new[] { -0.1f, 0.3f })
            {
                Cyl(dine, S(x, 0.9f, z), 0.12f, 0.36f, "stainless", "stainless", null, 12);
                Strut(soft, S(x, 0.98f, z - 0.12f), S(x, 0.96f, z - 0.2f), 0.02f, 0.02f, Black);
            }
            for (int k = 0; k < 6; k++) Lathe(soft, S(0.62f + (k % 3) * 0.09f, 0.9f, z - 0.1f + (k / 3) * 0.09f), new[] { 0.03f, 0.04f }, new[] { 0f, 0.13f }, "glass_plain", B(225, 235, 240), 8);
            Vector3 foot = S(-0.85f, 0f, ApIn - 0.42f);
            Lathe(dine, foot, new[] { 0.14f, 0.24f, 0.27f, 0.2f, 0.1f, 0.13f }, new[] { 0f, 0.2f, 0.5f, 0.75f, 0.86f, 0.92f }, "stucco", CClay, 14);
            var random = new System.Random(5);
            for (int k = 0; k < 9; k++)
            {
                float a = k * 0.7f, leanOut = 0.1f + 0.25f * (float)random.NextDouble();
                Vector3 tip = foot + up * (1.6f + 0.5f * (float)random.NextDouble()) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * leanOut;
                Strut(soft, foot + up * 0.9f, tip, 0.012f, 0.012f, B(120, 96, 76));
                Strut(soft, Vector3.Lerp(foot + up * 0.9f, tip, 0.6f), Vector3.Lerp(foot + up * 0.9f, tip, 0.85f) + new Vector3(Mathf.Sin(a), 0.1f, Mathf.Cos(a)) * 0.15f, 0.008f, 0.008f, B(120, 96, 76));
            }
        }
        Pop();
        // ---- on the windowless wall by the bar (bay 12): a sombrero in a wreath ----
        Hall(Bay0 + 12f * Bay);
        Wreath(S(0f, 1.72f, ApIn - 0.03f), -fwd, 0.42f);
        Sombrero(S(0f, 1.72f, ApIn - 0.02f), -fwd, 0.8f);
        Pop();
    }

    // ================= the bar (in the back frame: x along the partition, to the left of the room; z out to it) =================
    void CBar()
    {
        Hall(BackBearing);
        float x0 = 0.9f, x1 = 4.1f, zf = 2.7f, zb = 3.25f, xm = (x0 + x1) * 0.5f, len = x1 - x0, zm = (zf + zb) * 0.5f, wallZ = PartD - 0.11f;
        // the counter: rough planks to the room, a dark glossy top with a rolled edge, a brass foot rail
        TBox(dine, xm, 0f, zm, len, 1.06f, zb - zf, "counter_planks");
        TBox(dine, xm, 1.06f, zm, len + 0.08f, 0.05f, zb - zf + 0.18f, "wood_dark", B(70, 50, 40));
        CylAlong(dine, S(x0, 0.2f, zf - 0.14f), S(x1, 0.2f, zf - 0.14f), 0.025f, "copper", Gold, 8);
        for (int k = 0; k < 4; k++) Strut(dine, S(x0 + 0.3f + k * 0.87f, 0.2f, zf - 0.14f), S(x0 + 0.3f + k * 0.87f, 0.2f, zf), 0.02f, 0.02f, Gold);
        // four stools
        for (int k = 0; k < 4; k++)
        {
            float x = 1.35f + k * 0.8f, z = zf - 0.42f;
            Cyl(dine, S(x, 0.76f, z), 0.17f, 0.06f, "vinyl", "vinyl", CBurgundy, 14);
            Cyl(dine, S(x, 0f, z), 0.03f, 0.76f, "pipe_iron", null, Black, 8);
            Cyl(dine, S(x, 0f, z), 0.2f, 0.02f, "pipe_iron", "pipe_iron", Black, 14);
            Ring(dine, S(x, 0.3f, z), up, 0.15f, 0.018f, Chrome, 12);
            Seat("Bar Stool", S(x, 0.9f, z), shopYaw, -0.08f, 0f);
        }
        // on the counter: a tap tower, glasses, limes in a bowl, chips, the till's screen, two slush machines
        {
            Vector3 c = S(2.05f, 1.11f, zm + 0.1f);
            Cyl(dine, c, 0.05f, 0.34f, "stainless", "stainless", null, 10);
            CylAlong(dine, c + up * 0.34f - rgt * 0.3f, c + up * 0.34f + rgt * 0.3f, 0.045f, "stainless", null, 10);
            Color[] handles = { B(200, 40, 40), B(40, 110, 60), B(240, 200, 60), B(30, 30, 30) };
            for (int k = 0; k < 4; k++)
            {
                Vector3 t = c + up * 0.34f + rgt * (-0.225f + k * 0.15f) + fwd * 0.05f;
                Strut(dine, t, t + fwd * 0.05f - up * 0.03f, 0.02f, 0.02f, Chrome);
                Strut(soft, t + up * 0.04f, t + up * 0.24f - fwd * 0.03f, 0.03f, 0.03f, handles[k]);
            }
            for (int k = 0; k < 6; k++) Lathe(soft, S(1.1f + (k % 3) * 0.09f, 1.11f, zb - 0.15f - (k / 3) * 0.09f), new[] { 0.03f, 0.04f }, new[] { 0f, 0.13f }, "glass_plain", B(225, 235, 240), 8);
            Lathe(soft, S(2.75f, 1.11f, zb - 0.2f), new[] { 0.05f, 0.11f }, new[] { 0f, 0.06f }, "talavera", null, 12);
            for (int k = 0; k < 6; k++) Kit.AddBall(soft, S(2.75f + 0.05f * Mathf.Cos(k * 1.1f), 1.19f + 0.02f * (k % 2), zb - 0.2f + 0.05f * Mathf.Sin(k * 1.1f)), 0.03f, k % 3 == 0 ? B(240, 210, 60) : B(110, 180, 60));
            ChipsAndSalsa(S(1.55f, 1.111f, zf + 0.2f));
            Box(dine, 1.3f, 1.11f, zb - 0.12f, 0.06f, 0.2f, 0.06f, B(24, 24, 28));
            Box(dine, 1.3f, 1.27f, zb - 0.12f, 0.32f, 0.22f, 0.03f, B(24, 24, 28));
            Pic(soft, S(1.3f, 1.38f, zb - 0.102f), -rgt, up, 0.28f, 0.18f, "white", new Color(0.35f, 0.55f, 0.95f));
            foreach (var (x, dye) in new[] { (3.2f, new Color(1f, 0.2f, 0.32f)), (3.66f, new Color(0.55f, 1f, 0.3f)) })
            {
                TBox(dine, x, 1.11f, zm + 0.06f, 0.36f, 0.2f, 0.4f, "stainless");
                Kit.AddGlow(bulbs, S(x, 1.47f, zm + 0.06f), new Vector3(0.3f, 0.32f, 0.3f), shopYaw, dye, x);
                TBox(dine, x, 1.63f, zm + 0.06f, 0.36f, 0.1f, 0.4f, "pipe_iron", Black);
                Strut(soft, S(x, 1.28f, zm - 0.12f), S(x, 1.2f, zm - 0.2f), 0.03f, 0.03f, Chrome);
            }
        }
        // the back bar along the plank wall: a pine cabinet and a bottle cooler, two shelves of bottles with a light under
        // each, the two televisions, a garland and a rope over them
        {
            float bz = wallZ - 0.26f;
            TBox(dine, 2.75f, 0f, bz, 3.1f, 0.92f, 0.5f, "pine", CPine);
            TBox(dine, 2.75f, 0.92f, bz, 3.12f, 0.04f, 0.54f, "wood_dark", B(70, 50, 40));
            TBox(dine, 0.85f + 0.4f, 0f, bz - 0.02f, 0.8f, 0.9f, 0.56f, "stainless");
            foreach (float y in new[] { 1.45f, 1.9f })
            {
                TBox(dine, 2.5f, y, wallZ - 0.12f, 3.4f, 0.035f, 0.22f, "pine", Scale(CPine, 0.8f), null, 0f, true);
                Kit.AddGlow(bulbs, S(2.5f, y - 0.02f, wallZ - 0.2f), new Vector3(3.3f, 0.012f, 0.012f), shopYaw, new Color(1f, 0.78f, 0.5f), y);
            }
            var random = new System.Random(8);
            Color[] glassC = { B(60, 110, 60), B(120, 70, 30), B(220, 225, 230), B(200, 160, 60), B(40, 60, 110), B(170, 40, 40), B(230, 200, 150) };
            foreach (float y in new[] { 0.96f, 1.485f, 1.935f })
                for (float x = y < 1f ? 1.8f : 0.95f; x < 4.1f; x += 0.1f + 0.05f * (float)random.NextDouble())
                {
                    float hgt = 0.2f + 0.12f * (float)random.NextDouble(), rad = 0.028f + 0.012f * (float)random.NextDouble();
                    Color g = glassC[random.Next(glassC.Length)];
                    Lathe(soft, S(x, y, wallZ - 0.12f + 0.06f * ((float)random.NextDouble() - 0.5f)), new[] { rad, rad, rad * 0.4f, rad * 0.4f }, new[] { 0f, hgt * 0.62f, hgt * 0.78f, hgt }, "glass_plain", g, 7, true, "stainless");
                }
            foreach (var (x, name) in new[] { (1.65f, "tv_soccer"), (3.35f, "tv_football") })
            {
                TBox(soft, x, 2.3f, wallZ - 0.05f, 1.2f, 0.7f, 0.06f, "white", B(18, 18, 20), null, 0f, true);
                Pic(soft, S(x, 2.65f, wallZ - 0.082f), rgt, up, 1.12f, 0.63f, name, new Color(1.25f, 1.25f, 1.25f));
            }
            Garland(S(0.75f, 3.22f, wallZ - 0.1f), S(4.3f, 3.22f, wallZ - 0.1f), 0.22f, 3);
            CylAlong(soft, S(0.7f, 3.32f, wallZ - 0.05f), S(4.35f, 3.32f, wallZ - 0.05f), 0.025f, "woven", CRope, 8);
            Lamp(S(2.5f, 2.5f, 3.5f), "FFD0A0", 4.0f, 0.9f);
        }
        // lamps over the counter: two rattan globes, a copper one between them
        foreach (float x in new[] { 1.6f, 3.4f }) RattanLamp(S(x, 2.35f, zm), 0.17f, CeilAt(Mathf.Sqrt(x * x + zm * zm)) - 2.52f, false);
        CopperLamp(S(2.5f, 2.5f, zm), 0.16f, CeilAt(Mathf.Sqrt(2.5f * 2.5f + zm * zm)) - 2.5f);
        // the slatted screen at the counter's end: posts, a rail, upright bars over a plank panel
        {
            float x = 0.55f, za = 2.4f, zc = 3.6f, zmid = (za + zc) * 0.5f, l = zc - za;
            Color wood = Scale(CPine, 0.8f);
            foreach (float z in new[] { za, zc }) TBox(dine, x, 0f, z, 0.12f, 2.3f, 0.12f, "pine", wood);
            TBox(dine, x, 2.3f, zmid, 0.14f, 0.1f, l + 0.16f, "pine", wood, null, 0f, true);
            TBox(dine, x, 1.0f, zmid, 0.1f, 0.08f, l - 0.1f, "pine", wood, null, 0f, true);
            TBox(dine, x, 0f, zmid, 0.05f, 1.0f, l - 0.1f, "counter_planks");
            for (int k = 1; k <= 7; k++) Box(dine, x, 1.08f, Mathf.Lerp(za, zc, k / 8f), 0.045f, 1.22f, 0.045f, B(176, 132, 90));
            Garland(S(x - 0.08f, 2.34f, zc), S(x - 0.08f, 2.34f, za), 0.12f, 5);
        }
        // the kitchen's swing doors of slatted pine, hooked open
        foreach (int sd in new[] { -1, 1 })
        {
            Vector3 hinge = S(-0.8f + sd * 0.48f, 0.45f, PartD - 0.13f), free = hinge - rgt * (sd * 0.14f) - fwd * 0.4f;
            Vector3 midp = (hinge + free) * 0.5f + up * 0.45f;
            Strut(soft, midp - up * 0.45f, midp + up * 0.45f, 0.44f, 0.03f, B(190, 146, 98), free - hinge);
        }
        // the pass: a steel shelf through the wall, heat lamps over it, a plate waiting
        TBox(kit, -2.8f, 1.02f, PartD, 1.78f, 0.04f, 0.5f, "stainless", null, null, 0f, true);
        foreach (float x in new[] { -2.3f, -3.3f })
        {
            Lathe(kit, S(x, 1.62f, PartD - 0.05f), new[] { 0.13f, 0.06f, 0.03f }, new[] { 0f, 0.12f, 0.2f }, "copper", null, 10);
            Strut(kit, S(x, 1.82f, PartD - 0.05f), S(x, 1.9f, PartD - 0.05f), 0.015f, 0.015f, Black);
            Kit.AddGlow(glow, S(x, 1.62f, PartD - 0.05f), new Vector3(0.14f, 0.02f, 0.14f), shopYaw, new Color(1f, 0.5f, 0.2f), x);
        }
        Disc(kit, S(-3.4f, 1.063f, PartD - 0.02f), up, fwd, 0.14f, "plate_top", null, 16);
        Lamp(S(-2.8f, 1.5f, PartD - 0.3f), "FF9050", 2.5f, 0.9f);
        Pop();
    }

    // ================= the kitchen: four bays behind the partition, the cook line round its curved wall =================
    void CKitchen()
    {
        float wall = ApIn - 0.01f;
        // bay 8: a three-bowl sink, a shelf of pans over it
        Hall(Bay0 + 8f * Bay);
        {
            float z = wall - 0.32f;
            TBox(kit, 0f, 0f, z, 1.6f, 0.88f, 0.6f, "stainless");
            for (int k = 0; k < 3; k++) TBox(kit, -0.5f + k * 0.5f, 0.86f, z, 0.42f, 0.025f, 0.46f, "pipe_iron", B(90, 92, 96));
            CylAlong(kit, S(0f, 0.9f, wall - 0.1f), S(0f, 1.2f, wall - 0.1f), 0.015f, "stainless", null, 8);
            CylAlong(kit, S(0f, 1.2f, wall - 0.1f), S(0f, 1.15f, wall - 0.35f), 0.015f, "stainless", null, 8);
            TBox(kit, 0f, 1.6f, wall - 0.18f, 1.6f, 0.02f, 0.32f, "stainless", null, null, 0f, true);
            for (int k = 0; k < 4; k++) Cyl(kit, S(-0.6f + k * 0.4f, 1.62f, wall - 0.18f), 0.13f, 0.1f + 0.04f * (k % 2), "white", "white", k % 2 == 0 ? B(226, 110, 50) : B(240, 238, 232), 14);
        }
        Pop();
        // bay 9: the griddle with tortillas on it, the fryer; bay 10: the range with its pots; a hood over each
        Hall(Bay0 + 9f * Bay);
        {
            float z = wall - 0.42f;
            TBox(kit, -0.5f, 0f, z, 1.1f, 0.9f, 0.8f, "stainless");
            TBox(kit, -0.5f, 0.9f, z, 1.04f, 0.03f, 0.74f, "pipe_iron", B(40, 40, 42));
            for (int k = 0; k < 5; k++) Disc(kit, S(-0.85f + k * 0.17f, 0.932f, z - 0.15f + (k % 2) * 0.3f), up, fwd, 0.09f, "white", B(236, 214, 170), 12);
            TBox(kit, 0.55f, 0f, z, 0.8f, 0.9f, 0.8f, "stainless");
            Tiled(kit, S(0.55f, 0.905f, z), rgt, fwd, 0.7f, 0.7f, "white", B(214, 168, 60));
            foreach (float x in new[] { 0.37f, 0.73f }) { Box(kit, x, 0.9f, z, 0.26f, 0.03f, 0.28f, B(150, 150, 152)); Strut(kit, S(x, 0.93f, z - 0.1f), S(x, 1.15f, z - 0.45f), 0.02f, 0.02f, Black); }
            CHood(z);
        }
        Pop();
        Hall(Bay0 + 10f * Bay);
        {
            float z = wall - 0.42f;
            TBox(kit, 0f, 0f, z, 1.5f, 0.9f, 0.8f, "stainless");
            TBox(kit, 0f, 0.9f, z, 1.46f, 0.02f, 0.76f, "pipe_iron", B(30, 30, 32));
            for (int k = 0; k < 6; k++) Ring(kit, S(-0.5f + (k / 2) * 0.5f, 0.93f, z - 0.18f + (k % 2) * 0.36f), up, 0.11f, 0.02f, B(20, 20, 22), 10);
            Lathe(kit, S(-0.5f, 0.94f, z - 0.18f), new[] { 0.13f, 0.14f, 0.14f }, new[] { 0f, 0.02f, 0.2f }, "copper", null, 12, true, "salsa_top");
            Lathe(kit, S(0f, 0.94f, z + 0.18f), new[] { 0.15f, 0.16f, 0.16f }, new[] { 0f, 0.02f, 0.28f }, "stainless", null, 12, true, "stainless");
            Lathe(kit, S(0.5f, 0.94f, z - 0.18f), new[] { 0.16f, 0.17f, 0.17f, 0.2f }, new[] { 0f, 0.01f, 0.05f, 0.06f }, "pipe_iron", Black, 12, true, "fajita_top");
            for (int k = 0; k < 6; k++) Disc(kit, S(-0.6f + k * 0.24f, 0.8f, z - 0.402f), -fwd, up, 0.025f, "white", Black, 8);
            Pic(kit, S(0f, 0.4f, z - 0.402f), rgt, up, 1.3f, 0.5f, "stainless_baffle", B(120, 120, 122));
            CHood(z);
        }
        Pop();
        // bay 11: the walk-in's door, a wire shelf of dry goods, sacks of rice and beans
        Hall(Bay0 + 11f * Bay);
        {
            Pic(kit, S(-0.55f, 1.05f, wall - 0.005f), rgt, up, 1.0f, 2.1f, "stainless");
            Strut(kit, S(-0.16f, 0.95f, wall - 0.05f), S(-0.16f, 1.25f, wall - 0.05f), 0.03f, 0.03f, Chrome);
            foreach (float y in new[] { 0.5f, 1.0f, 1.5f })
            {
                TBox(kit, 0.6f, y, wall - 0.2f, 0.9f, 0.02f, 0.36f, "stainless", null, null, 0f, true);
                var random = new System.Random((int)(y * 10f));
                for (float x = 0.25f; x < 0.98f; x += 0.2f + 0.1f * (float)random.NextDouble())
                {
                    float hgt = 0.14f + 0.14f * (float)random.NextDouble();
                    if (random.Next(2) == 0) Cyl(kit, S(x, y + 0.02f, wall - 0.2f), 0.06f, hgt, "white", "stainless", CPaper[random.Next(7)], 10);
                    else TBox(kit, x, y + 0.02f, wall - 0.2f, 0.14f, hgt, 0.2f, "white", Color.Lerp(CPaper[random.Next(7)], White, 0.4f));
                }
            }
            foreach (float x in new[] { 0.18f, 1.02f }) foreach (float dz in new[] { -0.36f, -0.04f }) Cyl(kit, S(x, 0f, wall + dz), 0.015f, 1.55f, "stainless", null, null, 6);
            foreach (float x in new[] { 0.4f, 0.8f }) TBox(kit, x, 0f, wall - 0.25f, 0.36f, 0.2f + (x - 0.4f) * 0.3f, 0.46f, "woven", B(214, 196, 160));
        }
        Pop();
        // strip lights
        Hall(BackBearing);
        foreach (float x in new[] { -1.9f, 1.9f })
        {
            Box(kit, x, CKitCeil - 0.06f, 5.15f, 1.2f, 0.06f, 0.3f, B(230, 232, 236));
            Glow(glow, x, CKitCeil - 0.07f, 5.15f, 1.1f, 0.02f, 0.24f, Cool, x);
            Lamp(S(x, CKitCeil - 0.25f, 5.1f), "F0F6FF", 4.5f, 1.2f);
        }
        Pop();
    }
    // the hood over a bay's cook line (its front at z - 0.4): a steel box with its filters, a duct up through the ceiling
    void CHood(float z)
    {
        TBox(kit, 0f, 2.0f, z - 0.02f, 2.2f, 0.45f, 0.9f, "stainless", null, null, 0f, true);
        for (int k = 0; k < 3; k++) Pic(kit, S(-0.7f + k * 0.7f, 2.12f, z - 0.472f), rgt, up, 0.6f, 0.22f, "stainless_baffle");
        TBox(kit, 0f, 2.45f, z + 0.1f, 0.5f, CKitCeil - 2.45f, 0.5f, "stainless");
    }

    // things players can carry off: two fajita skillets on the pass, a basket of chips on the bar
    void CItems()
    {
        Hall(BackBearing);
        for (int k = 0; k < 2; k++)
        {
            var mb = new MeshBuilder();
            Kit.AddDisc(mb, Vector3.zero, 0.16f, 0.04f, B(26, 26, 28), 18);
            Kit.AddBox(mb, new Vector3(0.23f, 0.012f, 0f), new Vector3(0.18f, 0.025f, 0.04f), B(26, 26, 28));
            Kit.AddBox(mb, new Vector3(0f, -0.02f, 0f), new Vector3(0.44f, 0.02f, 0.3f), B(150, 100, 56));       // its wooden board
            var random = new System.Random(k + 1);
            Color[] strips = { B(60, 140, 50), B(204, 44, 36), B(240, 190, 50), B(236, 226, 200), B(120, 70, 40), B(120, 70, 40) };
            for (int p = 0; p < 16; p++)
            {
                float a = (float)random.NextDouble() * 6.28f, r = 0.11f * Mathf.Sqrt((float)random.NextDouble());
                Kit.AddBox(mb, new Vector3(Mathf.Cos(a) * r, 0.04f + 0.004f * (p % 3), Mathf.Sin(a) * r), new Vector3(0.07f, 0.012f, 0.018f), strips[p % strips.Length], (float)random.NextDouble() * 180f);
            }
            Vector3 at = S(-2.35f - k * 0.55f, 1.1f, PartD - 0.03f);
            b.Item("Fajita Skillet " + (k + 1), mb.ToMesh(), bare, at.x, at.z, at.y, 1.5f, false);
        }
        {
            var mb = new MeshBuilder();
            Kit.AddDisc(mb, Vector3.zero, 0.13f, 0.07f, B(30, 30, 32), 14);
            Kit.AddDisc(mb, new Vector3(0f, 0.06f, 0f), 0.125f, 0.015f, B(240, 236, 226), 14);
            var random = new System.Random(9);
            for (int p = 0; p < 22; p++)
            {
                float a = (float)random.NextDouble() * 6.28f, r = 0.09f * Mathf.Sqrt((float)random.NextDouble());
                Kit.AddBox(mb, new Vector3(Mathf.Cos(a) * r, 0.075f + 0.006f * (p % 5), Mathf.Sin(a) * r), new Vector3(0.06f, 0.008f, 0.05f), B(236, 186, 86), (float)random.NextDouble() * 180f);
            }
            Vector3 at = S(2.5f, 1.16f, 2.95f);
            b.Item("Chip Basket 1", mb.ToMesh(), bare, at.x, at.z, at.y, 0.6f, false);
        }
        Pop();
    }
}

public sealed class LaCarretaPuzzle : SummitRestaurant
{
    public override string Name => "LaCarreta";
    public override void Build(PuzzleBuilder builder) => BuildCarreta(builder);
}
