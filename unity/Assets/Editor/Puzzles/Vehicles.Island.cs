// The island pack's vehicles, drawn (2026-12-10; see Vehicles.cs): the mantrip, the locomotive and its coaches, the
// gondola's cabins and the lifts' chairs. Their old models stay as their colliders (the mantrips keep their boxes).
using Bwm;
using UnityEngine;
using static Bwm.Shapes;

public static partial class Vehicles
{
    // a chain between two points, sagging, as links turned alternately
    static void Chain(MeshBuilder mb, Vector3 a, Vector3 b, float sag, int links, float size, Color col)
    {
        Vector3 along = (b - a).normalized, side = Vector3.Cross(along, Vector3.up).normalized;
        for (int k = 0; k < links; k++)
        {
            float t = (k + 0.5f) / links;
            Vector3 p = Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4f * t * (1f - t));
            Torus(mb, p, k % 2 == 0 ? Vector3.up : side, size, size * 0.3f, col, 8, 4);
        }
    }

    // =================================================================================================================
    // The mantrip (WinterIsleMine's box colliders stay): a long low white carrier on four road wheels under arched
    // mudguards, a broad nose deck with anti-slip strips, bumpers, chromed bezels round the lamps (the lamps are the
    // mine's glow mesh), a sunken blue well with cushioned seats, a steering wheel, a first-aid box, an amber beacon,
    // chains on posts, the stop button's red post and plate. Facing +z, the origin the rail's top.
    // =================================================================================================================
    public static void Mantrip(MeshBuilder car)
    {
        Color white = new Color(0.93f, 0.93f, 0.9f), blue = new Color(0.14f, 0.22f, 0.78f), black = new Color(0.07f, 0.07f, 0.08f);
        Color chain = new Color(0.62f, 0.63f, 0.66f), red = new Color(0.85f, 0.12f, 0.1f), yellow = new Color(0.95f, 0.86f, 0.2f), amber = new Color(1f, 0.6f, 0.1f);
        const float D = -0.17f;
        Quaternion I = Quaternion.identity;
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
            {
                Vector3 hub = new Vector3(sx * 0.86f, D + 0.36f, sz * 1.95f);
                Wheel(car, hub, Vector3.right, 0.36f, 0.26f, black, white);
                Surface(car, (u, v) =>
                {
                    float a = Mathf.Lerp(0.15f, Mathf.PI - 0.15f, u);
                    return hub + new Vector3(sx * Mathf.Lerp(-0.16f, 0.16f, v), Mathf.Sin(a) * 0.4f, Mathf.Cos(a) * 0.4f);
                }, 12, 2, (u, v) => white, (u, v) => hub);
            }
        // the nose deck and its blunt point, the tail deck, the bodies under them
        Bevel(car, new Vector3(0f, D + 0.71f, 1.85f), new Vector3(1.96f, 0.1f, 1.3f), 0.03f, white, I);
        Bevel(car, new Vector3(0f, D + 0.71f, 2.62f), new Vector3(1.6f, 0.1f, 0.3f), 0.03f, white, I);
        Bevel(car, new Vector3(0f, D + 0.71f, 2.84f), new Vector3(1.05f, 0.1f, 0.22f), 0.03f, white, I);
        Bevel(car, new Vector3(0f, D + 0.46f, 1.9f), new Vector3(1.2f, 0.4f, 1.5f), 0.05f, Shade(white, 0.9f), I);
        Bevel(car, new Vector3(0f, D + 0.71f, -2.05f), new Vector3(1.96f, 0.1f, 0.95f), 0.03f, white, I);
        Bevel(car, new Vector3(0f, D + 0.46f, -2.05f), new Vector3(1.2f, 0.4f, 0.95f), 0.05f, Shade(white, 0.9f), I);
        for (int k = 0; k < 6; k++) Bevel(car, new Vector3(0f, D + 0.765f, 1.32f + k * 0.2f), new Vector3(1.7f, 0.012f, 0.07f), 0.004f, Shade(white, 0.62f), I);      // anti-slip strips
        for (int k = 0; k < 4; k++) Bevel(car, new Vector3(0f, D + 0.765f, -2.4f + k * 0.2f), new Vector3(1.7f, 0.012f, 0.07f), 0.004f, Shade(white, 0.62f), I);
        // bumpers, bezels round the head and tail lamps (the mine's glow mesh centres them at D + 0.46), hazard chevrons on the tail
        Bevel(car, new Vector3(0f, D + 0.42f, 2.98f), new Vector3(1.0f, 0.16f, 0.12f), 0.05f, black, I);
        Bevel(car, new Vector3(0f, D + 0.42f, -2.6f), new Vector3(1.5f, 0.16f, 0.12f), 0.05f, black, I);
        foreach (int sx in new[] { -1, 1 })
        {
            Torus(car, new Vector3(sx * 0.4f, D + 0.46f, 2.665f), Vector3.forward, 0.11f, 0.022f, Chrome, 14, 6);
            Torus(car, new Vector3(sx * 0.45f, D + 0.46f, -2.54f), Vector3.forward, 0.09f, 0.018f, Chrome, 12, 6);
            for (int k = 0; k < 3; k++)
                Bevel(car, new Vector3(sx * (0.12f + k * 0.12f), D + 0.4f, -2.535f), new Vector3(0.06f, 0.2f, 0.01f), 0f, k % 2 == 0 ? yellow : black, Quaternion.Euler(0f, 0f, sx * 35f));
        }
        // the well: a blue floor, white sides with a blue stripe and a rubbing strake, the well's ends
        Bevel(car, new Vector3(0f, D + 0.21f, -0.2f), new Vector3(1.8f, 0.1f, 2.8f), 0.02f, blue, I);
        foreach (int sx in new[] { -1, 1 })
        {
            Bevel(car, new Vector3(sx * 0.93f, D + 0.41f, -0.2f), new Vector3(0.1f, 0.5f, 2.8f), 0.03f, white, I);
            Bevel(car, new Vector3(sx * 0.985f, D + 0.545f, -0.2f), new Vector3(0.025f, 0.09f, 2.8f), 0.01f, blue, I);
            Cyl(car, new Vector3(sx * 1.0f, D + 0.3f, -1.6f), new Vector3(sx * 1.0f, D + 0.3f, 1.2f), 0.03f, 0.03f, black, 8);
            foreach (float pz in new[] { -1.55f, -0.2f, 1.15f })
            {
                Cyl(car, new Vector3(sx * 0.93f, D + 0.66f, pz), new Vector3(sx * 0.93f, D + 1.06f, pz), 0.028f, 0.024f, white, 8);
                Creature.Ellipsoid(car, new Vector3(sx * 0.93f, D + 1.08f, pz), Vector3.one * 0.04f, I, d => yellow, 8, 5);
            }
            foreach (var (z0, z1) in new[] { (-1.55f, -0.2f), (-0.2f, 1.15f) })
                Chain(car, new Vector3(sx * 0.93f, D + 1.02f, z0 + 0.03f), new Vector3(sx * 0.93f, D + 1.02f, z1 - 0.03f), 0.1f, 22, 0.03f, chain);
        }
        Bevel(car, new Vector3(0f, D + 0.46f, 1.16f), new Vector3(1.8f, 0.4f, 0.1f), 0.02f, white, I);
        Bevel(car, new Vector3(0f, D + 0.46f, -1.56f), new Vector3(1.8f, 0.4f, 0.1f), 0.02f, white, I);
        // the seats: cushioned pans and backs on black frames
        Color cushion = new Color(0.1f, 0.1f, 0.11f), frame = new Color(0.04f, 0.04f, 0.05f);
        foreach (float bz in new[] { -0.95f, 0.25f })
            foreach (int sx in new[] { -1, 1 })
            {
                // (its cushion's top at D + 0.57 since 2026-12-16, 0.12 higher: a rider's legs hang 0.33 m below it)
                Bevel(car, new Vector3(sx * 0.42f, D + 0.32f, bz), new Vector3(0.34f, 0.14f, 0.3f), 0.02f, frame, I);
                Bevel(car, new Vector3(sx * 0.42f, D + 0.42f, bz), new Vector3(0.5f, 0.08f, 0.44f), 0.02f, frame, I);
                Bevel(car, new Vector3(sx * 0.42f, D + 0.51f, bz + 0.01f), new Vector3(0.54f, 0.12f, 0.48f), 0.05f, cushion, I);
                Bevel(car, new Vector3(sx * 0.42f, D + 0.81f, bz - 0.24f), new Vector3(0.52f, 0.44f, 0.1f), 0.045f, cushion, Quaternion.Euler(-8f, 0f, 0f));
                foreach (int ex in new[] { -1, 1 }) Cyl(car, new Vector3(sx * 0.42f + ex * 0.24f, D + 0.26f, bz - 0.27f), new Vector3(sx * 0.42f + ex * 0.24f, D + 1.0f, bz - 0.31f), 0.018f, 0.018f, frame, 6);
            }
        // the steering column and wheel
        Cyl(car, new Vector3(-0.42f, D + 0.26f, 0.95f), new Vector3(-0.42f, D + 0.88f, 0.87f), 0.03f, 0.025f, black, 8);
        Quaternion tilt = Quaternion.Euler(-30f, 0f, 0f);
        Vector3 wc = new Vector3(-0.42f, D + 0.9f, 0.86f), wa = tilt * Vector3.up;
        Torus(car, wc, wa, 0.16f, 0.018f, black, 18, 6);
        for (int k = 0; k < 3; k++) { float a = k * 2f * Mathf.PI / 3f + 0.5f; Vector3 d = tilt * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); Cyl(car, wc, wc + d * 0.15f, 0.012f, 0.01f, black, 5, false, false); }
        Creature.Ellipsoid(car, wc, new Vector3(0.04f, 0.02f, 0.04f), tilt, d => Chrome, 8, 4);
        // the first-aid box on the deck, a beacon on its corner
        Bevel(car, new Vector3(0.5f, D + 0.84f, 1.5f), new Vector3(0.3f, 0.16f, 0.2f), 0.025f, red, I);
        Bevel(car, new Vector3(0.5f, D + 0.921f, 1.5f), new Vector3(0.12f, 0.004f, 0.04f), 0f, white, I);
        Bevel(car, new Vector3(0.5f, D + 0.921f, 1.5f), new Vector3(0.04f, 0.004f, 0.12f), 0f, white, I);
        Cyl(car, new Vector3(-0.78f, D + 0.76f, 2.3f), new Vector3(-0.78f, D + 0.8f, 2.3f), 0.07f, 0.07f, black, 12);
        Creature.Ellipsoid(car, new Vector3(-0.78f, D + 0.8f, 2.3f), new Vector3(0.06f, 0.09f, 0.06f), I, d => amber, 10, 6, 0f, Mathf.PI * 0.5f);
        // the stop button's stand: a red post at the front of the well, a yellow plate for the button facing the seats
        Cyl(car, new Vector3(0.62f, D + 0.2f, 1.08f), new Vector3(0.62f, D + 0.9f, 1.08f), 0.06f, 0.06f, red, 10);
        Bevel(car, new Vector3(0.62f, D + 0.99f, 1.08f), new Vector3(0.3f, 0.26f, 0.08f), 0.02f, yellow, I);
        Bevel(car, new Vector3(0.62f, D + 0.99f, 1.035f), new Vector3(0.26f, 0.22f, 0.01f), 0f, black, I);
        Bevel(car, new Vector3(0.62f, D + 0.99f, 1.03f), new Vector3(0.22f, 0.18f, 0.01f), 0f, yellow, I);
    }

    // =================================================================================================================
    // The locomotive (WinterIsleRail's old box model is its collider): a red boiler banded in gold, a black smokebox with
    // its door, a wreath round the star, a flared chimney, a brass dome, safety valves, whistle, bell and headlamp; running
    // boards and handrails; outside cylinders; three spoked driving wheels a side with coupling and connecting rods and a
    // leading truck; a cab with framed windows under an arched roof; a pilot and buffers. Facing +z, its middle on the rails.
    // =================================================================================================================
    public static void Locomotive(MeshBuilder m)
    {
        Color red = new Color(0.72f, 0.09f, 0.08f), green = new Color(0.12f, 0.38f, 0.2f), gold = new Color(0.95f, 0.72f, 0.2f), black = new Color(0.1f, 0.1f, 0.11f);
        Quaternion I = Quaternion.identity;
        const float By = 1.7f, Br = 0.94f;
        Bevel(m, new Vector3(0f, 0.4f, 0f), new Vector3(2.3f, 0.3f, 8.3f), 0.04f, black, I);
        Bevel(m, new Vector3(0f, 0.55f, 4.18f), new Vector3(2.6f, 0.32f, 0.16f), 0.03f, red, I);
        Bevel(m, new Vector3(0f, 0.55f, -4.18f), new Vector3(2.6f, 0.32f, 0.16f), 0.03f, red, I);
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
            {
                Vector3 b0 = new Vector3(sx * 0.85f, 0.55f, sz * 4.26f);
                Cyl(m, b0, b0 + Vector3.forward * (sz * 0.22f), 0.06f, 0.06f, Steel, 8);
                Cyl(m, b0 + Vector3.forward * (sz * 0.22f), b0 + Vector3.forward * (sz * 0.26f), 0.16f, 0.16f, Ink, 12);
            }
        // the boiler, banded; the smokebox; its door; the wreath and the star
        Cyl(m, new Vector3(0f, By, -2.1f), new Vector3(0f, By, 3.0f), Br, Br, red, 24, false, false);
        foreach (float z in new[] { -1.6f, -0.3f, 1.0f, 2.3f, 2.98f }) Torus(m, new Vector3(0f, By, z), Vector3.forward, Br, 0.035f, gold, 24, 6);
        Cyl(m, new Vector3(0f, By, 3.0f), new Vector3(0f, By, 4.12f), Br + 0.04f, Br + 0.04f, black, 24, false, true);
        Torus(m, new Vector3(0f, By, 4.12f), Vector3.forward, Br - 0.08f, 0.05f, Shade(Steel, 0.7f), 24, 6);
        Creature.Ellipsoid(m, new Vector3(0f, By, 4.13f), new Vector3(0.78f, 0.12f, 0.78f), Quaternion.Euler(90f, 0f, 0f), d => black, 18, 6, 0f, Mathf.PI * 0.5f);
        Torus(m, new Vector3(0f, By, 4.26f), Vector3.forward, 0.56f, 0.1f, new Color(0.1f, 0.4f, 0.17f), 22, 8);
        for (int k = 0; k < 6; k++) { float a = k * Mathf.PI / 3f + 0.3f; Color bc = k % 2 == 0 ? NavRed : gold; Creature.Ellipsoid(m, new Vector3(Mathf.Cos(a) * 0.56f, By + Mathf.Sin(a) * 0.56f, 4.36f), Vector3.one * 0.055f, I, d => bc, 8, 5); }
        Kit.AddStar(m, new Vector3(0f, By, 4.4f), 0.42f, 0.06f, gold);
        // the chimney, flared, a gold lip; the dome; the safety valves; the whistle; the bell; the headlamp
        Cyl(m, new Vector3(0f, By + 0.8f, 3.6f), new Vector3(0f, 3.55f, 3.6f), 0.24f, 0.3f, black, 16, false, false);
        Cyl(m, new Vector3(0f, 3.55f, 3.6f), new Vector3(0f, 3.82f, 3.6f), 0.3f, 0.4f, black, 16, false, false);
        Torus(m, new Vector3(0f, 3.84f, 3.6f), Vector3.up, 0.38f, 0.05f, gold, 18, 6);
        Disc(m, new Vector3(0f, 3.8f, 3.6f), Vector3.up, 0.36f, Ink, 16);
        Cyl(m, new Vector3(0f, By + 0.8f, 1.6f), new Vector3(0f, 2.82f, 1.6f), 0.34f, 0.34f, gold, 18, false, false);
        Creature.Ellipsoid(m, new Vector3(0f, 2.82f, 1.6f), new Vector3(0.34f, 0.24f, 0.34f), I, d => gold, 18, 6, 0f, Mathf.PI * 0.5f);
        foreach (float x in new[] { -0.15f, 0.15f }) Cyl(m, new Vector3(x, By + 0.85f, -1.0f), new Vector3(x, By + 1.15f, -1.0f), 0.06f, 0.05f, gold, 10);
        Cyl(m, new Vector3(0f, By + 0.85f, -1.6f), new Vector3(0f, By + 1.25f, -1.6f), 0.03f, 0.05f, gold, 8);
        Cyl(m, new Vector3(0f, By + 0.9f, 0.4f), new Vector3(0f, By + 1.05f, 0.4f), 0.03f, 0.03f, gold, 6);
        Creature.Ellipsoid(m, new Vector3(0f, By + 1.12f, 0.4f), new Vector3(0.17f, 0.2f, 0.17f), I, d => gold, 12, 6, 0f, Mathf.PI * 0.55f);
        Bevel(m, new Vector3(0f, 2.78f, 3.95f), new Vector3(0.32f, 0.36f, 0.3f), 0.03f, gold, I);
        Disc(m, new Vector3(0f, 2.78f, 4.11f), Vector3.forward, 0.12f, Cream, 12);
        foreach (int sx in new[] { -1, 1 })
        {
            // running boards and handrails
            Bevel(m, new Vector3(sx * 1.12f, 1.0f, 1.0f), new Vector3(0.36f, 0.05f, 6.2f), 0.015f, black, I);
            Bevel(m, new Vector3(sx * 1.29f, 0.94f, 1.0f), new Vector3(0.03f, 0.12f, 6.2f), 0.01f, gold, I);
            Cyl(m, new Vector3(sx * 0.98f, By + 0.45f, -2.0f), new Vector3(sx * 0.98f, By + 0.45f, 3.9f), 0.022f, 0.022f, gold, 6);
            // outside cylinders, under the smokebox
            Cyl(m, new Vector3(sx * 1.15f, 0.75f, 2.55f), new Vector3(sx * 1.15f, 0.75f, 3.75f), 0.3f, 0.3f, green, 16, true, true, Shade(gold, 0.9f));
            foreach (float z in new[] { 2.6f, 3.7f }) Torus(m, new Vector3(sx * 1.15f, 0.75f, z), Vector3.forward, 0.3f, 0.03f, gold, 16, 5);
            // driving wheels (spoked), the leading truck's, the coupling and connecting rods
            foreach (float z in new[] { -2.6f, -1.2f, 0.2f }) Wheel(m, new Vector3(sx * 1.05f, 0.47f, z), Vector3.right, 0.45f, 0.16f, Shade(Ink, 1.2f), red, 12);
            foreach (float z in new[] { 1.6f, 3.2f }) Wheel(m, new Vector3(sx * 1.05f, 0.32f, z), Vector3.right, 0.3f, 0.14f, Shade(Ink, 1.2f), red, 8);
            Bevel(m, new Vector3(sx * 1.17f, 0.32f, -1.2f), new Vector3(0.05f, 0.09f, 3.0f), 0.02f, Steel, I);
            Bevel(m, new Vector3(sx * 1.2f, 0.54f, 1.3f), new Vector3(0.05f, 0.08f, 2.4f), 0.02f, Steel, Quaternion.Euler(-4.5f, 0f, 0f));
        }
        // the cab: green walls with framed windows, an arched roof over a gold-edged eave
        Bevel(m, new Vector3(0f, 2.05f, -3.1f), new Vector3(2.5f, 2.6f, 2.0f), 0.05f, green, I);
        foreach (int sx in new[] { -1, 1 })
        {
            Bevel(m, new Vector3(sx * 1.255f, 2.5f, -3.15f), new Vector3(0.02f, 0.7f, 1.2f), 0f, Glass, I);
            Bevel(m, new Vector3(sx * 1.252f, 2.5f, -3.15f), new Vector3(0.012f, 0.8f, 1.3f), 0f, gold, I);
            Bevel(m, new Vector3(sx * 1.258f, 1.4f, -3.1f), new Vector3(0.015f, 0.5f, 1.6f), 0f, Shade(green, 1.25f), I);
            Bevel(m, new Vector3(sx * 0.6f, 2.55f, -2.095f), new Vector3(0.6f, 0.6f, 0.02f), 0f, Glass, I);
            Bevel(m, new Vector3(sx * 0.6f, 2.55f, -2.092f), new Vector3(0.7f, 0.7f, 0.01f), 0f, gold, I);
        }
        Bevel(m, new Vector3(0f, 3.42f, -3.1f), new Vector3(2.8f, 0.14f, 2.5f), 0.05f, black, I);
        Surface(m, (u, v) => new Vector3(Mathf.Lerp(-1.4f, 1.4f, u), 3.49f + 0.12f * (1f - Mathf.Pow(Mathf.Lerp(-1f, 1f, u), 2f)), Mathf.Lerp(-4.35f, -1.85f, v)), 10, 2, (u, v) => black, (u, v) => new Vector3(Mathf.Lerp(-1.4f, 1.4f, u), 0f, -3.1f));
        Bevel(m, new Vector3(0f, 3.36f, -3.1f), new Vector3(2.84f, 0.04f, 2.54f), 0.01f, gold, I);
        // the pilot: bars sloping forward to the rail, in a wedge
        for (int k = -3; k <= 3; k++)
        {
            float x = k * 0.17f;
            Cyl(m, new Vector3(x, 0.66f, 4.22f), new Vector3(x * 1.3f, 0.06f, 4.62f - Mathf.Abs(k) * 0.05f), 0.03f, 0.03f, red, 6);
        }
        Bevel(m, new Vector3(0f, 0.08f, 4.5f), new Vector3(1.25f, 0.06f, 0.1f), 0.02f, red, I);
    }

    // =================================================================================================================
    // An open coach (WinterIsleRail's old box model is its collider): bogies of spoked wheels, a planked floor, panelled
    // green sides with gold beading and a brass top rail, turned brass posts, slatted benches on cast ends, an arched red
    // roof with a cream crown, a scalloped gold valance and a garland of baubles, buffers at both ends, the throttle's
    // brass stand and the radio's cabinet. Facing +z, its middle on the rails.
    // =================================================================================================================
    public static void Coach(MeshBuilder m)
    {
        Color red = new Color(0.72f, 0.09f, 0.08f), green = new Color(0.12f, 0.38f, 0.2f), gold = new Color(0.95f, 0.72f, 0.2f), black = new Color(0.12f, 0.12f, 0.13f);
        Color wood = new Color(0.45f, 0.32f, 0.2f), cream = new Color(0.92f, 0.88f, 0.78f), fir = new Color(0.1f, 0.36f, 0.16f);
        Quaternion I = Quaternion.identity;
        Bevel(m, new Vector3(0f, 0.4f, 0f), new Vector3(2.4f, 0.3f, 8.6f), 0.04f, black, I);
        foreach (int sz in new[] { -1, 1 })
        {
            Bevel(m, new Vector3(0f, 0.34f, sz * 3.2f), new Vector3(1.9f, 0.18f, 1.7f), 0.03f, Shade(black, 0.8f), I);
            foreach (int sx in new[] { -1, 1 })
            {
                foreach (float dz in new[] { -0.5f, 0.5f }) Wheel(m, new Vector3(sx * 1.05f, 0.4f, sz * 3.2f + dz), Vector3.right, 0.37f, 0.13f, Shade(Ink, 1.2f), red, 10);
                Bevel(m, new Vector3(sx * 1.16f, 0.42f, sz * 3.2f), new Vector3(0.06f, 0.16f, 1.5f), 0.02f, Shade(black, 1.3f), I);
                Vector3 b0 = new Vector3(sx * 0.85f, 0.45f, sz * 4.3f);
                Cyl(m, b0, b0 + Vector3.forward * (sz * 0.18f), 0.05f, 0.05f, Steel, 8);
                Cyl(m, b0 + Vector3.forward * (sz * 0.18f), b0 + Vector3.forward * (sz * 0.22f), 0.14f, 0.14f, Ink, 12);
            }
        }
        // the floor: planks (under the roof: no snow)
        for (int k = 0; k < 11; k++)
            Bevel(m, new Vector3(-1.15f + k * 0.23f, 0.625f, 0f), new Vector3(0.22f, 0.15f, 8.6f), 0.012f, Kit.Dry(Shade(wood, k % 3 == 0 ? 0.92f : k % 3 == 1 ? 1.0f : 1.08f)), I);
        // the sides: green panels framed in gold beading, each with a star, a brass rail on top; turned posts
        foreach (int sx in new[] { -1, 1 })
        {
            Bevel(m, new Vector3(sx * 1.2f, 1.1f, 0f), new Vector3(0.12f, 0.8f, 8.6f), 0.03f, green, I);
            foreach (var (z0, z1) in new[] { (-4.1f, -1.4f), (-1.4f, 1.4f), (1.4f, 4.1f) })
            {
                float zc = (z0 + z1) * 0.5f, len = z1 - z0 - 0.4f;
                foreach (float off in new[] { -1f, 1f })
                {
                    Bevel(m, new Vector3(sx * 1.265f, 1.1f + off * 0.24f, zc), new Vector3(0.02f, 0.03f, len), 0.008f, gold, I);
                    Bevel(m, new Vector3(sx * 1.265f, 1.1f, zc + off * len * 0.5f), new Vector3(0.02f, 0.51f, 0.03f), 0.008f, gold, I);
                }
                Cyl(m, new Vector3(sx * 1.26f, 1.1f, zc), new Vector3(sx * 1.29f, 1.1f, zc), 0.13f, 0.13f, gold, 12, false, true);
                Disc(m, new Vector3(sx * 1.291f, 1.1f, zc), Vector3.right * sx, 0.1f, NavRed, 12);
            }
            Cyl(m, new Vector3(sx * 1.2f, 1.53f, -4.3f), new Vector3(sx * 1.2f, 1.53f, 4.3f), 0.04f, 0.04f, gold, 8);
            foreach (float z in new[] { -4.1f, -1.4f, 1.4f, 4.1f })
            {
                Cyl(m, new Vector3(sx * 1.2f, 1.5f, z), new Vector3(sx * 1.2f, 2.9f, z), 0.05f, 0.05f, gold, 10, false, false);
                foreach (float y in new[] { 1.56f, 2.2f, 2.84f }) Torus(m, new Vector3(sx * 1.2f, y, z), Vector3.up, 0.055f, 0.02f, Shade(gold, 0.85f), 10, 4);
            }
        }
        // the roof: arched, red with a cream crown, its ends closed; a gold scalloped valance; a garland of fir with baubles
        Vector3 Roof(float u, float v, float lift) { float x = Mathf.Lerp(-1.42f, 1.42f, u); return new Vector3(x, 2.96f + lift + 0.22f * (1f - (x / 1.42f) * (x / 1.42f)), Mathf.Lerp(-4.5f, 4.5f, v)); }
        Surface(m, (u, v) => Roof(u, v, 0.1f), 14, 4, (u, v) => Mathf.Abs(Mathf.Lerp(-1f, 1f, u)) < 0.55f ? cream : red, (u, v) => new Vector3(0f, 0f, Mathf.Lerp(-4.5f, 4.5f, v)));
        Surface(m, (u, v) => Roof(u, v, 0f), 14, 4, (u, v) => Kit.Dry(Shade(cream, 0.85f)), (u, v) => new Vector3(0f, 10f, Mathf.Lerp(-4.5f, 4.5f, v)));
        foreach (int sz in new[] { -1, 1 })
            for (int k = 0; k < 14; k++)
            {
                float u0 = k / 14f, u1 = (k + 1) / 14f, v = sz > 0 ? 1f : 0f;
                Vector3 n = Vector3.forward * sz;
                Creature.SQuad(m, Roof(u0, v, 0f), Roof(u1, v, 0f), Roof(u1, v, 0.1f), Roof(u0, v, 0.1f), n, n, n, n, red, red, red, red);
            }
        foreach (int sx in new[] { -1, 1 })
        {
            Bevel(m, new Vector3(sx * 1.43f, 3.0f, 0f), new Vector3(0.03f, 0.12f, 9f), 0.01f, red, I);
            for (int k = 0; k < 30; k++)
                Creature.Ellipsoid(m, new Vector3(sx * 1.445f, 2.94f, -4.35f + k * 0.3f), new Vector3(0.01f, 0.07f, 0.13f), I, d => gold, 8, 4, Mathf.PI * 0.5f, Mathf.PI);
            foreach (var (z0, z1) in new[] { (-4.1f, -1.4f), (-1.4f, 1.4f), (1.4f, 4.1f) })
            {
                var pts = new Vector3[9]; var rr = new float[9];
                for (int i = 0; i <= 8; i++) { float t = i / 8f; pts[i] = new Vector3(sx * 1.27f, 2.8f - 0.32f * 4f * t * (1f - t), Mathf.Lerp(z0, z1, t)); rr[i] = 0.07f; }
                Creature.Tube(m, pts, rr, t => fir, 7);
                for (int i = 1; i < 8; i += 2) { Color bc = i % 4 == 1 ? NavRed : gold; Creature.Ellipsoid(m, pts[i] + new Vector3(sx * 0.05f, -0.09f, 0f), Vector3.one * 0.05f, I, d => bc, 8, 5); }
            }
        }
        // benches: slatted seats and backs on cast ends (the seat's top 1.15, the back's 1.5, as the collider's)
        Color slat = Kit.Dry(Shade(wood, 1.15f)), iron = Kit.Dry(Ink);
        for (int row = 0; row < 4; row++)
        {
            float zc = -3.2f + row * 2.1f - 0.1f;
            for (int k = 0; k < 4; k++) Bevel(m, new Vector3(0f, 1.12f, zc - 0.21f + k * 0.14f), new Vector3(2.16f, 0.05f, 0.11f), 0.015f, slat, I);
            for (int k = 0; k < 3; k++) Bevel(m, new Vector3(0f, 1.24f + k * 0.11f, zc - 0.33f - k * 0.02f), new Vector3(2.16f, 0.08f, 0.04f), 0.012f, slat, Quaternion.Euler(-10f, 0f, 0f));
            foreach (float x in new[] { -1.05f, 0f, 1.05f })
            {
                Bevel(m, new Vector3(x, 0.9f, zc), new Vector3(0.05f, 0.4f, 0.45f), 0.015f, iron, I);
                Bevel(m, new Vector3(x, 1.3f, zc - 0.38f), new Vector3(0.05f, 0.42f, 0.05f), 0.015f, iron, Quaternion.Euler(-10f, 0f, 0f));
            }
        }
        // the throttle's brass stand (the lever stands on it) and the radio's cabinet
        Cyl(m, new Vector3(-0.85f, 0.7f, 4.05f), new Vector3(-0.85f, 1.7f, 4.05f), 0.07f, 0.06f, gold, 12, false, true);
        Disc(m, new Vector3(-0.85f, 0.71f, 4.05f), Vector3.up, 0.16f, Shade(gold, 0.8f), 12);
        Bevel(m, new Vector3(0.75f, 0.975f, 4.0f), new Vector3(0.56f, 0.55f, 0.36f), 0.03f, Kit.Dry(Shade(wood, 0.8f)), I);
        Bevel(m, new Vector3(0.75f, 0.975f, 3.815f), new Vector3(0.44f, 0.4f, 0.01f), 0f, Kit.Dry(wood), I);
        Creature.Ellipsoid(m, new Vector3(0.75f, 0.85f, 3.8f), Vector3.one * 0.02f, I, d => gold, 6, 4);
    }

    // =================================================================================================================
    // A gondola cabin (its old box model is the collider): a planked floor, a panelled red back wall with gold beading and
    // a wreath on its outside, low panelled sides with a brass rail, brass posts, a domed roof with a gold rim and a finial,
    // a cushioned bench, a padded safety bar; above, a curved hanger to a grip riding the cable on two sheaves. Facing +z,
    // the grip at the origin, the floor 'drop' below it.
    // =================================================================================================================
    public static void GondolaCabin(MeshBuilder m, float drop)
    {
        Color red = new Color(0.72f, 0.09f, 0.08f), gold = new Color(0.95f, 0.72f, 0.2f), green = new Color(0.1f, 0.33f, 0.18f), timber = new Color(0.42f, 0.29f, 0.18f);
        Color steel = new Color(0.32f, 0.33f, 0.36f), plush = new Color(0.55f, 0.1f, 0.12f);
        Quaternion I = Quaternion.identity;
        float F = -drop;
        for (int k = 0; k < 7; k++) Bevel(m, new Vector3(-0.81f + k * 0.27f, F + 0.06f, 0f), new Vector3(0.26f, 0.12f, 1.5f), 0.01f, Kit.Dry(Shade(timber, k % 2 == 0 ? 1f : 0.9f)), I);
        // the back wall, its beading inside and out, the wreath on its outside
        Bevel(m, new Vector3(0f, F + 0.995f, -0.68f), new Vector3(1.9f, 1.75f, 0.12f), 0.03f, red, I);
        foreach (int sz in new[] { -1, 1 })
            foreach (float x in new[] { -0.45f, 0.45f })
            {
                Vector3 c = new Vector3(x, F + 1.05f, -0.68f + sz * 0.065f);
                foreach (float off in new[] { -1f, 1f })
                {
                    Bevel(m, c + new Vector3(0f, off * 0.6f, 0f), new Vector3(0.72f, 0.03f, 0.015f), 0.006f, gold, I);
                    Bevel(m, c + new Vector3(off * 0.36f, 0f, 0f), new Vector3(0.03f, 1.23f, 0.015f), 0.006f, gold, I);
                }
            }
        Vector3 wr = new Vector3(0f, F + 1.15f, -0.8f);
        Torus(m, wr, Vector3.back, 0.28f, 0.08f, green, 18, 7);
        for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4f; Color bc = k % 2 == 0 ? NavRed : gold; Creature.Ellipsoid(m, wr + new Vector3(Mathf.Cos(a) * 0.28f, Mathf.Sin(a) * 0.28f, -0.07f), Vector3.one * 0.04f, I, d => bc, 6, 4); }
        Creature.Ellipsoid(m, wr + new Vector3(0f, -0.3f, -0.08f), new Vector3(0.12f, 0.07f, 0.04f), I, d => NavRed, 8, 5);
        // the sides: low panels with a brass rail; posts
        foreach (int sx in new[] { -1, 1 })
        {
            Bevel(m, new Vector3(sx * 0.9f, F + 0.495f, -0.1f), new Vector3(0.12f, 0.75f, 1.3f), 0.025f, red, I);
            Bevel(m, new Vector3(sx * 0.965f, F + 0.5f, -0.1f), new Vector3(0.012f, 0.5f, 1.0f), 0.005f, Shade(red, 1.15f), I);
            Cyl(m, new Vector3(sx * 0.9f, F + 0.9f, -0.62f), new Vector3(sx * 0.9f, F + 0.9f, 0.68f), 0.035f, 0.035f, gold, 8);
            foreach (float z in new[] { 0.68f, -0.62f }) Cyl(m, new Vector3(sx * 0.9f, F + 0.87f, z), new Vector3(sx * 0.9f, F + 1.87f, z), 0.045f, 0.045f, gold, 10, false, false);
        }
        // the roof: domed over a flat soffit, a gold rim round its edge, a finial where the hanger comes in
        Vector3 Dome(float u, float v)
        {
            float x = Mathf.Lerp(-1.05f, 1.05f, u), z = Mathf.Lerp(-0.85f, 0.85f, v);
            float r = Mathf.Max(Mathf.Abs(x) / 1.05f, Mathf.Abs(z) / 0.85f);
            return new Vector3(x, F + 1.94f + 0.17f * (1f - r * r), z);
        }
        Surface(m, Dome, 12, 10, (u, v) => red, (u, v) => new Vector3(0f, F, 0f));
        Bevel(m, new Vector3(0f, F + 1.905f, 0f), new Vector3(2.1f, 0.07f, 1.7f), 0.02f, Kit.Dry(Shade(red, 0.8f)), I);
        var rim = new Vector3[41]; var rr = new float[41];
        for (int i = 0; i <= 40; i++)
        {
            float t = i / 40f * 4f; int side = Mathf.Min(3, (int)t); float f = t - side;
            Vector2 q = side == 0 ? new Vector2(Mathf.Lerp(-1.05f, 1.05f, f), -0.85f) : side == 1 ? new Vector2(1.05f, Mathf.Lerp(-0.85f, 0.85f, f)) : side == 2 ? new Vector2(Mathf.Lerp(1.05f, -1.05f, f), 0.85f) : new Vector2(-1.05f, Mathf.Lerp(0.85f, -0.85f, f));
            rim[i] = new Vector3(q.x, F + 1.94f, q.y); rr[i] = 0.035f;
        }
        Creature.Tube(m, rim, rr, t => gold, 6);
        Creature.Ellipsoid(m, new Vector3(0f, F + 2.12f, -0.05f), new Vector3(0.09f, 0.07f, 0.09f), I, d => gold, 10, 6);
        // the bench and its cushion, the safety bar
        Bevel(m, new Vector3(0f, F + 0.27f, -0.15f), new Vector3(1.7f, 0.3f, 0.42f), 0.03f, Kit.Dry(Shade(timber, 1.15f)), I);
        Bevel(m, new Vector3(0f, F + 0.47f, -0.14f), new Vector3(1.66f, 0.1f, 0.42f), 0.045f, Kit.Dry(plush), I);
        Cyl(m, new Vector3(-0.9f, F + 0.53f, 0.66f), new Vector3(0.9f, F + 0.53f, 0.66f), 0.035f, 0.035f, Chrome, 8);
        Cyl(m, new Vector3(-0.5f, F + 0.53f, 0.66f), new Vector3(0.5f, F + 0.53f, 0.66f), 0.05f, 0.05f, Kit.Dry(Ink), 8);
        // the hanger, curving back over the roof to the grip; the grip on its two sheaves, a clamp
        // (one smooth bow back from the roof's middle to the grip: through a few set points it kinked)
        var hang = new Vector3[11]; var hr = new float[11];
        for (int i = 0; i <= 10; i++) { float t = i / 10f; hang[i] = new Vector3(0f, Mathf.Lerp(F + 2.1f, -0.25f, t), -0.05f - 0.3f * Mathf.Sin(Mathf.PI * t)); hr[i] = Mathf.Lerp(0.075f, 0.065f, t); }
        Creature.Tube(m, hang, hr, t => steel, 10);
        Bevel(m, new Vector3(0f, -0.08f, -0.05f), new Vector3(0.26f, 0.34f, 0.5f), 0.05f, Shade(steel, 0.8f), I);
        foreach (int sz in new[] { -1, 1 }) Wheel(m, new Vector3(-0.17f, 0.05f, -0.05f + sz * 0.17f), Vector3.right, 0.11f, 0.06f, Ink, Shade(steel, 1.3f));
        Bevel(m, new Vector3(0.05f, 0.06f, -0.05f), new Vector3(0.08f, 0.12f, 0.26f), 0.02f, gold, I);
    }

    // =================================================================================================================
    // A lift chair (its old box model is the collider): two cushions on a bent tube frame, padded backs, arm rests, a
    // restraint bar hinged at the back with its footrest, the hanger bent to the grip on two sheaves. Facing +z, the grip
    // at the origin, the seat 'drop' below it.
    // =================================================================================================================
    public static void LiftChair(MeshBuilder m, float drop)
    {
        Color red = new Color(0.72f, 0.09f, 0.08f), steel = new Color(0.32f, 0.33f, 0.36f), gold = new Color(0.95f, 0.75f, 0.12f);
        Quaternion I = Quaternion.identity;
        float S = -drop;
        float[] thin = { 0.025f, 0.025f, 0.025f, 0.025f, 0.025f, 0.025f, 0.025f, 0.025f };
        Creature.Tube(m, new[] { new Vector3(-0.72f, S, 0.24f), new Vector3(-0.72f, S, -0.22f), new Vector3(-0.72f, S + 0.65f, -0.28f), new Vector3(-0.6f, S + 0.72f, -0.29f), new Vector3(0.6f, S + 0.72f, -0.29f), new Vector3(0.72f, S + 0.65f, -0.28f), new Vector3(0.72f, S, -0.22f), new Vector3(0.72f, S, 0.24f) }, thin, t => steel, 8);
        Cyl(m, new Vector3(-0.72f, S, 0.24f), new Vector3(0.72f, S, 0.24f), 0.025f, 0.025f, steel, 8);
        Cyl(m, new Vector3(-0.72f, S, -0.22f), new Vector3(0.72f, S, -0.22f), 0.025f, 0.025f, steel, 8);
        foreach (int sx in new[] { -1, 1 })
        {
            Bevel(m, new Vector3(sx * 0.35f, S + 0.06f, 0.01f), new Vector3(0.66f, 0.1f, 0.48f), 0.045f, red, I);
            Bevel(m, new Vector3(sx * 0.35f, S + 0.41f, -0.25f), new Vector3(0.64f, 0.56f, 0.08f), 0.035f, red, Quaternion.Euler(-6f, 0f, 0f));
            Creature.Tube(m, new[] { new Vector3(sx * 0.7f, S + 0.02f, 0.05f), new Vector3(sx * 0.7f, S + 0.3f, 0.08f), new Vector3(sx * 0.7f, S + 0.33f, 0.2f), new Vector3(sx * 0.7f, S + 0.3f, -0.2f) }, new[] { 0.022f, 0.022f, 0.022f, 0.022f }, t => steel, 6);
            // the restraint bar's arm, hinged at the back's top corner
            Creature.Tube(m, new[] { new Vector3(sx * 0.74f, S + 0.66f, -0.27f), new Vector3(sx * 0.74f, S + 0.62f, 0.2f), new Vector3(sx * 0.66f, S + 0.58f, 0.45f) }, new[] { 0.025f, 0.025f, 0.025f }, t => gold, 6);
            Bevel(m, new Vector3(sx * 0.35f, S - 0.43f, 0.42f), new Vector3(0.36f, 0.03f, 0.14f), 0.01f, Ink, I);
        }
        Cyl(m, new Vector3(-0.66f, S + 0.58f, 0.45f), new Vector3(0.66f, S + 0.58f, 0.45f), 0.025f, 0.025f, gold, 8);
        Cyl(m, new Vector3(0f, S + 0.58f, 0.45f), new Vector3(0f, S - 0.43f, 0.42f), 0.025f, 0.025f, gold, 8);
        Cyl(m, new Vector3(-0.6f, S - 0.43f, 0.42f), new Vector3(0.6f, S - 0.43f, 0.42f), 0.025f, 0.025f, gold, 8);
        // the hanger, bent back from the back's top to the grip; the grip on its sheaves
        Creature.Tube(m, new[] { new Vector3(0f, S + 0.72f, -0.29f), new Vector3(0f, S + 1.2f, -0.36f), new Vector3(0f, -0.7f, -0.34f), new Vector3(0f, -0.25f, -0.25f) }, new[] { 0.045f, 0.045f, 0.045f, 0.045f }, t => steel, 8);
        Bevel(m, new Vector3(0f, -0.06f, -0.25f), new Vector3(0.2f, 0.28f, 0.4f), 0.04f, Shade(steel, 0.8f), I);
        foreach (int sz in new[] { -1, 1 }) Wheel(m, new Vector3(-0.14f, 0.04f, -0.25f + sz * 0.13f), Vector3.right, 0.08f, 0.05f, Ink, Shade(steel, 1.3f));
    }
}
