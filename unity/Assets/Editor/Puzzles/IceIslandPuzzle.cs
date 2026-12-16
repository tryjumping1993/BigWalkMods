// The Ice Island (a scenery pack, 2026-12-16). The user: "another branch that adds a floating ice island in the sky, roughly at the
// height of the summit and only reachable by plane or jetpack that features three very difficult puzzles, one centered around blindly
// navigating icy paths with the help of your friends. Another that requires pushing ice blocks of proper symbol into the right places
// (the blocks can only be pushed in four directions depending on what sides the player has access to), and only one player can know where
// the blocks need to pushed by viewing a top-down map of the grid in an isolated room that they have to communicate the information to
// another player who is also isolated from the puzzle, but can communicate information. The other playersove the blocks. The third puzzle
// involves rolling snowballs of proper symbol down an ice ramp into the proper slots, sort of like peggle. The ice island should be rather
// large, about a fifth of the footprint of the winter island and it should be offset from the center, floating above the airport."
//
// A disc of ice some 330 m in radius (0.35 km2; the Winter Isle has 1.78) with its top at the summit's 600 m, hanging over the airfield: rolling
// snow, a level runway of packed snow across its south, a crown of great spires round a glowing heart in the middle, a frozen tarn, groves
// of ice firs, loose floes drifting round its rim, and under it a keel of hanging ice that the airfield sees. Nothing leads up to it: no path, lift,
// teleporter or rope. Its three puzzles (BlackIce, FrozenFreight, SnowballDrop) are packs of their own on the flats laid here (IceIsle.Flats).
//
// The ground's pieces are NOT named "Island ...": the plugin takes that name for the Winter Isle's own ground, whose tracks, climate and
// rescues go by place on the map, and the airfield lies under here. Sun shadows do not reach that far down, so the airfield stays lit.
using System;
using System.Collections.Generic;
using Bwm;
using UnityEngine;

// Its shape, for the pack itself and for the puzzles that stand on it. Local metres: x east, z north from its middle
public static class IceIsle
{
    public static readonly Vector2 Middle = new Vector2(-600f, -880f);
    public const float Level = 600f;             // the sea to its flats
    public const float Size = 330f;              // its radius, more or less
    public static readonly Vector2 BlackIce = new Vector2(-178f, 40f), Freight = new Vector2(60f, 190f), Drop = new Vector2(205f, 15f);
    public const float RunwayZ = -205f, RunwayHalf = 125f, RunwayWide = 14f;
    public static readonly Vector2 Tarn = new Vector2(-75f, 165f);
    public const float TarnR = 46f;

    public struct Flat { public float x, z, hx, hz, blend; public Flat(float x, float z, float hx, float hz, float blend) { this.x = x; this.z = z; this.hx = hx; this.hz = hz; this.blend = blend; } }
    public static readonly Flat[] Flats =
    {
        new Flat(0f, RunwayZ, RunwayHalf + 6f, RunwayWide + 3f, 30f),
        new Flat(10f, -168f, 34f, 22f, 20f),                             // where planes stand
        new Flat(0f, 0f, 34f, 34f, 26f),                                 // the crown
        new Flat(BlackIce.x, BlackIce.y, 27f, 31f, 24f),
        new Flat(Freight.x, Freight.y, 31f, 28f, 24f),
        new Flat(Drop.x, Drop.y, 22f, 36f, 24f),
    };

