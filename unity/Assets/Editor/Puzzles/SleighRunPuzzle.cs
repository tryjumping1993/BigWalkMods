// Sleigh Run: a game of telephone down a roofed snow shed. Santa's sleigh stands in its bay at one end; sixteen wrapped presents lie on the shelves of
// his workshop at the other. Five of them belong in the sleigh, and which five is shown in one place: as five little presents on the wall of the sleigh's bay.
// Between bay and workshop the shed is four rooms in a row (the workshop, two L-shaped chambers, and the sleigh's room: a third L, a short hall and the bay), with a
// soundproof wall between each pair and a hatch through it: a hole 0.7 m wide and 0.6 m high with a plank shelf a metre up, big enough to talk through and to set a
// present on, too small to climb through. No voice passes but through a hatch, so whoever reads the list tells the next room, who tells the next, down to the workshop; and the presents
// come back the same way, hand to shelf to hand. The sixteen are eight pairs of near twins, alike but for the shape, the paper, the pattern or the ribbon, and
// never both of a pair are wanted: "the tall red one" is not enough.
//
// With five in the sleigh, the button under the list judges them: one green lamp for each right one, never saying which. The load stays where it is, and the list
// stays the same until the puzzle is started again. Five right win. More or fewer than five are not judged (one at a time would tell).
// Every room has its own doorway to the outside, a turnstile that lets players through and no presents (the game's No Items gate), so nobody is shut in: four players stand one to a
// room; two or three walk round from doorway to doorway, to pass the word on as well as the presents. No clock. A present thrown onto a roof is laid back in the workshop (ItemReturn).
// (The user, 2026-12-17: "Sleigh run should play more like a game of telephone, with the player who is at the end near the sleigh needs to communicate what boxes are needed to a
// chain of up to four players, and the boxes need significant variety and the player near the sleigh should have a button to verify the solution after placing all 5
// presents in the sleigh." Asked: only the next room hears, and a wrong load says how many are right. Until then four presents, any of them, and everyone could talk through the walls.)
//
// Winter Walk plays it (winterwalk\IcePuzzles.Isle.cs, RunGame; the lists in IceRules.cs, RunOrders: present k and k ^ 1, counted from 0, are twins), by these names, children of the root:
// "Present k" (1 to 16, items), "Wish k" (0 to 15, the same small, switched off), "Wish Place i", "Load Dot i" (lit: so many lie in the sleigh), "Check Lamp i" and "Sleigh Bed" (the box a
// present lies in). The button calls IceControl.Press.
//
// Hatches (the old doors' places): 1 workshop to chamber 1 at (-5.5, -10), 2 chamber 1 to chamber 2 at (0.2, -1.7),
// 3 chamber 2 to the sleigh's room at (8.5, 4). Doorways (a two-way No Items turnstile in each, under a little red porch): the workshop's
// in its south wall at x -7, facing the start corner; chamber 1's in its west wall at z -5.6; chamber 2's in its
// south wall at x 4.7; the sleigh's room's in its east wall at z 8.3.
//
// Coordinates: local metres from the root, x east, z north; heights above the pad top (Floor), everything placed
// onGround: false on one level pad. Yaw: 0 faces +z, 180 -z, 90 +x, -90 -x.
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public sealed class SleighRunPuzzle : PuzzleDef
{
    public override string Name => "SleighRun";
    public override Vector2 Footprint => new Vector2(34f, 44f);
    public override Vector2? FixedSite => new Vector2(-897f, -1140f);      // release S, 2026-11-29: moved from -1032, -1908 (ground the half-size island no longer has; tools/sites/resite.py)

    const float Floor = 0.25f;          // top of the pad, above the root's level
    const float Ceil = 2.6f;            // inside height of the shed (roof slabs 2.6..2.9)
    const float RoofTop = 2.9f;
    const float Y0 = -0.1f;             // walls start a little under the pad top
    const float Boards = 0.04f;         // each room's floorboards lie this thick on the pad
    const float DoorW = 2.16f, DoorH = 2.32f;    // a room's doorway to the outside: the turnstile's width and height (2.12 x 2.3 m)
    const float WallT = 0.3f;           // the outer walls' thickness
    const float GateDeep = 0.705f;      // Gate No items: local x -1.11..+1.01, z -0.705..+0.706
    const float HatchHalf = 0.12f;      // a hatch wall is 0.24 m thick, centred on the old door's line
    const float HatchW = 0.7f, HatchH = 0.6f, Sill = 1.0f;      // the hole; its sill is the shelf's top
    const float ShelfOut = 0.5f, ShelfW = 0.9f, Plank = 0.05f, Lip = 0.04f;      // the shelf stands 0.5 m into each room, 0.1 m wider than the hole each side
    const float StripeTop = 2.0f;       // a hatch wall's stripes end here; the plain band above carries the lamp
    const float LampH = 2.05f;
    const float DepthLight8 = 0.1f + 0.01f;      // part-metrics.tsv: a Light 8's back is 0.1 m behind its pivot; 1 cm clear
    const float ArchHalf = 0.62f, ArchTop = 2.04f;      // the bay's arch: the old fourth door's opening
    static readonly float[] ShelfTop = { 0.5f, 1.2f };      // the workshop's shelves, two tiers along its east and west walls, four presents a tier
    const float ShelfDeep = 0.62f, ShelfZ0 = -14.9f, ShelfZ1 = -11.5f, ShelfStep = 0.84f;
    const float WishY = 1.36f, WishStep = 0.66f, WishX = -2.3f, WishScale = 0.72f, BayNorth = 15.3f;      // the list on the bay's north wall: the niches' floor, their spacing and middle
    const float BedTop = 0.73f;         // the sleigh's bed

    // The doorways: the middle of each on its wall's outer face
    static readonly Vector2 WorkshopDoor = new Vector2(-7f, -16.3f), Chamber1Door = new Vector2(-7f, -5.6f);
    static readonly Vector2 Chamber2Door = new Vector2(4.7f, -3.2f), SleighDoor = new Vector2(10f, 8.3f);

    static readonly Color SnowBlock = new Color(0.92f, 0.94f, 0.98f);
    static readonly Color Deal = new Color(0.55f, 0.42f, 0.29f);            // floorboards
    static readonly Color Warm = new Color(1f, 0.92f, 0.75f);               // near-white: a lamp's lens is dull when off, a bright disc when lit

    // ---- the presents ----
    enum Shape { Cube, Tall, Flat, HatBox, Hex, Wedge }
    enum Pattern { Plain, Stripes, Bands, Dots, Checks, Stars, Trees, Candy }
    struct Wrapped { public Shape shape; public Pattern pattern; public Color paper, print, ribbon; public Wrapped(Shape s, Pattern p, Color a, Color c, Color r) { shape = s; pattern = p; paper = a; print = c; ribbon = r; } }
    static readonly Color Red = new Color(0.72f, 0.06f, 0.07f), Green = new Color(0.06f, 0.4f, 0.16f), Blue = new Color(0.08f, 0.22f, 0.66f), Gold = new Color(0.92f, 0.62f, 0.1f),
        White = new Color(0.93f, 0.93f, 0.9f), Purple = new Color(0.36f, 0.12f, 0.5f), Pink = new Color(0.9f, 0.4f, 0.52f), Black = new Color(0.05f, 0.05f, 0.07f), Teal = new Color(0.1f, 0.5f, 0.52f), Brown = new Color(0.52f, 0.34f, 0.18f);
    // eight pairs: the two of a pair (1 and 2, 3 and 4...) differ in one thing
    static readonly Wrapped[] Presents =
    {
        new Wrapped(Shape.Cube, Pattern.Dots, Red, White, Gold), new Wrapped(Shape.Cube, Pattern.Dots, Red, White, Green),                // the ribbon
        new Wrapped(Shape.Tall, Pattern.Stripes, Green, White, Red), new Wrapped(Shape.Tall, Pattern.Bands, Green, White, Red),           // stripes up or across
        new Wrapped(Shape.Flat, Pattern.Checks, Blue, White, Gold), new Wrapped(Shape.Flat, Pattern.Checks, Purple, White, Gold),         // the paper
        new Wrapped(Shape.HatBox, Pattern.Bands, White, Pink, Black), new Wrapped(Shape.HatBox, Pattern.Dots, White, Pink, Black),        // the pattern
        new Wrapped(Shape.Hex, Pattern.Stars, Blue, Gold, White), new Wrapped(Shape.HatBox, Pattern.Stars, Blue, Gold, White),            // six sides or round
        new Wrapped(Shape.Wedge, Pattern.Candy, White, Red, Green), new Wrapped(Shape.Wedge, Pattern.Candy, White, Red, Blue),            // the ribbon
        new Wrapped(Shape.Cube, Pattern.Trees, White, Green, Red), new Wrapped(Shape.Tall, Pattern.Trees, White, Green, Red),             // a cube or tall
        new Wrapped(Shape.Flat, Pattern.Plain, Brown, White, Red), new Wrapped(Shape.Flat, Pattern.Plain, Brown, White, Teal),            // the ribbon
    };

    PuzzleBuilder b;
    Material snowy, bare;
    IceKit kit;

    // ---- small builders ----

    // A block between two corners (local x, y above the pad top, z)
    static void Block(MeshBuilder mb, float x0, float x1, float y0, float y1, float z0, float z1, Color color)
        => Kit.AddBox(mb, new Vector3((x0 + x1) / 2f, y0, (z0 + z1) / 2f), new Vector3(x1 - x0, y1 - y0, z1 - z0), color);

    // A block in bands of two colours up its height (candy-cane jambs and posts)
    static void Striped(MeshBuilder mb, float x0, float x1, float y0, float y1, float z0, float z1, Color a, Color c, float band)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt((y1 - y0) / band));
        float step = (y1 - y0) / n;
        for (int i = 0; i < n; i++) Block(mb, x0, x1, y0 + i * step, y0 + (i + 1) * step, z0, z1, i % 2 == 0 ? a : c);
    }

    // A mesh built in pad-top coordinates, placed on the pad
    Piece OnPad(string name, MeshBuilder mb, Material material, bool collider = true)
    {
        Piece piece = b.MeshPiece(name, mb.ToMesh(), material, collider);
        piece.Transform.position = b.WorldPoint(0f, 0f, Floor, false);
        return piece;
    }

    // An SDK part on the pad
    Piece P(string prefab, float x, float z, float height, float yaw = 0f) => b.Part(prefab, x, z, Floor + height, yaw, false);

    // An empty on the pad (lamp markers, the catching box)
    Piece E(string name, float x, float z, float height) => b.Empty(name, x, z, Floor + height, false);

    // A wall along x (z0..z1 thick) from x0 to x1, with a plain doorway (DoorW wide, DoorH high) centred at each x given,
    // in rising order; the wall goes on over each doorway to the ceiling
    static void WallX(MeshBuilder mb, float x0, float x1, float z0, float z1, Color color, params float[] doors)
    {
        float at = x0;
        foreach (float d in doors)
        {
            Block(mb, at, d - DoorW / 2f, Y0, Ceil, z0, z1, color);
            Block(mb, d - DoorW / 2f, d + DoorW / 2f, DoorH, Ceil, z0, z1, color);
            at = d + DoorW / 2f;
        }
        Block(mb, at, x1, Y0, Ceil, z0, z1, color);
    }

    static void WallZ(MeshBuilder mb, float z0, float z1, float x0, float x1, Color color, params float[] doors)
    {
        float at = z0;
        foreach (float d in doors)
        {
            Block(mb, x0, x1, Y0, Ceil, at, d - DoorW / 2f, color);
            Block(mb, x0, x1, DoorH, Ceil, d - DoorW / 2f, d + DoorW / 2f, color);
            at = d + DoorW / 2f;
        }
        Block(mb, x0, x1, Y0, Ceil, at, z1, color);
    }

    // A block in a doorway's own frame: u along the wall, w out from its outer face, 'door' the doorway's middle there
    // and 'yaw' the way out
    static void Out(MeshBuilder mb, Vector2 door, float yaw, float u0, float u1, float y0, float y1, float w0, float w1, Color color)
    {
        Vector2 c = door + IsleKit.Turn((u0 + u1) / 2f, (w0 + w1) / 2f, yaw);
        Kit.AddBox(mb, new Vector3(c.x, y0, c.y), new Vector3(u1 - u0, y1 - y0, w1 - w0), color, yaw);
    }

    // The porch over a doorway: a little red roof on two candy-striped posts, so a way in shows from across the site
    static void Porch(MeshBuilder mb, Vector2 door, float yaw)
    {
        const float top = DoorH + 0.1f, deep = 1.55f, half = DoorW / 2f + 0.3f;      // over the turnstile, which stands 1.11 m out
        Out(mb, door, yaw, -half, half, top, top + 0.12f, 0f, deep, IsleKit.Red);
        float step = (top - Y0) / 8f;
        foreach (float u in new[] { -half + 0.1f, half - 0.1f })
            for (int k = 0; k < 8; k++)
                Out(mb, door, yaw, u - 0.07f, u + 0.07f, Y0 + k * step, Y0 + (k + 1) * step, deep - 0.17f, deep - 0.03f, k % 2 == 0 ? IsleKit.Red : IsleKit.Cream);
    }

    // The turnstile in a doorway: the game's No Items gate, two-way and never locked, so players come and go and a
    // present stays in its room. Its inner end stands flush with the wall's inner face, the rest outside under the porch
    // (its pivot is 0.05 m off its middle).
    Piece Gate(string name, Vector2 door, float yaw)
    {
        Vector2 at = door + IsleKit.Turn(0.05f, GateDeep - WallT, yaw);
        return P("Gate No items", at.x, at.y, 0f, yaw).Named(name)
            .Set("PuzzleNoItemsGate", "oneWay", false).Set("PuzzleNoItemsGate", "blindMask", false).Set("PuzzleNoItemsGate", "defaultLocked", false);
    }

    // A room's floorboards
    static void Floorboards(MeshBuilder mb, float x0, float x1, float z0, float z1) => Block(mb, x0, x1, 0f, Boards, z0, z1, Deal);

    // A hatch wall across a corridor, on an old door's line: solid from floor to ceiling but for the hatch (HatchW wide,
    // HatchH high, its sill at Sill), with the shelf through it: a plank that stands ShelfOut into the room on each
    // side, a low lip round its three open edges there. On each face a lamp in a wreath over the hole, lit while the
    // puzzle runs. alongX: the wall runs along x at z = line, from c0 to c1, else along z at x = line; 'centre' is the
    // hole's middle along the wall; lowRoom and highRoom name the rooms on its two sides (for the lamps' names).
    void HatchWall(int number, bool alongX, float line, float c0, float c1, float centre, Color colour, string lowRoom, string highRoom, List<Component> lamps)
    {
        var mb = new MeshBuilder();
        // a block from a0 to a1 along the wall and from t0 to t1 through it, measured from its line
        void Along(float a0, float a1, float y0, float y1, float t0, float t1, Color c)
        {
            if (alongX) Block(mb, a0, a1, y0, y1, line + t0, line + t1, c);
            else Block(mb, line + t0, line + t1, y0, y1, a0, a1, c);
        }
        // ...and one standing out from the wall's face on one side (-1 or +1), from out0 to out1
        void Proud(float side, float a0, float a1, float y0, float y1, float out0, float out1, Color c)
        {
            float t0 = side * (HatchHalf + out0), t1 = side * (HatchHalf + out1);
            Along(a0, a1, y0, y1, Mathf.Min(t0, t1), Mathf.Max(t0, t1), c);
        }
        // a point by the wall: 'a' along it, 'outward' from its face on one side
        Vector3 Point(float side, float a, float y, float outward)
        {
            float t = line + side * (HatchHalf + outward);
            return alongX ? new Vector3(a, y, t) : new Vector3(t, y, a);
        }

        // the wall: candy stripes either side of the hole, a wooden front under the shelf, plain above
        float h0 = centre - HatchW / 2f, h1 = centre + HatchW / 2f;
        foreach (Vector2 jamb in new[] { new Vector2(c0, h0), new Vector2(h1, c1) })
        {
            if (alongX) Striped(mb, jamb.x, jamb.y, Y0, StripeTop, line - HatchHalf, line + HatchHalf, colour, IsleKit.Cream, 0.3f);
            else Striped(mb, line - HatchHalf, line + HatchHalf, Y0, StripeTop, jamb.x, jamb.y, colour, IsleKit.Cream, 0.3f);
        }
        Along(h0, h1, Y0, Sill - Plank, -HatchHalf, HatchHalf, IsleKit.Wood);
        Along(h0, h1, Sill + HatchH, StripeTop, -HatchHalf, HatchHalf, colour);
        Along(c0, c1, StripeTop, Ceil, -HatchHalf, HatchHalf, colour);

        // the shelf: the plank through the hole, and on each side its wider end with the lip and two brackets under it
        Along(h0, h1, Sill - Plank, Sill, -HatchHalf, HatchHalf, IsleKit.Wood);
        float s0 = centre - ShelfW / 2f, s1 = centre + ShelfW / 2f;
        foreach (float side in new[] { -1f, 1f })
        {
            Proud(side, s0, s1, Sill - Plank, Sill, 0f, ShelfOut, IsleKit.Wood);
            Proud(side, s0, s1, Sill, Sill + Lip, ShelfOut - 0.03f, ShelfOut, IsleKit.DarkWood);
            Proud(side, s0, s0 + 0.03f, Sill, Sill + Lip, 0f, ShelfOut - 0.03f, IsleKit.DarkWood);
            Proud(side, s1 - 0.03f, s1, Sill, Sill + Lip, 0f, ShelfOut - 0.03f, IsleKit.DarkWood);
            foreach (float at in new[] { centre - 0.3f, centre + 0.3f })
                Proud(side, at - 0.03f, at + 0.03f, Sill - Plank - 0.28f, Sill - Plank, 0f, 0.3f, IsleKit.DarkWood);

            // the wreath over the hole, and the lamp in its middle
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 2f / 10f;
                Kit.AddBall(mb, Point(side, centre + Mathf.Cos(a) * 0.2f, LampH + Mathf.Sin(a) * 0.2f, 0.04f), 0.045f, IsleKit.Green);
            }
            Kit.AddBall(mb, Point(side, centre, LampH - 0.2f, 0.07f), 0.04f, IsleKit.Red);
            Vector3 at8 = Point(side, centre, LampH, DepthLight8);
            float yaw = alongX ? (side > 0f ? 0f : 180f) : (side > 0f ? 90f : -90f);
            Piece lamp = P("Light 8", at8.x, at8.z, LampH, yaw).Named("Hatch " + number + " Lamp " + (side < 0f ? lowRoom : highRoom))
                .Set("PuzzleLight", "color", Warm).Set("PuzzleLight", "range", 3f);
            lamps.Add(lamp.Component("PuzzleLight"));
        }
        OnPad("Hatch Wall " + number, mb, bare);
    }

    // A wrapped present about its own middle: a prism of so many sides in its paper, the print laid on each side, a lid or not, a ribbon round it both ways and a bow
    static float High(Shape s) => s == Shape.Tall ? 0.5f : s == Shape.Flat ? 0.17f : s == Shape.HatBox ? 0.28f : s == Shape.Hex ? 0.28f : s == Shape.Wedge ? 0.4f : 0.36f;
    static void Present(MeshBuilder mb, Wrapped p)
    {
        int sides = p.shape == Shape.HatBox ? 20 : p.shape == Shape.Hex ? 6 : p.shape == Shape.Wedge ? 3 : 4;
        float h = High(p.shape), flat = p.shape == Shape.Cube ? 0.18f : p.shape == Shape.Tall ? 0.135f : p.shape == Shape.Flat ? 0.215f : p.shape == Shape.HatBox ? 0.205f : p.shape == Shape.Hex ? 0.2f : 0.13f;      // (the middle to a side)
        float half = Mathf.PI / sides, r = flat / Mathf.Cos(half), wide = 2f * flat * Mathf.Tan(half), turn = p.shape == Shape.Wedge ? Mathf.PI / 2f : 0f; Color edge = p.paper * 0.82f;
        for (int s = 0; s < sides; s++)
        {
            float a = turn + s * 2f * half; Vector3 n = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), along = new Vector3(n.z, 0f, -n.x);      // (along: to the right for who looks at the side from outside is -along)
            Vector3 At(float u, float v, float o) => n * (flat + o) + along * u + Vector3.up * v;
            void Quad(float u0, float u1, float v0, float v1, float o, Color c) { IceIsle.Face(mb, At(u0, v0, o), At(u1, v0, o), At(u1, v1, o), n, c); IceIsle.Face(mb, At(u0, v0, o), At(u1, v1, o), At(u0, v1, o), n, c); }
            void Poly(float u, float v, float o, Color c, params Vector2[] q) { for (int i = 0; i < q.Length; i++) { Vector2 q0 = q[i], q1 = q[(i + 1) % q.Length]; IceIsle.Face(mb, At(u, v, o), At(u + q0.x, v + q0.y, o), At(u + q1.x, v + q1.y, o), n, c); } }
            float w = wide / 2f, t = h / 2f; bool round = sides > 8; const float ink = 0.0016f;
            Quad(-w, w, -t, t, 0f, p.paper);
            Vector3 c0 = new Vector3(Mathf.Sin(a - half), 0f, Mathf.Cos(a - half)) * r, c1 = new Vector3(Mathf.Sin(a + half), 0f, Mathf.Cos(a + half)) * r;
            IceIsle.Face(mb, Vector3.up * t, c0 + Vector3.up * t, c1 + Vector3.up * t, Vector3.up, p.pattern == Pattern.Plain ? p.paper : Color.Lerp(p.paper, p.print, 0.12f)); IceIsle.Face(mb, Vector3.down * t, c0 + Vector3.down * t, c1 + Vector3.down * t, Vector3.down, edge);
            switch (p.pattern)
            {
                case Pattern.Stripes: { int m = round ? 1 : Mathf.Max(2, Mathf.RoundToInt(wide / 0.085f)); if (round) { if (s % 2 == 0) Quad(-w, w, -t, t, ink, p.print); } else for (int i = 0; i < m; i++) Quad(-w + (i + 0.25f) * wide / m, -w + (i + 0.75f) * wide / m, -t, t, ink, p.print); break; }
                case Pattern.Bands: { int m = Mathf.Max(2, Mathf.RoundToInt(h / 0.085f)); for (int i = 0; i < m; i++) Quad(-w, w, -t + (i + 0.25f) * h / m, -t + (i + 0.75f) * h / m, ink, p.print); break; }
                case Pattern.Checks: { int m = Mathf.Max(2, Mathf.RoundToInt(wide / 0.07f)), l = Mathf.Max(2, Mathf.RoundToInt(h / 0.07f)); for (int i = 0; i < m; i++) for (int k = 0; k < l; k++) if ((i + k) % 2 == 0) Quad(-w + i * wide / m, -w + (i + 1) * wide / m, -t + k * h / l, -t + (k + 1) * h / l, ink, p.print); break; }
                case Pattern.Candy:
                {
                    const float step = 0.11f;
                    for (float q = -w - h; q < w; q += step)      // a slanting stripe, cut to the side
                    {
                        var poly = new List<Vector2> { new Vector2(q, -t), new Vector2(q + step / 2f, -t), new Vector2(q + step / 2f + h, t), new Vector2(q + h, t) };
                        poly = Clip(Clip(poly, 1f, w), -1f, w);
                        for (int i = 2; i < poly.Count; i++) IceIsle.Face(mb, At(poly[0].x, poly[0].y, ink), At(poly[i - 1].x, poly[i - 1].y, ink), At(poly[i].x, poly[i].y, ink), n, p.print);
                    }
                    break;
                }
                default:
                {
                    if (p.pattern == Pattern.Plain) break;
                    float pitch = p.pattern == Pattern.Dots ? 0.085f : 0.125f, size = p.pattern == Pattern.Dots ? 0.024f : 0.044f;
                    if (round) { if (s % 2 == 1) break; int l0 = Mathf.Max(2, Mathf.RoundToInt(h / pitch)); for (int k = 0; k < l0; k++) Stamp(0f, -t + (k + 0.5f) * h / l0, Mathf.Min(size, 0.034f)); break; }
                    int m = Mathf.Max(2, Mathf.RoundToInt(wide / pitch)), l = Mathf.Max(1, Mathf.RoundToInt(h / pitch));
                    for (int i = 0; i < m; i++) for (int k = 0; k < l; k++) Stamp(-w + (i + 0.5f) * wide / m, -t + (k + 0.5f) * h / l, size);
                    break;
                }
            }
            void Stamp(float u, float v, float size)
            {
                if (p.pattern == Pattern.Dots) { var q = new Vector2[10]; for (int i = 0; i < 10; i++) q[i] = new Vector2(Mathf.Cos(i * Mathf.PI / 5f), Mathf.Sin(i * Mathf.PI / 5f)) * size; Poly(u, v, ink, p.print, q); }
                else if (p.pattern == Pattern.Stars) { var q = new Vector2[10]; for (int i = 0; i < 10; i++) q[i] = new Vector2(Mathf.Sin(i * Mathf.PI / 5f), Mathf.Cos(i * Mathf.PI / 5f)) * (i % 2 == 0 ? size : size * 0.42f); Poly(u, v, ink, p.print, q); }
                else
                {
                    foreach (float y in new[] { -0.55f, -0.05f, 0.4f }) { float b0 = size * (0.82f - 0.3f * (y + 0.55f)); Poly(u, v + y * size, ink * (1f + y), p.print, new Vector2(-b0, 0f), new Vector2(b0, 0f), new Vector2(0f, size * 0.75f)); }
                    Quad(u - size * 0.13f, u + size * 0.13f, v - size * 0.85f, v - size * 0.5f, ink, new Color(0.35f, 0.2f, 0.1f));
                }
            }
        }
        // the ribbon both ways round, and the bow on top
        float o2 = 0.006f, rw = 0.03f, top = h / 2f;
        if (p.shape == Shape.Wedge) { for (int s = 0; s < 3; s++) { float a = turn + s * 2f * half; Vector3 n = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); Kit.AddBox(mb, n * (flat + o2 / 2f) - Vector3.up * rw, new Vector3(wide + 0.01f, 2f * rw, o2), p.ribbon, a * Mathf.Rad2Deg); Kit.AddBox(mb, n * (flat + o2 / 2f) - Vector3.up * top, new Vector3(2f * rw, h, o2), p.ribbon, a * Mathf.Rad2Deg); } }
        else if (sides > 8) { for (int s = 0; s < 4; s++) { float a = s * Mathf.PI / 2f; Vector3 n = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); Kit.AddBox(mb, n * (flat + o2 / 2f) - Vector3.up * top, new Vector3(2f * rw, h, o2), p.ribbon, a * Mathf.Rad2Deg); } }
        else { float reach = sides == 6 ? r : flat; Kit.AddBox(mb, new Vector3(0f, -top - 0.002f, 0f), new Vector3(2f * rw, h + 0.004f + o2, 2f * flat + 2f * o2), p.ribbon); Kit.AddBox(mb, new Vector3(0f, -top - 0.002f, 0f), new Vector3(2f * reach + 2f * o2, h + 0.004f + o2, 2f * rw), p.ribbon); }
        if (sides != 4 && sides != 6) { foreach (float y in new[] { 0f, 90f }) Kit.AddBox(mb, new Vector3(0f, top, 0f), new Vector3(2f * rw, o2, sides > 8 ? 2f * flat : 1.2f * flat), p.ribbon, y); }
        foreach (float y in new[] { 0f, 90f })
            foreach (float s in new[] { -1f, 1f })      // four loops and a knot
            {
                Quaternion q = Quaternion.Euler(0f, y + 45f, 0f); Vector3 d = q * Vector3.right * s, e = q * Vector3.forward, b0 = Vector3.up * (top + o2);
                Vector3 far = b0 + d * 0.085f + Vector3.up * 0.045f, lip = b0 + d * 0.05f + Vector3.up * 0.062f, under = b0 + d * 0.07f + Vector3.up * 0.012f;
                foreach (float w in new[] { -1f, 1f }) { Vector3 side = e * 0.024f * w; IceIsle.Face(mb, b0, far + side, lip + side, e * w, p.ribbon); IceIsle.Face(mb, b0, under + side, far + side, e * w, p.ribbon); }
                void Strip(Vector3 x, Vector3 z, Vector3 up, Color c) { Vector3 g = e * 0.024f; IceIsle.Face(mb, x - g, z - g, z + g, up, c); IceIsle.Face(mb, x - g, z + g, x + g, up, c); }
                Strip(b0, lip, Vector3.up, p.ribbon); Strip(lip, far, Vector3.up + d, p.ribbon); Strip(far, under, d, p.ribbon * 0.8f); Strip(under, b0, Vector3.down, p.ribbon * 0.8f);
            }
        Kit.AddBall(mb, Vector3.up * (top + 0.02f), 0.024f, p.ribbon * 0.9f);
    }
    // the part of a polygon with x * way <= most
    static List<Vector2> Clip(List<Vector2> p, float way, float most)
    {
        var l = new List<Vector2>();
        for (int i = 0; i < p.Count; i++)
        {
            Vector2 a = p[i], c = p[(i + 1) % p.Count]; float da = most - a.x * way, dc = most - c.x * way;
            if (da >= 0f) l.Add(a);
            if (da * dc < 0f) l.Add(Vector2.Lerp(a, c, da / (da - dc)));
        }
        return l;
    }

    // A reindeer silhouette (dress) at (x, z) facing +x or -x
    static void Reindeer(MeshBuilder mb, float x, float z, float dir)
    {
        Color c = IsleKit.DarkWood;
        Block(mb, x - 0.5f, x + 0.5f, 0.75f, 1.15f, z - 0.17f, z + 0.17f, IsleKit.Wood);                 // body
        foreach (float lx in new[] { x - 0.4f, x + 0.4f })
            foreach (float lz in new[] { z - 0.12f, z + 0.12f })
                Block(mb, lx - 0.04f, lx + 0.04f, 0f, 0.75f, lz - 0.04f, lz + 0.04f, c);              // legs
        float nx = x + dir * 0.5f;
        Block(mb, nx - 0.1f, nx + 0.1f, 1.05f, 1.55f, z - 0.08f, z + 0.08f, IsleKit.Wood);              // neck
        Block(mb, Mathf.Min(nx, nx + dir * 0.32f), Mathf.Max(nx, nx + dir * 0.32f), 1.5f, 1.68f, z - 0.09f, z + 0.09f, IsleKit.Wood);   // head
        Kit.AddBall(mb, new Vector3(nx + dir * 0.34f, 1.6f, z), 0.05f, IsleKit.Red);                    // the nose
        foreach (float az in new[] { z - 0.1f, z + 0.1f })
        {
            Block(mb, nx - 0.02f, nx + 0.02f, 1.68f, 2.0f, az - 0.02f, az + 0.02f, c);                 // antlers
            Block(mb, nx - dir * 0.15f - 0.02f, nx - dir * 0.15f + 0.02f, 1.8f, 1.95f, az - 0.02f, az + 0.02f, c);
        }
    }

    public override void Build(PuzzleBuilder builder)
    {
        b = builder;
        kit = new IceKit(b, "run");
        b.ClearGround(38f, 48f, 0f, -0.5f);
        b.DebugTeleport(-12f, -21f, 2f);
        snowy = IsleKit.Snowy(b);
        bare = IsleKit.Bare(b);
        Piece root = b.RootPiece;
        // No jetpacks over the puzzle: nobody flies onto the shed's roof
        IsleKit.CalmAir(b, "Sleigh Shed", 0f, -0.5f, new Vector3(46f, 120f, 56f), 0f, -10f, false);

        // ---- the pad: one level slab under the shed, its yard and the start corner, sunk 1.5 m ----
        var pad = new MeshBuilder();
        Block(pad, -17f, 17f, -1.75f, 0f, -23f, 22f, IsleKit.Stone);
        OnPad("Pad", pad, snowy);

        BuildRooms();
        Gate("Workshop Gate", WorkshopDoor, 180f);
        Gate("Chamber 1 Gate", Chamber1Door, -90f);
        Gate("Chamber 2 Gate", Chamber2Door, 180f);
        Gate("Sleigh Bay Gate", SleighDoor, 90f);
        BuildFittings();
        BuildYard();

        // ---- the hatches, where the three doors stood ----
        var lamps = new List<Component>();
        HatchWall(1, true, -10f, -6.7f, -4.3f, -5.5f, IsleKit.Red, "Workshop", "Chamber 1", lamps);
        HatchWall(2, false, 0.2f, -2.9f, -0.5f, -1.7f, IsleKit.Green, "Chamber 1", "Chamber 2", lamps);
        HatchWall(3, true, 4.0f, 7.3f, 9.7f, 8.5f, IsleKit.Gold, "Chamber 2", "Sleigh Bay", lamps);

        // ---- the presents: sixteen items on the workshop's shelves, twins well apart (never saved: a reload lays them there again) ----
        int[] place = { 0, 9, 4, 14, 10, 3, 13, 6, 2, 12, 8, 5, 15, 1, 7, 11 };
        for (int i = 0; i < Presents.Length; i++)
        {
            int at = place[i], tier = at / 4 % 2; bool east = at >= 8; float h = High(Presents[i].shape), x = east ? -3.03f - ShelfDeep / 2f : -10.97f + ShelfDeep / 2f, z = ShelfZ0 + 0.44f + at % 4 * ShelfStep;
            var mesh = new MeshBuilder(); Present(mesh, Presents[i]);
            Piece present = b.Item("Present " + (i + 1), mesh.ToMesh(), bare, x, z, Floor + ShelfTop[tier] + h / 2f + 0.02f, 1f, false);
            Sdk.Set(present.Component("PuzzleItem"), "savesOnReload", false);
            // ...and the same small, for the list, standing on a niche's floor and turned a little so its shape shows
            var small = new MeshBuilder(); Present(small, Presents[i]); Mesh wish = small.ToMesh(); var v = wish.vertices; for (int k = 0; k < v.Length; k++) v[k] = v[k] * WishScale + Vector3.up * (h / 2f * WishScale); wish.vertices = v; wish.RecalculateBounds();
            kit.Thing("Wish " + i, b.SaveMesh("Wish " + i, wish), bare, Vector3.zero, Quaternion.Euler(0f, 24f, 0f), false).Go.SetActive(false);
        }
        kit.Mark("Sleigh Bed", new Vector3(-2.9f, Floor + BedTop + 0.5f, 12.3f), Quaternion.identity, new Vector3(2.7f, 1.1f, 1.75f));
        BuildList();
        BuildSeal();

        // ---- a present that comes to rest on a roof or a porch is laid back in the middle of the workshop (nobody can reach it there) ----
        E("Roof Catch", 0f, 0f, 2.45f);
        Piece benchHome = E("Bench Home", -7f, -13.2f, 0.6f);
        Component back = b.AddCustomScript(E("Roof Return", 0f, 0f, 3.5f), "ItemReturn");
        Sdk.Set(back, "itemPrefix", "Present ");
        Sdk.Set(back, "boxPrefix", "Roof Catch");
        Sdk.Set(back, "boxMin", new Vector3(-12.5f, 0f, -18.5f));      // over every roof and porch, from just under the porches' tops
        Sdk.Set(back, "boxMax", new Vector3(12f, 6f, 16.5f));
        Sdk.Set(back, "home", benchHome.Transform);
        Sdk.Set(back, "spread", 0.5f);
        Sdk.Set(back, "delay", 2f);

        // ---- the start corner, south of the workshop's doorway, facing arriving players ----
        IsleKit.StartCorner(b, -7f, -21.2f, 180f, true, Floor, false);

        // ---- light: room lights inside (Winter Walk), strings under the ceilings, a ring round the site ----
        E("Room Light 1 FFE2B8 6.5 1.0", -7f, -13f, 2.3f);            // the workshop
        E("Room Light 2 FFE2B8 5.5 0.9", -5.5f, -6.5f, 2.3f);         // chamber 1
        E("Room Light 3 FFE2B8 5.0 0.9", -3.2f, -1.7f, 2.3f);
        E("Room Light 4 FFE2B8 5.5 0.9", 3.8f, -1.7f, 2.3f);          // chamber 2
        E("Room Light 5 FFE2B8 5.0 0.9", 8.5f, 0.6f, 2.3f);
        E("Room Light 6 FFE2B8 5.5 0.9", 8.5f, 8.6f, 2.3f);           // the sleigh's room
        E("Room Light 7 FFE2B8 5.5 0.9", 4.6f, 12.3f, 2.3f);
        E("Room Light 8 FFE2B8 6.5 1.1", -2.9f, 12.3f, 2.3f);         // the bay, over the sleigh
        float sh = Floor + 2.45f;
        Kit.LightString(b, "Workshop Lights", new List<Vector3> { new Vector3(-10.6f, sh, -13f), new Vector3(-3.4f, sh, -13f) }, 0.15f, 0.5f, false, false, 171);
        Kit.LightString(b, "Chamber 1 Lights", new List<Vector3> { new Vector3(-5.5f, sh, -9.5f), new Vector3(-5.5f, sh, -1.7f), new Vector3(-0.35f, sh, -1.7f) }, 0.1f, 0.5f, false, false, 172);
        Kit.LightString(b, "Chamber 2 Lights", new List<Vector3> { new Vector3(0.7f, sh, -1.7f), new Vector3(8.5f, sh, -1.7f), new Vector3(8.5f, sh, 3.45f) }, 0.1f, 0.5f, false, false, 173);
        Kit.LightString(b, "Chamber 3 Lights", new List<Vector3> { new Vector3(8.5f, sh, 4.6f), new Vector3(8.5f, sh, 12.3f), new Vector3(3.35f, sh, 12.3f) }, 0.1f, 0.5f, false, false, 174);
        Kit.LightString(b, "Bay Lights", new List<Vector3> { new Vector3(-5.6f, sh, 9.8f), new Vector3(-0.2f, sh, 9.8f), new Vector3(-0.2f, sh, 14.8f), new Vector3(-5.6f, sh, 14.8f) }, 0.15f, 0.5f, false, false, 175);
        Kit.LightString(b, "Hall Lights", new List<Vector3> { new Vector3(-0.6f, sh, 12.3f), new Vector3(2.3f, sh, 12.3f) }, 0.1f, 0.5f, false, false, 176);
        Kit.LightRing(b, "Site Lights", 0f, -0.5f, 33.4f, 44.6f, Floor + 2.7f, false, 177);

        // ---- wiring: the hatch lamps are lit while the puzzle runs (Winter Walk does the rest) ----
        foreach (Component lamp in lamps)
        {
            root.On("PuzzleSDK", "onPuzzleStart", lamp, "TurnOn");
            root.On("PuzzleSDK", "onPuzzleStop", lamp, "TurnOff");
        }
    }

    // The list on the bay's north wall, over the sleigh: five niches in a board under a little roof, a lamp over each (green: so many are right), and under them the button with a dot for
    // each present in the sleigh
    void BuildList()
    {
        const float face = BayNorth - 0.06f, deep = 0.36f, half = 2.5f * WishStep, high = 0.52f;
        var mb = new MeshBuilder(); Color inside = new Color(0.2f, 0.28f, 0.4f);
        Block(mb, WishX - half - 0.1f, WishX + half + 0.1f, 0.66f, 2.3f, face, BayNorth, IsleKit.Board);
        Block(mb, WishX - half, WishX + half, WishY, WishY + high, face - 0.01f, face, inside);
        Block(mb, WishX - half - 0.06f, WishX + half + 0.06f, WishY - 0.05f, WishY, face - deep, face, IsleKit.Wood);
        Block(mb, WishX - half - 0.06f, WishX + half + 0.06f, WishY + high, WishY + high + 0.05f, face - deep, face, IsleKit.Wood);
        for (int i = 0; i <= 5; i++) Block(mb, WishX - half + i * WishStep - 0.02f, WishX - half + i * WishStep + 0.02f, WishY, WishY + high, face - deep, face, IsleKit.Wood);
        Block(mb, WishX - half - 0.16f, WishX + half + 0.16f, 2.3f, 2.38f, face - 0.24f, BayNorth, IsleKit.DarkWood);
        Block(mb, WishX - 0.2f, WishX + 0.2f, 0.9f, 1.24f, face - 0.04f, face, IsleKit.Red);
        void Glow(string name, Vector3 at, Vector3 size, Color c) { var g = new MeshBuilder(); Kit.AddGlow(g, Vector3.zero, size, 0f, c, 0f); Kit.AddGlow(g, Vector3.zero, new Vector3(size.x * 0.72f, size.y * 1.32f, size.z), 0f, c, 0f); kit.Thing(name, b.SaveMesh(name, g.ToMesh()), kit.glow, at, Quaternion.identity, false).Go.SetActive(false); }
        for (int i = 0; i < 5; i++)
        {
            float x = WishX - half + (i + 0.5f) * WishStep;      // (from the reader's left)
            b.Empty("Wish Place " + i, 0f, 0f, 0f, false).Transform.localPosition = new Vector3(x, Floor + WishY + 0.002f, face - deep / 2f);
            Block(mb, x - 0.11f, x + 0.11f, 1.985f, 2.205f, face - 0.03f, face, IsleKit.DarkWood);
            Glow("Check Lamp " + i, new Vector3(x, Floor + 2.095f, face - 0.035f), new Vector3(0.16f, 0.12f, 0.03f), new Color(0.06f, 0.75f, 0.14f));
            float d = WishX + (i - 2) * 0.18f; const float dy = 0.79f;
            Block(mb, d - 0.07f, d + 0.07f, dy - 0.0525f, dy + 0.0525f, face - 0.02f, face, IsleKit.DarkWood);
            Glow("Load Dot " + i, new Vector3(d, Floor + dy, face - 0.025f), new Vector3(0.09f, 0.055f, 0.02f), new Color(0.95f, 0.55f, 0.12f));
        }
        OnPad("Wish List", mb, bare, false);
        P("Button Poke", WishX, face - 0.05f, 1.05f, 180f).Named("Check Button").Set("PuzzlePokeButton", "autoEnableSeconds", 2f).On("PuzzlePokeButton", "onPressed", b.Root.transform.Find("Ice Control").GetComponent("IceControl"), "Press", 1);
        E("Room Light List FFE2B8 3.5 0.8", WishX, 14.2f, 2.35f);
    }

    // No straight line from one room's heads to those of a room further on than the next may be open, and some line must be between neighbours at a hatch (the build fails otherwise)
    void CheckVoices(MeshCollider walls)
    {
        Physics.SyncTransforms();
        var rooms = new[] { new[] { new Rect(-10.9f, -15.9f, 7.8f, 5.7f) }, new[] { new Rect(-6.6f, -9.8f, 2.2f, 9.2f), new Rect(-4.3f, -2.8f, 4.3f, 2.2f) }, new[] { new Rect(0.4f, -2.8f, 9.2f, 2.2f), new Rect(7.4f, -0.5f, 2.2f, 4.3f) }, new[] { new Rect(7.4f, 4.2f, 2.2f, 9.2f), new Rect(0.3f, 11.2f, 7f, 2.2f), new Rect(-5.9f, 9.4f, 6f, 5.8f) } };
        var random = new System.Random(9); float R(float a, float w) => a + w * (float)random.NextDouble(); Vector3 up = b.WorldPoint(0f, 0f, Floor, false);
        Vector3 Head(int room) { var l = rooms[room]; Rect q = l[random.Next(l.Length)]; return up + new Vector3(R(q.x, q.width), R(1.0f, 0.6f), R(q.y, q.height)); }
        for (int x = 0; x < 4; x++)
            for (int y = x + 1; y < 4; y++)
            {
                int open = 0; const int N = 20000;
                for (int i = 0; i < N; i++) { Vector3 p = Head(x), q = Head(y), d = q - p; if (!walls.Raycast(new Ray(p, d.normalized), out _, d.magnitude) && !walls.Raycast(new Ray(q, -d.normalized), out _, d.magnitude)) open++; }
                Debug.Log("[BWM] Sleigh Run: voices from room " + (x + 1) + " to room " + (y + 1) + ": " + open + " of " + N + " lines open");
                if (y > x + 1 ? open > 0 : open == 0) throw new System.Exception("Sleigh Run: voices from room " + (x + 1) + " to room " + (y + 1) + ": " + open + " lines open");
            }
    }

    // What keeps the voices in: unseen walls inside the drawn ones (the game stops a voice only at its own layer, and a wall on that layer is no roof to Winter Walk: see IceKit.Room), open at the doorways and
    // round the hatches, where the opening is wider than the hole so that whoever stands by the shelf is heard. And no radio works in there
    void BuildSeal()
    {
        Piece seal = b.Empty("Shed Seal", 0f, 0f, 0f, false); Sdk.Set(b.AddScript(seal, "PuzzleSoundProof"), "material", 0);
        var mb = new MeshBuilder();
        foreach (var (foot, size, c, yaw) in roomsRecorded)
            if (c == SnowBlock || c == IsleKit.Ice) Kit.AddBox(mb, foot, new Vector3(Mathf.Max(0.1f, size.x - (size.x < 0.5f ? 0.1f : 0f)), size.y, Mathf.Max(0.1f, size.z - (size.z < 0.5f ? 0.1f : 0f))), Color.white, yaw);
        void Wall(bool alongX, float line, float c0, float c1, float centre)
        {
            void Part(float a0, float a1, float y0, float y1) { if (alongX) Block(mb, a0, a1, y0, y1, line - 0.08f, line + 0.08f, Color.white); else Block(mb, line - 0.08f, line + 0.08f, y0, y1, a0, a1, Color.white); }
            const float w = HatchW / 2f;
            Part(c0, centre - w, Y0, Ceil); Part(centre + w, c1, Y0, Ceil); Part(centre - w, centre + w, Y0, Sill - Plank - 0.01f); Part(centre - w, centre + w, Sill + HatchH + 0.01f, Ceil);
        }
        Wall(true, -10f, -6.7f, -4.3f, -5.5f); Wall(false, 0.2f, -2.9f, -0.5f, -1.7f); Wall(true, 4.0f, 7.3f, 9.7f, 8.5f);
        Piece walls = OnPad("Shed Seal Walls", mb, bare); walls.Go.GetComponent<MeshRenderer>().enabled = false; walls.Under(seal); CheckVoices(walls.Go.GetComponent<MeshCollider>());
        foreach (var (x0, x1, z0, z1) in new[] { (-11.3f, -2.7f, -16.3f, -10f), (-7f, 0.2f, -10f, -0.2f), (0.2f, 10f, -3.2f, 4f), (7f, 10f, 4f, 13.8f), (-6.3f, 7f, 9f, 15.6f) })
            b.Empty(string.Format(System.Globalization.CultureInfo.InvariantCulture, "Radio Hush {0:0.##} {1:0.##} {2:0.##}", x1 - x0, 4f, z1 - z0), (x0 + x1) / 2f, (z0 + z1) / 2f, Floor + 1.5f, false);
    }

    // The shed's rooms: walls, roofs and porches, one mesh a room (the game lights a mesh from no more than four lamps,
    // so one mesh for the whole shed would leave most of it dark). Interior faces as the old corridor plan; walls 0.3 m.
    // The walls between rooms are the hatch walls, built apart.
    void BuildRooms()
    {
        Color wall = SnowBlock, roof = IsleKit.Red;
        Kit.Recording = new List<(Vector3 foot, Vector3 size, Color c, float yaw)>();

        // the workshop: x -11..-3, z -16..-10; its north wall is hatch 1's line, the hatch wall between its two parts
        var mb = new MeshBuilder();
        WallZ(mb, -16.3f, -10f - HatchHalf, -11.3f, -11f, wall);
        WallZ(mb, -16.3f, -10f - HatchHalf, -3f, -2.7f, wall);
        WallX(mb, -11f, -3f, -16.3f, -16f, wall, WorkshopDoor.x);
        Block(mb, -11.3f, -6.7f, Y0, Ceil, -10f - HatchHalf, -10f + HatchHalf, wall);
        Block(mb, -4.3f, -2.7f, Y0, Ceil, -10f - HatchHalf, -10f + HatchHalf, wall);
        Block(mb, -11.3f, -2.7f, Ceil, RoofTop, -16.3f, -10f + HatchHalf, roof);
        Porch(mb, WorkshopDoor, 180f);
        OnPad("Workshop Walls", mb, snowy);

        // chamber 1: first leg x -6.7..-4.3 north to z -0.5, second leg east along z -2.9..-0.5 to hatch 2 (x 0.2)
        mb = new MeshBuilder();
        WallZ(mb, -10f + HatchHalf, -0.2f, -7f, -6.7f, wall, Chamber1Door.y);
        WallZ(mb, -10f + HatchHalf, -2.9f, -4.3f, -4f, wall);
        WallX(mb, -7f, 0.2f, -0.5f, -0.2f, wall);
        WallX(mb, -4f, 0.2f, -3.2f, -2.9f, wall);
        Block(mb, -7f, -4f, Ceil, RoofTop, -10f + HatchHalf, -0.2f, roof);
        Block(mb, -4f, 0.2f, Ceil, RoofTop, -3.2f, -0.2f, roof);
        Porch(mb, Chamber1Door, -90f);
        OnPad("Chamber 1 Walls", mb, snowy);

        // chamber 2: first leg east along z -2.9..-0.5 to x 9.7, second leg north (x 7.3..9.7) to hatch 3 (z 4)
        mb = new MeshBuilder();
        WallX(mb, 0.2f, 7.3f, -0.5f, -0.2f, wall);
        WallX(mb, 0.2f, 9.7f, -3.2f, -2.9f, wall, Chamber2Door.x);
        WallZ(mb, -0.2f, 4f, 7f, 7.3f, wall);
        WallZ(mb, -3.2f, 4f, 9.7f, 10f, wall);
        Block(mb, 0.2f, 10f, Ceil, RoofTop, -3.2f, -0.2f, roof);
        Block(mb, 7f, 10f, Ceil, RoofTop, -0.2f, 4f, roof);
        Porch(mb, Chamber2Door, 180f);
        OnPad("Chamber 2 Walls", mb, snowy);

        // the sleigh's room: a leg north (x 7.3..9.7) from hatch 3 to z 13.5, west along z 11.1..13.5 through the bay's
        // arch (x 2.8) and the hall, into the bay (x -6..0.2, z 9.3..15.3), which is open to the hall on its east
        mb = new MeshBuilder();
        WallZ(mb, 4f, 10.8f, 7f, 7.3f, wall);
        WallZ(mb, 4f, 13.8f, 9.7f, 10f, wall, SleighDoor.y);
        WallX(mb, 0.2f, 7.3f, 10.8f, 11.1f, wall);
        WallX(mb, 0.2f, 9.7f, 13.5f, 13.8f, wall);
        WallZ(mb, 9f, 15.6f, -6.3f, -6f, wall);
        WallX(mb, -6f, 0.5f, 9f, 9.3f, wall);
        WallX(mb, -6f, 0.5f, 15.3f, 15.6f, wall);
        WallZ(mb, 9.3f, 10.8f, 0.2f, 0.5f, wall);
        WallZ(mb, 13.8f, 15.3f, 0.2f, 0.5f, wall);
        Striped(mb, 2.8f - HatchHalf, 2.8f + HatchHalf, Y0, ArchTop, 11.1f, 12.3f - ArchHalf, IsleKit.Ice, IsleKit.Cream, 0.3f);
        Striped(mb, 2.8f - HatchHalf, 2.8f + HatchHalf, Y0, ArchTop, 12.3f + ArchHalf, 13.5f, IsleKit.Ice, IsleKit.Cream, 0.3f);
        Block(mb, 2.8f - HatchHalf, 2.8f + HatchHalf, ArchTop, Ceil, 11.1f, 13.5f, IsleKit.Ice);
        Block(mb, 7f, 10f, Ceil, RoofTop, 4f, 13.8f, roof);
        Block(mb, 0.5f, 7f, Ceil, RoofTop, 10.8f, 13.8f, roof);
        Block(mb, -6.3f, 0.5f, Ceil, RoofTop, 9f, 15.6f, roof);
        Porch(mb, SleighDoor, 90f);
        OnPad("Sleigh Bay Walls", mb, snowy);
        roomsRecorded = Kit.Recording; Kit.Recording = null;
    }

    // What stands indoors, one mesh a room, of a material that takes no snow: each room's floorboards (to the walls' inner faces: the turnstiles stand on the pad), the workshop's benches and crates, the sleigh and its reindeer in the bay
    void BuildFittings()
    {
        // the workshop: the presents' shelves along its east and west walls, two tiers each with a back, ends and a lip; a wrapping table by the hatch's wall, crates in the corner
        var mb = new MeshBuilder();
        Floorboards(mb, -11f, -3f, -16f, -10f - HatchHalf);
        foreach (bool east in new[] { false, true })
        {
            float wallX = east ? -3f : -11f, outX = east ? -3f - ShelfDeep : -11f + ShelfDeep, x0 = Mathf.Min(wallX, outX), x1 = Mathf.Max(wallX, outX), lip = east ? outX : outX - 0.03f;
            foreach (float y in ShelfTop) { Block(mb, x0, x1, y - 0.05f, y, ShelfZ0, ShelfZ1, IsleKit.Wood); Block(mb, lip, lip + 0.03f, y - 0.07f, y + 0.03f, ShelfZ0, ShelfZ1, IsleKit.DarkWood); }
            Block(mb, x0, x1, 1.86f, 1.92f, ShelfZ0 - 0.05f, ShelfZ1 + 0.05f, IsleKit.DarkWood);
            foreach (float z in new[] { ShelfZ0, ShelfZ1 }) Block(mb, x0, x1, 0f, 1.86f, z - 0.03f, z + 0.03f, IsleKit.DarkWood);
            Block(mb, east ? -3.09f : -11f, east ? -3f : -10.91f, 0f, 1.86f, ShelfZ0, ShelfZ1, IsleKit.Board);      // (over the snow blocks drawn on the wall)
            Block(mb, x0 + 0.06f, x1 - 0.06f, 0f, 0.43f, ShelfZ0, ShelfZ1, IsleKit.DarkWood);
        }
        Block(mb, -10.6f, -7.6f, 0.8f, 0.86f, -10.78f, -10.16f, IsleKit.Wood);
        foreach (float x in new[] { -10.5f, -7.7f }) foreach (float z in new[] { -10.72f, -10.22f }) Block(mb, x - 0.04f, x + 0.04f, 0f, 0.8f, z - 0.04f, z + 0.04f, IsleKit.DarkWood);
        Block(mb, -10.3f, -9.4f, 0.86f, 0.95f, -10.4f, -10.31f, IsleKit.Red); Block(mb, -10.2f, -9.3f, 0.86f, 0.95f, -10.55f, -10.46f, IsleKit.Green); Block(mb, -10.35f, -9.45f, 0.86f, 0.95f, -10.7f, -10.61f, IsleKit.Gold);      // rolls of paper
        Kit.AddDisc(mb, new Vector3(-8.6f, 0.86f, -10.45f), 0.12f, 0.1f, IsleKit.Red, 12); Kit.AddDisc(mb, new Vector3(-8.25f, 0.86f, -10.55f), 0.1f, 0.12f, IsleKit.Gold, 12);      // spools of ribbon
        Block(mb, -10.8f, -10f, 0f, 0.7f, -15.8f, -15.15f, IsleKit.Wood);
        Block(mb, -9.9f, -9.2f, 0f, 0.6f, -15.8f, -15.2f, IsleKit.DarkWood);
        Block(mb, -10.7f, -10.1f, 0.7f, 1.2f, -15.75f, -15.2f, IsleKit.DarkWood);
        OnPad("Workshop Fittings", mb, bare);

        mb = new MeshBuilder();
        Floorboards(mb, -6.7f, -4.3f, -10f + HatchHalf, -0.5f);
        Floorboards(mb, -4.3f, 0.2f - HatchHalf, -2.9f, -0.5f);
        OnPad("Chamber 1 Floor", mb, bare);

        mb = new MeshBuilder();
        Floorboards(mb, 0.2f + HatchHalf, 9.7f, -2.9f, -0.5f);
        Floorboards(mb, 7.3f, 9.7f, -0.5f, 4f - HatchHalf);
        OnPad("Chamber 2 Floor", mb, bare);

        // the sleigh's room: the sleigh, along x at (-3, 12.3), facing the hall: runners, a tub whose top is the bed, a
        // high back, and a board along the front and each side, so the bed is a tray 2.6 x 1.6 m that keeps what is set in it
        mb = new MeshBuilder();
        Floorboards(mb, 7.3f, 9.7f, 4f + HatchHalf, 13.5f);
        Floorboards(mb, 0.2f, 7.3f, 11.1f, 13.5f);
        Floorboards(mb, -6f, 0.2f, 9.3f, 15.3f);
        Block(mb, -4.8f, -1.0f, 0f, 0.12f, 11.5f, 11.62f, IsleKit.Gold);
        Block(mb, -4.8f, -1.0f, 0f, 0.12f, 12.98f, 13.1f, IsleKit.Gold);
        Block(mb, -1.0f, -0.88f, 0f, 0.45f, 11.5f, 11.62f, IsleKit.Gold);
        Block(mb, -1.0f, -0.88f, 0f, 0.45f, 12.98f, 13.1f, IsleKit.Gold);
        Block(mb, -4.6f, -1.4f, 0.12f, BedTop, 11.4f, 13.2f, IsleKit.Red);
        Block(mb, -4.6f, -4.2f, BedTop, 1.45f, 11.4f, 13.2f, IsleKit.Red);
        Block(mb, -1.6f, -1.4f, BedTop, 0.95f, 11.4f, 13.2f, IsleKit.Red);
        Block(mb, -4.2f, -1.6f, BedTop, 0.95f, 11.4f, 11.5f, IsleKit.Gold);
        Block(mb, -4.2f, -1.6f, BedTop, 0.95f, 13.1f, 13.2f, IsleKit.Gold);
        Reindeer(mb, -5.2f, 9.8f, 1f);
        Reindeer(mb, -3.8f, 9.8f, 1f);
        Reindeer(mb, -2.4f, 9.8f, 1f);
        OnPad("Sleigh Bay Fittings", mb, bare);

        // a gold star on the bay's south wall over the sleigh
        var star = new MeshBuilder();
        Kit.AddStar(star, new Vector3(-3.0f, 2.2f, 9.36f), 0.22f, 0.04f, IsleKit.Gold);
        OnPad("Bay Star", star, bare, false);
    }

    // Out of doors: the reindeer pen against the bay's north wall (a rail fence, open on its east side) and a few pines
    // where the pointsmen's stations stood
    void BuildYard()
    {
        var mb = new MeshBuilder();
        foreach (Vector2 post in new[] { new Vector2(-5.3f, 15.7f), new Vector2(-5.3f, 17.2f), new Vector2(-5.3f, 18.7f), new Vector2(-3.0f, 18.7f),
                                         new Vector2(-0.7f, 18.7f), new Vector2(-0.7f, 17.6f), new Vector2(-0.7f, 16.4f), new Vector2(-0.7f, 15.7f) })
            Block(mb, post.x - 0.06f, post.x + 0.06f, Y0, 1.1f, post.y - 0.06f, post.y + 0.06f, IsleKit.DarkWood);
        foreach (float y in new[] { 0.45f, 0.9f })
        {
            Block(mb, -5.33f, -5.27f, y, y + 0.1f, 15.6f, 18.7f, IsleKit.Wood);
            Block(mb, -5.3f, -0.7f, y, y + 0.1f, 18.67f, 18.73f, IsleKit.Wood);
            Block(mb, -0.73f, -0.67f, y, y + 0.1f, 17.6f, 18.7f, IsleKit.Wood);
            Block(mb, -0.73f, -0.67f, y, y + 0.1f, 15.6f, 16.4f, IsleKit.Wood);
        }
        Reindeer(mb, -4.0f, 17.7f, 1f);
        Reindeer(mb, -2.4f, 16.6f, -1f);

        // the pines are only drawn; a core inside each trunk is what a player bumps into
        var pines = new MeshBuilder();
        Vector3[] trees = { new Vector3(-14.2f, 4.6f, 3.5f), new Vector3(-12.5f, 3.8f, 13.5f), new Vector3(5.5f, 4.2f, 18.6f), new Vector3(14.2f, 5.0f, 16.5f), new Vector3(14.5f, 4.0f, -9.5f) };   // x, height, z
        for (int i = 0; i < trees.Length; i++)
        {
            Kit.AddPine(pines, new Vector3(trees[i].x, 0f, trees[i].z), trees[i].y, 310 + i);
            Block(mb, trees[i].x - 0.07f, trees[i].x + 0.07f, Y0, trees[i].y * 0.3f, trees[i].z - 0.07f, trees[i].z + 0.07f, IsleKit.DarkWood);
        }
        OnPad("Shed Yard", mb, snowy);
        OnPad("Shed Pines", pines, snowy, false);
    }

    // ---- drawn by hand (2026-12-11): every wall of the workshop, the two chambers and the sleigh's room is cut snow
    // blocks on both faces (the rooms are built of snow), every flat red roof edged with a fascia and icicles ----
    List<(Vector3 foot, Vector3 size, Color c, float yaw)> roomsRecorded;
    public override bool DressBuildings => false;
    public override void DrawBuildings(PuzzleBuilder b, Buildings.Hand h)
    {
        if (roomsRecorded == null) return;
        var origin = new Vector3(0f, Floor, 0f);
        var snow = new List<(Vector3, Vector3, Color, float)>();
        foreach (var r in roomsRecorded) if (r.c == SnowBlock) snow.Add(r);
        h.Boxes(snow, origin, 0f, 'n', SnowBlock);
        h.WallDetails(snow, origin, 0f, 1.0f, false);      // (its rooms are roofed: no coping)
        h.Frame(origin, 0f);
        foreach (var (foot, size, c, yaw) in roomsRecorded)
            if (c == IsleKit.Red && size.y < 0.6f && Mathf.Abs(yaw) < 0.01f)
                h.Fascia(foot.x - size.x / 2f, foot.x + size.x / 2f, foot.z - size.z / 2f, foot.z + size.z / 2f, foot.y + size.y, new Color(0.5f, 0.1f, 0.08f));
    }
}
