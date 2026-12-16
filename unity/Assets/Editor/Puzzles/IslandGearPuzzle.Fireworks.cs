// Island Gear's fireworks (2026-12-16; the user: "Add more firework stations at the various towers, and make them different
// colors depending on the region of the island").
//
// The island has five regions, and each has one of its gourd towers: the east shore (the landing and the airfield), the
// plaza, the north lowland along the railway, the south (the lodge and the mine) and the summit. Every firework station is
// painted in its region's colour, its lantern glows in it at night, and what it sends up is that colour, so whoever sees a
// shell go up knows which part of the island it was fired from. Two stations stand before each tower, one either side of its
// plinths. The shells burst big (Winter Walk's Fireworks.cs, from the "Firework Models" made here).
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public sealed partial class IslandGearPuzzle
{
    public struct Region { public string name; public Color shell, paint; }
    // (shell: the flare and its burst; paint: the station's post and board)
    public static readonly Region[] Regions =
    {
        new Region { name = "east", shell = new Color(1f, 0.13f, 0.09f), paint = new Color(0.72f, 0.08f, 0.07f) },
        new Region { name = "plaza", shell = new Color(0.1f, 0.95f, 0.25f), paint = new Color(0.07f, 0.42f, 0.16f) },
        new Region { name = "north", shell = new Color(0.16f, 0.42f, 1f), paint = new Color(0.08f, 0.22f, 0.62f) },
        new Region { name = "south", shell = new Color(1f, 0.68f, 0.1f), paint = new Color(0.86f, 0.52f, 0.06f) },
        new Region { name = "summit", shell = new Color(0.74f, 0.26f, 1f), paint = new Color(0.42f, 0.14f, 0.6f) },
    };

    // Which region a place is in: the mountain above the tree line; the east shore as far as the neck by the lake; the south
    // below the lake (the lodge, the mine's yard); of the rest, the plaza and the hamlet, and west of them the north lowland
    public static int RegionOf(Vector2 p, float height)
    {
        if (height > 250f) return 4;
        if (p.x > -600f) return 0;
        if (p.y < -1150f) return 3;
        return p.x > -790f ? 1 : 2;
    }

    readonly List<(Vector2 at, int region)> fireworks = new List<(Vector2, int)>();

    // Two stations before every tower, one either side of its plinths, their buttons towards whoever comes up to it. Each
    // looks for level ground clear of the island's trees, the tower's own parts, the mine's line and other puzzles' sites
    void TowerFireworks()
    {
        foreach (TheTreePuzzle.Front t in TheTreePuzzle.Fronts())
        {
            Vector2 front = t.front.normalized, along = new Vector2(-front.y, front.x);
            float yaw = Mathf.Atan2(-front.x, -front.y) * Mathf.Rad2Deg;      // (a station's button is on its -z side)
            var own = new List<(Vector2 at, float keep)> { (t.spot, t.body + 1.5f) };
            foreach (Vector2 q in t.parts) own.Add((q, 2.1f));
            if (t.open != null) own.AddRange(t.open);
            // (level with the ground people come up to the tower on: one of the airport's first pair stood down the bank by the sea)
            float level = b.Ground.At((t.spot + front * t.ahead).x, (t.spot + front * t.ahead).y, out float h0) ? h0 : 0f;
            bool Clear(Vector2 p, bool strict)
            {
                if (!b.Ground.At(p.x, p.y, out float h) || Mathf.Abs(h - level) > (strict ? 0.9f : 2.2f)) return false;
                foreach (var (at, keep) in own) if ((at - p).magnitude < keep) return false;
                foreach (var (at, _) in fireworks) if ((at - p).magnitude < 4f) return false;
                foreach (Vector2 q in stationSpots) if ((q - p).magnitude < 5f) return false;
                if (WinterIsleRail.Lines.Count > 0 && WinterIsleRail.Distance(p, 16f) < 7.5f) return false;
                foreach (Vector3 s in b.OtherSites)
                    if ((new Vector2(s.x, s.y) - t.spot).magnitude > s.z && (new Vector2(s.x, s.y) - p).magnitude < s.z + 1.5f) return false;
                // (and room to stand at its button)
                return PostSpot(p) && (!strict || PostSpot(p + front * 1.6f));
            }
            for (int k = 0; k < 2; k++)
            {
                int side = k == 0 ? -1 : 1;
                Vector2 want = t.spot + front * t.ahead + along * (side * t.aside);
                Vector2 best = want; float bestScore = float.MaxValue;
                foreach (bool strict in new[] { true, false })
                {
                    if (bestScore < float.MaxValue) break;
                    for (float r = 0f; r <= 11f; r += 0.75f)
                        for (int step = 0; step < (r == 0f ? 1 : 20); step++)
                        {
                            float a = step * Mathf.PI / 10f;
                            Vector2 p = want + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                            if (Vector2.Dot(p - t.spot, along) * side < 2.5f) continue;      // (its own side of the tower)
                            float score = r;
                            if (score >= bestScore || !Clear(p, strict)) continue;
                            bestScore = score; best = p;
                        }
                }
                string name = t.name + " Tower Fireworks " + (k + 1);
                if (bestScore == float.MaxValue) { Debug.LogWarning("[BWM] Island Gear: no clear ground for " + name + " near " + Sdk.F(want.x) + ", " + Sdk.F(want.y)); continue; }
                FireworkPost(name, best, yaw);
                Debug.Log("[BWM] Island Gear: " + name + " at " + Sdk.F(best.x) + ", " + Sdk.F(best.y) + " (" + Sdk.F(bestScore) + " m from where it was wanted), " + Regions[fireworks[fireworks.Count - 1].region].name);
            }
        }
    }

    // ---- what Winter Walk draws the shells from: one mesh of sparks (BWM/Firework reads it) and the sounds, switched off ----
    const int Sparks = 420, Joints = 7;

    void FireworkModels()
    {
        var models = new GameObject("Firework Models");
        models.transform.SetParent(b.Root.transform, false);
        var random = new System.Random(20261216);
        float R() => (float)random.NextDouble();
        var at = new List<Vector3>(); var uv = new List<Vector2>(); var own = new List<Vector4>(); var what = new List<Vector2>(); var tris = new List<int>();
        for (int i = 0; i < Sparks; i++)
        {
            // the sparks' ways, spread evenly over the ball, each a little off its place
            float y = 1f - 2f * (i + 0.5f) / Sparks, s = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), a = i * 2.39996323f;
            Vector3 way = (new Vector3(s * Mathf.Cos(a), y, s * Mathf.Sin(a)) + new Vector3(R() - 0.5f, R() - 0.5f, R() - 0.5f) * 0.09f).normalized;
            var r = new Vector4(R(), R(), R(), R());
            int first = at.Count;
            for (int j = 0; j <= Joints; j++)
                foreach (float side in new[] { -1f, 1f })
                {
                    at.Add(way); uv.Add(new Vector2(j / (float)Joints, side)); own.Add(r); what.Add(new Vector2(0f, i / (float)Sparks));
                }
            for (int j = 0; j < Joints; j++)
            {
                int v = first + j * 2;
                tris.AddRange(new[] { v, v + 1, v + 3, v, v + 3, v + 2 });
            }
            int q = at.Count;      // its star: a square the shader turns to the camera at the trail's head
            foreach (var c in new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) })
            { at.Add(way); uv.Add(c); own.Add(r); what.Add(new Vector2(3f, i / (float)Sparks)); }
            tris.AddRange(new[] { q, q + 1, q + 2, q, q + 2, q + 3 });
        }
        foreach (float kind in new[] { 1f, 2f })      // the flash and the glow
        {
            int v = at.Count;
            foreach (var c in new[] { new Vector3(-1f, -1f), new Vector3(1f, -1f), new Vector3(1f, 1f), new Vector3(-1f, 1f) })
            { at.Add(c); uv.Add(Vector2.zero); own.Add(Vector4.zero); what.Add(new Vector2(kind, 0f)); }
            tris.AddRange(new[] { v, v + 1, v + 2, v, v + 2, v + 3 });
        }
        var mesh = new Mesh { name = "Firework Sparks" };
        mesh.SetVertices(at); mesh.SetUVs(0, uv); mesh.SetUVs(1, own); mesh.SetUVs(2, what); mesh.SetTriangles(tris, 0);
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 240f);      // (as far as a shell reaches: the shader places the points)
        var go = new GameObject("Firework Shell");
        go.transform.SetParent(models.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = b.SaveMesh("Firework Sparks", mesh);
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = b.ShaderMaterial("BWM/Firework", "Firework");
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
        foreach (string name in new[] { "Boom A", "Boom B", "Boom C", "Crackle" })
        {
            string file = "Firework" + name.Replace(" ", "");
            var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Firework/" + file + ".wav");
            if (clip == null) throw new System.Exception("Island Gear: Assets/Audio/Firework/" + file + ".wav is missing (python tools/fireworksound.py makes it)");
            var sound = new GameObject("Firework Sound " + name);
            sound.transform.SetParent(models.transform, false);
            var source = sound.AddComponent<AudioSource>();
            source.clip = clip; source.loop = false; source.playOnAwake = false; source.volume = 1f;
            source.spatialBlend = 1f; source.dopplerLevel = 0f; source.spread = 90f; source.priority = 80;
            source.rolloffMode = AudioRolloffMode.Logarithmic; source.minDistance = 60f; source.maxDistance = 500f;
        }
        models.SetActive(false);
    }
}
