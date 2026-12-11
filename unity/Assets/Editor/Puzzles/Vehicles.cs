// The vehicles' drawn models (2026-12-10; the user: "significant visual upgrades for all generated models for dinosaurs,
// monsters, planes, buildings, and so forth"). Each draws over the old blocky model, which stays as the collider (or, for
// the mantrips, the boxes stay): seats, decks, throttles, stop buttons and radio marks keep their places, and nothing a
// player stands on or bumps into has moved. Built with Bwm.Shapes (smooth surfaces, bevelled boxes, wheels, aerofoils).
using System;
using Bwm;
using UnityEngine;
using static Bwm.Shapes;

public static partial class Vehicles
{
    static readonly Color Tyre = new Color(0.07f, 0.07f, 0.08f), Steel = new Color(0.56f, 0.58f, 0.62f), Chrome = new Color(0.78f, 0.8f, 0.84f);
    static readonly Color Ink = new Color(0.12f, 0.12f, 0.14f), Leather = new Color(0.36f, 0.2f, 0.13f), Glass = new Color(0.55f, 0.74f, 0.88f);
    static readonly Color Cream = new Color(0.93f, 0.89f, 0.8f), Brass = new Color(0.9f, 0.7f, 0.28f), Timber = new Color(0.45f, 0.32f, 0.2f);
    static readonly Color NavRed = new Color(0.9f, 0.12f, 0.1f), NavGreen = new Color(0.1f, 0.75f, 0.25f);

