// The puzzles' own buildings, dressed in detail by one rule (2026-12-11, the last part of the buildings' upgrade; the user:
// "significant visual upgrades for all generated models ... buildings"). Every puzzle's huts, booths, belfries and
// workshops were built as flat-coloured boxes (Kit.AddBox and each puzzle's own Block), with SDK parts hung on their
// faces. Run at the end of each puzzle's build (Cli.BuildOne, PuzzleDef.DressBuildings), this finds those boxes' faces
// in the built meshes and draws over them, in one piece with no collider ("Buildings Dressing"):
//   - a wall face that looks out (rays up and out from it meet none of the puzzle's own colliders: a face with its own
//     roof over it is inside a room, and stays as it was) gets, by its colour: hewn log courses with a stone footing
//     (wood), boards and battens with rails (paint), fieldstones (grey), mortar courses (brick); white, cream and ice
//     faces and the dark display boards are left alone;
//   - a sloping roof face gets standing seams, a fascia along its lower edge and icicles; a flat roof (2.2 m up or
//     more) a fascia round its edges and icicles.
// Anything else of the puzzle's that stands in front of a face (an SDK part, glass, a light string, a painted picture)
// leaves a gap in the dressing round it, so nothing hung on a wall is covered. Logs crossing at a corner where two
// outward faces meet. The old boxes stay exactly as they were: the colliders, and the inside faces where parts hang.
using System;
using System.Collections.Generic;
using System.Linq;
using Bwm;
using UnityEngine;

public static partial class Buildings
{
    struct DressFace { public Vector3 o, along, n; public float a0, a1, y0, y1; public Color c; public int kind; public bool ext0, ext1; }
    struct Gap { public float a0, a1, y0, y1; }

    const float LogCourse = 0.3f, LogProud = 0.22f;

    static readonly string[] DressNever = { "Piste", "Kicker", "Ice", "Soft Snow", "Snowfall", "Pad", "Ramp", "Floor", "Ground", "Bank", "Drift", "Glass", "Dressing",
        "Start Corner", "How To", "Teleporter", "Blindfold", "Collider", "Globe", "Lane", "Track", "Course", "Mound", "Rock", "Tree", "Fir" };

    public static void DressPuzzle(PuzzleBuilder b, GameObject root, IEnumerable<string> skip)
    {
        Physics.SyncTransforms();
        Transform rt = root.transform;
        var skipSet = new HashSet<string>(skip ?? Array.Empty<string>());
        var pieces = new List<(MeshFilter mf, Renderer r)>();
        foreach (MeshCollider mc in root.GetComponentsInChildren<MeshCollider>(true))
        {
            var mf = mc.GetComponent<MeshFilter>();
            var r = mc.GetComponent<MeshRenderer>();
            if (mf == null || r == null || mc.sharedMesh == null || mf.sharedMesh != mc.sharedMesh || mc.isTrigger) continue;      // (pieces drawn already keep their old mesh as the collider only)
            if (r.sharedMaterial == null || r.sharedMaterial.name != "Snowy") continue;
            if (skipSet.Contains(mc.name) || DressNever.Any(w => mc.name.Contains(w))) continue;
            pieces.Add((mf, r));
        }
        // what stands in front of faces: every other renderer of the puzzle's, but the ground-sized ones
        var obstacles = new List<Vector3[]>();
        var pieceRenderers = new HashSet<Renderer>(pieces.Select(p => p.r));
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (pieceRenderers.Contains(r) || r is ParticleSystemRenderer) continue;
            Bounds bb = r.bounds;
            if (bb.size.x > 7f && bb.size.z > 7f) continue;
            var corners = new Vector3[8];
            for (int k = 0; k < 8; k++)
                corners[k] = rt.InverseTransformPoint(new Vector3((k & 1) == 0 ? bb.min.x : bb.max.x, (k & 2) == 0 ? bb.min.y : bb.max.y, (k & 4) == 0 ? bb.min.z : bb.max.z));
            obstacles.Add(corners);
        }
        bool Ours(Collider c) => c != null && !c.isTrigger && c.transform.IsChildOf(rt);
        bool Roofed(Vector3 p, Vector3 dir)
        {
            foreach (RaycastHit h in Physics.RaycastAll(rt.TransformPoint(p), rt.TransformDirection(dir), 15f))
                if (Ours(h.collider)) return true;
            return false;
        }

