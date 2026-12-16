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

    // ---- worn gear (2026-12-16; the user, of the trailer: "objects were not placed on the players body correctly"): the
    // skis and the board as they are worn, with the boots the wearer stands in, and a pair of poles. Until then the worn pair
    // was two plain planks under the player's middle with the feet beside them. Winter Walk (GearFit.cs) sets the wearer's
    // feet into the boots and the poles into the hands ----

    public static readonly Color[] SkiColours = { new Color(0.85f, 0.12f, 0.1f), new Color(0.95f, 0.75f, 0.1f), new Color(0.15f, 0.6f, 0.3f) };
    public static readonly Color[] BoardColours = { new Color(0.1f, 0.45f, 0.8f), new Color(0.6f, 0.2f, 0.7f) };
    public const float WornSole = 0.045f;      // the foot's bone (the heel, at the boot's sole) is this far above the snow

    // A boot round a player's foot, the foot's bone (its heel) at 'heel', the toe along q's +z: the game's foot is 0.22 m
    // long from 0.047 behind its bone and 0.093 wide, and the leg comes straight down on the bone
    static void Boot(MeshBuilder mb, Vector3 heel, Quaternion q, Color shell, Color trim)
    {
        Vector3 P(float x, float y, float z) => heel + q * new Vector3(x, y, z);
        // the sole and the lower shell: a rounded loaf round the foot
        Shapes.Bevel(mb, P(0f, 0.006f, 0.062f), new Vector3(0.108f, 0.02f, 0.262f), 0.006f, Black, q);
        Shapes.Surface(mb, (u, v) =>
        {
            float a = v * 2f * Mathf.PI, z = Mathf.Lerp(-0.062f, 0.19f, u);
            float end = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 5f)));
            float w = 0.054f * end * (1f - 0.12f * u), h = (0.062f - 0.026f * Mathf.SmoothStep(0.35f, 1f, u)) * Mathf.Max(0.25f, end);
            Vector2 c = Shapes.Super(a, 2.8f);
            return P(c.x * w, 0.014f + h * 0.5f + c.y * h * 0.5f, z);
        }, 14, 16, (u, v) => u > 0.8f ? S(shell, 0.8f) : shell, (u, v) => P(0f, 0.04f, Mathf.Lerp(-0.05f, 0.17f, u)));
        // the cuff round the ankle and shin, leaning forward a little, its top padded
        Vector3 c0 = P(0f, 0.045f, -0.004f), c1 = P(0f, 0.185f, 0.012f);
        Shapes.Cyl(mb, c0, c1, 0.057f, 0.052f, shell, 14, false, true, Black);
        Shapes.Torus(mb, c1, c1 - c0, 0.046f, 0.011f, Black, 14, 5);
        Shapes.Torus(mb, Vector3.Lerp(c0, c1, 0.42f), c1 - c0, 0.0545f, 0.006f, trim, 14, 4);
        // four buckles up the front: a strap across and a steel clip on the outer side
        foreach (var (y, z, w) in new[] { (0.055f, 0.118f, 0.084f), (0.07f, 0.07f, 0.094f) })
        {
            Shapes.Bevel(mb, P(0f, y, z), new Vector3(w, 0.008f, 0.02f), 0.003f, trim, q);
            Shapes.Bevel(mb, P(0.03f, y + 0.005f, z), new Vector3(0.028f, 0.007f, 0.013f), 0.002f, Steel, q);
        }
        foreach (float t in new[] { 0.3f, 0.68f })
        {
            Vector3 m = Vector3.Lerp(c0, c1, t);
            Shapes.Bevel(mb, m + q * new Vector3(0f, 0f, 0.056f), new Vector3(0.05f, 0.014f, 0.008f), 0.002f, trim, q);
            Shapes.Bevel(mb, m + q * new Vector3(0.016f, 0f, 0.061f), new Vector3(0.024f, 0.011f, 0.008f), 0.002f, Steel, q);
        }
    }

    // One worn ski with its boot: the foot's bone at the origin, the tip towards +z, the sole WornSole below
    public static Mesh WornSki(Color colour)
    {
        var mb = new MeshBuilder();
        const float T = -WornSole + 0.009f;
        Plank(mb, 0f, -0.6f, 0.86f, T,
            u => 0.0425f * (1f - 0.14f * Mathf.Sin(Mathf.Clamp01((u - 0.05f) / 0.85f) * Mathf.PI)) * (u > 0.95f ? Mathf.Sqrt(Mathf.Max(0.05f, 1f - Mathf.Pow((u - 0.95f) / 0.05f, 2f))) : 1f) * (u < 0.02f ? 0.8f + 10f * u : 1f),
            0.009f,
            u => 0.075f * Mathf.Pow(Mathf.Clamp01((u - 0.84f) / 0.16f), 2f) + 0.012f * Mathf.Pow(Mathf.Clamp01((0.05f - u) / 0.05f), 2f),
            (u, s) => Mathf.Abs(s) < 0.22f && u > 0.12f && u < 0.85f ? new Color(0.95f, 0.95f, 0.93f) : u > 0.88f ? S(colour, 0.75f) : colour);
        // the binding: its plate, the toe piece ahead of the boot, the heel piece behind it with its red lever
        float top = T + 0.009f;
        Shapes.Bevel(mb, new Vector3(0f, top + 0.007f, 0.06f), new Vector3(0.056f, 0.014f, 0.36f), 0.003f, Grey, Quaternion.identity);
        Shapes.Bevel(mb, new Vector3(0f, top + 0.026f, 0.215f), new Vector3(0.066f, 0.036f, 0.05f), 0.01f, Black, Quaternion.identity);
        Shapes.Bevel(mb, new Vector3(0f, top + 0.028f, -0.095f), new Vector3(0.068f, 0.044f, 0.06f), 0.01f, Black, Quaternion.identity);
        Shapes.Beam(mb, new Vector3(0f, top + 0.05f, -0.115f), new Vector3(0f, top + 0.064f, -0.165f), Vector3.right, 0.03f, 0.012f, new Color(0.85f, 0.12f, 0.1f));
        Boot(mb, Vector3.zero, Quaternion.identity, new Color(0.2f, 0.21f, 0.24f), S(colour, 0.95f));
        return mb.ToMesh();
    }

    // The worn board: its middle on the snow at the origin, the nose towards +z; a boot in each binding, the left one ahead,
    // both turned towards the toe side. Where the feet go is BoardFoot (x right, y up, z ahead, yaw in degrees)
    public static readonly Vector4[] BoardFoot = { new Vector4(-0.045f, WornSole + 0.005f, 0.2f, 42f), new Vector4(-0.05f, WornSole + 0.005f, -0.27f, 62f) };      // left, right
    public static Mesh WornBoard(Color colour)
    {
        var mb = new MeshBuilder();
        Plank(mb, 0f, -0.72f, 0.72f, 0.01f,
            u => 0.135f * (1f - 0.1f * Mathf.Sin(Mathf.Clamp01((u - 0.12f) / 0.76f) * Mathf.PI)) * Mathf.Sqrt(Mathf.Max(0.08f, 1f - Mathf.Pow(Mathf.Max(0f, Mathf.Abs(u - 0.5f) - 0.42f) / 0.08f, 2f))),
            0.01f,
            u => 0.07f * Mathf.Pow(Mathf.Clamp01((Mathf.Abs(u - 0.5f) - 0.36f) / 0.14f), 2f),
            (u, s) => Mathf.Abs(Mathf.Sin(u * 18f + s * 2f)) < 0.25f ? S(colour, 0.7f) : Mathf.Abs(u - 0.5f) < 0.05f ? new Color(0.95f, 0.95f, 0.93f) : colour);
        foreach (Vector4 f in BoardFoot)
        {
            Quaternion q = Quaternion.Euler(0f, f.w, 0f);
            Vector3 heel = new Vector3(f.x, f.y, f.z), mid = heel + q * new Vector3(0f, 0f, 0.062f);
            Shapes.Cyl(mb, new Vector3(mid.x, 0.02f, mid.z), new Vector3(mid.x, 0.032f, mid.z), 0.08f, 0.08f, Black, 16);
            Shapes.Bevel(mb, new Vector3(mid.x, 0.037f, mid.z), new Vector3(0.12f, 0.012f, 0.24f), 0.004f, Grey, q);
            // the highback behind the heel, and two straps over the boot
            Shapes.Bevel(mb, heel + q * new Vector3(0f, 0.085f, -0.076f), new Vector3(0.1f, 0.16f, 0.014f), 0.006f, Black, q * Quaternion.Euler(10f, 0f, 0f));
            foreach (float z in new[] { 0.03f, 0.125f })
                Shapes.Torus(mb, heel + q * new Vector3(0f, 0.005f, z), q * Vector3.forward, 0.064f, 0.01f, z < 0.1f ? Black : S(colour, 0.6f), 12, 4, 0f, Mathf.PI);
            Boot(mb, heel, q, new Color(0.24f, 0.22f, 0.2f), S(colour, 0.9f));
        }
        return mb.ToMesh();
    }

    // A ski pole, its grip's middle (the hand) at the origin, its tip PoleLength below
    public const float PoleLength = 1.0f;
    public static Mesh Pole()
    {
        var mb = new MeshBuilder();
        Color shaft = new Color(0.75f, 0.77f, 0.8f), red = new Color(0.82f, 0.12f, 0.1f);
        Shapes.Cyl(mb, new Vector3(0f, -0.09f, 0f), new Vector3(0f, 0.075f, 0f), 0.013f, 0.016f, Black, 10);
        Shapes.Ball(mb, new Vector3(0f, 0.08f, 0f), 0.021f, Black, 10, 5);
        Shapes.Torus(mb, new Vector3(0f, 0.0f, -0.045f), Vector3.right, 0.05f, 0.005f, Black, 14, 4);      // the strap
        Shapes.Cyl(mb, new Vector3(0f, -PoleLength + 0.05f, 0f), new Vector3(0f, -0.09f, 0f), 0.006f, 0.0085f, shaft, 8);
        foreach (float y in new[] { -0.2f, -0.23f }) Shapes.Cyl(mb, new Vector3(0f, y - 0.01f, 0f), new Vector3(0f, y + 0.01f, 0f), 0.0095f, 0.0095f, red, 8);
        Shapes.Cyl(mb, new Vector3(0f, -PoleLength, 0f), new Vector3(0f, -PoleLength + 0.055f, 0f), 0.002f, 0.007f, Steel, 8);
        // the basket: a ring with four spokes
        Vector3 k = new Vector3(0f, -PoleLength + 0.075f, 0f);
        Shapes.Torus(mb, k, Vector3.up, 0.042f, 0.005f, red, 16, 4);
        foreach (int s in new[] { 0, 1 }) Shapes.Beam(mb, k + (s == 0 ? Vector3.right : Vector3.forward) * 0.042f, k - (s == 0 ? Vector3.right : Vector3.forward) * 0.042f, Vector3.up, 0.01f, 0.004f, Black);
        return mb.ToMesh();
    }

    // ---- the jetpack (2026-12-16; it was boxes and stacked discs): two silver tanks with domed tops and gold bands on a red
    // padded back plate, flared nozzles with a glowing throat, a pipe from each tank to a regulator between them, a dial.
    // As the old: about 0.5 m tall from y -0.3 to 0.25, 0.37 wide, the side against the back towards +z (its face at z 0.05) ----
    public static void Jetpack(MeshBuilder mb, Vector3 foot, float yaw)
    {
        Quaternion t = Quaternion.Euler(0f, yaw, 0f);
        Vector3 P(float x, float y, float z) => foot + t * new Vector3(x, y, z);
        Color silver = new Color(0.78f, 0.8f, 0.84f), red = new Color(0.75f, 0.1f, 0.08f), dark = new Color(0.18f, 0.18f, 0.2f), gold = new Color(0.95f, 0.72f, 0.2f);
        // the back plate, its pads and its rim
        Shapes.Bevel(mb, P(0f, 0f, 0.015f), new Vector3(0.34f, 0.46f, 0.035f), 0.014f, red, t);
        foreach (float y in new[] { -0.14f, 0f, 0.14f }) Shapes.Bevel(mb, P(0f, y, 0.04f), new Vector3(0.24f, 0.1f, 0.022f), 0.01f, dark, t);
        foreach (int s in new[] { -1, 1 })      // a bolster down each side, that the back's curve lies into
            Shapes.Surface(mb, (u, v) =>
            {
                float a = v * 2f * Mathf.PI, end = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 6f)));
                return P(s * 0.142f + Mathf.Cos(a) * 0.03f * end, Mathf.Lerp(-0.2f, 0.21f, u), 0.052f + Mathf.Sin(a) * 0.044f * end);
            }, 12, 10, (u, v) => dark, (u, v) => P(s * 0.142f, Mathf.Lerp(-0.19f, 0.2f, u), 0.052f));
        foreach (int s in new[] { -1, 1 })
        {
            float x = s * 0.1f;
            // the tank: a cylinder, a dome above, a cone below, two gold bands and a seam of rivets
            Shapes.Cyl(mb, P(x, -0.19f, -0.085f), P(x, 0.15f, -0.085f), 0.078f, 0.078f, silver, 18, false, false);
            Shapes.Surface(mb, (u, v) =>
            {
                float a = v * 2f * Mathf.PI, e = u * Mathf.PI * 0.5f;
                return P(x + Mathf.Cos(a) * 0.078f * Mathf.Cos(e), 0.15f + 0.07f * Mathf.Sin(e), -0.085f + Mathf.Sin(a) * 0.078f * Mathf.Cos(e));
            }, 6, 18, (u, v) => u > 0.55f ? red : silver, (u, v) => P(x, 0.14f, -0.085f));
            Shapes.Ball(mb, P(x, 0.225f, -0.085f), 0.016f, gold, 8, 4);
            foreach (float y in new[] { -0.12f, 0.1f }) Shapes.Torus(mb, P(x, y, -0.085f), Vector3.up, 0.078f, 0.0085f, gold, 18, 5);
            Shapes.Cyl(mb, P(x, -0.235f, -0.085f), P(x, -0.19f, -0.085f), 0.04f, 0.078f, S(silver, 0.8f), 18, false, false);
            // the nozzle, flared, its throat hot
            Shapes.Cyl(mb, P(x, -0.3f, -0.085f), P(x, -0.228f, -0.085f), 0.058f, 0.034f, dark, 16, false, false);
            Shapes.Torus(mb, P(x, -0.3f, -0.085f), Vector3.up, 0.057f, 0.006f, S(gold, 0.8f), 16, 4);
            Shapes.Disc(mb, P(x, -0.285f, -0.085f), Vector3.down, 0.05f, new Color(0.95f, 0.45f, 0.12f), 14);
            // the pipe to the regulator
            Shapes.Beam(mb, P(x, -0.02f, -0.16f), P(0f, 0.02f, -0.12f), Vector3.up, 0.018f, 0.018f, gold);
            // a fin on the outer side
            Shapes.Bevel(mb, P(s * 0.185f, -0.15f, -0.085f), new Vector3(0.018f, 0.15f, 0.09f), 0.006f, red, t);
            // the strap's anchor, top and bottom
            foreach (float y in new[] { 0.19f, -0.19f }) Shapes.Bevel(mb, P(s * 0.13f, y, 0.036f), new Vector3(0.05f, 0.03f, 0.026f), 0.006f, Steel, t);
        }
        // the regulator between the tanks, with its dial
        Shapes.Bevel(mb, P(0f, 0.02f, -0.1f), new Vector3(0.07f, 0.16f, 0.06f), 0.012f, dark, t);
        Shapes.Cyl(mb, P(0f, 0.055f, -0.128f), P(0f, 0.055f, -0.142f), 0.03f, 0.03f, gold, 16);
        Shapes.Disc(mb, P(0f, 0.055f, -0.1425f), t * Vector3.back, 0.025f, new Color(0.96f, 0.96f, 0.92f), 16);
        Shapes.Beam(mb, P(0f, 0.055f, -0.144f), P(0.012f, 0.07f, -0.144f), t * Vector3.back, 0.004f, 0.003f, red);
    }

    // The flames under its nozzles (shown while it fires), in the jetpack's own space: four thin shells one in another round
    // each nozzle's line, for BWM/JetFlame, which tears them into a flame
    public static Mesh JetpackFlame()
    {
        // (BWM/JetFlame reads the colours: r along the flame, g the shell from the hottest out, b round it, a its own number)
        var mb = new MeshBuilder();
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 top = new Vector3(s * 0.1f, -0.275f, -0.085f);
            int shell = 0;
            foreach (var (r, len) in new[] { (0.024f, 0.34f), (0.038f, 0.5f), (0.05f, 0.64f), (0.064f, 0.74f) })
            {
                float g = shell++ / 3f, own = (s + 1) * 0.31f + g * 0.23f + 0.05f;
                Shapes.Surface(mb, (u, v) =>
                {
                    // out of the nozzle at nearly its full width, a little belly, drawn out to a point
                    float a = v * 2f * Mathf.PI, w = r * (u < 0.2f ? Mathf.Lerp(0.82f, 1.12f, Mathf.Sin(u / 0.2f * Mathf.PI * 0.5f)) : 1.12f * Mathf.Pow(Mathf.Max(0f, 1f - (u - 0.2f) / 0.8f), 0.7f));
                    return top + new Vector3(Mathf.Cos(a) * w, -len * u, Mathf.Sin(a) * w);
                }, 14, 14, (u, v) => new Color(u, g, v, own), (u, v) => top + Vector3.down * (len * u));
            }
        }
        return mb.ToMesh();
    }

    // ---- the harness that holds it on (2026-12-16): the game's players are balls, a torso (0.126 m) over a bottom (0.225 m,
    // its middle 0.35 m lower), so straps are bands that follow those balls. Two pieces, for the two bones they move with: the
    // shoulder loops about the torso's middle, and the waist belt with the straps down to it about the bottom's middle. The
    // body faces +z ----
    const float TorsoR = 0.126f, BottomR = 0.225f;

    // a flat band along a path on a ball about 'c': a point every step, 'w' wide across the path, standing 'proud' of it
    static void Band(MeshBuilder mb, Vector3 c, Func<float, Vector3> dir, float radius, float w, float proud, Color col, int steps)
    {
        for (int k = 0; k < steps; k++)
        {
            float u0 = k / (float)steps, u1 = (k + 1) / (float)steps;
            Vector3 d0 = dir(u0).normalized, d1 = dir(u1).normalized, along0 = (dir(u0 + 0.01f).normalized - dir(u0 - 0.01f).normalized).normalized, along1 = (dir(u1 + 0.01f).normalized - dir(u1 - 0.01f).normalized).normalized;
            Vector3 s0 = Vector3.Cross(d0, along0).normalized * (w * 0.5f), s1 = Vector3.Cross(d1, along1).normalized * (w * 0.5f);
            Vector3 o0 = c + d0 * (radius + proud), o1 = c + d1 * (radius + proud), i0 = c + d0 * (radius - 0.01f), i1 = c + d1 * (radius - 0.01f);
            Creature.SQuad(mb, o0 - s0, o0 + s0, o1 + s1, o1 - s1, d0, d0, d1, d1, col, col, col, col);
            Vector3 n0 = s0.normalized, n1 = s1.normalized;
            Creature.SQuad(mb, o0 + s0, i0 + s0, i1 + s1, o1 + s1, n0, n0, n1, n1, S(col, 0.8f), S(col, 0.8f), S(col, 0.8f), S(col, 0.8f));
            Creature.SQuad(mb, o0 - s0, i0 - s0, i1 - s1, o1 - s1, -n0, -n0, -n1, -n1, S(col, 0.8f), S(col, 0.8f), S(col, 0.8f), S(col, 0.8f));
        }
    }

    static readonly Color Webbing = new Color(0.16f, 0.17f, 0.2f);

    public static Mesh HarnessTop()      // about the torso's middle
    {
        var mb = new MeshBuilder();
        foreach (int s in new[] { -1, 1 })
        {
            // over the shoulder, from low on the back over the top to low on the front, in a plane a little off the middle
            Band(mb, Vector3.zero, u =>
            {
                float a = Mathf.Lerp(215f, -55f, u) * Mathf.Deg2Rad;      // 180 the back, 90 the top, 0 the front
                return new Vector3(s * 0.52f, Mathf.Sin(a), Mathf.Cos(a));
            }, TorsoR, 0.032f, 0.008f, Webbing, 22);
            // its steel adjuster, high on the chest
            Vector3 d = new Vector3(s * 0.52f, Mathf.Sin(28f * Mathf.Deg2Rad), Mathf.Cos(28f * Mathf.Deg2Rad)).normalized;
            Shapes.Bevel(mb, d * (TorsoR + 0.01f), new Vector3(0.044f, 0.028f, 0.008f), 0.003f, Steel, Quaternion.LookRotation(d, Vector3.up));
        }
        // the chest strap between them
        Band(mb, Vector3.zero, u => new Vector3(Mathf.Lerp(-0.5f, 0.5f, u), -0.05f, 1f), TorsoR, 0.024f, 0.007f, Webbing, 8);
        return mb.ToMesh();
    }

    public static Mesh HarnessBelt()      // about the bottom's middle
    {
        var mb = new MeshBuilder();
        const float Rise = 0.34f;      // how high up the ball the belt runs (its height over its radius)
        Band(mb, Vector3.zero, u => { float a = u * 2f * Mathf.PI; return new Vector3(Mathf.Sin(a), Rise, Mathf.Cos(a)); }, BottomR, 0.04f, 0.008f, Webbing, 40);
        Vector3 f = new Vector3(0f, Rise, 1f).normalized;
        Shapes.Bevel(mb, f * (BottomR + 0.012f), new Vector3(0.07f, 0.05f, 0.012f), 0.004f, Steel, Quaternion.LookRotation(f, Vector3.up));
        Shapes.Bevel(mb, f * (BottomR + 0.016f), new Vector3(0.034f, 0.024f, 0.012f), 0.004f, new Color(0.8f, 0.12f, 0.1f), Quaternion.LookRotation(f, Vector3.up));
        foreach (int s in new[] { -1, 1 })      // and from the shoulder loops down the front to the belt
            Band(mb, Vector3.zero, u => new Vector3(s * Mathf.Lerp(0.3f, 0.36f, u), Mathf.Lerp(1.5f, Rise, u), 1f), BottomR, 0.034f, 0.008f, Webbing, 10);
        return mb.ToMesh();
    }

    // Pictures of the worn gear on a stand-in for a player (with $env:BWM_CLOSEUPS = '1', from The Tree's build): the balls, limbs
    // and places as measured in the game on 2026-12-16 (standing, the soles at y 0): bottom 0.67 m up, torso 1.02, head 1.30
    static Mesh StandIn(float stance, bool arms, Quaternion feet)
    {
        var mb = new MeshBuilder();
        Color red = new Color(0.62f, 0.12f, 0.05f), orange = new Color(0.75f, 0.35f, 0.08f), plum = new Color(0.16f, 0.06f, 0.14f);
        Shapes.Ball(mb, new Vector3(0f, 0.67f, 0f), BottomR, red, 28, 16);
        Shapes.Ball(mb, new Vector3(0f, 1.02f, 0f), TorsoR, orange, 22, 12);
        Shapes.Ball(mb, new Vector3(0f, 1.3f, 0f), 0.16f, plum, 22, 12);
        foreach (int s in new[] { -1, 1 })
        {
            Shapes.Cyl(mb, new Vector3(s * stance, 0.05f, -0.063f), new Vector3(s * 0.08f, 0.55f, 0f), 0.03f, 0.03f, red, 10);
            if (!arms) continue;
            Vector3 hand = new Vector3(s * 0.15f, 0.81f, 0.48f);
            Shapes.Cyl(mb, new Vector3(s * 0.1f, 1.06f, 0.05f), hand, 0.03f, 0.03f, orange, 10);
            Shapes.Ball(mb, hand, 0.061f, orange, 14, 8);
        }
        return mb.ToMesh();
    }

    public static void CloseUps(Material material)
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BWM_CLOSEUPS"))) return;
        void Show(string name, params (Mesh mesh, Vector3 at, Quaternion turn, float scale)[] parts)
        {
            var root = new GameObject(name);
            foreach (var part in parts)
            {
                var go = new GameObject("part");
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = part.at; go.transform.localRotation = part.turn; go.transform.localScale = Vector3.one * part.scale;
                go.AddComponent<MeshFilter>().sharedMesh = part.mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
            root.transform.position = new Vector3(0f, 900f, 0f);
            Preview.CloseUps(root, name);
            UnityEngine.Object.DestroyImmediate(root);
        }
        Quaternion q = Quaternion.identity;
        Mesh ski = WornSki(SkiColours[0]), pole = Pole();
        Show("Worn-Ski", (ski, Vector3.zero, q, 1f));
        Show("Worn-Board", (WornBoard(BoardColours[0]), Vector3.zero, q, 1f));
        (Mesh, Vector3, Quaternion, float) Held(int s)
        {
            Vector3 hand = new Vector3(s * 0.15f, 0.81f, 0.48f), tip = new Vector3(s * 0.3f, 0.02f, -0.08f);
            return (pole, hand, Quaternion.FromToRotation(Vector3.down, (tip - hand).normalized), 1f);
        }
        Show("Worn-Skier", (StandIn(0.11f, true, q), Vector3.zero, q, 1f), (ski, new Vector3(-0.11f, 0.05f, -0.063f), q, 1f), (ski, new Vector3(0.11f, 0.05f, -0.063f), q, 1f), Held(-1), Held(1));
        Show("Worn-Boarder", (StandIn(0.08f, true, q), Vector3.zero, q, 1f), (WornBoard(BoardColours[0]), Vector3.zero, q, 1f));
        var jet = new MeshBuilder(); Jetpack(jet, Vector3.zero, 0f);
        Mesh pack = jet.ToMesh();
        Show("Jetpack", (pack, Vector3.zero, q, 1f));
        Quaternion lean = Quaternion.Euler(PackLean, 0f, 0f);
        Vector3 at = new Vector3(0f, 1.02f, 0f) + PackAt;
        Show("Jetpack-Worn", (StandIn(0.08f, false, q), Vector3.zero, q, 1f), (pack, at, lean, PackScale), (JetpackFlame(), at, lean, PackScale), (HarnessTop(), new Vector3(0f, 1.02f, 0f), q, 1f), (HarnessBelt(), new Vector3(0f, 0.67f, 0f), q, 1f));
    }

    // Where the jetpack sits on a back, about the torso's middle (Winter Walk's GearFit has the same numbers): against the
    // bottom ball's and the torso's backs, so leaning in towards the top as they do
    public static readonly Vector3 PackAt = new Vector3(0f, -0.123f, -0.197f);
    public const float PackLean = 17f, PackScale = 0.6f;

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
