// Checks the Winter Isle's build for the edges players mark with F8 (docs/visual-bugs/ledger.json): where the island's
// ground meets what is built into it. Each check counts what it finds, lists the worst places, and writes every find to
// logs/seams.tsv (x y z check detail), which tools/bugs/seams.py compares with the ledger's marks.
//
//  L1  uncovered cut edges: the ground is left out where a tunnel, a shed or a portal goes into it (the mine's and the
//      railway's InCut); every edge of the ground left at such a hole must have a wall, a hood, a shed or a portal
//      beside it, reaching its height. Otherwise the hole shows the void under the island (mark 7, a mine mouth).
//  L2  ground meeting a top: inside the footprint of a shed's roof, a platform, the hoods or the ice, the ground must be
//      clearly over it (0.3 m) or clearly under it (0.1 m); in between, the two surfaces cut through each other in
//      facets (mark 9, the ground through a shed's roof).
//  L3  gaps between boxes laid one per segment of a curved line (sheds, hoods, galleries): the generators report each
//      joint's outer gap through Gap/BoxJoint (mark 5's wedges).
//  L4  slivers and spikes: a triangle of ground with two edges on a cut that stands over a metre tall, or a vertex
//      more than 1.5 m off its neighbours near a cut, or any height that is not a number (mark 5's spikes).
//  L5  flat walls: big upright faces on our untextured snowy material, by piece (mark 4): listed, not failed.
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public static class WinterIsleSeams
{
    // ---- the ground as the island's build laid it (WinterIslePuzzle sets it right after building the ground) ----
    static float gx0, gz0, gstep;
    static int gcols, grows;          // fine cells
    static bool[] gkept, gcut;        // per fine cell: drawn; left out for a cut (not the coast)
    static float[] gh;                // per fine vertex ((gcols + 1) x (grows + 1)), world height, NaN where none

    public static void SetGround(float x0, float z0, float step, int cols, int rows, bool[] kept, bool[] cut, float[] heights)
    {
        gx0 = x0; gz0 = z0; gstep = step; gcols = cols; grows = rows; gkept = kept; gcut = cut; gh = heights;
        found.Clear(); openings.Clear();
        // the drawn ground for the clipping check (Bwm.ClipCheck, bwm.ps1 clipcheck): logs\WinterIsle.drawn
        try
        {
            string file = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "logs", "WinterIsle.drawn"));
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file));
            using (var w = new System.IO.BinaryWriter(System.IO.File.Create(file)))
            {
                w.Write(x0); w.Write(z0); w.Write(step); w.Write(cols); w.Write(rows);
                foreach (float h in heights) w.Write(h);
                for (int k = 0; k < cols * rows; k++) w.Write((byte)((kept[k] ? 1 : 0) | (cut[k] ? 2 : 0)));
            }
        }
        catch (System.Exception e) { Debug.LogWarning("[BWM] could not write the drawn ground: " + e.Message); }
    }

    struct Find { public string check; public Vector3 at; public string detail; }
    static readonly List<Find> found = new List<Find>();
    static void Add(string check, Vector3 at, string detail) => found.Add(new Find { check = check, at = at, detail = detail });

    // L3: a gap a generator found between two boxes laid one after the other
    public static void Gap(string what, Vector3 at, float size) { if (size > 0.02f) Add("L3", at, what + " gap " + size.ToString("0.00", CultureInfo.InvariantCulture) + " m"); }

    // The outer corners of two boxes laid along a line, A then B (world middles, directions along the line, half
    // lengths, and how far each side's outer face stands from the line): on a bend each side's corners either overlap
    // (one lies within the other box's length) or leave a wedge open between them
    public static void BoxJoint(string what, Vector3 midA, Vector3 fA, float halfA, Vector3 midB, Vector3 fB, float halfB, float outer)
    {
        fA.y = 0f; fB.y = 0f; fA.Normalize(); fB.Normalize();
        Vector3 rA = new Vector3(fA.z, 0f, -fA.x), rB = new Vector3(fB.z, 0f, -fB.x);
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 cA = midA + fA * halfA + rA * (s * outer), cB = midB - fB * halfB + rB * (s * outer);
            float beyondA = Vector3.Dot(cB - midA, fA) - halfA, beyondB = Vector3.Dot(cA - midB, -fB) - halfB;
            if (beyondA > 0f && beyondB > 0f)
            {
                Vector3 d = cA - cB; d.y = 0f;
                Gap(what, (cA + cB) * 0.5f, d.magnitude);
            }
        }
    }

    // L6: an opening (a tunnel's mouth) the ground must not stand in: from 'front' (the opening's front, at its floor's
    // middle) 'inward' along, out to 'outLen' in front and 'inLen' behind, 'half' each side, no drawn ground between the
    // heights 'low' and 'high' (a player's F8 mark at a rail portal: facets of the bank stood in the opening as spikes)
    struct Gate { public string what; public Vector3 front, inward; public float half, low, high, outLen, inLen; }
    static readonly List<Gate> openings = new List<Gate>();
    public static void Opening(string what, Vector3 front, Vector3 inward, float half, float low, float high, float outLen, float inLen)
    {
        inward.y = 0f;
        openings.Add(new Gate { what = what, front = front, inward = inward.normalized, half = half, low = low, high = high, outLen = outLen, inLen = inLen });
    }

    // ---- the checks, over the built pieces ----
    static readonly string[] NotCover = { "Island ", "Drifts", "Tiny Light", "Fog ", "Fog Glow", "Scatter", "Lamps", "Lights", "Glow", "Garlands",
        "Windows", "Mine Track", "Mine Props", "Rail Steel", "Material Store", "Ice", "Lake Ice", "Piste Sheet", "Snowfall", "Blizzard" };
    // (not the lake's ice: the shore is meant to meet it)
    static readonly string[] Tops = { "Mine Sheds", "Rail Portals", "Rail Platforms" };
    static bool Starts(string name, string[] list) { foreach (string p in list) if (name.StartsWith(p)) return true; return false; }

    const float CoverCell = 0.25f, TopCell = 0.5f;
    static long Key(float x, float z, float cell) => ((long)Mathf.FloorToInt(x / cell) << 32) ^ (uint)Mathf.FloorToInt(z / cell);

    public static void Run(Transform root)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        if (gkept == null) { Debug.LogWarning("[BWM] seams: no ground was recorded; nothing checked"); return; }
        int vcols = gcols + 1;
        Vector3 V(int fi, int fj) => new Vector3(gx0 + fi * gstep, gh[fj * vcols + fi], gz0 + fj * gstep);
        bool Kept(int fi, int fj) => fi >= 0 && fj >= 0 && fi < gcols && fj < grows && gkept[fj * gcols + fi];
        bool Cut(int fi, int fj) => fi >= 0 && fj >= 0 && fi < gcols && fj < grows && gcut[fj * gcols + fi];
        Vector2 cave = CrystalCavernPuzzle.MouthWorld;

        // the ground's edges at cuts (a side of a drawn cell whose neighbour across it was left out for a cut)
        var edges = new List<(Vector3 a, Vector3 b)>();
        var near = new HashSet<long>();      // 2 m buckets round them, so only the pieces near a cut are sampled
        for (int fj = 0; fj < grows; fj++)
            for (int fi = 0; fi < gcols; fi++)
            {
                if (!gkept[fj * gcols + fi]) continue;
                if (Cut(fi - 1, fj)) edges.Add((V(fi, fj), V(fi, fj + 1)));
                if (Cut(fi + 1, fj)) edges.Add((V(fi + 1, fj), V(fi + 1, fj + 1)));
                if (Cut(fi, fj - 1)) edges.Add((V(fi, fj), V(fi + 1, fj)));
                if (Cut(fi, fj + 1)) edges.Add((V(fi, fj + 1), V(fi + 1, fj + 1)));
            }
        edges.RemoveAll(e => (new Vector2(e.a.x, e.a.z) - cave).magnitude < 30f);      // the cavern's mouth: its hood is in the cavern's own pack
        foreach (var e in edges)
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                    near.Add(Key(e.a.x + dx * 2f, e.a.z + dz * 2f, 2f));

        // what stands near them: each cell of 0.25 m, the lowest and highest point of anything built through it
        var cover = new Dictionary<long, Vector2>();
        var tops = new Dictionary<long, float>();
        var flatWalls = new Dictionary<string, float>();
        int pieces = 0;
        foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh mesh = mf.sharedMesh;
            var mr = mf.GetComponent<MeshRenderer>();
            if (mesh == null || mr == null || !mr.enabled) continue;
            string name = mf.gameObject.name;
            if (Starts(name, NotCover) && !Starts(name, Tops)) continue;
            bool isTop = Starts(name, Tops), isCover = !Starts(name, NotCover);
            pieces++;
            Matrix4x4 m = mf.transform.localToWorldMatrix;
            Vector3[] vs = mesh.vertices;
            int[] ts = mesh.triangles;
            var w = new Vector3[vs.Length];
            for (int i = 0; i < vs.Length; i++) w[i] = m.MultiplyPoint3x4(vs[i]);
            Material mat = mr.sharedMaterial;
            bool snowy = mat != null && mat.shader != null && mat.shader.name == "BWM/Snowy" && !(mat.HasProperty("_MainTex") && mat.GetTexture("_MainTex") != null)
                && !(mat.HasProperty("_StoneAmount") && mat.GetFloat("_StoneAmount") > 0.01f);
            for (int t = 0; t + 2 < ts.Length; t += 3)
            {
                Vector3 a = w[ts[t]], b = w[ts[t + 1]], c = w[ts[t + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a);
                float area2 = n.magnitude;
                if (area2 < 1e-6f) continue;
                n /= area2;
                if (snowy && Mathf.Abs(n.y) < 0.3f) { flatWalls.TryGetValue(name, out float fa); flatWalls[name] = fa + area2 * 0.5f; }
                float minX = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), maxX = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
                float minZ = Mathf.Min(a.z, Mathf.Min(b.z, c.z)), maxZ = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
                bool sampleCover = false;
                if (isCover)
                    for (float bz = Mathf.Floor(minZ / 2f) * 2f; bz <= maxZ + 0.01f && !sampleCover; bz += 2f)
                        for (float bx = Mathf.Floor(minX / 2f) * 2f; bx <= maxX + 0.01f; bx += 2f)
                            if (near.Contains(Key(bx + 0.5f, bz + 0.5f, 2f))) { sampleCover = true; break; }
                bool sampleTop = isTop && n.y > 0.5f;
                if (!sampleCover && !sampleTop) continue;
                float longest = Mathf.Max((b - a).magnitude, Mathf.Max((c - b).magnitude, (a - c).magnitude));
                int steps = Mathf.Clamp(Mathf.CeilToInt(longest / 0.12f), 1, 400);
                for (int u = 0; u <= steps; u++)
                    for (int v = 0; v <= steps - u; v++)
                    {
                        Vector3 p = a + (b - a) * ((float)u / steps) + (c - a) * ((float)v / steps);
                        if (sampleCover)
                        {
                            long k = Key(p.x, p.z, CoverCell);
                            cover[k] = cover.TryGetValue(k, out Vector2 r) ? new Vector2(Mathf.Min(r.x, p.y), Mathf.Max(r.y, p.y)) : new Vector2(p.y, p.y);
                        }
                        if (sampleTop)
                        {
                            long k = Key(p.x, p.z, TopCell);
                            tops[k] = tops.TryGetValue(k, out float h) ? Mathf.Max(h, p.y) : p.y;
                        }
                    }
            }
        }

        // L1: each edge, at a fifth, the middle and four fifths along: something built within 0.3 m of it, reaching its height
        bool Covered(Vector3 p)
        {
            for (int dz = -2; dz <= 2; dz++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    float cx = p.x + dx * CoverCell, cz = p.z + dz * CoverCell;
                    if (cover.TryGetValue(Key(cx, cz, CoverCell), out Vector2 r) && r.x <= p.y + 0.25f && r.y >= p.y - 0.25f
                        && new Vector2(Mathf.Floor(cx / CoverCell) * CoverCell + CoverCell * 0.5f - p.x, Mathf.Floor(cz / CoverCell) * CoverCell + CoverCell * 0.5f - p.z).magnitude <= 0.3f + CoverCell * 0.71f)
                        return true;
                }
            return false;
        }
        int bare = 0;
        foreach (var e in edges)
        {
            bool ok = true;
            foreach (float t in new[] { 0.2f, 0.5f, 0.8f }) if (!Covered(Vector3.Lerp(e.a, e.b, t))) { ok = false; break; }
            if (ok) continue;
            bare++;
            Add("L1", (e.a + e.b) * 0.5f, "uncovered cut edge");
        }

        // L2: the ground's cells under a top: their corners all clearly over it or clearly under it
        int meets = 0;
        var seenCells = new HashSet<int>();
        foreach (var kv in tops)
        {
            float cx = ((int)(kv.Key >> 32) + 0.5f) * TopCell, cz = ((int)(uint)kv.Key + 0.5f) * TopCell;
            int fi = Mathf.FloorToInt((cx - gx0) / gstep), fj = Mathf.FloorToInt((cz - gz0) / gstep);
            if (!Kept(fi, fj) || !seenCells.Add(fj * gcols + fi)) continue;
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var (di, dj) in new[] { (0, 0), (1, 0), (0, 1), (1, 1) }) { float h = gh[(fj + dj) * vcols + fi + di]; lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); }
            if (lo - kv.Value < 0.3f && hi - kv.Value > -0.1f && hi - kv.Value < 4f)
            {
                meets++;
                Add("L2", new Vector3(cx, kv.Value, cz), "ground " + (lo - kv.Value).ToString("0.00", CultureInfo.InvariantCulture) + ".." + (hi - kv.Value).ToString("0.00", CultureInfo.InvariantCulture) + " m about a top");
            }
        }

        // The tops for the next build of the island (2026-12-11; the user: "review the geometry such that there aren't any
        // instances where the mountain clips through any buildings or other objects"): each top cell with ground within
        // 4 m of it, and which side of it the ground lies on mostly (the mean of its fine cell's corners). The ground's
        // vertices near a top are then drawn clear of the band in which the two cut through each other
        // (WinterIslePuzzle.KeepOffTops): over a top the ground goes on mostly over (a shed's heaped bank, a hood), and
        // under it where it is mostly under (a platform, a shed in the open). The structures come out the same each
        // build, so a second build of the island settles it; Land/WinterIsle.tops is kept in the repo.
        {
            var sbTops = new StringBuilder();
            int written = 0;
            // a cell already in the file keeps the side it was given (decided again from ground already moved, the
            // decisions drifted from build to build)
            var before = new Dictionary<long, bool>();
            string topsFile = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Land", "WinterIsle.tops"));
            if (File.Exists(topsFile))
                foreach (string line in File.ReadAllLines(topsFile))
                {
                    string[] w = line.Split(' ');
                    if (w.Length >= 4) before[((long)int.Parse(w[0]) << 32) ^ (uint)int.Parse(w[1])] = w[3] == "over";
                }
            foreach (var kv in tops)
            {
                float cx = ((int)(kv.Key >> 32) + 0.5f) * TopCell, cz = ((int)(uint)kv.Key + 0.5f) * TopCell;
                int fi = Mathf.FloorToInt((cx - gx0) / gstep), fj = Mathf.FloorToInt((cz - gz0) / gstep);
                if (!Kept(fi, fj)) continue;
                float sum = 0f;
                foreach (var (di, dj) in new[] { (0, 0), (1, 0), (0, 1), (1, 1) }) sum += gh[(fj + dj) * vcols + fi + di];
                float mean = sum / 4f;
                if (Mathf.Abs(mean - kv.Value) > 4f) continue;
                sbTops.Append((int)(kv.Key >> 32)).Append(' ').Append((int)(uint)kv.Key).Append(' ').Append(kv.Value.ToString("0.000", CultureInfo.InvariantCulture))
                    .Append((before.TryGetValue(kv.Key, out bool wasOver) ? wasOver : mean > kv.Value + 0.05f) ? " over" : " under").Append('\n');
                written++;
            }
            File.WriteAllText(topsFile, sbTops.ToString());
            Debug.Log("[BWM] seams: " + written + " top cells written to Land/WinterIsle.tops for the next build");
        }

        // L4: slivers on cuts, spikes near them, heights that are not numbers
        int slivers = 0, spikes = 0, bad = 0;
        for (int fj = 0; fj < grows; fj++)
            for (int fi = 0; fi < gcols; fi++)
            {
                if (!gkept[fj * gcols + fi]) continue;
                Vector3 a = V(fi, fj), bb = V(fi + 1, fj), c = V(fi, fj + 1), d = V(fi + 1, fj + 1);
                if (float.IsNaN(a.y + bb.y + c.y + d.y) || float.IsInfinity(a.y + bb.y + c.y + d.y)) { bad++; Add("L4", new Vector3(a.x, 0f, a.z), "height not a number"); continue; }
                // the cell's two triangles: (a, c, bb) has its outer edges on the left and front; (bb, c, d) on the back and
                // right. One with an edge on a cut that stands over 1.5 m tall, with nothing built beside it to hide it, is a
                // facet seen edge-on from the cut: a spike
                if ((Cut(fi - 1, fj) || Cut(fi, fj - 1)) && Mathf.Max(a.y, Mathf.Max(bb.y, c.y)) - Mathf.Min(a.y, Mathf.Min(bb.y, c.y)) > 1.5f && !Covered((a + bb + c) / 3f)) { slivers++; Add("L4", (a + bb + c) / 3f, "steep facet on a cut's edge"); }
                if ((Cut(fi + 1, fj) || Cut(fi, fj + 1)) && Mathf.Max(d.y, Mathf.Max(bb.y, c.y)) - Mathf.Min(d.y, Mathf.Min(bb.y, c.y)) > 1.5f && !Covered((d + bb + c) / 3f)) { slivers++; Add("L4", (d + bb + c) / 3f, "steep facet on a cut's edge"); }
            }
        // spikes: vertices of drawn cells within 6 m of a cut, against the mean of their drawn neighbours
        var spikeSeen = new HashSet<int>();
        foreach (var e in edges)
        {
            int ci = Mathf.RoundToInt((e.a.x - gx0) / gstep), cj = Mathf.RoundToInt((e.a.z - gz0) / gstep);
            for (int dj = -4; dj <= 4; dj++)
                for (int di = -4; di <= 4; di++)
                {
                    int vi = ci + di, vj = cj + dj;
                    if (vi < 1 || vj < 1 || vi >= gcols || vj >= grows || !spikeSeen.Add(vj * vcols + vi)) continue;
                    if (!(Kept(vi, vj) || Kept(vi - 1, vj) || Kept(vi, vj - 1) || Kept(vi - 1, vj - 1))) continue;
                    float h = gh[vj * vcols + vi], sum = 0f; int nn = 0;
                    foreach (var (ni, nj) in new[] { (vi - 1, vj), (vi + 1, vj), (vi, vj - 1), (vi, vj + 1) })
                    {
                        float hn = gh[nj * vcols + ni];
                        bool drawnEdge = ni == vi ? (Kept(vi, Mathf.Min(vj, nj)) || Kept(vi - 1, Mathf.Min(vj, nj))) : (Kept(Mathf.Min(vi, ni), vj) || Kept(Mathf.Min(vi, ni), vj - 1));
                        if (drawnEdge && !float.IsNaN(hn)) { sum += hn; nn++; }
                    }
                    if (nn >= 2 && Mathf.Abs(h - sum / nn) > 1.5f) { spikes++; Add("L4", new Vector3(gx0 + vi * gstep, h, gz0 + vj * gstep), "spike " + (h - sum / nn).ToString("0.0", CultureInfo.InvariantCulture) + " m off its neighbours"); }
                }
        }

        int gaps = 0; foreach (Find f in found) if (f.check == "L3") gaps++;

        // L6: drawn ground standing in an opening (sampled every half metre; the ground's height bilinear in its cell)
        int inOpenings = 0;
        // the openings for the next build of the island: the ground there is drawn under their floors
        // (WinterIslePuzzle.KeepOffTops), so no snow stands in a mouth ("Snow in two station mouths", open since 2026-11-29)
        {
            var sbo = new StringBuilder();
            foreach (Gate o in openings)
                sbo.Append(string.Join(" ", new[] { o.front.x, o.front.y, o.front.z, o.inward.x, o.inward.z, o.half, o.low, o.high, o.outLen, o.inLen }.Select(v => v.ToString("0.###", CultureInfo.InvariantCulture)))).Append('\n');
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Land", "WinterIsle.openings")), sbo.ToString());
        }
        foreach (Gate o in openings)
        {
            Vector3 r = new Vector3(o.inward.z, 0f, -o.inward.x);
            bool any = false;
            for (float al = -o.outLen; al <= o.inLen + 0.01f && !any; al += 0.5f)
                for (float ac = -o.half; ac <= o.half + 0.01f; ac += 0.5f)
                {
                    Vector3 p = o.front + o.inward * al + r * ac;
                    float fx = (p.x - gx0) / gstep, fz = (p.z - gz0) / gstep;
                    int fi = Mathf.FloorToInt(fx), fj = Mathf.FloorToInt(fz);
                    if (!Kept(fi, fj)) continue;
                    float tx = fx - fi, tz = fz - fj;
                    float h = Mathf.Lerp(Mathf.Lerp(gh[fj * vcols + fi], gh[fj * vcols + fi + 1], tx), Mathf.Lerp(gh[(fj + 1) * vcols + fi], gh[(fj + 1) * vcols + fi + 1], tx), tz);
                    if (h > o.low && h < o.high)
                    {
                        any = true; inOpenings++;
                        Add("L6", new Vector3(p.x, h, p.z), o.what + ": ground " + (h - o.low).ToString("0.0", CultureInfo.InvariantCulture) + " m over its floor, " + al.ToString("0.0", CultureInfo.InvariantCulture) + " m in");
                        break;
                    }
                }
        }

        // write them all, and say where the worst are
        string logs = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "logs"));
        Directory.CreateDirectory(logs);
        var tsv = new StringBuilder("# x\ty\tz\tcheck\tdetail\n");
        foreach (Find f in found) tsv.Append(F(f.at.x)).Append('\t').Append(F(f.at.y)).Append('\t').Append(F(f.at.z)).Append('\t').Append(f.check).Append('\t').Append(f.detail).Append('\n');
        File.WriteAllText(Path.Combine(logs, "seams.tsv"), tsv.ToString());
        var sb = new StringBuilder();
        sb.Append("[BWM] seams: L1 ").Append(bare).Append(" uncovered cut edges (of ").Append(edges.Count).Append("), L2 ").Append(meets)
          .Append(" ground cells meeting a top, L3 ").Append(gaps).Append(" gaps between segment boxes, L4 ").Append(slivers).Append(" steep facets on cuts, ")
          .Append(spikes).Append(" spikes, ").Append(bad).Append(" bad heights, L6 ").Append(inOpenings).Append(" of ").Append(openings.Count).Append(" openings with ground in them; ").Append(pieces).Append(" pieces looked at in ").Append(sw.ElapsedMilliseconds).Append(" ms (logs/seams.tsv)");
        foreach (string check in new[] { "L1", "L2", "L3", "L4", "L6" })
        {
            var clusters = new Dictionary<long, (int n, Vector3 at)>();
            foreach (Find f in found)
            {
                if (f.check != check) continue;
                long k = Key(f.at.x, f.at.z, 16f);
                clusters[k] = clusters.TryGetValue(k, out var c) ? (c.n + 1, c.at) : (1, f.at);
            }
            var list = new List<(int n, Vector3 at)>(clusters.Values);
            list.Sort((x, y) => y.n.CompareTo(x.n));
            if (list.Count == 0) continue;
            sb.Append("\n[BWM] seams: ").Append(check).Append(" in ").Append(list.Count).Append(" places, the most at:");
            for (int i = 0; i < list.Count && i < 12; i++) sb.Append(' ').Append(list[i].n).Append(" (").Append(F(list[i].at.x)).Append(", ").Append(F(list[i].at.z)).Append(')');
        }
        var walls = new List<KeyValuePair<string, float>>(flatWalls);
        walls.Sort((x, y) => y.Value.CompareTo(x.Value));
        sb.Append("\n[BWM] seams: L5 untextured upright faces by piece (m2):");
        for (int i = 0; i < walls.Count && i < 12; i++) sb.Append(' ').Append(walls[i].Key).Append(' ').Append(Mathf.RoundToInt(walls[i].Value)).Append(';');
        Debug.Log(sb.ToString());
        gkept = null; gcut = null; gh = null;
    }

    static string F(float v) => v.ToString("0.0", CultureInfo.InvariantCulture);
}
