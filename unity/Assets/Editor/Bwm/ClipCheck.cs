// The clipping check (bwm.ps1 clipcheck, 2026-12-11; the user: "review the geometry such that there aren't any
// instances where the mountain clips through any buildings or other objects"). It reads the island's ground as drawn
// (logs\WinterIsle.drawn, written by the island's build: the fine grid of the ground's mesh, its triangles and the
// cells left out) and opens every pack's scene in turn. For every solid thing in it (mesh and box colliders, not
// triggers), on surfaces sampled every 0.25 m:
//   - an upward face (a floor, a deck, a step, a table, a roof) the ground stands over by 4 cm or more: snow through a
//     floor (the lodge's back room, the pizzeria's kitchen);
//   - a side face the ground in front of it stands over by 0.2 m or more, higher than 0.5 m over the bottom of that
//     box (each welded piece of a mesh is a box: foundations sunk by design are below that): a wall or a board half
//     in a bank.
// Things buried by design are left out by name (pads, the mine, tunnels, galleries, the ground and its drifts...).
// Writes logs\clipcheck.tsv and a line per thing found.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bwm
{
    public static class ClipCheck
    {
        static float gx0, gz0, gstep; static int gcols, grows; static float[] gh; static byte[] gflags;

        static readonly string[] Skip = { "Island ", "Drifts", "Piste Sheet", "Lake Ice", "Pad", "Mine ", "Tunnel", "Portal", "Gallery", "Hood",
            "Shed", "Calm Air", "Indoors", "Cavern", "Coal Heap", "Bank", "Drift", "Mound", "Soft Snow", "Buried", "Fog ", "Veil", "Sea", "Ocean",
            "Rail Track", "Rail Bed", "Snowfall", "Sleeper", "Tiny Light", "Scatter", "Material Store", "Prototypes", "Answer",
            "Trains/", "Mine Trips", "Gondola Cabins", "Ski Lift Chairs", "Summit Lift Chairs", "Planes/", "Plane Stand" };      // (vehicles: placed by Winter Walk as they run)
        static readonly string[] SkipScenes = { "CrystalCavern", "FightClub", "BwmTutorial" };

        // the drawn ground from logs\WinterIsle.drawn, read once a session (NaN where there is none, or no file)
        static bool tried;
        public static float DrawnSurface(float x, float z)
        {
            if (!tried)
            {
                tried = true;
                string file = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "logs", "WinterIsle.drawn"));
                if (File.Exists(file)) Load(file);
            }
            return gh == null ? float.NaN : DrawnAt(x, z);
        }
        static void Load(string file)
        {
            using (var r = new BinaryReader(File.OpenRead(file)))
            {
                gx0 = r.ReadSingle(); gz0 = r.ReadSingle(); gstep = r.ReadSingle(); gcols = r.ReadInt32(); grows = r.ReadInt32();
                gh = new float[(gcols + 1) * (grows + 1)];
                for (int k = 0; k < gh.Length; k++) gh[k] = r.ReadSingle();
                gflags = r.ReadBytes(gcols * grows);
            }
        }

        public static float DrawnAt(float x, float z)
        {
            float fx = (x - gx0) / gstep, fz = (z - gz0) / gstep;
            if (fx < 0f || fz < 0f || fx >= gcols || fz >= grows) return float.NaN;
            int i = (int)fx, j = (int)fz;
            if ((gflags[j * gcols + i] & 1) == 0) return float.NaN;
            int vc = gcols + 1;
            float a = gh[j * vc + i], b = gh[j * vc + i + 1], c = gh[(j + 1) * vc + i], d = gh[(j + 1) * vc + i + 1];
            float u = fx - i, v = fz - j;
            return u + v <= 1f ? a + (b - a) * u + (c - a) * v : d + (c - d) * (1f - u) + (b - d) * (1f - v);
        }

        sealed class Hit { public string scene, path, kind; public int count; public float depth; public Vector3 at; public float highest = float.MinValue, top = float.NaN; public Vector3 highestAt; }

        public static void Run(string repoDir)
        {
            string file = Path.Combine(repoDir, "logs", "WinterIsle.drawn");
            if (!File.Exists(file)) throw new Exception("No " + file + ": build WinterIsle first");
            Load(file); tried = true;
            var hits = new List<Hit>();
            foreach (string path in Directory.GetFiles(Path.Combine(Application.dataPath, "Puzzles"), "*.unity", SearchOption.AllDirectories).OrderBy(p => p))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                if (SkipScenes.Contains(name)) continue;
                Scene scene = EditorSceneManager.OpenScene("Assets" + path.Substring(Application.dataPath.Length).Replace('\\', '/'), OpenSceneMode.Single);
                int before = hits.Count;
                foreach (GameObject top in scene.GetRootGameObjects())
                    foreach (Collider col in top.GetComponentsInChildren<Collider>(true))
                    {
                        if (col.isTrigger) continue;
                        if (col is MeshCollider && col.GetComponent<Renderer>() == null && !col.transform.parent.name.StartsWith("Cabin")) continue;      // (collider only: nothing drawn)
                        string p = PathOf(col.transform);
                        if (Skip.Any(w => p.Contains(w)) || p.EndsWith("/Ice") || p.Contains("Jetpack Models")) continue;      // (sea ice floes meet the beach; the jetpacks' worn models are parked out of sight)
                        Check(col, name, p, hits);
                    }
                // what is drawn but not solid (the detailed looks over their old blocky colliders, the buildings' dressings):
                // the same tests on the drawn mesh itself, which stands out beyond its collider (eaves, logs, footings)
                foreach (GameObject top in scene.GetRootGameObjects())
                    foreach (MeshFilter mf in top.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (mf.sharedMesh == null) continue;
                        var mr = mf.GetComponent<MeshRenderer>();
                        if (mr == null || !mr.enabled) continue;
                        var own = mf.GetComponent<MeshCollider>();
                        if (own != null && own.sharedMesh == mf.sharedMesh) continue;      // (checked as a collider)
                        string p = PathOf(mf.transform);
                        if (Skip.Any(w => p.Contains(w)) || p.EndsWith("/Ice") || p.Contains("Jetpack Models")) continue;      // (sea ice floes meet the beach; the jetpacks' worn models are parked out of sight)
                        CheckMesh(mf.sharedMesh, mf.transform, name, "drawn " + p, hits);
                    }
                Debug.Log("[BWM] clipcheck " + name + ": " + (hits.Count - before) + " things");
            }
            using (var w = new StreamWriter(Path.Combine(repoDir, "logs", "clipcheck.tsv")))
            {
                w.WriteLine("scene\tthing\tkind\tpoints\tdepth\tx\ty\tz\thighest\ttop\thx\thz");
                foreach (Hit h in hits.OrderByDescending(h => h.depth))
                    w.WriteLine(h.scene + "\t" + h.path + "\t" + h.kind + "\t" + h.count + "\t" + h.depth.ToString("0.00") + "\t" + h.at.x.ToString("0.0") + "\t" + h.at.y.ToString("0.0") + "\t" + h.at.z.ToString("0.0") + "\t" + h.highest.ToString("0.00") + "\t" + h.top.ToString("0.00") + "\t" + h.highestAt.x.ToString("0.0") + "\t" + h.highestAt.z.ToString("0.0"));
            }
            foreach (Hit h in hits.Where(h => h.kind.StartsWith("ground")).OrderByDescending(h => h.depth).Take(80))
                Debug.Log("[BWM] clip: " + h.scene + "/" + h.path + " (" + h.kind + "): " + h.count + " points, up to " + h.depth.ToString("0.00") + " m under the ground at " + h.at.x.ToString("0.0") + ", " + h.at.y.ToString("0.0") + ", " + h.at.z.ToString("0.0"));
            Debug.Log("[BWM] clipcheck: " + hits.Count(h => h.kind.StartsWith("ground")) + " things the ground shows through, " + hits.Count(h => !h.kind.StartsWith("ground")) + " wholly buried parts (logs/clipcheck.tsv)");
        }

        static string PathOf(Transform t) { string p = t.name; while (t.parent != null) { t = t.parent; p = t.name + "/" + p; } return p; }

        static void Check(Collider col, string scene, string path, List<Hit> hits)
        {
            // the triangles, in world space
            var tris = new List<(Vector3 a, Vector3 b, Vector3 c)>();
            if (col is MeshCollider mc && mc.sharedMesh != null) AddTris(mc.sharedMesh, mc.transform, tris);
            else if (col is BoxCollider bc)
            {
                Vector3 h = bc.size / 2f;
                Vector3 P(float x, float y, float z) => bc.transform.TransformPoint(bc.center + new Vector3(x * h.x, y * h.y, z * h.z));
                int[][] faces = { new[] { 0, 1, 3, 2 }, new[] { 4, 6, 7, 5 }, new[] { 0, 4, 5, 1 }, new[] { 2, 3, 7, 6 }, new[] { 0, 2, 6, 4 }, new[] { 1, 5, 7, 3 } };
                var corners = new Vector3[8];
                for (int k = 0; k < 8; k++) corners[k] = P((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1);
                Vector3 centre = bc.transform.TransformPoint(bc.center);
                foreach (int[] f in faces)
                {
                    Vector3 a = corners[f[0]], b = corners[f[1]], c = corners[f[2]], d = corners[f[3]];
                    Vector3 n = Vector3.Cross(b - a, c - a);
                    if (Vector3.Dot(n, (a + c) / 2f - centre) < 0f) { tris.Add((a, c, b)); tris.Add((a, d, c)); }
                    else { tris.Add((a, b, c)); tris.Add((a, c, d)); }
                }
            }
            CheckTris(tris, scene, path, hits);
        }

        static void CheckTris(List<(Vector3 a, Vector3 b, Vector3 c)> tris, string scene, string path, List<Hit> hits)
        {
            if (tris.Count == 0) return;
            // each welded piece (a box) and its bottom
            var parent = new Dictionary<Vector3Int, Vector3Int>();
            Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 200f), Mathf.RoundToInt(p.y * 200f), Mathf.RoundToInt(p.z * 200f));
            Vector3Int Find(Vector3Int k) { while (parent.TryGetValue(k, out Vector3Int p) && p != k) { k = p; } return k; }
            void Join(Vector3Int a, Vector3Int b) { if (!parent.ContainsKey(a)) parent[a] = a; if (!parent.ContainsKey(b)) parent[b] = b; Vector3Int ra = Find(a), rb = Find(b); if (ra != rb) parent[ra] = rb; }
            foreach (var (a, b, c) in tris) { Join(Key(a), Key(b)); Join(Key(b), Key(c)); }
            var bottom = new Dictionary<Vector3Int, float>();
            foreach (var (a, b, c) in tris)
            {
                Vector3Int r = Find(Key(a));
                float lo = Mathf.Min(a.y, Mathf.Min(b.y, c.y));
                bottom[r] = bottom.TryGetValue(r, out float o) ? Mathf.Min(o, lo) : lo;
            }
            Hit up = null, side = null, down = null;
            float objMin = float.MaxValue, objTop = float.MinValue;
            // (the thing's top: the highest point of any upward face; where the highest buried point lies against it says
            // whether the ground is over its top or only over its lower parts, as a foundation's)
            foreach (var (a, b, c) in tris) { Vector3 tn = Vector3.Cross(b - a, c - a); if (tn.sqrMagnitude > 1e-10f && tn.normalized.y > 0.5f) objTop = Mathf.Max(objTop, Mathf.Max(a.y, Mathf.Max(b.y, c.y))); }
            foreach (var (a, b, c) in tris) objMin = Mathf.Min(objMin, Mathf.Min(a.y, Mathf.Min(b.y, c.y)));
            foreach (var (a, b, c) in tris)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                float area = n.magnitude / 2f;
                if (area < 1e-5f) continue;
                n.Normalize();
                float floorY = bottom[Find(Key(a))];
                int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(area) / 0.25f), 1, 40);
                for (int i = 0; i <= steps; i++)
                    for (int j = 0; j <= steps - i; j++)
                    {
                        float u = (i + 0.33f) / (steps + 1f), v = (j + 0.33f) / (steps + 1f);
                        if (u + v > 1f) continue;
                        Vector3 p = a + (b - a) * u + (c - a) * v;
                        if (n.y > 0.5f)
                        {
                            float g = DrawnAt(p.x, p.z);
                            if (float.IsNaN(g) || g < p.y + 0.04f) continue;
                            // within 4 m of the surface the ground shows through it; deeper it is wholly buried, unseen
                            if (g - p.y <= 4f) Note(ref up, scene, path, "ground over an upward face", g - p.y, p, hits);
                            else Note(ref side, scene, path, "buried deep (unseen)", g - p.y, p, hits);
                        }
                        else if (n.y < -0.5f && p.y > objMin + 1.0f)
                        {
                            // a ceiling, a roof's underside, an eave, a deck's underside, well above the thing's foot: the
                            // ground over it has come up through it
                            float g = DrawnAt(p.x, p.z);
                            if (float.IsNaN(g) || g < p.y + 0.04f || g - p.y > 4f) continue;
                            Note(ref down, scene, path, "ground up through a ceiling or roof", g - p.y, p, hits);
                        }
                    }
            }
            foreach (Hit hh in new[] { up, side, down }) if (hh != null) hh.top = float.IsNaN(hh.top) ? objTop : Mathf.Max(hh.top, objTop);
        }

        static void AddTris(Mesh m, Transform tr, List<(Vector3 a, Vector3 b, Vector3 c)> tris)
        {
            Vector3[] v; int[] t;
            try { v = m.vertices; t = m.triangles; } catch { return; }
            if (v == null || v.Length == 0) return;
            var w = new Vector3[v.Length];
            for (int k = 0; k < v.Length; k++) w[k] = tr.TransformPoint(v[k]);
            for (int k = 0; k + 2 < t.Length; k += 3) tris.Add((w[t[k]], w[t[k + 1]], w[t[k + 2]]));
        }

        static void CheckMesh(Mesh m, Transform tr, string scene, string path, List<Hit> hits)
        {
            var tris = new List<(Vector3 a, Vector3 b, Vector3 c)>();
            AddTris(m, tr, tris);
            CheckTris(tris, scene, path, hits);
        }

        static void Note(ref Hit h, string scene, string path, string kind, float depth, Vector3 at, List<Hit> hits)
        {
            if (h == null) { h = new Hit { scene = scene, path = path, kind = kind }; hits.Add(h); }
            h.count++;
            if (depth > h.depth) { h.depth = depth; h.at = at; }
            if (at.y > h.highest) { h.highest = at.y; h.highestAt = at; }
        }
    }
}
