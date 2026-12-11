// The puzzles' own huts, drawn in detail (2026-12-11, the fifth part of the buildings' upgrade). Each puzzle keeps its
// old blocky building as the collider and as the inside walls (lists, displays, lamps and glass hang on those faces,
// so they stay flat where they were); what is added here stands outside the outer faces and over the roofs.
using System;
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public static partial class Buildings
{
    static readonly Color HutLog = new Color(0.36f, 0.25f, 0.17f), HutLogEnd = new Color(0.78f, 0.66f, 0.48f);

    // log courses over a wall's outer face. The face is the plane where 'across' (the axis pointing out of the wall)
    // equals 'face'; logs run along 'along' from a0 to a1, from y0 to y1, standing out 'proud' from the face. 'outX'
    // says whether the wall's outward axis is x (logs run along z) or z (logs run along x); 'sign' is +1 or -1 for which
    // way is out. Gaps (along0, along1, y0, y1) are left open (a keyhole, a door).
    public static void LogFace(MeshBuilder m, bool outX, float face, float sign, float a0, float a1, float y0, float y1, float course, int seed, params Vector4[] gaps)
    {
        var random = new System.Random(seed);
        float r = course * 0.52f, centre = face + sign * (r * 0.6f);      // (a log stands r x 0.8 out of the face, its back sunk into the wall)
        Vector3 Pt(float along, float y) => outX ? new Vector3(centre, y, along) : new Vector3(along, y, centre);
        Vector3 outward = outX ? new Vector3(sign, 0f, 0f) : new Vector3(0f, 0f, sign);
        for (float y = y0 + course / 2f; y < y1 - course * 0.2f; y += course)
        {
            var spans = new List<(float, float)> { (a0, a1) };
            foreach (Vector4 g in gaps)
            {
                if (y + r < g.z || y - r > g.w) continue;
                var next = new List<(float, float)>();
                foreach (var (s0, s1) in spans)
                {
                    if (g.y <= s0 || g.x >= s1) { next.Add((s0, s1)); continue; }
                    if (g.x > s0 + 0.05f) next.Add((s0, g.x));
                    if (g.y < s1 - 0.05f) next.Add((g.y, s1));
                }
                spans = next;
            }
            float k = 0.9f + 0.2f * (float)random.NextDouble();
            Color bark = new Color(HutLog.r * k, HutLog.g * k, HutLog.b * k);
            foreach (var (s0, s1) in spans)
                Shapes.Log(m, Pt(s0, y), Pt(s1, y), Vector3.up, r, r * 0.8f, bark, HutLogEnd, true, true, 2.6f, 10);
        }
    }

    // a frame round an opening in a wall's outer face (outX, face, sign as LogFace): posts and a lintel just outside the
    // opening's edges, gold-trimmed
    public static void OpeningFrame(MeshBuilder m, bool outX, float face, float sign, float a0, float a1, float y0, float y1, Color c)
    {
        float d = face + sign * 0.2f;      // (outside the logs, which stand 0.22 m proud)
        Vector3 P(float along, float y) => outX ? new Vector3(d, y, along) : new Vector3(along, y, d);
        Quaternion q = outX ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
        Shapes.Bevel(m, P(a0 - 0.08f, (y0 + y1) / 2f), new Vector3(0.16f, y1 - y0 + 0.32f, 0.16f), 0.02f, c, q);
        Shapes.Bevel(m, P(a1 + 0.08f, (y0 + y1) / 2f), new Vector3(0.16f, y1 - y0 + 0.32f, 0.16f), 0.02f, c, q);
        Shapes.Bevel(m, P((a0 + a1) / 2f, y1 + 0.08f), new Vector3(a1 - a0 + 0.48f, 0.16f, 0.18f), 0.02f, c, q);
        Shapes.Bevel(m, P((a0 + a1) / 2f, y0 - 0.06f), new Vector3(a1 - a0 + 0.4f, 0.1f, 0.22f), 0.015f, c, q);
        Shapes.Bevel(m, P((a0 + a1) / 2f, y1 + 0.17f) + (outX ? new Vector3(sign * 0.09f, 0f, 0f) : new Vector3(0f, 0f, sign * 0.09f)), new Vector3(a1 - a0 + 0.5f, 0.03f, 0.02f), 0f, GearGold, q);
    }

    // a closed pair of shutters on a wall's outer face (a window that is not there): centred at (along, y), w x h
    public static void Shutters(MeshBuilder m, bool outX, float face, float sign, float along, float y, float w, float h, Color c)
    {
        float d = face + sign * 0.245f;
        Vector3 P(float a, float yy) => outX ? new Vector3(d, yy, a) : new Vector3(a, yy, d);
        Quaternion q = outX ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
        foreach (int s in new[] { -1, 1 })
        {
            Shapes.Bevel(m, P(along + s * w / 4f, y), new Vector3(w / 2f - 0.02f, h, 0.04f), 0.008f, c, q);
            for (int k = 0; k < 3; k++)
                Shapes.Bevel(m, P(along + s * w / 4f, y - h / 2f + h * (0.2f + 0.3f * k)), new Vector3(w / 2f - 0.08f, 0.03f, 0.06f), 0f, S(c, 0.8f), q);
        }
        Shapes.Bevel(m, P(along, y - h / 2f - 0.05f), new Vector3(w + 0.16f, 0.06f, 0.14f), 0.01f, S(HutLog, 0.8f), q);      // a sill
        Shapes.Bevel(m, P(along, y + h / 2f + 0.06f), new Vector3(w + 0.2f, 0.08f, 0.1f), 0.01f, S(HutLog, 0.8f), q);       // a head
    }

    // a fieldstone chimney from the roof up: its foot's middle at 'foot' (on the roof), w x d, 'height' tall
    public static void Chimney(MeshBuilder m, Vector3 foot, float w, float d, float height, int seed)
    {
        var random = new System.Random(seed);
        Color stone = new Color(0.55f, 0.53f, 0.5f);
        Shapes.Bevel(m, foot + Vector3.up * (height / 2f), new Vector3(w, height, d), 0.02f, S(stone, 0.85f), Quaternion.identity);
        StoneBand(m, foot + new Vector3(-w / 2f, 0f, -d / 2f), foot + new Vector3(w / 2f, 0f, -d / 2f), Vector3.back, 0f, height, stone, seed);
        StoneBand(m, foot + new Vector3(w / 2f, 0f, d / 2f), foot + new Vector3(-w / 2f, 0f, d / 2f), Vector3.forward, 0f, height, stone, seed + 1);
        StoneBand(m, foot + new Vector3(w / 2f, 0f, -d / 2f), foot + new Vector3(w / 2f, 0f, d / 2f), Vector3.right, 0f, height, stone, seed + 2);
        StoneBand(m, foot + new Vector3(-w / 2f, 0f, d / 2f), foot + new Vector3(-w / 2f, 0f, -d / 2f), Vector3.left, 0f, height, stone, seed + 3);
        Shapes.Bevel(m, foot + Vector3.up * (height + 0.05f), new Vector3(w + 0.12f, 0.1f, d + 0.12f), 0.02f, S(stone, 0.7f), Quaternion.identity);
        Shapes.Bevel(m, foot + Vector3.up * (height + 0.06f), new Vector3(w - 0.16f, 0.1f, d - 0.16f), 0f, new Color(0.08f, 0.07f, 0.07f), Quaternion.identity);
    }

    // ---- Santa's List: the Long Hall (pad-top coordinates: outer x 5.0..8.0, z -14.0..17.0, walls to 2.8 m, the old
    // roof's slabs from 2.69 m at x 4.8 to 3.75 m at the ridge, its cap to 3.82). The north end wall is inside the post
    // office's annex, so only the west, east and south faces get logs ----
    public static void SantasHall(MeshBuilder m)
    {
        Color stone = new Color(0.55f, 0.55f, 0.57f);
        LogFace(m, true, 5.0f, -1f, -14.15f, 16.6f, 0.35f, 2.8f, 0.3f, 91);
        LogFace(m, true, 8.0f, 1f, -14.15f, 16.6f, 0.35f, 2.8f, 0.3f, 92);
        LogFace(m, false, -14.0f, -1f, 4.85f, 8.15f, 0.5f, 2.8f, 0.3f, 93);
        StoneBand(m, new Vector3(5.0f, 0f, 16.6f), new Vector3(5.0f, 0f, -14.0f), Vector3.left, 0f, 0.36f, stone, 94);
        StoneBand(m, new Vector3(8.0f, 0f, -14.0f), new Vector3(8.0f, 0f, 16.6f), Vector3.right, 0f, 0.36f, stone, 95);
        StoneBand(m, new Vector3(4.95f, 0f, -14.0f), new Vector3(8.05f, 0f, -14.0f), Vector3.back, 0f, 0.5f, stone, 96);
        Color green = new Color(0.12f, 0.36f, 0.2f);
        foreach (float z in new[] { -9f, -3f, 3f, 9f })
        {
            Shutters(m, true, 5.0f, -1f, z, 1.55f, 1.0f, 1.05f, green);
            Shutters(m, true, 8.0f, 1f, z, 1.55f, 1.0f, 1.05f, green);
        }
        // the roof: red tin over the old slabs, its eaves 0.04 m over them and its ridge over the old cap
        var fr = new Frame(new Vector3(6.5f, 0f, 1.5f), Vector3.forward);
        const float eave = 2.836f, ridge = 3.9f, halfW = 1.75f;
        GableRoof(m, fr, halfW, eave, ridge, 15.75f, new Color(0.55f, 0.11f, 0.09f), new Color(0.9f, 0.86f, 0.76f), HutLog, 97);
        // the gables boarded up to the new roof's underside, with battens; a wreath on the south one
        foreach (var (gz, sgn) in new[] { (-14.0f, -1f), (17.0f, 1f) })
        {
            float z = gz + sgn * 0.02f;
            Vector3 n = new Vector3(0f, 0f, sgn);
            float under(float x) => eave - 0.12f + (halfW - Mathf.Abs(x - 6.5f)) * (ridge - eave) / halfW;
            Vector3 a = new Vector3(4.78f, 2.78f, z), b = new Vector3(8.22f, 2.78f, z), top = new Vector3(6.5f, under(6.5f), z);
            Vector3 al = new Vector3(4.78f, under(4.78f), z), br = new Vector3(8.22f, under(8.22f), z);
            TriOut(m, a, b, top, n, S(HutLog, 1.05f));
            TriOut(m, a, top, al, n, S(HutLog, 1.05f));
            TriOut(m, b, br, top, n, S(HutLog, 1.05f));
            for (float x = 4.95f; x < 8.1f; x += 0.3f)
            {
                float h = under(x) - 0.02f;
                if (h > 2.82f) Shapes.Bevel(m, new Vector3(x, (2.78f + h) / 2f, z + sgn * 0.02f), new Vector3(0.06f, h - 2.78f, 0.03f), 0f, S(HutLog, 0.8f), Quaternion.identity);
            }
            Shapes.Bevel(m, new Vector3(6.5f, 2.83f, z + sgn * 0.04f), new Vector3(3.5f, 0.1f, 0.06f), 0.01f, S(HutLog, 0.7f), Quaternion.identity);
        }
        Wreath(m, new Vector3(6.5f, 3.25f, -14.1f), Vector3.back, Vector3.up, 0.32f, 0.09f, 98);
        Chimney(m, new Vector3(6.5f, 3.35f, -9.5f), 0.7f, 0.7f, 1.5f, 99);
    }

    // ---- Stocking Sort: the Parlour (pad-top coordinates: outer x -4.5..4.5, z -3.5..3.5, walls to 3.0 m, the roof
    // deck's slab 3.0..3.16 m, the doorway in the south wall x -0.62..0.62 to 2.04 m). The east face carries the outside
    // stair and its landing (x 4.6..5.8), so it keeps its plain wall ----
    public static void StockingParlour(MeshBuilder m, Color brick)
    {
        Color stone = new Color(0.55f, 0.55f, 0.57f), red = new Color(0.62f, 0.1f, 0.08f), green = new Color(0.12f, 0.36f, 0.2f);
        LogFace(m, false, -3.5f, -1f, -4.65f, 4.5f, 0.3f, 3.0f, 0.3f, 201, new Vector4(-0.62f, 0.62f, 0f, 2.04f));
        LogFace(m, false, 3.5f, 1f, -4.65f, 4.5f, 0.3f, 3.0f, 0.3f, 202);
        LogFace(m, true, -4.5f, -1f, -3.65f, 3.65f, 0.45f, 3.0f, 0.3f, 203);
        StoneBand(m, new Vector3(-4.5f, 0f, -3.5f), new Vector3(-0.62f, 0f, -3.5f), Vector3.back, 0f, 0.3f, stone, 204);
        StoneBand(m, new Vector3(0.62f, 0f, -3.5f), new Vector3(4.5f, 0f, -3.5f), Vector3.back, 0f, 0.3f, stone, 205);
        StoneBand(m, new Vector3(4.5f, 0f, 3.5f), new Vector3(-4.5f, 0f, 3.5f), Vector3.forward, 0f, 0.3f, stone, 206);
        StoneBand(m, new Vector3(-4.5f, 0f, 3.5f), new Vector3(-4.5f, 0f, -3.5f), Vector3.left, 0f, 0.45f, stone, 207);
        OpeningFrame(m, false, -3.5f, -1f, -0.62f, 0.62f, 0f, 2.04f, red);
        foreach (float x in new[] { -2.6f, 2.6f }) Shutters(m, false, -3.5f, -1f, x, 1.6f, 1.0f, 1.0f, green);
        Shutters(m, true, -4.5f, -1f, 0f, 1.6f, 1.0f, 1.0f, green);
        Shutters(m, false, 3.5f, 1f, -2.8f, 1.6f, 0.9f, 1.0f, green);
        // a fascia round the deck's slab, a garland along the front's, a wreath over the door
        Shapes.Bevel(m, new Vector3(-0.1f, 3.07f, -3.76f), new Vector3(9.3f, 0.22f, 0.06f), 0.01f, red, Quaternion.identity);
        Shapes.Bevel(m, new Vector3(-0.1f, 3.07f, 3.76f), new Vector3(9.3f, 0.22f, 0.06f), 0.01f, red, Quaternion.identity);
        Shapes.Bevel(m, new Vector3(-4.76f, 3.07f, 0f), new Vector3(0.06f, 0.22f, 7.58f), 0.01f, red, Quaternion.identity);
        // the roof deck's parapet (3.16..4.3 m, 0.2 m thick inside the outer faces): battens over its outer faces and a cap
        // along its top; and mortar courses on the chimney stack (x 1.0..2.6, z 2.3..3.5, from the slab to 5.6 m)
        Color board = S(HutLog, 0.85f);
        for (float x = -4.35f; x < 4.4f; x += 0.3f)
        {
            Shapes.Bevel(m, new Vector3(x, 3.73f, -3.515f), new Vector3(0.07f, 1.1f, 0.03f), 0f, board, Quaternion.identity);
            if (x < 0.9f || x > 2.7f) Shapes.Bevel(m, new Vector3(x, 3.73f, 3.515f), new Vector3(0.07f, 1.1f, 0.03f), 0f, board, Quaternion.identity);
        }
        for (float z = -3.35f; z < 3.4f; z += 0.3f)
        {
            Shapes.Bevel(m, new Vector3(-4.515f, 3.73f, z), new Vector3(0.03f, 1.1f, 0.07f), 0f, board, Quaternion.identity);
            if (z < 0.6f || z > 2.0f) Shapes.Bevel(m, new Vector3(4.515f, 3.75f, z), new Vector3(0.03f, 1.06f, 0.07f), 0f, board, Quaternion.identity);
        }
        Color cap = S(HutLog, 0.7f);
        Shapes.Bevel(m, new Vector3(0f, 4.32f, -3.4f), new Vector3(9.06f, 0.06f, 0.26f), 0.01f, cap, Quaternion.identity);
        Shapes.Bevel(m, new Vector3(-4.4f, 4.32f, 0f), new Vector3(0.26f, 0.06f, 7.06f), 0.01f, cap, Quaternion.identity);
        Shapes.Bevel(m, new Vector3(-1.75f, 4.32f, 3.4f), new Vector3(5.56f, 0.06f, 0.26f), 0.01f, cap, Quaternion.identity);
        Shapes.Bevel(m, new Vector3(3.55f, 4.32f, 3.4f), new Vector3(1.96f, 0.06f, 0.26f), 0.01f, cap, Quaternion.identity);
        Shapes.Bevel(m, new Vector3(4.4f, 4.32f, -1.3f), new Vector3(0.26f, 0.06f, 4.06f), 0.01f, cap, Quaternion.identity);
        Shapes.Bevel(m, new Vector3(4.4f, 4.32f, 2.6f), new Vector3(0.26f, 0.06f, 1.46f), 0.01f, cap, Quaternion.identity);
        Color mortar = S(brick, 0.62f);
        for (float y = 3.3f; y < 5.55f; y += 0.15f)
        {
            Shapes.Bevel(m, new Vector3(1.8f, y, 3.505f), new Vector3(1.6f, 0.018f, 0.012f), 0f, mortar, Quaternion.identity);
            Shapes.Bevel(m, new Vector3(1.8f, y, 2.295f), new Vector3(1.6f, 0.018f, 0.012f), 0f, mortar, Quaternion.identity);
            Shapes.Bevel(m, new Vector3(0.995f, y, 2.9f), new Vector3(0.012f, 0.018f, 1.2f), 0f, mortar, Quaternion.identity);
            Shapes.Bevel(m, new Vector3(2.605f, y, 2.9f), new Vector3(0.012f, 0.018f, 1.2f), 0f, mortar, Quaternion.identity);
        }
        Wreath(m, new Vector3(0f, 2.55f, -3.82f), Vector3.back, Vector3.up, 0.26f, 0.08f, 209);
    }
}