    static float N(float x, float z, float size, float seed) => Mathf.PerlinNoise(x / size + 137.3f + seed, z / size + 61.7f + seed * 1.7f) * 2f - 1f;
    public static float Rim(float angle)
    {
        float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
        return Size * (1f + 0.085f * N(c * 100f, s * 100f, 62f, 3f) + 0.045f * N(c * 100f, s * 100f, 21f, 9f) + 0.016f * N(c * 100f, s * 100f, 6f, 5f));
    }
    // the top's height over Level
    public static float Height(float x, float z)
    {
        float h = 8.5f * N(x, z, 125f, 0f) + 2.6f * N(x, z, 41f, 2f) + 0.45f * N(x, z, 11f, 4f);
        float t = Mathf.Sqrt((x - Tarn.x) * (x - Tarn.x) + (z - Tarn.y) * (z - Tarn.y)) + 5f * N(x, z, 23f, 8f);
        h = Mathf.Lerp(-2.2f, h, Mathf.SmoothStep(0f, 1f, (t - TarnR) / 26f));
        foreach (Flat f in Flats)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(x - f.x) - f.hx), dz = Mathf.Max(0f, Mathf.Abs(z - f.z) - f.hz);
            h = Mathf.Lerp(0f, h, Mathf.SmoothStep(0f, 1f, Mathf.Sqrt(dx * dx + dz * dz) / f.blend));
        }
        float r = Mathf.Sqrt(x * x + z * z), edge = Rim(Mathf.Atan2(z, x)) - r;      // (it falls away to its rim, broken)
        float over = Mathf.Clamp01(1f - edge / (24f + 10f * N(x, z, 30f, 6f)));
        return h - over * over * (9f + 4f * N(x, z, 17f, 7f));
    }
    public static bool OnTarn(float x, float z) => Mathf.Sqrt((x - Tarn.x) * (x - Tarn.x) + (z - Tarn.y) * (z - Tarn.y)) + 5f * N(x, z, 23f, 8f) < TarnR + 2f;
    // how much snow lies there (a half: where it ends): none on the tarn, and here and there the wind has scoured the blue ice bare
    public static float Snowed(float x, float z)
    {
        float tarn = (Mathf.Sqrt((x - Tarn.x) * (x - Tarn.x) + (z - Tarn.y) * (z - Tarn.y)) + 5f * N(x, z, 23f, 8f) - TarnR) / 9f + 0.5f;
        float scour = 0.5f + (0.36f - (0.75f * N(x * 0.6f + z * 0.8f, (z * 0.6f - x * 0.8f) * 2.6f, 46f, 12f) + 0.35f * N(x, z, 13f, 15f))) * 2.2f;
        return Mathf.Clamp01(Mathf.Min(tarn, Mathf.Max(scour, 1f - FromFlats(x, z) / 10f)));
    }
    // how far a place is from every flat's edge (below 0: on one)
    public static float FromFlats(float x, float z)
    {
        float best = 1e9f;
        foreach (Flat f in Flats) best = Mathf.Min(best, Mathf.Max(Mathf.Abs(x - f.x) - f.hx, Mathf.Abs(z - f.z) - f.hz));
        return best;
    }

    public static Material Ice(PuzzleBuilder b, string name, float snowLine = 0.62f, float scale = 1f, bool local = false, Action<Material> more = null)
        => b.ShaderMaterial("BWM/Ice", name, m => { m.SetFloat("_SnowLine", snowLine); m.SetFloat("_Scale", scale); m.SetFloat("_Local", local ? 1f : 0f); more?.Invoke(m); });

    // a triangle whose front is the side 'out' points to, flat-shaded
    public static void Face(MeshBuilder mb, Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Color colour)
    {
        Vector3 n = Vector3.Cross(b - a, c - a);
        if (n.sqrMagnitude < 1e-9f) return;
        if (Vector3.Dot(n, outward) >= 0f) mb.Tri(a, b, c, colour); else mb.Tri(a, c, b, colour);
    }

    // A spire of ice: a leaning prism of five to seven uneven sides, tapering, with a slanted point
    public static void Spire(MeshBuilder mb, Vector3 foot, Vector3 up, float height, float radius, int seed, Color tint, float snow = 1f)
    {
        var random = new System.Random(seed * 7919 + 13);
        float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
        up.Normalize();
        Vector3 side = Vector3.Cross(up, Mathf.Abs(up.y) < 0.9f ? Vector3.up : Vector3.right).normalized, fore = Vector3.Cross(side, up);
        int n = 5 + random.Next(3);
        float turn = R(0f, 6.28f), shoulder = R(0.62f, 0.8f), taper = R(0.6f, 0.82f);
        var low = new Vector3[n]; var high = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            float a = turn + (i + R(-0.28f, 0.28f)) * 6.2832f / n, r = radius * R(0.78f, 1.15f);
            Vector3 d = side * Mathf.Cos(a) + fore * Mathf.Sin(a);
            low[i] = foot + d * r; high[i] = foot + d * r * taper + up * height * (shoulder + R(-0.07f, 0.07f));
        }
        Vector3 tip = foot + up * height + (side * R(-0.35f, 0.35f) + fore * R(-0.35f, 0.35f)) * radius;
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            Vector3 mid = (low[i] + low[j]) * 0.5f - foot; Color c = tint * R(0.86f, 1.12f); c.a = snow;
            Face(mb, low[i], low[j], high[j], mid, c); Face(mb, low[i], high[j], high[i], mid, c);
            c = tint * R(0.95f, 1.2f); c.a = snow;
            Face(mb, high[i], high[j], tip, (high[i] + high[j]) * 0.5f - (foot + up * height * shoulder * 0.8f), c);
        }
    }

    // An icicle hanging from 'root'
    public static void Icicle(MeshBuilder mb, Vector3 root, float length, float radius, int seed, Color tint)
    {
        var random = new System.Random(seed * 104729 + 7);
        float turn = (float)random.NextDouble() * 6.28f; const int n = 6;
        Vector3 tip = root + new Vector3(((float)random.NextDouble() - 0.5f) * radius, -length, ((float)random.NextDouble() - 0.5f) * radius);
        for (int k = 0; k < 2; k++)
        {
            float y0 = k == 0 ? radius * 0.8f : -length * 0.34f, y1 = k == 0 ? -length * 0.34f : -length, r0 = k == 0 ? radius : radius * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float a0 = turn + i * 6.2832f / n, a1 = turn + (i + 1) * 6.2832f / n;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)), o = d0 + d1;
                Vector3 p0 = root + d0 * r0 + Vector3.up * y0, p1 = root + d1 * r0 + Vector3.up * y0;
                if (k == 1) { Face(mb, p0, p1, tip, o, tint); continue; }
                Vector3 q0 = root + d0 * radius * 0.5f + Vector3.up * y1, q1 = root + d1 * radius * 0.5f + Vector3.up * y1;
                Face(mb, p0, p1, q1, o, tint); Face(mb, p0, q1, q0, o, tint);
            }
        }
    }

    // A fir of ice: tiers of drooping blades round a stem
    public static void Fir(MeshBuilder mb, Vector3 foot, float height, int seed)
    {
        var random = new System.Random(seed * 6151 + 3);
        float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
        Color tint = new Color(R(0.85f, 1.05f), R(0.98f, 1.1f), R(1.02f, 1.15f), 0.75f);
        Spire(mb, foot - Vector3.up * 0.4f, Vector3.up, height * 0.5f, height * 0.035f, seed, tint, 0f);
        int tiers = 5; const int n = 9;
        for (int k = 0; k < tiers; k++)
        {
            float y = height * (0.14f + 0.165f * k), r = height * 0.26f * (1f - 0.18f * k) * R(0.92f, 1.08f), t = height * (0.3f - 0.02f * k), turn = R(0f, 6.28f);
            Vector3 apex = foot + Vector3.up * (y + t), under = foot + Vector3.up * (y + t * 0.3f);
            for (int i = 0; i < n; i++)
            {
                float a0 = turn + i * 6.2832f / n, a1 = a0 + 6.2832f / n, am = (a0 + a1) * 0.5f, rr = r * R(0.85f, 1.15f);
                Vector3 v0 = foot + new Vector3(Mathf.Cos(a0) * r * 0.62f, y + t * 0.16f, Mathf.Sin(a0) * r * 0.62f), v1 = foot + new Vector3(Mathf.Cos(a1) * r * 0.62f, y + t * 0.16f, Mathf.Sin(a1) * r * 0.62f);
                Vector3 p = foot + new Vector3(Mathf.Cos(am) * rr, y - t * 0.1f, Mathf.Sin(am) * rr);
                Color c = tint * R(0.9f, 1.1f); c.a = tint.a; Color d = tint * 0.7f; d.a = 0f;
                Face(mb, apex, v0, p, Vector3.up + (p - foot) * 0.1f, c); Face(mb, apex, p, v1, Vector3.up + (p - foot) * 0.1f, c);
                Face(mb, under, v0, p, Vector3.down, d); Face(mb, under, p, v1, Vector3.down, d);
            }
        }
    }
}

