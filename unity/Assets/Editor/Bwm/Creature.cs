// A skinned creature built from shapes that flow into one another (2026-12-10; the user: "significant visual upgrades for
// all generated models for dinosaurs, monsters ... Give the animals fluid animations"). Until then every animal was a
// handful of separate flat-shaded blobs, each a rigid part turned at a pivot: a neck that bent like a stick, legs like
// table legs. Now:
//  - Bones: named transforms in a hierarchy, each made with no rotation of its own (all axes as the creature's), so an
//    animator's angles mean the same on every bone. Winter Walk's CreatureRig moves them.
//  - Shapes: each a chain of points with an ellipse of half sizes at each point (a tapering limb, a barrel of a body, a
//    neck), every point bound to a bone. All shapes are merged into one signed distance field with smooth unions (a
//    neck flows into the shoulders, a thigh into the flank), and its surface is taken out with surface nets on a fine
//    grid, sampled only near the skin (a coarse pass finds where the skin is).
//  - Every vertex is weighted to the bones of the shapes nearest it (up to four), and painted by those shapes' colour
//    functions; the shading of its creases (how much of the field shuts it in, along its normal) is baked into its colour.
//  - Details (eyes, nails, horns, plates, a hat) are ordinary meshes, each bound wholly to one bone.
//  - Hit boxes: empty children named "Hit ..." whose scale is the box (a light gun's beam, a rider's aim, Winter Walk).
// The result is one SkinnedMeshRenderer on the bone "Body" (one draw call); proven in the game first with a column of six
// bones (the skin spike of 2026-12-10: it bends, at four bones a vertex on Very High and one on Low).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bwm
{
    public sealed class Creature
    {
        // a bone: where it is and how it is turned at rest, both in the creature's space (most are not turned: an eyelid is, so
        // that it closes about its own x)
        public sealed class BoneDef { public string Name; public int Parent; public Vector3 At; public Quaternion Rot = Quaternion.identity; public Transform T; }
        public readonly List<BoneDef> Bones = new List<BoneDef>();
        public int Bone(string name, int parent, Vector3 at) { Bones.Add(new BoneDef { Name = name, Parent = parent, At = at }); return Bones.Count - 1; }
        public int Bone(string name, int parent, Vector3 at, Quaternion rot) { Bones.Add(new BoneDef { Name = name, Parent = parent, At = at, Rot = rot }); return Bones.Count - 1; }
        public Vector3 At(int bone) => Bones[bone].At;
        public int Find(string name) { for (int i = 0; i < Bones.Count; i++) if (Bones[i].Name == name) return i; return -1; }

        // colour at a point of the skin: its place and normal (creature space) and how far along its shape (0..1)
        public delegate Color Paint(Vector3 p, Vector3 n, float t);

        sealed class Chain
        {
            public Vector3[] p; public Vector2[] r; public int[] bone; public float blend; public Paint paint;
            public Vector3[] up; public Vector3 lo, hi; public float rMax;
        }
        readonly List<Chain> chains = new List<Chain>();
        readonly List<(Mesh mesh, int bone, bool shade)> details = new List<(Mesh, int, bool)>();
        readonly List<(Mesh mesh, List<BoneWeight> weights)> weighted = new List<(Mesh, List<BoneWeight>)>();
        readonly List<(string name, int bone, Vector3 centre, Vector3 size)> hits = new List<(string, int, Vector3, Vector3)>();

        // A shape along the points 'p' (creature space), with an ellipse of half sizes 'r' (x across, y "up") at each, each
        // point bound to a bone; merged into the shapes before it over 'blend' metres. 'upHint' says which way an ellipse's
        // y half size points (default up; a leg standing upright uses forward)
        public void Shape(Vector3[] p, Vector2[] r, int[] bone, float blend, Paint paint, Vector3? upHint = null)
        {
            if (p.Length < 2 || r.Length != p.Length || bone.Length != p.Length) throw new ArgumentException("Creature.Shape: points, sizes and bones must match (2 or more)");
            var c = new Chain { p = p, r = r, bone = bone, blend = Mathf.Max(0.001f, blend), paint = paint, up = new Vector3[p.Length] };
            Vector3 hint = upHint ?? Vector3.up;
            c.lo = Vector3.one * 1e9f; c.hi = -Vector3.one * 1e9f;
            for (int i = 0; i < p.Length; i++)
            {
                Vector3 tan = (p[Mathf.Min(i + 1, p.Length - 1)] - p[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 up = hint - tan * Vector3.Dot(hint, tan);
                if (up.sqrMagnitude < 1e-4f) { Vector3 alt = Mathf.Abs(tan.y) > 0.9f ? Vector3.forward : Vector3.up; up = alt - tan * Vector3.Dot(alt, tan); }
                c.up[i] = up.normalized;
                float rm = Mathf.Max(r[i].x, r[i].y);
                c.rMax = Mathf.Max(c.rMax, rm);
                c.lo = Vector3.Min(c.lo, p[i] - Vector3.one * rm); c.hi = Vector3.Max(c.hi, p[i] + Vector3.one * rm);
            }
            chains.Add(c);
        }

        // a ready-made limb: points from 'a' to 'e' through the joints given, radius tapering
        public static Vector3[] Line(Vector3 a, Vector3 b, int n)
        {
            var p = new Vector3[n];
            for (int i = 0; i < n; i++) p[i] = Vector3.Lerp(a, b, i / (float)(n - 1));
            return p;
        }

        public void Detail(Mesh mesh, int bone, bool shade = true) => details.Add((mesh, bone, shade));
        public void Detail(MeshBuilder mb, int bone, bool shade = true) => details.Add((mb.ToMesh(), bone, shade));
        public void Hit(string name, int bone, Vector3 centre, Vector3 size) => hits.Add((name, bone, centre, size));
        // a detail whose vertices are weighted one by one (a wing's membrane, stretched across its joints): 'weights' runs
        // with the MeshBuilder's vertices, as WQuad adds them
        public void DetailWeighted(MeshBuilder mb, List<BoneWeight> weights) => weighted.Add((mb.ToMesh(), weights));

        // SQuad with a weight at each corner, kept in step with the vertices it adds
        public static void WQuad(MeshBuilder mb, List<BoneWeight> w, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, Color ca, Color cb, Color cc, Color cd, BoneWeight wa, BoneWeight wb, BoneWeight wc, BoneWeight wd)
        {
            Vector3 n = na + nb + nc + nd;
            if (Vector3.Dot(Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a), n) > 0f)
            { mb.QuadUVN(a, d, c, b, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, ca, cd, cc, cb, na, nd, nc, nb); w.Add(wa); w.Add(wd); w.Add(wc); w.Add(wb); }
            else
            { mb.QuadUVN(a, b, c, d, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, ca, cb, cc, cd, na, nb, nc, nd); w.Add(wa); w.Add(wb); w.Add(wc); w.Add(wd); }
        }

        // a weight between two bones (f 0: all 'a', 1: all 'b')
        public static BoneWeight Blend2(int a, int b, float f)
        {
            f = Mathf.Clamp01(f);
            if (a == b || f <= 0f) return new BoneWeight { boneIndex0 = a, weight0 = 1f };
            if (f >= 1f) return new BoneWeight { boneIndex0 = b, weight0 = 1f };
            return new BoneWeight { boneIndex0 = a, weight0 = 1f - f, boneIndex1 = b, weight1 = f };
        }

        // ---- the field ----
        static float SMin(float a, float b, float k)
        {
            float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
            return Mathf.Min(a, b) - h * h * k * 0.25f;
        }

        // distance to one shape (negative inside), and where along it the nearest point is (segment, fraction)
        // (far from a shape's box its distance is only a lower bound, which is enough only where no smooth union can reach: a
        // bound inside a blend's width made the union dip below zero in the air, as specks floating under the monster's coat)
        float farCut = 0.6f;
        // how far (m) a shape's paint fades into its neighbour's (0: as far as their blend, which on a big creature smeared a
        // coat's red a metre into its tail); the bone weights keep the blend's width either way
        public float PaintSoft = 0f;

        float Dist(Chain c, Vector3 q, out int seg, out float frac)
        {
            seg = 0; frac = 0f;
            float bx = Mathf.Max(c.lo.x - q.x, q.x - c.hi.x, 0f), by = Mathf.Max(c.lo.y - q.y, q.y - c.hi.y, 0f), bz = Mathf.Max(c.lo.z - q.z, q.z - c.hi.z, 0f);
            float boxD = Mathf.Sqrt(bx * bx + by * by + bz * bz);
            if (boxD > farCut) return boxD;
            float best = float.MaxValue;
            for (int i = 0; i < c.p.Length - 1; i++)
            {
                Vector3 a = c.p[i], ab = c.p[i + 1] - a;
                float len2 = ab.sqrMagnitude;
                float s = len2 > 1e-10f ? Mathf.Clamp01(Vector3.Dot(q - a, ab) / len2) : 0f;
                Vector3 cp = a + ab * s, v = q - cp;
                float rx = Mathf.Lerp(c.r[i].x, c.r[i + 1].x, s), ry = Mathf.Lerp(c.r[i].y, c.r[i + 1].y, s);
                float rough = v.magnitude - Mathf.Max(rx, ry);
                if (rough > best) continue;
                Vector3 tan = len2 > 1e-10f ? ab / Mathf.Sqrt(len2) : Vector3.forward;
                Vector3 up = Vector3.Lerp(c.up[i], c.up[i + 1], s);
                up = (up - tan * Vector3.Dot(up, tan)).normalized;
                Vector3 side = Vector3.Cross(up, tan);
                float vs = Vector3.Dot(v, side), vu = Vector3.Dot(v, up), vt = Vector3.Dot(v, tan);
                float rmin = Mathf.Min(rx, ry);
                float k = Mathf.Sqrt(vs * vs / (rx * rx) + vu * vu / (ry * ry) + vt * vt / (rmin * rmin));
                float d = (k - 1f) * rmin;
                if (d < best) { best = d; seg = i; frac = s; }
            }
            return best;
        }

        float Field(Vector3 q)
        {
            float d = float.MaxValue;
            for (int i = 0; i < chains.Count; i++)
            {
                float dk = Dist(chains[i], q, out _, out _);
                d = i == 0 ? dk : SMin(d, dk, chains[i].blend);
            }
            return d;
        }

        Vector3 Gradient(Vector3 q, float e)
        {
            float dx = Field(q + new Vector3(e, 0f, 0f)) - Field(q - new Vector3(e, 0f, 0f));
            float dy = Field(q + new Vector3(0f, e, 0f)) - Field(q - new Vector3(0f, e, 0f));
            float dz = Field(q + new Vector3(0f, 0f, e)) - Field(q - new Vector3(0f, 0f, e));
            Vector3 g = new Vector3(dx, dy, dz);
            return g.sqrMagnitude > 1e-12f ? g.normalized : Vector3.up;
        }

        // how shut in a point of the skin is (0 open .. 1 in a deep crease), looking out along its normal
        float Occlusion(Vector3 p, Vector3 n, float reach)
        {
            float occ = 0f, w = 0.5f;
            for (int i = 1; i <= 5; i++)
            {
                float d = reach * i / 5f;
                occ += w * Mathf.Max(0f, d - Field(p + n * d)) / d;
                w *= 0.5f;
            }
            return Mathf.Clamp01(occ * 1.6f);
        }

        // ---- the skin: surface nets over the field, only near the skin ----
        public sealed class Built
        {
            public GameObject body;              // the bone "Body", carrying the SkinnedMeshRenderer
            public Transform[] bones;
            public Mesh mesh;
            public int vertices;
        }

        // 'parent' is the creature's root (its rotation and scale as it stands in the pack); the bone "Body" (index 0) goes
        // at its origin. 'cell' is the grid's size in metres (smaller: finer, more vertices). 'shade' is the crease shading's
        // strength, 'reach' how far it looks
        public Built Build(PuzzleBuilder b, Transform parent, string meshName, Material material, float cell, float shade = 0.55f, float reach = 0.35f)
        {
            if (Bones.Count == 0 || Bones[0].Parent >= 0) throw new InvalidOperationException("Creature: bone 0 must be the root, \"Body\"");
            // the bones
            var bones = new Transform[Bones.Count];
            for (int i = 0; i < Bones.Count; i++)
            {
                BoneDef bd = Bones[i];
                var go = new GameObject(bd.Name);
                Transform up = bd.Parent < 0 ? parent : bones[bd.Parent];
                go.transform.SetParent(up, false);
                Quaternion pr = bd.Parent < 0 ? Quaternion.identity : Bones[bd.Parent].Rot;
                go.transform.localPosition = bd.Parent < 0 ? bd.At : Quaternion.Inverse(pr) * (bd.At - Bones[bd.Parent].At);
                go.transform.localRotation = Quaternion.Inverse(pr) * bd.Rot;
                go.transform.localScale = Vector3.one;
                bones[i] = bd.T = go.transform;
            }
            foreach (var (name, bone, centre, size) in hits)
            {
                var h = new GameObject(name);
                h.transform.SetParent(bones[bone], false);
                h.transform.localPosition = Quaternion.Inverse(Bones[bone].Rot) * (centre - Bones[bone].At);
                h.transform.localRotation = Quaternion.Inverse(Bones[bone].Rot);
                h.transform.localScale = size;
            }

            // the grid
            farCut = 0.6f;
            foreach (Chain c in chains) farCut = Mathf.Max(farCut, c.blend + cell);
            Vector3 lo = Vector3.one * 1e9f, hi = -Vector3.one * 1e9f;
            foreach (Chain c in chains) { lo = Vector3.Min(lo, c.lo); hi = Vector3.Max(hi, c.hi); }
            lo -= Vector3.one * (cell * 3f); hi += Vector3.one * (cell * 3f);
            int nx = Mathf.CeilToInt((hi.x - lo.x) / cell) + 1, ny = Mathf.CeilToInt((hi.y - lo.y) / cell) + 1, nz = Mathf.CeilToInt((hi.z - lo.z) / cell) + 1;
            const int C = 4;      // fine cells to a coarse one
            nx = (nx + C - 1) / C * C + 1; ny = (ny + C - 1) / C * C + 1; nz = (nz + C - 1) / C * C + 1;
            var f = new float[nx * ny * nz];
            for (int i = 0; i < f.Length; i++) f[i] = float.NaN;
            int Idx(int i, int j, int k) => (i * ny + j) * nz + k;
            Vector3 Pos(int i, int j, int k) => lo + new Vector3(i * cell, j * cell, k * cell);
            float F(int i, int j, int k)
            {
                int x = Idx(i, j, k);
                if (float.IsNaN(f[x])) f[x] = Field(Pos(i, j, k));
                return f[x];
            }
            // coarse pass: which coarse cells the skin may pass through
            int cx = (nx - 1) / C, cy = (ny - 1) / C, cz = (nz - 1) / C;
            var near = new bool[cx, cy, cz];
            float reachC = cell * C * 1.8f;
            for (int i = 0; i < cx; i++)
                for (int j = 0; j < cy; j++)
                    for (int k = 0; k < cz; k++)
                    {
                        float v = F(i * C + C / 2, j * C + C / 2, k * C + C / 2);
                        near[i, j, k] = Mathf.Abs(v) < reachC;
                    }
            // fine cells with the skin in them
            var vertexOf = new Dictionary<int, int>();
            var verts = new List<Vector3>();
            int[,] edges = { { 0, 1 }, { 2, 3 }, { 4, 5 }, { 6, 7 }, { 0, 2 }, { 1, 3 }, { 4, 6 }, { 5, 7 }, { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 7 } };
            var val = new float[8]; var cor = new Vector3[8];
            for (int ci = 0; ci < cx; ci++)
                for (int cj = 0; cj < cy; cj++)
                    for (int ck = 0; ck < cz; ck++)
                    {
                        if (!near[ci, cj, ck]) continue;
                        for (int i = ci * C; i < ci * C + C; i++)
                            for (int j = cj * C; j < cj * C + C; j++)
                                for (int k = ck * C; k < ck * C + C; k++)
                                {
                                    int inside = 0;
                                    for (int q = 0; q < 8; q++)
                                    {
                                        int di = q & 1, dj = (q >> 1) & 1, dk = (q >> 2) & 1;
                                        val[q] = F(i + di, j + dj, k + dk); cor[q] = Pos(i + di, j + dj, k + dk);
                                        if (val[q] < 0f) inside++;
                                    }
                                    if (inside == 0 || inside == 8) continue;
                                    Vector3 sum = Vector3.zero; int n = 0;
                                    for (int e = 0; e < 12; e++)
                                    {
                                        float fa = val[edges[e, 0]], fb = val[edges[e, 1]];
                                        if ((fa < 0f) == (fb < 0f)) continue;
                                        sum += Vector3.Lerp(cor[edges[e, 0]], cor[edges[e, 1]], fa / (fa - fb)); n++;
                                    }
                                    Vector3 v = sum / n;
                                    // onto the skin: two steps down the field's slope, kept within the cell
                                    for (int it = 0; it < 2; it++)
                                    {
                                        Vector3 g = Gradient(v, cell * 0.25f);
                                        v -= g * Field(v);
                                    }
                                    Vector3 cmin = Pos(i, j, k), cmax = cmin + Vector3.one * cell;
                                    v = Vector3.Min(Vector3.Max(v, cmin - Vector3.one * (cell * 0.25f)), cmax + Vector3.one * (cell * 0.25f));
                                    vertexOf[Idx(i, j, k)] = verts.Count;
                                    verts.Add(v);
                                }
                    }
            // faces: every grid edge the skin crosses, between the four cells round it
            var tris = new List<int>();
            bool Cell(int i, int j, int k, out int v) { v = -1; if (i < 0 || j < 0 || k < 0 || i >= nx - 1 || j >= ny - 1 || k >= nz - 1) return false; return vertexOf.TryGetValue(Idx(i, j, k), out v); }
            void Quad(int a, int b2, int c2, int d, bool flip)
            {
                if (flip) { tris.Add(a); tris.Add(c2); tris.Add(b2); tris.Add(a); tris.Add(d); tris.Add(c2); }
                else { tris.Add(a); tris.Add(b2); tris.Add(c2); tris.Add(a); tris.Add(c2); tris.Add(d); }
            }
            foreach (var kv in vertexOf)
            {
                int x = kv.Key;
                int k = x % nz, j = (x / nz) % ny, i = x / (nz * ny);
                // the three edges leaving this cell's lowest corner (i, j, k) along +x, +y and +z: each is shared by four cells,
                // of which this one has the highest indices, so every edge the skin crosses is visited exactly once
                int I = i, J = j, K = k;
                float f0 = F(I, J, K);
                if (I + 1 < nx)
                {
                    float f1 = F(I + 1, J, K);
                    if ((f0 < 0f) != (f1 < 0f) && Cell(I, J - 1, K - 1, out int a) && Cell(I, J, K - 1, out int b2) && Cell(I, J, K, out int c2) && Cell(I, J - 1, K, out int d))
                        Quad(a, b2, c2, d, f1 < 0f);
                }
                if (J + 1 < ny)
                {
                    float f1 = F(I, J + 1, K);
                    if ((f0 < 0f) != (f1 < 0f) && Cell(I - 1, J, K - 1, out int a) && Cell(I - 1, J, K, out int b2) && Cell(I, J, K, out int c2) && Cell(I, J, K - 1, out int d))
                        Quad(a, b2, c2, d, f1 < 0f);
                }
                if (K + 1 < nz)
                {
                    float f1 = F(I, J, K + 1);
                    if ((f0 < 0f) != (f1 < 0f) && Cell(I - 1, J - 1, K, out int a) && Cell(I, J - 1, K, out int b2) && Cell(I, J, K, out int c2) && Cell(I - 1, J, K, out int d))
                        Quad(a, b2, c2, d, f1 < 0f);
                }
            }
            // (no holes at the coarse pass's edges: a cell the skin passes through always lies in a coarse cell marked near,
            // since the field never overstates a distance)

            // normals, weights and colours
            int nv = verts.Count;
            var normals = new Vector3[nv]; var colors = new Color[nv]; var weights = new BoneWeight[nv];
            var acc = new Dictionary<int, float>();
            for (int vi = 0; vi < nv; vi++)
            {
                Vector3 p = verts[vi];
                Vector3 n = Gradient(p, cell * 0.5f);
                normals[vi] = n;
                float dmin = float.MaxValue;
                var ds = new float[chains.Count]; var segs = new int[chains.Count]; var fracs = new float[chains.Count];
                for (int c = 0; c < chains.Count; c++) { ds[c] = Dist(chains[c], p, out segs[c], out fracs[c]); dmin = Mathf.Min(dmin, ds[c]); }
                acc.Clear();
                Color col = Color.clear; float wsum = 0f, csum = 0f;
                for (int c = 0; c < chains.Count; c++)
                {
                    Chain ch = chains[c];
                    float sigma = Mathf.Max(ch.blend * 0.35f, 0.015f);
                    float w = Mathf.Exp(-(ds[c] - dmin) / sigma);
                    if (w < 0.01f) continue;
                    wsum += w;
                    int s0 = segs[c]; float fr = fracs[c];
                    float t = (s0 + fr) / (ch.p.Length - 1);
                    float wc = PaintSoft > 0f && sigma > PaintSoft ? Mathf.Exp(-(ds[c] - dmin) / PaintSoft) : w;
                    if (wc > 0.002f) { col += ch.paint(p, n, t) * wc; csum += wc; }
                    void Add(int bone, float bw) { if (bw <= 0f) return; acc.TryGetValue(bone, out float o); acc[bone] = o + bw; }
                    Add(ch.bone[s0], w * (1f - fr)); Add(ch.bone[s0 + 1], w * fr);
                }
                col = csum > 0f ? col / csum : Color.magenta;
                float ao = Occlusion(p, n, reach);
                float lit = 1f - shade * ao;
                colors[vi] = new Color(col.r * lit, col.g * lit, col.b * lit, 1f);
                weights[vi] = Top4(acc);
            }

            // the details, each wholly on its bone
            var allV = new List<Vector3>(verts); var allN = new List<Vector3>(normals); var allC = new List<Color>(colors); var allW = new List<BoneWeight>(weights);
            foreach (var (mesh, bone, shadeIt) in details)
            {
                Vector3[] dv = mesh.vertices, dn = mesh.normals; Color[] dc = mesh.colors; int[] dt = mesh.triangles;
                int start = allV.Count;
                for (int i = 0; i < dv.Length; i++)
                {
                    allV.Add(dv[i]); allN.Add(dn.Length == dv.Length ? dn[i] : Vector3.up);
                    Color c = dc.Length == dv.Length ? dc[i] : Color.white;
                    if (shadeIt) { float lit = 1f - shade * 0.7f * Occlusion(dv[i], allN[allN.Count - 1], reach * 0.6f); c = new Color(c.r * lit, c.g * lit, c.b * lit, 1f); }
                    else c.a = 1f;
                    allC.Add(c);
                    allW.Add(new BoneWeight { boneIndex0 = bone, weight0 = 1f });
                }
                for (int i = 0; i < dt.Length; i++) tris.Add(start + dt[i]);
            }

            foreach (var (mesh, ws) in weighted)
            {
                Vector3[] dv = mesh.vertices, dn = mesh.normals; Color[] dc = mesh.colors; int[] dt = mesh.triangles;
                if (ws.Count != dv.Length) throw new InvalidOperationException("Creature: a weighted detail has " + dv.Length + " vertices and " + ws.Count + " weights");
                int start = allV.Count;
                for (int i = 0; i < dv.Length; i++)
                {
                    allV.Add(dv[i]); allN.Add(dn.Length == dv.Length ? dn[i] : Vector3.up);
                    Color c = dc.Length == dv.Length ? dc[i] : Color.white; c.a = 1f;
                    allC.Add(c); allW.Add(ws[i]);
                }
                for (int i = 0; i < dt.Length; i++) tris.Add(start + dt[i]);
            }

            var skin = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            skin.SetVertices(allV); skin.SetNormals(allN); skin.SetColors(allC); skin.SetTriangles(tris, 0);
            skin.boneWeights = allW.ToArray();
            var binds = new Matrix4x4[bones.Length];
            Transform owner = bones[0];
            for (int i = 0; i < bones.Length; i++) binds[i] = bones[i].worldToLocalMatrix * owner.localToWorldMatrix;
            skin.bindposes = binds;
            skin.RecalculateBounds();
            skin = b.SaveMesh(meshName, skin);
            var smr = owner.gameObject.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = skin; smr.bones = bones; smr.rootBone = owner; smr.sharedMaterial = material;
            smr.quality = SkinQuality.Auto;
            // bounds wide enough for any pose (a neck raised, a tail swung, a creature on its side): culled only when wholly away
            Bounds rb = skin.bounds;
            float span = Mathf.Max(rb.size.x, rb.size.y, rb.size.z);
            smr.localBounds = new Bounds(rb.center, Vector3.one * (span * 1.6f));
            return new Built { body = owner.gameObject, bones = bones, mesh = skin, vertices = allV.Count };
        }

        // ---- smooth details: quads with a normal at each corner, turned to face where the normals point ----
        public static void SQuad(MeshBuilder mb, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, Color ca, Color cb, Color cc, Color cd)
        {
            Vector3 n = na + nb + nc + nd;
            // (MeshBuilder.QuadUV faces the side from which a, b, c, d run counter-clockwise)
            if (Vector3.Dot(Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a), n) > 0f)
                mb.QuadUVN(a, d, c, b, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, ca, cd, cc, cb, na, nd, nc, nb);
            else
                mb.QuadUVN(a, b, c, d, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, ca, cb, cc, cd, na, nb, nc, nd);
        }

        // An ellipsoid (or a band of one: polar angles th0..th1 from its local +y), smooth, coloured by the local direction
        public static void Ellipsoid(MeshBuilder mb, Vector3 c, Vector3 r, Quaternion rot, Func<Vector3, Color> col, int seg = 16, int rings = 10, float th0 = 0f, float th1 = Mathf.PI)
        {
            Vector3 Dir(float th, float ph) => new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
            Vector3 P(Vector3 u) => c + rot * Vector3.Scale(u, r);
            Vector3 N(Vector3 u) => (rot * new Vector3(u.x / r.x, u.y / r.y, u.z / r.z)).normalized;
            for (int j = 0; j < rings; j++)
                for (int k = 0; k < seg; k++)
                {
                    float t0 = Mathf.Lerp(th0, th1, j / (float)rings), t1 = Mathf.Lerp(th0, th1, (j + 1) / (float)rings);
                    float p0 = 2f * Mathf.PI * k / seg, p1 = 2f * Mathf.PI * (k + 1) / seg;
                    Vector3 u0 = Dir(t0, p0), u1 = Dir(t0, p1), u2 = Dir(t1, p1), u3 = Dir(t1, p0);
                    SQuad(mb, P(u0), P(u1), P(u2), P(u3), N(u0), N(u1), N(u2), N(u3), col(u0), col(u1), col(u2), col(u3));
                }
        }

        // A tube through 'p' with radius 'r' at each point (0 makes a point), smooth, coloured along its length (0..1)
        public static void Tube(MeshBuilder mb, Vector3[] p, float[] r, Func<float, Color> col, int seg = 10, bool capStart = false)
        {
            int n = p.Length;
            var tan = new Vector3[n]; var side = new Vector3[n]; var up = new Vector3[n];
            for (int i = 0; i < n; i++) tan[i] = (p[Mathf.Min(i + 1, n - 1)] - p[Mathf.Max(i - 1, 0)]).normalized;
            Vector3 seed = Mathf.Abs(tan[0].y) < 0.9f ? Vector3.up : Vector3.right;
            up[0] = (seed - tan[0] * Vector3.Dot(seed, tan[0])).normalized;
            for (int i = 1; i < n; i++) { Vector3 u = up[i - 1] - tan[i] * Vector3.Dot(up[i - 1], tan[i]); up[i] = u.sqrMagnitude > 1e-8f ? u.normalized : up[i - 1]; }
            for (int i = 0; i < n; i++) side[i] = Vector3.Cross(up[i], tan[i]);
            Vector3 Ring(int i, int k, out Vector3 nrm)
            {
                float a = 2f * Mathf.PI * k / seg;
                Vector3 radial = side[i] * Mathf.Cos(a) + up[i] * Mathf.Sin(a);
                // (a tapering tube's normal leans back along it)
                float dr = (r[Mathf.Min(i + 1, n - 1)] - r[Mathf.Max(i - 1, 0)]) / Mathf.Max(1e-4f, (p[Mathf.Min(i + 1, n - 1)] - p[Mathf.Max(i - 1, 0)]).magnitude);
                nrm = (radial - tan[i] * dr).normalized;
                return p[i] + radial * r[i];
            }
            for (int i = 0; i < n - 1; i++)
            {
                Color c0 = col(i / (float)(n - 1)), c1 = col((i + 1) / (float)(n - 1));
                for (int k = 0; k < seg; k++)
                {
                    Vector3 a = Ring(i, k, out Vector3 na), b = Ring(i, k + 1, out Vector3 nb), c = Ring(i + 1, k + 1, out Vector3 nc), d = Ring(i + 1, k, out Vector3 nd);
                    SQuad(mb, a, b, c, d, na, nb, nc, nd, c0, c0, c1, c1);
                }
            }
            if (capStart && r[0] > 0f)
                for (int k = 0; k < seg; k++)
                {
                    Vector3 a = Ring(0, k, out _), b = Ring(0, k + 1, out _);
                    SQuad(mb, p[0], a, b, p[0], -tan[0], -tan[0], -tan[0], -tan[0], col(0f), col(0f), col(0f), col(0f));
                }
        }

        // A flat plate: the outline (in its own plane, x along 'ax', y along 'ay') extruded 'thick' through its middle, its rim
        // rounded (normals leaning out), coloured by the outline point's place (x, y)
        // ('cup' bends it: each point moves along the plate's normal by cup times x squared, a frill curving round a neck)
        public static void Slab(MeshBuilder mb, Vector2[] outline, Vector3 origin, Vector3 ax, Vector3 ay, float thick, Func<Vector2, Color> col, float cup = 0f)
        {
            Vector3 nrm = Vector3.Cross(ax, ay).normalized;
            Vector2 mid = Vector2.zero; foreach (Vector2 o in outline) mid += o; mid /= outline.Length;
            Vector3 W(Vector2 q, float z) => origin + ax * q.x + ay * q.y + nrm * (z + cup * q.x * q.x);
            int n = outline.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 q0 = outline[i], q1 = outline[(i + 1) % n];
                Vector2 e = (q1 - q0).normalized; Vector3 outw = (ax * e.y - ay * e.x).normalized;
                // (the outward side of the edge: away from the middle)
                Vector2 m2 = (q0 + q1) * 0.5f - mid; if (Vector3.Dot(outw, ax * m2.x + ay * m2.y) < 0f) outw = -outw;
                float h = thick * 0.5f;
                Color c0 = col(q0), c1 = col(q1), cm = col(mid);
                // both faces: a fan from the middle, domed a little
                foreach (float s in new[] { 1f, -1f })
                {
                    Vector3 fn = nrm * s;
                    SQuad(mb, W(mid, h * 1.6f * s), W(q0, h * s), W(q1, h * s), W(mid, h * 1.6f * s), fn, (fn + outw * 0.35f).normalized, (fn + outw * 0.35f).normalized, fn, cm, c0, c1, cm);
                }
                SQuad(mb, W(q0, h), W(q1, h), W(q1, -h), W(q0, -h), outw, outw, outw, outw, c0, c1, c1, c0);
            }
        }

        // smooth value noise in space (0..1): patterns on a hide
        public static float Noise(Vector3 p, int seed)
        {
            int xi = Mathf.FloorToInt(p.x), yi = Mathf.FloorToInt(p.y), zi = Mathf.FloorToInt(p.z);
            float fx = p.x - xi, fy = p.y - yi, fz = p.z - zi;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy); fz = fz * fz * (3f - 2f * fz);
            float H(int x, int y, int z) { uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(z * 83492791) ^ (uint)(seed * 2654435761u); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return (h & 0xFFFF) / 65535f; }
            float a = Mathf.Lerp(H(xi, yi, zi), H(xi + 1, yi, zi), fx), b2 = Mathf.Lerp(H(xi, yi + 1, zi), H(xi + 1, yi + 1, zi), fx);
            float c2 = Mathf.Lerp(H(xi, yi, zi + 1), H(xi + 1, yi, zi + 1), fx), d2 = Mathf.Lerp(H(xi, yi + 1, zi + 1), H(xi + 1, yi + 1, zi + 1), fx);
            return Mathf.Lerp(Mathf.Lerp(a, b2, fy), Mathf.Lerp(c2, d2, fy), fz);
        }

        static BoneWeight Top4(Dictionary<int, float> acc)
        {
            var list = new List<KeyValuePair<int, float>>(acc);
            list.Sort((a, b) => b.Value.CompareTo(a.Value));
            float total = 0f;
            for (int i = 0; i < list.Count && i < 4; i++) total += list[i].Value;
            var w = new BoneWeight();
            if (list.Count == 0 || total <= 0f) { w.boneIndex0 = 0; w.weight0 = 1f; return w; }
            float W(int i) => i < list.Count ? list[i].Value / total : 0f;
            int B(int i) => i < list.Count ? list[i].Key : 0;
            w.boneIndex0 = B(0); w.weight0 = W(0);
            w.boneIndex1 = B(1); w.weight1 = W(1);
            w.boneIndex2 = B(2); w.weight2 = W(2);
            w.boneIndex3 = B(3); w.weight3 = W(3);
            return w;
        }
    }
}
