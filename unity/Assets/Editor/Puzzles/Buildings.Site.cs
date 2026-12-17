// The pieces every island puzzle's site shares (IsleKit), drawn in detail (2026-12-11, the fourth part of the buildings'
// upgrade): the start corner's post, the how-to board's frame, the boards on posts (and the teleporter booths built on
// them), the blindfold's post. As everywhere in Buildings, the old blocky model stays as each one's collider. Parts are
// mounted on these boards' faces (lamps, displays, buttons, the painted pictures), so nothing is drawn over a face:
// every frame, rail and moulding stands outside a face's edges, and a face stays flat where it was.
using System;
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public static partial class Buildings
{
    static readonly Color SiteWood = new Color(0.36f, 0.25f, 0.17f), SiteDark = new Color(0.24f, 0.16f, 0.11f);

    // a timber post from y0 to y1 at (x, z) in the frame, chamfered, w x d, on a footing of two stones if it stands on
    // the ground
    static void SitePost(MeshBuilder m, Frame fr, float x, float z, float y0, float y1, float w, float d, Color c, bool footing)
    {
        Box(m, fr, x, (y0 + y1) / 2f, z, w, y1 - y0, d, c, Mathf.Min(w, d) * 0.12f);
        if (footing)
        {
            Box(m, fr, x, 0.06f, z, w + 0.12f, 0.12f, d + 0.12f, S(GearStone, 0.95f), 0.025f);
            Box(m, fr, x, 0.17f, z, w + 0.05f, 0.1f, d + 0.05f, S(GearStone, 1.05f), 0.02f);
        }
    }

    // a small gable roof along the frame's x: eaves at 'eaveY', 'halfD' out to the front and back of 'z0', ridge
    // 'rise' higher, from x0 to x1; red tin with seams, a gold ridge, icicles along both eaves; boarded underneath
    static void LittleRoof(MeshBuilder m, Frame fr, float x0, float x1, float z0, float eaveY, float halfD, float rise, Color tin, int seed)
    {
        var random = new System.Random(seed);
        foreach (int sz in new[] { -1, 1 })
        {
            Vector3 e0 = fr.P(x0, eaveY, z0 + sz * halfD), e1 = fr.P(x1, eaveY, z0 + sz * halfD), r0 = fr.P(x0, eaveY + rise, z0), r1 = fr.P(x1, eaveY + rise, z0);
            Vector3 n = (Vector3.up + fr.f * (sz * rise / halfD)).normalized;
            Vector3 down = -n * 0.05f;
            Creature.SQuad(m, e0, e1, r1, r0, n, n, n, n, tin, tin, tin, tin);
            Color under = Kit.Dry(SiteDark);
            Creature.SQuad(m, e0 + down, e1 + down, r1 + down, r0 + down, -n, -n, -n, -n, under, under, under, under);
            Creature.SQuad(m, e0, e1, e1 + down, e0 + down, fr.f * sz, fr.f * sz, fr.f * sz, fr.f * sz, S(tin, 0.8f), S(tin, 0.8f), S(tin, 0.8f), S(tin, 0.8f));
            for (float x = x0 + 0.2f; x < x1 - 0.1f; x += 0.3f)
                Shapes.Beam(m, fr.P(x, eaveY, z0 + sz * halfD) + n * 0.012f, fr.P(x, eaveY + rise, z0) + n * 0.012f, n, 0.025f, 0.025f, S(tin, 1.15f));
            for (float x = x0 + 0.05f; x < x1 - 0.05f; x += 0.12f + 0.22f * (float)random.NextDouble())
            {
                float len = 0.03f + 0.16f * Mathf.Pow((float)random.NextDouble(), 2.2f);
                Shapes.Icicle(m, fr.P(x, eaveY - 0.03f, z0 + sz * (halfD - 0.02f)), len, 0.008f + len * 0.06f, Ice);
            }
        }
        // the gable ends, boarded, and a gold ridge
        foreach (float x in new[] { x0, x1 })
        {
            Vector3 a = fr.P(x, eaveY, z0 - halfD), b = fr.P(x, eaveY, z0 + halfD), top = fr.P(x, eaveY + rise, z0);
            TriOut(m, a, b, top, fr.s * (x == x0 ? -1f : 1f), S(SiteDark, 1.1f));
            TriOut(m, a, b, top, fr.s * (x == x0 ? 1f : -1f), Kit.Dry(SiteDark));
        }
        Shapes.Beam(m, fr.P(x0 - 0.02f, eaveY + rise + 0.015f, z0), fr.P(x1 + 0.02f, eaveY + rise + 0.015f, z0), Vector3.up, 0.07f, 0.04f, GearGold);
    }

    // a garland along a line: a green rope with bulbs of the Christmas colours hanging under it
    static void Garland(MeshBuilder m, Vector3 a, Vector3 b, float r, int seed)
    {
        Shapes.Cyl(m, a, b, r, r, new Color(0.1f, 0.3f, 0.14f), 7, true, true);
        float len = (b - a).magnitude;
        int k = 0;
        for (float t = 0.15f; t < len - 0.1f; t += 0.3f, k++)
            Shapes.Ball(m, Vector3.Lerp(a, b, t / len) - Vector3.up * (r + 0.025f), 0.025f, Kit.BulbColors[(k + seed) % Kit.BulbColors.Length], 5, 3);
    }

    // ---- the start corner's post: the switch on its face (+z 0.1), the live lamp over it ----
    // In the corner's frame the post stands at x 1.6, 0.26 x 0.2 m, 1.5 m tall; with a how-to board its frame's right
    // post carries it on up, so it has no cap then
    public static void StartPostLook(MeshBuilder m, Frame fr, bool capped)
    {
        SitePost(m, fr, 1.6f, 0f, 0f, 1.5f, 0.26f, 0.2f, SiteWood, true);
        Box(m, fr, 1.6f, 0.5f, -0.01f, 0.28f, 0.06f, 0.22f, GearRed, 0.006f);      // a red band and a gold one, below the switch
        Box(m, fr, 1.6f, 0.56f, -0.01f, 0.28f, 0.03f, 0.22f, GearGold, 0.004f);
        if (capped) StartCapLook(m, fr);
    }
    public static void StartCapLook(MeshBuilder m, Frame fr)
    {
        Box(m, fr, 1.6f, 1.53f, 0f, 0.32f, 0.06f, 0.26f, SiteDark, 0.01f);
        Shapes.Ball(m, fr.P(1.6f, 1.6f, 0f), 0.06f, GearGold, 8, 5);
    }

    // ---- the how-to board's frame: two posts (the right one on the start post), the backing, a little roof ----
    // In the corner's frame: the left post at x -0.32 from the ground to 3.1 m, the right at 1.6 from 1.5 m; the backing
    // 1.88 x 1.28 m round the picture (1.8 x 1.2 m from 1.8 m up, its face at z 0.036)
    public static void HowToFrameLook(MeshBuilder m, Frame fr, float left, float right, float foot, float top, float width, int seed)
    {
        float mid = (left + right) / 2f;
        SitePost(m, fr, left, 0f, 0f, top + 0.1f, 0.14f, 0.14f, SiteWood, true);
        SitePost(m, fr, right, 0f, 1.5f, top + 0.1f, 0.14f, 0.14f, SiteWood, false);
        // the backing, vertical boards, and a moulded frame just outside the picture's edges
        Box(m, fr, mid, (foot + top) / 2f, 0f, width + 0.08f, top - foot + 0.08f, 0.06f, SiteDark);
        for (float x = -width / 2f; x <= width / 2f + 0.01f; x += 0.2f)
            Box(m, fr, mid + x, (foot + top) / 2f, -0.035f, 0.03f, top - foot + 0.06f, 0.012f, S(SiteDark, 0.8f));
        foreach (int s in new[] { -1, 1 })
        {
            Box(m, fr, mid, (s < 0 ? foot : top) + s * 0.03f, 0.035f, width + 0.14f, 0.06f, 0.07f, GearGold, 0.008f);
            Box(m, fr, mid + s * (width / 2f + 0.03f), (foot + top) / 2f, 0.035f, 0.06f, top - foot + 0.12f, 0.07f, GearGold, 0.008f);
        }
        // a header between the posts, a garland along it, the roof over it all
        Box(m, fr, mid, top + 0.1f, 0f, right - left, 0.1f, 0.12f, SiteDark, 0.01f);
        Garland(m, fr.P(left + 0.1f, top + 0.1f, 0.1f), fr.P(right - 0.1f, top + 0.1f, 0.1f), 0.03f, seed);
        LittleRoof(m, fr, mid - width / 2f - 0.25f, mid + width / 2f + 0.25f, 0.02f, top + 0.16f, 0.34f, 0.22f, new Color(0.62f, 0.1f, 0.08f), seed);
    }

    // ---- a board on two posts (and the teleporter booth's board): its face 'width' wide from 'bottom' to 'top', 0.12 m
    // thick, its front at z 0.06 where parts are hung (IsleKit.FaceZ 0.1); the posts 0.2 m square either side up to
    // top + 0.3; a little roof over it ----
    public static void BoardOnPostsLook(MeshBuilder m, Frame fr, float width, float bottom, float top, Color face, int seed)
    {
        float px = width / 2f + 0.12f;
        foreach (int s in new[] { -1, 1 })
        {
            SitePost(m, fr, s * px, 0f, 0f, top + 0.3f, 0.2f, 0.2f, SiteWood, true);
            Shapes.Ball(m, fr.P(s * px, top + 0.08f, 0.11f), 0.035f, GearGold, 6, 4);      // a brass nail head where the board hangs
        }
        // the board: flat in front as before; boards and battens behind; a rail over and under it between the posts
        Box(m, fr, 0f, (bottom + top) / 2f, 0f, width, top - bottom, 0.12f, face);
        for (float x = -width / 2f + 0.15f; x < width / 2f - 0.05f; x += 0.3f)
            Box(m, fr, x, (bottom + top) / 2f, -0.07f, 0.06f, top - bottom - 0.02f, 0.02f, S(face, 0.75f));
        Box(m, fr, 0f, top + 0.06f, 0f, width + 0.04f, 0.1f, 0.16f, SiteDark, 0.012f);
        Box(m, fr, 0f, top + 0.015f, 0.065f, width, 0.02f, 0.01f, GearGold);
        if (bottom > 0.25f) Box(m, fr, 0f, bottom - 0.05f, 0f, width + 0.04f, 0.1f, 0.16f, SiteDark, 0.012f);
        Box(m, fr, 0f, top + 0.22f, 0f, 2f * px + 0.2f, 0.12f, 0.14f, SiteDark, 0.012f);
        Garland(m, fr.P(-px + 0.1f, top + 0.18f, 0.1f), fr.P(px - 0.1f, top + 0.18f, 0.1f), 0.03f, seed);
        LittleRoof(m, fr, -width / 2f - 0.35f, width / 2f + 0.35f, 0.05f, top + 0.3f, 0.32f, 0.2f, new Color(0.62f, 0.1f, 0.08f), seed);
    }

    // ---- the blindfold's post: 0.18 m square, 1.9 m tall, its hook on the front at 1.55 m ----
    public static void BlindfoldPostLook(MeshBuilder m, Frame fr)
    {
        SitePost(m, fr, 0f, 0f, 0f, 1.9f, 0.18f, 0.18f, SiteWood, true);
        Box(m, fr, 0f, 1.93f, 0f, 0.24f, 0.06f, 0.24f, SiteDark, 0.01f);
        Shapes.Ball(m, fr.P(0f, 2.0f, 0f), 0.05f, GearGold, 8, 5);
        Box(m, fr, 0f, 0.9f, 0f, 0.2f, 0.05f, 0.2f, GearRed, 0.006f);
    }

    // ---- Advent Trail's post box: a red pillar cabinet on a plinth (0.7 x 0.95 x 0.55 m, its front +z), a brass letter
    // slot with a hood at 0.42 m, a door panel with a keyhole, a gold band and star; the parcel's shelf at 0.95 m between
    // boarded sides and back, a little tin roof at 1.75 m, a candy-striped mast behind with a gold star ----
    public static void PostBoxLook(MeshBuilder m, Frame fr, int seed)
    {
        Color red = new Color(0.72f, 0.08f, 0.07f), wood = SiteWood, dark = SiteDark, cream = new Color(0.9f, 0.86f, 0.76f);
        Box(m, fr, 0f, 0.06f, 0f, 0.8f, 0.12f, 0.65f, S(GearStone, 0.9f), 0.02f);
        Box(m, fr, 0f, 0.53f, 0f, 0.7f, 0.84f, 0.55f, red, 0.04f);
        Box(m, fr, 0f, 0.86f, 0f, 0.73f, 0.04f, 0.58f, GearGold, 0.008f);
        Box(m, fr, 0f, 0.92f, 0f, 0.74f, 0.06f, 0.59f, S(red, 0.85f), 0.015f);
        Box(m, fr, 0f, 0.45f, 0.278f, 0.34f, 0.04f, 0.01f, new Color(0.05f, 0.04f, 0.04f));      // the slot
        Box(m, fr, 0f, 0.495f, 0.29f, 0.4f, 0.025f, 0.035f, GearGold, 0.004f);                    // its hood
        Box(m, fr, 0f, 0.25f, 0.28f, 0.46f, 0.26f, 0.012f, S(red, 0.85f), 0.004f);               // the door's panel
        Shapes.Ball(m, fr.P(0.17f, 0.25f, 0.29f), 0.015f, GearGold, 6, 4);
        Star(m, fr.P(0f, 0.68f, 0.28f), fr.f, Vector3.up, 0.08f, 0.012f, GearGold);
        Box(m, fr, 0f, 0.975f, 0f, 0.8f, 0.05f, 0.65f, Kit.Dry(dark), 0.01f);                    // the parcel's shelf
        Box(m, fr, 0f, 1.375f, -0.3f, 0.8f, 0.75f, 0.05f, wood);
        for (float x = -0.3f; x < 0.31f; x += 0.2f) Box(m, fr, x, 1.375f, -0.33f, 0.04f, 0.73f, 0.015f, S(wood, 0.8f));
        foreach (int sx in new[] { -1, 1 }) Box(m, fr, sx * 0.38f, 1.375f, -0.05f, 0.04f, 0.75f, 0.5f, wood);
        LittleRoof(m, fr, -0.55f, 0.55f, -0.02f, 1.77f, 0.44f, 0.2f, new Color(0.62f, 0.1f, 0.08f), seed);
        Vector3 mast = fr.P(0f, 1.83f, -0.36f);
        BandedPole(m, mast, 2.45f, 0.05f, 0.3f, GearRed, cream);
        Star(m, fr.P(0f, 4.45f, -0.36f), fr.f, Vector3.up, 0.3f, 0.06f, GearGold);
        Wreath(m, fr.P(0f, 1.42f, -0.27f), fr.f, Vector3.up, 0.17f, 0.05f, seed + 1, true);
    }
}