public sealed class IceIslandPuzzle : PuzzleDef
{
    public override string Name => "IceIsland";
    public override int PuzzleType => 2;
    public override bool Underground => true;            // (the ground under it is the airfield's: it takes none)
    public override float? FixedHeight => IceIsle.Level;
    public override Vector2? FixedSite => IceIsle.Middle;
    public override Vector2 Footprint => new Vector2(680f, 680f);

    const int Around = 320, Rings = 84, Sectors = 8;
    static readonly Color Blue = new Color(0.92f, 1f, 1.06f, 1f), Teal = new Color(0.82f, 1.08f, 1.02f, 1f), Violet = new Color(1.02f, 0.94f, 1.14f, 1f);
    PuzzleBuilder b;
    static int Sector(float x, float z) => Mathf.Clamp((int)((Mathf.Atan2(z, x) / 6.2832f + 0.5f) * Sectors), 0, Sectors - 1);

    Piece Put(string name, Mesh mesh, Material m, bool solid = true)
    {
        Piece p = b.MeshPiece(name, mesh, m, solid);
        p.Transform.position = b.WorldPoint(0f, 0f, 0f, false);
        return p;
    }

    // ring k of the top, as a share of the way to the rim: closer together towards it
    static float Share(int k) { float t = k / (float)Rings; return t < 0.72f ? t / 0.72f * 0.86f : 0.86f + (t - 0.72f) / 0.28f * 0.14f; }