        var faces = new List<DressFace>();
        var roofs = new List<(Vector3[] q, Vector3 n, Color c)>();
        int inner = 0, blocked = 0;
        foreach (var (mf, r) in pieces)
        {
            Mesh mesh = mf.sharedMesh;
            Vector3[] v = mesh.vertices;
            Color[] col = mesh.colors;
            int[] t = mesh.triangles;
            Transform pt = mf.transform;
            Vector3 L(int i) => rt.InverseTransformPoint(pt.TransformPoint(v[i]));
            for (int i = 0; i + 5 < t.Length; i += 3)
            {
                Vector3 p0 = L(t[i]), p1 = L(t[i + 1]), p2 = L(t[i + 2]);
                Vector3 q0 = L(t[i + 3]), q1 = L(t[i + 4]), q2 = L(t[i + 5]);
                Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
                Vector3 n2 = Vector3.Cross(q1 - q0, q2 - q0);
                if (n.sqrMagnitude < 1e-6f || n2.sqrMagnitude < 1e-6f) continue;
                n.Normalize(); n2.Normalize();
                if (Vector3.Dot(n, n2) < 0.999f) continue;
                var pts = new List<Vector3> { p0, p1, p2 };
                int shared = 0;
                foreach (Vector3 q in new[] { q0, q1, q2 })
                {
                    if (pts.Any(p => (p - q).sqrMagnitude < 1e-6f)) shared++;
                    else pts.Add(q);
                }
                if (shared != 2 || pts.Count != 4) continue;
                float area = Vector3.Cross(p1 - p0, p2 - p0).magnitude / 2f + Vector3.Cross(q1 - q0, q2 - q0).magnitude / 2f;
                Color c = col != null && col.Length == v.Length ? col[t[i]] : Color.white;
                if (Mathf.Abs(n.y) < 0.08f)      // a wall's face
                {
                    Vector3 along = Vector3.Cross(Vector3.up, n).normalized;
                    float a0 = float.MaxValue, a1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
                    foreach (Vector3 p in pts) { float a = Vector3.Dot(p, along); a0 = Mathf.Min(a0, a); a1 = Mathf.Max(a1, a); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y); }
                    if (Mathf.Abs((a1 - a0) * (y1 - y0) - area) > 0.05f * area + 0.01f) continue;      // (not a rectangle standing upright)
                    y0 = Mathf.Max(y0, 0f);
                    if (a1 - a0 < 0.8f || y1 - y0 < 1.6f) continue;
                    int kind = Style(c);
                    if (kind < 0) continue;
                    Vector3 o = n * Vector3.Dot(p0, n);      // the face's plane, through the origin's foot
                    var f = new DressFace { o = o, along = along, n = n, a0 = a0, a1 = a1, y0 = y0, y1 = y1, c = c, kind = kind };
                    // does it look out? Rays up and out from three points of it; a face with the puzzle's own roof over it
                    // (or its own wall right in front of it) is inside
                    int roofed = 0;
                    foreach (float s in new[] { 0.25f, 0.5f, 0.75f })
                    {
                        Vector3 p = o + along * Mathf.Lerp(a0, a1, s) + Vector3.up * Mathf.Lerp(y0, y1, 0.6f) + n * 0.03f;
                        if (Roofed(p, (n + Vector3.up).normalized) && Roofed(p, (n * 0.35f + Vector3.up).normalized)) roofed++;
                    }
                    if (roofed >= 2) { inner++; continue; }
                    {
                        Vector3 mid = o + along * ((a0 + a1) / 2f) + Vector3.up * ((y0 + y1) / 2f) + n * 0.03f;
                        bool close = false;
                        foreach (RaycastHit h in Physics.RaycastAll(rt.TransformPoint(mid), rt.TransformDirection(n), 0.6f)) if (Ours(h.collider)) close = true;
                        if (close) { blocked++; continue; }
                    }
                    faces.Add(f);
                }
                else if (n.y > 0.25f && area > 1.2f)      // a roof's face, sloping or flat
                {
                    float lowY = pts.Min(p => p.y);
                    if (lowY < 2.0f) continue;
                    if (Style(c) == -2 || Style(c) == 5) continue;      // (snow and ice)
                    roofs.Add((pts.ToArray(), n, c));
                }
            }
        }
        // logs cross at a corner where two outward faces of logs meet
        for (int i = 0; i < faces.Count; i++)
        {
            DressFace f = faces[i];
            if (f.kind != 0) continue;
            for (int j = 0; j < faces.Count; j++)
            {
                if (i == j || faces[j].kind != 0 || Mathf.Abs(Vector3.Dot(faces[j].n, f.n)) > 0.1f) continue;
                DressFace g = faces[j];
                Vector3 e0 = f.o + f.along * f.a0, e1 = f.o + f.along * f.a1;
                Vector3 g0 = g.o + g.along * g.a0, g1 = g.o + g.along * g.a1;
                foreach (Vector3 ge in new[] { g0, g1 })
                {
                    Vector2 d0 = new Vector2(ge.x - e0.x, ge.z - e0.z), d1 = new Vector2(ge.x - e1.x, ge.z - e1.z);
                    if (d0.magnitude < 0.35f) f.ext0 = true;
                    if (d1.magnitude < 0.35f) f.ext1 = true;
                }
            }
            faces[i] = f;
        }

        var look = new MeshBuilder();
        int[] count = new int[6];
        int gapCount = 0, seed = 7;
        foreach (char ch in b.Name) seed = seed * 31 + ch;
        var random = new System.Random(seed & 0xffff);
        foreach (DressFace f in faces)
        {
            // gaps round whatever stands in front of the face
            var gaps = new List<Gap>();
            float depth = f.kind == 0 ? LogProud + 0.12f : 0.12f;
            foreach (Vector3[] corners in obstacles)
            {
                float oa0 = float.MaxValue, oa1 = float.MinValue, oy0 = float.MaxValue, oy1 = float.MinValue, on0 = float.MaxValue, on1 = float.MinValue;
                foreach (Vector3 p in corners)
                {
                    float a = Vector3.Dot(p, f.along), d = Vector3.Dot(p - f.o, f.n);
                    oa0 = Mathf.Min(oa0, a); oa1 = Mathf.Max(oa1, a); oy0 = Mathf.Min(oy0, p.y); oy1 = Mathf.Max(oy1, p.y); on0 = Mathf.Min(on0, d); on1 = Mathf.Max(on1, d);
                }
                if (on1 < -0.02f || on0 > depth || oa1 < f.a0 - 0.3f || oa0 > f.a1 + 0.3f || oy1 < f.y0 + 0.12f || oy0 > f.y1) continue;      // (not the pad it stands on)
                gaps.Add(new Gap { a0 = oa0 - 0.08f, a1 = oa1 + 0.08f, y0 = oy0 - 0.08f, y1 = oy1 + 0.08f });
            }
            gapCount += gaps.Count;
            count[f.kind]++;
            int s = random.Next(1, 100000);
            switch (f.kind)
            {
                case 0: DressLogs(look, f, gaps, s); break;
                case 1: DressBoards(look, f, gaps); break;
                case 2: DressStones(look, f, gaps, s); break;
                case 3: DressBricks(look, f, gaps); break;
                case 4: DressTimbers(look, f, gaps); break;
                case 5: DressSnowBlocks(look, f, gaps, s); break;
            }
        }
        foreach (var (q, n, c) in roofs) DressRoof(look, q, n, c, random.Next(1, 100000));
        Debug.Log("[BWM] " + b.Name + ": buildings dressed: " + faces.Count + " faces (" + count[0] + " logs, " + count[1] + " boards, " + count[2] + " stone, " + count[3]
            + " brick, " + count[4] + " half-timbered, " + count[5] + " snow or ice blocks; " + gapCount + " gaps round parts), " + roofs.Count + " roof faces; " + inner + " inside faces and " + blocked + " faces with a wall in front left alone; " + look.VertexCount + " vertices");
        if (look.VertexCount == 0) return;
        Piece piece = b.MeshPiece("Buildings Dressing", look.ToMesh(), IsleKit.Snowy(b), false);
        piece.Transform.localPosition = Vector3.zero;
        piece.Transform.localRotation = Quaternion.identity;
    }

    // a face's style by its colour: 0 logs (wood), 1 boards (paint), 2 stone (grey), 3 brick; -1 left alone (display
    // boards, white and cream), -2 snow and ice
    static int Style(Color c)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        if (c.a < 0.5f && c.r > 0.9f && c.g < 0.1f) return -2;      // (loose snow's marker colour for BWM/Snow)
        if (v > 0.6f && s < 0.4f && h > 0.42f && h < 0.72f) return 5;       // walls of snow or ice: cut blocks
        if (v > 0.8f && s < 0.1f) return 5;
        if (v > 0.68f && s < 0.35f) return h > 0.04f && h < 0.2f ? 4 : -1;      // cream: plaster, half-timbered
        if (h > 0.5f && h < 0.7f && s < 0.4f && v < 0.35f) return -1;      // the display boards' blue-grey
        if (s < 0.16f) return v > 0.25f ? 2 : 1;
        if (h > 0.02f && h < 0.14f && s > 0.3f && v < 0.5f) return 0;
        if (h < 0.06f && s < 0.7f && v >= 0.5f) return 3;
        return 1;
    }

    // the spans along a face of the band y0..y1 that no gap covers
    static List<(float, float)> OpenSpans(float a0, float a1, float y0, float y1, List<Gap> gaps)
    {
        var spans = new List<(float, float)> { (a0, a1) };
        foreach (Gap g in gaps)
        {
            if (g.y1 < y0 || g.y0 > y1) continue;
            var next = new List<(float, float)>();
            foreach (var (s0, s1) in spans)
            {
                if (g.a1 <= s0 || g.a0 >= s1) { next.Add((s0, s1)); continue; }
                if (g.a0 > s0 + 0.05f) next.Add((s0, g.a0));
                if (g.a1 < s1 - 0.05f) next.Add((g.a1, s1));
            }
            spans = next;
        }
        return spans;
    }

    static void DressLogs(MeshBuilder m, DressFace f, List<Gap> gaps, int seed)
    {
        var random = new System.Random(seed);
        float r = LogCourse * 0.52f;
        Vector3 Pt(float a, float y) => f.o + f.along * a + Vector3.up * y + f.n * (r * 0.6f);
        float a0 = f.a0 - (f.ext0 ? LogProud : 0f), a1 = f.a1 + (f.ext1 ? LogProud : 0f);
        float logFrom = f.y0 < 0.05f ? 0.3f : f.y0;
        for (float y = logFrom + LogCourse / 2f; y < f.y1 - LogCourse * 0.2f; y += LogCourse)
        {
            float k = 0.88f + 0.24f * (float)random.NextDouble();
            Color bark = new Color(f.c.r * k, f.c.g * k, f.c.b * k, f.c.a);
            foreach (var (s0, s1) in OpenSpans(a0, a1, y - r, y + r, gaps))
                if (s1 - s0 > 0.25f) Shapes.Log(m, Pt(s0, y), Pt(s1, y), Vector3.up, r, r * 0.8f, bark, HutLogEnd, true, true, 2.6f, 8);
        }
        if (f.y0 < 0.05f)      // a footing of fieldstones under the logs
            foreach (var (s0, s1) in OpenSpans(f.a0, f.a1, 0f, 0.3f, gaps))
                StoneBand(m, f.o + f.along * s0, f.o + f.along * s1, f.n, 0f, 0.3f, new Color(0.55f, 0.55f, 0.57f), seed + 1);
    }

    static void DressBoards(MeshBuilder m, DressFace f, List<Gap> gaps)
    {
        Quaternion q = Quaternion.LookRotation(f.n, Vector3.up);
        Color batten = S(f.c, 0.78f), rail = S(f.c, 0.62f);
        for (float a = f.a0 + 0.15f; a < f.a1 - 0.05f; a += 0.3f)
        {
            // the batten in pieces between the gaps it crosses
            float yy = f.y0;
            var cuts = gaps.Where(g => g.a0 < a + 0.03f && g.a1 > a - 0.03f).OrderBy(g => g.y0).ToList();
            foreach (Gap g in cuts.Concat(new[] { new Gap { y0 = f.y1, y1 = f.y1 } }))
            {
                float top = Mathf.Min(g.y0, f.y1);
                if (top - yy > 0.1f) Shapes.Bevel(m, f.o + f.along * a + Vector3.up * ((yy + top) / 2f) + f.n * 0.015f, new Vector3(0.06f, top - yy, 0.03f), 0f, batten, q);
                yy = Mathf.Max(yy, g.y1);
            }
        }
        foreach (float y in new[] { f.y0 + 0.08f, f.y1 - 0.06f })
            foreach (var (s0, s1) in OpenSpans(f.a0, f.a1, y - 0.06f, y + 0.06f, gaps))
                if (s1 - s0 > 0.1f) Shapes.Bevel(m, f.o + f.along * ((s0 + s1) / 2f) + Vector3.up * y + f.n * 0.02f, new Vector3(s1 - s0, 0.12f, 0.04f), 0.006f, rail, q);
    }

    static void DressStones(MeshBuilder m, DressFace f, List<Gap> gaps, int seed)
    {
        // in bands of a stone's height, each band's spans between gaps; the stone a warm grey (the face's own blue-grey read
        // as ice under the snow's light)
        Color stone = Color.Lerp(f.c, new Color(0.58f, 0.55f, 0.5f, f.c.a), 0.65f);
        for (float y = f.y0; y < f.y1 - 0.1f; y += 0.48f)
        {
            float top = Mathf.Min(f.y1, y + 0.48f);
            foreach (var (s0, s1) in OpenSpans(f.a0, f.a1, y, top, gaps))
                if (s1 - s0 > 0.3f) StoneBand(m, f.o + f.along * s0, f.o + f.along * s1, f.n, y, top, stone, seed++);
        }
    }

    static void DressBricks(MeshBuilder m, DressFace f, List<Gap> gaps)
    {
        Quaternion q = Quaternion.LookRotation(f.n, Vector3.up);
        Color mortar = S(f.c, 0.62f);
        for (float y = f.y0 + 0.15f; y < f.y1 - 0.05f; y += 0.15f)
            foreach (var (s0, s1) in OpenSpans(f.a0, f.a1, y - 0.01f, y + 0.01f, gaps))
                if (s1 - s0 > 0.1f) Shapes.Bevel(m, f.o + f.along * ((s0 + s1) / 2f) + Vector3.up * y + f.n * 0.006f, new Vector3(s1 - s0, 0.018f, 0.012f), 0f, mortar, q);
    }

    // a wall of snow or ice: courses of cut blocks, staggered, their edges rounded, a little proud of the face, each a
    // shade lighter or bluer than the next; the joints are the wall behind
    static void DressSnowBlocks(MeshBuilder m, DressFace f, List<Gap> gaps, int seed)
    {
        var random = new System.Random(seed);
        Quaternion q = Quaternion.LookRotation(f.n, Vector3.up);
        int row = 0;
        for (float y = f.y0; y < f.y1 - 0.1f; y += 0.36f, row++)
        {
            float top = Mathf.Min(f.y1, y + 0.36f), h = top - y - 0.035f;
            if (h < 0.08f) break;
            foreach (var (s0, s1) in OpenSpans(f.a0, f.a1, y, top, gaps))
            {
                float a = s0 + (row % 2 == 0 ? 0f : 0.4f) * (float)random.NextDouble();
                if (a > s0 + 0.05f) { float w0 = a - s0 - 0.035f; if (w0 > 0.1f) Block(s0, a - 0.035f); }
                while (a < s1 - 0.1f)
                {
                    float w = Mathf.Min(0.6f + 0.4f * (float)random.NextDouble(), s1 - a);
                    if (s1 - (a + w) < 0.15f) w = s1 - a;
                    Block(a, a + w - 0.035f);
                    a += w;
                }
                void Block(float b0, float b1)
                {
                    float k = 0.95f + 0.07f * (float)random.NextDouble();
                    Color c = new Color(Mathf.Min(1f, f.c.r * k), Mathf.Min(1f, f.c.g * k), Mathf.Min(1f, f.c.b * (k + 0.03f)), f.c.a);
                    float d = 0.035f + 0.02f * (float)random.NextDouble();
                    Shapes.Bevel(m, f.o + f.along * ((b0 + b1) / 2f) + Vector3.up * (y + 0.0175f + h / 2f) + f.n * (d / 2f - 0.005f), new Vector3(b1 - b0, h, d), 0f, c, q);      // (square-edged: a rounded block is 104 vertices, this 24)
                }
            }
        }
    }

    // a plaster face, half-timbered: a sill, a top plate and a middle rail, posts about every 1.4 m, braces in the end bays
    static void DressTimbers(MeshBuilder m, DressFace f, List<Gap> gaps)
    {
        Quaternion q = Quaternion.LookRotation(f.n, Vector3.up);
        Color timber = new Color(0.26f, 0.17f, 0.11f, f.c.a);
        Vector3 At(float a, float y) => f.o + f.along * a + Vector3.up * y + f.n * 0.025f;
        foreach (float y in new[] { f.y0 + 0.08f, (f.y0 + f.y1) / 2f, f.y1 - 0.08f })
            foreach (var (s0, s1) in OpenSpans(f.a0, f.a1, y - 0.07f, y + 0.07f, gaps))
                if (s1 - s0 > 0.15f) Shapes.Bevel(m, At((s0 + s1) / 2f, y), new Vector3(s1 - s0, 0.14f, 0.05f), 0.008f, timber, q);
        int bays = Mathf.Max(1, Mathf.RoundToInt((f.a1 - f.a0) / 1.4f));
        float w = (f.a1 - f.a0) / bays;
        for (int k = 0; k <= bays; k++)
        {
            float a = Mathf.Clamp(f.a0 + k * w, f.a0 + 0.07f, f.a1 - 0.07f);
            if (gaps.Any(g => g.a0 < a + 0.07f && g.a1 > a - 0.07f)) continue;
            Shapes.Bevel(m, At(a, (f.y0 + f.y1) / 2f), new Vector3(0.14f, f.y1 - f.y0, 0.05f), 0.008f, timber, q);
        }
        foreach (int k in new[] { 0, bays - 1 })
        {
            float b0 = f.a0 + k * w + 0.07f, b1 = f.a0 + (k + 1) * w - 0.07f, yl = f.y0 + 0.15f, yh = (f.y0 + f.y1) / 2f - 0.07f;
            if (gaps.Any(g => g.a0 < b1 && g.a1 > b0 && g.y0 < yh && g.y1 > yl)) continue;
            Vector3 from = k == 0 ? At(b0, yl) : At(b1, yl), to = k == 0 ? At(b1, yh) : At(b0, yh);
            Shapes.Beam(m, from, to, f.n, 0.12f, 0.05f, timber);
        }
    }

    // a roof's face (four corners q, normal n): standing seams down the slope, a fascia along its lower edge (all four
    // edges of a flat one), icicles under it
    static void DressRoof(MeshBuilder m, Vector3[] q, Vector3 n, Color c, int seed)
    {
        var random = new System.Random(seed);
        bool flat = n.y > 0.97f;
        Vector3 down = flat ? Vector3.forward : (Vector3.down - n * Vector3.Dot(Vector3.down, n)).normalized;
        Vector3 across = Vector3.Cross(n, down).normalized;
        Vector3 centre = (q[0] + q[1] + q[2] + q[3]) / 4f;
        float c0 = float.MaxValue, c1 = float.MinValue, d0 = float.MaxValue, d1 = float.MinValue;
        foreach (Vector3 p in q) { float a = Vector3.Dot(p - centre, across), d = Vector3.Dot(p - centre, down); c0 = Mathf.Min(c0, a); c1 = Mathf.Max(c1, a); d0 = Mathf.Min(d0, d); d1 = Mathf.Max(d1, d); }
        Vector3 P(float a, float d) => centre + across * a + down * d;
        if (c1 - c0 < 1.0f || d1 - d0 < (flat ? 1.0f : 0.8f)) return;      // (the top of a wall is not a roof)
        Color seam = S(c, 1.18f), fascia = S(c, 0.7f);
        if (!flat)
            for (float a = c0 + 0.22f; a < c1 - 0.1f; a += 0.45f)
                Shapes.Beam(m, P(a, d0) + n * 0.015f, P(a, d1) + n * 0.015f, n, 0.035f, 0.03f, seam);
        var edges = new List<(Vector3, Vector3, Vector3)>();      // (from, to, outward)
        edges.Add((P(c0, d1), P(c1, d1), down));
        if (flat) { edges.Add((P(c0, d0), P(c1, d0), -down)); edges.Add((P(c0, d0), P(c0, d1), -across)); edges.Add((P(c1, d0), P(c1, d1), across)); }
        foreach (var (e0, e1, outward) in edges)
        {
            Vector3 o = new Vector3(outward.x, 0f, outward.z).normalized;
            Shapes.Beam(m, e0 + o * 0.03f - Vector3.up * 0.08f, e1 + o * 0.03f - Vector3.up * 0.08f, o, 0.2f, 0.05f, fascia, 0.006f);
            float len = (e1 - e0).magnitude;
            for (float s = 0.1f; s < len - 0.1f; s += 0.14f + 0.3f * (float)random.NextDouble())
            {
                float l = 0.04f + 0.22f * Mathf.Pow((float)random.NextDouble(), 2.2f);
                Shapes.Icicle(m, Vector3.Lerp(e0, e1, s / len) + o * 0.04f - Vector3.up * 0.18f, l, 0.01f + l * 0.06f, Ice);
            }
        }
    }
}
