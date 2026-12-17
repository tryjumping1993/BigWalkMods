// What fills the ice island (2026-12-17; the user: "The ice island itself looks a bit barren. Add some more geometrical figures, rocks, etc to fill
// it out as well as a hidden baby (friendly) T-rex with a santa hat and boots on"): dark boulders frozen into the snow with drifts in their lee, stones on
// pedestals of ice, columns of basalt and of ice, ridges of slabs pushed up on end, arches over the ways, a ring of hewn ice behind the runway, a great
// snowflake, and a garden of geometrical figures round the crown that turn slowly over their plinths (winterwalk\IcePuzzles.Rex.cs turns "Ice Figure n").
// The den (Den) is a hollow mound among boulders and spires at the rim, its way in on the side that looks out over the edge: from the middle of the
// isle it is one more heap of snow. The T-rex in it is IceIslandPuzzle.Rex.cs.
// Nothing of this stands on a flat (the puzzles, the runway, where planes stand), on a way or where planes come in.
using System;
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public sealed partial class IceIslandPuzzle
{
    static readonly Vector2 Henge = new Vector2(0f, -110f), Flake = new Vector2(82f, 80f), Causeway = new Vector2(-107f, -33f), Causeway2 = new Vector2(106f, -36f);
    // the figures of the garden, where each stands
    static readonly (float x, float z, int kind)[] Figures = { (25f, 27f, 0), (-25f, 27f, 1), (33f, -23f, 2), (-34f, -31f, 3), (15f, 38f, 4), (-19f, 42f, 5) };

    readonly List<Vector3> taken = new List<Vector3>();      // x, z, how far nothing else comes
    bool Free(float x, float z, float r)
    {
        foreach (Vector3 t in taken) { float dx = x - t.x, dz = z - t.y, d = r + t.z; if (dx * dx + dz * dz < d * d) return false; }
        return true;
    }
    void Take(float x, float z, float r) => taken.Add(new Vector3(x, z, r));
    static bool Corridor(float x, float z, float spare) => Mathf.Abs(z - IceIsle.RunwayZ) < 16f + spare || (Mathf.Abs(x) < 28f && z < -30f && z > -60f);      // (planes come in over both ends)
    static Vector3 On(float x, float z, float up = 0f) => new Vector3(x, IceIsle.Height(x, z) + up, z);
    // a place for something 'r' across its half: off the flats, the ways, the planes' way, the rim's fall and all that stands already
    bool Open(float x, float z, float r, float rimSpare = 9f)
        => IceIsle.FromFlats(x, z) > r + 1.5f && !Corridor(x, z, r + 2f) && OnPath(x, z) > r + 2.5f && Mathf.Sqrt(x * x + z * z) < IceIsle.Rim(Mathf.Atan2(z, x)) - rimSpare - r && Free(x, z, r);

    void Reserve()
    {
        Take(IceIsle.Den.x, IceIsle.Den.y, 9f); Take(Henge.x, Henge.y, 11f); Take(Flake.x, Flake.y, 6f); Take(Causeway.x, Causeway.y, 10f); Take(Causeway2.x, Causeway2.y, 8f);
        foreach (var f in Figures) Take(f.x, f.z, 4f);
    }

    // ---- shapes ----
    static Vector3[] icoV; static int[][] icoT;
    // the directions and triangles of a ball of 20 x 4^sub faces
    static (Vector3[] v, int[] t) Ball(int sub)
    {
        if (icoT == null)
        {
            float p = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3> { new Vector3(-1, p, 0), new Vector3(1, p, 0), new Vector3(-1, -p, 0), new Vector3(1, -p, 0), new Vector3(0, -1, p), new Vector3(0, 1, p), new Vector3(0, -1, -p), new Vector3(0, 1, -p), new Vector3(p, 0, -1), new Vector3(p, 0, 1), new Vector3(-p, 0, -1), new Vector3(-p, 0, 1) };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            var t = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            var levels = new List<int[]> { t.ToArray() };
            for (int s = 0; s < 3; s++)
            {
                var mid = new Dictionary<long, int>(); var next = new List<int>();
                int M(int a, int b2) { long k = a < b2 ? ((long)a << 32) | (uint)b2 : ((long)b2 << 32) | (uint)a; if (!mid.TryGetValue(k, out int m)) { m = v.Count; v.Add((v[a] + v[b2]).normalized); mid[k] = m; } return m; }
                for (int i = 0; i < t.Count; i += 3) { int a = t[i], b2 = t[i + 1], c = t[i + 2], x = M(a, b2), y = M(b2, c), z = M(c, a); next.AddRange(new[] { a, x, z, b2, y, x, c, z, y, x, y, z }); }
                t = next; levels.Add(t.ToArray());
            }
            icoV = v.ToArray(); icoT = levels.ToArray();
        }
        return (icoV, icoT[sub]);
    }

    // A boulder: a ball cut flat by a dozen planes, each face a shade of its own, bedded a third deep
    static void Boulder(MeshBuilder mb, Vector3 foot, Vector3 size, int seed, Color stone, int sub = 2, float bed = 0.3f)
    {
        var random = new System.Random(seed * 7907 + 5); float R(float a, float c) => a + (c - a) * (float)random.NextDouble();
        int cuts = 9 + random.Next(5); var n = new Vector3[cuts]; var d = new float[cuts];
        for (int i = 0; i < cuts; i++) { n[i] = new Vector3(R(-1f, 1f), R(-0.75f, 1f), R(-1f, 1f)).normalized; d[i] = R(0.6f, 0.93f); }
        Quaternion turn = Quaternion.Euler(R(-13f, 13f), R(0f, 360f), R(-13f, 13f)); float o = R(0f, 50f);
        Vector3 P(Vector3 u)
        {
            float r = 1f; for (int i = 0; i < cuts; i++) { float k = Vector3.Dot(u, n[i]); if (k > 0.05f) r = Mathf.Min(r, d[i] / k); }
            r *= 1f + 0.07f * (Creature.Noise(u * 3.1f + Vector3.one * o, seed) - 0.5f) + 0.03f * (Creature.Noise(u * 9f + Vector3.one * o, seed + 3) - 0.5f);
            return turn * Vector3.Scale(u * r, size * 0.5f);
        }
        var (v, t) = Ball(sub); var p = new Vector3[t.Length];
        for (int i = 0; i < t.Length; i++) p[i] = P(v[t[i]]);
        Vector3 c0 = foot + Vector3.up * size.y * (0.5f - bed);
        for (int i = 0; i < t.Length; i += 3)
        {
            Vector3 m = (p[i] + p[i + 1] + p[i + 2]) / 3f;
            float band = 0.92f + 0.16f * Creature.Noise(new Vector3(m.x * 0.4f, m.y * 3.2f, m.z * 0.4f) + Vector3.one * o, seed + 9), k = band * R(0.93f, 1.07f);
            var c = new Color(stone.r * k, stone.g * k, stone.b * k, 1f);
            IceIsle.Face(mb, c0 + p[i], c0 + p[i + 1], c0 + p[i + 2], m, c);
        }
    }

    // A drift of snow: long and low, blown out to the south-east from what it lies behind, its rim under the ground
    static void Drift(MeshBuilder mb, float x, float z, float length, float width, float high, float yaw, int seed)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f); var white = new Color(0.94f, 1.02f, 1.05f, 1f);
        Vector3 P(float u, float v)
        {
            float a = u * 6.2832f, w = 1f + 0.22f * (Mathf.PerlinNoise(Mathf.Cos(a) * 1.4f + seed * 3.7f, Mathf.Sin(a) * 1.4f + seed * 1.9f) - 0.5f);
            Vector3 l = q * new Vector3(Mathf.Cos(a) * width * v * w, 0f, (Mathf.Sin(a) * (1f + 0.45f * Mathf.Max(0f, Mathf.Sin(a)))) * length * 0.8f * v * w);
            float k = Mathf.Max(0f, Mathf.Cos(Mathf.Min(1f, v) * Mathf.PI * 0.5f));
            return On(x + l.x, z + l.z, high * Mathf.Pow(k, 1.5f) * (1f + 0.25f * (Mathf.PerlinNoise(l.x * 0.7f + seed, l.z * 0.7f) - 0.5f)) - 0.16f * v * v);
        }
        Shapes.Surface(mb, P, 20, 6, (u, v) => white, (u, v) => On(x, z, -30f));
    }

    // A column with six sides, its top a little smaller and tilted
    static void Column(MeshBuilder mb, Vector3 foot, float r, float high, float turn, Color side, Color top, int seed)
    {
        var random = new System.Random(seed * 311 + 1); float R(float a, float c) => a + (c - a) * (float)random.NextDouble();
        float tx = R(-0.05f, 0.05f), tz = R(-0.05f, 0.05f), cut = r * 0.1f;
        Vector3 C(int k, float rr, float y) { float a = (turn + k * 60f) * Mathf.Deg2Rad; float x = Mathf.Cos(a) * rr, z = Mathf.Sin(a) * rr; return foot + new Vector3(x, y + (y > 0f ? x * tx + z * tz : 0f), z); }
        for (int k = 0; k < 6; k++)
        {
            Vector3 o = C(k, 1f, 0f) + C(k + 1, 1f, 0f) - 2f * foot; float j = R(0.88f, 1.1f); var c = new Color(side.r * j, side.g * j, side.b * j, side.a);
            IceIsle.Face(mb, C(k, r, -0.8f), C(k + 1, r, -0.8f), C(k + 1, r, high - cut), o, c); IceIsle.Face(mb, C(k, r, -0.8f), C(k + 1, r, high - cut), C(k, r, high - cut), o, c);
            IceIsle.Face(mb, C(k, r, high - cut), C(k + 1, r, high - cut), C(k + 1, r - cut, high), o + Vector3.up, top); IceIsle.Face(mb, C(k, r, high - cut), C(k + 1, r - cut, high), C(k, r - cut, high), o + Vector3.up, top);
            IceIsle.Face(mb, foot + Vector3.up * high, C(k, r - cut, high), C(k + 1, r - cut, high), Vector3.up, top);
        }
    }

    // Columns side by side as they grow in lava: highest in the middle, stepping down outwards; every fourth of ice
    void Columns(MeshBuilder stone, MeshBuilder ice, float x, float z, float reach, float high, int seed)
    {
        var random = new System.Random(seed * 1409 + 3); float R(float a, float c) => a + (c - a) * (float)random.NextDouble();
        const float r = 0.62f; float dx = r * 1.5f + 0.02f, dz = r * 1.7321f + 0.02f, turn = 0f; int n = Mathf.CeilToInt(reach / dx) + 1;
        Vector2 peak = new Vector2(R(-0.25f, 0.25f), R(-0.25f, 0.25f)) * reach;
        for (int i = -n; i <= n; i++)
            for (int j = -n; j <= n; j++)
            {
                float px = i * dx, pz = (j + (i & 1) * 0.5f) * dz, d = Mathf.Sqrt(px * px + pz * pz), edge = reach * (0.82f + 0.36f * Mathf.PerlinNoise(px * 0.35f + seed, pz * 0.35f + 7f));
                if (d > edge) continue;
                float far = (new Vector2(px, pz) - peak).magnitude / reach, h = high * Mathf.Pow(Mathf.Clamp01(1f - far * 0.95f), 1.15f) * R(0.8f, 1.12f) + R(0.12f, 0.5f);
                h = Mathf.Round(h / 0.22f) * 0.22f + 0.05f;
                bool clear = random.Next(4) == 0 && h > 0.7f;
                float g = R(0.15f, 0.21f); var rock = new Color(g * 0.95f, g, g * 1.14f, 1f); Color frost = Color.Lerp(Blue, Teal, R(0f, 1f));
                Column(clear ? ice : stone, On(x + px, z + pz), r, h, turn, clear ? frost : rock, clear ? frost : rock, seed * 97 + i * 31 + j);
            }
    }

    // A natural arch: a limb of ice bent over from foot to foot, thick at its feet
    static void Arch(MeshBuilder mb, Vector3 a, Vector3 b2, float high, float thick, int seed, Color tint)
    {
        Vector3 side = (b2 - a).normalized, fore = Vector3.Cross(Vector3.up, side); const int along = 18, round = 9; var random = new System.Random(seed); float o = (float)random.NextDouble() * 40f;
        float Up(float t) => Mathf.Max(0f, Mathf.Sin(t * Mathf.PI));      // (a sine of pi is a hair under nothing, and its power no number)
        Vector3 Mid(float t) => Vector3.Lerp(a, b2, 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI) * (1f - 0.12f * Up(t))) + Vector3.up * (high * Mathf.Pow(Up(t), 0.72f) - 0.9f * (1f - Up(t))) + fore * (0.5f * (Mathf.PerlinNoise(t * 3f + o, 1f) - 0.5f));
        Vector3 P(int i, int k)
        {
            float t = i / (float)along, a2 = k * 6.2832f / round; Vector3 m = Mid(t), tan = (Mid(Mathf.Min(1f, t + 0.02f)) - Mid(Mathf.Max(0f, t - 0.02f))).normalized, up = Vector3.Cross(tan, fore).normalized;
            float r = thick * (1.35f - 0.75f * Mathf.Sin(t * Mathf.PI)) * (0.78f + 0.5f * Mathf.PerlinNoise(i * 0.55f + o, Mathf.Cos(a2) * 0.9f + Mathf.Sin(a2) * 0.7f + 5f + o));
            return m + (fore * Mathf.Cos(a2) * 0.9f + up * Mathf.Sin(a2)) * r;
        }
        for (int i = 0; i < along; i++)
            for (int k = 0; k < round; k++)
            {
                Vector3 p = P(i, k), q = P(i, k + 1), u = P(i + 1, k), w = P(i + 1, k + 1), hint = (p + q + u + w) * 0.25f - Mid((i + 0.5f) / along); float j = 0.88f + 0.24f * (float)random.NextDouble(); var c = new Color(tint.r * j, tint.g * j, tint.b * j, 1f);
                IceIsle.Face(mb, p, q, w, hint, c); IceIsle.Face(mb, p, w, u, hint, c);
            }
    }

    // The corners of regular solids ('kind' 0 twelve pentagons, 1 twenty triangles, 2 eight triangles, 3 a star of two tetrahedra, 4 a cube, 5 squares and triangles)
    static List<Vector3[]> Solid(int kind)
    {
        float p = (1f + Mathf.Sqrt(5f)) / 2f, q = 1f / p; var l = new List<Vector3>();
        void Signs(Vector3 v) { for (int i = 0; i < 8; i++) { var w = new Vector3((i & 1) == 0 ? v.x : -v.x, (i & 2) == 0 ? v.y : -v.y, (i & 4) == 0 ? v.z : -v.z); if (!l.Exists(e => (e - w).sqrMagnitude < 1e-6f)) l.Add(w); } }
        if (kind == 0) { Signs(Vector3.one); Signs(new Vector3(0f, q, p)); Signs(new Vector3(q, p, 0f)); Signs(new Vector3(p, 0f, q)); }
        else if (kind == 1) { Signs(new Vector3(0f, 1f, p)); Signs(new Vector3(1f, p, 0f)); Signs(new Vector3(p, 0f, 1f)); }
        else if (kind == 2) { Signs(Vector3.right); Signs(Vector3.up); Signs(Vector3.forward); }
        else if (kind == 4) Signs(Vector3.one);
        else if (kind == 5) { Signs(new Vector3(1f, 1f, 0f)); Signs(new Vector3(1f, 0f, 1f)); Signs(new Vector3(0f, 1f, 1f)); }
        if (kind == 3)
        {
            Vector3[] a = { new Vector3(1, 1, 1), new Vector3(1, -1, -1), new Vector3(-1, 1, -1), new Vector3(-1, -1, 1) }, z = { -a[0], -a[1], -a[2], -a[3] };
            return new List<Vector3[]> { a, z };
        }
        return new List<Vector3[]> { l.ToArray() };
    }
    // a solid's faces from its corners (it is convex): each with its corners in order
    static List<Vector3[]> Faces(Vector3[] v)
    {
        var faces = new List<Vector3[]>(); var seen = new List<Vector3>();
        for (int i = 0; i < v.Length; i++)
            for (int j = i + 1; j < v.Length; j++)
                for (int k = j + 1; k < v.Length; k++)
                {
                    Vector3 n = Vector3.Cross(v[j] - v[i], v[k] - v[i]); if (n.sqrMagnitude < 1e-8f) continue; n.Normalize();
                    float d = Vector3.Dot(n, v[i]); if (d < 0f) { n = -n; d = -d; }
                    bool hull = true; foreach (Vector3 w in v) if (Vector3.Dot(n, w) > d + 1e-4f) { hull = false; break; }
                    if (!hull || seen.Exists(s => (s - n).sqrMagnitude < 1e-5f)) continue;
                    seen.Add(n);
                    var on = new List<Vector3>(); foreach (Vector3 w in v) if (Vector3.Dot(n, w) > d - 1e-4f) on.Add(w);
                    Vector3 c = Vector3.zero; foreach (Vector3 w in on) c += w; c /= on.Count; Vector3 ax = (on[0] - c).normalized, ay = Vector3.Cross(n, ax);
                    on.Sort((a, b2) => Mathf.Atan2(Vector3.Dot(a - c, ay), Vector3.Dot(a - c, ax)).CompareTo(Mathf.Atan2(Vector3.Dot(b2 - c, ay), Vector3.Dot(b2 - c, ax))));
                    faces.Add(on.ToArray());
                }
        return faces;
    }
    // a solid cut from ice, every face a raised panel with a sloping edge ('r' from its middle to a corner)
    static void Figure(MeshBuilder mb, int kind, Vector3 at, float r, Quaternion turn, Color tint, float snow)
    {
        foreach (Vector3[] body in Solid(kind))
        {
            float size = 0f; foreach (Vector3 w in body) size = Mathf.Max(size, w.magnitude);
            foreach (Vector3[] f in Faces(body))
            {
                Vector3 c = Vector3.zero; foreach (Vector3 w in f) c += w; c /= f.Length; Vector3 n = c.normalized;
                Vector3 W(Vector3 v, float lift) => at + turn * ((v + n * lift) * (r / size)); Vector3 m = turn * n;
                var pane = new Color(tint.r * 1.08f, tint.g * 1.08f, tint.b * 1.08f, snow); var rim = new Color(tint.r * 0.72f, tint.g * 0.78f, tint.b * 0.84f, snow);
                for (int i = 0; i < f.Length; i++)
                {
                    Vector3 a = f[i], b2 = f[(i + 1) % f.Length], a1 = Vector3.Lerp(a, c, 0.1f), b1 = Vector3.Lerp(b2, c, 0.1f), a3 = Vector3.Lerp(a, c, 0.18f), b3 = Vector3.Lerp(b2, c, 0.18f); float lift = size * 0.045f;
                    IceIsle.Face(mb, W(a, 0f), W(b2, 0f), W(b1, 0f), m, rim); IceIsle.Face(mb, W(a, 0f), W(b1, 0f), W(a1, 0f), m, rim);
                    IceIsle.Face(mb, W(a1, 0f), W(b1, 0f), W(b3, lift), m, pane); IceIsle.Face(mb, W(a1, 0f), W(b3, lift), W(a3, lift), m, pane);
                    IceIsle.Face(mb, W(c, lift), W(a3, lift), W(b3, lift), m, pane);
                }
            }
        }
    }

    // a blade of ice from a to b, flat in the plane whose normal is 'n': for the snowflake
    static void Blade(MeshBuilder mb, Vector3 a, Vector3 b2, Vector3 n, float wide, float thick, Color c)
    {
        Vector3 d = (b2 - a).normalized, s = Vector3.Cross(n, d).normalized * wide, t = n.normalized * thick; float l = (b2 - a).magnitude, e = Mathf.Min(l * 0.3f, wide * 1.6f);
        Vector3 a1 = a + d * e, b1 = b2 - d * e;
        foreach (float f in new[] { -1f, 1f })
            foreach (float g in new[] { -1f, 1f })
            {
                Vector3 hint = s * f + t * g * 2.5f;
                IceIsle.Face(mb, a1 + s * f, b1 + s * f, b1 + t * g, hint, c); IceIsle.Face(mb, a1 + s * f, b1 + t * g, a1 + t * g, hint, c);
                IceIsle.Face(mb, a, a1 + s * f, a1 + t * g, hint - d, c); IceIsle.Face(mb, b2, b1 + s * f, b1 + t * g, hint + d, c);
            }
    }

    static Material Rock(PuzzleBuilder b) => b.ShaderMaterial("BWM/Snowy", "Ice Isle Rock", m => { m.SetFloat("_Surface", 0f); m.SetFloat("_SnowLine", 0.52f); m.SetFloat("_SnowNoise", 0.55f); });      // (its snow stays: the weather below is the isle's at the sea)

    readonly List<Vector2> crystals = new List<Vector2>();
    void Fill(Material spires, Material crowned, Material ground, Material crystal)
    {
        var random = new System.Random(24122); float R(float a, float c) => a + (c - a) * (float)random.NextDouble();
        var stone = new MeshBuilder[Sectors]; var ice = new MeshBuilder[Sectors]; var snow = new MeshBuilder[Sectors];
        for (int i = 0; i < Sectors; i++) { stone[i] = new MeshBuilder(); ice[i] = new MeshBuilder(); snow[i] = new MeshBuilder(); }
        Color Granite() { float g = R(0.17f, 0.27f); return new Color(g * 0.98f, g, g * R(1.03f, 1.14f), 1f); }
        Color Frost() => Color.Lerp(Color.Lerp(Blue, Teal, R(0f, 1f)), Violet, R(0f, 0.5f));
        int seed = 1, groups = 0, tables = 0, ridges = 0, clumps = 0, stones = 0, drifts = 0;

        SetPieces(stone, ice, snow, crowned, R, Frost);

        // boulders in companies, a drift behind each big one
        for (int i = 0; i < 5000 && groups < 46; i++)
        {
            float a = R(0f, 6.2832f), r = Mathf.Sqrt(R(0.03f, 1f)) * IceIsle.Size, x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r, big = R(1.1f, 2.3f) * (groups < 9 ? 1.75f : 1f);
            if (!Open(x, z, big * 1.1f)) continue;
            Take(x, z, big * 1.15f); groups++; Color c = Granite();
            Boulder(stone[Sector(x, z)], On(x, z), new Vector3(big * R(1.5f, 2.2f), big * R(1.15f, 1.7f), big * R(1.3f, 1.9f)), seed++, c, big > 2f ? 3 : 2);
            Drift(snow[Sector(x, z)], x + big * 0.95f, z - big * 0.95f, big * R(1.5f, 2.2f), big * R(0.75f, 1.05f), big * R(0.28f, 0.42f), 135f + R(-12f, 12f), seed++);
            for (int k = 0, n = 2 + random.Next(4); k < n; k++)
            {
                float a2 = R(0f, 6.28f), d = big * R(1.1f, 2.1f), s = big * R(0.2f, 0.55f), px = x + Mathf.Cos(a2) * d, pz = z + Mathf.Sin(a2) * d;
                if (IceIsle.FromFlats(px, pz) < s + 1f || OnPath(px, pz) < s + 2f || Corridor(px, pz, 1f)) continue;
                Boulder(stone[Sector(px, pz)], On(px, pz), new Vector3(s * R(1.3f, 2f), s * R(1f, 1.5f), s * R(1.2f, 1.8f)), seed++, Shapes.Shade(c, R(0.9f, 1.1f)), s > 0.7f ? 2 : 1); stones++;
            }
        }
        // stones the ice has melted away from but for a foot under each
        for (int i = 0; i < 3000 && tables < 10; i++)
        {
            float a = R(0f, 6.2832f), r = Mathf.Sqrt(R(0.05f, 1f)) * IceIsle.Size, x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r, w = R(1.2f, 2f), h = R(1.1f, 2.1f);
            if (!Open(x, z, w)) continue;
            Take(x, z, w * 1.2f); tables++; Color c = Frost(); MeshBuilder mb = ice[Sector(x, z)]; Vector3 p = On(x, z); int s0 = seed++;
            float Wide(float t, float ang) => w * (0.42f + 0.3f * Mathf.Pow(Mathf.Abs(t - 0.55f) * 1.7f, 2f)) * (0.85f + 0.3f * Mathf.PerlinNoise(Mathf.Cos(ang) + s0, Mathf.Sin(ang) + t * 2f));
            const int n = 9;
            for (int k = 0; k < 4; k++) for (int j = 0; j < n; j++)
            {
                Vector3 Q(int kk, int jj) { float t = kk / 4f, ang = jj % n * 6.2832f / n; return p + new Vector3(Mathf.Cos(ang) * Wide(t, ang), -0.4f + (h + 0.4f) * t, Mathf.Sin(ang) * Wide(t, ang)); }
                Vector3 o = Q(k, j) + Q(k, j + 1) - 2f * p; o.y = 0f; float g = R(0.9f, 1.1f); var cc = new Color(c.r * g, c.g * g, c.b * g, 0f);
                IceIsle.Face(mb, Q(k, j), Q(k, j + 1), Q(k + 1, j + 1), o, cc); IceIsle.Face(mb, Q(k, j), Q(k + 1, j + 1), Q(k + 1, j), o, cc);
            }
            Boulder(stone[Sector(x, z)], p + Vector3.up * (h - 0.1f), new Vector3(w * R(2.1f, 2.6f), w * R(0.7f, 0.95f), w * R(1.7f, 2.2f)), seed++, Granite(), 2, 0.12f);
        }
        // ridges of slabs the floes have pushed up against each other
        for (int i = 0; i < 5000 && ridges < 12; i++)
        {
            float a = R(0f, 6.2832f), r = Mathf.Sqrt(R(0.1f, 1f)) * IceIsle.Size, x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r, yaw = a * Mathf.Rad2Deg + R(-25f, 25f), len = R(8f, 15f); var d = new Vector2(-Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
            bool room = true; for (float t = -len / 2f; t <= len / 2f && room; t += 1.6f) room = Open(x + d.x * t, z + d.y * t, 1.9f, 6f);
            if (!room) continue;
            ridges++; Color tint = Frost();
            for (float t = -len / 2f; t <= len / 2f; t += R(0.75f, 1.3f))
            {
                float tall = (0.55f + 0.6f * Mathf.Cos(t / len * 2.6f)) * R(0.75f, 1.35f), px = x + d.x * t + R(-0.5f, 0.5f), pz = z + d.y * t + R(-0.5f, 0.5f); float g = R(0.88f, 1.12f); var c = new Color(tint.r * g, tint.g * g, tint.b * g, 1f);
                Shapes.Bevel(ice[Sector(px, pz)], On(px, pz, tall * 0.35f), new Vector3(R(1.1f, 2.3f), R(1.6f, 3.1f) * tall, R(0.28f, 0.5f)), 0.07f, c, Quaternion.Euler(R(18f, 58f) * (random.Next(4) == 0 ? -1f : 1f), yaw + 90f + R(-35f, 35f), R(-22f, 22f)));
            }
            for (float t = -len / 2f; t <= len / 2f; t += 1.6f) Take(x + d.x * t, z + d.y * t, 1.8f);
            Drift(snow[Sector(x, z)], x + 1.3f, z - 1.3f, len * 0.42f, 1.9f, 0.5f, -yaw + 90f, seed++);
        }
        // small clumps of columns, odd solids half sunk, obelisks, blocks, bursts of crystals
        for (int i = 0; i < 5000 && clumps < 36; i++)
        {
            float a = R(0f, 6.2832f), r = Mathf.Sqrt(R(0.03f, 1f)) * IceIsle.Size, x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r, w = R(1.3f, 2.4f);
            if (!Open(x, z, w)) continue;
            Take(x, z, w * 1.2f); int s0 = Sector(x, z), kind = clumps++ % 5; Color c = Frost(); Vector3 p = On(x, z);
            if (kind == 0) Columns(stone[s0], ice[s0], x, z, w, R(1.2f, 2.8f), seed++);
            else if (kind == 1) Figure(ice[s0], random.Next(6), p + Vector3.up * w * R(0.15f, 0.4f), w * 0.95f, Quaternion.Euler(R(0f, 360f), R(0f, 360f), R(0f, 360f)), c, 1f);
            else if (kind == 2)
            {
                float h = R(3f, 5.4f), f = w * 0.36f; Quaternion q = Quaternion.Euler(R(-3f, 3f), R(0f, 90f), R(-3f, 3f)); Vector3 C(int k, float rr, float y) => p + q * new Vector3((k == 0 || k == 3 ? -1f : 1f) * rr, y, (k < 2 ? -1f : 1f) * rr);
                for (int k = 0; k < 4; k++)
                {
                    int j = (k + 1) % 4; Vector3 o = C(k, 1f, 0f) + C(j, 1f, 0f) - 2f * p; var cc = new Color(c.r * R(0.92f, 1.1f), c.g, c.b, 1f);
                    IceIsle.Face(ice[s0], C(k, f, -0.5f), C(j, f, -0.5f), C(j, f * 0.66f, h), o, cc); IceIsle.Face(ice[s0], C(k, f, -0.5f), C(j, f * 0.66f, h), C(k, f * 0.66f, h), o, cc); IceIsle.Face(ice[s0], C(k, f * 0.66f, h), C(j, f * 0.66f, h), C(0, 0f, h + f * 1.1f), o + Vector3.up, cc);
                }
            }
            else if (kind == 3)
            {
                float y = 0f, e = w * 0.95f;
                for (int k = 0; k < 4; k++) { Shapes.Bevel(ice[s0], p + new Vector3(R(-0.12f, 0.12f), y + e * 0.5f - (k == 0 ? 0.15f : 0f), R(-0.12f, 0.12f)), Vector3.one * e, e * 0.06f, Color.Lerp(c, Blue, k * 0.25f), Quaternion.Euler(0f, R(0f, 90f), 0f)); y += e - (k == 0 ? 0.15f : 0f); e *= R(0.62f, 0.78f); }
            }
            else for (int k = 0; k < 7; k++) { float a2 = k * 6.2832f / 7f + R(-0.2f, 0.2f); Vector3 d = new Vector3(Mathf.Cos(a2), 0f, Mathf.Sin(a2)); IceIsle.Spire(ice[s0], On(x + d.x * w * 0.3f, z + d.z * w * 0.3f, -0.6f), Vector3.up * R(0.25f, 1f) + d, w * R(1.1f, 1.9f), w * R(0.14f, 0.24f), seed++, c); }
        }
        // crystals that shine of themselves, violet, rose, amber and green, in small clusters (the only colour up here, and what there is to steer by at night)
        {
            var shine = new MeshBuilder(); int lit = 0; Color[] hues = { new Color(0.55f, 0.28f, 1f), new Color(1f, 0.3f, 0.55f), new Color(1f, 0.62f, 0.18f), new Color(0.2f, 0.95f, 0.62f) }; string[] hex = { "A070FF", "FF7090", "FFB458", "58F0B0" };
            for (int i = 0; i < 5000 && lit < 13; i++)
            {
                float a = R(0f, 6.2832f), r = Mathf.Sqrt(R(0.06f, 1f)) * IceIsle.Size, x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r; bool apart = true; foreach (Vector2 q in crystals) if ((q - new Vector2(x, z)).magnitude < 34f) apart = false;
                if (!apart || !Open(x, z, 1.3f)) continue;
                Take(x, z, 1.5f); crystals.Add(new Vector2(x, z)); int h = lit++ % 4;
                for (int k = 0, n = 5 + random.Next(4); k < n; k++) { float a2 = R(0f, 6.28f), d = k == 0 ? 0f : R(0.25f, 0.9f); var o = new Vector3(Mathf.Cos(a2), 0f, Mathf.Sin(a2)); IceIsle.Spire(shine, On(x + o.x * d, z + o.z * d, -0.35f), Vector3.up + o * d * R(0.4f, 0.9f), k == 0 ? R(1.9f, 2.9f) : R(0.7f, 1.7f), k == 0 ? R(0.26f, 0.36f) : R(0.12f, 0.24f), seed++, Shapes.Shade(hues[h], R(0.8f, 1.2f))); }
                Vector3 p = On(x, z); b.Empty("Room Light Night Ice Crystal " + lit + " " + hex[h] + " 6.5 1.3", x, z, p.y + 1.3f, false);
            }
            Put("Ice Isle Crystals", shine.ToMesh(), crystal); Debug.Log("[BWM] " + lit + " clusters of crystals that shine");
        }
        // loose stones and low drifts in the open
        for (int i = 0; i < 8000 && stones < 330; i++)
        {
            float a = R(0f, 6.2832f), r = Mathf.Sqrt(R(0.02f, 1f)) * IceIsle.Size, x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r, s = 0.16f + 0.5f * Mathf.Pow(R(0f, 1f), 2.2f);
            if (!Open(x, z, s, 5f)) continue;
            stones++;
            if (random.Next(3) == 0) Boulder(ice[Sector(x, z)], On(x, z), new Vector3(s * 1.7f, s * 1.3f, s * 1.5f), seed++, Frost(), 1);
            else Boulder(stone[Sector(x, z)], On(x, z), new Vector3(s * 1.8f, s * 1.2f, s * 1.5f), seed++, Granite(), 1);
        }
        for (int i = 0; i < 6000 && drifts < 60; i++)
        {
            float a = R(0f, 6.2832f), r = Mathf.Sqrt(R(0.02f, 1f)) * IceIsle.Size, x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r, w = R(1.1f, 2.8f);
            if (!Open(x, z, w * 1.3f, 6f)) continue;
            drifts++; Take(x, z, w); Drift(snow[Sector(x, z)], x, z, w * R(1.3f, 2.1f), w, w * R(0.16f, 0.3f), 135f + R(-16f, 16f), seed++);
        }
        int v = 0; Material rock = Rock(b);
        for (int i = 0; i < Sectors; i++)
        {
            v += stone[i].VertexCount + ice[i].VertexCount + snow[i].VertexCount;
            Put("Ice Isle Rocks " + i, stone[i].ToMesh(), rock); Put("Ice Isle Figures " + i, ice[i].ToMesh(), spires); Put("Ice Isle Ground Drifts " + i, snow[i].ToMesh(), ground);
        }
        Debug.Log("[BWM] the isle filled out: " + groups + " companies of boulders, " + tables + " perched stones, " + ridges + " ridges, " + clumps + " clumps of columns, solids and crystals, " + stones + " loose stones, " + drifts + " drifts (" + v / 1000 + "k vertices)");
    }

    // ---- what has a place of its own ----
    void SetPieces(MeshBuilder[] stone, MeshBuilder[] ice, MeshBuilder[] snow, Material crowned, Func<float, float, float> R, Func<Color> Frost)
    {
        Columns(stone[Sector(Causeway.x, Causeway.y)], ice[Sector(Causeway.x, Causeway.y)], Causeway.x, Causeway.y, 8f, 6.5f, 11);
        Columns(stone[Sector(Causeway2.x, Causeway2.y)], ice[Sector(Causeway2.x, Causeway2.y)], Causeway2.x, Causeway2.y, 6f, 4.4f, 12);

        // the ring of hewn ice: ten uprights, lintels over most of them, one fallen, a low table in the middle
        {
            MeshBuilder mb = ice[Sector(Henge.x + 0.1f, Henge.y)]; const int n = 10; const float ring = 7.4f;
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f) * 6.2832f / n, am = a + 3.1416f / n; Vector3 p = On(Henge.x + Mathf.Cos(a) * ring, Henge.y + Mathf.Sin(a) * ring); float yaw = 90f - a * Mathf.Rad2Deg; Color c = Frost(); c.a = 1f;
                if (i == 6) { Shapes.Bevel(mb, p + new Vector3(1.2f, 0.28f, -0.6f), new Vector3(1.3f, 0.75f, 3.6f), 0.1f, c, Quaternion.Euler(7f, yaw + 34f, 4f)); continue; }
                Shapes.Bevel(mb, p + Vector3.up * 1.45f, new Vector3(1.35f, 4.3f, 0.8f), 0.11f, c, Quaternion.Euler(R(-2f, 2f), yaw + R(-4f, 4f), R(-2f, 2f)));
                if (i == 5 || i == 2) continue;      // (gaps in the ring of lintels)
                c = Frost(); c.a = 1f; Vector3 q = On(Henge.x + Mathf.Cos(am) * ring * 0.965f, Henge.y + Mathf.Sin(am) * ring * 0.965f);
                Shapes.Bevel(mb, new Vector3(q.x, p.y + 3.95f, q.z), new Vector3(4.75f, 0.72f, 0.95f), 0.1f, c, Quaternion.Euler(0f, 90f - am * Mathf.Rad2Deg, R(-1f, 1f)));
            }
            Shapes.Bevel(mb, On(Henge.x, Henge.y, 0.25f), new Vector3(2.6f, 0.9f, 1.3f), 0.12f, new Color(0.85f, 1f, 1.1f, 1f), Quaternion.Euler(0f, 24f, 0f));
        }

        // the snowflake, stood on one of its points: six arms, each with three pairs of branches, a hexagon at its heart and one half way out
        {
            var mb = new MeshBuilder(); Vector3 c = On(Flake.x, Flake.y, 4.35f), n = new Vector3(Flake.x, 0f, Flake.y).normalized, right = Vector3.Cross(Vector3.up, n); var tint = new Color(0.95f, 1.06f, 1.12f, 0f);
            Vector3 W(float ang, float r) => c + (right * Mathf.Sin(ang) + Vector3.up * Mathf.Cos(ang)) * r;
            for (int k = 0; k < 6; k++)
            {
                float a = k * 1.0472f, a1 = a + 1.0472f; Blade(mb, W(a, 0.25f), W(a, 4.6f), n, 0.17f, 0.15f, tint);
                foreach ((float at, float l) in new[] { (1.55f, 0.95f), (2.45f, 1.35f), (3.4f, 0.9f) })
                    foreach (float s in new[] { -1f, 1f }) { Vector3 f = W(a, at), d = right * Mathf.Sin(a + s * 1.0472f) + Vector3.up * Mathf.Cos(a + s * 1.0472f); Blade(mb, f, f + d * l, n, 0.12f, 0.1f, tint); }
                Blade(mb, W(a, 1.02f), W(a1, 1.02f), n, 0.12f, 0.11f, tint);
                Vector3 p = W(a, 0.72f), q = W(a1, 0.72f), t = n * 0.03f, o = W(a + 0.5236f, 1f) - c;
                IceIsle.Face(mb, c + n * 0.16f, p + t, q + t, n, tint); IceIsle.Face(mb, c - n * 0.16f, p - t, q - t, -n, tint);
                IceIsle.Face(mb, p + t, q + t, q - t, o, tint); IceIsle.Face(mb, p + t, q - t, p - t, o, tint);
            }
            Put("Ice Isle Snowflake", mb.ToMesh(), crowned);
            Drift(snow[Sector(Flake.x, Flake.y)], Flake.x, Flake.y, 3.4f, 2.6f, 0.95f, 40f, 901);
            b.Empty("Room Light Night Ice Flake 9FD8FF 12.0 1.5", Flake.x - n.x * 2.6f, Flake.y - n.z * 2.6f, c.y - 2.2f, false);
        }

        // arches over the three ways that lead from the crown to the puzzles
        for (int i = 1; i < Ways.Length; i++)
        {
            Vector2 f = Ways[i].Item1, t = Ways[i].Item2, m = Vector2.Lerp(f, t, i == 2 ? 0.46f : 0.55f), d = (t - f).normalized, s = new Vector2(-d.y, d.x); MeshBuilder mb = ice[Sector(m.x, m.y)];
            Color c = Frost(); Arch(mb, On(m.x - s.x * 4.5f, m.y - s.y * 4.5f), On(m.x + s.x * 4.3f, m.y + s.y * 4.3f), 5.3f, 0.85f, 70 + i, c);
            foreach (float e in new[] { -4.5f, 4.3f })
            {
                Take(m.x + s.x * e, m.y + s.y * e, 2f);
                for (int k = 0; k < 4; k++) { float a = R(0f, 6.28f); IceIsle.Spire(mb, On(m.x + s.x * e * 1.08f + Mathf.Cos(a) * 0.9f, m.y + s.y * e * 1.08f + Mathf.Sin(a) * 0.9f, -0.5f), Vector3.up + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.4f, R(1.2f, 2.8f), R(0.25f, 0.5f), 7000 + i * 20 + k + (int)e, c); }
            }
            for (int k = 0; k < 9; k++) { float e = R(-0.62f, 0.62f), y = 5.3f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(e * 1.5f)), 0.72f) - 0.62f; IceIsle.Icicle(mb, On(m.x + s.x * e * 4.4f, m.y + s.y * e * 4.4f) + Vector3.up * y, R(0.35f, 1.05f), R(0.06f, 0.1f), 7200 + i * 20 + k, new Color(c.r, c.g, c.b, 0f)); }
        }

        // the garden of figures: each over a plinth of three steps, turning (Winter Walk), a light under it at night
        Material figure = IceIsle.Ice(b, "Ice Figures", 2f, 0.8f, true, m => { m.SetFloat("_Light", 0.13f); m.SetFloat("_Cracks", 0.7f); });
        for (int i = 0; i < Figures.Length; i++)
        {
            var (x, z, kind) = Figures[i]; MeshBuilder mb = ice[Sector(x, z)]; Vector3 p = On(x, z); Color c = Frost();
            for (int k = 0; k < 3; k++) Column(mb, p + Vector3.up * (k * 0.3f), 1.75f - k * 0.42f, 0.3f, i * 11f, new Color(c.r * 0.9f, c.g * 0.95f, c.b, 1f), new Color(c.r, c.g, c.b, 1f), 600 + i * 5 + k);
            var go = new MeshBuilder(); Figure(go, kind, Vector3.zero, kind == 3 ? 1.65f : 1.4f, Quaternion.Euler(kind == 4 ? 45f : 20f, 15f, kind == 4 ? 35.264f : 0f), Color.Lerp(i % 2 == 0 ? Blue : Violet, Teal, 0.3f), 0f);
            Piece piece = b.MeshPiece("Ice Figure " + i, go.ToMesh(), figure, false); piece.Transform.position = b.WorldPoint(x, z, p.y + 3.05f, false);
            b.Empty("Room Light Night Ice Figure " + i + " " + (i % 2 == 0 ? "8FD6FF" : "C7B4FF") + " 7.5 1.2", x, z, p.y + 1.35f, false);
        }
    }

    // ---- the den ----
    // A hollow mound: the same grid of directions for its outside and its inside, some cells left out of both for the way in, which is closed round between
    void Den(Material spires, Material bare, Material glow)
    {
        Vector2 at = IceIsle.Den; var mid = new Vector3(at.x, 0f, at.y); float way = Mathf.Atan2(at.y, at.x);
        const int N = 48, M = 14; var mb = new MeshBuilder(); var random = new System.Random(77); float R(float a, float c) => a + (c - a) * (float)random.NextDouble();
        Vector3 P(int i, int j, bool outside)
        {
            float a = way + i * 6.2832f / N, e = Mathf.Lerp(-9f, 90f, j / (float)M) * Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e));
            float k = outside ? 1f + 0.34f * (Creature.Noise(d * 2.1f + Vector3.one * 7f, 5) - 0.45f) + 0.12f * (Creature.Noise(d * 5.3f, 6) - 0.5f) : 1f + 0.1f * (Creature.Noise(d * 3f + Vector3.one * 3f, 8) - 0.5f);
            return mid + Vector3.Scale(d, outside ? new Vector3(5.1f, 3.5f, 5.1f) : new Vector3(2.95f, 2.35f, 2.95f)) * k;
        }
        bool Gone(int i, int j) { int k = (i % N + N) % N; if (k >= N / 2) k = k - N; return (k >= -2 && k <= 1 && j < 6) || (k >= -1 && k <= 0 && j < 7); }      // (30 degrees wide, rounded at its top)
        var white = new Color(0.94f, 1.02f, 1.05f, 1f); Vector3 hole = (P(0, 3, true) + P(0, 3, false)) * 0.5f;
        for (int i = 0; i < N; i++)
            for (int j = 0; j < M; j++)
            {
                if (Gone(i, j)) continue;
                foreach (bool o in new[] { true, false })
                {
                    Vector3 p = P(i, j, o), q = P(i + 1, j, o), u = P(i, j + 1, o), w = P(i + 1, j + 1, o), hint = ((p + w) * 0.5f - mid - Vector3.up * 0.2f) * (o ? 1f : -1f); float g = R(0.9f, 1.1f);
                    Color c = o ? white : new Color(0.9f * g, 1.04f * g, 1.1f * g, 0f);
                    IceIsle.Face(mb, p, q, w, hint, c); IceIsle.Face(mb, p, w, u, hint, c);
                }
                // the sides of the way in, where this cell borders a missing one
                void Wall(int i0, int j0, int i1, int j1, Vector3 towards) { Vector3 p = P(i0, j0, true), q = P(i1, j1, true), u = P(i0, j0, false), w = P(i1, j1, false); var c = new Color(0.86f, 1.02f, 1.1f, 0f); IceIsle.Face(mb, p, q, w, towards, c); IceIsle.Face(mb, p, w, u, towards, c); }
                Vector3 here = (P(i, j, true) + P(i + 1, j + 1, false)) * 0.5f;
                if (Gone(i - 1, j)) Wall(i, j, i, j + 1, hole - here);
                if (Gone(i + 1, j)) Wall(i + 1, j, i + 1, j + 1, hole - here);
                if (j > 0 && Gone(i, j - 1)) Wall(i, j, i + 1, j, Vector3.down);
            }
        Put("Ice Den Shell", mb.ToMesh(), IceIsle.Ice(b, "Ice Den", 0.15f, 1.1f, false, m => m.SetFloat("_Light", 0.07f)));

        // what hides it: spires and boulders against its back and sides, icicles over the way in
        var hide = new MeshBuilder(); var rocks = new MeshBuilder();
        for (int i = 0; i < 13; i++)
        {
            float a = way + Mathf.PI + (i - 6f) * 0.36f, r = R(4.6f, 6.4f); var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            if (i % 3 == 1) Boulder(rocks, On(at.x + d.x * r, at.y + d.z * r), new Vector3(R(2f, 3.2f), R(1.5f, 2.6f), R(1.8f, 2.8f)), 3000 + i, new Color(0.21f, 0.22f, 0.25f, 1f));
            else for (int k = 0; k < 3; k++) IceIsle.Spire(hide, On(at.x + d.x * r + R(-0.9f, 0.9f), at.y + d.z * r + R(-0.9f, 0.9f), -0.8f), Vector3.up + d * R(0.05f, 0.55f), R(2.4f, 6.4f) * (k == 0 ? 1f : 0.6f), R(0.45f, 1f), 3100 + i * 5 + k, Color.Lerp(Blue, Teal, R(0f, 1f)));
        }
        foreach (float s in new[] { -1f, 1f }) { float a = way + s * 0.56f; Boulder(rocks, On(at.x + Mathf.Cos(a) * 5.6f, at.y + Mathf.Sin(a) * 5.6f), new Vector3(2.2f, 1.9f, 2f), 3050 + (int)s, new Color(0.23f, 0.24f, 0.27f, 1f)); }
        var dir = new Vector3(Mathf.Cos(way), 0f, Mathf.Sin(way)); var across = new Vector3(-dir.z, 0f, dir.x);
        for (int i = 0; i < 9; i++) { float s = (i - 4f) * 0.24f; IceIsle.Icicle(hide, mid + dir * (4.5f - Mathf.Abs(s) * 0.25f) + across * s + Vector3.up * (2.36f - Mathf.Abs(s) * 0.35f), R(0.25f, 0.7f), R(0.045f, 0.08f), 3300 + i, new Color(0.95f, 1.05f, 1.1f, 0f)); }
        Put("Ice Den Spires", hide.ToMesh(), spires);
        Put("Ice Den Rocks", rocks.ToMesh(), Rock(b));

        // inside: a nest of straw with a red blanket, presents, candy canes, a ball, a little tree, a string of lights round the wall
        var home = new MeshBuilder(); var lights = new MeshBuilder(); Vector3 nest = mid - dir * 0.75f; Color straw = Kit.Dry(B(196, 160, 92)), red = Kit.Dry(B(186, 26, 32)), milk = Kit.Dry(B(240, 238, 232)), gold = Kit.Dry(B(214, 170, 66)), fir = Kit.Dry(B(24, 74, 44));
        for (int i = 0; i < 150; i++)
        {
            float a = R(0f, 6.2832f), r = 1.02f + R(-0.16f, 0.16f), y = 0.05f + R(0f, 0.24f) * (1f - Mathf.Abs(r - 1.02f) * 3f); Vector3 p = nest + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), t = new Vector3(-Mathf.Sin(a), R(-0.35f, 0.35f), Mathf.Cos(a)) + new Vector3(R(-0.4f, 0.4f), 0f, R(-0.4f, 0.4f)); t.Normalize();
            Shapes.Cyl(home, p - t * 0.24f, p + t * 0.24f, 0.024f, 0.012f, Shapes.Shade(straw, R(0.75f, 1.15f)), 5);
        }
        Shapes.Torus(home, nest + Vector3.up * 0.08f, Vector3.up, 1.02f, 0.15f, Shapes.Shade(straw, 0.75f), 30, 8);
        for (int i = 0; i < 49; i++) for (int j = 0; j < 49; j++)      // (a plump cushion, checked: a square cloth drawn round, so that its stripes are whole)
        {
            Vector3 Q(int a, int c, out Vector3 up) { float x = a / 24.5f - 1f, z = c / 24.5f - 1f, px = x * Mathf.Sqrt(1f - z * z * 0.5f), pz = z * Mathf.Sqrt(1f - x * x * 0.5f), r2 = Mathf.Min(0.97f, px * px + pz * pz), h = Mathf.Sqrt(1f - r2); up = new Vector3(px / 0.96f, h / CushionHigh, pz / 0.96f).normalized; return nest + new Vector3(px * 0.96f, h * CushionHigh, pz * 0.96f); }
            Vector3 p = Q(i, j, out Vector3 n0), q = Q(i + 1, j, out Vector3 n1), w = Q(i + 1, j + 1, out Vector3 n2), u = Q(i, j + 1, out Vector3 n3); bool sx = i % 7 == 3, sz = j % 7 == 3; Color c0 = sx && sz ? gold : sx || sz ? fir : red; Creature.SQuad(home, p, q, w, u, n0, n1, n2, n3, c0, c0, c0, c0);
        }
        Color[] papers = { Kit.Dry(B(36, 92, 56)), red, Kit.Dry(B(44, 78, 150)), gold, Kit.Dry(B(150, 60, 120)) };
        (float a, float r, float s)[] gifts = { (1.2f, 2.25f, 0.5f), (1.46f, 2.35f, 0.36f), (1.02f, 2.3f, 0.32f), (-1.15f, 2.3f, 0.44f), (-1.42f, 2.28f, 0.34f), (1.28f, 1.78f, 0.26f) };
        for (int i = 0; i < gifts.Length; i++) { float a = way + gifts[i].a; Vector3 p = mid + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * gifts[i].r; TheTreePuzzle.Present(home, p, new Vector3(gifts[i].s, gifts[i].s * R(0.6f, 1f), gifts[i].s * R(0.8f, 1.1f)), papers[i % papers.Length], i % 2 == 0 ? gold : milk, R(0f, 90f), true); }
        foreach (float s in new[] { -1f, 1f }) Cane(home, mid + dir * 2.45f + across * s * 1.28f, 1.1f, across * -s, red, milk);
        { float a = way - 2.35f; LittleTree(home, lights, mid + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 2.1f, 1.25f); }
        Creature.Ellipsoid(home, mid + dir * 1.15f - across * 1.35f + Vector3.up * 0.16f, Vector3.one * 0.16f, Quaternion.Euler(20f, 30f, 40f), u => Mathf.Abs(u.y) > 0.93f ? gold : Mathf.Repeat(Mathf.Atan2(u.z, u.x) / 6.2832f * 3f, 1f) < 0.5f ? red : milk, 24, 14);      // (its ball)
        for (int i = 0; i < 40; i++)
        {
            float t = (i + 0.5f) / 40f, a = way + 0.42f + t * (6.2832f - 0.84f), sag = 0.16f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 6f)), e = Mathf.Asin(Mathf.Clamp((1.62f - sag) / 2.35f, 0f, 1f));
            Kit.AddGlow(lights, mid + new Vector3(Mathf.Cos(a) * Mathf.Cos(e) * 2.78f, 1.6f - sag, Mathf.Sin(a) * Mathf.Cos(e) * 2.78f), new Vector3(0.055f, 0.08f, 0.055f), i * 40f, Kit.BulbColors[i % Kit.BulbColors.Length], i * 0.37f);
        }
        Put("Ice Den Home", home.ToMesh(), bare); Put("Ice Den Lights", lights.ToMesh(), glow, false);
        b.Empty("Room Light Ice Den FFB46E 6.5 1.5", at.x - dir.x * 0.3f, at.y - dir.z * 0.3f, 1.75f, false);
        Debug.Log("[BWM] the den: its way in looks out over the rim, " + (IceIsle.Rim(way) - at.magnitude).ToString("0") + " m from it");
    }
    const float CushionHigh = 0.17f;
    static Color B(int r, int g, int bl) => new Color(r / 255f, g / 255f, bl / 255f).linear;

    // a candy cane stood in the snow, its crook towards 'to'
    static void Cane(MeshBuilder mb, Vector3 foot, float high, Vector3 to, Color red, Color white)
    {
        float r = high * 0.2f; var p = new List<Vector3> { foot - Vector3.up * 0.15f, foot + Vector3.up * high * 0.25f, foot + Vector3.up * high * 0.5f, foot + Vector3.up * (high - r) };
        for (int i = 1; i <= 7; i++) { float a = i / 7f * 3.4f; p.Add(foot + Vector3.up * (high - r + Mathf.Sin(a) * r) + to.normalized * (r - Mathf.Cos(a) * r)); }
        var fine = new List<Vector3>(); for (int i = 0; i < p.Count - 1; i++) for (int k = 0; k < 4; k++) fine.Add(Vector3.Lerp(p[i], p[i + 1], k / 4f)); fine.Add(p[p.Count - 1]);
        var rr = new float[fine.Count]; for (int i = 0; i < rr.Length; i++) rr[i] = high * 0.042f;
        Creature.Tube(mb, fine.ToArray(), rr, t => Mathf.Repeat(t * 11f, 1f) < 0.5f ? red : white, 9, true);
    }
    // a little fir with a star and lights
    static void LittleTree(MeshBuilder mb, MeshBuilder lights, Vector3 foot, float high)
    {
        Color green = Kit.Dry(B(30, 84, 44)), pot = Kit.Dry(B(120, 70, 40));
        Shapes.Cyl(mb, foot, foot + Vector3.up * high * 0.16f, high * 0.1f, high * 0.13f, pot, 12);
        for (int k = 0; k < 4; k++)
        {
            float y = high * (0.16f + 0.19f * k), r = high * (0.3f - 0.062f * k); Shapes.Cyl(mb, foot + Vector3.up * y, foot + Vector3.up * (y + high * 0.3f), r, 0.004f, Shapes.Shade(green, 0.85f + 0.12f * k), 14);
            for (int i = 0; i < 6; i++) { float a = i * 1.0472f + k * 0.5f; Kit.AddGlow(lights, foot + new Vector3(Mathf.Cos(a) * r * 0.93f, y + 0.02f, Mathf.Sin(a) * r * 0.93f), Vector3.one * 0.038f, 0f, Kit.BulbColors[(i + k) % Kit.BulbColors.Length], i * 0.21f + k); }
        }
        Kit.AddGlow(lights, foot + Vector3.up * high * 1.05f, Vector3.one * 0.09f, 45f, new Color(1f, 0.8f, 0.35f), 0.4f);
    }
}