    public override void Build(PuzzleBuilder builder)
    {
        b = builder;
        b.DebugTeleport(10f, -160f, 1.5f);
        Material ground = IceIsle.Ice(b, "Ice Ground", 0.6f, 2.4f), keel = IceIsle.Ice(b, "Ice Keel", 2f, 9f, false, m => { m.SetFloat("_Light", 0.04f); m.SetFloat("_Cracks", 1.4f); });
        Material spires = IceIsle.Ice(b, "Ice Spires", 0.5f, 1.7f, false, m => m.SetFloat("_Light", 0.05f)), crown = IceIsle.Ice(b, "Ice Crown", 0.5f, 2.2f, false, m => m.SetFloat("_Light", 0.16f)), bare = IsleKit.Bare(b);
        Material glow = b.ShaderMaterial("BWM/FairyLight", "Ice Lights"), crystal = b.ShaderMaterial("BWM/Crystal", "Ice Heart", m => { m.SetFloat("_Glow", 1.9f); m.SetFloat("_Pulse", 0.25f); m.SetFloat("_Speed", 0.6f); });

        Top(ground);
        Keel(keel);
        Furniture(spires, crown, bare, glow, crystal);      // (ice holds a little light of its own: by day nothing, at night what there is to see by)
        Floes(ground);
    }

    void Top(Material ground)
    {
        float area = 0f, low = 99f, high = -99f;
        for (int s = 0; s < Sectors; s++)
            foreach (bool outer in new[] { false, true })
            {
                int a0 = s * Around / Sectors, a1 = (s + 1) * Around / Sectors, k0 = outer ? Rings / 2 : 0, k1 = outer ? Rings : Rings / 2, w = a1 - a0 + 1;
                var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
                for (int k = k0; k <= k1; k++)
                    for (int a = a0; a <= a1; a++)
                    {
                        float ang = (a / (float)Around - 0.5f) * 6.2832f, r = Mathf.Max(0.001f, Share(k)) * IceIsle.Rim(ang), x = Mathf.Cos(ang) * r, z = Mathf.Sin(ang) * r, h = IceIsle.Height(x, z);
                        const float e = 1.2f;
                        v.Add(new Vector3(x, h, z));
                        n.Add(new Vector3(IceIsle.Height(x - e, z) - IceIsle.Height(x + e, z), 2f * e, IceIsle.Height(x, z - e) - IceIsle.Height(x, z + e)).normalized);
                        c.Add(new Color(0.9f, 1.03f, 1.06f, IceIsle.Snowed(x, z)));
                        low = Mathf.Min(low, h); high = Mathf.Max(high, h);
                    }
                for (int k = 0; k < k1 - k0; k++)
                    for (int a = 0; a < w - 1; a++)
                    {
                        int p = k * w + a, q = p + 1, u = p + w, o = u + 1;
                        foreach (int[] f in new[] { new[] { p, q, u }, new[] { q, o, u } })
                        {
                            Vector3 up = Vector3.Cross(v[f[1]] - v[f[0]], v[f[2]] - v[f[0]]);
                            if (up.sqrMagnitude < 1e-8f) continue;
                            area += Mathf.Abs(up.y) * 0.5f;
                            t.Add(f[0]); if (up.y > 0f) { t.Add(f[1]); t.Add(f[2]); } else { t.Add(f[2]); t.Add(f[1]); }
                        }
                    }
                var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
                Put("Ice Isle Ground " + s + (outer ? " Rim" : " Middle"), mesh, ground);
            }
        Debug.Log("[BWM] the ice island: " + (area / 1e6f).ToString("0.00") + " km2, from " + low.ToString("0.0") + " to " + high.ToString("0.0") + " m about " + IceIsle.Level + " m");
    }

