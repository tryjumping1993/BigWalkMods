// The island's buildings other than its log cabins (Kit.Cabin.cs), drawn in detail (2026-12-11; the user: "significant
// visual upgrades for all generated models for dinosaurs, monsters, planes, buildings, and so forth"): the airfield's
// hangar, its doors and windsock, and the gourd towers (the airport's control tower, the mine's headframe, the railway's
// water tower, the summit's pavilion). As with the vehicles (Vehicles.cs), the old blocky model of each stays as its
// collider, so what is solid is where it was; these meshes are only drawn. Colours keep their alpha (BWM/Snowy's snow
// mask: Kit.Dry is none), so they are shaded with Shapes.Shade.
using System;
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public static partial class Buildings
{
    static Color S(Color c, float k) => Shapes.Shade(c, k);
    public static readonly Color Ice = Kit.Dry(new Color(0.8f, 0.9f, 0.98f));
    static readonly Color Green = new Color(0.1f, 0.34f, 0.16f), Red = new Color(0.78f, 0.1f, 0.1f), Gold = new Color(0.95f, 0.75f, 0.2f);

    // an I-beam from a to b, its depth along 'up'
    static void IBeam(MeshBuilder m, Vector3 a, Vector3 b, Vector3 up, float depth, float width, Color c)
    {
        Vector3 t = (b - a).normalized; up = (up - t * Vector3.Dot(up, t)).normalized;
        Shapes.Beam(m, a, b, up, 0.025f, depth - 0.04f, c);
        foreach (int s in new[] { -1, 1 })
            Shapes.Beam(m, a + up * (s * (depth / 2f - 0.012f)), b + up * (s * (depth / 2f - 0.012f)), up, width, 0.024f, S(c, 1.08f));
    }

    // a wreath facing 'normal' (its 'up' given): greenery round a ring, berries, a red bow at its foot
    public static void Wreath(MeshBuilder m, Vector3 c, Vector3 normal, Vector3 up, float R, float r, int seed, bool dry = false)
    {
        var random = new System.Random(seed);
        float Rn(float a, float b) => a + (b - a) * (float)random.NextDouble();
        Color D(Color col) => dry ? Kit.Dry(col) : col;
        normal.Normalize(); Vector3 side = Vector3.Cross(up, normal).normalized; up = Vector3.Cross(normal, side);
        Shapes.Torus(m, c, normal, R, r, D(S(Green, 0.85f)), 16, 6);
        int leaves = Mathf.Max(12, Mathf.RoundToInt(R * 90f));
        for (int k = 0; k < leaves; k++)
        {
            float a = 2f * Mathf.PI * (k + Rn(-0.3f, 0.3f)) / leaves;
            Vector3 radial = side * Mathf.Cos(a) + up * Mathf.Sin(a);
            Creature.Ellipsoid(m, c + radial * (R + Rn(-r * 0.8f, r * 0.8f)) + normal * (r * Rn(0.4f, 0.9f)), new Vector3(r * 1.1f, r * 0.6f, r * 0.7f),
                Quaternion.LookRotation(normal, Vector3.Cross(normal, radial)), q => D(S(Green, Rn(0.85f, 1.25f))), 6, 3);
        }
        for (int k = 0; k < 8; k++)
        {
            float a = 2f * Mathf.PI * (k + 0.3f) / 8f;
            Shapes.Ball(m, c + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * (R + r * 0.3f) + normal * (r * 1.1f), r * 0.35f, D(k % 3 == 0 ? Gold : Red), 6, 3);
        }
        Vector3 bow = c - up * R + normal * (r * 1.2f);
        foreach (int s in new[] { -1, 1 })
        {
            Shapes.Torus(m, bow + side * (s * R * 0.3f), (normal + side * s * 0.3f).normalized, R * 0.27f, r * 0.25f, D(Red), 10, 4);
            Shapes.Beam(m, bow, bow + side * (s * R * 0.3f) - up * (R * 0.5f), normal, R * 0.22f, r * 0.15f, D(Red));
        }
        Shapes.Ball(m, bow, r * 0.4f, D(S(Red, 0.85f)), 6, 3);
    }

    // a small fir in tiers (a tree indoors), baubles and a star, presents round its foot
    static void TieredTree(MeshBuilder m, Vector3 foot, float height, int seed)
    {
        var random = new System.Random(seed);
        float Rn(float a, float b) => a + (b - a) * (float)random.NextDouble();
        Shapes.Cyl(m, foot, foot + Vector3.up * height * 0.95f, height * 0.035f, height * 0.02f, Kit.Dry(new Color(0.3f, 0.2f, 0.12f)), 6);
        int tiers = 5;
        for (int k = 0; k < tiers; k++)
        {
            float t = (float)k / tiers, yb = height * (0.12f + 0.78f * t), rk = height * 0.34f * (1f - t * 0.82f), hgt = height * 0.26f, spin = Rn(0f, 6.28f);
            Vector3 top = foot + Vector3.up * (yb + hgt);
            float Rim(float v) => rk * (1f + 0.13f * Mathf.Pow(Mathf.Abs(Mathf.Sin(v * Mathf.PI * 11f + spin)), 0.6f));
            Vector3 Out(float v) => new Vector3(Mathf.Cos(v * 2f * Mathf.PI + spin), 0f, Mathf.Sin(v * 2f * Mathf.PI + spin));
            Shapes.Surface(m, (u, v) => top + Out(v) * (Rim(v) * u) - Vector3.up * (hgt * u + 0.06f * u * u * height * 0.3f), 2, 20,
                (u, v) => Kit.Dry(Shapes.Mix(S(Green, 0.7f), S(Green, 1.2f), u)), (u, v) => foot + Vector3.up * (yb - height));
            Shapes.Surface(m, (u, v) => foot + Vector3.up * (yb + hgt * 0.25f) + Out(v) * (Rim(v) * u) - Vector3.up * (hgt * 0.25f + 0.018f * height) * u, 1, 20,
                (u, v) => Kit.Dry(S(Green, 0.5f)), (u, v) => foot + Vector3.up * (yb + height));
            for (int j = 0; j < 6; j++)
            {
                float a = j * 1.047f + k * 0.6f;
                Vector3 at = foot + Vector3.up * (yb - 0.03f * height) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rk * 0.88f;
                Shapes.Ball(m, at, height * 0.03f, Kit.Dry((j + k) % 3 == 0 ? Gold : (j + k) % 3 == 1 ? Red : new Color(0.25f, 0.4f, 0.85f)), 7, 4);
            }
        }
        Kit.AddStar(m, foot + Vector3.up * (height * 1.02f), height * 0.07f, height * 0.02f, Kit.Dry(Gold));
        Color[] paper = { Red, Green, new Color(0.2f, 0.35f, 0.75f), Gold };
        for (int k = 0; k < 4; k++)
        {
            float a = k * 1.57f + 0.5f, sz = height * Rn(0.1f, 0.16f);
            Vector3 at = foot + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * height * 0.3f + Vector3.up * (sz * 0.4f);
            Quaternion q = Quaternion.Euler(0f, a * 50f, 0f);
            Shapes.Bevel(m, at, new Vector3(sz, sz * 0.8f, sz), sz * 0.04f, Kit.Dry(paper[k]), q);
            Color band = Kit.Dry(paper[(k + 3) % 4]);
            Shapes.Bevel(m, at, new Vector3(sz + 0.01f, sz * 0.8f + 0.01f, sz * 0.16f), 0f, band, q);
            Shapes.Bevel(m, at, new Vector3(sz * 0.16f, sz * 0.8f + 0.01f, sz + 0.01f), 0f, band, q);
        }
    }

    // ---- the hangar (AirfieldPuzzle) ----
    // Pt(u, v, y) is the strip's frame (u along the strip, v across it, y over the apron's level). The hangar's middle is
    // (hu, hv), halfW along u, halfD along v; its doors face the strip (the lower v); its ridge runs along v.
    public static void Hangar(MeshBuilder m, MeshBuilder glow, Func<float, float, float, Vector3> Pt, float hu, float hv, float halfW, float halfD, float wallH, float ridge, float doorTop, Color wall, Color roof, Color sign, Color gold)
    {
        Vector3 o = Pt(0f, 0f, 0f), U = (Pt(1f, 0f, 0f) - o).normalized, V = (Pt(0f, 1f, 0f) - o).normalized, Up = Vector3.up;
        Quaternion turn = Quaternion.LookRotation(V, Up);
        void Box(float u, float v, float y, float su, float sy, float sv, Color c, float bevel = 0f) => Shapes.Bevel(m, Pt(u, v, y + sy / 2f), new Vector3(su, sy, sv), bevel, c, turn);
        float front = hv - halfD, back = hv + halfD;
        Color concrete = new Color(0.62f, 0.62f, 0.6f), trim = new Color(0.9f, 0.88f, 0.82f), steel = Kit.Dry(new Color(0.42f, 0.47f, 0.53f));
        Color rib = S(wall, 1.12f);
        float GableTop(float u) => wallH + (ridge - wallH) * (1f - Mathf.Abs(u - hu) / halfW);
        // ribs on a face: vertical, 0.6 m apart, standing out along 'outward' (U or V, signed)
        void Ribs(Func<float, Vector3> at, float a0, float a1, Func<float, float> y0, Func<float, float> y1, Vector3 outward, Func<float, bool> skip = null)
        {
            for (float a = a0 + 0.3f; a < a1 - 0.15f; a += 0.6f)
            {
                if (skip != null && skip(a)) continue;
                float lo = y0(a), hi = y1(a);
                if (hi - lo < 0.15f) continue;
                Vector3 p = at(a);
                Shapes.Beam(m, p + Up * lo + outward * 0.018f, p + Up * hi + outward * 0.018f, outward, 0.07f, 0.036f, rib);
            }
        }

        // the back wall and its gable, the side walls with a row of high windows, the front over the doors and its gable
        Box(hu, back - 0.25f, 0f, 2f * halfW, wallH, 0.5f, wall);
        Box(hu, back - 0.23f, 0f, 2f * halfW + 0.06f, 0.6f, 0.56f, concrete, 0.02f);
        foreach (float vv in new[] { back, front })
        {
            float vi = vv == back ? back - 0.5f : front + 0.5f, sgn = vv == back ? 1f : -1f;
            Vector3 n = V * sgn;
            Creature.SQuad(m, Pt(hu - halfW, vv, wallH), Pt(hu + halfW, vv, wallH), Pt(hu, vv, ridge), Pt(hu, vv, ridge), n, n, n, n, wall, wall, wall, wall);
            Color inner = Kit.Dry(S(wall, 0.7f));
            Creature.SQuad(m, Pt(hu - halfW, vi, wallH), Pt(hu + halfW, vi, wallH), Pt(hu, vi, ridge), Pt(hu, vi, ridge), -n, -n, -n, -n, inner, inner, inner, inner);
            Ribs(a => Pt(a, vv, 0f), hu - halfW, hu + halfW, a => vv == back ? 0.6f : doorTop + 0.05f, a => GableTop(a) - 0.06f, n);
        }
        Box(hu, front + 0.25f, doorTop, 2f * halfW, wallH - doorTop, 0.5f, wall);
        float[] windows = { hv - 5.1f, hv - 1.7f, hv + 1.7f, hv + 5.1f };
        foreach (int sg in new[] { -1, 1 })
        {
            float uw = hu + sg * halfW;
            Box(hu + sg * (halfW - 0.25f), hv, 0f, 0.5f, wallH, 2f * halfD, wall);
            Box(hu + sg * (halfW - 0.23f), hv, 0f, 0.56f, 0.6f, 2f * halfD + 0.06f, concrete, 0.02f);
            Ribs(a => Pt(uw, a, 0f), front, back, a => 0.6f, a => wallH - 0.06f, U * sg, a => { foreach (float w in windows) if (Mathf.Abs(a - w) < 1.0f) return true; return false; });
            foreach (float w in windows)
            {
                // a high window: warm glass, a white frame and bars, a sill; ribs above and below it
                foreach (var (lo, hi) in new[] { (0.6f, 3.9f), (5.3f, wallH - 0.06f) })
                    for (float a = w - 0.9f; a < w + 0.95f; a += 0.6f)
                        Shapes.Beam(m, Pt(uw, a, lo) + U * (sg * 0.018f), Pt(uw, a, hi) + U * (sg * 0.018f), U * sg, 0.07f, 0.036f, rib);
                Kit.AddGlow(glow, Pt(uw + sg * 0.02f, w, 4.6f), new Vector3(1.7f, 1.1f, 0.03f), Mathf.Atan2(U.x, U.z) * Mathf.Rad2Deg, new Color(1f, 0.82f, 0.55f), w * 0.07f);
                Kit.AddGlow(glow, Pt(uw - sg * 0.52f, w, 4.6f), new Vector3(1.7f, 1.1f, 0.03f), Mathf.Atan2(U.x, U.z) * Mathf.Rad2Deg, new Color(0.45f, 0.55f, 0.7f), w * 0.05f);
                Quaternion sq = Quaternion.LookRotation(U * sg, Up);
                foreach (int s in new[] { -1, 1 })
                {
                    Shapes.Bevel(m, Pt(uw + sg * 0.045f, w + s * 0.9f, 4.6f), new Vector3(0.09f, 1.3f, 0.05f), 0f, trim, sq);
                    Shapes.Bevel(m, Pt(uw + sg * 0.045f, w, 4.6f + s * 0.6f), new Vector3(1.9f, 0.09f, 0.05f), 0f, trim, sq);
                }
                for (int k = -1; k <= 1; k += 2) Shapes.Bevel(m, Pt(uw + sg * 0.04f, w + k * 0.28f, 4.6f), new Vector3(0.04f, 1.1f, 0.03f), 0f, trim, sq);
                Shapes.Bevel(m, Pt(uw + sg * 0.1f, w, 3.97f), new Vector3(2.1f, 0.06f, 0.2f), 0f, trim, sq);
            }
            // the corners, trimmed white
            foreach (float vv in new[] { front, back })
                Box(hu + sg * (halfW + 0.01f), vv + (vv == front ? 0.04f : -0.04f), 0.6f, 0.16f, wallH - 0.6f, 0.16f, trim);
        }

        // the door posts, banded in hazard yellow and black at their foot, and the doors' track over the opening
        Color hazardA = new Color(0.95f, 0.75f, 0.1f), hazardB = new Color(0.1f, 0.1f, 0.1f);
        foreach (int sg in new[] { -1, 1 })
        {
            float up0 = hu + sg * (halfW - 0.8f);
            Box(up0, front + 0.25f, 0f, 1.6f, doorTop, 0.6f, wall);
            Ribs(a => Pt(a, front - 0.05f, 0f), up0 - 0.8f, up0 + 0.8f, a => 1.3f, a => doorTop - 0.04f, -V);
            for (int k = 0; k < 6; k++)
                Box(up0, front - 0.06f, k * 0.22f, 1.62f, 0.22f, 0.04f, k % 2 == 0 ? hazardA : hazardB);
        }
        IBeam(m, Pt(hu - halfW + 1.6f, front + 0.62f, doorTop + 0.08f), Pt(hu + halfW - 1.6f, front + 0.62f, doorTop + 0.08f), Up, 0.22f, 0.2f, steel);

        // the sign over the doors: a green board in a gold frame with a winged propeller on it; a great wreath over it
        {
            float sv = front - 0.4f, sy = doorTop + 0.15f;
            Box(hu, sv, sy, 9f, 0.95f, 0.12f, sign, 0.02f);
            foreach (int s in new[] { -1, 1 })
            {
                Box(hu + s * 4.5f, sv - 0.02f, sy - 0.03f, 0.1f, 1.01f, 0.14f, gold, 0.01f);
                Box(hu, sv - 0.02f, sy + (s < 0 ? -0.03f : 0.92f), 9.1f, 0.1f, 0.14f, gold, 0.01f);
            }
            Vector3 c = Pt(hu, sv - 0.08f, sy + 0.47f), n = -V;
            Shapes.Cyl(m, c - n * 0.02f, c + n * 0.08f, 0.2f, 0.17f, gold, 16);
            foreach (int s in new[] { -1, 1 })
                for (int f = 0; f < 3; f++)
                {
                    float len = 1.7f - f * 0.35f, y = 0.12f - f * 0.1f;
                    Vector3 a = c + U * (s * 0.2f) + Up * y, bEnd = c + U * (s * (0.2f + len)) + Up * (y + 0.12f - f * 0.03f);
                    Shapes.Beam(m, a + n * 0.01f, bEnd + n * 0.01f, n, 0.11f, 0.03f, S(gold, 1f - f * 0.08f));
                }
            foreach (int s in new[] { -1, 1 })
                Creature.Ellipsoid(m, c + Up * (s * 0.3f) + n * 0.09f, new Vector3(0.07f, 0.28f, 0.02f), Quaternion.LookRotation(n, Up), q => S(new Color(0.55f, 0.35f, 0.18f), 1f), 8, 5);
            Wreath(m, Pt(hu, front - 0.25f, wallH + 1.95f), -V, Up, 1.0f, 0.28f, 921);
        }

        // the roof: a metal sheet with standing seams, fascias and barge boards, a ridge cap, gutters and downpipes, icicles
        {
            float run = halfW + 0.8f, rise = ridge - wallH, v0 = front - 1f, v1 = back + 1f;
            foreach (int sg in new[] { -1, 1 })
            {
                Vector3 n = (Up + U * (sg * rise / run)).normalized;
                Vector3 E(float v) => Pt(hu + sg * run, v, wallH);
                Vector3 A(float v) => Pt(hu, v, ridge);
                Vector3 th = n * 0.25f;
                Creature.SQuad(m, E(v0) + th, E(v1) + th, A(v1) + th, A(v0) + th, n, n, n, n, roof, roof, roof, roof);
                Color under = Kit.Dry(new Color(0.58f, 0.58f, 0.57f));
                Creature.SQuad(m, E(v0), E(v1), A(v1), A(v0), -n, -n, -n, -n, under, under, under, under);
                for (float v = v0 + 0.3f; v < v1 - 0.1f; v += 0.6f)
                    Shapes.Beam(m, E(v) + n * 0.265f, A(v) + n * 0.265f, n, 0.045f, 0.035f, S(roof, 1.15f));
                Shapes.Beam(m, E(v0) + n * 0.12f + U * (sg * 0.03f), E(v1) + n * 0.12f + U * (sg * 0.03f), n, 0.06f, 0.34f, trim);
                foreach (float vv in new[] { v0 - 0.03f, v1 + 0.03f })
                    Shapes.Beam(m, E(vv) + n * 0.12f, A(vv) + n * 0.12f, n, 0.06f, 0.34f, trim);
                // the gutter, its downpipes at both ends, icicles hanging from it
                Vector3 g0 = Pt(hu + sg * (run + 0.12f), v0, wallH - 0.05f), g1 = Pt(hu + sg * (run + 0.12f), v1, wallH - 0.05f);
                Shapes.Cyl(m, g0, g1, 0.1f, 0.1f, S(roof, 1.1f), 8);
                foreach (float vv in new[] { front + 0.35f, back - 0.35f })
                {
                    Vector3 top = Pt(hu + sg * (run + 0.12f), vv, wallH - 0.1f), bend = Pt(hu + sg * (halfW + 0.14f), vv, wallH - 0.7f), foot = Pt(hu + sg * (halfW + 0.14f), vv, 0.2f);
                    Shapes.Cyl(m, top, bend, 0.06f, 0.06f, S(roof, 1.1f), 6);
                    Shapes.Cyl(m, bend, foot, 0.06f, 0.06f, S(roof, 1.1f), 6);
                    Shapes.Cyl(m, foot, foot + V * 0.001f + U * (sg * 0.3f) - Up * 0.1f, 0.06f, 0.06f, S(roof, 1.1f), 6);
                }
                var random = new System.Random(sg > 0 ? 71 : 72);
                for (float v = v0 + 0.2f; v < v1 - 0.2f; v += 0.2f + 0.45f * (float)random.NextDouble())
                {
                    float len = 0.06f + 0.6f * Mathf.Pow((float)random.NextDouble(), 2.2f);
                    Shapes.Icicle(m, Pt(hu + sg * (run + 0.12f), v, wallH - 0.12f), len, 0.016f + len * 0.06f, Ice);
                }
            }
            Shapes.Cyl(m, Pt(hu, v0 - 0.05f, ridge + 0.24f), Pt(hu, v1 + 0.05f, ridge + 0.24f), 0.13f, 0.13f, S(roof, 0.85f), 8);
        }

        // inside: three steel portal frames, purlins under the roof, high-bay lamps where the night lamps are
        {
            float run = halfW + 0.8f, rise = ridge - wallH;
            float RoofUnder(float u) => wallH + (run - Mathf.Abs(u - hu)) * rise / run;
            foreach (float vf in new[] { hv - 5f, hv, hv + 5f })
            {
                foreach (int sg in new[] { -1, 1 })
                {
                    float uc = hu + sg * (halfW - 0.68f);
                    IBeam(m, Pt(uc, vf, 0f), Pt(uc, vf, RoofUnder(uc) - 0.3f), U, 0.36f, 0.22f, steel);
                    IBeam(m, Pt(uc, vf, RoofUnder(uc) - 0.3f), Pt(hu, vf, RoofUnder(hu) - 0.3f), Up, 0.42f, 0.2f, steel);
                    Shapes.Beam(m, Pt(uc, vf, RoofUnder(uc) - 1.6f), Pt(uc - sg * 1.6f, vf, RoofUnder(uc - sg * 1.6f) - 0.3f), V, 0.14f, 0.12f, steel);
                    Shapes.Bevel(m, Pt(uc, vf, 0.08f), new Vector3(0.6f, 0.16f, 0.6f), 0.02f, Kit.Dry(concrete), turn);
                }
            }
            foreach (int sg in new[] { -1, 1 })
                for (int k = 1; k <= 5; k++)
                {
                    float up0 = hu + sg * k * 3.6f;
                    Shapes.Beam(m, Pt(up0, front + 0.5f, RoofUnder(up0) - 0.09f), Pt(up0, back - 0.5f, RoofUnder(up0) - 0.09f), Up, 0.1f, 0.16f, S(steel, 0.9f));
                }
            for (int k = -1; k <= 1; k++)
            {
                float ul = hu + k * 13f;
                Vector3 lamp = Pt(ul, front + 3f, doorTop - 0.6f);
                Shapes.Cyl(m, lamp + Up * 0.32f, Pt(ul, front + 3f, RoofUnder(ul) - 0.05f), 0.015f, 0.015f, Kit.Dry(new Color(0.2f, 0.2f, 0.2f)), 4, false, false);
                Shapes.Cyl(m, lamp + Up * 0.32f, lamp + Up * 0.08f, 0.08f, 0.36f, Kit.Dry(new Color(0.25f, 0.32f, 0.28f)), 12, true, false);
                Kit.AddGlow(glow, lamp + Up * 0.07f, new Vector3(0.5f, 0.03f, 0.5f), 0f, new Color(1f, 0.85f, 0.6f), 0.3f + k * 0.2f);
            }
        }

        // inside, along the back wall (behind the planes' tails): a workbench under a tool board, a tool chest, drums,
        // crates, a spare propeller on the wall, a little tree with presents in the corner
        {
            float vb = back - 0.5f;
            Color wood = Kit.Dry(new Color(0.5f, 0.36f, 0.2f)), dark = Kit.Dry(new Color(0.18f, 0.18f, 0.2f));
            float ub = hu - 13f;
            Box(ub, vb - 0.4f, 0.88f, 2.6f, 0.08f, 0.8f, wood, 0.01f);
            Box(ub, vb - 0.4f, 0.25f, 2.4f, 0.04f, 0.7f, S(wood, 0.85f));
            foreach (int s in new[] { -1, 1 }) foreach (float dv in new[] { -0.75f, -0.05f }) Box(ub + s * 1.2f, vb + dv, 0f, 0.08f, 0.88f, 0.08f, S(wood, 0.8f));
            Box(ub - 0.9f, vb - 0.65f, 0.96f, 0.22f, 0.16f, 0.2f, Kit.Dry(new Color(0.3f, 0.35f, 0.42f)), 0.01f);
            Box(ub, vb - 0.02f, 1.2f, 2.4f, 1.2f, 0.04f, Kit.Dry(new Color(0.62f, 0.5f, 0.32f)));
            for (int k = 0; k < 9; k++)
                Box(ub - 1.0f + k * 0.25f, vb - 0.05f, 1.45f + (k % 3) * 0.25f, 0.05f, 0.3f + (k % 2) * 0.15f, 0.03f, dark);
            Box(hu - 10.4f, vb - 0.3f, 0f, 0.9f, 1.15f, 0.55f, Kit.Dry(new Color(0.75f, 0.12f, 0.1f)), 0.02f);
            for (int k = 0; k < 5; k++) Box(hu - 10.4f, vb - 0.58f, 0.15f + k * 0.2f, 0.8f, 0.01f, 0.01f, dark);
            Color[] drums = { new Color(0.15f, 0.3f, 0.6f), new Color(0.7f, 0.15f, 0.12f), new Color(0.2f, 0.45f, 0.25f) };
            for (int k = 0; k < 3; k++)
            {
                Vector3 df = Pt(hu + 5.6f + (k % 2) * 0.62f, vb - 0.35f - (k / 2) * 0.6f, 0f);
                Shapes.Cyl(m, df, df + Up * 0.88f, 0.29f, 0.29f, Kit.Dry(drums[k]), 14, false, true, Kit.Dry(S(drums[k], 0.8f)));
                foreach (float y in new[] { 0.3f, 0.6f }) Shapes.Torus(m, df + Up * y, Up, 0.29f, 0.015f, Kit.Dry(S(drums[k], 0.75f)), 14, 4);
            }
            for (int k = 0; k < 4; k++)
            {
                float s = k < 3 ? 1f : 0.8f;
                Vector3 cr = Pt(hu + 14.5f + (k % 3 == 1 ? 1.05f : 0f) + (k == 2 ? 0.5f : 0f), vb - 0.55f, k < 2 ? 0f : k == 2 ? 1f : 0f);
                if (k == 3) cr = Pt(hu + 16.6f, vb - 0.6f, 0f);
                Shapes.Bevel(m, cr + Up * (s * 0.5f), new Vector3(s, s, s), 0.02f, wood, turn);
                foreach (float y in new[] { 0.15f, 0.85f }) Shapes.Bevel(m, cr + Up * (s * y), new Vector3(s + 0.02f, 0.08f * s, s + 0.02f), 0f, S(wood, 0.75f), turn);
            }
            Vector3 hub = Pt(hu - 3f, vb + 0.02f, 4.2f);
            Shapes.Cyl(m, hub, hub - V * 0.12f, 0.14f, 0.12f, Kit.Dry(new Color(0.75f, 0.6f, 0.3f)), 12);
            foreach (int s in new[] { -1, 1 })
            {
                Creature.Ellipsoid(m, hub - V * 0.06f + U * (s * 0.95f), new Vector3(0.95f, 0.11f, 0.035f), Quaternion.LookRotation(V, Up), q => Kit.Dry(new Color(0.55f, 0.35f, 0.18f)), 12, 5);
                Shapes.Ball(m, hub - V * 0.06f + U * (s * 1.82f), 0.06f, Kit.Dry(Gold), 6, 3);
            }
            TieredTree(m, Pt(hu + halfW - 2f, back - 2f, 0f), 2.6f, 77);
        }
    }

    // the hangar's doors ("Airport Gates", taken away when the airport tower is filled): six steel panels on the track,
    // ribbed, a row of windows, a dark kick plate, and a wreath on every other one
    public static void HangarDoors(MeshBuilder m, Func<float, float, float, Vector3> Pt, float hu, float front, float halfW, float doorTop, Color steel)
    {
        Vector3 o = Pt(0f, 0f, 0f), U = (Pt(1f, 0f, 0f) - o).normalized, V = (Pt(0f, 1f, 0f) - o).normalized, Up = Vector3.up;
        Quaternion turn = Quaternion.LookRotation(V, Up);
        float span = (halfW - 1.6f) * 2f, pw = span / 6f;
        for (int k = 0; k < 6; k++)
        {
            float u = hu - halfW + 1.6f + (k + 0.5f) * pw;
            Color c = k % 2 == 0 ? steel : S(steel, 0.92f);
            Shapes.Bevel(m, Pt(u, front + 0.6f, (doorTop - 0.05f) / 2f), new Vector3(pw - 0.08f, doorTop - 0.05f, 0.3f), 0.03f, c, turn);
            Vector3 face = -V * 0.15f;
            for (float a = -pw / 2f + 0.35f; a < pw / 2f - 0.2f; a += 0.45f)
                foreach (var (lo, hi) in new[] { (0.45f, 3.4f), (4.35f, doorTop - 0.2f) })
                    Shapes.Beam(m, Pt(u + a, front + 0.6f, lo) + face - V * 0.016f, Pt(u + a, front + 0.6f, hi) + face - V * 0.016f, -V, 0.07f, 0.034f, S(c, 1.08f));
            Shapes.Bevel(m, Pt(u, front + 0.6f, 0.2f) + face, new Vector3(pw - 0.12f, 0.4f, 0.03f), 0f, S(c, 0.4f), turn);
            for (int w = 0; w < 3; w++)
            {
                float a = -pw / 3f + w * pw / 3f;
                Vector3 wc = Pt(u + a, front + 0.6f, 3.88f) + face - V * 0.01f;
                Shapes.Bevel(m, wc, new Vector3(pw / 3f - 0.3f, 0.75f, 0.02f), 0f, new Color(0.12f, 0.16f, 0.22f), turn);
                Shapes.Bevel(m, wc - V * 0.012f, new Vector3(pw / 3f - 0.2f, 0.06f, 0.02f), 0f, new Color(0.9f, 0.88f, 0.82f), turn);
                Shapes.Bevel(m, wc - V * 0.012f + Up * 0.4f, new Vector3(pw / 3f - 0.2f, 0.06f, 0.02f), 0f, new Color(0.9f, 0.88f, 0.82f), turn);
                Shapes.Bevel(m, wc - V * 0.012f - Up * 0.4f, new Vector3(pw / 3f - 0.2f, 0.06f, 0.02f), 0f, new Color(0.9f, 0.88f, 0.82f), turn);
            }
            Shapes.Cyl(m, Pt(u + pw / 2f - 0.25f, front + 0.6f, 1.0f) + face - V * 0.08f, Pt(u + pw / 2f - 0.25f, front + 0.6f, 1.6f) + face - V * 0.08f, 0.025f, 0.025f, new Color(0.15f, 0.15f, 0.15f), 6);
            if (k % 2 == 0) Wreath(m, Pt(u, front + 0.6f, 2.4f) + face - V * 0.05f, -V, Up, 0.55f, 0.16f, 100 + k);
        }
    }

    // the windsock: a striped sock on a ring at the top of a pole, blown out away from the wind
    public static void Windsock(MeshBuilder m, Vector3 foot, Vector3 blow, Color steel, Color orange, Color white)
    {
        Vector3 Up = Vector3.up;
        blow = new Vector3(blow.x, 0f, blow.z).normalized;
        Shapes.Cyl(m, foot - Up * 0.4f, foot + Up * 6f, 0.09f, 0.06f, steel, 8);
        Shapes.Ball(m, foot + Up * 6.05f, 0.08f, steel, 6, 3);
        Vector3 ring = foot + Up * 5.5f + blow * 0.45f;
        Shapes.Torus(m, ring, blow, 0.36f, 0.02f, steel, 14, 4);
        Shapes.Cyl(m, foot + Up * 5.5f, ring, 0.025f, 0.025f, steel, 4, false, false);
        const int N = 14;
        var p = new Vector3[N + 1]; var r = new float[N + 1];
        for (int k = 0; k <= N; k++)
        {
            float t = (float)k / N;
            p[k] = ring + blow * (t * 3.2f) - Up * (0.35f * t * t);
            r[k] = Mathf.Lerp(0.36f, 0.16f, t);
        }
        Creature.Tube(m, p, r, t => ((int)(t * 5f)) % 2 == 0 ? orange : white, 12);
    }

    // ---- the gourd towers (TheTreePuzzle): At(forward, side, up) is a tower's own frame, each point on the ground under it,
    //      as the old models used; the caller grows the mesh to the base game's towers' height as it did the old ----
    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;

    // stones over the four faces of a square foot (its middle at (f0, s0), half-size h, from y0 to y1)
    static void FootStones(MeshBuilder m, Func<float, float, float, Vector3> At, float f0, float s0, float h, float y0, float y1, Color stone, int seed)
    {
        var random = new System.Random(seed);
        float Rn(float a, float b) => a + (b - a) * (float)random.NextDouble();
        Vector3 F = Flat(At(1f, 0f, 0f) - At(0f, 0f, 0f)), Sd = Flat(At(0f, 1f, 0f) - At(0f, 0f, 0f));
        foreach (var (df, ds, along, outward) in new[] { (h, 0f, Sd, F), (-h, 0f, -Sd, -F), (0f, h, -F, Sd), (0f, -h, F, -Sd) })
            for (float y = y0; y < y1 - 0.08f; y += 0.24f)
            {
                float a = -h + Rn(0f, 0.15f);
                while (a < h - 0.1f)
                {
                    float w = Mathf.Min(Rn(0.3f, 0.6f), h - a), hh = Mathf.Min(0.22f, y1 - y - 0.01f);
                    Vector3 c = At(f0 + df, s0 + ds, y + hh / 2f) + along * (a + w / 2f);
                    float k = Rn(0.8f, 1.15f);
                    Shapes.Stone(m, c, along, Vector3.up, outward, w - 0.02f, hh - 0.02f, Rn(0.03f, 0.05f), new Color(stone.r * k, stone.g * k, stone.b * k * Rn(0.95f, 1.05f)));
                    a += w + 0.01f;
                }
            }
    }

    // a ladder from 'foot' straight up 'height', its rungs across 'across', standing out from its wall along 'outward'
    static void Ladder(MeshBuilder m, Vector3 foot, float height, Vector3 across, Color c)
    {
        foreach (int s in new[] { -1, 1 }) Shapes.Cyl(m, foot + across * (s * 0.22f), foot + across * (s * 0.22f) + Vector3.up * height, 0.025f, 0.025f, c, 5);
        for (float y = 0.3f; y < height - 0.1f; y += 0.3f) Shapes.Cyl(m, foot + across * -0.22f + Vector3.up * y, foot + across * 0.22f + Vector3.up * y, 0.016f, 0.016f, c, 4, false, false);
    }

    // a railing round a square (middle at (f0, s0), half-size h) at the height y0, its top rail 'tall' over it, with
    // bulbs along the top when 'glow' is given
    static void Railing(MeshBuilder m, MeshBuilder glow, Func<float, float, float, Vector3> At, float f0, float s0, float h, float y0, float tall, Color c, float yaw)
    {
        Color[] bulbs = { new Color(1f, 0.25f, 0.2f), new Color(0.3f, 1f, 0.4f), new Color(1f, 0.8f, 0.3f), new Color(0.4f, 0.6f, 1f) };
        int bulb = 0;
        var corners = new[] { (h, h), (h, -h), (-h, -h), (-h, h) };
        for (int k = 0; k < 4; k++)
        {
            var (fa, sa) = corners[k]; var (fb, sb) = corners[(k + 1) % 4];
            Vector3 a = At(f0 + fa, s0 + sa, y0), b = At(f0 + fb, s0 + sb, y0);
            b.y = a.y;
            int posts = Mathf.Max(2, Mathf.RoundToInt((b - a).magnitude / 0.85f));
            for (int p = 0; p < posts; p++)
            {
                Vector3 q = Vector3.Lerp(a, b, (float)p / posts);
                Shapes.Cyl(m, q, q + Vector3.up * tall, 0.025f, 0.025f, c, 5);
            }
            Shapes.Cyl(m, a + Vector3.up * tall, b + Vector3.up * tall, 0.035f, 0.035f, c, 6);
            Shapes.Cyl(m, a + Vector3.up * (tall * 0.5f), b + Vector3.up * (tall * 0.5f), 0.02f, 0.02f, c, 5);
            if (glow == null) continue;
            int n = Mathf.Max(2, Mathf.RoundToInt((b - a).magnitude / 0.42f));
            for (int p = 0; p < n; p++)
                Kit.AddGlow(glow, Vector3.Lerp(a, b, (p + 0.5f) / n) + Vector3.up * (tall + 0.06f), new Vector3(0.06f, 0.08f, 0.06f), yaw, bulbs[(bulb++) % 4], (bulb * 0.37f) % 1f);
        }
    }

    // The airport's control tower: a stone foot, four steel legs X-braced in three storeys, a ladder, a cab on a
    // balcony with a railing strung with lights, mullioned windows, a hipped roof, a mast with its beacon, a wreath
    public static void AirportTower(MeshBuilder m, MeshBuilder glow, Func<float, float, float, Vector3> At, Color stone, Color steel, Color red, Color cream, Color gold)
    {
        Vector3 F = Flat(At(1f, 0f, 0f) - At(0f, 0f, 0f)), Sd = Flat(At(0f, 1f, 0f) - At(0f, 0f, 0f)), Up = Vector3.up;
        Quaternion turn = Quaternion.LookRotation(F, Up);
        float yaw = turn.eulerAngles.y;
        void Box(float f, float s, float y, float sf, float sy, float ss, Color c, float bevel = 0f) => Shapes.Bevel(m, At(f, s, y + sy / 2f), new Vector3(ss, sy, sf), bevel, c, turn);
        Box(0f, 0f, -0.5f, 5.2f, 1.1f, 5.2f, S(stone, 0.75f), 0.04f);
        FootStones(m, At, 0f, 0f, 2.6f, -0.3f, 0.6f, stone, 41);
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
        {
            Shapes.Cyl(m, At(sz * 1.7f, sx * 1.7f, 0.5f), At(sz * 1.7f, sx * 1.7f, 10.02f), 0.17f, 0.14f, steel, 10);
            Box(sz * 1.7f, sx * 1.7f, 0.6f, 0.5f, 0.06f, 0.5f, S(steel, 0.8f));
        }
        float[] levels = { 0.7f, 3.4f, 6.8f, 9.95f };
        var faces = new[] { ((1.7f, 1.7f), (1.7f, -1.7f)), ((1.7f, -1.7f), (-1.7f, -1.7f)), ((-1.7f, -1.7f), (-1.7f, 1.7f)), ((-1.7f, 1.7f), (1.7f, 1.7f)) };
        foreach (var ((fa, sa), (fb, sb)) in faces)
        {
            foreach (float y in new[] { 3.4f, 6.8f }) Shapes.Cyl(m, At(fa, sa, y), At(fb, sb, y), 0.08f, 0.08f, S(steel, 0.9f), 8);
            for (int l = 0; l + 1 < levels.Length; l++)
            {
                Shapes.Cyl(m, At(fa, sa, levels[l]), At(fb, sb, levels[l + 1]), 0.045f, 0.045f, S(steel, 0.85f), 6);
                Shapes.Cyl(m, At(fb, sb, levels[l]), At(fa, sa, levels[l + 1]), 0.045f, 0.045f, S(steel, 0.85f), 6);
            }
        }
        Ladder(m, At(-1.95f, 0f, 0.6f), 9.4f, Sd, S(steel, 0.7f));
        // the cab: its floor and balcony, a railing with lights, a red band with a white stripe, corner posts, mullions
        Box(0f, 0f, 10f, 6.4f, 0.3f, 6.4f, cream, 0.03f);
        Railing(m, glow, At, 0f, 0f, 3.1f, 10.3f, 1.0f, Kit.Dry(cream), yaw);
        Box(0f, 0f, 10.3f, 4.8f, 0.8f, 4.8f, red, 0.02f);
        Box(0f, 0f, 10.92f, 4.84f, 0.1f, 4.84f, cream);
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) Box(sz * 2.3f, sx * 2.3f, 10.3f, 0.2f, 2.3f, 0.2f, cream, 0.02f);
        for (int k = -1; k <= 1; k++)
            foreach (int sg in new[] { -1, 1 })
            {
                Box(sg * 2.38f, k * 1.2f, 11.1f, 0.05f, 1.3f, 0.06f, Kit.Dry(cream));
                Box(k * 1.2f, sg * 2.38f, 11.1f, 0.06f, 1.3f, 0.05f, Kit.Dry(cream));
            }
        Box(0f, 0f, 12.4f, 4.9f, 0.2f, 4.9f, cream);
        // the roof: an overhanging slab, a low hip over it, the mast with its beacon caged, an aerial
        Box(0f, 0f, 12.6f, 6f, 0.35f, 6f, S(red, 0.78f), 0.03f);
        Vector3 apex = At(0f, 0f, 13.5f);
        var rc = new[] { (3f, 3f), (3f, -3f), (-3f, -3f), (-3f, 3f) };
        for (int k = 0; k < 4; k++)
        {
            var (fa, sa) = rc[k]; var (fb, sb) = rc[(k + 1) % 4];
            Vector3 a = At(fa, sa, 12.95f), b = At(fb, sb, 12.95f);
            a.y = b.y = apex.y - 0.55f;
            Vector3 n = Vector3.Cross(b - a, apex - a).normalized;
            if (Vector3.Dot(n, Up) < 0f) n = -n;
            Creature.SQuad(m, a, b, apex, apex, n, n, n, n, red, red, red, red);
        }
        Shapes.Cyl(m, apex, apex + Up * 1.1f, 0.07f, 0.05f, steel, 6);
        Vector3 beacon = At(0f, 0f, 14.7f);
        foreach (float dy in new[] { -0.22f, 0.22f }) Shapes.Torus(m, beacon + Up * dy, Up, 0.25f, 0.02f, steel, 12, 4);
        for (int k = 0; k < 4; k++) { float a = k * Mathf.PI / 2f; Vector3 o = (F * Mathf.Cos(a) + Sd * Mathf.Sin(a)) * 0.25f; Shapes.Cyl(m, beacon + o - Up * 0.22f, beacon + o + Up * 0.22f, 0.015f, 0.015f, steel, 4); }
        Shapes.Cyl(m, beacon + Up * 0.22f, beacon + Up * 0.35f, 0.26f, 0.05f, steel, 10);
        Shapes.Cyl(m, At(2.6f, 2.6f, 12.95f), At(2.6f, 2.6f, 15.2f), 0.025f, 0.015f, steel, 5);
        Shapes.Cyl(m, At(2.6f, 2.6f, 14.6f) - F * 0.35f, At(2.6f, 2.6f, 14.6f) + F * 0.35f, 0.015f, 0.015f, steel, 4);
        Wreath(m, At(2.46f, 0f, 10.7f), F, Up, 0.3f, 0.085f, 411);
    }

    // The mine's headframe: a stone foot, four timber legs with iron straps, braced in three storeys and X-braced on
    // three faces, a plank deck with a railing, the sheave wheel on its bearings under a little gabled roof, a rope down
    // to a cage at the foot, a lantern, a wreath
    public static void MineHeadframe(MeshBuilder m, MeshBuilder glow, Func<float, float, float, Vector3> At, Color stone, Color timber, Color iron, Color red)
    {
        Vector3 F = Flat(At(1f, 0f, 0f) - At(0f, 0f, 0f)), Sd = Flat(At(0f, 1f, 0f) - At(0f, 0f, 0f)), Up = Vector3.up;
        Quaternion turn = Quaternion.LookRotation(F, Up);
        float yaw = turn.eulerAngles.y;
        const float C = -1.2f;
        void Box(float f, float s, float y, float sf, float sy, float ss, Color c, float bevel = 0f) => Shapes.Bevel(m, At(f, s, y + sy / 2f), new Vector3(ss, sy, sf), bevel, c, turn);
        Box(C, 0f, -0.4f, 4.4f, 0.6f, 4.4f, S(stone, 0.75f), 0.04f);
        FootStones(m, At, C, 0f, 2.2f, -0.3f, 0.2f, stone, 31);
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
        {
            Box(C + sz * 1.5f, sx * 1.5f, 0.2f, 0.36f, 8.2f, 0.36f, timber, 0.025f);
            foreach (float y in new[] { 1.0f, 3.9f, 6.6f }) Box(C + sz * 1.5f, sx * 1.5f, y, 0.4f, 0.07f, 0.4f, iron);
        }
        foreach (float up in new[] { 2.6f, 5.2f, 8.1f })
            foreach (int sgn in new[] { -1, 1 })
            {
                Box(C + sgn * 1.5f, 0f, up, 0.26f, 0.26f, 3.3f, S(timber, 0.9f), 0.02f);
                Box(C, sgn * 1.5f, up, 3.3f, 0.26f, 0.26f, S(timber, 0.9f), 0.02f);
            }
        float[] lv = { 0.3f, 2.6f, 5.2f, 8.1f };
        foreach (var ((fa, sa), (fb, sb)) in new[] { ((C - 1.5f, 1.5f), (C - 1.5f, -1.5f)), ((C + 1.5f, 1.5f), (C - 1.5f, 1.5f)), ((C + 1.5f, -1.5f), (C - 1.5f, -1.5f)) })
            for (int l = 0; l + 1 < lv.Length; l++)
            {
                Shapes.Beam(m, At(fa, sa, lv[l] + 0.15f), At(fb, sb, lv[l + 1] - 0.05f), (fa == fb ? F : Sd), 0.15f, 0.15f, S(timber, 0.82f));
                Shapes.Beam(m, At(fb, sb, lv[l] + 0.15f), At(fa, sa, lv[l + 1] - 0.05f), (fa == fb ? F : Sd), 0.15f, 0.15f, S(timber, 0.78f));
            }
        Ladder(m, At(C - 1.75f, 0.6f, 0.2f), 8.2f, Sd, S(timber, 0.7f));
        // the deck: planks, a railing
        Box(C, 0f, 8.4f, 4.2f, 0.3f, 4.2f, S(timber, 0.8f));
        for (int k = -9; k <= 9; k++) Box(C + k * 0.22f, 0f, 8.7f, 0.012f, 0.004f, 4.18f, Kit.Dry(S(timber, 0.45f)));
        Railing(m, null, At, C, 0f, 2.0f, 8.7f, 0.95f, S(timber, 0.75f), yaw);
        // the cap's posts and a little gabled roof over the wheel
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) Box(C + sz * 1.3f, sx * 1.3f, 8.7f, 0.2f, 1.7f, 0.2f, timber, 0.015f);
        foreach (int sz in new[] { -1, 1 }) Box(C + sz * 1.3f, 0f, 10.25f, 0.18f, 0.16f, 2.8f, S(timber, 0.85f));
        foreach (int sg in new[] { -1, 1 })
        {
            Vector3 e0 = At(C - 1.75f, sg * 1.75f, 10.38f), e1 = At(C + 1.75f, sg * 1.75f, 10.38f), r0 = At(C - 1.75f, 0f, 11.05f), r1 = At(C + 1.75f, 0f, 11.05f);
            e1.y = e0.y; r0.y = r1.y = e0.y + 0.67f;
            Vector3 n = (Up + Sd * (sg * 0.67f / 1.75f)).normalized, th = -Up * 0.07f;
            Creature.SQuad(m, e0, e1, r1, r0, n, n, n, n, red, red, red, red);
            Color uc = Kit.Dry(S(timber, 0.6f));
            Creature.SQuad(m, e0 + th, e1 + th, r1 + th, r0 + th, -n, -n, -n, -n, uc, uc, uc, uc);
            foreach (Vector3 a in new[] { e0, e1 })
                Shapes.Beam(m, a + th * 0.5f, (a == e0 ? r0 : r1) + th * 0.5f, F, 0.04f, 0.14f, S(timber, 0.7f));
        }
        Vector3 ra = At(C - 1.8f, 0f, 11.06f), rz = At(C + 1.8f, 0f, 11.06f);
        ra.y = rz.y = At(C - 1.75f, 0f, 10.38f).y + 0.68f;
        Shapes.Cyl(m, ra, rz, 0.06f, 0.06f, S(red, 0.8f), 6);
        // the sheave wheel, its axle and bearings, the rope down to the cage
        Vector3 hub = At(C, 0f, 9.55f);
        Shapes.Wheel(m, hub, Sd, 0.8f, 0.2f, iron, S(iron, 1.4f), 8, 24);
        Shapes.Cyl(m, hub - Sd * 0.42f, hub + Sd * 0.42f, 0.05f, 0.05f, iron, 8);
        foreach (int sg in new[] { -1, 1 }) Box(C, sg * 0.38f, 8.7f, 0.4f, 0.82f, 0.16f, S(timber, 0.7f), 0.01f);
        Vector3 ropeTop = hub + F * 0.78f;
        Shapes.Cyl(m, ropeTop, At(C + 0.78f, 0f, 2.05f), 0.025f, 0.025f, Kit.Dry(new Color(0.25f, 0.22f, 0.18f)), 5, false, false);
        {
            Vector3 cg = At(C + 0.78f, 0f, 0.25f);
            Color cc = Kit.Dry(S(iron, 1.3f));
            var pts = new List<Vector3>();
            foreach (int a in new[] { -1, 1 }) foreach (int b2 in new[] { -1, 1 }) pts.Add(cg + F * (a * 0.5f) + Sd * (b2 * 0.6f));
            foreach (Vector3 p in pts) Shapes.Cyl(m, p, p + Up * 1.7f, 0.03f, 0.03f, cc, 4);
            foreach (float y in new[] { 0.02f, 0.9f, 1.7f })
                for (int k = 0; k < 4; k++)
                {
                    Vector3 a = pts[new[] { 0, 1, 3, 2 }[k]], b2 = pts[new[] { 1, 3, 2, 0 }[k]];
                    Shapes.Cyl(m, a + Up * y, b2 + Up * y, 0.025f, 0.025f, cc, 4, false, false);
                }
            Shapes.Bevel(m, cg + Up * 1.75f, new Vector3(1.3f, 0.06f, 1.1f), 0f, S(red, 0.8f), turn);
            Shapes.Bevel(m, cg + Up * 0.02f, new Vector3(1.2f, 0.04f, 1.0f), 0f, Kit.Dry(S(timber, 0.7f)), turn);
            Shapes.Cyl(m, cg + Up * 1.78f, cg + Up * 1.95f, 0.04f, 0.04f, cc, 5);
        }
        // a lantern on the deck's front post, a wreath on the front braces
        Vector3 lamp = At(C + 2.15f, 1.5f, 9.95f);
        Shapes.Cyl(m, lamp + Up * 0.12f, lamp + Up * 0.22f, 0.12f, 0.02f, iron, 8, true, false);
        Shapes.Cyl(m, lamp - Up * 0.12f, lamp - Up * 0.1f, 0.09f, 0.09f, iron, 8);
        Kit.AddGlow(glow, lamp, new Vector3(0.13f, 0.2f, 0.13f), yaw, new Color(1f, 0.78f, 0.42f), 0.4f);
        Wreath(m, At(C + 1.68f, 0f, 6.2f), F, Up, 0.45f, 0.12f, 312);
    }

    // The railway's water tower: a stone foot, four timber legs braced in storeys and tied across with iron rods, a deck
    // with a railing, a tank of staves bound with hoops, a conical roof with ribs, a finial and lights round its eave, a
    // swinging spout with its counterweight, ladders, a wreath on the tank
    public static void WaterTower(MeshBuilder m, MeshBuilder glow, Func<float, float, float, Vector3> At, Color stone, Color timber, Color iron, Color red)
    {
        Vector3 F = Flat(At(1f, 0f, 0f) - At(0f, 0f, 0f)), Sd = Flat(At(0f, 1f, 0f) - At(0f, 0f, 0f)), Up = Vector3.up;
        Quaternion turn = Quaternion.LookRotation(F, Up);
        float yaw = turn.eulerAngles.y;
        void Box(float f, float s, float y, float sf, float sy, float ss, Color c, float bevel = 0f) => Shapes.Bevel(m, At(f, s, y + sy / 2f), new Vector3(ss, sy, sf), bevel, c, turn);
        Box(0f, 0f, -0.4f, 5f, 0.8f, 5f, S(stone, 0.75f), 0.04f);
        FootStones(m, At, 0f, 0f, 2.5f, -0.3f, 0.4f, stone, 51);
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) Box(sz * 1.8f, sx * 1.8f, 0.4f, 0.4f, 7f, 0.4f, timber, 0.025f);
        foreach (float up in new[] { 2.4f, 4.8f })
            foreach (int sgn in new[] { -1, 1 })
            {
                Box(sgn * 1.8f, 0f, up, 0.25f, 0.25f, 3.8f, S(timber, 0.9f), 0.02f);
                Box(0f, sgn * 1.8f, up, 3.8f, 0.25f, 0.25f, S(timber, 0.9f), 0.02f);
            }
        float[] lv = { 0.5f, 2.4f, 4.8f, 7.2f };
        foreach (var ((fa, sa), (fb, sb)) in new[] { ((1.8f, 1.8f), (1.8f, -1.8f)), ((1.8f, -1.8f), (-1.8f, -1.8f)), ((-1.8f, -1.8f), (-1.8f, 1.8f)), ((-1.8f, 1.8f), (1.8f, 1.8f)) })
            for (int l = 0; l + 1 < lv.Length; l++)
            {
                Shapes.Cyl(m, At(fa, sa, lv[l]), At(fb, sb, lv[l + 1]), 0.025f, 0.025f, iron, 5, false, false);
                Shapes.Cyl(m, At(fb, sb, lv[l]), At(fa, sa, lv[l + 1]), 0.025f, 0.025f, iron, 5, false, false);
            }
        Ladder(m, At(-2.05f, 0f, 0.4f), 6.9f, Sd, S(timber, 0.7f));
        Box(0f, 0f, 7.2f, 5.6f, 0.3f, 5.6f, S(timber, 0.8f), 0.02f);
        Railing(m, null, At, 0f, 0f, 2.75f, 7.5f, 0.9f, S(timber, 0.75f), yaw);
        // the tank: staves, hoops, a rim
        Vector3 tc = At(0f, 0f, 7.5f);
        const int Staves = 40;
        for (int k = 0; k < Staves; k++)
        {
            float a0 = 2f * Mathf.PI * k / Staves, a1 = 2f * Mathf.PI * (k + 1) / Staves;
            Vector3 d0 = F * Mathf.Cos(a0) + Sd * Mathf.Sin(a0), d1 = F * Mathf.Cos(a1) + Sd * Mathf.Sin(a1);
            Color c = S(timber, 1.05f + 0.1f * (((k * 7) % 5) / 4f) - 0.05f);
            Creature.SQuad(m, tc + d0 * 2.7f, tc + d1 * 2.7f, tc + d1 * 2.7f + Up * 3.6f, tc + d0 * 2.7f + Up * 3.6f, d0, d1, d1, d0, c, c, c, c);
        }
        foreach (float y in new[] { 0.35f, 1.25f, 2.2f, 3.1f }) Shapes.Torus(m, tc + Up * y, Up, 2.73f, 0.045f, iron, 40, 4);
        Shapes.Torus(m, tc + Up * 3.6f, Up, 2.7f, 0.06f, S(timber, 0.8f), 40, 4);
        // the roof: a cone curving out to its eave, ribs, a lip, lights round it, a finial under the star
        Vector3 rb = tc + Up * 3.6f;
        Vector3 RoofP(float u, float v) { float a = 2f * Mathf.PI * v; Vector3 d = F * Mathf.Cos(a) + Sd * Mathf.Sin(a); return rb + d * (3.05f * (1f - u)) + Up * (2.3f * Mathf.Pow(u, 0.8f)); }
        Shapes.Surface(m, RoofP, 4, 40, (u, v) => red, (u, v) => rb - Up * 1f);
        Shapes.Surface(m, (u, v) => RoofP(0f, v) + (rb - RoofP(0f, v)) * (u * 0.12f), 1, 40, (u, v) => Kit.Dry(S(red, 0.5f)), (u, v) => rb + Up * 5f);
        for (int k = 0; k < 12; k++)
        {
            float v = k / 12f;
            var line = new Vector3[5]; var rr = new float[5];
            for (int i = 0; i < 5; i++) { line[i] = RoofP(i / 4.5f, v) + (RoofP(i / 4.5f, v) - rb).normalized * 0.02f; rr[i] = 0.04f; }
            Creature.Tube(m, line, rr, t => S(red, 0.75f), 4);
        }
        Shapes.Torus(m, rb, Up, 3.05f, 0.06f, S(red, 0.7f), 40, 4);
        Color[] bulbs = { new Color(1f, 0.25f, 0.2f), new Color(0.3f, 1f, 0.4f), new Color(1f, 0.8f, 0.3f), new Color(0.4f, 0.6f, 1f) };
        for (int k = 0; k < 32; k++)
        {
            float a = 2f * Mathf.PI * k / 32f;
            Kit.AddGlow(glow, rb + (F * Mathf.Cos(a) + Sd * Mathf.Sin(a)) * 3.02f - Up * 0.1f, new Vector3(0.08f, 0.1f, 0.08f), yaw, bulbs[k % 4], (k * 0.37f) % 1f);
        }
        Shapes.Cyl(m, rb + Up * 2.25f, rb + Up * 2.6f, 0.08f, 0.05f, iron, 8);
        Shapes.Ball(m, rb + Up * 2.65f, 0.1f, new Color(0.95f, 0.75f, 0.2f), 8, 4);
        // the spout towards the track, swung out, with its counterweight, and a ladder up the tank
        Vector3 s0 = tc + Up * 0.95f - F * 2.62f, s1 = At(-3.9f, 0f, 8.1f);
        Shapes.Cyl(m, s0, s1, 0.2f, 0.2f, iron, 10);
        Shapes.Cyl(m, s1, s1 + (s1 - s0).normalized * 0.35f - Up * 0.15f, 0.2f, 0.25f, Kit.Dry(new Color(0.18f, 0.18f, 0.16f)), 10);
        Vector3 pivot = Vector3.Lerp(s0, s1, 0.35f);
        Shapes.Cyl(m, pivot, pivot + Up * 1.3f + F * 0.3f, 0.03f, 0.03f, iron, 5);
        Shapes.Ball(m, pivot + Up * 1.35f + F * 0.31f, 0.16f, iron, 8, 4);
        Shapes.Cyl(m, Vector3.Lerp(s0, s1, 0.9f), At(-2.75f, 0.3f, 7.5f), 0.012f, 0.012f, iron, 4, false, false);
        Ladder(m, tc - Sd * 2.78f + F * 0.6f, 3.6f, F, iron);
        Wreath(m, tc + F * 2.84f + Up * 1.65f, F, Up, 0.6f, 0.16f, 512);
    }

    // The summit's pavilion: eight columns striped like candy canes with gilded bases and capitals, a curved roof in
    // red panels with gold ribs, a scalloped gold valance and lights round its eave, a gilded ball at its top
    public static void Pavilion(MeshBuilder m, MeshBuilder glow, Func<float, float, float, Vector3> Here, int pillars, float ring, float eave, float apex, float overhang)
    {
        Vector3 Up = Vector3.up, o = Here(0f, 0f, 0f);
        Color white = new Color(0.94f, 0.92f, 0.86f), red = new Color(0.72f, 0.08f, 0.08f), gold = new Color(1f, 0.78f, 0.2f);
        for (int i = 0; i < pillars; i++)
        {
            float a = 2f * Mathf.PI * (i + 0.5f) / pillars;
            Vector3 pc = Here(Mathf.Cos(a) * ring, Mathf.Sin(a) * ring, 0f);
            Shapes.Cyl(m, pc, pc + Up * 0.22f, 0.32f, 0.3f, gold, 16);
            Shapes.Torus(m, pc + Up * 0.26f, Up, 0.24f, 0.05f, gold, 16, 5);
            Shapes.Surface(m, (u, v) => pc + Up * Mathf.Lerp(0.3f, eave - 0.55f, u) + new Vector3(Mathf.Cos(v * 2f * Mathf.PI), 0f, Mathf.Sin(v * 2f * Mathf.PI)) * 0.2f,
                18, 14, (u, v) => Mathf.Repeat(v + u * (eave - 0.85f) * 0.45f, 0.5f) < 0.16f ? red : white, (u, v) => pc + Up * Mathf.Lerp(0.3f, eave - 0.55f, u));
            Shapes.Cyl(m, pc + Up * (eave - 0.55f), pc + Up * (eave - 0.42f), 0.2f, 0.32f, gold, 16);
            Shapes.Bevel(m, pc + Up * (eave - 0.21f), new Vector3(0.62f, 0.42f, 0.62f), 0.04f, gold, Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f));
        }
        // the roof: curving up from its eave (overhanging the columns) to the top
        float rr = ring + overhang;
        Vector3 RoofP(float u, float v) { float a = 2f * Mathf.PI * v; return o + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (rr * (1f - u)) + Up * (eave + (apex - eave) * Mathf.Pow(u, 1.1f)); }
        const int Panels = 24;
        for (int k = 0; k < Panels; k++)
        {
            float v0 = (float)k / Panels, v1 = (k + 1f) / Panels;
            Color c = k % 2 == 0 ? red : S(red, 0.88f);
            Shapes.Surface(m, (u, v) => RoofP(u, Mathf.Lerp(v0, v1, v)), 8, 1, (u, v) => c, (u, v) => o + Up * eave);
            Shapes.Surface(m, (u, v) => RoofP(u, Mathf.Lerp(v0, v1, v)) - Up * 0.08f, 8, 1, (u, v) => Kit.Dry(S(red, 0.45f)), (u, v) => o + Up * (apex + 5f));
            var line = new Vector3[9]; var radii = new float[9];
            for (int i = 0; i < 9; i++) { float u = i / 8.4f; line[i] = RoofP(u, v0) + (RoofP(u, v0) - (o + Up * eave)).normalized * 0.03f; radii[i] = 0.045f; }
            Creature.Tube(m, line, radii, t => gold, 4);
        }
        Shapes.Torus(m, o + Up * eave, Up, rr, 0.07f, gold, 48, 5);
        Shapes.Surface(m, (u, v) => o + new Vector3(Mathf.Cos(v * 2f * Mathf.PI), 0f, Mathf.Sin(v * 2f * Mathf.PI)) * Mathf.Lerp(rr, ring * 0.92f, u) + Up * Mathf.Lerp(eave - 0.08f, eave - 0.35f, u),
            1, 48, (u, v) => Kit.Dry(gold), (u, v) => o + Up * (eave + 5f));
        // the valance: gold scallops hanging under the eave, and lights between them
        Color[] bulbs = { new Color(1f, 0.25f, 0.2f), new Color(0.3f, 1f, 0.4f), new Color(1f, 0.8f, 0.3f), new Color(0.4f, 0.6f, 1f) };
        const int Scallops = 40;
        for (int k = 0; k < Scallops; k++)
        {
            float a0 = 2f * Mathf.PI * k / Scallops, a1 = 2f * Mathf.PI * (k + 1) / Scallops, am = (a0 + a1) / 2f;
            Vector3 p0 = o + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * (rr + 0.02f) + Up * (eave - 0.02f);
            Vector3 p1 = o + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * (rr + 0.02f) + Up * (eave - 0.02f);
            Vector3 pm = o + new Vector3(Mathf.Cos(am), 0f, Mathf.Sin(am)) * (rr + 0.02f) + Up * (eave - 0.3f);
            Vector3 n = new Vector3(Mathf.Cos(am), 0f, Mathf.Sin(am));
            Vector3 q0 = Vector3.Lerp(p0, pm, 0.6f) - Up * 0.06f, q1 = Vector3.Lerp(p1, pm, 0.6f) - Up * 0.06f;
            Creature.SQuad(m, p0, p1, q1, q0, n, n, n, n, gold, gold, gold, gold);
            Creature.SQuad(m, q0, q1, pm, pm, n, n, n, n, gold, gold, gold, gold);
            Creature.SQuad(m, p0, q0, q1, p1, -n, -n, -n, -n, Kit.Dry(gold), Kit.Dry(gold), Kit.Dry(gold), Kit.Dry(gold));
            Kit.AddGlow(glow, p0 + n * 0.06f - Up * 0.06f, new Vector3(0.1f, 0.12f, 0.1f), 0f, bulbs[k % 4], (k * 0.37f) % 1f);
        }
        Shapes.Ball(m, o + Up * (apex + 0.05f), 0.28f, gold, 12, 6);
    }
}
