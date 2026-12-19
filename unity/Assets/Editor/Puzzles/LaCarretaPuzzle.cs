// La Carreta (a scenery pack): the summit's restaurant in the public build (the user, 2026-12-18: "For public release,
// change the restaurant at the summit to La Carreta ... Use images from Google to build out the space. Make it a build
// flag whether to have Cast Iron Pizza or La Carreta shown"). La Carreta Mexican Restaurant of Madison Heights, Virginia,
// rebuilt from its public photographs on Cast Iron Pizza's lot: the same terrace, the same 9 x 14 m footprint, the door
// in the same place, so the terrace's furniture, the disc golf and the teleporters serve both (SummitTerrace.cs says
// which is built). The real building is wider (a road-side restaurant under one hip roof); this one keeps its looks at
// the lot's size. Everything is drawn in code (tools\carreta_art.py paints the atlas): no photograph is in the pack.
//  - Outside: cream stucco over a salmon base, arched windows in white frames (two in the front, two by the booths on the
//    right), a pine door with nine panes standing open, a hip roof of clay barrel tiles under snow with clay ridges,
//    brown fascias and downpipes, the cart painting on the wall over the side patio (as on the restaurant's own wall),
//    the dark road sign with the name in red on a tall pole at the head of the terrace, paper-bag lanterns up the path.
//  - The dining room: saltillo tiles with dark insets, knotty pine wainscot under mango stucco, a black ceiling with dark
//    rafters, punched-tin star lanterns, rattan pendants, papel picado from wall to wall, a blue light line under the
//    ceiling. The host stand inside the door (pine, a glass shelf of sweets, baskets of menus) under the specials board
//    in its frame of bulbs; pine booths with carved tall backs in burgundy along both walls; two tables with red-seated
//    chairs; a half wall topped in white tile with plants in striped pots and rope posts; a star pinata.
//  - The raised corner at the back right (the restaurant's tiled steps and tile wall): two steps with Talavera risers up
//    to a platform with a corner booth in orange under a wall of mixed Talavera tiles; a stacked-stone pier with a tall
//    clay jar of branches at its foot.
//  - The bar at the back left: a pine front and a dark glossy top, four stools, a brass rail, taps, a back wall of mixed
//    planks with shelves of bottles, two televisions on the football, a green neon saguaro.
//  - The kitchen behind the bar's side wall, through swing doors and a pass with heat lamps: a griddle with tortillas, a
//    range with pots under a hood, a fryer, a prep table with limes, tomatoes and a molcajete, shelves, a sink.
// Players can carry off two sizzling fajita skillets and a basket of chips.
// Steps: a player does not climb an upright edge, so the two steps are drawn only and a hidden ramp carries the walk.
using System.Collections.Generic;
using System.IO;
using Bwm;
using UnityEngine;

public abstract partial class SummitRestaurant
{
    // ---- La Carreta's own measures (the shop's frame is the pizzeria's: x right looking out of the door, z out) ----
    const float CEave = 3.4f, CCeil = 3.4f, CKitCeil = 3.0f;      // wall tops outside, the dining room's and kitchen's ceilings
    const float CKitZ = -8.5f, CKitX = 0.5f;                       // the kitchen's front wall and its wall to the bar
    const float CWinSill = 0.9f, CWinSpring = 2.0f, CWinR = 0.95f; // the front's arched windows
    const float CSideSill = 1.25f, CSideR = 0.7f;                  // the right wall's, over the booths
    const float CPlatX = 1.5f, CPlatZ = -5.9f, CPlatH = 0.34f;     // the raised corner: x CPlatX..IX, z CPlatZ..CKitZ
    static readonly float[] CFrontWin = { -0.65f, 1.9f }, CSideWin = { -1.9f, -4.4f };      // window middles: x in the front, z on the right
    static readonly Color CClay = B(184, 96, 58), CSalmon = B(222, 146, 118), CCream = B(250, 226, 162), CMango = B(226, 160, 84);
    static readonly Color CBurgundy = B(132, 30, 42), COrange = B(222, 110, 44), CPine = Color.white, CDarkWood = B(64, 40, 28);
    static readonly Color CBrown = B(92, 60, 42), CTrim = B(240, 236, 226), CRope = B(196, 160, 110);
    static readonly Color[] CPaper = { B(236, 60, 130), B(250, 200, 40), B(40, 170, 190), B(60, 170, 80), B(240, 120, 30), B(140, 70, 180), B(220, 40, 50), B(250, 250, 244) };

    readonly MeshBuilder soft = new MeshBuilder();      // drawn only: steps, papel picado, hanging things, small table things
    // the wall painting and the road sign's faces, each a mesh of its own: a mesh drawn forward takes four lights, and as
    // part of the building's one mesh neither was lit by its own lamps at night (the path's lanterns took the four places)
    readonly MeshBuilder mural = new MeshBuilder(), roadSign = new MeshBuilder();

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

    // The part of a wall round a round-headed opening, from its springing up to the top of its arch: 'centre' is the
    // middle of the opening at the springing, on the wall's face; the face is seen from 'outward'
    void ArchInfill(MeshBuilder mb, Vector3 centre, Vector3 along, Vector3 outward, float radius, string name, Color tint)
    {
        const int n = 14;
        float t = Mt(name);
        for (int k = 0; k < n; k++)
        {
            float a0 = Mathf.PI * k / n, a1 = Mathf.PI * (k + 1) / n;
            float x0 = radius * Mathf.Cos(a0), x1 = radius * Mathf.Cos(a1), y0 = radius * Mathf.Sin(a0), y1 = radius * Mathf.Sin(a1);
            float aBase = Mathf.Min(x0, x1), yBase = Mathf.Min(y0, y1);
            if (radius - yBase > t) yBase = radius - t;
            Vector3 p0 = centre + along * x0 + up * y0, p1 = centre + along * x1 + up * y1, p2 = centre + along * x1 + up * radius, p3 = centre + along * x0 + up * radius;
            Color c0 = Shade(tint, p0, outward), c2 = Shade(tint, p2, outward);
            Color col = Color.Lerp(c0, c2, 0.5f);
            QuadUVOut(mb, p0, p1, p2, p3, WallUV(name, x0, y0, aBase, yBase), WallUV(name, x1, y1, aBase, yBase), WallUV(name, x1, radius, aBase, yBase), WallUV(name, x0, radius, aBase, yBase), col, outward);
        }
    }

    // A round-headed window through a 0.3 m wall: 'centre' is the opening's middle at floor level on the OUTER face,
    // 'along' runs along the wall, 'outward' points outside. Draws the arch infill on both faces (the rectangles round it
    // are the caller's), the reveals, a white frame with bars and a fanlight, the glass, a tiled sill inside.
    void ArchWindow(Vector3 centre, Vector3 along, Vector3 outward, float radius, float sill, float spring, Color outside, Color inside)
    {
        Vector3 inner = centre - outward * 0.3f, mid = centre - outward * 0.15f;
        ArchInfill(face, centre + up * spring, along, outward, radius, "stucco", outside);
        bool keep = shading; shading = true;
        ArchInfill(dine, inner + up * spring, along, -outward, radius, "stucco", inside);
        shading = keep;
        Vector4 w = R("white");
        Vector2 uv = new Vector2((w.x + w.z) * 0.5f, (w.y + w.w) * 0.5f);
        Color reveal = Scale(CTrim, 0.9f);
        // the reveals: jambs, the head's curve, the sill
        foreach (int sd in new[] { -1, 1 })
        {
            Vector3 a = centre + along * (sd * radius) + up * sill, bq = inner + along * (sd * radius) + up * sill;
            QuadUVOut(face, a, bq, bq + up * (spring - sill), a + up * (spring - sill), uv, uv, uv, uv, reveal, -along * sd);
        }
        const int n = 14;
        for (int k = 0; k < n; k++)
        {
            float a0 = Mathf.PI * k / n, a1 = Mathf.PI * (k + 1) / n;
            Vector3 d0 = along * (radius * Mathf.Cos(a0)) + up * (spring + radius * Mathf.Sin(a0)), d1 = along * (radius * Mathf.Cos(a1)) + up * (spring + radius * Mathf.Sin(a1));
            QuadUVOut(face, centre + d0, centre + d1, inner + d1, inner + d0, uv, uv, uv, uv, reveal, -(along * Mathf.Cos((a0 + a1) * 0.5f) + up * Mathf.Sin((a0 + a1) * 0.5f)));
            // the frame's head, and the glass of the fanlight
            Strut(face, mid + d0, mid + d1, 0.07f, 0.06f, CTrim, outward);
            Vector3 g0 = mid + along * ((radius - 0.03f) * Mathf.Cos(a0)) + up * (spring + (radius - 0.03f) * Mathf.Sin(a0)), g1 = mid + along * ((radius - 0.03f) * Mathf.Cos(a1)) + up * (spring + (radius - 0.03f) * Mathf.Sin(a1));
            glass.QuadUV(mid + up * spring, g0, g1, mid + up * spring, uv, uv, uv, uv, White, White, White, White);
        }
        QuadUVOut(face, centre + along * -radius + up * sill, centre + along * radius + up * sill, inner + along * radius + up * sill, inner + along * -radius + up * sill, uv, uv, uv, uv, reveal, up);
        // the frame: jambs, sill bar, the bar at the springing, a mullion, three bars in the fanlight
        foreach (int sd in new[] { -1, 1 }) Strut(face, mid + along * (sd * (radius - 0.03f)) + up * sill, mid + along * (sd * (radius - 0.03f)) + up * spring, 0.07f, 0.06f, CTrim, outward);
        foreach (float y in new[] { sill + 0.03f, spring }) Strut(face, mid - along * radius + up * y, mid + along * radius + up * y, 0.07f, 0.06f, CTrim, outward);
        Strut(face, mid + up * sill, mid + up * spring, 0.05f, 0.05f, CTrim, outward);
        Strut(face, mid - along * radius + up * ((sill + spring) * 0.5f), mid + along * radius + up * ((sill + spring) * 0.5f), 0.04f, 0.05f, CTrim, outward);
        foreach (float a in new[] { 0.25f, 0.5f, 0.75f }) Strut(face, mid + up * spring, mid + along * (radius * Mathf.Cos(Mathf.PI * a)) + up * (spring + radius * Mathf.Sin(Mathf.PI * a)), 0.04f, 0.05f, CTrim, outward);
        Pic(glass, mid + up * ((sill + spring) * 0.5f), Vector3.Cross(outward, up), up, 2f * radius - 0.06f, spring - sill, "white");
        // the sill inside: white tile, a little proud of the wall
        Vector3 s0 = inner + up * (sill - 0.05f) - outward * 0.06f, sr = Vector3.Cross(-outward, up);      // (a face seen from n has its right along cross(n, up))
        Tiled(dine, s0 + up * 0.05f, sr, Vector3.Cross(sr, up), 2f * radius + 0.1f, 0.18f, "tile_white", null, 0.6f, 0.6f);
        Pic(dine, s0 + up * 0.025f - outward * 0.09f, sr, up, 2f * radius + 0.1f, 0.05f, "tile_white", null, false, 0f, 1f, 0f, 0.08f);
    }