    // The underside: a broken cliff round the rim, then a keel that deepens to the middle, with great hanging spikes
    void Keel(Material m)
    {
        const int around = 160, rings = 30;
        var random = new System.Random(4711);
        var spikes = new List<(float x, float z, float r, float l)>();
        for (int i = 0; i < 90; i++)
        {
            float a = (float)random.NextDouble() * 6.2832f, s = Mathf.Sqrt((float)random.NextDouble()) * 0.93f, r = s * IceIsle.Size * 0.95f;
            spikes.Add((Mathf.Cos(a) * r, Mathf.Sin(a) * r, 9f + 15f * (float)random.NextDouble(), (12f + 46f * (float)random.NextDouble()) * (1.15f - 0.6f * s)));
        }
        Vector3 P(int k, int a)
        {
            float ang = (a / (float)around - 0.5f) * 6.2832f, rim = IceIsle.Rim(ang), x, z;
            if (k == 0) { x = Mathf.Cos(ang) * rim; z = Mathf.Sin(ang) * rim; return new Vector3(x, IceIsle.Height(x, z), z); }      // (shares the top's edge)
            float j = Mathf.PerlinNoise(a * 0.37f + 9f, k * 2.1f);
            if (k <= 3)
            {
                float r = rim * (1.012f - 0.018f * (k - 1) + 0.022f * (j - 0.5f)); x = Mathf.Cos(ang) * r; z = Mathf.Sin(ang) * r;
                return new Vector3(x, -13f - 8f * k - 9f * (j - 0.5f), z);
            }
            float share = 1f - (k - 3) / (float)(rings - 3), rr = rim * 0.965f * share; x = Mathf.Cos(ang) * rr; z = Mathf.Sin(ang) * rr;
            float deep = 38f + 78f * Mathf.Pow(1f - share, 0.75f) * (0.75f + 0.7f * Mathf.PerlinNoise(x / 90f + 40f, z / 90f + 11f)) + 13f * (Mathf.PerlinNoise(x / 19f + 3f, z / 19f + 70f) - 0.5f);
            foreach (var s in spikes) { float d = Mathf.Sqrt((x - s.x) * (x - s.x) + (z - s.z) * (z - s.z)) / s.r; if (d < 1f) deep += s.l * (1f - d) * (1f - d * 0.5f); }
            return new Vector3(x, -deep, z);
        }
        float deepest = 0f;
        for (int s = 0; s < Sectors; s++)
        {
            var mb = new MeshBuilder();
            for (int a = s * around / Sectors; a < (s + 1) * around / Sectors; a++)
                for (int k = 0; k < rings; k++)
                {
                    Vector3 p = P(k, a), q = P(k, a + 1), u = P(k + 1, a), o = P(k + 1, a + 1);
                    deepest = Mathf.Min(deepest, u.y);
                    Vector3 hint = k < 3 ? new Vector3(p.x, 0f, p.z) : Vector3.down;
                    float j = Mathf.PerlinNoise(a * 0.9f, k * 0.8f + 5f); float lit = 1.25f - 0.85f * Mathf.Clamp01((k - 2) / 14f), hang = Mathf.Clamp01(0.5f + (P(k, a).y - (P(Mathf.Max(0, k - 2), a).y + P(Mathf.Min(rings, k + 2), a).y) * 0.5f) * -0.035f);      // (the light comes through its rim; its folds are dark)
                    Color c = Color.Lerp(Teal, Blue, j) * (0.8f + 0.3f * j) * lit * (0.55f + 0.75f * hang); c.a = 0f;
                    IceIsle.Face(mb, p, q, o, hint, c); c *= 0.96f; c.a = 0f; IceIsle.Face(mb, p, o, u, hint, c);
                }
            Put("Ice Isle Keel " + s, mb.ToMesh(), m);
        }
        // icicles along the cliff and from the keel
        var ice = new MeshBuilder[Sectors]; for (int i = 0; i < Sectors; i++) ice[i] = new MeshBuilder();
        for (int i = 0; i < 520; i++)
        {
            bool edge = i < 380; int a = random.Next(around), k = edge ? 1 + random.Next(3) : 4 + random.Next(rings - 8);
            Vector3 p = P(k, a); float l = (edge ? 4f : 8f) + (edge ? 15f : 26f) * Mathf.Pow((float)random.NextDouble(), 2f);
            Color c = Color.Lerp(Blue, Teal, (float)random.NextDouble()); c.a = 0f;
            IceIsle.Icicle(ice[Sector(p.x, p.z)], p + Vector3.up * 1.5f, l, l * (0.07f + 0.05f * (float)random.NextDouble()), i, c);
        }
        for (int i = 0; i < Sectors; i++) Put("Ice Isle Icicles " + i, ice[i].ToMesh(), m, false);
        Debug.Log("[BWM] its keel goes down " + (-deepest).ToString("0") + " m");
    }