    // =================================================================================================================
    // The pusher plane (WinterIsleAirport.AddPusher is its collider): an open two-seat pod with a bullet nose, a padded
    // coaming, an instrument panel and a curved windscreen; the engine's cowling rising behind to the propeller's shaft;
    // a tapered wing with rounded tips, a holly roundel and nav lights; twin booms to an H tail; spatted main wheels and
    // a steerable nose wheel; a missile tube under each wing. Facing +z, wheels on the ground at the origin.
    // =================================================================================================================
    public static void Plane(MeshBuilder body, MeshBuilder prop, Color hull, Color wings, Color trim)
    {
        Color inside = Kit.Dry(new Color(0.22f, 0.21f, 0.2f)), seat = Kit.Dry(Leather), panel = Kit.Dry(Ink);
        const float N = 3.2f, Z0 = -0.8f, Z1 = 2.2f, NoseLen = 1.35f, Rim = 0.62f, Wall = 0.05f;
        // the pod's section at z: half width, middle height, half height
        void Sec(float z, out float w, out float yc, out float hh)
        {
            w = 0.56f; yc = 0.835f; hh = 0.335f;
            if (z > Z1) { float k = Mathf.Clamp01((z - Z1) / NoseLen), f = Mathf.Sqrt(Mathf.Max(0f, 1f - k * k)); w *= f; hh *= f; yc += 0.05f * k; }
        }
        Vector3 PodPoint(float z, float a, float inset)
        {
            Sec(z, out float w, out float yc, out float hh);
            Vector2 q = Super(a, N);
            return new Vector3(q.x * Mathf.Max(0f, w - inset), yc + q.y * Mathf.Max(0f, hh - inset), z);
        }
        Color HullAt(Vector3 p)
        {
            Sec(p.z, out _, out float yc, out float hh);
            float y = (p.y - yc) / Mathf.Max(hh, 1e-3f);
            if (p.z > Z1 + NoseLen * 0.8f) return trim;                       // the nose's tip
            if (y > -0.32f && y < -0.12f) return trim;                       // the cheatline
            if (y > -0.4f && y < -0.32f) return Shade(trim, 0.7f);
            return hull;
        }
        Vector3 Axis(float u, float v, float z) { Sec(z, out _, out float yc, out _); return new Vector3(0f, yc, z); }
        // the nose, closed, from the cockpit's front to its tip
        Surface(body, (u, v) => PodPoint(Z1 + NoseLen * u, 2f * Mathf.PI * v, 0f), 14, 32, (u, v) => HullAt(PodPoint(Z1 + NoseLen * u, 2f * Mathf.PI * v, 0f)), (u, v) => Axis(u, v, Z1 + NoseLen * u));
        // the tub: open above the rim, an outer skin and an inner one
        float Around(float v) => Rim - v * (Mathf.PI + 2f * Rim);
        Surface(body, (u, v) => PodPoint(Mathf.Lerp(Z0, Z1, u), Around(v), 0f), 18, 26, (u, v) => HullAt(PodPoint(Mathf.Lerp(Z0, Z1, u), Around(v), 0f)), (u, v) => Axis(u, v, Mathf.Lerp(Z0, Z1, u)));
        Surface(body, (u, v) => PodPoint(Mathf.Lerp(Z0, Z1, u), Around(v), Wall), 18, 26, (u, v) => inside, (u, v) => Axis(u, v, Mathf.Lerp(Z0, Z1, u)), true);
        // the rim's padded coaming, both sides, and the bulkheads: the panel in front, the firewall behind
        foreach (float a in new[] { Rim, -Mathf.PI - Rim })
        {
            var rim = new Vector3[13]; var rr = new float[13];
            for (int i = 0; i <= 12; i++) { rim[i] = PodPoint(Mathf.Lerp(Z0 + 0.02f, Z1 - 0.02f, i / 12f), a, Wall * 0.5f); rr[i] = 0.045f; }
            Creature.Tube(body, rim, rr, t => seat, 8);
        }
        foreach (var (z, n, c) in new[] { (Z1, Vector3.back, panel), (Z0, Vector3.forward, Kit.Dry(Shade(Leather, 0.8f))) })
        {
            Sec(z, out _, out float yc, out _);
            Vector3 mid = new Vector3(0f, yc, z);
            for (int k = 0; k < 32; k++)
            {
                float a0 = 2f * Mathf.PI * k / 32, a1 = 2f * Mathf.PI * (k + 1) / 32;
                Creature.SQuad(body, mid, PodPoint(z, a0, 0f), PodPoint(z, a1, 0f), mid, n, n, n, n, c, c, c, c);
            }
        }
        // the panel: a shelf along its top (the radio's place, WinterIsleAirport's front mark), dials, a compass
        Bevel(body, new Vector3(0f, 1.13f, Z1 - 0.06f), new Vector3(0.9f, 0.06f, 0.14f), 0.02f, panel, Quaternion.identity);
        foreach (float x in new[] { -0.3f, -0.1f, 0.1f, 0.3f })
        {
            Vector3 d = new Vector3(x, 0.98f, Z1 - 0.012f);
            Disc(body, d, Vector3.back, 0.065f, Kit.Dry(Shade(Chrome, 0.8f)), 14);
            Disc(body, d + Vector3.back * 0.004f, Vector3.back, 0.052f, Kit.Dry(Cream), 14);
            Cyl(body, d + Vector3.back * 0.005f, d + Vector3.back * 0.006f + new Vector3(0.03f, 0.025f, 0f), 0.006f, 0.004f, Kit.Dry(NavRed), 4, false, false);
        }
        Creature.Ellipsoid(body, new Vector3(0f, 0.86f, Z1 - 0.05f), new Vector3(0.06f, 0.06f, 0.05f), Quaternion.identity, d => Kit.Dry(Ink), 10, 6);
        // the stick, between the pilot's knees
        Cyl(body, new Vector3(0f, 0.56f, 1.86f), new Vector3(0f, 0.93f, 1.78f), 0.022f, 0.018f, Kit.Dry(Ink), 8);
        Creature.Ellipsoid(body, new Vector3(0f, 0.95f, 1.78f), new Vector3(0.035f, 0.05f, 0.035f), Quaternion.identity, d => Kit.Dry(Ink), 8, 6);
        // the seats: cushioned pans with low side bolsters (no backs: a back would stand where the seated player's eyes are),
        // and a console beside the back seat for the passenger's radio (WinterIsleAirport's back mark)
        foreach (Vector3 s in new[] { WinterIsleAirport.FrontSeat, WinterIsleAirport.BackSeat })
        {
            Bevel(body, new Vector3(s.x, s.y - 0.06f, s.z), new Vector3(0.62f, 0.12f, 0.58f), 0.04f, seat, Quaternion.identity);
            foreach (int sx in new[] { -1, 1 })
                Bevel(body, new Vector3(sx * 0.29f, s.y - 0.01f, s.z), new Vector3(0.06f, 0.1f, 0.52f), 0.025f, Kit.Dry(Shade(Leather, 0.85f)), Quaternion.identity);
            Bevel(body, new Vector3(s.x, (0.56f + s.y - 0.12f) * 0.5f, s.z), new Vector3(0.5f, s.y - 0.12f - 0.56f, 0.46f), 0.02f, inside, Quaternion.identity);
        }
        Bevel(body, new Vector3(0f, 0.71f, 0.72f), new Vector3(0.9f, 0.32f, 0.08f), 0.02f, Kit.Dry(Shade(hull, 0.85f)), Quaternion.identity);      // the step between the seats
        Bevel(body, new Vector3(0.36f, 0.86f, 0.72f), new Vector3(0.14f, 0.56f, 0.14f), 0.025f, panel, Quaternion.identity);
        // the windscreen: curved round the nose, raked back, framed
        {
            Vector3 Wsc(float u, float v) { float x = Mathf.Lerp(-0.5f, 0.5f, u); return new Vector3(x, Mathf.Lerp(1.12f, 1.55f, v), Mathf.Lerp(2.34f, 2.14f, v) - 0.14f * x * x); }
            Surface(body, Wsc, 10, 3, (u, v) => Glass, (u, v) => Wsc(u, v) + new Vector3(0f, 0f, -1f));
            Surface(body, (u, v) => Wsc(u, v) + new Vector3(0f, 0f, -0.012f), 10, 3, (u, v) => Kit.Dry(Shade(Glass, 0.8f)), (u, v) => Wsc(u, v) + new Vector3(0f, 0f, 1f));
            var top = new Vector3[11]; var tr = new float[11];
            for (int i = 0; i <= 10; i++) { top[i] = Wsc(i / 10f, 1f); tr[i] = 0.018f; }
            Creature.Tube(body, top, tr, t => Ink, 6);
            foreach (float u in new[] { 0f, 1f }) Cyl(body, Wsc(u, 0f), Wsc(u, 1f), 0.02f, 0.018f, Ink, 6);
        }
        // the engine's cowling: from the pod's section, rising to the shaft
        {
            float Ez(float u) => Mathf.Lerp(Z0, -1.72f, u);
            void Cow(float u, out float w, out float yc, out float hh, out float n)
            {
                float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.45f)), b = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.45f) / 0.55f));
                w = Mathf.Lerp(Mathf.Lerp(0.56f, 0.52f, a), 0.24f, b);
                yc = Mathf.Lerp(Mathf.Lerp(0.835f, 1.2f, a), WinterIsleAirport.PropellerAt.y, b);
                hh = Mathf.Lerp(Mathf.Lerp(0.335f, 0.6f, a), 0.24f, b);
                n = Mathf.Lerp(N, 2f, b);
            }
            Vector3 C(float u, float v) { Cow(u, out float w, out float yc, out float hh, out float n); Vector2 q = Super(2f * Mathf.PI * v, n); return new Vector3(q.x * w, yc + q.y * hh, Ez(u)); }
            Surface(body, C, 14, 32, (u, v) =>
            {
                Vector3 p = C(u, v);
                bool louvre = Mathf.Abs(p.x) > 0.3f && p.y > 0.9f && p.y < 1.55f && u > 0.2f && u < 0.6f && Mathf.Repeat(p.y * 14f, 1f) < 0.35f;
                return louvre ? Ink : u > 0.82f ? Shade(hull, 0.8f) : hull;
            }, (u, v) => { Cow(u, out _, out float yc, out _, out _); return new Vector3(0f, yc, Ez(u)); });
            Disc(body, new Vector3(0f, WinterIsleAirport.PropellerAt.y, -1.72f), Vector3.back, 0.24f, Ink, 16);
            BevelFoot(body, new Vector3(0f, 1.74f, -1.15f), new Vector3(0.34f, 0.14f, 0.42f), 0.05f, Shade(hull, 0.9f));      // an air scoop
            Disc(body, new Vector3(0f, 1.81f, -0.94f), Vector3.forward, 0.06f, Ink, 10);
            foreach (int sx in new[] { -1, 1 })
                for (int k = 0; k < 2; k++)
                {
                    Vector3 a = new Vector3(sx * 0.5f, 1.0f, -1.05f - k * 0.22f);
                    Cyl(body, a, a + new Vector3(sx * 0.12f, -0.1f, -0.05f), 0.045f, 0.04f, Shade(Steel, 0.6f), 8, false, true, Ink);
                }
            Cyl(body, new Vector3(0f, WinterIsleAirport.PropellerAt.y, -1.72f), new Vector3(0f, WinterIsleAirport.PropellerAt.y, -1.9f), 0.06f, 0.06f, Steel, 10);      // the shaft
        }
        // the wings: a tapered aerofoil each side from the pod's wall, rounded tips; trim at the tips, a holly roundel, the
        // ailerons' hinge line, nav lights (red to port, green to starboard)
        foreach (int sx in new[] { -1, 1 })
        {
            Vector3 root = new Vector3(sx * 0.54f, 0.78f, 0.35f), tip = new Vector3(sx * 5.5f, 0.98f, 0.18f);
            Foil(body, root, tip, Vector3.back, new Vector3(-sx * 0.035f, 1f, 0f), 1.5f, 1.12f, 0.13f, (s, c, top) =>
            {
                float x = Mathf.Lerp(0.5f, 5.5f, s);
                if (x > 4.95f) return trim;
                if (top)
                {
                    float dx = x - 3.5f, dz = (c - 0.42f) * 1.35f, d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d < 0.14f) return NavRed;
                    if (d < 0.36f) return new Color(0.1f, 0.42f, 0.18f);
                    if (d < 0.44f) return Cream;
                }
                if (x > 2.4f && Mathf.Abs(c - 0.74f) < 0.015f) return Shade(wings, 0.65f);
                return wings;
            }, 22, 12);
            Creature.Ellipsoid(body, tip + new Vector3(sx * -0.06f, 0f, -0.25f), new Vector3(0.05f, 0.04f, 0.09f), Quaternion.identity, d => sx < 0 ? NavRed : NavGreen, 8, 6);
            // a boom: from the wing back to the tail, tapering, with a trim band
            var boom = new Vector3[9]; var br = new float[9];
            for (int i = 0; i <= 8; i++) { float f = i / 8f; boom[i] = new Vector3(sx * 1.75f, Mathf.Lerp(0.88f, 1.0f, f), Mathf.Lerp(0.55f, -6.45f, f)); br[i] = i == 0 ? 0.06f : i == 8 ? 0.04f : Mathf.Lerp(0.13f, 0.085f, f); }
            Creature.Tube(body, boom, br, f => f > 0.7f && f < 0.78f ? trim : hull, 12, true);
            // its fin: swept, the rudder's hinge line
            Foil(body, new Vector3(sx * 1.75f, 0.95f, -5.42f), new Vector3(sx * 1.75f, 2.18f, -5.78f), Vector3.back, Vector3.right, 1.0f, 0.62f, 0.11f,
                 (s, c, top) => Mathf.Abs(c - 0.66f) < 0.02f ? Shade(trim, 0.6f) : s > 0.85f ? Shade(trim, 1.12f) : trim, 8, 10, 0.18f);
            // the main wheel: a spat over it, a strut to the wing's underside
            Vector3 hub = new Vector3(sx * 1.0f, 0.25f, -0.5f);
            Wheel(body, hub, Vector3.right, 0.25f, 0.16f, Tyre, Chrome);
            Creature.Ellipsoid(body, hub + new Vector3(0f, 0.04f, -0.02f), new Vector3(0.11f, 0.3f, 0.44f), Quaternion.identity, d => hull, 14, 8, 0f, Mathf.PI * 0.52f);
            Cyl(body, hub + new Vector3(-sx * 0.04f, 0.28f, 0f), new Vector3(sx * 0.72f, 0.72f, -0.42f), 0.04f, 0.035f, Steel, 8);
            Cyl(body, hub + new Vector3(-sx * 0.04f, 0.26f, 0.1f), new Vector3(sx * 0.62f, 0.7f, 0.05f), 0.025f, 0.022f, Steel, 6);
            // the missile tube (DinoDriver.Missile fires from 3.2 m out, 0.4 m up): rings, a pylon, the missile's nose
            Vector3 t0 = new Vector3(sx * 3.2f, 0.55f, -1.0f), t1 = new Vector3(sx * 3.2f, 0.55f, 0.5f);
            Cyl(body, t0, t1, 0.15f, 0.15f, Ink, 14, true, false);
            foreach (float z in new[] { -0.95f, 0.45f }) Torus(body, new Vector3(sx * 3.2f, 0.55f, z), Vector3.forward, 0.15f, 0.025f, trim, 14, 6);
            Disc(body, t1, Vector3.forward, 0.15f, Ink, 14);
            Cyl(body, t1 + Vector3.back * 0.05f, t1 + Vector3.forward * 0.24f, 0.11f, 0f, trim, 12, false, false);
            Bevel(body, new Vector3(sx * 3.2f, 0.71f, -0.25f), new Vector3(0.07f, 0.1f, 0.9f), 0.02f, Steel, Quaternion.identity);
        }
        // the tailplane between the fins, the elevator's hinge line
        foreach (int sx in new[] { -1, 1 })
            Foil(body, new Vector3(0f, 2.12f, -5.5f), new Vector3(sx * 1.98f, 2.12f, -5.56f), Vector3.back, Vector3.up, 0.9f, 0.78f, 0.1f,
                 (s, c, top) => Mathf.Abs(c - 0.68f) < 0.02f ? Shade(wings, 0.65f) : wings, 8, 10, 0f);
        // the nose wheel: a fork and a strut up into the pod; a landing light in the nose
        {
            Vector3 hub = new Vector3(0f, 0.22f, 2.55f);
            Wheel(body, hub, Vector3.right, 0.22f, 0.13f, Tyre, Chrome);
            foreach (int sx in new[] { -1, 1 }) Cyl(body, hub + new Vector3(sx * 0.09f, 0f, 0f), new Vector3(sx * 0.05f, 0.46f, 2.5f), 0.02f, 0.02f, Steel, 6);
            Cyl(body, new Vector3(0f, 0.44f, 2.5f), new Vector3(0f, 0.62f, 2.45f), 0.04f, 0.04f, Steel, 8);
            Creature.Ellipsoid(body, new Vector3(0f, 0.75f, 3.36f), new Vector3(0.09f, 0.06f, 0.06f), Quaternion.identity, d => Cream, 10, 6);
        }

        // ---- the propeller (its own mesh about the shaft's end, turned about z by Winter Walk): two twisted blades of
        // laminated wood with brass tips, and a spinner pointing back ----
        foreach (int sgn in new[] { -1, 1 })
        {
            Quaternion pitch = Quaternion.AngleAxis(28f * sgn, Vector3.up);
            Vector3 lead = pitch * new Vector3(-0.08f * sgn, 0f, 0f), back2 = pitch * new Vector3(sgn, 0f, 0f), up2 = pitch * Vector3.forward;
            Foil(prop, lead + new Vector3(0f, 0.1f * sgn, 0f), lead + new Vector3(0.02f * sgn, 1.1f * sgn, 0f), back2, up2, 0.2f, 0.11f, 0.14f,
                 (s, c, top) => s > 0.86f ? Brass : Mathf.Repeat(c * 9f + s * 2f, 1f) < 0.5f ? Shade(Timber, 0.85f) : Shade(Timber, 0.75f), 10, 8, 0.15f);
        }
        Creature.Ellipsoid(prop, new Vector3(0f, 0f, -0.06f), new Vector3(0.17f, 0.17f, 0.34f), Quaternion.identity, d => d.z < -0.2f ? trim : Brass, 16, 10, 0f, Mathf.PI);
    }
}