    // One plane of the hip roof in clay tiles: its eave from eaveA to eaveB, its ridge from ridgeA (above eaveA's end) to
    // ridgeB (the same point twice for a hip's triangle). Split into tiles' repeats and cut to the plane's edges.
    void RoofPlane(Vector3 eaveA, Vector3 eaveB, Vector3 ridgeA, Vector3 ridgeB)
    {
        Vector3 e = (eaveB - eaveA).normalized;
        float len = (eaveB - eaveA).magnitude;
        Vector3 slope = (ridgeA - eaveA) - e * Vector3.Dot(ridgeA - eaveA, e);
        float tall = slope.magnitude;
        slope /= tall;
        float sA = Vector3.Dot(ridgeA - eaveA, e), sB = Vector3.Dot(ridgeB - eaveA, e);
        Vector3 normal = Vector3.Cross(e, slope);
        if (normal.y < 0f) normal = -normal;
        Vector4 r = R("roof_tile");
        float tile = Mt("roof_tile");
        Color col = White;
        for (float t0 = 0f; t0 < tall - 0.001f; t0 += tile)
        {
            float t1 = Mathf.Min(tall, t0 + tile);
            float l0 = Mathf.Lerp(0f, sA, t0 / tall), r0 = Mathf.Lerp(len, sB, t0 / tall), l1 = Mathf.Lerp(0f, sA, t1 / tall), r1 = Mathf.Lerp(len, sB, t1 / tall);
            for (float s0 = 0f; s0 < len - 0.001f; s0 += tile)
            {
                float s1 = Mathf.Min(len, s0 + tile);
                float a0 = Mathf.Clamp(s0, l0, r0), b0 = Mathf.Clamp(s1, l0, r0), a1 = Mathf.Clamp(s0, l1, r1), b1 = Mathf.Clamp(s1, l1, r1);
                if (b0 - a0 < 0.002f && b1 - a1 < 0.002f) continue;
                Vector3 p0 = eaveA + e * a0 + slope * t0, p1 = eaveA + e * b0 + slope * t0, p2 = eaveA + e * b1 + slope * t1, p3 = eaveA + e * a1 + slope * t1;
                System.Func<float, float, Vector2> uv = (s, t) => new Vector2(Mathf.Lerp(r.x, r.z, Mathf.Clamp01((s - s0) / tile)), Mathf.Lerp(r.y, r.w, Mathf.Clamp01((t - t0) / tile)));
                QuadUVOut(face, p0, p1, p2, p3, uv(a0, t0), uv(b0, t0), uv(b1, t1), uv(a1, t1), col, normal);
            }
        }
        // the snow lying on it: from a ragged line part of the way up to the ridge, a hand deep, with a lip
        Color snow = new Color(0.93f, 0.95f, 1f, 1f);
        const float step = 0.3f, deep = 0.09f;
        for (float s0 = 0f; s0 < len - 0.001f; s0 += step)
        {
            float s1 = Mathf.Min(len, s0 + step);
            System.Func<float, float> edge = s => tall * (0.32f + 0.05f * Mathf.Sin(s * 1.3f + len) + 0.025f * Mathf.Sin(s * 3.1f + 1.7f));
            float ta = edge(s0), tb = edge(s1);
            System.Func<float, float, Vector3> at = (s, t) =>
            {
                float l = Mathf.Lerp(0f, sA, t / tall), rr = Mathf.Lerp(len, sB, t / tall);
                return eaveA + e * Mathf.Clamp(s, l, rr) + slope * t;
            };
            Vector3 q0 = at(s0, ta), q1 = at(s1, tb), q2 = at(s1, tall), q3 = at(s0, tall);
            if ((q1 - q0).magnitude < 0.01f && (q2 - q3).magnitude < 0.01f) continue;
            QuadOut(shell, q0 + normal * deep, q1 + normal * deep, q2 + normal * deep, q3 + normal * deep, normal, snow);
            QuadOut(shell, q0, q1, q1 + normal * deep, q0 + normal * deep, -slope + normal * 0.3f, snow);
        }
    }

    // a hanging star lantern of punched tin: a core with fourteen points, lit from inside (the glow mesh)
    void TinStar(Vector3 c, float radius, Color colour, float phase, float hang)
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
                Color shade = Scale(colour, 0.75f + 0.25f * ((i + k) % 2));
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

    // a row of papel picado between two points, sagging, each flag dyed in turn; drawn from both sides
    void PapelPicado(Vector3 a, Vector3 bEnd, float sag, int seed)
    {
        float len = (bEnd - a).magnitude;
        Vector3 along = (bEnd - a).normalized, normal = Vector3.Cross(up, along).normalized;
        const float fw = 0.3f, fh = 0.38f, gap = 0.05f;
        int n = Mathf.Max(1, Mathf.FloorToInt(len / (fw + gap)));
        float start = (len - n * (fw + gap) + gap) * 0.5f;
        Vector3 last = a;
        for (int k = 0; k < n; k++)
        {
            float t = (start + k * (fw + gap) + fw * 0.5f) / len;
            Vector3 top = Vector3.Lerp(a, bEnd, t) - up * (sag * 4f * t * (1f - t));
            Color dye = CPaper[(k + seed) % CPaper.Length];
            bool second = ((k + seed) % 2) == 1;
            float u0 = second ? 0.5f : 0f, u1 = second ? 1f : 0.5f;
            Pic(soft, top - up * (fh * 0.5f) + normal * 0.004f, along, up, fw, fh, "papel_picado", dye, false, u0, u1, 0f, 1f);
            Pic(soft, top - up * (fh * 0.5f) - normal * 0.004f, -along, up, fw, fh, "papel_picado", dye, true, u0, u1, 0f, 1f);
            Strut(soft, last, top, 0.006f, 0.006f, B(230, 226, 214));
            last = top;
        }
        Strut(soft, last, bEnd, 0.006f, 0.006f, B(230, 226, 214));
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
    protected void BuildCarreta(PuzzleBuilder builder)
    {
        b = builder;
        carreta = true;
        ceilSplit = CKitZ; ceilFront = CCeil; ceilBack = CKitCeil;
        rootPos = b.Root.transform.position;
        string dir = "Assets/Textures/Carreta/";
        var importer = UnityEditor.AssetImporter.GetAtPath(dir + "CarretaAtlas.png") as UnityEditor.TextureImporter;
        var nimporter = UnityEditor.AssetImporter.GetAtPath(dir + "CarretaNormals.png") as UnityEditor.TextureImporter;
        if (importer == null || nimporter == null || !File.Exists(dir + "CarretaAtlas.json")) throw new System.Exception("No La Carreta atlas in " + dir + ": run tools\\carreta_art.py");
        if (importer.wrapMode != TextureWrapMode.Clamp || importer.maxTextureSize < 4096 || importer.alphaIsTransparency || !importer.mipmapEnabled)
        { importer.wrapMode = TextureWrapMode.Clamp; importer.maxTextureSize = 4096; importer.alphaIsTransparency = false; importer.mipmapEnabled = true; importer.SaveAndReimport(); }
        if (nimporter.textureType != UnityEditor.TextureImporterType.NormalMap || nimporter.maxTextureSize < 4096 || nimporter.wrapMode != TextureWrapMode.Clamp)
        { nimporter.textureType = UnityEditor.TextureImporterType.NormalMap; nimporter.maxTextureSize = 4096; nimporter.wrapMode = TextureWrapMode.Clamp; nimporter.SaveAndReimport(); }
        var colours = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "CarretaAtlas.png");
        var normals = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "CarretaNormals.png");
        LoadAtlas(dir + "CarretaAtlas.json");