    void Furniture(Material spires, Material crowned, Material bare, Material glow, Material crystal)
    {
        var random = new System.Random(90210);
        float R(float a, float c) => a + (c - a) * (float)random.NextDouble();
        var ice = new MeshBuilder[Sectors]; for (int i = 0; i < Sectors; i++) ice[i] = new MeshBuilder();
        var crown = new MeshBuilder(); var lights = new MeshBuilder(); var posts = new MeshBuilder(); var hearts = new MeshBuilder();
        Vector3 On(float x, float z, float up = 0f) => new Vector3(x, IceIsle.Height(x, z) + up, z);
        bool Corridor(float x, float z, float spare) => Mathf.Abs(z - IceIsle.RunwayZ) < 34f + spare || (Mathf.Abs(x - 10f) < 40f && z < -140f);      // (planes come in over both ends)

        // the crown: great spires leaning out round the heart, with three ways in
        for (int i = 0; i < 21; i++)
        {
            float a = i * 6.2832f / 21f; if (i % 7 == 0) continue;
            float r = R(24f, 29f), h = R(17f, 34f) * (i % 7 == 3 || i % 7 == 4 ? 1.35f : 0.85f);
            Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            IceIsle.Spire(crown, On(d.x * r, d.z * r, -2f), Vector3.up + d * R(0.08f, 0.3f), h, R(2.4f, 3.9f), 100 + i, Color.Lerp(i % 2 == 0 ? Blue : Teal, Violet, R(0f, 0.5f)));
            for (int k = 0; k < 3; k++)
            {
                float a2 = a + R(-0.14f, 0.14f), r2 = r + R(-4f, 6f); Vector3 e = new Vector3(Mathf.Cos(a2), 0f, Mathf.Sin(a2));
                IceIsle.Spire(crown, On(e.x * r2, e.z * r2, -0.8f), Vector3.up + e * R(0.1f, 0.6f), R(3f, 9f), R(0.7f, 1.6f), 200 + i * 3 + k, Teal);
            }
        }
        for (int i = 0; i < 9; i++)
        {
            float a = i * 6.2832f / 9f + 0.2f; Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            IceIsle.Spire(hearts, On(d.x * 1.1f, d.z * 1.1f, -0.5f), Vector3.up + d * (i % 2 == 0 ? 0.35f : 0.75f), i % 2 == 0 ? R(4.2f, 5.6f) : R(2f, 3.2f), R(0.4f, 0.65f), 400 + i, new Color(0.35f, 0.8f, 1f));
        }
        IceIsle.Spire(hearts, On(0f, 0f, -0.5f), Vector3.up, 8.2f, 0.95f, 420, new Color(0.5f, 0.9f, 1f));
        b.Empty("Room Light Ice Heart 8FDCFF 40 3", 0f, 0f, IceIsle.Height(0f, 0f) + 5f, false);

        // clusters about the isle, thick towards the rim, and groves of ice firs
        int clusters = 0, firs = 0;
        for (int i = 0; i < 900 && clusters < 64; i++)
        {
            float a = R(0f, 6.2832f), rim = IceIsle.Rim(a), r = rim * Mathf.Pow(R(0.1f, 1f), 0.45f) - 7f, x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
            if (IceIsle.FromFlats(x, z) < 9f || Corridor(x, z, 12f) || IceIsle.OnTarn(x, z) || OnPath(x, z) < 8f) continue;
            clusters++; int n = 3 + random.Next(6); float big = r > rim * 0.8f ? R(0.9f, 1.8f) : R(0.5f, 1.1f);
            Color tint = Color.Lerp(Blue, random.Next(3) == 0 ? Violet : Teal, R(0f, 1f));
            for (int k = 0; k < n; k++)
            {
                float a2 = R(0f, 6.28f), s = R(0f, 3.4f) * big; Vector3 d = new Vector3(Mathf.Cos(a2), 0f, Mathf.Sin(a2));
                IceIsle.Spire(ice[Sector(x, z)], On(x + d.x * s, z + d.z * s, -1f), Vector3.up + d * R(0.05f, 0.65f), R(3f, 11f) * big * (k == 0 ? 1.4f : 0.8f), R(0.6f, 1.4f) * big, 1000 + i * 9 + k, tint);
            }
        }
        for (int g = 0; g < 400 && firs < 150; g++)
        {
            float a = R(0f, 6.2832f), r = Mathf.Sqrt(R(0.02f, 0.78f)) * IceIsle.Size, gx = Mathf.Cos(a) * r, gz = Mathf.Sin(a) * r;
            if (IceIsle.FromFlats(gx, gz) < 14f || Corridor(gx, gz, 16f)) continue;
            for (int k = 0, n = 3 + random.Next(6); k < n; k++)
            {
                float x = gx + R(-14f, 14f), z = gz + R(-14f, 14f);
                if (IceIsle.FromFlats(x, z) < 6f || Corridor(x, z, 8f) || IceIsle.OnTarn(x, z) || OnPath(x, z) < 5f) continue;
                IceIsle.Fir(ice[Sector(x, z)], On(x, z), R(4f, 10.5f), 5000 + g * 10 + k); firs++;
            }
        }
        for (int i = 0; i < Sectors; i++) Put("Ice Isle Spires " + i, ice[i].ToMesh(), spires);
        Put("Ice Crown", crown.ToMesh(), crowned); Put("Ice Heart", hearts.ToMesh(), crystal);

        // the runway: marks of blue ice in the packed snow, lights along both edges, red at the ends; a windsock's mast is not needed: there is no wind but the storm's
        var marks = new MeshBuilder();
        for (float x = -IceIsle.RunwayHalf + 12f; x < IceIsle.RunwayHalf - 8f; x += 16f) Kit.AddBox(marks, new Vector3(x, 0.0f, IceIsle.RunwayZ), new Vector3(8f, 0.04f, 0.7f), new Color(0.6f, 0.95f, 1.1f, 0f));
        foreach (float end in new[] { -1f, 1f })
            for (int k = -3; k <= 3; k++) Kit.AddBox(marks, new Vector3(end * (IceIsle.RunwayHalf - 5f), 0f, IceIsle.RunwayZ + k * 3.4f), new Vector3(9f, 0.04f, 1.4f), new Color(0.6f, 0.95f, 1.1f, 0f));
        Put("Ice Runway Marks", marks.ToMesh(), IceIsle.Ice(b, "Ice Marks", 2f), false);
        int lamp = 0;
        for (float x = -IceIsle.RunwayHalf; x <= IceIsle.RunwayHalf + 0.1f; x += 12.5f)
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 p = On(x, IceIsle.RunwayZ + s * IceIsle.RunwayWide); bool end = Mathf.Abs(x) > IceIsle.RunwayHalf - 1f;
                Kit.AddBox(posts, p - Vector3.up * 0.3f, new Vector3(0.14f, 0.7f, 0.14f), IsleKit.DarkWood);
                Kit.AddGlow(lights, p + Vector3.up * 0.5f, new Vector3(0.26f, 0.22f, 0.26f), 0f, end ? new Color(1f, 0.2f, 0.12f) : new Color(1f, 0.86f, 0.5f), x * 0.03f);
            }

