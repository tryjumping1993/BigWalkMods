// The baby T-rex in the ice island's den (2026-12-17; the user: "a hidden baby (friendly) T-rex with a santa hat and boots on"): knee-high to a dinosaur
// and up to a player's shoulder, round in the belly, big in the head and the eyes, with arms too short for anything. One skinned body (Bwm.Creature) on
// bones winterwalk\BipedRig.cs moves; what it does (it sleeps in its nest, wakes when someone looks in, hops for joy, trots after them about the isle and
// likes to be petted) is winterwalk\IcePuzzles.Rex.cs, by the pack's IceControl script of the kind "rex".
//
// Bones (creature space: +z forward, the ground at y 0 under the hips): "Body" > "Hips" > "Spine" > "Chest" > "Neck 1" > "Neck 2" > "Skull" > "Jaw",
// "Lid L/R", "Hat Tip"; "Tail 1".."Tail 5" from the hips; "Arm L/R" > "Hand L/R" from the chest; "Thigh L/R" > "Shank L/R" > "Foot L/R" from the hips.
using System;
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public sealed partial class IceIslandPuzzle
{
    static float S01(float a, float c, float x) { float t = Mathf.Clamp01((x - a) / (c - a)); return t * t * (3f - 2f * t); }

    void Rex(Material bare)
    {
        Vector2 den = IceIsle.Den; var outward = new Vector3(den.x, 0f, den.y).normalized; Vector3 nest = new Vector3(den.x, CushionHigh - 0.01f, den.y) - outward * 0.75f;
        var rex = new GameObject("Rex"); rex.transform.SetParent(b.Root.transform, false); rex.transform.localPosition = nest; rex.transform.localRotation = Quaternion.LookRotation(outward, Vector3.up);
        Creature.Built built = RexBody(rex.transform, bare);
        Debug.Log("[BWM] the baby T-rex: " + built.vertices + " vertices, " + built.bones.Length + " bones");
        Preview.CloseUps(rex, "Rex");

        Piece link = b.Empty("Rex Control", den.x, den.y, 0f, false); Sdk.Set(b.AddCustomScript(link, "IceControl"), "kind", "rex");
        Voices(b.Root.transform, "Rex", new[] { "Chirp", "Trill", "Roar", "Snore" }, 3f, 70f);
    }

    // sounds on sources that Winter Walk copies and plays (tools\santasound.py makes them)
    internal static void Voices(Transform root, string of, string[] names, float near, float far)
    {
        var store = new GameObject("Ice Sounds"); store.transform.SetParent(root, false);
        foreach (string name in names)
        {
            string path = "Assets/Audio/Santa/" + of + name + ".wav"; var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) throw new Exception(path + " is missing (python tools/santasound.py makes it)");
            var go = new GameObject("Ice Sound " + name); go.transform.SetParent(store.transform, false);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip; source.loop = name == "Bells" || name == "Snore"; source.playOnAwake = false; source.volume = 1f; source.spatialBlend = 1f; source.dopplerLevel = 0f; source.spread = 40f; source.priority = 80;
            source.rolloffMode = AudioRolloffMode.Logarithmic; source.minDistance = near; source.maxDistance = far;
        }
        store.SetActive(false);
    }

    Creature.Built RexBody(Transform root, Material bare)
    {
        Color skin = B(92, 176, 138), belly = B(238, 226, 190), dark = B(44, 112, 92), cheek = B(236, 132, 120), red = B(200, 28, 34), white = B(244, 242, 238), black = B(26, 24, 26), gold = B(226, 182, 70), claw = B(232, 224, 204);
        var c = new Creature(); c.PaintSoft = 0.02f;
        int body = c.Bone("Body", -1, Vector3.zero);
        int hips = c.Bone("Hips", body, new Vector3(0f, 0.5f, -0.03f)), spine = c.Bone("Spine", hips, new Vector3(0f, 0.56f, 0.09f)), chest = c.Bone("Chest", spine, new Vector3(0f, 0.64f, 0.2f));
        int n1 = c.Bone("Neck 1", chest, new Vector3(0f, 0.74f, 0.27f)), n2 = c.Bone("Neck 2", n1, new Vector3(0f, 0.84f, 0.32f)), skull = c.Bone("Skull", n2, new Vector3(0f, 0.93f, 0.36f));
        int jaw = c.Bone("Jaw", skull, new Vector3(0f, 0.9f, 0.4f));
        var tail = new int[5]; Vector3[] tp = { new Vector3(0f, 0.49f, -0.2f), new Vector3(0f, 0.45f, -0.4f), new Vector3(0f, 0.4f, -0.59f), new Vector3(0f, 0.37f, -0.77f), new Vector3(0f, 0.36f, -0.93f) };
        for (int i = 0; i < 5; i++) tail[i] = c.Bone("Tail " + (i + 1), i == 0 ? hips : tail[i - 1], tp[i]);

        // a pale belly and throat, darker bands across the back and the tail, speckles; pink cheeks
        Creature.Paint hide = (p, n, t) =>
        {
            float under = S01(0.12f, -0.5f, n.y) * S01(-0.75f, -0.45f, p.z); if (p.z > 0.1f && p.y < 0.82f) under = Mathf.Max(under, S01(0.25f, 0.7f, n.z));
            Color k = Color.Lerp(skin, belly, under);
            float band = S01(0.35f, 0.75f, Mathf.Sin(p.z * 31f + 1.2f * Mathf.Sin(p.x * 9f)) * 0.5f + 0.5f) * S01(0.15f, 0.65f, n.y) * S01(0.36f, 0.16f, p.z);
            k = Color.Lerp(k, dark, band * 0.8f);
            float spot = S01(0.66f, 0.76f, Creature.Noise(p * 19f, 41)) * S01(-0.1f, 0.5f, n.y) * (1f - under); k = Color.Lerp(k, dark, spot * 0.45f);
            k *= 1f + 0.08f * (Creature.Noise(p * 60f, 42) - 0.5f); k.a = 1f; return k;
        };
        Creature.Paint face = (p, n, t) =>
        {
            Color k = hide(p, n, t); k = Color.Lerp(k, belly, S01(0.62f, 0.5f, (p.y - 0.4f) ) * 0.6f);
            foreach (float s in new[] { -1f, 1f }) { float d = (p - new Vector3(s * 0.128f, 0.925f, 0.49f)).magnitude; k = Color.Lerp(k, cheek, S01(0.062f, 0.012f, d) * 0.8f); if ((p - new Vector3(s * 0.034f, 0.972f, 0.708f)).sqrMagnitude < 0.011f * 0.011f) k = black; }
            k.a = 1f; return k;
        };
        Creature.Paint chin = (p, n, t) => { Color k = Color.Lerp(belly, skin, S01(0.6f, 1f, Mathf.Abs(n.x)) * 0.5f); if (n.y > 0.55f) k = B(206, 92, 92); k.a = 1f; return k; };

        // the trunk: a round belly, narrower at the chest, flowing into the tail
        c.Shape(new[] { new Vector3(0f, 0.47f, -0.14f), new Vector3(0f, 0.49f, -0.02f), new Vector3(0f, 0.53f, 0.09f), new Vector3(0f, 0.61f, 0.19f), new Vector3(0f, 0.69f, 0.25f) },
                new[] { new Vector2(0.14f, 0.135f), new Vector2(0.182f, 0.185f), new Vector2(0.19f, 0.195f), new Vector2(0.152f, 0.16f), new Vector2(0.11f, 0.12f) }, new[] { hips, hips, spine, chest, chest }, 0.05f, hide);
        c.Shape(new[] { new Vector3(0f, 0.68f, 0.23f), new Vector3(0f, 0.78f, 0.29f), new Vector3(0f, 0.88f, 0.35f) }, new[] { new Vector2(0.102f, 0.11f), new Vector2(0.088f, 0.094f), new Vector2(0.09f, 0.092f) }, new[] { chest, n1, n2 }, 0.07f, hide);
        c.Shape(new[] { new Vector3(0f, 0.48f, -0.1f), tp[0], tp[1], tp[2], tp[3], tp[4], new Vector3(0f, 0.37f, -1.06f) },
                new[] { new Vector2(0.14f, 0.135f), new Vector2(0.118f, 0.115f), new Vector2(0.084f, 0.082f), new Vector2(0.058f, 0.056f), new Vector2(0.038f, 0.037f), new Vector2(0.022f, 0.022f), new Vector2(0.01f, 0.01f) },
                new[] { hips, tail[0], tail[1], tail[2], tail[3], tail[4], tail[4] }, 0.08f, hide);
        // the head: too big for it, a short blunt snout, a heavy brow
        c.Shape(new[] { new Vector3(0f, 0.985f, 0.35f), new Vector3(0f, 1.0f, 0.43f), new Vector3(0f, 0.968f, 0.55f), new Vector3(0f, 0.945f, 0.655f) },
                new[] { new Vector2(0.135f, 0.125f), new Vector2(0.145f, 0.125f), new Vector2(0.118f, 0.085f), new Vector2(0.086f, 0.058f) }, new[] { skull, skull, skull, skull }, 0.06f, face);
        foreach (float s in new[] { -1f, 1f }) c.Shape(new[] { new Vector3(s * 0.078f, 1.088f, 0.4f), new Vector3(s * 0.092f, 1.078f, 0.5f) }, new[] { new Vector2(0.03f, 0.022f), new Vector2(0.024f, 0.018f) }, new[] { skull, skull }, 0.03f, (p, n, t) => dark);
        c.Shape(new[] { new Vector3(0f, 0.892f, 0.4f), new Vector3(0f, 0.872f, 0.52f), new Vector3(0f, 0.868f, 0.635f) }, new[] { new Vector2(0.105f, 0.05f), new Vector2(0.092f, 0.04f), new Vector2(0.066f, 0.032f) }, new[] { jaw, jaw, jaw }, 0.022f, chin);
        // a downy tuft down the back of the neck
        c.Shape(new[] { new Vector3(0f, 1.02f, 0.24f), new Vector3(0f, 0.9f, 0.235f), new Vector3(0f, 0.78f, 0.165f) }, new[] { new Vector2(0.02f, 0.03f), new Vector2(0.018f, 0.028f), new Vector2(0.012f, 0.016f) }, new[] { skull, n2, chest }, 0.03f, (p, n, t) => dark);

        foreach (float s in new[] { -1f, 1f })
        {
            string lr = s < 0f ? "L" : "R"; Vector3 X(float x, float y, float z) => new Vector3(x * s, y, z);
            int arm = c.Bone("Arm " + lr, chest, X(0.128f, 0.655f, 0.25f)), hand = c.Bone("Hand " + lr, arm, X(0.165f, 0.575f, 0.3f));
            c.Shape(new[] { X(0.105f, 0.665f, 0.24f), X(0.152f, 0.6f, 0.275f), X(0.166f, 0.572f, 0.31f), X(0.15f, 0.555f, 0.375f) }, new[] { new Vector2(0.042f, 0.042f), new Vector2(0.033f, 0.033f), new Vector2(0.027f, 0.027f), new Vector2(0.025f, 0.022f) }, new[] { arm, arm, hand, hand }, 0.03f, hide);
            foreach (float f in new[] { -1f, 1f }) c.Shape(new[] { X(0.15f + f * 0.014f, 0.554f, 0.385f), X(0.145f + f * 0.02f, 0.53f, 0.42f) }, new[] { new Vector2(0.013f, 0.013f), new Vector2(0.009f, 0.009f) }, new[] { hand, hand }, 0.014f, (p, n, t) => t > 0.65f ? claw : skin);

            int thigh = c.Bone("Thigh " + lr, hips, X(0.13f, 0.48f, 0.0f)), shank = c.Bone("Shank " + lr, thigh, X(0.172f, 0.285f, 0.12f)), foot = c.Bone("Foot " + lr, shank, X(0.16f, 0.12f, -0.015f));
            c.Shape(new[] { X(0.11f, 0.5f, -0.02f), X(0.155f, 0.4f, 0.05f), X(0.172f, 0.295f, 0.112f), X(0.168f, 0.2f, 0.055f), X(0.16f, 0.11f, -0.01f) }, new[] { new Vector2(0.1f, 0.135f), new Vector2(0.09f, 0.112f), new Vector2(0.06f, 0.068f), new Vector2(0.046f, 0.05f), new Vector2(0.042f, 0.042f) }, new[] { thigh, thigh, shank, shank, foot }, 0.05f, hide, Vector3.forward);

            // the boot: a red shaft and a round toe, a black sole and heel, a fur cuff, a gold buckle on a strap
            var boot = new MeshBuilder(); Vector3 a = X(0.16f, 0f, -0.012f);
            Shapes.Cyl(boot, a + Vector3.up * 0.055f, a + Vector3.up * 0.185f, 0.062f, 0.07f, red, 18, false, true);
            Creature.Ellipsoid(boot, a + new Vector3(0f, 0.05f, 0.075f), new Vector3(0.07f, 0.058f, 0.115f), Quaternion.identity, u => Shapes.Shade(red, 0.9f + 0.1f * u.y), 18, 10);
            Creature.Ellipsoid(boot, a + new Vector3(0f, 0.05f, -0.005f), new Vector3(0.064f, 0.052f, 0.066f), Quaternion.identity, u => red, 16, 8);
            Shapes.Surface(boot, (u, v) => { float q = u * 6.2832f, r = v < 0.5f ? v * 2f : 1f, y = v < 0.5f ? 0f : (v - 0.5f) * 2f * 0.026f, cz = Mathf.Sin(q); return a + new Vector3(Mathf.Cos(q) * 0.074f * r, y, 0.045f + cz * (cz > 0f ? 0.152f : 0.122f) * r); }, 22, 4, (u, v) => black, (u, v) => a + new Vector3(0f, 0.012f, 0.045f));
            Shapes.Torus(boot, a + Vector3.up * 0.188f, Vector3.up, 0.066f, 0.026f, white, 20, 8);
            Shapes.Torus(boot, a + new Vector3(0f, 0.098f, 0.012f), new Vector3(0f, 1f, 0.18f), 0.066f, 0.009f, black, 20, 6); Shapes.Bevel(boot, a + new Vector3(0f, 0.094f, 0.083f), new Vector3(0.036f, 0.028f, 0.012f), 0.004f, gold, Quaternion.Euler(-12f, 0f, 0f));
            c.Detail(boot, foot, false);

            // a great dark eye with two lights in it, its lids (the upper on a bone of its own)
            Vector3 eye = X(0.118f, 1.022f, 0.474f), look = new Vector3(s * 0.82f, 0.12f, 0.56f); const float er = 0.05f; Quaternion turn = Quaternion.LookRotation(look.normalized, Vector3.up); var eyes = new MeshBuilder();
            Color iris = B(150, 84, 26);
            Creature.Ellipsoid(eyes, eye, Vector3.one * er, turn, u => u.z > 0.84f ? black : u.z > 0.6f ? Color.Lerp(iris, Shapes.Shade(iris, 0.45f), (u.z - 0.6f) / 0.24f) : B(244, 240, 228), 22, 18);
            Creature.Ellipsoid(eyes, eye + turn * new Vector3(0.3f, 0.36f, 0.82f) * er, Vector3.one * (er * 0.15f), turn, u => Color.white * 1.7f, 8, 6); Creature.Ellipsoid(eyes, eye + turn * new Vector3(-0.26f, -0.22f, 0.9f) * er, Vector3.one * (er * 0.08f), turn, u => Color.white * 1.4f, 6, 4);
            Creature.Ellipsoid(eyes, eye, Vector3.one * (er * 1.13f), turn, u => Color.Lerp(skin, dark, 0.35f), 18, 4, 2.35f, Mathf.PI);
            c.Detail(eyes, skull, false);
            int lid = c.Bone("Lid " + lr, skull, eye, turn); var upper = new MeshBuilder(); Creature.Ellipsoid(upper, eye, Vector3.one * (er * 1.18f), turn, u => Color.Lerp(Color.Lerp(skin, dark, 0.4f), dark, Mathf.Clamp01(u.y)), 18, 6, 0f, 0.86f); c.Detail(upper, lid, false);
            // two milk teeth
            var tooth = new MeshBuilder(); foreach (float z in new[] { 0.6f, 0.655f }) Shapes.Cyl(tooth, X(0.07f - (z - 0.6f) * 0.5f, 0.902f, z), X(0.071f - (z - 0.6f) * 0.5f, 0.88f, z + 0.004f), 0.0085f, 0.001f, white, 6); c.Detail(tooth, skull, false);
        }

        // the hat: its cone falls over to one side, the end on a bone of its own so that it swings
        {
            var at = new Vector3(0.012f, 1.092f, 0.375f); int tip = c.Bone("Hat Tip", skull, at + new Vector3(0.035f, 0.15f, -0.055f));
            Vector3[] way = { at + new Vector3(0f, -0.012f, 0f), at + new Vector3(0.004f, 0.06f, -0.01f), at + new Vector3(0.018f, 0.12f, -0.034f), at + new Vector3(0.052f, 0.158f, -0.078f), at + new Vector3(0.108f, 0.15f, -0.125f), at + new Vector3(0.152f, 0.1f, -0.152f), at + new Vector3(0.168f, 0.052f, -0.16f) };
            float[] wide = { 0.115f, 0.098f, 0.074f, 0.052f, 0.034f, 0.02f, 0.012f }; var fine = new List<Vector3>(); var fr = new List<float>();
            for (int i = 0; i < way.Length - 1; i++) for (int k = 0; k < 4; k++) { float t = k / 4f; Vector3 p0 = way[Mathf.Max(0, i - 1)], p1 = way[i], p2 = way[i + 1], p3 = way[Mathf.Min(way.Length - 1, i + 2)]; fine.Add(0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t)); fr.Add(Mathf.Lerp(wide[i], wide[i + 1], t)); }
            fine.Add(way[way.Length - 1]); fr.Add(wide[wide.Length - 1]);
            var hat = new MeshBuilder(); Creature.Tube(hat, fine.ToArray(), fr.ToArray(), t => Shapes.Shade(red, 1f - 0.18f * t), 18, false); Creature.Ellipsoid(hat, way[6] + new Vector3(0.006f, -0.02f, -0.004f), Vector3.one * 0.04f, Quaternion.identity, u => Shapes.Shade(white, 0.92f + 0.08f * u.y), 14, 10);
            var ws = new List<BoneWeight>(); foreach (Vector3 p in hat.ToMesh().vertices) { float f = S01(0.055f, 0.17f, (p - at).x * 0.6f + (p - at).y * 0.55f - (p - at).z * 0.5f); ws.Add(Creature.Blend2(skull, tip, f)); }
            c.DetailWeighted(hat, ws);
            var fur = new MeshBuilder(); Quaternion lean = Quaternion.Euler(-9f, 0f, -3f);
            Shapes.Surface(fur, (u, v) => { float q = u * 6.2832f, w = v * 6.2832f, r = 0.034f * (1f + 0.14f * Mathf.Sin(q * 9f) * Mathf.Cos(w * 2f + q * 3f)); var d = new Vector3(Mathf.Cos(q), 0f, Mathf.Sin(q)); return at + lean * (d * (0.112f + r * Mathf.Cos(w)) + Vector3.up * (r * Mathf.Sin(w) - 0.006f)); }, 44, 10, (u, v) => white, (u, v) => { float q = u * 6.2832f; return at + lean * new Vector3(Mathf.Cos(q) * 0.112f, -0.006f, Mathf.Sin(q) * 0.112f); });
            c.Detail(fur, skull, false);
        }
        c.Hit("Hit Body", spine, new Vector3(0f, 0.52f, 0.06f), new Vector3(0.5f, 0.6f, 0.7f)); c.Hit("Hit Head", skull, new Vector3(0f, 1.0f, 0.48f), new Vector3(0.4f, 0.42f, 0.5f));
        return c.Build(b, root, "Rex Skin", bare, 0.0135f, 0.36f, 0.1f);
    }
}
