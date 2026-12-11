// The gear players carry, drawn in detail (2026-12-11, the last of the models' upgrade): skis, a snowboard, the hookshot,
// a disc golf basket and disc. Each keeps the old model's size, pivot and facing (the old: blocks), so stands, hands and
// the drivers that place them are as they were.
using System;
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public static class ItemModels
{
    static Color S(Color c, float k) => Shapes.Shade(c, k);
    static readonly Color Black = new Color(0.08f, 0.08f, 0.09f), Grey = new Color(0.42f, 0.43f, 0.46f), Steel = new Color(0.62f, 0.64f, 0.68f);

    // a plank lying along +z from z0 to z1, its middle line at height 'midY', half as wide as halfW(u) and as thick as
    // 2 x halfT, lifted by lift(u) (u 0 at z0, 1 at z1): its top in the given colours (by u and across, -1..1), its sole
    // black, its edges steel
    static void Plank(MeshBuilder mb, float x, float z0, float z1, float midY, Func<float, float> halfW, float halfT, Func<float, float> lift, Func<float, float, Color> top)
    {
        Vector3 C(float u) => new Vector3(x, midY + lift(u), Mathf.Lerp(z0, z1, u));
        Vector3 Section(float u, float v, out Color col)
        {
            float a = v * 2f * Mathf.PI, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
            float sx = Mathf.Sign(cs) * Mathf.Pow(Mathf.Abs(cs), 0.25f), sy = Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), 0.25f);
            col = sn > 0.35f ? top(u, sx) : sn < -0.35f ? Black : Steel;
            // the plank's own slope (turned tips): the section stands square to it
            Vector3 t = (C(Mathf.Min(1f, u + 0.01f)) - C(Mathf.Max(0f, u - 0.01f))).normalized;
            Vector3 up = Vector3.Cross(t, Vector3.right).normalized; if (up.y < 0f) up = -up;
            return C(u) + Vector3.right * (sx * halfW(u)) + up * (sy * halfT);
        }
        Shapes.Surface(mb, (u, v) => Section(u, v, out _), 28, 16, (u, v) => { Section(u, v, out Color c); return c; }, (u, v) => C(u));
        foreach (float u in new[] { 0f, 1f })      // the ends closed
        {
            var rim = new Vector3[16];
            for (int k = 0; k < 16; k++) rim[k] = Section(u, k / 16f, out _);
            Vector3 mid = C(u), n = (C(u) - C(u == 0f ? 0.02f : 0.98f)).normalized;
            for (int k = 0; k < 16; k++)
            {
                Vector3 p0 = rim[k], p1 = rim[(k + 1) % 16];
                if (Vector3.Dot(Vector3.Cross(p1 - mid, p0 - mid), n) >= 0f) mb.Tri(mid, p1, p0, Steel); else mb.Tri(mid, p0, p1, Steel);
            }
        }
    }

    // A pair of skis lying flat, tips towards +z (as the old: x -0.09 and 0.09, 0.085 wide, from z -0.8 to the tips at
    // 0.91, the soles at y 0, the bindings at z -0.1 about 0.07 high)
    public static Mesh Skis(Color colour)
    {
        var mb = new MeshBuilder();
        foreach (float x in new[] { -0.09f, 0.09f })
        {
            Plank(mb, x, -0.8f, 0.91f, 0.009f,
                u => 0.0425f * (1f - 0.14f * Mathf.Sin(Mathf.Clamp01((u - 0.05f) / 0.85f) * Mathf.PI)) * (u > 0.95f ? Mathf.Sqrt(Mathf.Max(0.05f, 1f - Mathf.Pow((u - 0.95f) / 0.05f, 2f))) : 1f) * (u < 0.02f ? 0.8f + 10f * u : 1f),
                0.009f,
                u => 0.045f * Mathf.Pow(Mathf.Clamp01((u - 0.86f) / 0.14f), 2f) + 0.012f * Mathf.Pow(Mathf.Clamp01((0.05f - u) / 0.05f), 2f),
                (u, s) => Mathf.Abs(s) < 0.22f && u > 0.12f && u < 0.85f ? new Color(0.95f, 0.95f, 0.93f) : u > 0.88f ? S(colour, 0.75f) : colour);
            // the binding: a toe piece and a heel piece on a plate, the heel's lever red, brake arms either side
            Shapes.Bevel(mb, new Vector3(x, 0.022f, -0.1f), new Vector3(0.05f, 0.008f, 0.3f), 0.002f, Grey, Quaternion.identity);
            Shapes.Bevel(mb, new Vector3(x, 0.042f, 0.02f), new Vector3(0.062f, 0.04f, 0.075f), 0.01f, Black, Quaternion.identity);
            Shapes.Bevel(mb, new Vector3(x, 0.052f, 0.045f), new Vector3(0.05f, 0.02f, 0.03f), 0.006f, Grey, Quaternion.identity);
            Shapes.Bevel(mb, new Vector3(x, 0.048f, -0.23f), new Vector3(0.066f, 0.052f, 0.09f), 0.012f, Black, Quaternion.identity);
            Shapes.Beam(mb, new Vector3(x, 0.07f, -0.26f), new Vector3(x, 0.082f, -0.31f), Vector3.right, 0.03f, 0.012f, new Color(0.85f, 0.12f, 0.1f));
            foreach (int s in new[] { -1, 1 })
                Shapes.Beam(mb, new Vector3(x + s * 0.036f, 0.03f, -0.2f), new Vector3(x + s * 0.05f, 0.012f, -0.27f), Vector3.up, 0.008f, 0.008f, Grey);
        }
        return mb.ToMesh();
    }

    // A snowboard lying flat, nose towards +z (as the old: 0.27 wide, to z -0.79 and 0.79 with both ends turned up, the
    // sole at y 0, the bindings at z -0.26 and 0.26), with highbacks and straps
    public static Mesh Board(Color colour)
    {
        var mb = new MeshBuilder();
        Plank(mb, 0f, -0.79f, 0.79f, 0.01f,
            u => 0.135f * (1f - 0.1f * Mathf.Sin(Mathf.Clamp01((u - 0.12f) / 0.76f) * Mathf.PI)) * Mathf.Sqrt(Mathf.Max(0.08f, 1f - Mathf.Pow(Mathf.Max(0f, Mathf.Abs(u - 0.5f) - 0.42f) / 0.08f, 2f))),
            0.01f,
            u => 0.05f * Mathf.Pow(Mathf.Clamp01((Mathf.Abs(u - 0.5f) - 0.36f) / 0.14f), 2f),
            (u, s) => Mathf.Abs(Mathf.Sin(u * 18f + s * 2f)) < 0.25f ? S(colour, 0.7f) : Mathf.Abs(u - 0.5f) < 0.05f ? new Color(0.95f, 0.95f, 0.93f) : colour);
        foreach (float z in new[] { -0.26f, 0.26f })
        {
            Shapes.Cyl(mb, new Vector3(0f, 0.02f, z), new Vector3(0f, 0.034f, z), 0.085f, 0.085f, Black, 16);
            Shapes.Bevel(mb, new Vector3(0f, 0.04f, z), new Vector3(0.2f, 0.012f, 0.13f), 0.004f, Grey, Quaternion.identity);
            // the highback on the heel's edge, and two straps over the boot's place
            Shapes.Bevel(mb, new Vector3(-0.1f, 0.12f, z), new Vector3(0.014f, 0.16f, 0.14f), 0.006f, Black, Quaternion.Euler(0f, 0f, -12f));
            foreach (float x in new[] { -0.02f, 0.07f })
            {
                Shapes.Torus(mb, new Vector3(x, 0.04f, z), Vector3.right, 0.065f, 0.012f, x < 0f ? Black : S(colour, 0.6f), 12, 4, 0f, Mathf.PI);
                Shapes.Bevel(mb, new Vector3(x, 0.105f, z + 0.02f), new Vector3(0.03f, 0.012f, 0.025f), 0.003f, Steel, Quaternion.identity);
            }
        }
        return mb.ToMesh();
    }

    // The hookshot (+z forward; held a third of a metre before the eyes): a steel barrel with cooling rings, a brass
    // collar and butt, a wooden grip with a trigger and its guard, a reel of line on top, a flared emitter with its lens,
    // and a three-pronged claw round the muzzle. About 0.45 m long, as the old.
    public static Mesh Hookshot()
    {
        var mb = new MeshBuilder();
        Color steel = new Color(0.33f, 0.35f, 0.4f), bright = new Color(0.72f, 0.75f, 0.8f), brass = new Color(0.66f, 0.48f, 0.15f), wood = new Color(0.42f, 0.27f, 0.15f);
        Vector3 F = Vector3.forward;
        Vector3 axis = new Vector3(0f, -0.035f, 0f);
        Shapes.Cyl(mb, axis + F * -0.03f, axis + F * 0.25f, 0.036f, 0.034f, steel, 14);
        foreach (float z in new[] { 0.04f, 0.075f, 0.11f, 0.145f })
            Shapes.Torus(mb, axis + F * z, F, 0.037f, 0.006f, bright, 14, 5);
        Shapes.Cyl(mb, axis + F * 0.175f, axis + F * 0.225f, 0.048f, 0.048f, brass, 14);
        Shapes.Cyl(mb, axis + F * -0.045f, axis + F * -0.015f, 0.046f, 0.042f, brass, 14);
        Shapes.Ball(mb, axis + F * -0.05f, 0.03f, brass, 10, 6);
        // the grip, its trigger and guard
        Shapes.Bevel(mb, new Vector3(0f, -0.155f, 0.025f), new Vector3(0.045f, 0.14f, 0.055f), 0.015f, wood, Quaternion.Euler(-14f, 0f, 0f));
        Shapes.Torus(mb, new Vector3(0f, -0.085f, 0.075f), Vector3.right, 0.028f, 0.005f, brass, 12, 4, Mathf.PI * 0.5f, Mathf.PI * 1.5f);
        Shapes.Bevel(mb, new Vector3(0f, -0.08f, 0.07f), new Vector3(0.008f, 0.03f, 0.008f), 0.002f, bright, Quaternion.Euler(20f, 0f, 0f));
        // the reel on top: a spool across the barrel, wound with line, on two cheeks
        Vector3 reel = new Vector3(0f, 0.035f, 0.08f);
        Shapes.Cyl(mb, reel + Vector3.left * 0.022f, reel + Vector3.right * 0.022f, 0.04f, 0.04f, new Color(0.85f, 0.8f, 0.68f), 16);
        foreach (int s in new[] { -1, 1 }) Shapes.Cyl(mb, reel + Vector3.right * (s * 0.022f), reel + Vector3.right * (s * 0.03f), 0.056f, 0.056f, brass, 18);
        Shapes.Beam(mb, reel + Vector3.down * 0.03f, axis + F * 0.08f + Vector3.up * 0.03f, Vector3.forward, 0.02f, 0.02f, steel);
        // the emitter, its lens, the claw
        Shapes.Cyl(mb, axis + F * 0.25f, axis + F * 0.3f, 0.04f, 0.05f, brass, 16);
        Shapes.Disc(mb, axis + F * 0.302f, F, 0.032f, new Color(0.6f, 0.92f, 1f), 16);
        Shapes.Torus(mb, axis + F * 0.3f, F, 0.042f, 0.006f, bright, 16, 4);
        for (int k = 0; k < 3; k++)
        {
            float a = k * 2f * Mathf.PI / 3f + Mathf.PI / 2f;
            Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            var pts = new[] { axis + F * 0.28f + d * 0.046f, axis + F * 0.32f + d * 0.06f, axis + F * 0.355f + d * 0.05f, axis + F * 0.375f + d * 0.025f };
            Creature.Tube(mb, pts, new[] { 0.008f, 0.007f, 0.006f, 0.003f }, t => bright, 6);
        }
        return mb.ToMesh();
    }

    // A disc golf basket, its foot at the origin, 1.45 m tall (as the old): a weighted foot, a pole, a tray with a wire
    // wall, chains hanging inside a yellow top band
    public static Mesh Basket()
    {
        var mb = new MeshBuilder();
        Color steel = new Color(0.62f, 0.64f, 0.68f), chain = new Color(0.75f, 0.76f, 0.78f), yellow = new Color(0.95f, 0.8f, 0.15f);
        Shapes.Cyl(mb, Vector3.zero, Vector3.up * 0.06f, 0.32f, 0.3f, S(steel, 0.7f), 24);
        Shapes.Cyl(mb, Vector3.up * 0.06f, Vector3.up * 1.42f, 0.024f, 0.024f, steel, 10);
        Shapes.Cyl(mb, Vector3.up * 0.55f, Vector3.up * 0.58f, 0.34f, 0.34f, S(steel, 0.85f), 28);
        Shapes.Torus(mb, Vector3.up * 0.58f, Vector3.up, 0.34f, 0.008f, steel, 32, 4);
        Shapes.Torus(mb, Vector3.up * 0.79f, Vector3.up, 0.34f, 0.008f, steel, 32, 4);
        for (int k = 0; k < 24; k++)
        {
            float a = 2f * Mathf.PI * k / 24f;
            Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Shapes.Cyl(mb, Vector3.up * 0.58f + d * 0.34f, Vector3.up * 0.79f + d * 0.34f, 0.004f, 0.004f, steel, 4, false, false);
        }
        // the chains: from the band down to the pole, in links
        for (int k = 0; k < 12; k++)
        {
            float a = 2f * Mathf.PI * (k + 0.5f) / 12f;
            Vector3 top = new Vector3(Mathf.Cos(a) * 0.28f, 1.28f, Mathf.Sin(a) * 0.28f), foot = new Vector3(Mathf.Cos(a) * 0.04f, 0.8f, Mathf.Sin(a) * 0.04f);
            for (float t = 0f; t < 1f; t += 0.08f)
            {
                Vector3 p = Vector3.Lerp(top, foot, t) + Vector3.down * (0.04f * Mathf.Sin(t * Mathf.PI));
                Shapes.Torus(mb, p, (k + Mathf.RoundToInt(t * 12f)) % 2 == 0 ? Vector3.right : Vector3.forward, 0.012f, 0.0035f, chain, 6, 3);
            }
        }
        Shapes.Cyl(mb, Vector3.up * 1.26f, Vector3.up * 1.34f, 0.3f, 0.3f, yellow, 28, false, false);
        Shapes.Torus(mb, Vector3.up * 1.26f, Vector3.up, 0.3f, 0.01f, S(yellow, 0.85f), 28, 4);
        Shapes.Torus(mb, Vector3.up * 1.34f, Vector3.up, 0.3f, 0.01f, S(yellow, 0.85f), 28, 4);
        Shapes.Ball(mb, Vector3.up * 1.43f, 0.045f, yellow, 10, 6);
        return mb.ToMesh();
    }

    // A golf disc lying flat, 0.22 m across, its underside at y 0: a rounded rim and a low dome with a stamp
    public static Mesh Disc(Color colour)
    {
        var mb = new MeshBuilder();
        Shapes.Torus(mb, Vector3.up * 0.012f, Vector3.up, 0.098f, 0.012f, S(colour, 0.85f), 28, 8);
        Shapes.Cyl(mb, Vector3.up * 0.012f, Vector3.up * 0.022f, 0.1f, 0.085f, colour, 28, false, false);
        Shapes.Disc(mb, Vector3.up * 0.022f, Vector3.up, 0.085f, colour, 28);
        Shapes.Disc(mb, Vector3.up * 0.0225f, Vector3.up, 0.045f, new Color(0.95f, 0.95f, 0.93f), 20);
        Shapes.Disc(mb, Vector3.up * 0.003f, Vector3.down, 0.098f, S(colour, 0.6f), 28);
        return mb.ToMesh();
    }
}
