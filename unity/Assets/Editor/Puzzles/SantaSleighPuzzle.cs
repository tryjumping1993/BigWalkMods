// Santa's sleigh (a scenery pack, 2026-12-17). The user: "randomly at night with a mean arrival time of every 20 minutes of nighttime, have a big walk
// player model in Santa's sleigh with all the reindeer fly over the summit and across the island accompanied with some subtle jingle bell sounds and a
// "ho, ho, ho!" The sleigh and the straps for the reindeer should be adorned with christmas lights."
//
// "Santa Sleigh" (switched off until it flies; winterwalk\SantaSleigh.cs says when and where, and moves it all) holds, with the sleigh's middle at the origin
// and +z the way it flies:
//  - "Deer 0" (Rudolph, alone in front, his nose "Nose") and "Deer 1".."Deer 8" in four pairs behind him: skinned bodies (Bwm.Creature) with a collar, a
//    girth and a blanket of red and gold, brass bells and lights on them; "Hitch L/R", "Ring" and "Bit L/R" are where straps are made fast.
//  - "Sleigh": the tub, its runners and dash curled over, a garland and lights round its rim, lanterns, the seat, and a sack of presents behind it.
//  - "Straps" and "Strap Lights": the traces from team to sleigh and the reins from Santa's hands, two skinned meshes on the bones "Rope n <whose> <where>",
//    which the driver sets on those places each frame, all turned alike: a strap then runs from place to place however the team bends.
//  - "Santa ...": the hat, beard, belt, collar and cuffs. Santa himself is the game's own player model: Winter Walk makes him of a player's parts in the
//    game, dyed red (no pack of ours holds the game's art), sits him on "Santa Seat" and puts these on him.
using System;
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public sealed class SantaSleighPuzzle : PuzzleDef
{
    public override string Name => "SantaSleigh";
    public override int PuzzleType => 2;
    public override bool Underground => true;
    public override float? FixedHeight => 10f;
    public override Vector2? FixedSite => WinterIslePuzzle.Plaza;
    public override Vector2 Footprint => new Vector2(4f, 4f);

    const float Apart = 0.62f, FirstRow = 3.9f, Row = 2.55f;
    static Color B(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f, 0f).linear;      // (no alpha: none of it takes snow)
    static readonly Color Red = B(178, 18, 26), Deep = B(112, 10, 18), Gold = B(226, 178, 66), White = B(244, 242, 238), Black = B(24, 22, 24), Leather = B(120, 22, 26), Green = B(18, 70, 42), Brass = B(232, 190, 84);
    static float S01(float a, float c, float x) { float t = Mathf.Clamp01((x - a) / (c - a)); return t * t * (3f - 2f * t); }

    // ---- small lights: squares that BWM/TinyLight turns to the camera, the bulb's place at every corner ----
    internal sealed class Bulbs
    {
        readonly List<Vector3> v = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(), uv2 = new List<Vector2>(); readonly List<Color> c = new List<Color>(); readonly List<int> t = new List<int>();
        public readonly List<BoneWeight> w = new List<BoneWeight>(); int n;
        public int Count => n;
        public void Add(Vector3 p, Color? colour = null, BoneWeight weight = default)
        {
            int s = v.Count; Color k = colour ?? Kit.BulbColors[n % Kit.BulbColors.Length]; float phase = Mathf.Repeat(n * 0.381966f, 1f); n++;
            foreach (var q in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) }) { v.Add(p); uv.Add(q); uv2.Add(new Vector2(phase, 0f)); c.Add(k); w.Add(weight); }
            t.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
        }
        public void Along(IList<Vector3> p, float every, Vector3 lift, float start = 0.5f)
        {
            float next = every * start, run = 0f;
            for (int i = 0; i + 1 < p.Count; i++) { float l = (p[i + 1] - p[i]).magnitude; while (next <= run + l) { Add(Vector3.Lerp(p[i], p[i + 1], (next - run) / Mathf.Max(l, 1e-5f)) + lift); next += every; } run += l; }
        }
        public Mesh ToMesh()
        {
            var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, uv); m.SetUVs(1, uv2); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
            Bounds b = m.bounds; b.Expand(2f); m.bounds = b; return m;      // (a light far off is drawn metres wide)
        }
    }

    PuzzleBuilder b; Material bare, glow, tiny;

    GameObject Thing(string name, Transform under, Mesh mesh, Material m, Vector3 at = default)
    {
        var go = new GameObject(name); go.transform.SetParent(under, false); go.transform.localPosition = at;
        if (mesh != null) { Right(mesh); go.AddComponent<MeshFilter>().sharedMesh = b.SaveMesh(name, mesh); go.AddComponent<MeshRenderer>().sharedMaterial = m; }
        return go;
    }
    // (a corner whose faces have no size has no normal, which our shaders would make a glowing disc of)
    static void Right(Mesh m) { Vector3[] n = m.normals; for (int i = 0; i < n.Length; i++) if (!(n[i].sqrMagnitude > 0.25f)) n[i] = Vector3.up; if (n.Length > 0) m.normals = n; }
    static Vector3[] Cord(Vector3 at, float x, float z) { var p = new Vector3[27]; for (int i = 0; i < 27; i++) { float a = i * 6.2832f / 26f; p[i] = at + new Vector3(Mathf.Cos(a) * x, 0f, Mathf.Sin(a) * z); } return p; }
    static Transform Mark(string name, Transform under, Vector3 at) { var go = new GameObject(name); go.transform.SetParent(under, false); go.transform.localPosition = at; return go.transform; }
    static Transform Deep1(Transform t, string name) { if (t.name == name) return t; for (int i = 0; i < t.childCount; i++) { Transform f = Deep1(t.GetChild(i), name); if (f != null) return f; } return null; }

    public override void Build(PuzzleBuilder builder)
    {
        b = builder; bare = IsleKit.Bare(b); glow = b.ShaderMaterial("BWM/FairyLight", "Sleigh Glow", m => { m.SetFloat("_Twinkle", 0.12f); m.SetFloat("_Glow", 2.6f); m.SetFloat("_Speed", 3f); });
        tiny = b.ShaderMaterial("BWM/TinyLight", "Sleigh Lights", m => { m.SetFloat("_Size", 0.021f); m.SetFloat("_Halo", 0.13f); m.SetFloat("_MinSize", 0.0013f); m.SetFloat("_Glow", 4f); m.SetFloat("_HaloGlow", 0.5f); });
        var team = new GameObject("Santa Sleigh"); team.transform.SetParent(b.Root.transform, false);

        // four coats: Rudolph's, and three among the rest
        var made = new GameObject[4];
        for (int k = 0; k < 4; k++) { made[k] = new GameObject("Deer Look " + k); made[k].transform.SetParent(team.transform, false); Deer(made[k].transform, k); }
        for (int i = 0; i < 9; i++)
        {
            GameObject go = i == 0 ? made[0] : UnityEngine.Object.Instantiate(made[1 + (i * 2 + i / 3) % 3], team.transform);
            go.name = "Deer " + i; go.transform.localPosition = i == 0 ? new Vector3(0f, 0f, FirstRow + Row * 4f) : new Vector3((i % 2 == 1 ? -1f : 1f) * Apart, 0f, FirstRow + Row * (3 - (i - 1) / 2)); go.transform.localRotation = Quaternion.identity;
        }
        for (int k = 1; k < 4; k++) UnityEngine.Object.DestroyImmediate(made[k]);
        Sleigh(team.transform);
        Straps(team.transform);
        Dress(team.transform);
        Previews(team);
        team.SetActive(false);

        Piece link = b.Empty("Sleigh Control", 0f, 0f, 0f, false); Sdk.Set(b.AddCustomScript(link, "IceControl"), "kind", "sleigh");
        IceIslandPuzzle.Voices(b.Root.transform, "Santa", new[] { "Bells", "Ho" }, 18f, 490f);
    }

    // ---- a reindeer: 1.1 m at the shoulder, its antlers' tips at 2.2 ----
    static readonly float[] Tz = { -0.66f, -0.56f, -0.36f, -0.06f, 0.24f, 0.44f, 0.56f }, Ty = { 0.99f, 0.985f, 0.985f, 0.955f, 0.94f, 0.965f, 1.0f }, Rx = { 0.1f, 0.155f, 0.2f, 0.215f, 0.2f, 0.17f, 0.125f }, Ry = { 0.12f, 0.175f, 0.215f, 0.232f, 0.25f, 0.235f, 0.19f };
    static float At(float[] f, float z) { for (int i = 0; i + 1 < Tz.Length; i++) if (z <= Tz[i + 1]) return Mathf.Lerp(f[i], f[i + 1], Mathf.Clamp01((z - Tz[i]) / (Tz[i + 1] - Tz[i]))); return f[f.Length - 1]; }
    // a place on the trunk's skin 'out' off it: the angle from its right side up over its back, at z
    static Vector3 On(float a, float z, float lean, float outward) { float zz = z + lean * Mathf.Sin(a); return new Vector3(Mathf.Cos(a) * (At(Rx, zz) + outward), At(Ty, zz) + Mathf.Sin(a) * (At(Ry, zz) + outward), zz); }

    void Deer(Transform root, int look)
    {
        Color coat = look == 0 ? B(146, 98, 60) : look == 1 ? B(122, 84, 56) : look == 2 ? B(92, 64, 48) : B(158, 128, 98), pale = look == 2 ? B(176, 156, 134) : B(226, 212, 190), dark = Color.Lerp(coat, B(40, 28, 24), 0.62f), hoof = B(34, 30, 30), horn = B(188, 160, 122);
        var c = new Creature(); c.PaintSoft = 0.02f;
        int body = c.Bone("Body", -1, Vector3.zero), hips = c.Bone("Hips", body, new Vector3(0f, 0.95f, -0.42f)), spine = c.Bone("Spine", hips, new Vector3(0f, 0.97f, -0.08f)), chest = c.Bone("Chest", spine, new Vector3(0f, 0.97f, 0.22f));
        int n1 = c.Bone("Neck 1", chest, new Vector3(0f, 1.05f, 0.5f)), n2 = c.Bone("Neck 2", n1, new Vector3(0f, 1.27f, 0.7f)), skull = c.Bone("Skull", n2, new Vector3(0f, 1.47f, 0.84f)), jaw = c.Bone("Jaw", skull, new Vector3(0f, 1.42f, 0.9f)), tail = c.Bone("Tail 1", hips, new Vector3(0f, 1.05f, -0.68f));
        Creature.Paint hide = (p, n, t) =>
        {
            Color k = Color.Lerp(coat, pale, S01(-0.45f, -0.85f, n.y) * 0.85f);
            k = Color.Lerp(k, pale, S01(-0.56f, -0.68f, p.z) * S01(0.8f, 0.92f, p.y) * 0.9f);      // (the pale rump)
            k = Color.Lerp(k, dark, S01(0.8f, 1f, n.y) * 0.35f);
            k = Shapes.Shade(k, 1f + 0.16f * (Creature.Noise(new Vector3(p.x * 60f, p.y * 26f, p.z * 26f), 5 + look) - 0.5f)); return k;
        };
        Creature.Paint leg = (p, n, t) => { Color k = Color.Lerp(hide(p, n, t), dark, S01(0.72f, 0.45f, p.y) * 0.85f); if (p.y < 0.2f && p.y > 0.1f) k = Color.Lerp(k, pale, 0.5f); if (p.y < 0.075f) k = hoof; return k; };
        Creature.Paint ruff = (p, n, t) => Shapes.Shade(Color.Lerp(pale, coat, S01(0.25f, 0.9f, n.y - n.z * 0.4f) * 0.8f), 1f + 0.22f * (Creature.Noise(new Vector3(p.x * 55f, p.y * 14f, p.z * 40f), 9) - 0.5f));
        Creature.Paint face = (p, n, t) => { Color k = Color.Lerp(coat, dark, S01(0.35f, 0.9f, t) * 0.5f); k = Color.Lerp(k, pale, S01(0.86f, 1f, t)); foreach (float s in new[] { -1f, 1f }) { if ((p - new Vector3(s * 0.03f, 1.385f, 1.2f)).sqrMagnitude < 0.013f * 0.013f) k = hoof; float d = (p - new Vector3(s * 0.075f, 1.505f, 0.955f)).magnitude; k = Color.Lerp(k, pale, S01(0.055f, 0.03f, d) * 0.6f); } return k; };

        var tp = new Vector3[Tz.Length]; var tr = new Vector2[Tz.Length]; for (int i = 0; i < Tz.Length; i++) { tp[i] = new Vector3(0f, Ty[i], Tz[i]); tr[i] = new Vector2(Rx[i], Ry[i]); }
        c.Shape(tp, tr, new[] { hips, hips, hips, spine, chest, chest, chest }, 0.05f, hide);
        c.Shape(new[] { new Vector3(0f, 1.0f, 0.5f), new Vector3(0f, 1.17f, 0.64f), new Vector3(0f, 1.34f, 0.76f), new Vector3(0f, 1.46f, 0.85f) }, new[] { new Vector2(0.13f, 0.18f), new Vector2(0.1f, 0.135f), new Vector2(0.083f, 0.105f), new Vector2(0.076f, 0.085f) }, new[] { chest, n1, n2, n2 }, 0.1f, hide);
        c.Shape(new[] { new Vector3(0f, 0.93f, 0.62f), new Vector3(0f, 1.08f, 0.73f), new Vector3(0f, 1.24f, 0.83f) }, new[] { new Vector2(0.085f, 0.085f), new Vector2(0.088f, 0.095f), new Vector2(0.06f, 0.06f) }, new[] { chest, n1, n2 }, 0.08f, ruff);
        c.Shape(new[] { new Vector3(0f, 1.515f, 0.86f), new Vector3(0f, 1.5f, 0.95f), new Vector3(0f, 1.445f, 1.07f), new Vector3(0f, 1.4f, 1.17f), new Vector3(0f, 1.385f, 1.205f) }, new[] { new Vector2(0.079f, 0.082f), new Vector2(0.077f, 0.078f), new Vector2(0.058f, 0.058f), new Vector2(0.049f, 0.045f), new Vector2(0.04f, 0.034f) }, new[] { skull, skull, skull, skull, skull }, 0.04f, face);
        c.Shape(new[] { new Vector3(0f, 1.425f, 0.92f), new Vector3(0f, 1.375f, 1.06f), new Vector3(0f, 1.345f, 1.16f) }, new[] { new Vector2(0.05f, 0.035f), new Vector2(0.038f, 0.026f), new Vector2(0.031f, 0.02f) }, new[] { jaw, jaw, jaw }, 0.015f, (p, n, t) => Color.Lerp(coat, pale, 0.6f));
        c.Shape(new[] { new Vector3(0f, 1.07f, -0.66f), new Vector3(0f, 1.05f, -0.74f), new Vector3(0f, 0.98f, -0.79f) }, new[] { new Vector2(0.04f, 0.03f), new Vector2(0.042f, 0.034f), new Vector2(0.02f, 0.016f) }, new[] { hips, tail, tail }, 0.04f, (p, n, t) => pale);

        foreach (float s in new[] { -1f, 1f })
        {
            string lr = s < 0f ? "L" : "R"; Vector3 X(float x, float y, float z) => new Vector3(x * s, y, z);
            int u = c.Bone("Fore U" + lr, chest, X(0.12f, 0.86f, 0.4f)), l = c.Bone("Fore L" + lr, u, X(0.125f, 0.47f, 0.42f)), f = c.Bone("Fore F" + lr, l, X(0.125f, 0.12f, 0.4f));
            c.Shape(new[] { X(0.1f, 0.94f, 0.38f), X(0.125f, 0.74f, 0.4f), X(0.125f, 0.56f, 0.425f), X(0.125f, 0.47f, 0.425f), X(0.125f, 0.3f, 0.405f), X(0.125f, 0.13f, 0.4f), X(0.125f, 0.045f, 0.43f) },
                    new[] { new Vector2(0.075f, 0.11f), new Vector2(0.054f, 0.068f), new Vector2(0.036f, 0.04f), new Vector2(0.036f, 0.038f), new Vector2(0.023f, 0.025f), new Vector2(0.029f, 0.031f), new Vector2(0.035f, 0.045f) }, new[] { u, u, u, l, l, f, f }, 0.05f, leg, Vector3.forward);
            int hu = c.Bone("Hind U" + lr, hips, X(0.12f, 0.92f, -0.44f)), hk = c.Bone("Hind K" + lr, hu, X(0.145f, 0.68f, -0.3f)), hl = c.Bone("Hind L" + lr, hk, X(0.13f, 0.46f, -0.56f)), hf = c.Bone("Hind F" + lr, hl, X(0.13f, 0.12f, -0.5f));
            c.Shape(new[] { X(0.1f, 0.98f, -0.46f), X(0.135f, 0.82f, -0.38f), X(0.145f, 0.68f, -0.33f), X(0.14f, 0.56f, -0.46f), X(0.13f, 0.46f, -0.56f), X(0.13f, 0.3f, -0.53f), X(0.13f, 0.13f, -0.5f), X(0.13f, 0.045f, -0.47f) },
                    new[] { new Vector2(0.1f, 0.15f), new Vector2(0.092f, 0.135f), new Vector2(0.07f, 0.09f), new Vector2(0.044f, 0.056f), new Vector2(0.034f, 0.042f), new Vector2(0.024f, 0.026f), new Vector2(0.03f, 0.032f), new Vector2(0.036f, 0.046f) }, new[] { hu, hu, hk, hk, hl, hl, hf, hf }, 0.05f, leg, Vector3.forward);

            // ear, eye, antler
            var bits = new MeshBuilder(); Color inner = B(196, 150, 132);
            Creature.Slab(bits, new[] { new Vector2(0f, 0f), new Vector2(0.032f, 0.035f), new Vector2(0.036f, 0.08f), new Vector2(0.012f, 0.135f), new Vector2(-0.018f, 0.08f), new Vector2(-0.018f, 0.03f) }, X(0.068f, 1.555f, 0.855f), new Vector3(0.15f * s, 0.1f, 0.98f).normalized, new Vector3(s * 0.9f, 0.42f, -0.16f).normalized, 0.014f, q => q.y > 0.02f && q.y < 0.1f && Mathf.Abs(q.x - 0.006f) < 0.016f ? inner : coat);
            Vector3 eye = X(0.068f, 1.508f, 0.962f); Quaternion turn = Quaternion.LookRotation(new Vector3(s * 0.9f, 0.14f, 0.42f), Vector3.up);
            Creature.Ellipsoid(bits, eye, Vector3.one * 0.021f, turn, p => p.z > 0.2f ? B(30, 18, 14) : dark, 12, 8); Creature.Ellipsoid(bits, eye + turn * new Vector3(0.006f, 0.008f, 0.0175f), Vector3.one * 0.0045f, turn, p => new Color(1.6f, 1.6f, 1.6f, 0f), 6, 4);
            var beam = new[] { X(0.04f, 1.575f, 0.885f), X(0.085f, 1.68f, 0.81f), X(0.155f, 1.8f, 0.73f), X(0.225f, 1.94f, 0.71f), X(0.262f, 2.08f, 0.77f), X(0.25f, 2.2f, 0.88f) };
            Creature.Tube(bits, beam, new[] { 0.021f, 0.018f, 0.0165f, 0.0145f, 0.011f, 0.003f }, t => Color.Lerp(Shapes.Shade(horn, 0.75f), horn, t), 8, true);
            void Tine(Vector3 a, Vector3 m, Vector3 e, float r) => Creature.Tube(bits, new[] { a, m, e }, new[] { r, r * 0.8f, 0.0025f }, t => Color.Lerp(horn, B(230, 214, 186), t), 7);
            Tine(X(0.05f, 1.6f, 0.868f), X(0.06f, 1.66f, 0.97f), X(0.052f, 1.735f, 1.05f), 0.014f); Tine(X(0.095f, 1.7f, 0.797f), X(0.14f, 1.78f, 0.87f), X(0.15f, 1.87f, 0.93f), 0.013f);
            Tine(X(0.18f, 1.85f, 0.722f), X(0.22f, 1.9f, 0.63f), X(0.235f, 1.98f, 0.57f), 0.011f); Tine(X(0.232f, 1.96f, 0.716f), X(0.28f, 2.04f, 0.67f), X(0.305f, 2.13f, 0.65f), 0.01f); Tine(X(0.262f, 2.07f, 0.765f), X(0.31f, 2.14f, 0.79f), X(0.33f, 2.22f, 0.82f), 0.009f);
            c.Detail(bits, skull, false);
        }

        // the harness: a girth behind the forelegs, a collar round the neck's foot, a blanket on the back, a bridle; bells
        var gear = new MeshBuilder(); var bulbs = new Bulbs();
        void Band(float z, float lean, float wide, float outward, Color col)
        {
            foreach (bool edge in new[] { false, true })
                Shapes.Surface(gear, (u, v) => { float a = u * 6.2832f, w = v * 6.2832f; Vector3 p = On(a, z, lean, outward + 0.007f + 0.007f * Mathf.Cos(w)); p.z += Mathf.Sin(w) * wide * (edge ? 0.62f : 0.5f); if (edge) p -= new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.004f; return p; }, 40, 8, (u, v) => edge ? Gold : col, (u, v) => { Vector3 p = On(u * 6.2832f, z, lean, outward + 0.005f); return p; });
        }
        Band(0.17f, 0.03f, 0.055f, 0.016f, Leather); Band(0.47f, -0.14f, 0.06f, 0.026f, Leather);
        for (int i = 0; i < 22; i++) { float a = (i + 0.5f) * 6.2832f / 22f; bulbs.Add(On(a, 0.17f, 0.03f, 0.038f)); if (i % 1 == 0) bulbs.Add(On(a + 0.14f, 0.47f, -0.14f, 0.05f)); }
        for (int i = 0; i < 7; i++) { float a = (-0.5f + (i - 3f) * 0.13f) * Mathf.PI; Vector3 p = On(a, 0.47f, -0.14f, 0.052f) - Vector3.up * 0.012f; Shapes.Ball(gear, p, i == 3 ? 0.036f : 0.024f, Brass, 10, 6); Shapes.Torus(gear, p, Vector3.up, i == 3 ? 0.036f : 0.024f, 0.003f, Shapes.Shade(Brass, 0.55f), 12, 4); }
        Shapes.Surface(gear, (u, v) => { float a = Mathf.Lerp(0.16f, 0.84f, u) * Mathf.PI, z = Mathf.Lerp(-0.2f, 0.12f, v); return On(a, z, 0f, 0.02f + 0.006f * Mathf.Sin(u * 40f) * (Mathf.Abs(u - 0.5f) * 2f)); }, 30, 10, (u, v) => { float e = Mathf.Min(Mathf.Min(u, 1f - u) * 0.75f, Mathf.Min(v, 1f - v) * 0.32f); return e < 0.018f ? White : e < 0.034f ? Gold : Red; }, (u, v) => new Vector3(0f, 0.9f, Mathf.Lerp(-0.2f, 0.12f, v)));
        for (int i = 0; i < 9; i++) { float a = Mathf.Lerp(0.16f, 0.84f, (i + 0.5f) / 9f) * Mathf.PI; foreach (float z in new[] { -0.2f, 0.12f }) bulbs.Add(On(a, z, 0f, 0.034f)); }
        Shapes.Torus(gear, new Vector3(0f, At(Ty, 0.17f) + At(Ry, 0.17f) + 0.052f, 0.2f), Vector3.right, 0.024f, 0.006f, Brass, 14, 6);
        c.Detail(gear, chest, false);
        var bridle = new MeshBuilder();
        Shapes.Surface(bridle, (u, v) => { float a = u * 6.2832f, w = v * 6.2832f; return new Vector3(Mathf.Cos(a) * (0.062f + 0.006f * Mathf.Cos(w)), 1.425f + Mathf.Sin(a) * (0.073f + 0.006f * Mathf.Cos(w)), 1.085f + 0.35f * Mathf.Sin(a) * 0.07f + 0.012f * Mathf.Sin(w)); }, 26, 6, (u, v) => Leather, (u, v) => { float a = u * 6.2832f; return new Vector3(Mathf.Cos(a) * 0.062f, 1.425f + Mathf.Sin(a) * 0.073f, 1.085f + 0.0245f * Mathf.Sin(a)); });
        foreach (float s in new[] { -1f, 1f }) { Creature.Tube(bridle, new[] { new Vector3(s * 0.065f, 1.425f, 1.085f), new Vector3(s * 0.085f, 1.47f, 0.98f), new Vector3(s * 0.085f, 1.53f, 0.86f), new Vector3(s * 0.03f, 1.6f, 0.83f) }, new[] { 0.008f, 0.008f, 0.008f, 0.008f }, t => Leather, 6); Shapes.Ball(bridle, new Vector3(s * 0.068f, 1.425f, 1.085f), 0.013f, Brass, 8, 5); }
        c.Detail(bridle, skull, false);

        Creature.Built built = c.Build(b, root, "Deer Skin " + look, bare, 0.017f, 0.5f, 0.12f);
        Transform ch = Deep1(root, "Chest"), sk = Deep1(root, "Skull"); Vector3 chestAt = c.At(chest), skullAt = c.At(skull);
        var lights = new GameObject("Deer Lights"); lights.transform.SetParent(ch, false); lights.transform.localPosition = -chestAt; lights.AddComponent<MeshFilter>().sharedMesh = b.SaveMesh("Deer Lights " + look, bulbs.ToMesh()); lights.AddComponent<MeshRenderer>().sharedMaterial = tiny;
        foreach (float s in new[] { -1f, 1f }) { string lr = s < 0f ? "L" : "R"; Mark("Hitch " + lr, ch, new Vector3(s * (At(Rx, 0.17f) + 0.035f), 0.93f, 0.17f) - chestAt); Mark("Bit " + lr, sk, new Vector3(s * 0.072f, 1.425f, 1.085f) - skullAt); }
        Mark("Ring", ch, new Vector3(0f, At(Ty, 0.17f) + At(Ry, 0.17f) + 0.075f, 0.2f) - chestAt);
        if (look == 0)
        {
            var nose = new MeshBuilder(); Vector3 at = new Vector3(0f, 1.403f, 1.222f);
            for (int i = 0; i < 12; i++) for (int j = 0; j < 8; j++) { Vector3 P(int x, int y) { float a = x * 6.2832f / 12f, e = y * Mathf.PI / 8f; return at + new Vector3(Mathf.Sin(e) * Mathf.Cos(a) * 0.036f, Mathf.Cos(e) * 0.033f, Mathf.Sin(e) * Mathf.Sin(a) * 0.034f); } var uv = new Vector2(1f, 0.2f); var red = new Color(1f, 0.07f, 0.04f); nose.QuadUV(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1), uv, uv, uv, uv, red, red, red, red); }
            var n = Thing("Nose", sk, nose.ToMesh(), glow, -skullAt); var halo = new Bulbs(); halo.Add(at, new Color(1f, 0.1f, 0.05f)); Thing("Nose Light", n.transform, halo.ToMesh(), b.ShaderMaterial("BWM/TinyLight", "Nose Light", m => { m.SetFloat("_Size", 0.03f); m.SetFloat("_Halo", 0.42f); m.SetFloat("_MinSize", 0.0022f); m.SetFloat("_Glow", 4f); m.SetFloat("_HaloGlow", 0.6f); m.SetFloat("_Twinkle", 0.2f); }));
        }
        Debug.Log("[BWM] reindeer " + look + ": " + built.vertices + " vertices, " + bulbs.Count + " lights");
    }

    // ---- the sleigh ----
    const float HalfLong = 1.5f, HalfWide = 0.68f, Round = 2.8f, Low = 0.36f;
    static float RimY(float z) => z > 0f ? Mathf.Lerp(0.95f, 1.15f, S01(0.3f, 1.45f, z)) : Mathf.Lerp(0.95f, 1.36f, S01(-0.15f, -1.25f, z));
    static float Swell(float v) => 0.72f + 0.28f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(v) * Mathf.PI * 0.5f), 0.9f);
    static Vector3 Tub(float a, float v, float grow) { Vector2 p = Shapes.Super(a, Round); float s = Swell(v); Vector3 q = new Vector3(p.x * (HalfWide * s + grow), 0f, p.y * (HalfLong * s + grow)); q.y = Mathf.Lerp(Low, RimY(q.z), v); return q; }
    // on the tub's side at (z, y), 'grow' out from it
    static Vector3 Side(float side, float z, float y, float grow) { float v = (y - Low) / (RimY(z) - Low), s = Swell(v); return new Vector3(side * (s * HalfWide * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(z) / (s * HalfLong), Round)), 1f / Round) + grow), y, z); }

    void Sleigh(Transform team)
    {
        var sleigh = new GameObject("Sleigh"); sleigh.transform.SetParent(team, false); var mb = new MeshBuilder(); var bulbs = new Bulbs(); var lamps = new MeshBuilder(); var random = new System.Random(1225); float R(float a, float c) => a + (c - a) * (float)random.NextDouble();
        // the tub, outside and in, its floor and its bottom
        Shapes.Surface(mb, (u, v) => Tub(u * 6.2832f, v, 0f), 72, 14, (u, v) => v < 0.07f || Mathf.Abs(v - 0.8f) < 0.02f ? Gold : Color.Lerp(Deep, Red, S01(0.05f, 0.6f, v)), (u, v) => { Vector3 p = Tub(u * 6.2832f, v, 0f); return new Vector3(0f, p.y, p.z * 0.6f); });
        Shapes.Surface(mb, (u, v) => Tub(u * 6.2832f, v, -0.035f), 72, 10, (u, v) => Color.Lerp(Deep, B(70, 8, 14), 1f - v), (u, v) => { Vector3 p = Tub(u * 6.2832f, v, -0.035f); return new Vector3(p.x * 3f, p.y, p.z * 3f); });
        Shapes.Surface(mb, (u, v) => { Vector3 p = Tub(u * 6.2832f, 0.08f, -0.035f); return new Vector3(p.x * v, 0.44f, p.z * v); }, 40, 3, (u, v) => B(86, 52, 30), (u, v) => new Vector3(0f, -5f, 0f));
        Shapes.Surface(mb, (u, v) => { Vector3 p = Tub(u * 6.2832f, 0f, 0f); return new Vector3(p.x * v, Low, p.z * v); }, 40, 3, (u, v) => Deep, (u, v) => new Vector3(0f, 5f, 0f));
        Vector3[] Ring(float v, float grow, float up) { var p = new Vector3[73]; for (int i = 0; i <= 72; i++) p[i] = Tub(i / 72f * 6.2832f, v, grow) + Vector3.up * up; return p; }
        float[] Same(int n, float r) { var f = new float[n]; for (int i = 0; i < n; i++) f[i] = r; return f; }
        Creature.Tube(mb, Ring(1f, -0.017f, 0f), Same(73, 0.03f), t => Gold, 10); Creature.Tube(mb, Ring(0.8f, 0.004f, 0f), Same(73, 0.012f), t => Gold, 6); Creature.Tube(mb, Ring(0.05f, 0.004f, 0f), Same(73, 0.016f), t => Gold, 6);
        // scrolls of gold on its sides
        foreach (float s in new[] { -1f, 1f })
            foreach ((float z, float y, float r, float turn) in new[] { (-0.78f, 0.83f, 0.19f, 1f), (0.62f, 0.74f, 0.15f, -1f) })
            {
                var p = new List<Vector3>(); var w = new List<float>();
                for (int i = 0; i <= 34; i++) { float t = i / 34f, a = t * 9.2f * turn + (turn > 0f ? 0f : 3.1416f), q = r * (1f - 0.8f * t); p.Add(Side(s, z + Mathf.Cos(a) * q, y + Mathf.Sin(a) * q * 0.9f, 0.006f)); w.Add(0.015f * (1f - 0.5f * t)); }
                Creature.Tube(mb, p.ToArray(), w.ToArray(), t => Gold, 6); Shapes.Ball(mb, p[p.Count - 1], 0.024f, Gold, 8, 5);
                var tail = new List<Vector3>(); var tw = new List<float>(); float x0 = z + r * (turn > 0f ? 1f : -1f); for (int i = 0; i <= 16; i++) { float t = i / 16f; tail.Add(Side(s, Mathf.Lerp(x0, x0 + turn * 0.55f, t), y - 0.12f * Mathf.Sin(t * 3.1416f) + 0.04f * t, 0.006f)); tw.Add(0.014f * (1f - 0.75f * t)); }
                Creature.Tube(mb, tail.ToArray(), tw.ToArray(), t => Gold, 6);
                bulbs.Along(p, 0.11f, new Vector3(s * 0.02f, 0f, 0f));
            }
        // the dash, curled over forward
        Vector3 Dash(float x, float t, float off) { float a = Mathf.Lerp(-1.85f, 4.3f, t), r = Mathf.Lerp(0.34f, 0.07f, Mathf.Pow(t, 0.8f)) + off; return new Vector3(x * Mathf.Lerp(0.5f, 0.4f, t), 1.36f + Mathf.Sin(a) * r, 1.4f + Mathf.Cos(a) * r); }
        Vector3 DashMid(float t) => new Vector3(0f, 1.36f, 1.4f);
        Shapes.Surface(mb, (u, v) => Dash(u * 2f - 1f, v, 0.014f), 8, 40, (u, v) => Red, (u, v) => DashMid(v)); Shapes.Surface(mb, (u, v) => Dash(u * 2f - 1f, v, -0.014f), 8, 40, (u, v) => Deep, (u, v) => DashMid(v), true);
        foreach (float s in new[] { -1f, 1f }) { var p = new Vector3[49]; for (int i = 0; i <= 48; i++) p[i] = Dash(s, i / 48f, 0f); Creature.Tube(mb, p, Same(49, 0.022f), t => Gold, 8, true); bulbs.Along(p, 0.1f, new Vector3(s * 0.026f, 0f, 0f)); }

        // the runners, turned up behind and curled in front, on three bowed struts a side
        foreach (float s in new[] { -1f, 1f })
        {
            var p = new List<Vector3> { new Vector3(s * 0.54f, 0.2f, -1.95f), new Vector3(s * 0.54f, 0.1f, -1.82f), new Vector3(s * 0.54f, 0.05f, -1.62f) }; for (float z = -1.4f; z < 1.45f; z += 0.2f) p.Add(new Vector3(s * 0.54f, 0.035f, z));
            for (int i = 0; i <= 30; i++) { float t = i / 30f, a = Mathf.Lerp(-1.5708f, 4.6f, t), r = Mathf.Lerp(0.46f, 0.1f, Mathf.Pow(t, 0.75f)); p.Add(new Vector3(s * 0.54f, 0.495f + Mathf.Sin(a) * r, 1.5f + Mathf.Cos(a) * r)); }
            Creature.Tube(mb, p.ToArray(), Same(p.Count, 0.032f), t => Gold, 9, true); Shapes.Ball(mb, p[p.Count - 1], 0.05f, Gold, 10, 6); bulbs.Along(p, 0.15f, new Vector3(s * 0.034f, 0.01f, 0f));
            foreach (float z in new[] { -1.02f, 0f, 0.98f }) Creature.Tube(mb, new[] { new Vector3(s * 0.54f, 0.05f, z), new Vector3(s * 0.6f, 0.16f, z), new Vector3(s * 0.54f, 0.27f, z), new Vector3(s * 0.4f, 0.36f, z) }, new[] { 0.026f, 0.023f, 0.022f, 0.028f }, t => Gold, 8);
        }
        foreach (float z in new[] { -1.02f, 0f, 0.98f }) Shapes.Cyl(mb, new Vector3(-0.54f, 0.2f, z), new Vector3(0.54f, 0.2f, z), 0.018f, 0.018f, Gold, 8);

        // the seat and its back, buttoned
        Shapes.BevelFoot(mb, new Vector3(0f, 0.44f, -0.2f), new Vector3(1.1f, 0.3f, 0.56f), 0.03f, Deep); Shapes.BevelFoot(mb, new Vector3(0f, 0.73f, -0.18f), new Vector3(1.08f, 0.13f, 0.56f), 0.05f, Green);
        Quaternion back = Quaternion.Euler(-9f, 0f, 0f); Shapes.Bevel(mb, new Vector3(0f, 1.14f, -0.54f), new Vector3(1.12f, 0.72f, 0.08f), 0.03f, Deep, back); Shapes.Bevel(mb, new Vector3(0f, 1.15f, -0.48f), new Vector3(1.0f, 0.58f, 0.08f), 0.035f, Green, back);
        for (int i = 0; i < 5; i++) for (int j = 0; j < 2; j++) Shapes.Ball(mb, new Vector3(0f, 1.15f, -0.48f) + back * new Vector3((i - 2f + (j == 0 ? 0f : 0f)) * 0.2f, j * 0.24f - 0.12f, 0.045f), 0.014f, Gold, 6, 4);

        // the sack behind it, full to the top
        {
            Vector3 foot = new Vector3(0f, 0.44f, -0.96f); float Wide(float t) => t < 0.55f ? Mathf.Lerp(0.3f, 0.47f, Mathf.Sin(t / 0.55f * 1.5708f)) : t < 0.86f ? Mathf.Lerp(0.47f, 0.3f, S01(0.55f, 0.86f, t)) : Mathf.Lerp(0.3f, 0.4f, S01(0.86f, 1f, t)); Color cloth = B(150, 104, 60);
            Shapes.Surface(mb, (u, v) => { float a = u * 6.2832f, f = 1f + 0.035f * Mathf.Sin(a * 9f + v * 3f) * S01(0.3f, 0.85f, v) + 0.02f * Mathf.Sin(a * 5f + v * 9f); return foot + new Vector3(Mathf.Cos(a) * Wide(v) * f * 0.98f, v * 1.22f, Mathf.Sin(a) * Wide(v) * f * 0.64f); }, 48, 18, (u, v) => Shapes.Shade(cloth, 0.8f + 0.25f * Mathf.Sin(u * 56.5f + v * 3f) * 0.3f + 0.2f * v), (u, v) => foot + Vector3.up * v * 1.22f);
            Shapes.Surface(mb, (u, v) => { float a = u * 6.2832f; return foot + new Vector3(Mathf.Cos(a) * 0.36f * v, 1.12f + 0.06f * v, Mathf.Sin(a) * 0.24f * v); }, 24, 3, (u, v) => B(70, 46, 28), (u, v) => foot - Vector3.up * 5f);
            Creature.Tube(mb, Cord(foot + Vector3.up * 1.03f, 0.315f, 0.215f), Same(27, 0.018f), t => Gold, 7);
            Color[] paper = { Green, Red, B(38, 78, 160), Gold, B(150, 50, 120), White }; Vector3 top = foot + Vector3.up * 1.05f;
            (float x, float y, float z, float s, float yaw)[] gifts = { (-0.2f, 0.05f, 0.03f, 0.27f, 12f), (0.17f, 0.04f, 0.02f, 0.28f, 78f), (0.0f, 0.02f, -0.1f, 0.24f, 5f), (-0.03f, 0.3f, 0.02f, 0.22f, 40f), (0.2f, 0.31f, -0.04f, 0.15f, 15f) };
            for (int i = 0; i < gifts.Length; i++) TheTreePuzzle.Present(mb, top + new Vector3(gifts[i].x, gifts[i].y, gifts[i].z), new Vector3(gifts[i].s, gifts[i].s * R(0.75f, 1f), gifts[i].s * R(0.8f, 1f)), paper[i % paper.Length], i % 2 == 0 ? Gold : White, gifts[i].yaw, true);
            foreach ((float x, float lean) in new[] { (-0.33f, -14f), (0.34f, 16f) })
            {
                Vector3 f = top + new Vector3(x, -0.1f, 0.08f); Quaternion q = Quaternion.Euler(0f, 0f, -lean); var p = new List<Vector3>(); for (int i = 0; i <= 8; i++) p.Add(f + q * (Vector3.up * i * 0.06f)); for (int i = 1; i <= 12; i++) { float a = i / 12f * 3.4f; p.Add(f + q * new Vector3(Mathf.Sign(-x) * 0.07f * (1f - Mathf.Cos(a)), 0.48f + Mathf.Sin(a) * 0.07f, 0f)); }
                Creature.Tube(mb, p.ToArray(), Same(p.Count, 0.02f), t => Mathf.Repeat(t * 9f, 1f) < 0.5f ? Red : White, 8, true);
            }
            {      // a bear, looking out
                Vector3 h = top + new Vector3(-0.24f, 0.33f, 0.16f); Color fur = B(168, 112, 62), muzzle = B(222, 190, 148); Creature.Ellipsoid(mb, h - Vector3.up * 0.14f, new Vector3(0.09f, 0.1f, 0.08f), Quaternion.identity, u => fur, 14, 10); Creature.Ellipsoid(mb, h, new Vector3(0.082f, 0.076f, 0.074f), Quaternion.identity, u => fur, 16, 10);
                foreach (float s in new[] { -1f, 1f }) { Creature.Ellipsoid(mb, h + new Vector3(s * 0.062f, 0.062f, 0f), new Vector3(0.028f, 0.028f, 0.015f), Quaternion.identity, u => u.z > 0.5f ? muzzle : fur, 10, 6); Shapes.Ball(mb, h + new Vector3(s * 0.03f, 0.015f, 0.068f), 0.0095f, Black, 6, 4); Creature.Ellipsoid(mb, h + new Vector3(s * 0.1f, -0.14f, 0.03f), new Vector3(0.032f, 0.065f, 0.035f), Quaternion.Euler(-30f, 0f, s * 30f), u => fur, 10, 6); }
                Creature.Ellipsoid(mb, h + new Vector3(0f, -0.018f, 0.062f), new Vector3(0.034f, 0.026f, 0.026f), Quaternion.identity, u => u.z > 0.8f && u.y > 0f ? Black : muzzle, 12, 8); Shapes.Torus(mb, h - Vector3.up * 0.072f, Vector3.up, 0.052f, 0.014f, Red, 16, 6);
            }
        }

        // a garland of fir round the rim, bows on it, and lights all the way
        var rim = Ring(1f, 0.03f, -0.02f); var rope = new List<Vector3>(); foreach (Vector3 p in rim) rope.Add(p - Vector3.up * 0.035f * Mathf.Abs(Mathf.Sin(rope.Count / 72f * Mathf.PI * 14f)));
        Creature.Tube(mb, rope.ToArray(), Same(rope.Count, 0.026f), t => Shapes.Shade(Green, 0.7f), 7);
        for (int i = 0; i < 1250; i++) { float t = i / 1250f * 72f; int k = Mathf.Min(71, (int)t); Vector3 p = Vector3.Lerp(rope[k], rope[k + 1], t - k), d = (rope[k + 1] - rope[k]).normalized, o = Quaternion.AngleAxis(R(0f, 360f), d) * Vector3.Cross(d, Vector3.up).normalized; Vector3 tip = p + (o + d * R(-0.2f, 0.9f)).normalized * R(0.05f, 0.085f), w = Vector3.Cross(d, o) * 0.006f; Color c = Shapes.Shade(Green, R(0.75f, 1.5f)); mb.Tri(p - w, p + w, tip, c); mb.Tri(p + w, p - w, tip, c); }
        bulbs.Along(rope, 0.105f, Vector3.up * 0.012f);
        for (int i = 0; i < 7; i++) { int k = 5 + i * 10; Vector3 p = rope[k], o = new Vector3(p.x, 0f, p.z * 0.3f).normalized; Quaternion q = Quaternion.LookRotation(o, Vector3.up); foreach (float s in new[] { -1f, 1f }) { Creature.Ellipsoid(mb, p + q * new Vector3(s * 0.045f, 0.012f, 0.05f), new Vector3(0.045f, 0.028f, 0.018f), q * Quaternion.Euler(0f, 0f, s * 18f), u => Red, 10, 6); Creature.Tube(mb, new[] { p + q * new Vector3(0f, 0f, 0.055f), p + q * new Vector3(s * 0.03f, -0.07f, 0.055f), p + q * new Vector3(s * 0.045f, -0.14f, 0.045f) }, new[] { 0.012f, 0.016f, 0.012f }, t => Red, 5); } Shapes.Ball(mb, p + q * new Vector3(0f, 0.005f, 0.06f), 0.018f, Gold, 8, 5); }

        // two lanterns on the dash's corners
        foreach (float s in new[] { -1f, 1f })
        {
            Vector3 f = new Vector3(s * 0.57f, 1.08f, 1.02f); Shapes.Cyl(mb, f, f + Vector3.up * 0.3f, 0.014f, 0.014f, Gold, 8); Vector3 l = f + Vector3.up * 0.3f; Shapes.Cyl(mb, l, l + Vector3.up * 0.02f, 0.062f, 0.062f, Gold, 12); Shapes.Cyl(mb, l + Vector3.up * 0.16f, l + Vector3.up * 0.22f, 0.07f, 0.012f, Gold, 12); Shapes.Ball(mb, l + Vector3.up * 0.235f, 0.014f, Gold, 8, 5);
            for (int k = 0; k < 4; k++) { float a = k * 1.5708f + 0.7854f; Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.054f; Shapes.Cyl(mb, l + o + Vector3.up * 0.02f, l + o + Vector3.up * 0.16f, 0.005f, 0.005f, Gold, 5); }
            Kit.AddGlow(lamps, l + Vector3.up * 0.09f, new Vector3(0.062f, 0.12f, 0.062f), 0f, new Color(1f, 0.76f, 0.38f), s * 0.3f + 0.5f);
        }
        Thing("Sleigh Body", sleigh.transform, mb.ToMesh(), bare); Thing("Sleigh Lamps", sleigh.transform, lamps.ToMesh(), glow); Thing("Sleigh Bulbs", sleigh.transform, bulbs.ToMesh(), tiny);
        foreach (float s in new[] { -1f, 1f }) { string lr = s < 0f ? "L" : "R"; Mark("Hook " + lr, sleigh.transform, new Vector3(s * 0.54f, 0.62f, 1.9f)); Mark("Inner " + lr, sleigh.transform, new Vector3(s * 0.2f, 0.62f, 1.5f)); Mark("Rein " + lr, sleigh.transform, new Vector3(s * 0.17f, 1.2f, 0.28f)); }
        Mark("Santa Seat", sleigh.transform, new Vector3(0f, 0.86f, -0.16f));
        Debug.Log("[BWM] the sleigh: " + mb.VertexCount / 1000 + "k vertices, " + bulbs.Count + " lights");
    }

    // ---- straps between the team and the sleigh: skinned, each point between the two places its strap joins ----
    void Straps(Transform team)
    {
        var nodes = new List<Transform>(); var index = new Dictionary<string, int>();
        int Node(string whose, string where)
        {
            string key = whose + "|" + where; if (index.TryGetValue(key, out int n)) return n;
            Transform at = Deep1(team.Find(whose), where); if (at == null) throw new Exception("no " + where + " on " + whose);
            Transform t = Mark("Rope " + nodes.Count + "|" + key, team, team.InverseTransformPoint(at.position)); index[key] = nodes.Count; nodes.Add(t); return nodes.Count - 1;
        }
        var v = new List<Vector3>(); var nrm = new List<Vector3>(); var col = new List<Color>(); var tri = new List<int>(); var w = new List<BoneWeight>(); var bulbs = new Bulbs();
        void Strap(int a, int c, float sag, float r, Color colour, float every)
        {
            const int along = 12, round = 6; Vector3 A = nodes[a].localPosition, C = nodes[c].localPosition; Vector3 P(float f) => Vector3.Lerp(A, C, f) - Vector3.up * (sag * 4f * f * (1f - f)); int s0 = v.Count;
            for (int i = 0; i <= along; i++)
            {
                float f = i / (float)along; Vector3 t = (P(Mathf.Min(1f, f + 0.01f)) - P(Mathf.Max(0f, f - 0.01f))).normalized, s = Vector3.Cross(Vector3.up, t).normalized, u = Vector3.Cross(t, s);
                for (int k = 0; k < round; k++) { float g = k * 6.2832f / round; Vector3 o = s * Mathf.Cos(g) * 0.55f + u * Mathf.Sin(g); v.Add(P(f) + o * r); nrm.Add(o.normalized); col.Add(colour); w.Add(Creature.Blend2(a, c, f)); }
            }
            for (int i = 0; i < along; i++) for (int k = 0; k < round; k++) { int p = s0 + i * round + k, q = s0 + i * round + (k + 1) % round; tri.AddRange(new[] { p, q, p + round, q, q + round, p + round }); }
            if (every > 0f) { int n = Mathf.Max(1, Mathf.RoundToInt((C - A).magnitude / every)); for (int i = 0; i < n; i++) { float f = (i + 0.5f) / n; bulbs.Add(P(f) - Vector3.up * (r + 0.012f), null, Creature.Blend2(a, c, f)); } }
        }
        const float Every = 0.145f;
        // the traces: down both sides of the team, and down the middle of it; Rudolph's go to the first pair's outer sides
        foreach (float s in new[] { -1f, 1f })
        {
            string outer = s < 0f ? "Hitch L" : "Hitch R", inner = s < 0f ? "Hitch R" : "Hitch L"; int Col(int row) => 1 + row * 2 + (s < 0f ? 0 : 1);
            Strap(Node("Deer 0", outer), Node("Deer " + Col(0), outer), 0.13f, 0.013f, Leather, Every);
            for (int row = 0; row < 3; row++) { Strap(Node("Deer " + Col(row), outer), Node("Deer " + Col(row + 1), outer), 0.12f, 0.013f, Leather, Every); Strap(Node("Deer " + Col(row), inner), Node("Deer " + Col(row + 1), inner), 0.12f, 0.013f, Leather, Every); }
            Strap(Node("Deer " + Col(3), outer), Node("Sleigh", s < 0f ? "Hook L" : "Hook R"), 0.1f, 0.013f, Leather, Every); Strap(Node("Deer " + Col(3), inner), Node("Sleigh", s < 0f ? "Inner L" : "Inner R"), 0.1f, 0.013f, Leather, Every);
            // the reins: from his hand over every back in the row to Rudolph's bit
            int last = Node("Sleigh", s < 0f ? "Rein L" : "Rein R"); for (int row = 3; row >= 0; row--) { int next = Node("Deer " + Col(row), "Ring"); Strap(last, next, row == 3 ? 0.16f : 0.1f, 0.009f, B(92, 58, 34), 0.24f); last = next; }
            Strap(last, Node("Deer 0", s < 0f ? "Bit L" : "Bit R"), 0.1f, 0.009f, B(92, 58, 34), 0.24f);
        }
        for (int row = 0; row < 4; row++) Strap(Node("Deer " + (1 + row * 2), "Hitch R"), Node("Deer " + (2 + row * 2), "Hitch L"), 0.1f, 0.015f, Leather, 0.12f);      // a strap between the two of a pair

        var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetNormals(nrm); mesh.SetColors(col); mesh.SetTriangles(tri, 0); mesh.boneWeights = w.ToArray(); Mesh lights = bulbs.ToMesh(); lights.boneWeights = bulbs.w.ToArray();
        foreach ((string name, Mesh m, Material mat) in new[] { ("Straps", mesh, bare), ("Strap Lights", lights, tiny) })
        {
            var go = new GameObject(name); go.transform.SetParent(team, false); var binds = new Matrix4x4[nodes.Count]; for (int i = 0; i < binds.Length; i++) binds[i] = nodes[i].worldToLocalMatrix * go.transform.localToWorldMatrix; m.bindposes = binds;
            var smr = go.AddComponent<SkinnedMeshRenderer>(); smr.sharedMesh = b.SaveMesh(name, m); smr.bones = nodes.ToArray(); smr.rootBone = go.transform; smr.sharedMaterial = mat; smr.localBounds = new Bounds(new Vector3(0f, 1f, 7f), new Vector3(16f, 12f, 30f));
        }
        Debug.Log("[BWM] straps: " + nodes.Count + " places, " + v.Count / 1000 + "k vertices, " + bulbs.Count + " lights");
    }

    // ---- what Santa wears, about the middles of the player model's parts (read in the game: the bottom's ball 0.225 m in radius, the torso's 0.126, the head's about 0.16) ----
    const float HeadR = 0.16f;
    void Dress(Transform team)
    {
        var dress = new GameObject("Santa Dress"); dress.transform.SetParent(team, false);
        // the hat, about the head's middle: a fur band round the brow, the cone falling back and to the left
        {
            var mb = new MeshBuilder(); Quaternion lean = Quaternion.Euler(-12f, 0f, 5f); Vector3 at = new Vector3(0f, 0.095f, -0.012f);
            Vector3[] way = { new Vector3(0f, 0f, 0f), new Vector3(0f, 0.085f, -0.012f), new Vector3(-0.012f, 0.16f, -0.04f), new Vector3(-0.05f, 0.205f, -0.09f), new Vector3(-0.105f, 0.195f, -0.135f), new Vector3(-0.15f, 0.14f, -0.16f), new Vector3(-0.165f, 0.08f, -0.168f) }; float[] wide = { 0.145f, 0.128f, 0.098f, 0.066f, 0.043f, 0.026f, 0.014f };
            var fine = new List<Vector3>(); var fr = new List<float>(); for (int i = 0; i < way.Length - 1; i++) for (int k = 0; k < 4; k++) { float t = k / 4f; Vector3 p0 = way[Mathf.Max(0, i - 1)], p1 = way[i], p2 = way[i + 1], p3 = way[Mathf.Min(way.Length - 1, i + 2)]; fine.Add(at + lean * (0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t))); fr.Add(Mathf.Lerp(wide[i], wide[i + 1], t)); }
            fine.Add(at + lean * way[6]); fr.Add(wide[6]);
            Creature.Tube(mb, fine.ToArray(), fr.ToArray(), t => Shapes.Shade(Red, 1.05f - 0.2f * t), 22); Creature.Ellipsoid(mb, at + lean * (way[6] + new Vector3(-0.005f, -0.03f, -0.005f)), Vector3.one * 0.047f, Quaternion.identity, u => White, 16, 10);
            Fur(mb, at + lean * new Vector3(0f, -0.004f, 0f), lean, 0.138f, 0.036f);
            Thing("Santa Hat", dress.transform, mb.ToMesh(), bare, new Vector3(0f, 1.69f, -0.16f));
        }
        // the beard, about the head's middle, +z the way he looks: locks hanging from cheek to cheek, a moustache under the nose
        {
            var mb = new MeshBuilder(); var random = new System.Random(5); float R(float a, float c) => a + (c - a) * (float)random.NextDouble();
            for (int layer = 0; layer < 3; layer++)
                for (int i = 0; i < 13; i++)
                {
                    float a = (i / 12f - 0.5f) * 2.5f * (1f - 0.1f * layer), l = (0.2f - 0.1f * Mathf.Abs(a) / 1.25f) * (0.72f + 0.22f * layer) * R(0.9f, 1.1f), y = -0.035f - 0.038f * layer - 0.02f * Mathf.Cos(a); Vector3 d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); float s = Mathf.Sqrt(Mathf.Max(0.0001f, HeadR * HeadR - y * y));
                    Vector3 root = d * (s + 0.004f) + Vector3.up * y, mid = d * (s + 0.032f - 0.01f * layer) + Vector3.up * (y - l * 0.5f), tip = d * (s * 0.8f + 0.012f) * 0.86f + new Vector3(R(-0.01f, 0.01f), y - l, 0.02f);
                    Creature.Tube(mb, new[] { root, Vector3.Lerp(root, mid, 0.5f) + d * 0.012f, mid, Vector3.Lerp(mid, tip, 0.55f) + d * 0.006f, tip }, new[] { 0.026f, 0.033f, 0.031f, 0.02f, 0.003f }, t => Shapes.Shade(White, 1.02f - 0.13f * t - 0.03f * layer), 9, true);
                }
            foreach (float s in new[] { -1f, 1f }) Creature.Tube(mb, new[] { new Vector3(s * 0.004f, -0.034f, 0.168f), new Vector3(s * 0.04f, -0.04f, 0.172f), new Vector3(s * 0.08f, -0.056f, 0.152f), new Vector3(s * 0.112f, -0.045f, 0.126f), new Vector3(s * 0.128f, -0.022f, 0.108f) }, new[] { 0.02f, 0.026f, 0.021f, 0.013f, 0.003f }, t => White, 10, true);
            foreach (float s in new[] { -1f, 1f }) Creature.Tube(mb, new[] { new Vector3(s * 0.035f, 0.072f, 0.146f), new Vector3(s * 0.07f, 0.086f, 0.126f), new Vector3(s * 0.1f, 0.078f, 0.1f) }, new[] { 0.01f, 0.014f, 0.005f }, t => White, 8, true);      // (and his eyebrows)
            Thing("Santa Beard", dress.transform, mb.ToMesh(), bare, new Vector3(0f, 1.69f, -0.16f));
        }
        // the belt, about the bottom ball's middle; the coat's fur hem and front; buttons and collar about the torso's
        {
            var mb = new MeshBuilder(); const float r = 0.225f;
            Shapes.Surface(mb, (u, v) => { float a = u * 6.2832f, y = Mathf.Lerp(0.012f, 0.072f, v), q = Mathf.Sqrt(r * r - y * y) + 0.007f; return new Vector3(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q); }, 44, 3, (u, v) => Black, (u, v) => new Vector3(0f, 0.04f, 0f));
            foreach (float y in new[] { 0.012f, 0.072f }) Shapes.Torus(mb, new Vector3(0f, y, 0f), Vector3.up, Mathf.Sqrt(r * r - y * y) + 0.004f, 0.005f, Black, 44, 5);
            Quaternion q0 = Quaternion.Euler(-11f, 0f, 0f); foreach (float s in new[] { -1f, 1f }) { Shapes.Bevel(mb, new Vector3(0f, 0.043f, 0.234f) + q0 * new Vector3(s * 0.038f, 0f, 0f), new Vector3(0.014f, 0.086f, 0.014f), 0.004f, Gold, q0); Shapes.Bevel(mb, new Vector3(0f, 0.043f, 0.234f) + q0 * new Vector3(0f, s * 0.037f, 0f), new Vector3(0.09f, 0.014f, 0.014f), 0.004f, Gold, q0); } Shapes.Bevel(mb, new Vector3(0.008f, 0.043f, 0.237f), new Vector3(0.05f, 0.01f, 0.01f), 0.003f, Gold, q0);
            for (int i = 0; i < 9; i++) { float a = Mathf.Lerp(0.42f, 1.3f, i / 8f), k = r + 0.003f; Creature.Ellipsoid(mb, new Vector3(0f, Mathf.Sin(a) * k, Mathf.Cos(a) * k), new Vector3(0.026f, 0.02f, 0.016f), Quaternion.Euler(-a * Mathf.Rad2Deg, 0f, 0f), u => White, 10, 6); }
            for (int i = 0; i < 8; i++) { float a = Mathf.Lerp(0.02f, -0.75f, i / 7f), k = r + 0.003f; Creature.Ellipsoid(mb, new Vector3(0f, Mathf.Sin(a) * k, Mathf.Cos(a) * k), new Vector3(0.026f, 0.02f, 0.016f), Quaternion.Euler(-a * Mathf.Rad2Deg, 0f, 0f), u => White, 10, 6); }
            Fur(mb, new Vector3(0f, -0.135f, 0f), Quaternion.identity, 0.186f, 0.03f);
            Thing("Santa Belt", dress.transform, mb.ToMesh(), bare, new Vector3(0f, 1.06f, -0.16f));
        }
        {
            var mb = new MeshBuilder(); const float r = 0.126f; Fur(mb, new Vector3(0f, 0.088f, 0.004f), Quaternion.Euler(6f, 0f, 0f), 0.088f, 0.031f);
            for (int i = 0; i < 3; i++) { float a = (i - 1f) * 0.46f + 0.02f; Shapes.Ball(mb, new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a)) * (r + 0.004f), 0.014f, Gold, 8, 5); }
            Thing("Santa Collar", dress.transform, mb.ToMesh(), bare, new Vector3(0f, 1.41f, -0.16f));
        }
        foreach (float s in new[] { -1f, 1f }) { var mb = new MeshBuilder(); Fur(mb, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), 0.042f, 0.021f); Thing(s < 0f ? "Santa Cuff L" : "Santa Cuff R", dress.transform, mb.ToMesh(), bare, new Vector3(s * 0.2f, 1.2f, 0.15f)); }      // (about the wrist, the arm along z)
    }
    // a ring of fur: a lumpy tube about 'at', its axis turned by 'q' from upright
    static void Fur(MeshBuilder mb, Vector3 at, Quaternion q, float ring, float thick)
        => Shapes.Surface(mb, (u, v) => { float a = u * 6.2832f, w = v * 6.2832f, k = thick * (1f + 0.15f * Mathf.Sin(a * 11f + 2f * Mathf.Sin(w)) * Mathf.Cos(w * 2f + a * 4f) + 0.08f * Mathf.Sin(a * 23f)); return at + q * (new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (ring + k * Mathf.Cos(w)) + Vector3.up * k * Mathf.Sin(w)); }, 52, 10, (u, v) => White, (u, v) => { float a = u * 6.2832f; return at + q * new Vector3(Mathf.Cos(a) * ring, 0f, Mathf.Sin(a) * ring); });

    // pictures of it all, with balls where Santa's parts will be (only with BWM_CLOSEUPS set; they are taken away again)
    void Previews(GameObject team)
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BWM_CLOSEUPS"))) return;
        var stand = new GameObject("Stand-in"); stand.transform.SetParent(team.transform, false); Vector3 was = team.transform.position; team.transform.position = was + Vector3.up * 400f;
        void Part(Vector3 at, Vector3 size, Color c) { GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere); g.transform.SetParent(stand.transform, false); g.transform.localPosition = at; g.transform.localScale = size; var m = new Material(bare); m.SetColor("_Tint", c); g.GetComponent<Renderer>().sharedMaterial = m; }
        Part(new Vector3(0f, 1.06f, -0.16f), Vector3.one * 0.45f, Red); Part(new Vector3(0f, 1.41f, -0.16f), Vector3.one * 0.252f, Red); Part(new Vector3(0f, 1.69f, -0.16f), Vector3.one * 0.32f, B(226, 160, 128)); Part(new Vector3(0f, 1.69f, 0.0f), Vector3.one * 0.06f, B(220, 90, 80));
        foreach (float s in new[] { -1f, 1f }) { Part(new Vector3(s * 0.14f, 1.715f, -0.09f), Vector3.one * 0.1f, White); Part(new Vector3(s * 0.2f, 1.2f, 0.2f), Vector3.one * 0.13f, White); }
        Vector3 W(float x, float y, float z) => team.transform.TransformPoint(new Vector3(x, y, z));
        Preview.Shot("Santa-side", W(9f, 2.6f, 5f), W(0f, 1.1f, 5f), 62f); Preview.Shot("Santa-front", W(3.4f, 2.5f, 19f), W(0f, 1.1f, 11f), 45f); Preview.Shot("Santa-sleigh", W(3.6f, 2.3f, 3.2f), W(0f, 1.0f, 0f), 45f); Preview.Shot("Santa-back", W(-3f, 2.6f, -3.8f), W(0f, 1.1f, 0f), 45f);
        Preview.Shot("Santa-man", W(0.9f, 1.8f, 1.15f), W(0f, 1.55f, -0.16f), 36f); Preview.Shot("Santa-deer", W(1.9f, 1.7f, 15.6f), W(0f, 1.2f, 14.2f), 45f); Preview.Shot("Santa-deer2", W(-2.6f, 1.4f, 5.6f), W(-0.6f, 1.1f, 3.9f), 45f); Preview.Shot("Santa-top", W(0.5f, 13f, 4f), W(0f, 1f, 6f), 62f);
        team.transform.position = was; UnityEngine.Object.DestroyImmediate(stand);
    }
}
