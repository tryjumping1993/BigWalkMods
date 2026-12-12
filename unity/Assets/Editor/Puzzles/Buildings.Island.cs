// The island's lift and railway buildings, drawn in detail (2026-12-11, the second part of the buildings' upgrade): the
// gondola's stations and pylons, the ski lift's stations and towers, the cables, and the railway's platform shelters.
// As everywhere in Buildings, the old blocky model stays as each one's collider; these are only drawn.
using System;
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public static partial class Buildings
{
    // A frame for a building: its origin, the way it runs (f), across it (s) and up; P(across, up, along)
    public struct Frame
    {
        public Vector3 o, f, s, u;
        public Frame(Vector3 origin, Vector3 forward)
        {
            o = origin; u = Vector3.up; f = new Vector3(forward.x, 0f, forward.z).normalized; s = Vector3.Cross(u, f).normalized;
        }
        public Vector3 P(float across, float up, float along) => o + s * across + u * up + f * along;
        public Quaternion Q => Quaternion.LookRotation(f, u);
    }

    // a box in a frame: its middle (across, up, along), its size (across, up, along)
    static void Box(MeshBuilder m, Frame fr, float x, float y, float z, float sx, float sy, float sz, Color c, float bevel = 0f)
        => Shapes.Bevel(m, fr.P(x, y, z), new Vector3(sx, sy, sz), bevel, c, fr.Q);

    // fieldstones in a band along a face: from 'a' to 'b' (on the face), standing out along 'outward', from y0 to y1
    static void StoneBand(MeshBuilder m, Vector3 a, Vector3 b, Vector3 outward, float y0, float y1, Color stone, int seed)
    {
        var random = new System.Random(seed);
        float Rn(float lo, float hi) => lo + (hi - lo) * (float)random.NextDouble();
        Vector3 along = b - a; float len = along.magnitude;
        if (len < 0.2f) return;
        along /= len;
        for (float y = y0; y < y1 - 0.08f; y += 0.24f)
        {
            float s = Rn(0f, 0.15f);
            while (s < len - 0.1f)
            {
                float w = Mathf.Min(Rn(0.3f, 0.6f), len - s), h = Mathf.Min(0.22f, y1 - y - 0.01f);
                float k = Rn(0.8f, 1.15f);
                Shapes.Stone(m, a + along * (s + w / 2f) + Vector3.up * (y + h / 2f), along, Vector3.up, outward, w - 0.02f, h - 0.02f, Rn(0.03f, 0.05f), new Color(stone.r * k, stone.g * k, stone.b * k * Rn(0.95f, 1.05f)));
                s += w + 0.01f;
            }
        }
    }

    // stones over the four faces of a box (its middle at the frame's (x, z), half sizes hx, hz, from y0 to y1)
    static void BoxStones(MeshBuilder m, Frame fr, float x, float z, float hx, float hz, float y0, float y1, Color stone, int seed)
    {
        StoneBand(m, fr.P(x - hx, 0f, z + hz), fr.P(x + hx, 0f, z + hz), fr.f, y0, y1, stone, seed);
        StoneBand(m, fr.P(x + hx, 0f, z - hz), fr.P(x - hx, 0f, z - hz), -fr.f, y0, y1, stone, seed + 1);
        StoneBand(m, fr.P(x + hx, 0f, z + hz), fr.P(x + hx, 0f, z - hz), fr.s, y0, y1, stone, seed + 2);
        StoneBand(m, fr.P(x - hx, 0f, z - hz), fr.P(x - hx, 0f, z + hz), -fr.s, y0, y1, stone, seed + 3);
    }

    // a cable from a to b: a thin round line
    public static void Cable(MeshBuilder m, Vector3 a, Vector3 b, float r, Color c) => Shapes.Cyl(m, a, b, r, r, c, 6, false, false);

    // a gable roof over a frame: eaves 'eaveY' high 'halfW' out either side, the ridge 'ridgeY' high over the middle, from
    // along -halfL to +halfL; tin in 'tin' with standing seams, boarded underneath, trimmed, a ridge cap, icicles
    static void GableRoof(MeshBuilder m, Frame fr, float halfW, float eaveY, float ridgeY, float halfL, Color tin, Color trim, Color under, int seed, bool icicles = true)
    {
        var random = new System.Random(seed);
        float Rn(float lo, float hi) => lo + (hi - lo) * (float)random.NextDouble();
        float slopeLen = Mathf.Sqrt(halfW * halfW + (ridgeY - eaveY) * (ridgeY - eaveY));
        foreach (int sg in new[] { -1, 1 })
        {
            Vector3 n = (fr.u + fr.s * (sg * (ridgeY - eaveY) / halfW)).normalized;
            Vector3 E(float z) => fr.P(sg * halfW, eaveY, z);
            Vector3 A(float z) => fr.P(0f, ridgeY, z);
            Creature.SQuad(m, E(-halfL), E(halfL), A(halfL), A(-halfL), n, n, n, n, tin, tin, tin, tin);
            Vector3 th = -fr.u * 0.12f;
            Color uc = Kit.Dry(under);
            Creature.SQuad(m, E(-halfL) + th, E(halfL) + th, A(halfL) + th, A(-halfL) + th, -n, -n, -n, -n, uc, uc, uc, uc);
            for (float z = -halfL + 0.25f; z < halfL - 0.1f; z += 0.45f)
                Shapes.Beam(m, E(z) + n * 0.015f, A(z) + n * 0.015f, n, 0.04f, 0.03f, S(tin, 1.15f));
            Shapes.Beam(m, E(-halfL) + fr.s * (sg * 0.02f) - fr.u * 0.06f, E(halfL) + fr.s * (sg * 0.02f) - fr.u * 0.06f, fr.u, 0.05f, 0.2f, trim, 0.006f);
            foreach (int e in new[] { -1, 1 })
                Shapes.Beam(m, E(e * (halfL + 0.02f)) - n * 0.05f, A(e * (halfL + 0.02f)) - n * 0.05f, n, 0.05f, 0.2f, trim, 0.006f);
            if (!icicles) continue;
            for (float z = -halfL + Rn(0.05f, 0.2f); z < halfL - 0.05f; z += Rn(0.14f, 0.42f))
            {
                float len = 0.05f + 0.45f * Mathf.Pow(Rn(0f, 1f), 2.3f);
                Shapes.Icicle(m, E(z) + fr.s * (sg * 0.03f) - fr.u * 0.15f, len, 0.013f + len * 0.06f, Ice);
            }
        }
        Shapes.Cyl(m, fr.P(0f, ridgeY + 0.02f, -halfL - 0.05f), fr.P(0f, ridgeY + 0.02f, halfL + 0.05f), 0.09f, 0.09f, trim, 8);
    }

    // ---- the gondola ----

    // A station: a stone plinth, a plank deck, four round timber posts with knee braces, a tin gable roof with a ridge cap
    // and icicles, boarded gables with wreaths, the bullwheel on its shaft at the far end, a sign board with a cabin on
    // it at the boarding end, railings along the sides. 'fr' is at the deck's foot (the old deck's underside), f up the
    // line; w and d its width and length, roofY the posts' top over the deck's foot.
    public static void GondolaStation(MeshBuilder m, Frame fr, float w, float d, float roofY, bool bottom, float cableOver, float cableSide, Color red, Color green, Color gold, Color timber, Color steel, Color cream, int seed)
    {
        Color stone = new Color(0.5f, 0.5f, 0.52f), dryTimber = Kit.Dry(timber);
        float boardEnd = bottom ? 1f : -1f;      // the sign's end (as the old station had it), the bullwheel at the other
        float far = -boardEnd;
        Box(m, fr, 0f, -0.6f, 0f, w + 1f, 1.2f, d + 1f, S(cream, 0.7f), 0.03f);
        BoxStones(m, fr, 0f, 0f, (w + 1f) / 2f, (d + 1f) / 2f, -0.9f, 0f, stone, seed);
        Box(m, fr, 0f, 0.125f, 0f, w, 0.25f, d, dryTimber, 0.02f);
        for (float z = -d / 2f + 0.3f; z < d / 2f; z += 0.3f) Box(m, fr, 0f, 0.252f, z, w - 0.1f, 0.004f, 0.02f, Kit.Dry(S(timber, 0.55f)));
        // posts with knee braces to the plates
        foreach (int cx in new[] { -1, 1 })
            foreach (int cz in new[] { -1, 1 })
            {
                Vector3 foot = fr.P(cx * (w * 0.5f - 0.3f), 0.25f, cz * (d * 0.5f - 0.4f));
                Shapes.Cyl(m, foot, foot + fr.u * (roofY - 0.25f), 0.23f, 0.2f, timber, 10);
                Shapes.Cyl(m, foot, foot + fr.u * 0.25f, 0.3f, 0.3f, S(timber, 0.8f), 10);
                Shapes.Beam(m, foot + fr.u * (roofY - 1.6f), foot + fr.u * (roofY - 0.3f) - fr.f * (cz * 1.3f), fr.s, 0.14f, 0.14f, S(timber, 0.85f));
            }
        foreach (int cx in new[] { -1, 1 }) Box(m, fr, cx * (w * 0.5f - 0.3f), roofY - 0.15f, 0f, 0.32f, 0.3f, d + 0.6f, S(timber, 0.9f), 0.02f);
        foreach (int cz in new[] { -1, 1 }) Box(m, fr, 0f, roofY - 0.15f, cz * (d * 0.5f - 0.4f), w, 0.3f, 0.3f, S(timber, 0.9f), 0.02f);
        // the roof, its gables boarded, a wreath on each
        GableRoof(m, fr, w * 0.5f + 0.7f, roofY + 0.25f, roofY + 1.45f, d * 0.5f + 0.8f, red, gold, timber, seed + 5);
        foreach (int cz in new[] { -1, 1 })
        {
            Vector3 gl = fr.P(-(w * 0.5f), roofY + 0.05f, cz * (d * 0.5f - 0.3f)), gr = fr.P(w * 0.5f, roofY + 0.05f, cz * (d * 0.5f - 0.3f)), gt = fr.P(0f, roofY + 1.3f, cz * (d * 0.5f - 0.3f));
            Vector3 n = fr.f * cz;
            Color gc = S(cream, 0.95f);
            Creature.SQuad(m, gl, gr, gt, gt, n, n, n, n, gc, gc, gc, gc);
            Creature.SQuad(m, gl, gt, gr, gr, -n, -n, -n, -n, Kit.Dry(gc), Kit.Dry(gc), Kit.Dry(gc), Kit.Dry(gc));
            for (float x = -w * 0.5f + 0.4f; x < w * 0.5f - 0.2f; x += 0.4f)
            {
                float top = roofY + 0.05f + 1.25f * (1f - Mathf.Abs(x) / (w * 0.5f)) - 0.05f;
                if (top - roofY < 0.2f) continue;
                Shapes.Bevel(m, fr.P(x, (roofY + 0.05f + top) / 2f, cz * (d * 0.5f - 0.28f)), new Vector3(0.05f, top - roofY - 0.05f, 0.03f), 0f, S(cream, 0.8f), fr.Q);
            }
            Wreath(m, fr.P(0f, roofY + 0.62f, cz * (d * 0.5f - 0.15f)), n, fr.u, 0.42f, 0.12f, seed + 10 + cz);
        }
        // the bullwheel at the far end: a spoked wheel on a shaft hung from the tie beam, a gearbox over it
        Vector3 hub = fr.P(0f, cableOver - 0.1f + 0.15f, far * (d * 0.5f));
        Shapes.Wheel(m, hub, fr.u, cableSide + 0.3f, 0.3f, Kit.Dry(S(steel, 0.6f)), Kit.Dry(S(steel, 1.3f)), 10, 32);
        Shapes.Cyl(m, hub, fr.P(0f, roofY - 0.3f, far * (d * 0.5f)), 0.12f, 0.12f, Kit.Dry(steel), 8);
        Box(m, fr, 0f, roofY - 0.75f, far * (d * 0.5f - 0.05f), 0.9f, 0.6f, 0.9f, Kit.Dry(S(red, 0.8f)), 0.04f);
        // the sign board at the boarding end: a green board in a gold frame, a gold cabin on its cable
        {
            float z = boardEnd * (d * 0.5f - 0.4f), y = roofY - 0.9f;
            Vector3 n = fr.f * boardEnd;
            Box(m, fr, 0f, y + 0.4f, z, w * 0.7f, 0.8f, 0.12f, green, 0.02f);
            foreach (int sx in new[] { -1, 1 })
            {
                Box(m, fr, sx * w * 0.35f, y + 0.4f, z + boardEnd * 0.02f, 0.08f, 0.86f, 0.14f, gold, 0.01f);
                Box(m, fr, 0f, y + (sx < 0 ? -0.0f : 0.8f), z + boardEnd * 0.02f, w * 0.7f + 0.08f, 0.08f, 0.14f, gold, 0.01f);
            }
            Vector3 c = fr.P(0f, y + 0.36f, z + boardEnd * 0.08f);
            Shapes.Beam(m, c + fr.s * -1.1f + fr.u * 0.26f, c + fr.s * 1.1f + fr.u * 0.32f, n, 0.03f, 0.02f, gold);
            Shapes.Beam(m, c + fr.u * 0.29f, c + fr.u * 0.12f, n, 0.03f, 0.02f, gold);
            Shapes.Bevel(m, c - fr.u * 0.02f, new Vector3(0.42f, 0.28f, 0.02f), 0.03f, gold, fr.Q);
        }
        // railings along both sides, wreaths on the boarding end's posts
        foreach (int cx in new[] { -1, 1 })
        {
            float x = cx * (w * 0.5f - 0.08f);
            Vector3 a = fr.P(x, 1.1f, -d * 0.5f + 0.7f), b = fr.P(x, 1.1f, d * 0.5f - 0.7f);
            Shapes.Cyl(m, a, b, 0.035f, 0.035f, S(timber, 0.9f), 6);
            Shapes.Cyl(m, a - fr.u * 0.5f, b - fr.u * 0.5f, 0.025f, 0.025f, S(timber, 0.9f), 6);
            for (float z = -d * 0.5f + 0.7f; z <= d * 0.5f - 0.69f; z += 1.6f) Shapes.Cyl(m, fr.P(x, 0.25f, z), fr.P(x, 1.12f, z), 0.04f, 0.04f, S(timber, 0.85f), 6);
            Wreath(m, fr.P(cx * (w * 0.5f - 0.3f), 2.1f, boardEnd * (d * 0.5f - 0.15f)), fr.f * boardEnd, fr.u, 0.3f, 0.09f, seed + 20 + cx);
        }
    }

    // A pylon: a footing, a tubular mast tapering in two lengths with a collar between, a red crossarm with a gold band,
    // the sheave trains under each end of it (a beam and four wheels each), a ladder, a gold ball on top, a wreath
    public static void GondolaPylon(MeshBuilder m, Vector3 foot, float split, float mastTop, Vector3 dir, float cableSide, Color red, Color gold, Color steel, Color cream, int seed)
    {
        var fr = new Frame(foot, dir);
        Color stone = new Color(0.5f, 0.5f, 0.52f);
        Box(m, fr, 0f, 0.4f, 0f, 2.6f, 0.8f, 2.6f, S(cream, 0.8f), 0.04f);
        BoxStones(m, fr, 0f, 0f, 1.3f, 1.3f, 0.1f, 0.8f, stone, seed);
        Shapes.Cyl(m, fr.P(0f, 0.8f, 0f), fr.P(0f, split, 0f), 1.0f, 0.78f, S(steel, 0.75f), 16, false, false);
        Shapes.Cyl(m, fr.P(0f, split - 0.3f, 0f), fr.P(0f, split + 0.15f, 0f), 1.22f, 1.22f, S(steel, 0.6f), 16);
        Shapes.Cyl(m, fr.P(0f, split + 0.15f, 0f), fr.P(0f, mastTop, 0f), 0.72f, 0.58f, S(steel, 0.75f), 16, false, true);
        Box(m, fr, 0f, mastTop + 0.25f, 0f, 0.6f, 0.5f, 0.6f, steel, 0.04f);
        Box(m, fr, 0f, mastTop + 0.75f, 0f, 2f * cableSide + 4.4f, 1.1f, 1.3f, red, 0.06f);
        Box(m, fr, 0f, mastTop + 0.75f, 0f, 2f * cableSide + 4.42f, 0.14f, 1.32f, gold);
        foreach (int sg in new[] { -1, 1 })
        {
            Box(m, fr, sg * cableSide, mastTop - 0.0f, 0f, 0.36f, 0.3f, 3.4f, S(steel, 0.9f), 0.03f);
            for (int k = 0; k < 4; k++)
                Shapes.Wheel(m, fr.P(sg * cableSide, mastTop - 0.32f, -1.2f + k * 0.8f), fr.s, 0.22f, 0.12f, S(steel, 0.5f), S(steel, 1.3f), 0, 12);
        }
        Ladder(m, fr.P(0f, 0.8f, -1.15f), mastTop - 0.8f, fr.s, S(steel, 1.2f));
        Shapes.Ball(m, fr.P(0f, mastTop + 1.55f, 0f), 0.24f, gold, 10, 6);
        Wreath(m, fr.P(0f, split + 1.2f, -1.0f), -fr.f, fr.u, 0.55f, 0.16f, seed + 3);
    }

    // ---- the ski lift ----

    // A tower: a footing, a round steel post, a yellow crossarm, the sheave trains (a beam and three wheels each), a ladder
    public static void LiftTower(MeshBuilder m, Vector3 foot, float top, Vector3 dir, float cableSide, Color yellow, Color steel, Color cream, int seed)
    {
        var fr = new Frame(foot, dir);
        Box(m, fr, 0f, 0.3f, 0f, 1.6f, 0.6f, 1.6f, S(cream, 0.8f), 0.03f);
        BoxStones(m, fr, 0f, 0f, 0.8f, 0.8f, 0.05f, 0.6f, new Color(0.5f, 0.5f, 0.52f), seed);
        Shapes.Cyl(m, fr.P(0f, 0.6f, 0f), fr.P(0f, top, 0f), 0.4f, 0.34f, steel, 14, false, true);
        Box(m, fr, 0f, top + 0.22f, 0f, 2f * cableSide + 1.6f, 0.45f, 0.5f, yellow, 0.04f);
        foreach (int sg in new[] { -1, 1 })
        {
            Box(m, fr, sg * cableSide, top - 0.2f, 0f, 0.35f, 0.3f, 2.4f, S(yellow, 0.85f), 0.03f);
            for (int k = 0; k < 3; k++)
                Shapes.Wheel(m, fr.P(sg * cableSide, top - 0.45f, -0.8f + k * 0.8f), fr.s, 0.17f, 0.1f, S(steel, 0.5f), S(steel, 1.3f), 0, 10);
        }
        Ladder(m, fr.P(0f, 0.6f, -0.55f), top - 0.6f, fr.s, S(steel, 1.2f));
    }

    // A station: a stone plinth, a plank deck, a snow ramp up to it, four steel posts, a flat roof with a gold band and
    // icicles, the bullwheel, a sign board with a chair on it, railings
    public static void LiftStation(MeshBuilder m, Frame fr, float w, float d, float roofY, bool bottom, float cableOver, float cableSide, Color red, Color green, Color gold, Color timber, Color steel, Color cream, int seed, float baseDepth = 1.6f, float stepDepth = 0.9f)
    {
        var random = new System.Random(seed);
        float Rn(float lo, float hi) => lo + (hi - lo) * (float)random.NextDouble();
        float boardEnd = bottom ? -1f : 1f;      // the ramp's, the sign's and the bullwheel's end (as the old station had them)
        // (the base reaches down to the lowest ground under it: 'baseDepth' under the deck, 1.6 m on level ground)
        Box(m, fr, 0f, -baseDepth / 2f, 0f, w + 0.6f, baseDepth, d + 0.6f, S(cream, 0.7f), 0.03f);
        BoxStones(m, fr, 0f, 0f, (w + 0.6f) / 2f, (d + 0.6f) / 2f, -(baseDepth - 0.6f), 0f, new Color(0.5f, 0.5f, 0.52f), seed);
        Box(m, fr, 0f, 0.1f, 0f, w, 0.2f, d, Kit.Dry(timber), 0.02f);
        for (float z = -d / 2f + 0.3f; z < d / 2f; z += 0.3f) Box(m, fr, 0f, 0.202f, z, w - 0.1f, 0.004f, 0.02f, Kit.Dry(S(timber, 0.55f)));
        Box(m, fr, 0f, -stepDepth / 2f, boardEnd * (d * 0.5f + 1.6f), w - 1f, stepDepth, 3.2f, new Color(0.93f, 0.95f, 0.98f), 0.12f);      // a step of snow up to the deck, down to the ground under it
        foreach (int cx in new[] { -1, 1 })
            foreach (int cz in new[] { -1, 1 })
            {
                Vector3 foot = fr.P(cx * (w * 0.5f - 0.25f), 0.2f, cz * (d * 0.5f - 0.3f));
                Shapes.Cyl(m, foot, foot + fr.u * (roofY - 0.2f), 0.16f, 0.16f, steel, 10);
                Shapes.Cyl(m, foot, foot + fr.u * 0.06f, 0.26f, 0.26f, S(steel, 0.7f), 10);
            }
        Box(m, fr, 0f, roofY + 0.15f, 0f, w + 0.8f, 0.3f, d + 0.8f, red, 0.05f);
        Box(m, fr, 0f, roofY + 0.36f, 0f, w + 0.2f, 0.12f, d + 0.2f, green, 0.03f);
        Box(m, fr, 0f, roofY + 0.05f, 0f, w + 0.84f, 0.1f, d + 0.84f, gold);
        foreach (int sg in new[] { -1, 1 })
            for (float z = -d * 0.5f - 0.35f; z < d * 0.5f + 0.35f; z += Rn(0.15f, 0.45f))
            {
                float len = 0.05f + 0.4f * Mathf.Pow(Rn(0f, 1f), 2.3f);
                Shapes.Icicle(m, fr.P(sg * (w * 0.5f + 0.42f), roofY, z), len, 0.013f + len * 0.06f, Ice);
            }
        Vector3 hub = fr.P(0f, cableOver - 0.1f + 0.12f, boardEnd * (d * 0.5f - 1f));
        Shapes.Wheel(m, hub, fr.u, cableSide + 0.25f, 0.25f, Kit.Dry(S(steel, 0.6f)), Kit.Dry(S(steel, 1.3f)), 10, 28);
        Shapes.Cyl(m, hub, fr.P(0f, roofY, boardEnd * (d * 0.5f - 1f)), 0.1f, 0.1f, Kit.Dry(steel), 8);
        {
            float z = boardEnd * (d * 0.5f), y = roofY - 0.8f;
            Vector3 n = fr.f * boardEnd;
            Box(m, fr, 0f, y + 0.35f, z, w * 0.8f, 0.7f, 0.1f, green, 0.02f);
            foreach (int sx in new[] { -1, 1 })
            {
                Box(m, fr, sx * w * 0.4f, y + 0.35f, z + boardEnd * 0.02f, 0.07f, 0.76f, 0.12f, gold, 0.01f);
                Box(m, fr, 0f, y + (sx < 0 ? 0f : 0.7f), z + boardEnd * 0.02f, w * 0.8f + 0.07f, 0.07f, 0.12f, gold, 0.01f);
            }
            Vector3 c = fr.P(0f, y + 0.3f, z + boardEnd * 0.07f);
            Shapes.Beam(m, c + fr.u * 0.3f - fr.s * 0.9f, c + fr.u * 0.36f + fr.s * 0.9f, n, 0.03f, 0.02f, gold);
            Shapes.Beam(m, c + fr.u * 0.33f, c + fr.u * 0.02f, n, 0.025f, 0.02f, gold);
            Shapes.Bevel(m, c - fr.u * 0.02f, new Vector3(0.36f, 0.05f, 0.02f), 0f, gold, fr.Q);
            Shapes.Bevel(m, c + fr.u * 0.08f - fr.s * 0.17f, new Vector3(0.04f, 0.2f, 0.02f), 0f, gold, fr.Q);
        }
        foreach (int cx in new[] { -1, 1 })
        {
            float x = cx * (w * 0.5f - 0.06f);
            Shapes.Cyl(m, fr.P(x, 1.05f, -d * 0.5f + 0.5f), fr.P(x, 1.05f, d * 0.5f - 0.5f), 0.03f, 0.03f, steel, 6);
            Shapes.Cyl(m, fr.P(x, 0.6f, -d * 0.5f + 0.5f), fr.P(x, 0.6f, d * 0.5f - 0.5f), 0.022f, 0.022f, steel, 6);
            for (float z = -d * 0.5f + 0.5f; z <= d * 0.5f - 0.49f; z += 1.6f) Shapes.Cyl(m, fr.P(x, 0.2f, z), fr.P(x, 1.07f, z), 0.03f, 0.03f, steel, 6);
        }
    }

    // ---- the railway ----

    // A platform's shelter: cast-iron columns with brackets, a boarded back wall with battens, a lean-to tin roof with a
    // scalloped valance along its front, a slatted bench, the name board framed in gold, an iron lantern round the lamp,
    // a wreath. 'sh' is the shelter's middle on the platform; R points from the track to the back wall (side included).
    public static void RailShelter(MeshBuilder m, Vector3 sh, Vector3 along, Vector3 R, Color red, Color green, Color gold, Color timber, Color cream, int seed)
    {
        Vector3 U = Vector3.up;
        Quaternion q = Quaternion.LookRotation(along, U);
        Color iron = new Color(0.12f, 0.24f, 0.17f);
        Vector3 Pt(float r, float y, float a) => sh + R * r + U * y + along * a;
        // columns: on the track's side, a base, a capital, a bracket up to the roof's front beam
        foreach (float a in new[] { -6f, 0f, 6f })
        {
            Vector3 foot = Pt(-0.9f, 0f, a);
            Shapes.Cyl(m, foot, foot + U * 0.2f, 0.16f, 0.12f, iron, 10);
            Shapes.Cyl(m, foot + U * 0.2f, foot + U * 3.05f, 0.08f, 0.07f, iron, 10);
            Shapes.Cyl(m, foot + U * 3.0f, foot + U * 3.2f, 0.07f, 0.14f, iron, 10);
            foreach (int s in new[] { -1, 1 })
                if (Mathf.Abs(a + s * 0.5f) < 6.6f) Shapes.Beam(m, foot + U * 2.7f, foot + U * 3.17f + along * (s * 0.5f), R, 0.04f, 0.05f, iron);
        }
        Shapes.Bevel(m, Pt(-0.9f, 3.25f, 0f), new Vector3(0.14f, 0.16f, 13.0f), 0.01f, iron, q);
        // the back wall: boards of slightly differing shades, battens over the joints on both faces, a rail along its top
        // and a kick board along its foot on both faces (from behind, a plain slab read as a grey screen)
        var boards = new System.Random(seed * 31 + 5);
        for (float a = -6.3f + 0.175f; a < 6.3f; a += 0.35f)
            Shapes.Bevel(m, Pt(0.9f, 1.3f, a), new Vector3(0.18f, 2.6f, 0.35f), 0f, S(timber, 0.9f + 0.2f * (float)boards.NextDouble()), q);
        for (float a = -6.125f; a <= 6.13f; a += 0.35f)
            foreach (float r in new[] { 0.8f, 1.0f })
                Shapes.Bevel(m, Pt(r, 1.3f, a), new Vector3(0.03f, 2.58f, 0.06f), 0f, S(timber, 0.78f), q);
        foreach (float r in new[] { 0.79f, 1.01f })
            Shapes.Bevel(m, Pt(r, 0.14f, 0f), new Vector3(0.04f, 0.28f, 12.62f), 0f, S(timber, 0.62f), q);
        Shapes.Bevel(m, Pt(0.9f, 2.65f, 0f), new Vector3(0.3f, 0.1f, 12.7f), 0.01f, S(timber, 0.7f), q);
        Shapes.Bevel(m, Pt(1.02f, 2.2f, 0f), new Vector3(0.05f, 0.12f, 12.6f), 0f, S(timber, 0.7f), q);      // a girt behind
        // the roof: a slab sloping down to the back, tin with seams, a scalloped valance and icicles along its front
        Vector3 f0 = Pt(-1.45f, 3.47f, 0f), b0 = Pt(1.45f, 3.3f, 0f);
        Vector3 n = Vector3.Cross(b0 - f0, along).normalized; if (n.y < 0f) n = -n;
        Shapes.Beam(m, f0 - n * 0.09f, b0 - n * 0.09f, n, 13.6f, 0.18f, red, 0.02f);
        for (float a = -6.6f; a <= 6.61f; a += 0.45f) Shapes.Beam(m, f0 + along * a + n * 0.005f, b0 + along * a + n * 0.005f, n, 0.035f, 0.03f, S(red, 1.15f));
        Shapes.Beam(m, Pt(-1.46f, 3.33f, -6.8f), Pt(-1.46f, 3.33f, 6.8f), U, 0.04f, 0.26f, green, 0.005f);
        Color white = new Color(0.94f, 0.92f, 0.86f);
        for (float a = -6.75f; a < 6.7f; a += 0.3f)
        {
            Vector3 t0 = Pt(-1.49f, 3.2f, a), t1 = Pt(-1.49f, 3.2f, a + 0.3f), tip = Pt(-1.49f, 3.03f, a + 0.15f);
            Creature.SQuad(m, t0, t1, tip, tip, -R, -R, -R, -R, white, white, white, white);
            Creature.SQuad(m, t0, tip, t1, t1, R, R, R, R, Kit.Dry(white), Kit.Dry(white), Kit.Dry(white), Kit.Dry(white));
        }
        var random = new System.Random(seed);
        for (float a = -6.7f; a < 6.7f; a += 0.2f + 0.3f * (float)random.NextDouble())
        {
            float len = 0.05f + 0.35f * Mathf.Pow((float)random.NextDouble(), 2.3f);
            Shapes.Icicle(m, Pt(-1.5f, 3.42f, a), len, 0.012f + len * 0.06f, Ice);
        }
        // a slatted bench against the wall
        foreach (float a in new[] { -1.5f, 1.5f })
        {
            Shapes.Bevel(m, Pt(0.45f, 0.22f, a), new Vector3(0.45f, 0.44f, 0.06f), 0.01f, iron, q);
        }
        for (int k = 0; k < 3; k++) Shapes.Bevel(m, Pt(0.28f + k * 0.15f, 0.46f, 0f), new Vector3(0.12f, 0.04f, 3.4f), 0.008f, Kit.Dry(S(timber, 1.2f)), q);
        for (int k = 0; k < 2; k++) Shapes.Bevel(m, Pt(0.72f, 0.7f + k * 0.18f, 0f), new Vector3(0.04f, 0.12f, 3.4f), 0.008f, Kit.Dry(S(timber, 1.2f)), q);
        // the name board's frame (the board and its gold letters are drawn by the railway's own code), the lamp's lantern
        foreach (int s in new[] { -1, 1 })
        {
            Shapes.Bevel(m, Pt(0.77f, 2.55f, s * 2.24f), new Vector3(0.06f, 0.8f, 0.08f), 0.01f, gold, q);
            Shapes.Bevel(m, Pt(0.77f, 2.55f + s * 0.38f, 0f), new Vector3(0.06f, 0.08f, 4.56f), 0.01f, gold, q);
        }
        Shapes.Cyl(m, Pt(0f, 3.2f, 0f), Pt(0f, 3.1f, 0f), 0.06f, 0.3f, iron, 10, false, false);      // a shade over the lamp
        Wreath(m, Pt(0.7f, 1.75f, -4.2f), -R, U, 0.38f, 0.11f, seed + 7);
    }
}