        snowy = IsleKit.Snowy(b); bare = IsleKit.Bare(b);
        System.Func<string, Color, float, Material> room = (name, light, level) => b.ShaderMaterial("BWM/Picture", name, m =>
        {
            m.SetTexture("_MainTex", colours); m.SetTexture("_NormalMap", normals); m.SetFloat("_Indoor", 1f);
            m.SetColor("_RoomColor", light); m.SetFloat("_RoomLevel", level); m.SetVector("_RoomDir", new Vector4(0.2f, 1f, 0.35f, 0f));
        });
        Material dining = room("Carreta Dining", new Color(1f, 0.85f, 0.68f), 0.62f);
        Material kitchen = room("Carreta Kitchen", new Color(0.95f, 0.97f, 1f), 0.8f);
        Material outside = b.ShaderMaterial("BWM/Picture", "Carreta Outside", m => { m.SetTexture("_MainTex", colours); m.SetTexture("_NormalMap", normals); m.SetFloat("_Indoor", 0f); });
        Material glowMat = b.ShaderMaterial("BWM/FairyLight", "Lantern Glow", m => { m.SetFloat("_Twinkle", 0.1f); m.SetFloat("_Glow", 1.8f); m.SetFloat("_Speed", 3.1f); });
        Material bulbMat = b.ShaderMaterial("BWM/FairyLight", "Carreta Bulbs", m => { m.SetFloat("_Twinkle", 0.04f); m.SetFloat("_Glow", 1.2f); m.SetFloat("_Speed", 2f); });
        Material glassMat = b.ShaderMaterial("BWM/Picture", "Carreta Glass", m =>
        {
            m.SetFloat("_AlphaMode", 1f); m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Indoor", 0f); m.renderQueue = 3000;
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

        CRooms();
        COutside();
        CDining();
        CCorner();
        CBar();
        CKitchen();
        Terrace();
        if (SummitTerrace.IsBoth)
        {
            // its own pad back to the plaza, on the forecourt's open side (the south-west terrace's is the disc golf pack's)
            Vector3 at = S(9.5f, 0f, Mathf.Min(2.6f, ShopFront - TerraceFrom - 1.6f));
            IsleKit.TeleportBooth(b, "Carreta", "Plaza", "ToPlaza", at.x, at.z, Mathf.Atan2(Side.x, Side.y) * Mathf.Rad2Deg, false, lift);
        }

        var indoors = new GameObject("Indoors Pizzeria");      // for Winter Walk: where it does not snow (the name both restaurants' rooms have)
        indoors.transform.SetParent(b.Root.transform, false);
        indoors.transform.position = S(0f, 2.2f, -D * 0.5f) + rootPos;
        indoors.transform.rotation = Quaternion.Euler(0f, shopYaw, 0f);
        indoors.transform.localScale = new Vector3(2f * W, 4.4f, D);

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
        Debug.Log("[BWM] La Carreta: " + Sdk.F(2f * W) + " x " + Sdk.F(D) + " m on a terrace " + Sdk.F(TerraceTo - TerraceFrom) + " m out from the summit at bearing " + Bearing + ", floor at " + Sdk.F(rootPos.y) + " m; " + lightMarkers + " lamps, " + seats + " seats");
    }

    // ================= the rooms' floors, walls and ceilings =================
    // a dining wall: pine boards to 1.1 m under a cap, mango stucco above; 'along' runs to the right looking at it
    void CWall(Vector3 foot, Vector3 along, float length, float from, float top, float lift = 0f)
    {
        if (length < 0.02f) return;
        Vector3 normal = Vector3.Cross(up, along).normalized;
        float cap = 1.1f + lift;
        if (from < cap) Upright(dine, foot + up * ((from + Mathf.Min(cap, top)) * 0.5f), along, length, Mathf.Min(cap, top) - from, "pine", CPine);
        if (top > cap) Tiled(dine, foot + up * ((Mathf.Max(cap, from) + top) * 0.5f), along, up, length, top - Mathf.Max(cap, from), "stucco", CMango);
        if (from < cap && top > cap)
        {
            bool keep = shading; shading = false;
            Pic(dine, foot + up * (cap + 0.03f) + normal * 0.03f, along, up, length, 0.06f, "pine", Scale(CPine, 0.8f), false, 0f, Mathf.Clamp01(length / 1.2f), 0f, 0.05f);
            Pic(dine, foot + up * (cap + 0.06f) + normal * 0.015f, along, -normal, length, 0.03f, "pine", Scale(CPine, 0.9f), false, 0f, Mathf.Clamp01(length / 1.2f), 0f, 0.03f);
            shading = keep;
        }
    }

    void CRooms()
    {
        walls.AddRange(new[]
        {
            new Vector4(-IX, -0.3f, IX, -0.3f), new Vector4(-IX, -0.3f, -IX, IZ), new Vector4(IX, -0.3f, IX, IZ), new Vector4(-IX, IZ, IX, IZ),
            new Vector4(CKitX, CKitZ, IX, CKitZ), new Vector4(CKitX, CKitZ, CKitX, IZ), new Vector4(CPlatX, CPlatZ, IX, CPlatZ), new Vector4(CPlatX, CPlatZ, CPlatX, CKitZ),
            new Vector4(-IX, -10.5f, -0.5f, -10.5f),
        });
        blobs.AddRange(new[]
        {
            new Vector4(-0.1f, -2.2f, 1.0f, 0.5f), new Vector4(-3.6f, -3.6f, 0.7f, 1.2f), new Vector4(-3.6f, -6.1f, 0.7f, 1.2f), new Vector4(3.6f, -1.9f, 0.7f, 1.2f),
            new Vector4(3.6f, -4.4f, 0.7f, 1.2f), new Vector4(-0.7f, -3.9f, 0.6f, 0.9f), new Vector4(-0.7f, -5.8f, 0.6f, 0.9f), new Vector4(0.95f, -4.2f, 0.25f, 1.5f),
            new Vector4(-2.3f, -10.1f, 1.9f, 0.4f), new Vector4(-2.2f, -13.4f, 2.0f, 0.4f), new Vector4(2.1f, -11.3f, 0.7f, 1.1f), new Vector4(3.85f, -10.8f, 0.4f, 2.0f),
        });
        pools.AddRange(new[] { new Vector2(-3.6f, -3.6f), new Vector2(-3.6f, -6.1f), new Vector2(3.6f, -1.9f), new Vector2(3.6f, -4.4f), new Vector2(-0.1f, -2.2f), new Vector2(-2.3f, -10.6f), new Vector2(2.4f, -11f) });

        shading = true;
        // floors: saltillo in the dining room and the bar, concrete in the kitchen
        float dz = -0.3f - CKitZ, bz = CKitZ - IZ;
        Tiled(dine, S(0f, 0.004f, (-0.3f + CKitZ) * 0.5f), rgt, fwd, 2f * IX, dz, "saltillo");
        Tiled(dine, S((-IX + CKitX) * 0.5f, 0.004f, (CKitZ + IZ) * 0.5f), rgt, fwd, CKitX + IX, bz, "saltillo");
        Tiled(kit, S((CKitX + IX) * 0.5f, 0.004f, (CKitZ + IZ) * 0.5f), rgt, fwd, IX - CKitX, bz, "concrete");
        // ceilings: black over the dining room and the bar, with dark rafters; pale in the kitchen
        Tiled(dine, S(0f, CCeil, (-0.3f + CKitZ) * 0.5f), rgt, -fwd, 2f * IX, dz, "ceiling_black");
        Tiled(dine, S((-IX + CKitX) * 0.5f, CCeil, (CKitZ + IZ) * 0.5f), rgt, -fwd, CKitX + IX, bz, "ceiling_black");
        Tiled(kit, S((CKitX + IX) * 0.5f, CKitCeil, (CKitZ + IZ) * 0.5f), rgt, -fwd, IX - CKitX, bz, "white", B(206, 206, 204));
        shading = false;
        for (float z = -1.2f; z > CKitZ + 0.3f; z -= 1.2f) TBox(soft, 0f, CCeil - 0.2f, z, 2f * IX, 0.2f, 0.12f, "timber", CDarkWood, null, 0f, true);
        for (float z = CKitZ - 0.6f; z > IZ + 0.3f; z -= 1.2f) TBox(soft, (-IX + CKitX) * 0.5f, CCeil - 0.2f, z, CKitX + IX, 0.2f, 0.12f, "timber", CDarkWood, null, 0f, true);
        shading = true;
        // walls. Left: the whole length. Right: to the kitchen, with the booths' two windows and the tile wall of the corner
        CWall(S(-IX, 0f, (-0.3f + IZ) * 0.5f), fwd, -0.3f - IZ, 0f, CCeil);
        {
            float z = -0.3f;
            foreach (float wz in CSideWin)
            {
                float a = wz + CSideR, c = wz - CSideR;
                CWall(S(IX, 0f, (z + a) * 0.5f), -fwd, z - a, 0f, CCeil);
                CWall(S(IX, 0f, wz), -fwd, 2f * CSideR, 0f, CSideSill);
                Tiled(dine, S(IX, (CWinSpring + CSideR + CCeil) * 0.5f, wz), -fwd, up, 2f * CSideR, CCeil - CWinSpring - CSideR, "stucco", CMango);
                z = c;
            }
            CWall(S(IX, 0f, (z + CPlatZ) * 0.5f), -fwd, z - CPlatZ, 0f, CCeil);
            // the corner: pine to 1.1 m over the platform, Talavera above, on the right wall and the kitchen's
            float len = CPlatZ - CKitZ, capY = CPlatH + 1.1f;
            Upright(dine, S(IX, (CPlatH + capY) * 0.5f, (CPlatZ + CKitZ) * 0.5f), -fwd, len, capY - CPlatH, "pine", CPine);
            Tiled(dine, S(IX, (capY + 2.9f) * 0.5f, (CPlatZ + CKitZ) * 0.5f), -fwd, up, len, 2.9f - capY, "talavera");
            Tiled(dine, S(IX, (2.9f + CCeil) * 0.5f, (CPlatZ + CKitZ) * 0.5f), -fwd, up, len, CCeil - 2.9f, "stucco", CMango);
            float wl = IX - CPlatX;
            Upright(dine, S((CPlatX + IX) * 0.5f, (CPlatH + capY) * 0.5f, CKitZ + 0.05f), -rgt, wl, capY - CPlatH, "pine", CPine);
            Tiled(dine, S((CPlatX + IX) * 0.5f, (capY + 2.9f) * 0.5f, CKitZ + 0.05f), -rgt, up, wl, 2.9f - capY, "talavera");
            Tiled(dine, S((CPlatX + IX) * 0.5f, (2.9f + CCeil) * 0.5f, CKitZ + 0.05f), -rgt, up, wl, CCeil - 2.9f, "stucco", CMango);
            CWall(S((CKitX + CPlatX) * 0.5f, 0f, CKitZ + 0.05f), -rgt, CPlatX - CKitX, 0f, CCeil);
        }
        // the front wall inside: round the door and the two windows
        {
            float x = -IX;
            CWall(S((x + DoorL) * 0.5f, 0f, -0.3f), rgt, DoorL - x, 0f, CCeil);
            CWall(S((DoorL + DoorR) * 0.5f, 0f, -0.3f), rgt, DoorR - DoorL, DoorTop + 0.08f, CCeil);
            x = DoorR;
            foreach (float wx in CFrontWin)
            {
                CWall(S((x + wx - CWinR) * 0.5f, 0f, -0.3f), rgt, wx - CWinR - x, 0f, CCeil);
                CWall(S(wx, 0f, -0.3f), rgt, 2f * CWinR, 0f, CWinSill);
                Tiled(dine, S(wx, (CWinSpring + CWinR + CCeil) * 0.5f, -0.3f), rgt, up, 2f * CWinR, CCeil - CWinSpring - CWinR, "stucco", CMango);
                x = wx + CWinR;
            }
            CWall(S((x + IX) * 0.5f, 0f, -0.3f), rgt, IX - x, 0f, CCeil);
        }
        // the bar's back wall: mixed planks; its side wall to the kitchen (a doorway and the pass through it)
        Tiled(dine, S((-IX + CKitX) * 0.5f, CCeil * 0.5f, IZ), -rgt, up, CKitX + IX, CCeil, "counter_planks");
        {
            float x = CKitX - 0.05f;
            CWall(S(x, 0f, (CKitZ - 0.8f + CKitZ) * 0.5f), -fwd, 0.8f, 0f, CCeil);                       // z -8.5..-9.3
            CWall(S(x, 0f, -9.8f), -fwd, 1.0f, 2.1f, CCeil);                                             // over the doorway -9.3..-10.3
            CWall(S(x, 0f, -10.6f), -fwd, 0.6f, 0f, CCeil);                                              // -10.3..-10.9
            CWall(S(x, 0f, -11.9f), -fwd, 2.0f, 0f, 1.05f);                                              // under the pass -10.9..-12.9
            CWall(S(x, 0f, -11.9f), -fwd, 2.0f, 1.9f, CCeil);                                            // over it
            CWall(S(x, 0f, (-12.9f + IZ) * 0.5f), -fwd, -12.9f - IZ, 0f, CCeil);
        }
        // the kitchen: white tile to 1.8 m, white above; its sides of the two partitions
        {
            float kx = (CKitX + IX) * 0.5f, kw = IX - CKitX;
            System.Action<Vector3, Vector3, float, float, float> tiled = (foot, along, length, from, top) =>
            {
                if (from < 1.8f) Tiled(kit, foot + up * ((from + Mathf.Min(1.8f, top)) * 0.5f), along, up, length, Mathf.Min(1.8f, top) - from, "tile_white");
                if (top > 1.8f) Tiled(kit, foot + up * ((Mathf.Max(1.8f, from) + top) * 0.5f), along, up, length, top - Mathf.Max(1.8f, from), "white", B(236, 232, 222));
            };
            tiled(S(IX, 0f, (CKitZ + IZ) * 0.5f), -fwd, bz, 0f, CKitCeil);
            tiled(S(kx, 0f, IZ), -rgt, kw, 0f, CKitCeil);
            tiled(S(kx, 0f, CKitZ - 0.05f), rgt, kw, 0f, CKitCeil);
            float x = CKitX + 0.05f;
            tiled(S(x, 0f, (CKitZ - 0.8f + CKitZ) * 0.5f), fwd, 0.8f, 0f, CKitCeil);
            tiled(S(x, 0f, -9.8f), fwd, 1.0f, 2.1f, CKitCeil);
            tiled(S(x, 0f, -10.6f), fwd, 0.6f, 0f, CKitCeil);
            tiled(S(x, 0f, -11.9f), fwd, 2.0f, 0f, 1.05f);
            tiled(S(x, 0f, -11.9f), fwd, 2.0f, 1.9f, CKitCeil);
            tiled(S(x, 0f, (-12.9f + IZ) * 0.5f), fwd, -12.9f - IZ, 0f, CKitCeil);
        }
        shading = false;
        // the partitions' ends and reveals: pine round the doorway and the pass; the wall over the kitchen up to the dining ceiling
        foreach (float z in new[] { -9.3f, -10.3f }) TBox(dine, CKitX, 0f, z, 0.16f, 2.1f, 0.06f, "pine", Scale(CPine, 0.85f));
        TBox(dine, CKitX, 2.1f, -9.8f, 0.16f, 0.06f, 1.06f, "pine", Scale(CPine, 0.85f), null, 0f, true);
        foreach (float z in new[] { -10.9f, -12.9f }) TBox(dine, CKitX, 1.05f, z, 0.14f, 0.85f, 0.05f, "pine", Scale(CPine, 0.85f));
        TBox(dine, CKitX, 1.9f, -11.9f, 0.14f, 0.05f, 2.05f, "pine", Scale(CPine, 0.85f), null, 0f, true);
        Tiled(dine, S((CKitX + IX) * 0.5f, (CKitCeil + CCeil) * 0.5f + 0.2f, CKitZ + 0.05f), -rgt, up, IX - CKitX, 0.01f, "white", Black);
        // the blue line of light under the ceiling, round the back of the dining room and the bar
        Color blue = new Color(0.25f, 0.45f, 1f);
        Kit.AddGlow(bulbs, S(-IX + 0.03f, CCeil - 0.12f, (-5f + IZ) * 0.5f), new Vector3(0.03f, 0.03f, -5f - IZ), shopYaw, blue, 0.2f);
        Kit.AddGlow(bulbs, S((-IX + CKitX) * 0.5f, CCeil - 0.12f, IZ + 0.03f), new Vector3(CKitX + IX, 0.03f, 0.03f), shopYaw, blue, 0.4f);
        Kit.AddGlow(bulbs, S(IX - 0.03f, CCeil - 0.12f, (-5f + CKitZ) * 0.5f), new Vector3(0.03f, 0.03f, -5f - CKitZ), shopYaw, blue, 0.6f);
        Kit.AddGlow(bulbs, S((CKitX + IX) * 0.5f, CCeil - 0.12f, CKitZ + 0.08f), new Vector3(IX - CKitX, 0.03f, 0.03f), shopYaw, blue, 0.8f);
    }

    // ================= outside =================
    void COutside()
    {
        // stucco walls: a salmon base, cream above. Each face is drawn round its openings.
        System.Action<Vector3, Vector3, float, float, float> ext = (foot, along, length, from, top) =>
        {
            if (length < 0.02f) return;
            if (from < 0.5f) Tiled(face, foot + up * ((from + Mathf.Min(0.5f, top)) * 0.5f), along, up, length, Mathf.Min(0.5f, top) - from, "stucco", CSalmon);
            if (top > 0.5f) Tiled(face, foot + up * ((Mathf.Max(0.5f, from) + top) * 0.5f), along, up, length, top - Mathf.Max(0.5f, from), "stucco", CCream);
        };
        // the front (seen from +z: along is -x)
        {
            float x = W;
            for (int k = CFrontWin.Length - 1; k >= 0; k--)
            {
                float wx = CFrontWin[k];
                ext(S((x + wx + CWinR) * 0.5f, 0f, 0f), -rgt, x - wx - CWinR, 0f, CEave);
                ext(S(wx, 0f, 0f), -rgt, 2f * CWinR, 0f, CWinSill);
                ext(S(wx, 0f, 0f), -rgt, 2f * CWinR, CWinSpring + CWinR, CEave);
                ArchWindow(S(wx, 0f, 0f), rgt, fwd, CWinR, CWinSill, CWinSpring, CCream, CMango);
                x = wx - CWinR;
            }
            ext(S((x + DoorR) * 0.5f, 0f, 0f), -rgt, x - DoorR, 0f, CEave);
            ext(S((DoorL + DoorR) * 0.5f, 0f, 0f), -rgt, DoorR - DoorL, DoorTop + 0.08f, CEave);
            ext(S((DoorL - W) * 0.5f, 0f, 0f), -rgt, DoorL + W, 0f, CEave);
        }
        // the right side (seen from +x: along is +z) with the booths' windows; the left and the back, plain
        {
            float z = -D;
            for (int k = CSideWin.Length - 1; k >= 0; k--)
            {
                float wz = CSideWin[k];
                ext(S(W, 0f, (z + wz - CSideR) * 0.5f), fwd, wz - CSideR - z, 0f, CEave);
                ext(S(W, 0f, wz), fwd, 2f * CSideR, 0f, CSideSill);
                ext(S(W, 0f, wz), fwd, 2f * CSideR, CWinSpring + CSideR, CEave);
                ArchWindow(S(W, 0f, wz), fwd, rgt, CSideR, CSideSill, CWinSpring, CCream, CMango);
                z = wz + CSideR;
            }
            ext(S(W, 0f, z * 0.5f), fwd, -z, 0f, CEave);
        }
        ext(S(-W, 0f, -D * 0.5f), -fwd, D, 0f, CEave);
        ext(S(0f, 0f, -D), rgt, 2f * W, 0f, CEave);
        // a moulding where the salmon stops
        // (not across the doorway: a bar at knee height there stopped everybody at the door)
        Kit.AddBox(shell, S((-W - 0.04f + DoorL) * 0.5f, 0.5f, 0.02f), new Vector3(DoorL + W + 0.04f, 0.05f, 0.04f), Kit.Dry(Scale(CSalmon, 0.85f)), shopYaw);
        Kit.AddBox(shell, S((DoorR + W + 0.04f) * 0.5f, 0.5f, 0.02f), new Vector3(W + 0.04f - DoorR, 0.05f, 0.04f), Kit.Dry(Scale(CSalmon, 0.85f)), shopYaw);

        // the door: a pine frame through the wall, the leaf standing open into the room, a wreath on it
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
        // the roof: clay tiles on four planes, overhanging 0.7 m; its soffit, fascia and gutters; clay ridges
        {
            const float over = 0.7f, pitch = 24f;
            float ex = W + over, ez0 = over, ez1 = -D - over, ey = CEave - 0.02f;
            float rise = ex * Mathf.Tan(pitch * Mathf.Deg2Rad), ry = ey + rise, rz0 = ez0 - ex, rz1 = ez1 + ex;
            Vector3 fl = S(-ex, ey, ez0), fr = S(ex, ey, ez0), bl = S(-ex, ey, ez1), br = S(ex, ey, ez1), ra = S(0f, ry, rz0), rb = S(0f, ry, rz1);
            RoofPlane(fr, fl, ra, ra);
            RoofPlane(bl, br, rb, rb);
            RoofPlane(fl, bl, ra, rb);
            RoofPlane(br, fr, rb, ra);
            foreach (var (a, c) in new[] { (fl, ra), (fr, ra), (bl, rb), (br, rb) })
            {
                Vector3 lo = Vector3.Lerp(a, c, 0.02f), hi = Vector3.Lerp(a, c, 0.34f);
                CylAlong(face, lo + up * 0.03f, hi + up * 0.03f, 0.1f, "roof_tile", Scale(White, 0.95f), 8);
            }
            Kit.AddBox(shell, S(0f, ry - 0.02f, (rz0 + rz1) * 0.5f), new Vector3(0.3f, 0.16f, rz0 - rz1 + 0.3f), new Color(0.93f, 0.95f, 1f, 1f), shopYaw);
            // soffit boards under the overhang, the fascia, gutters with downpipes at the front corners
            Color soffit = Kit.Dry(B(236, 230, 214)), fascia = Kit.Dry(CBrown);
            Kit.AddBox(shell, S(0f, ey - 0.1f, over * 0.5f), new Vector3(2f * ex, 0.06f, over), soffit, shopYaw);
            Kit.AddBox(shell, S(0f, ey - 0.1f, -D - over * 0.5f), new Vector3(2f * ex, 0.06f, over), soffit, shopYaw);
            foreach (int sd in new[] { -1, 1 }) Kit.AddBox(shell, S(sd * (W + over * 0.5f), ey - 0.1f, -D * 0.5f), new Vector3(over, 0.06f, D), soffit, shopYaw);
            Kit.AddBox(shell, S(0f, ey - 0.16f, ez0), new Vector3(2f * ex + 0.06f, 0.18f, 0.05f), fascia, shopYaw);
            Kit.AddBox(shell, S(0f, ey - 0.16f, ez1), new Vector3(2f * ex + 0.06f, 0.18f, 0.05f), fascia, shopYaw);
            foreach (int sd in new[] { -1, 1 }) Kit.AddBox(shell, S(sd * ex, ey - 0.16f, (ez0 + ez1) * 0.5f), new Vector3(0.05f, 0.18f, ez0 - ez1), fascia, shopYaw);
            foreach (int sd in new[] { -1, 1 })
            {
                float x = sd * (W - 0.12f);
                CylAlong(face, S(x, ey - 0.1f, 0.1f), S(x, 0.25f, 0.1f), 0.05f, "white", CBrown, 8);
                Strut(face, S(x, 0.25f, 0.1f), S(x, 0.08f, 0.3f), 0.1f, 0.1f, CBrown);
            }
            // icicles along the front eave
            var random = new System.Random(11);
            for (float x = -ex + 0.2f; x < ex - 0.1f; x += 0.22f + 0.3f * (float)random.NextDouble())
            {
                float l = 0.12f + 0.3f * (float)random.NextDouble();
                Vector3 top = S(x, ey - 0.25f, ez0 + 0.01f);
                QuadOut(shell, top - rgt * 0.025f, top + rgt * 0.025f, top - up * l, top - up * l, fwd, new Color(0.85f, 0.92f, 1f, 1f));
                QuadOut(shell, top - rgt * 0.025f, top + rgt * 0.025f, top - up * l, top - up * l, -fwd, new Color(0.85f, 0.92f, 1f, 1f));
            }
            // lights along the front and the patio side's eaves
            Kit.LightString(b, "Carreta Eave Lights", new List<Vector3> { S(-ex, ey - 0.3f, ez0 + 0.06f), S(-1.7f, ey - 0.3f, ez0 + 0.06f), S(1.7f, ey - 0.3f, ez0 + 0.06f), S(ex, ey - 0.3f, ez0 + 0.06f) }, 0.1f, 0.25f, false, false, 141);
            Kit.LightString(b, "Carreta Side Lights", new List<Vector3> { S(-ex - 0.06f, ey - 0.3f, ez0), S(-ex - 0.06f, ey - 0.3f, -4.5f), S(-ex - 0.06f, ey - 0.3f, -9.5f), S(-ex - 0.06f, ey - 0.3f, ez1) }, 0.1f, 0.25f, false, false, 142);
        }
        // the cart painting on the wall over the side patio, under two lamps on swan necks
        Pic(mural, S(-W - 0.012f, 1.85f, -6.6f), -fwd, up, 4.6f, 2.3f, "mural");
        foreach (float z in new[] { -5.5f, -7.7f })
        {
            Strut(shell, S(-W, 3.2f, z), S(-W - 0.45f, 3.3f, z), 0.025f, 0.025f, Iron);
            Lathe(face, S(-W - 0.5f, 3.18f, z), new[] { 0.14f, 0.08f, 0.03f }, new[] { 0f, 0.1f, 0.14f }, "white", Iron, 10);
            Glow(glow, -W - 0.5f, 3.19f, z, 0.16f, 0.02f, 0.16f, Warm, z);
        }
        Lamp(S(-W - 1.3f, 2.7f, -5.5f), "FFD8A8", 5.5f, 1.6f);
        Lamp(S(-W - 1.3f, 2.7f, -7.7f), "FFD8A8", 5.5f, 1.6f);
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
        float head = ShopFront - TerraceFrom;      // (the terrace's head: 17.5 m out from the door, 6 on the east terrace)
        for (float z = 3.0f; z < head - 1.9f; z += 1.4f)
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
        Lamp(S(-2.4f, 0.5f, Mathf.Min(6f, head - 2.5f)), "FFA850", 5.0f, 0.9f);
        Lamp(S(-2.4f, 0.5f, head > 13f ? 12f : head + 3f), "FFA850", 5.0f, 0.9f);
        // snow drifted against the right side and the back
        int drift = 0;
        foreach (var (x, z, along) in new[] { (W + 0.5f, -7.5f, true), (W + 0.5f, -12.0f, true), (-2.4f, -D - 0.5f, false), (1.6f, -D - 0.5f, false), (-W - 0.5f, -12.6f, true) })
        {
            Piece mound = b.MeshPiece("Carreta Drift " + (++drift), Kit.Mound(1.1f, 0.42f, 40 + drift), snowy, false);
            mound.Transform.position = S(x, -0.05f, z) + rootPos;
            mound.Transform.rotation = Quaternion.Euler(0f, shopYaw + (along ? 0f : 90f), 0f);
            mound.Transform.localScale = new Vector3(0.7f, 1f, 1.9f);
        }
        // window spill: warm light on the snow in front
        Lamp(S(-0.7f, 1.6f, 1.4f), "FFAA5A", 5.0f, 1.2f);
        Lamp(S(-2.4f, 2.0f, 1.0f), "FFAA5A", 4.5f, 1.0f);
    }

    // ================= the dining room =================
    // a booth against a side wall (wall +1 right, -1 left), its middle at zc: two pine benches with tall carved backs, a
    // pine table with chips and salsa, a rattan lamp over it
    void CBooth(float zc, int wall, Color dye, float lift = 0f)
    {
        float xa = wall * 3.0f, xw = wall * (IX - 0.01f), xm = (xa + xw) * 0.5f, len = Mathf.Abs(xw - xa);
        Color pineDark = Scale(CPine, 0.82f);
        foreach (int s in new[] { -1, 1 })
        {
            float seatFront = zc + s * 0.575f, seatBack = zc + s * 1.025f;
            TBox(dine, xm, lift, (seatFront + seatBack) * 0.5f, len, 0.33f, 0.45f, "pine", pineDark);
            TBox(dine, xm, lift + 0.33f, (seatFront + seatBack) * 0.5f - s * 0.01f, len, 0.12f, 0.43f, "vinyl", dye);
            CylAlong(dine, S(xa, lift + 0.39f, seatFront + s * 0.03f), S(xw, lift + 0.39f, seatFront + s * 0.03f), 0.06f, "vinyl", dye, 10);
            Vector3 lo = S(xm, lift + 0.45f, seatBack - s * 0.06f), hi = S(xm, lift + 1.0f, seatBack + s * 0.02f);
            Strut(dine, lo, hi, len, 0.12f, dye, rgt);
            // the tall pine back with its carved header: a row of small arches cut through under a shaped rail
            TBox(dine, xm, lift + 0.33f, seatBack + s * 0.085f, len, 0.92f, 0.07f, "pine", CPine);
            TBox(dine, xm, lift + 1.25f, seatBack + s * 0.085f, len + 0.04f, 0.3f, 0.07f, "pine", CPine);
            TBox(dine, xm, lift + 1.55f, seatBack + s * 0.085f, len + 0.08f, 0.05f, 0.11f, "pine", pineDark);
            for (int k = 0; k < 4; k++)
            {
                float hx = xm + (k - 1.5f) * (len / 4.4f);
                foreach (int fs in new[] { -1, 1 })
                {
                    Vector3 c = S(hx, lift + 1.36f, seatBack + s * 0.085f + fs * 0.037f);
                    Vector3 nrm = fwd * fs;
                    Pic(soft, c, Vector3.Cross(nrm, up), up, 0.13f, 0.1f, "white", B(46, 28, 20));
                    Disc(soft, c + up * 0.05f, nrm, up, 0.065f, "white", B(46, 28, 20), 10);
                }
            }
            TBox(dine, xa - wall * 0.02f, lift, zc + s * 0.83f, 0.04f, 1.25f, 0.58f, "pine", pineDark);
            for (int k = 0; k < 2; k++) Seat("Booth Seat", S(xa + wall * (0.32f + k * 0.55f), lift + 0.48f, zc + s * 0.8f), shopYaw + (s > 0 ? 180f : 0f), -0.03f, 0.075f);
        }
        // the table: a pine top under varnish, a turned pine leg
        float tx = xm - wall * 0.05f;
        TBox(dine, tx, lift + 0.705f, zc, 1.1f, 0.04f, 0.75f, "pine", Scale(CPine, 0.9f));
        Lathe(dine, S(tx, lift, zc), new[] { 0.2f, 0.06f, 0.05f, 0.08f, 0.05f, 0.1f }, new[] { 0f, 0.05f, 0.3f, 0.4f, 0.6f, 0.705f }, "pine", Scale(CPine, 0.8f), 10);
        ChipsAndSalsa(S(tx - wall * 0.05f, lift + 0.746f, zc));
        TBox(soft, xw - wall * 0.2f, lift + 0.745f, zc, 0.1f, 0.14f, 0.12f, "stainless", null, null, 0.3f);
        Cyl(soft, S(xw - wall * 0.2f, lift + 0.745f, zc + 0.13f), 0.02f, 0.09f, "glass_plain", "stainless", B(240, 240, 240), 8);
        Cyl(soft, S(xw - wall * 0.2f, lift + 0.745f, zc - 0.13f), 0.02f, 0.13f, "glass_plain", "white", B(190, 40, 30), 8);      // the hot sauce
        foreach (int sd in new[] { -1, 1 }) Pic(soft, S(tx + wall * 0.25f, lift + 0.747f, zc + sd * 0.22f), rgt, fwd, 0.16f, 0.22f, "menu_cover");
        RattanLamp(S(tx, 2.35f, zc), 0.2f, CCeil - 2.55f, true);
    }

    void CDining()
    {
        // ---- the host stand inside the door, facing it: pine, a tiled top, a glass shelf of sweets, baskets of menus ----
        {
            float x0 = -0.9f, x1 = 0.7f, zf = -1.9f, zb = -2.5f, xm = (x0 + x1) * 0.5f;
            TBox(dine, xm, 0f, (zf + zb) * 0.5f, x1 - x0, 1.05f, zf - zb, "pine", CPine);
            TBox(dine, xm, 1.05f, (zf + zb) * 0.5f, x1 - x0 + 0.08f, 0.04f, zf - zb + 0.08f, "pine", Scale(CPine, 0.75f));
            Box(dine, xm, 0f, zf + 0.012f, x1 - x0, 0.12f, 0.02f, B(150, 34, 36));                       // the red kick board
            // the open end with its glass shelf: jars of sweets, a blue and white bowl
            TBox(dine, x0 - 0.35f, 0f, (zf + zb) * 0.5f, 0.7f, 0.5f, zf - zb, "pine", CPine);
            Pic(glass, S(x0 - 0.35f, 0.82f, (zf + zb) * 0.5f), rgt, fwd, 0.66f, zf - zb - 0.06f, "white");
            foreach (var (dx, dye) in new[] { (-0.52f, B(236, 60, 130)), (-0.34f, B(250, 200, 40)), (-0.16f, B(60, 170, 80)) })
            {
                Lathe(soft, S(x0 + dx, 0.5f, -2.2f), new[] { 0.06f, 0.085f, 0.085f, 0.05f }, new[] { 0f, 0.03f, 0.13f, 0.17f }, "glass_plain", Color.Lerp(dye, White, 0.45f), 10, true, "stainless");
                for (int k = 0; k < 5; k++) Kit.AddBox(soft, S(x0 + dx + 0.03f * Mathf.Cos(k * 1.9f), 0.52f + 0.02f * k, -2.2f + 0.03f * Mathf.Sin(k * 1.9f)), Vector3.one * 0.03f, CPaper[(k * 3) % CPaper.Length], k * 31f);
            }
            Lathe(soft, S(x0 - 0.35f, 0.83f, -2.25f), new[] { 0.05f, 0.11f }, new[] { 0f, 0.05f }, "talavera", null, 12);
            // two baskets of menus in a crate at the right end's foot
            TBox(dine, x1 + 0.4f, 0f, -2.2f, 0.6f, 0.34f, 0.5f, "timber", B(170, 130, 90));
            TBox(soft, x1 + 0.4f, 0.34f, -2.2f, 0.5f, 0.24f, 0.4f, "woven");
            for (int k = 0; k < 6; k++) Pic(soft, S(x1 + 0.22f + k * 0.07f, 0.61f, -2.2f), -fwd, up + rgt * 0.25f, 0.34f, 0.2f, "menu_cover");
            // the specials board hung over the stand's left end, in a frame of small bulbs
            Vector3 c = S(x0 + 0.1f, 2.3f, -2.1f);
            TBox(soft, x0 + 0.1f, 1.82f, -2.1f, 1.02f, 0.96f, 0.05f, "white", B(120, 26, 28), null, 0f, true);
            Pic(soft, c + fwd * 0.027f, -rgt, up, 0.9f, 0.9f, "chalk_specials");
            Pic(soft, c - fwd * 0.027f, rgt, up, 0.9f, 0.9f, "chalk_specials");
            for (int k = 0; k < 28; k++)
            {
                float t = k / 28f * 4f; int side = (int)t; float f = t - side;
                float bx = side == 0 ? Mathf.Lerp(-0.48f, 0.48f, f) : side == 1 ? 0.48f : side == 2 ? Mathf.Lerp(0.48f, -0.48f, f) : -0.48f;
                float by = side == 0 ? 0.45f : side == 1 ? Mathf.Lerp(0.45f, -0.45f, f) : side == 2 ? -0.45f : Mathf.Lerp(-0.45f, 0.45f, f);
                foreach (int fs in new[] { -1, 1 }) GlowAt(bulbs, c + rgt * bx + up * by + fwd * (fs * 0.04f), 0.035f, 0.035f, 0.035f, Warm, k * 0.37f);
            }
            foreach (float dx in new[] { -0.4f, 0.4f }) Strut(soft, c + rgt * dx + up * 0.48f, c + rgt * dx + up * (CCeil - 2.3f), 0.01f, 0.01f, Black);
            Lamp(c + fwd * 0.6f, "FFC88C", 3.5f, 1.2f);
            Poinsettia(S(x1 - 0.2f, 1.09f, -2.2f), 1.2f);
        }
        // a waiting bench under the first window
        TBox(dine, CFrontWin[0], 0.36f, -0.6f, 1.7f, 0.06f, 0.42f, "pine", CPine);
        foreach (float x in new[] { CFrontWin[0] - 0.75f, CFrontWin[0] + 0.75f }) TBox(dine, x, 0f, -0.6f, 0.06f, 0.36f, 0.4f, "pine", Scale(CPine, 0.8f));
        for (int k = 0; k < 2; k++) Seat("Bench Seat", S(CFrontWin[0] - 0.4f + k * 0.8f, 0.5f, -0.62f), shopYaw + 180f, -0.08f, 0.05f);
        // ---- booths: two on each wall ----
        CBooth(-3.6f, -1, CBurgundy);
        CBooth(-6.1f, -1, CBurgundy);
        CBooth(-1.9f, 1, CBurgundy);
        CBooth(-4.4f, 1, CBurgundy);
        // ---- two tables in the middle, each with two chairs ----
        foreach (float z in new[] { -3.9f, -5.8f })
        {
            float x = -0.75f;
            TBox(dine, x, 0.71f, z, 0.8f, 0.04f, 0.8f, "pine", Scale(CPine, 0.9f));
            Lathe(dine, S(x, 0f, z), new[] { 0.22f, 0.06f, 0.05f, 0.08f, 0.05f, 0.1f }, new[] { 0f, 0.05f, 0.3f, 0.4f, 0.6f, 0.71f }, "pine", Scale(CPine, 0.8f), 10);
            ChipsAndSalsa(S(x - 0.1f, 0.751f, z));
            Disc(soft, S(x + 0.2f, 0.752f, z - 0.2f), up, fwd, 0.13f, "plate_top", null, 16);
            CChair(S(x, 0f, z + 0.62f), shopYaw + 180f);
            CChair(S(x, 0f, z - 0.62f), shopYaw);
        }
        // ---- the half wall between the tables and the right-hand aisle: pine, a white tile top, rope posts to a beam, plants ----
        {
            float x = 0.95f, z0 = -2.95f, z1 = -5.45f, zm = (z0 + z1) * 0.5f, len = z0 - z1;
            TBox(dine, x, 0f, zm, 0.16f, 1.0f, len, "pine", CPine);
            TBox(dine, x, 1.0f, zm, 0.26f, 0.05f, len + 0.06f, "tile_white", null, null, 0.6f);
            TBox(soft, x, 2.5f, zm, 0.14f, 0.14f, len + 0.06f, "timber", CDarkWood, null, 0f, true);
            for (int k = 0; k < 4; k++)
            {
                float z = Mathf.Lerp(z0 - 0.06f, z1 + 0.06f, k / 3f);
                CylAlong(dine, S(x, 1.05f, z), S(x, 2.5f, z), 0.045f, "woven", CRope, 8);
            }
            for (int k = 0; k < 3; k++)
            {
                float z = Mathf.Lerp(z0, z1, (k + 0.5f) / 3f);
                Vector3 foot = S(x, 1.05f, z);
                Lathe(soft, foot, new[] { 0.07f, 0.11f, 0.1f }, new[] { 0f, 0.14f, 0.17f }, "serape", null, 10);
                if (k == 1) { Poinsettia(foot + up * 0.02f, 1.3f); continue; }
                for (int n = 0; n < 9; n++)
                {
                    float a = n * 0.7f + k, lean = 0.12f + 0.05f * (n % 3);
                    Vector3 tip = foot + up * (0.5f + 0.06f * (n % 4)) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * lean;
                    Strut(soft, foot + up * 0.15f, tip, 0.05f, 0.006f, n % 2 == 0 ? B(52, 120, 64) : B(90, 150, 70), new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a)));
                }
            }
        }
        // ---- on the walls: sombreros over the left booths, a sun mirror between them, a serape over the right ones ----
        foreach (float z in new[] { -3.6f, -6.1f })
        {
            Vector3 c = S(-IX + 0.02f, 2.35f, z);
            Disc(soft, c + rgt * 0.02f, rgt, up, 0.36f, "woven", B(240, 214, 150), 20);
            Ring(soft, c + rgt * 0.03f, rgt, 0.36f, 0.035f, B(190, 40, 44), 18);
            CylAlong(soft, c + rgt * 0.02f, c + rgt * 0.2f, 0.13f, "woven", B(240, 214, 150), 12);
            Disc(soft, c + rgt * 0.2f, rgt, up, 0.11f, "woven", B(240, 214, 150), 12);
            Ring(soft, c + rgt * 0.06f, rgt, 0.14f, 0.03f, B(40, 130, 80), 12);
        }
        Disc(soft, S(-IX + 0.02f, 2.25f, -4.85f), rgt, up, 0.4f, "sun_mirror", null, 24);
        foreach (float z in new[] { -3.15f })
            Pic(soft, S(IX - 0.012f, 2.75f, z), -fwd, up, 0.9f, 0.5f, "serape", null, false, 0f, 0.9f, 0f, 1f);
        // ---- overhead: papel picado from wall to wall, tin stars, the pinata ----
        PapelPicado(S(-IX + 0.05f, 3.05f, -2.7f), S(IX - 0.05f, 3.05f, -2.7f), 0.3f, 0);
        PapelPicado(S(-IX + 0.05f, 3.05f, -5.0f), S(IX - 0.05f, 3.05f, -5.0f), 0.3f, 3);
        PapelPicado(S(-IX + 0.05f, 3.05f, -7.4f), S(IX - 0.05f, 3.05f, -7.4f), 0.3f, 5);
        PapelPicado(S(-IX + 0.05f, 3.05f, -9.6f), S(CKitX - 0.1f, 3.05f, -9.6f), 0.25f, 2);
        var stars = new[] { (-2.1f, 2.85f, -1.5f, 0.2f, 0), (1.6f, 2.7f, -3.4f, 0.26f, 1), (-1.9f, 2.8f, -4.9f, 0.18f, 2), (0.2f, 2.9f, -6.6f, 0.22f, 0), (-2.2f, 2.75f, -8.1f, 0.24f, 1), (2.6f, 2.95f, -5.6f, 0.16f, 2), (-0.6f, 2.95f, -11.9f, 0.18f, 0) };
        Color[] starCol = { new Color(1f, 0.86f, 0.55f), new Color(1f, 0.72f, 0.36f), new Color(0.78f, 0.9f, 1f) };
        foreach (var (x, y, z, r, c) in stars) TinStar(S(x, y, z), r, starCol[c], x + z, CCeil - y - r);
        Lamp(S(1.6f, 2.4f, -3.4f), "FFC98A", 4.0f, 0.9f);
        Lamp(S(-2.2f, 2.4f, -8.1f), "FFB86A", 4.0f, 0.9f);
        {
            // the star pinata: a ball of fringed paper with seven cones, each a different colour, tassels at their tips
            Vector3 c = S(-0.75f, 2.45f, -4.85f);
            Lathe(soft, c - up * 0.2f, new[] { 0.02f, 0.14f, 0.2f, 0.14f, 0.02f }, new[] { 0f, 0.07f, 0.2f, 0.33f, 0.4f }, "pinata_paper", B(250, 210, 60), 12);
            var dirs = new List<Vector3> { Vector3.up, Vector3.down };
            for (int k = 0; k < 5; k++) dirs.Add(new Vector3(Mathf.Cos(k * 1.2566f), 0.12f * (k % 2 == 0 ? 1f : -1f), Mathf.Sin(k * 1.2566f)).normalized);
            int n = 0;
            foreach (Vector3 d in dirs)
            {
                Color dye = CPaper[n++ % 7];
                Vector3 p1 = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized, p2 = Vector3.Cross(d, p1);
                Vector3 root = c + d * 0.15f, tip = c + d * 0.52f;
                Vector4 r = R("pinata_paper");
                for (int k = 0; k < 8; k++)
                {
                    float a0 = k * Mathf.PI / 4f, a1 = (k + 1) * Mathf.PI / 4f;
                    Vector3 q0 = root + (p1 * Mathf.Cos(a0) + p2 * Mathf.Sin(a0)) * 0.1f, q1 = root + (p1 * Mathf.Cos(a1) + p2 * Mathf.Sin(a1)) * 0.1f;
                    QuadUVOut(soft, q0, q1, tip, tip, new Vector2(r.x, r.y), new Vector2(r.z, r.y), new Vector2(r.z, r.w), new Vector2(r.x, r.w), dye, (q0 + q1) * 0.5f - c);
                }
                if (d.y < 0.9f) for (int k = 0; k < 3; k++) Strut(soft, tip, tip - up * 0.16f + new Vector3(Mathf.Cos(k * 2.1f), 0f, Mathf.Sin(k * 2.1f)) * 0.03f, 0.012f, 0.004f, CPaper[(n + k) % 7]);
            }
            Strut(soft, c + up * 0.5f, c + up * (CCeil - 2.45f), 0.008f, 0.008f, B(230, 226, 214));
        }
    }

    // ================= the raised corner: tiled steps, a corner booth under the Talavera wall, the stone pier =================
    void CCorner()
    {
        float x0 = CPlatX, x1 = IX - 0.01f, z0 = CPlatZ, z1 = CKitZ + 0.06f, h = CPlatH;
        float sz0 = -6.6f, sz1 = -7.8f;      // the steps come up the platform's west side between these
        // the platform: saltillo on top, a pine face to the room
        TBox(dine, (x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f, x1 - x0, h, z0 - z1, "pine", Scale(CPine, 0.85f), "saltillo");
        // the two steps, drawn only: saltillo treads with pine nosings, Talavera risers
        for (int k = 0; k < 2; k++)
        {
            float sx0 = x0 - 0.6f + k * 0.3f, top = (k + 1) * h * 0.5f;
            TBox(soft, sx0 + 0.15f, 0f, (sz0 + sz1) * 0.5f, 0.3f, top, sz0 - sz1, "pine", Scale(CPine, 0.85f), "saltillo", 1.2f);
            Pic(soft, S(sx0 - 0.003f, top - h * 0.25f, (sz0 + sz1) * 0.5f), -fwd, up, sz0 - sz1, h * 0.5f, "talavera", null, false, 0f, 1f, 0.34f * k, 0.34f * k + 0.165f);
            Box(soft, sx0 + 0.01f, top - 0.012f, (sz0 + sz1) * 0.5f, 0.04f, 0.024f, sz0 - sz1, B(150, 100, 56));
        }
        // the hidden ramp the walk goes up (a player does not climb an upright edge)
        {
            var ramp = new MeshBuilder();
            Vector3 a = S(x0 - 0.95f, 0f, sz0), bq = S(x0 - 0.95f, 0f, sz1), c = S(x0 + 0.02f, h, sz1), d = S(x0 + 0.02f, h, sz0);
            QuadOut(ramp, a, bq, c, d, up, White);
            Piece hidden = b.MeshPiece("Carreta Step Ramp", ramp.ToMesh(), bare, true);
            hidden.Go.GetComponent<MeshRenderer>().enabled = false;
        }
        // a pine rail with rope round the platform's open edges, but for the steps
        System.Action<Vector3, Vector3> rail = (from, to) =>
        {
            int posts = Mathf.Max(1, Mathf.RoundToInt((to - from).magnitude / 0.9f));
            for (int k = 0; k <= posts; k++)
            {
                Vector3 p = Vector3.Lerp(from, to, (float)k / posts);
                Kit.AddBox(dine, p, new Vector3(0.07f, 0.85f, 0.07f), B(150, 100, 56), shopYaw);
            }
            Strut(dine, from + up * 0.86f, to + up * 0.86f, 0.09f, 0.05f, B(150, 100, 56), up);
            Strut(soft, from + up * 0.5f, to + up * 0.5f, 0.03f, 0.03f, CRope);
        };
        rail(S(x0 + 0.05f, h, z0 - 0.05f), S(x1 - 0.05f, h, z0 - 0.05f));
        rail(S(x0 + 0.05f, h, z0 - 0.05f), S(x0 + 0.05f, h, sz0 + 0.02f));
        rail(S(x0 + 0.05f, h, sz1 - 0.02f), S(x0 + 0.05f, h, z1 + 0.05f));
        // the corner booth in orange: a bench along the kitchen's wall and one along the right wall, a long table
        {
            Color pineDark = Scale(CPine, 0.82f);
            float bz = z1 + 0.25f, bx = x1 - 0.25f;
            TBox(dine, (2.1f + x1) * 0.5f, h, bz, x1 - 2.1f, 0.33f, 0.5f, "pine", pineDark);
            TBox(dine, (2.1f + x1) * 0.5f, h + 0.33f, bz + 0.01f, x1 - 2.1f, 0.12f, 0.48f, "vinyl", COrange);
            Strut(dine, S((2.1f + x1) * 0.5f, h + 0.45f, z1 + 0.1f), S((2.1f + x1) * 0.5f, h + 1.0f, z1 + 0.04f), x1 - 2.1f, 0.1f, COrange, rgt);
            TBox(dine, bx, h, (bz + 0.25f + z0 - 0.5f) * 0.5f, 0.5f, 0.33f, z0 - 0.5f - bz - 0.25f, "pine", pineDark);
            TBox(dine, bx - 0.01f, h + 0.33f, (bz + 0.25f + z0 - 0.5f) * 0.5f, 0.48f, 0.12f, z0 - 0.5f - bz - 0.25f, "vinyl", COrange);
            Strut(dine, S(x1 - 0.1f, h + 0.45f, (bz + z0 - 0.5f) * 0.5f), S(x1 - 0.04f, h + 1.0f, (bz + z0 - 0.5f) * 0.5f), 0.1f, z0 - 0.5f - bz, COrange, rgt);
            float tx = 2.95f, tz = -7.2f;
            TBox(dine, tx, h + 0.705f, tz, 1.1f, 0.04f, 1.3f, "pine", Scale(CPine, 0.9f));
            Lathe(dine, S(tx, h, tz), new[] { 0.24f, 0.06f, 0.05f, 0.08f, 0.05f, 0.1f }, new[] { 0f, 0.05f, 0.3f, 0.4f, 0.6f, 0.705f }, "pine", Scale(CPine, 0.8f), 10);
            ChipsAndSalsa(S(tx - 0.1f, h + 0.746f, tz + 0.3f));
            Disc(soft, S(tx + 0.1f, h + 0.747f, tz - 0.3f), up, fwd, 0.14f, "plate_top", null, 16);
            Disc(soft, S(tx - 0.25f, h + 0.747f, tz - 0.25f), up, fwd, 0.14f, "plate_top", null, 16);
            for (int k = 0; k < 3; k++) Seat("Corner Seat", S(2.5f + k * 0.55f, h + 0.48f, bz + 0.05f), shopYaw, -0.03f, 0.075f);
            for (int k = 0; k < 2; k++) Seat("Corner Seat", S(bx - 0.05f, h + 0.48f, -6.5f - k * 0.6f), shopYaw - 90f, -0.03f, 0.075f);
            RattanLamp(S(tx, 2.45f, tz), 0.22f, CCeil - 2.67f, true);
        }
        // the stacked-stone pier where the kitchen's corner comes into the room, a tall clay jar of branches at its foot
        TBox(dine, CKitX + 0.1f, 0f, CKitZ + 0.12f, 0.62f, CCeil, 0.62f, "stone_stack");
        {
            Vector3 foot = S(-0.25f, 0f, CKitZ + 0.35f);
            Lathe(dine, foot, new[] { 0.14f, 0.24f, 0.27f, 0.2f, 0.1f, 0.13f }, new[] { 0f, 0.2f, 0.5f, 0.75f, 0.86f, 0.92f }, "stucco", CClay, 14);
            var random = new System.Random(5);
            for (int k = 0; k < 9; k++)
            {
                float a = k * 0.7f, lean = 0.1f + 0.25f * (float)random.NextDouble();
                Vector3 tip = foot + up * (1.6f + 0.5f * (float)random.NextDouble()) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * lean;
                Strut(soft, foot + up * 0.9f, tip, 0.012f, 0.012f, B(120, 96, 76));
                Strut(soft, Vector3.Lerp(foot + up * 0.9f, tip, 0.6f), Vector3.Lerp(foot + up * 0.9f, tip, 0.85f) + new Vector3(Mathf.Sin(a), 0.1f, Mathf.Cos(a)) * 0.15f, 0.008f, 0.008f, B(120, 96, 76));
            }
        }
    }

    // ================= the bar =================
    void CBar()
    {
        float x0 = -IX + 0.01f, x1 = -0.5f, zf = -10.5f, zb = -11.15f, xm = (x0 + x1) * 0.5f, len = x1 - x0;
        // the counter: a pine front, a dark glossy top with a rolled edge, a brass foot rail
        TBox(dine, xm, 0f, (zf + zb) * 0.5f, len, 1.06f, zf - zb, "pine", CPine);
        TBox(dine, xm, 1.06f, (zf + zb) * 0.5f, len + 0.04f, 0.05f, zf - zb + 0.16f, "wood_dark", B(70, 50, 40));
        TBox(dine, x1 + 0.02f, 0f, (zf + zb) * 0.5f, 0.04f, 1.06f, zf - zb, "pine", Scale(CPine, 0.85f));
        CylAlong(dine, S(x0, 0.2f, zf + 0.14f), S(x1, 0.2f, zf + 0.14f), 0.025f, "copper", Gold, 8);
        for (int k = 0; k < 4; k++) Strut(dine, S(x0 + 0.3f + k * 1.05f, 0.2f, zf + 0.14f), S(x0 + 0.3f + k * 1.05f, 0.2f, zf), 0.02f, 0.02f, Gold);
        // four stools
        for (int k = 0; k < 4; k++)
        {
            float x = -3.6f + k * 0.9f, z = zf + 0.42f;
            Cyl(dine, S(x, 0.76f, z), 0.17f, 0.06f, "vinyl", "vinyl", CBurgundy, 14);
            Cyl(dine, S(x, 0f, z), 0.03f, 0.76f, "pipe_iron", null, Black, 8);
            Cyl(dine, S(x, 0f, z), 0.2f, 0.02f, "pipe_iron", "pipe_iron", Black, 14);
            Ring(dine, S(x, 0.3f, z), up, 0.15f, 0.018f, Chrome, 12);
            Seat("Bar Stool", S(x, 0.9f, z), shopYaw + 180f, -0.08f, 0f);
        }
        // on the counter: a tap tower, glasses, limes in a bowl, chips
        {
            Vector3 c = S(-2.2f, 1.11f, (zf + zb) * 0.5f - 0.1f);
            Cyl(dine, c, 0.05f, 0.34f, "stainless", "stainless", null, 10);
            CylAlong(dine, c + up * 0.34f - rgt * 0.3f, c + up * 0.34f + rgt * 0.3f, 0.045f, "stainless", null, 10);
            Color[] handles = { B(200, 40, 40), B(40, 110, 60), B(240, 200, 60), B(30, 30, 30) };
            for (int k = 0; k < 4; k++)
            {
                Vector3 t = c + up * 0.34f + rgt * (-0.225f + k * 0.15f) + fwd * 0.05f;
                Strut(dine, t, t + fwd * 0.05f - up * 0.03f, 0.02f, 0.02f, Chrome);
                Strut(soft, t + up * 0.04f, t + up * 0.24f + fwd * 0.03f, 0.03f, 0.03f, handles[k]);
            }
            for (int k = 0; k < 6; k++) Lathe(soft, S(-3.5f + (k % 3) * 0.09f, 1.11f, zb + 0.15f + (k / 3) * 0.09f), new[] { 0.03f, 0.04f }, new[] { 0f, 0.13f }, "glass_plain", B(225, 235, 240), 8);
            Lathe(soft, S(-1.1f, 1.11f, zb + 0.2f), new[] { 0.05f, 0.11f }, new[] { 0f, 0.06f }, "talavera", null, 12);
            for (int k = 0; k < 6; k++) Kit.AddBall(soft, S(-1.1f + 0.05f * Mathf.Cos(k * 1.1f), 1.19f + 0.02f * (k % 2), zb + 0.2f + 0.05f * Mathf.Sin(k * 1.1f)), 0.03f, k % 3 == 0 ? B(240, 210, 60) : B(110, 180, 60));
            ChipsAndSalsa(S(-2.9f, 1.111f, zf - 0.22f));
        }
        // the back bar along the plank wall: a pine cabinet, two shelves of bottles, two televisions, the neon saguaro
        {
            float bz = IZ + 0.26f;
            TBox(dine, xm, 0f, bz, len, 0.92f, 0.5f, "pine", CPine);
            TBox(dine, xm, 0.92f, bz, len + 0.02f, 0.04f, 0.54f, "wood_dark", B(70, 50, 40));
            TBox(dine, x0 + 0.45f, 0f, bz + 0.02f, 0.8f, 0.9f, 0.56f, "stainless");                          // a bottle cooler
            foreach (float y in new[] { 1.45f, 1.9f })
            {
                TBox(dine, xm, y, IZ + 0.12f, len - 0.3f, 0.035f, 0.22f, "pine", Scale(CPine, 0.8f), null, 0f, true);
                Kit.AddGlow(bulbs, S(xm, y - 0.02f, IZ + 0.2f), new Vector3(len - 0.4f, 0.012f, 0.012f), shopYaw, new Color(1f, 0.78f, 0.5f), y);
            }
            var random = new System.Random(8);
            Color[] glassC = { B(60, 110, 60), B(120, 70, 30), B(220, 225, 230), B(200, 160, 60), B(40, 60, 110), B(170, 40, 40), B(230, 200, 150) };
            foreach (float y in new[] { 0.96f, 1.485f, 1.935f })
                for (float x = x0 + (y < 1f ? 1.1f : 0.35f); x < x1 - 0.25f; x += 0.1f + 0.05f * (float)random.NextDouble())
                {
                    float hgt = 0.2f + 0.12f * (float)random.NextDouble(), rad = 0.028f + 0.012f * (float)random.NextDouble();
                    Color g = glassC[random.Next(glassC.Length)];
                    Lathe(soft, S(x, y, IZ + 0.12f + 0.06f * ((float)random.NextDouble() - 0.5f)), new[] { rad, rad, rad * 0.4f, rad * 0.4f }, new[] { 0f, hgt * 0.62f, hgt * 0.78f, hgt }, "glass_plain", g, 7, true, "white");
                }
            foreach (float x in new[] { -3.2f, -1.4f })
            {
                TBox(soft, x, 2.38f, IZ + 0.05f, 1.2f, 0.7f, 0.06f, "white", B(18, 18, 20), null, 0f, true);
                Pic(soft, S(x, 2.73f, IZ + 0.082f), -rgt, up, 1.12f, 0.63f, "tv_soccer", new Color(1.25f, 1.25f, 1.25f));
            }
            Lamp(S(-2.3f, 2.6f, IZ + 0.9f), "A8E0B0", 3.5f, 0.8f);
        }
        {
            // the neon saguaro on the left wall behind the bar
            Color neon = new Color(0.3f, 1f, 0.45f);
            float x = -IX + 0.05f, z = -12.3f, y = 1.75f;
            System.Action<float, float, float, float> tube = (za, ya, zc, yc) =>
            {
                Vector3 a = S(x, ya, za), c = S(x, yc, zc), midp = (a + c) * 0.5f;
                Kit.AddGlow(bulbs, midp, new Vector3(0.03f, Mathf.Abs(yc - ya) + 0.03f, Mathf.Abs(zc - za) + 0.03f), shopYaw, neon, 0.3f);
            };
            tube(z, y, z, y + 1.0f);
            tube(z, y + 0.35f, z + 0.25f, y + 0.35f); tube(z + 0.25f, y + 0.35f, z + 0.25f, y + 0.75f);
            tube(z, y + 0.5f, z - 0.22f, y + 0.5f); tube(z - 0.22f, y + 0.5f, z - 0.22f, y + 0.85f);
            Kit.AddGlow(bulbs, S(x, y - 0.02f, z), new Vector3(0.03f, 0.03f, 0.7f), shopYaw, new Color(1f, 0.35f, 0.55f), 0.5f);
            Lamp(S(x + 0.5f, y + 0.5f, z), "50FF78", 2.5f, 0.7f);
        }
        // rattan pendants over the counter
        for (int k = 0; k < 3; k++) RattanLamp(S(-3.5f + k * 1.3f, 2.3f, (zf + zb) * 0.5f), 0.17f, CCeil - 2.47f, k == 1);
        // swing doors of slatted pine, hooked open, in the kitchen's doorway
        foreach (int sd in new[] { -1, 1 })
        {
            float hz = sd > 0 ? -9.33f : -10.27f;
            Vector3 hinge = S(CKitX + 0.1f, 0.45f, hz), free = hinge + (rgt * 0.42f - fwd * (sd * 0.12f));
            Vector3 mid = (hinge + free) * 0.5f + up * 0.45f;
            Strut(soft, mid - up * 0.45f, mid + up * 0.45f, 0.44f, 0.03f, Scale(CPine, 0.9f), free - hinge);
        }
    }

    // ================= the kitchen =================
    void CKitchen()
    {
        float kx1 = IX - 0.01f;
        // the pass: a steel shelf through the wall, heat lamps over it, plates waiting
        TBox(kit, CKitX, 1.02f, -11.9f, 0.5f, 0.04f, 1.96f, "stainless", null, null, 0f, true);
        foreach (float z in new[] { -11.4f, -12.4f })
        {
            Lathe(kit, S(CKitX + 0.05f, 1.62f, z), new[] { 0.13f, 0.06f, 0.03f }, new[] { 0f, 0.12f, 0.2f }, "copper", null, 10);
            Strut(kit, S(CKitX + 0.05f, 1.82f, z), S(CKitX + 0.05f, 1.9f, z), 0.015f, 0.015f, Black);
            Kit.AddGlow(glow, S(CKitX + 0.05f, 1.62f, z), new Vector3(0.14f, 0.02f, 0.14f), shopYaw, new Color(1f, 0.5f, 0.2f), z);
        }
        Disc(kit, S(CKitX - 0.02f, 1.063f, -12.5f), up, fwd, 0.14f, "plate_top", null, 16);
        Lamp(S(CKitX, 1.5f, -11.9f), "FF9050", 2.5f, 0.9f);
        // the cook line along the right wall: griddle, range, fryer, under a hood
        {
            float x = kx1 - 0.4f;
            TBox(kit, x, 0f, -9.6f, 0.8f, 0.9f, 1.1f, "stainless");                                        // the griddle
            TBox(kit, x, 0.9f, -9.6f, 0.74f, 0.03f, 1.04f, "pipe_iron", B(40, 40, 42), null, 0f);
            for (int k = 0; k < 5; k++) Disc(kit, S(x - 0.15f + (k % 2) * 0.3f, 0.932f, -9.25f - k * 0.17f), up, fwd, 0.09f, "white", B(236, 214, 170), 12);      // tortillas
            TBox(kit, x, 0f, -10.95f, 0.8f, 0.9f, 1.5f, "stainless");                                      // the range
            TBox(kit, x, 0.9f, -10.95f, 0.76f, 0.02f, 1.46f, "pipe_iron", B(30, 30, 32));
            for (int k = 0; k < 6; k++) Ring(kit, S(x - 0.18f + (k % 2) * 0.36f, 0.93f, -10.45f - (k / 2) * 0.5f), up, 0.11f, 0.02f, B(20, 20, 22), 10);
            Lathe(kit, S(x - 0.18f, 0.94f, -10.45f), new[] { 0.13f, 0.14f, 0.14f }, new[] { 0f, 0.02f, 0.2f }, "copper", null, 12, true, "salsa_top");
            Lathe(kit, S(x + 0.18f, 0.94f, -10.95f), new[] { 0.15f, 0.16f, 0.16f }, new[] { 0f, 0.02f, 0.28f }, "stainless", null, 12, true, "stainless");
            Lathe(kit, S(x - 0.18f, 0.94f, -11.45f), new[] { 0.16f, 0.17f, 0.17f, 0.2f }, new[] { 0f, 0.01f, 0.05f, 0.06f }, "pipe_iron", Black, 12, true, "fajita_top");
            for (int k = 0; k < 6; k++) Disc(kit, S(x - 0.402f, 0.8f, -10.35f - k * 0.24f), -rgt, up, 0.025f, "white", Black, 8);      // the knobs
            Pic(kit, S(x - 0.402f, 0.4f, -10.95f), -fwd, up, 1.3f, 0.5f, "stainless_baffle", B(120, 120, 122));
            TBox(kit, x, 0f, -12.2f, 0.8f, 0.9f, 0.8f, "stainless");                                       // the fryer
            Tiled(kit, S(x, 0.905f, -12.2f), rgt, fwd, 0.7f, 0.7f, "white", B(214, 168, 60));
            foreach (float z in new[] { -12.02f, -12.38f }) { Box(kit, x, 0.9f, z, 0.28f, 0.03f, 0.26f, B(150, 150, 152)); Strut(kit, S(x - 0.1f, 0.93f, z), S(x - 0.45f, 1.15f, z), 0.02f, 0.02f, Black); }
            TBox(kit, x - 0.05f, 2.0f, -10.8f, 0.9f, 0.5f, 3.7f, "stainless", null, null, 0f, true);       // the hood
            for (int k = 0; k < 5; k++) Pic(kit, S(x - 0.502f, 2.12f, -9.4f - k * 0.7f), -fwd, up, 0.6f, 0.22f, "stainless_baffle");
            TBox(kit, x + 0.1f, 2.5f, -10.8f, 0.5f, CKitCeil - 2.5f, 0.6f, "stainless");
        }
        // the prep table in the middle: a board, limes and tomatoes, an avocado, the molcajete, a tortilla press
        {
            float x = 2.1f, z = -11.2f;
            TBox(kit, x, 0.86f, z, 0.9f, 0.04f, 1.9f, "stainless", null, null, 0f, true);
            foreach (var (dx, dz) in new[] { (-0.4f, -0.9f), (0.4f, -0.9f), (-0.4f, 0.9f), (0.4f, 0.9f) }) Cyl(kit, S(x + dx, 0f, z + dz), 0.025f, 0.86f, "stainless", null, null, 8);
            TBox(kit, x, 0.2f, z, 0.86f, 0.03f, 1.86f, "stainless", null, null, 0f, true);
            TBox(kit, x, 0.9f, z + 0.45f, 0.5f, 0.03f, 0.7f, "pine", Scale(CPine, 0.9f));
            var random = new System.Random(4);
            for (int k = 0; k < 9; k++)
            {
                bool lime = k % 2 == 0;
                Kit.AddBall(kit, S(x - 0.15f + 0.3f * (float)random.NextDouble(), 0.96f, z + 0.25f + 0.4f * (float)random.NextDouble()), lime ? 0.03f : 0.04f, lime ? B(110, 180, 60) : B(204, 44, 36));
            }
            Lathe(kit, S(x + 0.1f, 0.9f, z - 0.35f), new[] { 0.07f, 0.13f, 0.14f, 0.11f }, new[] { 0f, 0.03f, 0.1f, 0.1f }, "stone_stack", B(120, 120, 124), 12, true, "salsa_top");      // the molcajete
            TBox(kit, x - 0.15f, 0.9f, z - 0.75f, 0.24f, 0.03f, 0.24f, "pipe_iron", B(60, 60, 64));          // the press
            Strut(kit, S(x - 0.15f, 0.95f, z - 0.75f), S(x - 0.15f, 1.02f, z - 0.45f), 0.03f, 0.03f, B(60, 60, 64));
            for (int k = 0; k < 4; k++) Disc(kit, S(x + 0.22f, 0.905f + k * 0.006f, z - 0.75f), up, fwd, 0.085f, "white", B(236, 214, 170), 12);
            // bowls of rice and beans on the shelf below, a stock pot
            Lathe(kit, S(x, 0.23f, z + 0.5f), new[] { 0.18f, 0.2f, 0.2f }, new[] { 0f, 0.02f, 0.4f }, "stainless", null, 12, true, "stainless");
        }
        // the back wall: a three-bowl sink, a wire shelf of dry goods, the walk-in's door
        {
            float z = IZ + 0.33f;
            TBox(kit, 3.3f, 0f, z, 1.6f, 0.88f, 0.6f, "stainless");
            for (int k = 0; k < 3; k++) TBox(kit, 2.75f + k * 0.5f, 0.86f, z, 0.42f, 0.025f, 0.46f, "pipe_iron", B(90, 92, 96));
            CylAlong(kit, S(3.3f, 0.9f, IZ + 0.1f), S(3.3f, 1.2f, IZ + 0.1f), 0.015f, "stainless", null, 8);
            CylAlong(kit, S(3.3f, 1.2f, IZ + 0.1f), S(3.3f, 1.15f, IZ + 0.35f), 0.015f, "stainless", null, 8);
            Pic(kit, S(1.35f, 1.05f, IZ + 0.012f), -rgt, up, 1.0f, 2.1f, "stainless");
            Strut(kit, S(1.72f, 0.95f, IZ + 0.05f), S(1.72f, 1.25f, IZ + 0.05f), 0.03f, 0.03f, Chrome);
            foreach (float y in new[] { 1.45f, 1.9f })
            {
                TBox(kit, 3.3f, y, IZ + 0.18f, 1.6f, 0.02f, 0.32f, "stainless", null, null, 0f, true);
                var random = new System.Random((int)(y * 10f));
                for (float x = 2.6f; x < 4.0f; x += 0.2f + 0.1f * (float)random.NextDouble())
                {
                    float hgt = 0.14f + 0.14f * (float)random.NextDouble();
                    if (random.Next(2) == 0) Cyl(kit, S(x, y + 0.02f, IZ + 0.18f), 0.06f, hgt, "white", "stainless", CPaper[random.Next(7)], 10);
                    else TBox(kit, x, y + 0.02f, IZ + 0.18f, 0.14f, hgt, 0.2f, "white", Color.Lerp(CPaper[random.Next(7)], White, 0.4f));
                }
            }
        }
        // against the dining room's wall: a rack of plates and bowls, a hand sink, sacks of rice and beans
        {
            float z = CKitZ - 0.3f;
            for (int k = 0; k < 3; k++) TBox(kit, 2.6f, 0.5f + k * 0.5f, z, 1.6f, 0.02f, 0.4f, "stainless", null, null, 0f, true);
            foreach (float x in new[] { 1.82f, 3.38f }) foreach (float dz in new[] { -0.18f, 0.18f }) Cyl(kit, S(x, 0f, z + dz), 0.015f, 1.6f, "stainless", null, null, 6);
            for (int k = 0; k < 4; k++) Cyl(kit, S(2.0f + k * 0.38f, 1.02f, z), 0.13f, 0.1f + 0.04f * (k % 2), "white", "white", k % 2 == 0 ? B(226, 110, 50) : B(240, 238, 232), 14);
            for (int k = 0; k < 3; k++) Lathe(kit, S(2.1f + k * 0.45f, 0.52f, z), new[] { 0.08f, 0.14f }, new[] { 0f, 0.09f }, "talavera", null, 12);
            foreach (float x in new[] { 0.85f, 1.25f }) TBox(kit, x, 0f, z - 0.05f, 0.36f, 0.22f + (x - 0.85f) * 0.3f, 0.55f, "woven", B(214, 196, 160));
        }
        Lamp(S(2.3f, CKitCeil - 0.2f, -10f), "F0F6FF", 5.0f, 1.3f);
        Lamp(S(2.3f, CKitCeil - 0.2f, -12.4f), "F0F6FF", 4.5f, 1.1f);
        foreach (float z in new[] { -10f, -12.4f }) { Box(kit, 2.3f, CKitCeil - 0.06f, z, 0.3f, 0.06f, 1.2f, B(230, 232, 236)); Glow(glow, 2.3f, CKitCeil - 0.07f, z, 0.24f, 0.02f, 1.1f, Cool, z); }
    }

    // things players can carry off: two fajita skillets on the pass, a basket of chips on the bar
    void CItems()
    {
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
            Vector3 at = S(CKitX - 0.02f, 1.1f, -11.3f - k * 0.6f);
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
            Vector3 at = S(-1.7f, 1.16f, -10.75f);
            b.Item("Chip Basket 1", mb.ToMesh(), bare, at.x, at.z, at.y, 0.6f, false);
        }
    }
}

public sealed class LaCarretaPuzzle : SummitRestaurant
{
    public override string Name => "LaCarreta";
    public override void Build(PuzzleBuilder builder) => BuildCarreta(builder);
}
