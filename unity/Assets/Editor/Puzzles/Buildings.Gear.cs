// Island Gear's stands, drawn in detail (2026-12-11, the third part of the buildings' upgrade): the tool stands at the five
// gear stations, the firework posts and the gear posts along the trails. As everywhere in Buildings, the old blocky model
// stays as each one's collider (IslandGearPuzzle keeps building it); these are only drawn. Every place the SDK's parts
// stand (the tools on the counter at 0.97 m, the hooks on the back board, the launcher on its tray, the button on the
// post's red and white bands, the lamps' glass) is where it was, so these draw round them.
using System;
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public static partial class Buildings
{
    static readonly Color GearTimber = new Color(0.42f, 0.29f, 0.18f), GearRed = new Color(0.72f, 0.09f, 0.08f),
        GearWhite = new Color(0.94f, 0.92f, 0.86f), GearGreen = new Color(0.1f, 0.4f, 0.2f), GearGold = new Color(0.95f, 0.72f, 0.2f),
        GearIron = new Color(0.12f, 0.13f, 0.14f), GearStone = new Color(0.55f, 0.55f, 0.57f);

    // a triangle facing 'outward' (MeshBuilder's normal is the cross of its first two edges)
    static void TriOut(MeshBuilder m, Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Color col)
    {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) >= 0f) m.Tri(a, b, c, col); else m.Tri(a, c, b, col);
    }

    // a five-pointed star, 'thick' deep, facing 'normal' (and the other way), its top towards 'up'
    public static void Star(MeshBuilder m, Vector3 c, Vector3 normal, Vector3 up, float R, float thick, Color col)
    {
        normal.Normalize();
        Vector3 side = Vector3.Cross(up, normal).normalized; up = Vector3.Cross(normal, side);
        var rim = new Vector3[10];
        for (int k = 0; k < 10; k++)
        {
            float a = k * Mathf.PI / 5f, r = k % 2 == 0 ? R : R * 0.42f;
            rim[k] = c + (side * Mathf.Sin(a) + up * Mathf.Cos(a)) * r;
        }
        Vector3 f = normal * (thick / 2f);
        for (int k = 0; k < 10; k++)
        {
            Vector3 p0 = rim[k], p1 = rim[(k + 1) % 10];
            TriOut(m, c + f * 1.6f, p0 + f, p1 + f, normal, col);
            TriOut(m, c - f * 1.6f, p0 - f, p1 - f, -normal, col);
            Vector3 o = Vector3.Cross(p1 - p0, normal);
            if (Vector3.Dot(o, (p0 + p1) / 2f - c) < 0f) o = -o;
            TriOut(m, p0 + f, p1 + f, p1 - f, o, col);
            TriOut(m, p0 + f, p1 - f, p0 - f, o, col);
        }
    }

    // a pole painted in bands of two colours, from 'foot' up 'height', 'band' long
    static void BandedPole(MeshBuilder m, Vector3 foot, float height, float r, float band, Color a, Color b)
    {
        int k = 0;
        for (float y = 0f; y < height - 0.001f; y += band, k++)
            Shapes.Cyl(m, foot + Vector3.up * y, foot + Vector3.up * Mathf.Min(height, y + band), r, r, k % 2 == 0 ? a : b, 12, k == 0, false);
        Shapes.Disc(m, foot + Vector3.up * height, Vector3.up, r, k % 2 == 1 ? a : b, 12);
    }

    // a hanging lantern round a glow of size 'size' at 'c' (the glow itself is drawn elsewhere): an iron base, four
    // corner rods, a hipped cap with a ball, and a hanger up to 'hangTo' if there is one
    static void LanternFrame(MeshBuilder m, Frame fr, Vector3 c, Vector3 size, Vector3? hangTo = null)
    {
        Vector3 h = size * 0.5f;
        float hx = h.x + 0.025f, hz = h.z + 0.025f;
        Vector3 U = Vector3.up;
        Shapes.Bevel(m, c - U * (h.y + 0.02f), new Vector3(hx * 2f + 0.03f, 0.04f, hz * 2f + 0.03f), 0.008f, GearIron, fr.Q);
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
            {
                Vector3 o = fr.s * (sx * hx) + fr.f * (sz * hz);
                Shapes.Cyl(m, c + o - U * h.y, c + o + U * h.y, 0.012f, 0.012f, GearIron, 5, false, false);
            }
        Vector3 capFoot = c + U * (h.y + 0.01f), apex = capFoot + U * (h.x * 0.9f + 0.04f);
        Vector3[] corner = { fr.s * -(hx + 0.04f) + fr.f * -(hz + 0.04f), fr.s * (hx + 0.04f) + fr.f * -(hz + 0.04f), fr.s * (hx + 0.04f) + fr.f * (hz + 0.04f), fr.s * -(hx + 0.04f) + fr.f * (hz + 0.04f) };
        for (int k = 0; k < 4; k++)
        {
            Vector3 a = capFoot + corner[k], b = capFoot + corner[(k + 1) % 4];
            TriOut(m, a, b, apex, (a + b) / 2f - capFoot + U * 0.05f, GearIron);
            TriOut(m, a, b, capFoot, -U, GearIron);
        }
        Shapes.Ball(m, apex + U * 0.03f, 0.03f, GearGold, 6, 4);
        if (hangTo.HasValue && hangTo.Value.y > apex.y + 0.05f) Shapes.Cyl(m, apex + U * 0.05f, hangTo.Value, 0.008f, 0.008f, GearIron, 4, false, false);
    }

    // ---- the tool stand at each gear station: a market stall ----
    // Its frame: x across (the counter runs -1.9..1.9), z from the front (-1.2) to the back board (+1.05), y up from the
    // ground. The roof falls from 2.75 m at the back to 2.36 m at the front; the old model's posts were 2.3 and 2.7 m.
    public static void GearStand(MeshBuilder m, Frame fr, int seed)
    {
        var random = new System.Random(seed);
        float Rn(float lo, float hi) => lo + (hi - lo) * (float)random.NextDouble();
        Color dryWood = Kit.Dry(S(GearTimber, 1.15f)), dark = S(GearTimber, 0.7f);
        // stone footings and chamfered posts
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
            {
                float top = sz < 0 ? 2.3f : 2.72f;
                Box(m, fr, sx * 2.1f, 0.1f, sz * 1.1f, 0.34f, 0.24f, 0.34f, GearStone, 0.03f);
                Box(m, fr, sx * 2.1f, 0.22f + (top - 0.22f) / 2f, sz * 1.1f, 0.17f, top - 0.22f, 0.17f, GearTimber, 0.025f);
                // knee braces to the beams
                Vector3 kneeFoot = fr.P(sx * 2.1f, top - 0.6f, sz * 1.1f);
                Shapes.Beam(m, kneeFoot, fr.P(sx * 1.62f, top - 0.08f, sz * 1.1f), fr.f, 0.08f, 0.1f, dark);
            }
        // the beams: front and back along the stall, a rafter at each end and two between
        Box(m, fr, 0f, 2.25f, -1.1f, 4.5f, 0.16f, 0.15f, dark, 0.015f);
        Box(m, fr, 0f, 2.66f, 1.1f, 4.5f, 0.16f, 0.15f, dark, 0.015f);
        foreach (float x in new[] { -2.1f, -0.7f, 0.7f, 2.1f })
            Shapes.Beam(m, fr.P(x, 2.38f, -1.3f), fr.P(x, 2.79f, 1.3f), Vector3.up, 0.08f, 0.12f, dark);
        // the roof: a striped awning of red and white bands, rolled at its front edge, with a fringe of scallops down
        // each end (not along the front, where the lights hang)
        Vector3 f0 = fr.P(0f, 2.46f, -1.32f), b0 = fr.P(0f, 2.9f, 1.36f);
        Vector3 n = Vector3.Cross(b0 - f0, fr.s).normalized; if (n.y < 0f) n = -n;
        int band = 0;
        for (float x = -2.45f; x < 2.449f; x += 0.35f, band++)
        {
            float w = Mathf.Min(0.35f, 2.45f - x);
            Color c = band % 2 == 0 ? GearRed : GearWhite;
            Shapes.Beam(m, f0 + fr.s * (x + w / 2f), b0 + fr.s * (x + w / 2f), n, w, 0.05f, c);
            Shapes.Cyl(m, f0 + fr.s * x - n * 0.01f, f0 + fr.s * (x + w) - n * 0.01f, 0.06f, 0.06f, c, 10, false, false);
        }
        Shapes.Disc(m, f0 - fr.s * 2.45f - n * 0.01f, -fr.s, 0.06f, GearRed, 10);
        Shapes.Disc(m, f0 + fr.s * 2.45f - n * 0.01f, fr.s, 0.06f, band % 2 == 0 ? GearWhite : GearRed, 10);
        foreach (int sx in new[] { -1, 1 })
        {
            Vector3 e0 = f0 + fr.s * (sx * 2.46f), e1 = b0 + fr.s * (sx * 2.46f);
            int k = 0;
            for (float t = 0f; t < 0.999f; t += 0.125f, k++)
            {
                Vector3 a = Vector3.Lerp(e0, e1, t), b = Vector3.Lerp(e0, e1, t + 0.125f), tip = (a + b) / 2f - Vector3.up * 0.2f;
                Color c = k % 2 == 0 ? GearRed : GearWhite;
                TriOut(m, a, b, tip, fr.s * sx, c);
                TriOut(m, a, b, tip, -fr.s * sx, Kit.Dry(c));
            }
        }
        // icicles under the awning's front roll
        for (float x = -2.4f; x < 2.4f; x += Rn(0.15f, 0.4f))
        {
            float len = 0.04f + 0.22f * Mathf.Pow((float)random.NextDouble(), 2.2f);
            Shapes.Icicle(m, f0 + fr.s * x - Vector3.up * 0.05f, len, 0.01f + len * 0.06f, Ice);
        }
        // the counter: a planked top over a boarded front painted green with a gold rail, legs, a shelf under it
        for (int k = 0; k < 3; k++)
            Box(m, fr, 0f, 0.825f, -0.25f + 0.135f + k * 0.27f, 3.84f, 0.05f, 0.26f, Kit.Dry(S(GearTimber, 1.1f + 0.08f * k)), 0.01f);
        Box(m, fr, 0f, 0.4f, -0.23f, 3.7f, 0.74f, 0.04f, GearGreen);
        for (float x = -1.8f; x < 1.81f; x += 0.3f)
            Box(m, fr, x, 0.4f, -0.255f, 0.05f, 0.74f, 0.02f, S(GearGreen, 0.8f));
        Box(m, fr, 0f, 0.7f, -0.27f, 3.72f, 0.06f, 0.03f, GearGold);
        Box(m, fr, 0f, 0.1f, -0.27f, 3.72f, 0.06f, 0.03f, GearGold);
        foreach (int sx in new[] { -1, 1 })
        {
            Box(m, fr, sx * 1.86f, 0.4f, 0.15f, 0.1f, 0.8f, 0.8f, GearGreen);
            Box(m, fr, sx * 1.8f, 0.4f, 0.5f, 0.08f, 0.8f, 0.08f, dark);
        }
        Box(m, fr, 0f, 0.28f, 0.2f, 3.6f, 0.04f, 0.6f, dryWood);
        // on the shelf: a lantern, a coil of rope, a small crate
        Box(m, fr, -1.2f, 0.4f, 0.25f, 0.35f, 0.2f, 0.3f, Kit.Dry(S(GearTimber, 1.3f)), 0.01f);
        Shapes.Torus(m, fr.P(0.5f, 0.33f, 0.25f), Vector3.up, 0.13f, 0.035f, Kit.Dry(new Color(0.7f, 0.6f, 0.4f)), 12, 5);
        // the back board: a frame of dark timber round boards, a gold star over a wreath in the middle
        Box(m, fr, 0f, 1.5f, 1.07f, 4.2f, 1.2f, 0.06f, Kit.Dry(S(GearTimber, 1.05f)));
        for (float x = -1.9f; x < 1.91f; x += 0.3f)
            Box(m, fr, x, 1.5f, 1.035f, 0.03f, 1.18f, 0.01f, Kit.Dry(S(GearTimber, 0.85f)));
        foreach (int sy in new[] { -1, 1 }) Box(m, fr, 0f, 1.5f + sy * 0.6f, 1.03f, 4.24f, 0.08f, 0.06f, dark);
        foreach (int sx in new[] { -1, 1 }) Box(m, fr, sx * 2.1f, 1.5f, 1.03f, 0.08f, 1.24f, 0.06f, dark);
        Wreath(m, fr.P(0f, 1.48f, 1.0f), -fr.f, Vector3.up, 0.26f, 0.08f, seed + 3, true);
        // the sign over the front: green, framed in gold, a gold star in the middle and a holly sprig either side,
        // held on two iron brackets over the awning
        Vector3 sc = fr.P(0f, 2.95f, -1.2f);
        Box(m, fr, 0f, 2.95f, -1.2f, 2.2f, 0.4f, 0.06f, GearGreen);
        foreach (int sy in new[] { -1, 1 }) Box(m, fr, 0f, 2.95f + sy * 0.21f, -1.2f, 2.28f, 0.04f, 0.08f, GearGold, 0.005f);
        foreach (int sx in new[] { -1, 1 })
        {
            Box(m, fr, sx * 1.12f, 2.95f, -1.2f, 0.04f, 0.46f, 0.08f, GearGold, 0.005f);
            Shapes.Cyl(m, fr.P(sx * 0.8f, 2.44f, -1.2f), fr.P(sx * 0.8f, 2.75f, -1.2f), 0.02f, 0.02f, GearIron, 6);
            foreach (int sf in new[] { -1, 1 })
            {
                Vector3 hc = fr.P(sx * 0.62f, 2.95f, -1.2f + sf * 0.04f);
                foreach (int leaf in new[] { -1, 1 })
                    Shapes.Bevel(m, hc + fr.s * (leaf * 0.07f), new Vector3(0.12f, 0.05f, 0.01f), 0f, new Color(0.08f, 0.3f, 0.12f), fr.Q * Quaternion.Euler(0f, 0f, leaf * 25f));
                Shapes.Ball(m, hc + Vector3.up * 0.03f, 0.025f, new Color(0.8f, 0.06f, 0.05f), 6, 4);
            }
        }
        Star(m, sc, -fr.f, Vector3.up, 0.15f, 0.1f, GearGold);
        // the lamp's lantern, hung from the awning
        LanternFrame(m, fr, fr.P(0f, 2.2f, -0.35f), new Vector3(0.22f, 0.3f, 0.22f), fr.P(0f, 2.58f, -0.35f));
        // the mast at the back corner: banded red and white, a gold ball, a crossarm with the banner (green, gold edged,
        // swallow-tailed, a gold star on each side)
        Vector3 mast = fr.P(2.3f, 0f, 1.2f);
        Shapes.Cyl(m, mast, mast + Vector3.up * 0.25f, 0.16f, 0.13f, GearStone, 10);
        BandedPole(m, mast, 7.0f, 0.085f, 0.5f, GearRed, GearWhite);
        Shapes.Ball(m, mast + Vector3.up * 7.08f, 0.11f, GearGold, 10, 6);
        Shapes.Beam(m, fr.P(2.3f, 6.48f, 1.2f), fr.P(3.5f, 6.48f, 1.2f), Vector3.up, 0.05f, 0.05f, GearIron);
        Banner(m, fr, 2.95f, 6.44f, 1.2f, 1.08f, 0.8f, seed);
        // beside the counter, outside the posts: a barrel and a crate
        Vector3 barrel = fr.P(-2.62f, 0f, 0.7f);
        Shapes.Cyl(m, barrel, barrel + Vector3.up * 0.38f, 0.24f, 0.28f, S(GearTimber, 1.2f), 12, true, false);
        Shapes.Cyl(m, barrel + Vector3.up * 0.38f, barrel + Vector3.up * 0.76f, 0.28f, 0.24f, S(GearTimber, 1.2f), 12, false, true);
        foreach (float y in new[] { 0.1f, 0.66f }) Shapes.Cyl(m, barrel + Vector3.up * y, barrel + Vector3.up * (y + 0.05f), 0.265f, 0.265f, GearIron, 12, false, false);
        Box(m, fr, -2.6f, 0.22f, 0.0f, 0.44f, 0.44f, 0.44f, S(GearTimber, 1.25f), 0.02f);
    }

    // a banner hung from its top edge: its top middle at (x, y, z) in the frame, w wide, h deep, swallow-tailed
    static void Banner(MeshBuilder m, Frame fr, float x, float y, float z, float w, float h, int seed)
    {
        Vector3 top = fr.P(x, y, z), side = fr.s, down = -Vector3.up;
        float tail = 0.22f;
        Vector3 tl = top - side * (w / 2f), tr = top + side * (w / 2f);
        Vector3 bl = tl + down * h, br = tr + down * h, notch = top + down * (h - tail);
        foreach (int sf in new[] { -1, 1 })
        {
            Vector3 o = fr.f * (sf * 0.012f), nrm = fr.f * sf;
            TriOut(m, tl + o, tr + o, notch + o, nrm, GearGreen);
            TriOut(m, tl + o, notch + o, bl + o, nrm, GearGreen);
            TriOut(m, tr + o, br + o, notch + o, nrm, GearGreen);
            Star(m, top + down * (h * 0.38f) + o * 1.5f, nrm, Vector3.up, 0.15f, 0.01f, GearGold);
        }
        // gold edging, top and sides, and along the tails
        Shapes.Beam(m, tl, tr, fr.f, 0.04f, 0.035f, GearGold);
        Shapes.Beam(m, tl, bl, fr.f, 0.03f, 0.03f, GearGold);
        Shapes.Beam(m, tr, br, fr.f, 0.03f, 0.03f, GearGold);
        Shapes.Beam(m, bl, notch, fr.f, 0.03f, 0.03f, GearGold);
        Shapes.Beam(m, br, notch, fr.f, 0.03f, 0.03f, GearGold);
        foreach (Vector3 p in new[] { bl, br }) Shapes.Ball(m, p, 0.03f, GearGold, 6, 4);
    }

    // ---- a firework post: the launcher's post, its tray, the sign's mast and board with a burst painted on it ----
    // Its frame: the post at the middle, 0.24 m square, from 0.3 m under the ground; the button on the bands' face
    // (z -0.135, 1.0 m up); the tray at 1.2 m; the sign's board 0.84 x 0.56 m from 2.1 m, its face at z 0.275.
    public static void FireworkPostLook(MeshBuilder m, Frame fr, int seed, Color paint)
    {
        // a footing of fieldstones, the post chamfered, its bands as the old ones (the button sits on their face)
        BoxStones(m, fr, 0f, 0.1f, 0.3f, 0.36f, 0f, 0.24f, GearStone, seed);
        Box(m, fr, 0f, 0.11f, 0.1f, 0.6f, 0.22f, 0.72f, S(GearStone, 0.9f), 0.02f);
        Box(m, fr, 0f, 0.38f, 0f, 0.24f, 0.5f, 0.24f, GearTimber, 0.02f);
        for (int band = 0; band < 4; band++)
            Box(m, fr, 0f, 0.62f + band * 0.14f + 0.07f, 0f, 0.27f, 0.14f, 0.27f, band % 2 == 0 ? paint : GearWhite, 0.008f);
        Box(m, fr, 0f, 0.61f, 0f, 0.31f, 0.03f, 0.31f, GearGold, 0.005f);
        Box(m, fr, 0f, 1.19f, 0f, 0.31f, 0.03f, 0.31f, GearGold, 0.005f);
        // the tray: an iron dish with a rim, on four little brackets
        Box(m, fr, 0f, 1.225f, 0f, 0.56f, 0.04f, 0.56f, GearIron, 0.01f);
        foreach (int s in new[] { -1, 1 })
        {
            Box(m, fr, s * 0.27f, 1.27f, 0f, 0.025f, 0.07f, 0.56f, GearIron);
            Box(m, fr, 0f, 1.27f, s * 0.27f, 0.56f, 0.07f, 0.025f, GearIron);
            Shapes.Beam(m, fr.P(s * 0.12f, 1.0f, 0.12f), fr.P(s * 0.25f, 1.2f, 0.25f), Vector3.up, 0.03f, 0.03f, GearIron);
        }
        // the sign's mast: an iron pole, green, with a gold ball
        Vector3 mast = fr.P(0f, 0.2f, 0.36f);
        Shapes.Cyl(m, mast, mast + Vector3.up * 2.55f, 0.045f, 0.04f, GearGreen, 8);
        Shapes.Ball(m, mast + Vector3.up * 2.6f, 0.06f, GearGold, 8, 5);
        // the board: its region's colour, framed in gold, a burst in white on its face: a trail, a bright middle, eight rays
        // with a gold spark at each tip
        Box(m, fr, 0f, 2.38f, 0.3f, 0.84f, 0.56f, 0.05f, paint);
        foreach (int s in new[] { -1, 1 })
        {
            Box(m, fr, 0f, 2.38f + s * 0.29f, 0.3f, 0.92f, 0.04f, 0.07f, GearGold, 0.005f);
            Box(m, fr, s * 0.44f, 2.38f, 0.3f, 0.04f, 0.62f, 0.07f, GearGold, 0.005f);
        }
        Vector3 face = fr.P(0f, 0f, 0.27f), burst = fr.P(0f, 2.42f, 0.27f);
        Shapes.Beam(m, face + Vector3.up * 2.14f, burst - Vector3.up * 0.04f, -fr.f, 0.025f, 0.012f, GearWhite);
        Star(m, burst, -fr.f, Vector3.up, 0.06f, 0.016f, GearWhite);
        for (int ray = 0; ray < 8; ray++)
        {
            float a = ray * Mathf.PI / 4f + Mathf.PI / 8f;
            Vector3 dir = fr.s * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a);
            Shapes.Beam(m, burst + dir * 0.08f, burst + dir * 0.19f, -fr.f, 0.024f, 0.012f, GearWhite);
            Shapes.Ball(m, burst + dir * 0.215f - fr.f * 0.006f, 0.022f, GearGold, 6, 4);
        }
        // a little roof over the board
        Vector3 r0 = fr.P(0f, 2.74f, 0.3f);
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 eave = fr.P(s * 0.52f, 2.68f, 0.3f), ridge = fr.P(0f, 2.86f, 0.3f);
            Vector3 nrm = (Vector3.up + fr.s * (s * 0.18f / 0.52f)).normalized;
            Shapes.Beam(m, eave, ridge, nrm, 0.22f, 0.03f, paint);
        }
        Shapes.Beam(m, fr.P(-0.02f, 2.875f, 0.3f), fr.P(0.02f, 2.875f, 0.3f), Vector3.up, 0.24f, 0.03f, GearGold);
        // the lamp's lantern under the board, on a bracket from the mast
        LanternFrame(m, fr, fr.P(0f, 1.98f, 0.3f), new Vector3(0.18f, 0.2f, 0.18f));
        // beside the post, a box of rockets ready to go: sticks, banded bodies and pointed noses in the same colour
        foreach (int sx in new[] { -1, 1 }) Box(m, fr, 0.46f + sx * 0.165f, 0.17f, 0.08f, 0.03f, 0.34f, 0.3f, S(GearTimber, 1.15f), 0.006f);
        foreach (int sz in new[] { -1, 1 }) Box(m, fr, 0.46f, 0.17f, 0.08f + sz * 0.135f, 0.33f, 0.34f, 0.03f, S(GearTimber, 1.05f), 0.006f);
        Box(m, fr, 0.46f, 0.1f, 0.08f, 0.3f, 0.04f, 0.24f, S(GearTimber, 0.7f));
        Box(m, fr, 0.46f, 0.25f, 0.08f, 0.37f, 0.05f, 0.31f, paint, 0.004f);
        var rnd = new System.Random(seed);
        for (int k = 0; k < 6; k++)
        {
            float x = 0.46f + (k % 3 - 1) * 0.095f, z = 0.08f + (k / 3 - 0.5f) * 0.11f, tall = 0.5f + 0.16f * (float)rnd.NextDouble();
            Vector3 foot = fr.P(x, 0.12f, z), tip = fr.P(x + ((float)rnd.NextDouble() - 0.5f) * 0.14f, tall, z + ((float)rnd.NextDouble() - 0.5f) * 0.1f), up = (tip - foot).normalized;
            Color c = k % 2 == 0 ? paint : GearWhite, d = k % 2 == 0 ? GearWhite : paint;
            Shapes.Cyl(m, foot, tip, 0.006f, 0.006f, S(GearTimber, 1.5f), 5);
            Vector3 low = tip - up * 0.17f;
            Shapes.Cyl(m, low, tip, 0.027f, 0.027f, c, 10);
            Shapes.Cyl(m, low + up * 0.05f, low + up * 0.085f, 0.0285f, 0.0285f, d, 10, false, false);
            Shapes.Cyl(m, tip, tip + up * 0.075f, 0.033f, 0.002f, k % 2 == 0 ? GearGold : paint, 10);
        }
    }

    // ---- a gear post: a crate of tools under a 9 m mast with a banner and a lamp ----
    // Its frame: the crate 1.6 x 0.8 x 0.8 m on the ground, its lid up to 0.86 m (the tools lie on it); the mast at
    // (1.05, 0.3), its lamp's glass at 8.75 m, the banner 1.2 x 0.8 m from 7.4 m at x 1.7.
    public static void GearPostLook(MeshBuilder m, Frame fr, int seed)
    {
        var random = new System.Random(seed);
        float Rn(float lo, float hi) => lo + (hi - lo) * (float)random.NextDouble();
        Color dark = S(GearTimber, 0.68f);
        // the crate: planks on every side with dark joints, corner battens, a brace across the front and back, iron
        // corners, rope handles at the ends, a red band painted round it with a white star at the front and back
        for (int k = 0; k < 4; k++)
        {
            float y = 0.1f + k * 0.2f;
            Color plank = S(GearTimber, Rn(1.0f, 1.2f));
            Box(m, fr, 0f, y, 0f, 1.6f, 0.185f, 0.8f, plank);
        }
        Box(m, fr, 0f, 0.5f, 0f, 1.61f, 0.12f, 0.81f, GearRed);
        foreach (int sz in new[] { -1, 1 })
            Star(m, fr.P(0f, 0.5f, sz * 0.41f), fr.f * sz, Vector3.up, 0.08f, 0.01f, GearWhite);
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
            {
                Box(m, fr, sx * 0.77f, 0.4f, sz * 0.37f, 0.09f, 0.8f, 0.09f, dark, 0.01f);
                Box(m, fr, sx * 0.79f, 0.04f, sz * 0.39f, 0.07f, 0.08f, 0.07f, GearIron);
                Box(m, fr, sx * 0.79f, 0.76f, sz * 0.39f, 0.07f, 0.08f, 0.07f, GearIron);
            }
        foreach (int sz in new[] { -1, 1 })
            foreach (int half in new[] { -1, 1 })
                Shapes.Beam(m, fr.P(half * 0.7f, 0.1f, sz * 0.41f), fr.P(half * 0.1f, 0.42f, sz * 0.41f), fr.f, 0.07f, 0.03f, dark);
        foreach (int sx in new[] { -1, 1 })
            Shapes.Torus(m, fr.P(sx * 0.82f, 0.62f, 0f), fr.s, 0.09f, 0.018f, new Color(0.7f, 0.6f, 0.4f), 10, 4, Mathf.PI, 2f * Mathf.PI);
        // the lid: planks across, a rim, propped open a little at the back edge (a wedge)
        for (int k = 0; k < 4; k++)
            Box(m, fr, 0f, 0.83f, -0.34f + k * 0.227f, 1.7f, 0.06f, 0.22f, S(GearTimber, Rn(1.05f, 1.25f)), 0.008f);
        foreach (int sx in new[] { -1, 1 }) Box(m, fr, sx * 0.82f, 0.835f, 0f, 0.06f, 0.07f, 0.9f, dark);
        // the mast: a stone footing, banded red and white, a crossarm with the banner, the lamp's lantern at its head
        Vector3 mast = fr.P(1.05f, 0f, 0.3f);
        Shapes.Cyl(m, mast, mast + Vector3.up * 0.3f, 0.2f, 0.15f, GearStone, 10);
        BandedPole(m, mast, 8.6f, 0.075f, 1.0f, GearRed, GearWhite);
        Shapes.Beam(m, fr.P(1.05f, 8.22f, 0.3f), fr.P(2.35f, 8.22f, 0.3f), Vector3.up, 0.05f, 0.05f, GearIron);
        Shapes.Beam(m, fr.P(1.05f, 7.85f, 0.3f), fr.P(1.6f, 8.2f, 0.3f), fr.f, 0.03f, 0.03f, GearIron);
        Banner(m, fr, 1.7f, 8.18f, 0.3f, 1.16f, 0.8f, seed);
        LanternFrame(m, fr, fr.P(1.05f, 8.75f, 0.3f), new Vector3(0.24f, 0.26f, 0.24f));
    }
}