        // lanterns of ice along the ways from where planes stand to the crown and on to each puzzle
        foreach ((Vector2 from, Vector2 to) in Ways)
        {
            Vector2 d = to - from; float l = d.magnitude; d /= l; var side = new Vector2(-d.y, d.x); int n = Mathf.Max(1, Mathf.RoundToInt(l / 21f));
            for (int k = 0; k <= n; k++)
            {
                Vector2 q = from + d * (l * k / n) + side * (k % 2 == 0 ? 2.6f : -2.6f); if (new Vector2(q.x, q.y).magnitude < 22f) continue;
                Vector3 p = On(q.x, q.y);

                Lantern(posts, lights, p, lamp);
                if (lamp++ % 2 == 0) b.Empty("Room Light Night Ice Lantern " + lamp + " A8DCFF 10 1.3", q.x, q.y, IceIsle.Height(q.x, q.y) + 1.9f, false);
            }
        }
        Put("Ice Isle Posts", posts.ToMesh(), bare);
        Put("Ice Isle Lights", lights.ToMesh(), glow, false);
        Debug.Log("[BWM] " + clusters + " clusters of spires, " + firs + " ice firs, " + lamp + " lanterns");
    }

    static void Lantern(MeshBuilder posts, MeshBuilder lights, Vector3 p, int seed)
    {
        Kit.AddBox(posts, p - Vector3.up * 0.4f, new Vector3(0.16f, 2.1f, 0.16f), IsleKit.DarkWood);
        Kit.AddBox(posts, p + Vector3.up * 1.7f, new Vector3(0.42f, 0.06f, 0.42f), IsleKit.DarkWood); Kit.AddBox(posts, p + Vector3.up * 2.12f, new Vector3(0.46f, 0.08f, 0.46f), IsleKit.DarkWood);
        foreach (float sx in new[] { -0.17f, 0.17f }) foreach (float sz in new[] { -0.17f, 0.17f }) Kit.AddBox(posts, p + new Vector3(sx, 1.76f, sz), new Vector3(0.04f, 0.36f, 0.04f), IsleKit.DarkWood);
        Kit.AddGlow(lights, p + Vector3.up * 1.94f, new Vector3(0.22f, 0.28f, 0.22f), 0f, new Color(0.62f, 0.88f, 1f), seed * 0.13f);
    }

    static readonly (Vector2, Vector2)[] Ways =
    {
        (new Vector2(10f, -150f), new Vector2(0f, -30f)),
        (new Vector2(-28f, 4f), new Vector2(IceIsle.BlackIce.x + 30f, IceIsle.BlackIce.y - 22f)),
        (new Vector2(12f, 28f), new Vector2(IceIsle.Freight.x - 6f, IceIsle.Freight.y - 30f)),
        (new Vector2(29f, 2f), new Vector2(IceIsle.Drop.x - 24f, IceIsle.Drop.y - 12f)),
    };
    static float OnPath(float x, float z)
    {
        float best = 1e9f; var p = new Vector2(x, z);
        foreach ((Vector2 a, Vector2 c) in Ways) { Vector2 d = c - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude); best = Mathf.Min(best, (p - a - d * t).magnitude); }
        return best;
    }

    // Loose floes round the rim, each a little island: snow over, ice under
    void Floes(Material m)
    {
        var random = new System.Random(1213); var mb = new MeshBuilder(); const int n = 14;
        for (int i = 0; i < 22; i++)
        {
            float a = (i + 0.6f * (float)random.NextDouble()) * 6.2832f / 22f, size = 5f + 15f * Mathf.Pow((float)random.NextDouble(), 1.6f), r = IceIsle.Rim(a) + size + 9f + 45f * (float)random.NextDouble();
            var c = new Vector3(Mathf.Cos(a) * r, -26f + 34f * (float)random.NextDouble(), Mathf.Sin(a) * r);
            if (Mathf.Abs(c.z - IceIsle.RunwayZ) < 60f) c.y = Mathf.Min(c.y, -24f);      // (not in the way of a plane coming in)
            var rim = new float[n]; for (int k = 0; k < n; k++) rim[k] = size * (0.8f + 0.4f * (float)random.NextDouble());
            Vector3 Q(int k, float s, float y) { k = (k + n) % n; float b2 = k * 6.2832f / n; return c + new Vector3(Mathf.Cos(b2) * rim[k] * s, y, Mathf.Sin(b2) * rim[k] * s); }
            float deep = size * (0.9f + 0.8f * (float)random.NextDouble()); Color top = new Color(0.95f, 1.02f, 1.05f, 1f), under = Color.Lerp(Blue, Teal, (float)random.NextDouble()); under.a = 0f;
            Vector3 crown = c + Vector3.up * size * 0.1f, tip = c - Vector3.up * deep;
            for (int k = 0; k < n; k++)
            {
                Vector3 o = Q(k, 1f, 0f) + Q(k + 1, 1f, 0f) - 2f * c; float j = 0.85f + 0.3f * (float)random.NextDouble(); Color u = under * j; u.a = 0f;
                IceIsle.Face(mb, crown, Q(k, 0.7f, size * 0.05f), Q(k + 1, 0.7f, size * 0.05f), Vector3.up, top);
                IceIsle.Face(mb, Q(k, 0.7f, size * 0.05f), Q(k + 1, 0.7f, size * 0.05f), Q(k + 1, 1f, -size * 0.05f), Vector3.up, top); IceIsle.Face(mb, Q(k, 0.7f, size * 0.05f), Q(k + 1, 1f, -size * 0.05f), Q(k, 1f, -size * 0.05f), Vector3.up, top);
                IceIsle.Face(mb, Q(k, 1f, -size * 0.05f), Q(k + 1, 1f, -size * 0.05f), Q(k + 1, 0.8f, -deep * 0.4f), o, u); IceIsle.Face(mb, Q(k, 1f, -size * 0.05f), Q(k + 1, 0.8f, -deep * 0.4f), Q(k, 0.8f, -deep * 0.4f), o, u);
                IceIsle.Face(mb, Q(k, 0.8f, -deep * 0.4f), Q(k + 1, 0.8f, -deep * 0.4f), tip, o + Vector3.down * size, u);
            }
        }
        Put("Ice Isle Floes", mb.ToMesh(), m);
    }
}
