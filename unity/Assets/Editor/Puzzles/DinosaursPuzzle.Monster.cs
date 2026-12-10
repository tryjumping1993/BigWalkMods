// The monster (the user, 2026-12-07: "a gigantic (~40m tall), Godzilla esque creature that roams the winter isle,
// breathing fire, lighting trees aflame, melting snow, and wreaking general havoc ... approach the island from the water
// on the far side of the mountain, and then randomly walk around the island, mostly confined to the lowlands. This
// monster can defeat dinosaurs and damage players similarly to other dinosaurs. He can be defeated, but has significant
// HP and would take a group of players concentrated effort").
//
// Built here, in the Dinosaurs pack, 40 m to the tips of its horns: "Monster" with the parts Winter Walk's DinoDriver
// (DinoDriver.Monster.cs) moves: "Body", "Neck" > "Head" > "Jaw" and "Eyes" (glowing, always), "Plates Glow" (its back
// plates alight, shown while it draws breath and breathes), "Tail 1" > "Tail 2" > "Tail 3", "Leg L/R" > "Shin L/R",
// "Arm L/R". No colliders: a thing set down at a new place every frame shoves players. It waits far under the sea west
// of the mountain until the host brings it in.
// "Monster Store" (switched off) holds what Winter Walk draws with: "Monster Fire", the quad and BWM/Fire material of
// every flame, puff of smoke and ember (MonsterFire.cs, instanced), and "Burnt Tree", a charred trunk a metre tall that
// stands where a tree burnt down (Dresser.Fire.cs).
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public sealed partial class DinosaursPuzzle
{
    public static readonly Vector2 MonsterStart = new Vector2(-2700f, -1450f);      // (DinoDriver.Monster.cs has the same)

    static void Monster(PuzzleBuilder b, Material bare, Material glowMat)
    {
        Color hide = B(66, 92, 80), under = B(150, 150, 112), dark = B(40, 56, 52), bone = B(168, 184, 186), ivory = B(232, 224, 200), mouth = B(120, 24, 22);
        Color ember = new Color(1f, 0.22f, 0.03f), amber = new Color(1f, 0.45f, 0.05f);
        // his Santa suit (the user, 2026-12-08: "put him in a santa costume"): a red coat with white fur at the hem, the
        // cuffs, the collar and down the front, a black belt with a gold buckle, a hat with a bobble, boots, a beard
        Color red = B(176, 26, 30), fur = B(238, 238, 232), boot = B(24, 24, 26), gold = B(212, 170, 58), membrane = B(118, 50, 46);
        void Skin(MeshBuilder mb, Vector3 a, Vector3 p2, Vector3 c, Vector3 d, Color col) { mb.Quad(a, p2, c, d, col); mb.Quad(d, c, p2, a, Color.Lerp(col, dark, 0.35f)); }

        var monster = new GameObject("Monster");
        monster.transform.SetParent(b.Root.transform, false);
        monster.transform.position = new Vector3(MonsterStart.x, -70f, MonsterStart.y);
        monster.transform.rotation = Quaternion.Euler(0f, 60f, 0f);

        GameObject Put(GameObject parent, string name, MeshBuilder mb, Vector3 pivot, Material mat)
        {
            Piece p = b.MeshPiece("Monster " + name, mb.ToMesh(), mat, false);
            p.Go.name = name;
            p.Transform.SetParent(parent.transform, false);
            p.Transform.localPosition = pivot;
            p.Transform.localRotation = Quaternion.identity;
            return p.Go;
        }
        // a back plate: a jagged leaf standing on 'foot', 'h' tall along 'up', 'w' to each side along 'along'; alight in 'glow'
        void Plate(MeshBuilder mb, MeshBuilder glow, Vector3 foot, Vector3 up, Vector3 along, float h, float w)
        {
            up.Normalize(); along.Normalize();
            Vector3 side = Vector3.Cross(up, along).normalized;
            foot -= up * (h * 0.18f);      // (its foot inside the hide)
            h *= 1.18f;
            Vector3[] o = { foot - along * w, foot + up * (h * 0.5f) - along * (w * 0.95f), foot + up * h + along * (w * 0.2f), foot + up * (h * 0.62f) + along * (w * 1.0f), foot + along * w };
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 ridge = foot + up * (h * 0.42f) + side * (w * 0.2f * s);
                for (int k = 0; k < 4; k++)
                {
                    Color c = k == 1 || k == 2 ? bone : Color.Lerp(bone, dark, 0.45f);
                    Quad(mb, ridge, o[k], o[k + 1], o[k + 1], side * s, c);
                    if (glow == null) continue;
                    // the same leaf a little larger, both ways round (whichever way the glow's shader culls)
                    Vector3 g0 = ridge + side * (0.06f * s), ga = foot + (o[k] - foot) * 1.04f + side * (0.05f * s), gb = foot + (o[k + 1] - foot) * 1.04f + side * (0.05f * s);
                    var uv = new Vector2(1f, (k + foot.z * 0.37f) % 1f);
                    glow.QuadUV(g0, ga, gb, gb, uv, uv, uv, uv, ember, ember, amber, amber);
                    glow.QuadUV(g0, gb, ga, ga, uv, uv, uv, uv, ember, amber, ember, ember);
                }
            }
        }

        // ---- the body: hips, belly and chest, with three rows of plates down the back ----
        var body = new MeshBuilder(); var platesGlow = new MeshBuilder();
        Blob(body, new Vector3(0f, 18f, -2f), new Vector3(6.6f, 6.5f, 7.2f), hide, under, 20, 13);
        Blob(body, new Vector3(0f, 25f, 1f), new Vector3(6.0f, 6.8f, 6.2f), hide, under, 20, 13);
        Blob(body, new Vector3(0f, 21.5f, 1.6f), new Vector3(5.2f, 6.6f, 5.6f), under, under, 16, 10);      // the pale belly
        foreach (int s in new[] { -1, 1 }) Blob(body, new Vector3(4.6f * s, 27.5f, 2.2f), new Vector3(2.6f, 2.6f, 2.8f), hide, hide, 10, 7);      // shoulders
        Vector3[] spine = { new Vector3(0f, 31.6f, -0.2f), new Vector3(0f, 29.6f, -3.4f), new Vector3(0f, 26.4f, -5.2f), new Vector3(0f, 23.2f, -8.0f), new Vector3(0f, 20f, -9.0f) };
        Vector3 heart = new Vector3(0f, 22f, -1f);
        for (int k = 0; k < 9; k++)
        {
            float f = k / 8f * (spine.Length - 1);
            int i = Mathf.Min((int)f, spine.Length - 2);
            Vector3 at = Vector3.Lerp(spine[i], spine[i + 1], f - i), along = (spine[i] - spine[i + 1]).normalized;
            float size = Mathf.Sin(Mathf.PI * (k + 1.2f) / 10.4f);
            Plate(body, platesGlow, at, at - heart, along, 2.2f + 3.6f * size, 1.1f + 0.9f * size);
            if (k % 2 == 1)
                foreach (int s in new[] { -1, 1 })
                {
                    Vector3 off = at + new Vector3(2.6f * s, -0.9f, 0.4f);
                    Plate(body, platesGlow, off, off - heart, along, 1.2f + 1.8f * size, 0.7f + 0.5f * size);
                }
        }
        // the coat over hips, chest and shoulders (the back plates stand out through it)
        Blob(body, new Vector3(0f, 18f, -2f), new Vector3(6.95f, 6.8f, 7.55f), red, red, 20, 13);
        Blob(body, new Vector3(0f, 25f, 1f), new Vector3(6.35f, 7.15f, 6.55f), red, red, 20, 13);
        foreach (int s in new[] { -1, 1 }) Blob(body, new Vector3(4.6f * s, 27.5f, 2.2f), new Vector3(2.95f, 2.95f, 3.15f), red, red, 10, 7);
        Vector3[] front = { new Vector3(0f, 30.6f, 5.0f), new Vector3(0f, 25f, 7.5f), new Vector3(0f, 18f, 5.9f), new Vector3(0f, 12.4f, 2.4f) };
        for (int k = 0; k < 3; k++) Tube(body, front[k], front[k + 1], 0.95f, 0.95f, fur, 8);
        Blob(body, new Vector3(0f, 12.5f, -2f), new Vector3(6.7f, 1.3f, 7.3f), fur, fur, 18, 6);            // the hem
        Blob(body, new Vector3(0f, 31.3f, 1.6f), new Vector3(4.7f, 1.35f, 4.7f), fur, fur, 16, 6);          // the collar
        Blob(body, new Vector3(0f, 20.6f, -0.6f), new Vector3(7.1f, 1.0f, 7.55f), boot, boot, 20, 6);       // the belt
        Blob(body, new Vector3(0f, 20.6f, 6.95f), new Vector3(1.45f, 1.3f, 0.55f), gold, gold, 8, 5);       // its buckle
        Blob(body, new Vector3(0f, 20.6f, 7.3f), new Vector3(0.8f, 0.7f, 0.35f), boot, boot, 8, 5);
        Put(monster, "Body", body, Vector3.zero, bare);
        GameObject glowGo = Put(monster, "Plates Glow", platesGlow, Vector3.zero, glowMat);
        glowGo.SetActive(false);

        // ---- neck, head and jaw ----
        var neck = new MeshBuilder();
        Vector3 neckEnd = new Vector3(0f, 4.5f, 3.2f), neckAxis = neckEnd.normalized, neckBack = new Vector3(0f, neckAxis.z, -neckAxis.y);
        Blob(neck, Vector3.zero, Vector3.one * 4.0f, hide, under, 12, 8);
        Tube(neck, Vector3.zero, neckEnd, 3.9f, 2.9f, hide, 14);
        for (int k = 0; k < 3; k++) Plate(neck, null, neckEnd * (0.2f + 0.3f * k) + neckBack * (3.6f - 0.3f * k), neckBack, -neckAxis, 2.4f - 0.5f * k, 0.9f - 0.12f * k);
        GameObject neckGo = Put(monster, "Neck", neck, new Vector3(0f, 30f, 3.5f), bare);

        var head = new MeshBuilder(); var eyes = new MeshBuilder();
        Blob(head, new Vector3(0f, 1.0f, 1.8f), new Vector3(2.7f, 2.3f, 3.4f), hide, hide, 14, 9);
        Blob(head, new Vector3(0f, 0.55f, 5.0f), new Vector3(2.0f, 1.35f, 2.8f), hide, dark, 12, 8);      // the snout
        Blob(head, new Vector3(0f, 0.0f, 3.6f), new Vector3(1.6f, 0.5f, 3.4f), mouth, mouth, 10, 5);         // the roof of the mouth
        foreach (int s in new[] { -1, 1 })
        {
            Blob(head, new Vector3(1.7f * s, 2.3f, 2.9f), new Vector3(1.0f, 0.55f, 1.5f), dark, dark, 8, 5);      // brow
            Cone(head, new Vector3(1.7f * s, 2.5f, 0.6f), new Vector3(2.9f * s, 5.4f, -1.8f), 0.7f, ivory, 8);      // horn
            Cone(head, new Vector3(2.3f * s, 1.2f, -0.2f), new Vector3(3.6f * s, 2.2f, -2.0f), 0.5f, ivory, 7);     // a lesser horn below it
            for (int k = 0; k < 6; k++) Cone(head, new Vector3((1.75f - 0.1f * k) * s, -0.1f, 2.6f + k * 0.85f), new Vector3((1.7f - 0.1f * k) * s, -1.0f - 0.15f * (k % 2), 2.7f + k * 0.85f), 0.24f, ivory, 5);      // teeth
            Blob(head, new Vector3(0.6f * s, 1.25f, 7.4f), new Vector3(0.22f, 0.16f, 0.3f), Color.black, Color.black, 6, 4);      // nostril
            Kit.AddGlow(eyes, new Vector3(2.12f * s, 1.65f, 3.5f), new Vector3(0.5f, 0.6f, 1.0f), 0f, amber, 0.3f + 0.2f * s);
        }
        for (int k = -1; k <= 1; k++) Cone(head, new Vector3(0.6f * k, -0.2f, 7.4f), new Vector3(0.6f * k, -1.0f, 7.5f), 0.22f, ivory, 5);
        // the hat, between the horns: a fur brim, a red cone flopped back to one side, a bobble
        Blob(head, new Vector3(0f, 3.05f, 1.3f), new Vector3(2.35f, 0.8f, 2.6f), fur, fur, 14, 6);
        Cone(head, new Vector3(0f, 3.3f, 1.2f), new Vector3(1.9f, 7.8f, -3.2f), 2.05f, red, 12);
        Blob(head, new Vector3(1.9f, 7.8f, -3.2f), Vector3.one * 0.95f, fur, fur, 8, 6);
        GameObject headGo = Put(neckGo, "Head", head, neckEnd, bare);
        Put(headGo, "Eyes", eyes, Vector3.zero, glowMat);

        var jaw = new MeshBuilder();
        Blob(jaw, new Vector3(0f, -0.6f, 1.7f), new Vector3(1.85f, 0.8f, 3.2f), under, under, 12, 7);
        Blob(jaw, new Vector3(0f, -0.25f, 1.7f), new Vector3(1.4f, 0.4f, 2.8f), mouth, mouth, 10, 5);      // the tongue
        foreach (int s in new[] { -1, 1 })
            for (int k = 0; k < 6; k++) Cone(jaw, new Vector3((1.5f - 0.1f * k) * s, -0.2f, 0.9f + k * 0.72f), new Vector3((1.5f - 0.1f * k) * s, 0.6f, 0.95f + k * 0.72f), 0.2f, ivory, 5);
        // the beard, under the jaw (it moves with it)
        Blob(jaw, new Vector3(0f, -1.7f, 2.5f), new Vector3(1.75f, 1.5f, 2.5f), fur, fur, 12, 8);
        Cone(jaw, new Vector3(0f, -2.3f, 3.1f), new Vector3(0f, -5.4f, 3.9f), 1.35f, fur, 9);
        Put(headGo, "Jaw", jaw, new Vector3(0f, -0.5f, 2.2f), bare);

        // ---- the tail, in three lengths ----
        Vector3[] tailEnds = { new Vector3(0f, -4f, -10f), new Vector3(0f, -4.5f, -10f), new Vector3(0f, -3.5f, -11f) };
        float[] tailRadii = { 5.2f, 3.8f, 2.4f, 0.6f };
        GameObject tailParent = monster;
        Vector3 tailPivot = new Vector3(0f, 17f, -7f);
        for (int k = 0; k < 3; k++)
        {
            var tail = new MeshBuilder();
            Blob(tail, Vector3.zero, Vector3.one * tailRadii[k], hide, under, 12, 8);
            Tube(tail, Vector3.zero, tailEnds[k], tailRadii[k], tailRadii[k + 1], hide, 14);
            Vector3 axis = tailEnds[k].normalized, top = new Vector3(0f, -axis.z, axis.y);      // (up and a little back, square to the tail)
            if (top.y < 0f) top = -top;
            for (int p = 0; p < 3; p++)
            {
                float f = 0.2f + 0.3f * p, r = Mathf.Lerp(tailRadii[k], tailRadii[k + 1], f);
                Plate(tail, null, tailEnds[k] * f + top * (r * 0.92f), top, -axis, (2.6f - 0.7f * k) * (1f - 0.12f * p), 0.9f - 0.2f * k);
            }
            tailParent = Put(tailParent, "Tail " + (k + 1), tail, tailPivot, bare);
            tailPivot = tailEnds[k];
        }

        // ---- legs (thigh, then shin and foot) and arms ----
        foreach (var (name, s) in new[] { ("L", -1), ("R", 1) })
        {
            var thigh = new MeshBuilder();
            Vector3 knee = new Vector3(0f, -7.6f, 1.6f);
            Blob(thigh, Vector3.zero, new Vector3(3.9f, 4.4f, 4.4f), hide, hide, 12, 8);
            Tube(thigh, Vector3.zero, knee, 3.7f, 2.7f, hide, 12);
            Tube(thigh, Vector3.zero, knee, 3.95f, 2.95f, red, 12);      // the trousers
            GameObject thighGo = Put(monster, "Leg " + name, thigh, new Vector3(4.4f * s, 17f, -1.5f), bare);
            var shin = new MeshBuilder();
            Tube(shin, Vector3.zero, new Vector3(0f, -7.4f, -1.6f), 2.6f, 2.0f, hide, 12);
            Blob(shin, new Vector3(0f, -8.2f, 0.6f), new Vector3(2.7f, 1.25f, 4.0f), dark, dark, 12, 6);      // the foot
            Tube(shin, new Vector3(0f, -1.2f, -0.26f), new Vector3(0f, -7.4f, -1.6f), 2.75f, 2.2f, boot, 12);      // the boot, with a fur top
            Tube(shin, new Vector3(0f, -0.4f, -0.09f), new Vector3(0f, -1.6f, -0.35f), 2.95f, 2.95f, fur, 12);
            for (int k = -1; k <= 1; k++) Cone(shin, new Vector3(1.5f * k, -8.5f, 3.6f), new Vector3(1.9f * k, -9.2f, 6.2f), 0.7f, ivory, 7);
            Put(thighGo, "Shin " + name, shin, knee, bare);

            var arm = new MeshBuilder();
            Vector3 elbow = new Vector3(0.6f * s, -3.6f, 2.6f), wrist = new Vector3(0.2f * s, -4.4f, 6.2f);
            Tube(arm, Vector3.zero, elbow, 1.5f, 1.15f, hide, 10);
            Tube(arm, elbow, wrist, 1.1f, 0.85f, hide, 10);
            for (int k = -1; k <= 1; k++) Cone(arm, wrist + new Vector3(0.5f * k, 0f, 0.3f), wrist + new Vector3(0.8f * k, -0.7f, 2.0f), 0.3f, ivory, 6);
            Tube(arm, Vector3.zero, elbow, 1.75f, 1.4f, red, 10);      // the sleeve, with a fur cuff
            Tube(arm, elbow, Vector3.Lerp(elbow, wrist, 0.72f), 1.35f, 1.15f, red, 10);
            Tube(arm, Vector3.Lerp(elbow, wrist, 0.7f), Vector3.Lerp(elbow, wrist, 0.95f), 1.35f, 1.3f, fur, 10);
            Put(monster, "Arm " + name, arm, new Vector3(5.6f * s, 26.5f, 4f), bare);

            // a wing in three lengths, each a bone with its stretch of membrane behind it: about 30 m from shoulder to
            // tip (the user, 2026-12-08: "give godzilla wings"). Winter Walk folds them along his back on the ground and
            // spreads and beats them in the air.
            var w1 = new MeshBuilder();
            Vector3 wa = new Vector3(9.5f * s, 2.4f, 0.4f);
            Tube(w1, Vector3.zero, wa, 1.15f, 0.8f, hide, 8);
            Skin(w1, Vector3.zero, wa, wa + new Vector3(0f, -1.2f, -9.5f), new Vector3(0.5f * s, -7.5f, -5.5f), membrane);
            GameObject wing1 = Put(monster, "Wing " + name, w1, new Vector3(4.0f * s, 30f, -2.2f), bare);
            var w2 = new MeshBuilder();
            Vector3 wb = new Vector3(10.5f * s, 0.8f, 0f);
            Tube(w2, Vector3.zero, wb, 0.8f, 0.5f, hide, 8);
            Skin(w2, Vector3.zero, wb, wb + new Vector3(0f, -1f, -8f), new Vector3(0f, -1.2f, -9.5f), membrane);
            GameObject wing2 = Put(wing1, "Wing Mid " + name, w2, wa, bare);
            var w3 = new MeshBuilder();
            Vector3 wc = new Vector3(9.5f * s, -0.6f, -1.5f), finger = new Vector3(5f * s, -0.9f, -7f);
            Tube(w3, Vector3.zero, wc, 0.5f, 0.15f, hide, 7);
            Tube(w3, Vector3.zero, finger, 0.35f, 0.1f, dark, 6);
            Skin(w3, Vector3.zero, wc, finger, new Vector3(0f, -1f, -8f), membrane);
            Cone(w3, Vector3.zero, new Vector3(0f, 1.9f, 1.3f), 0.42f, ivory, 6);      // the thumb's claw
            Put(wing2, "Wing Tip " + name, w3, wb, bare);
        }

        // ---- what Winter Walk draws with ----
        var store = new GameObject("Monster Store");
        store.transform.SetParent(b.Root.transform, false);
        {
            var quad = new Mesh { name = "Monster Fire" };
            quad.SetVertices(new List<Vector3> { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) });
            quad.SetUVs(0, new List<Vector2> { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) });
            quad.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            quad.RecalculateBounds();
            Piece piece = b.Empty("Monster Fire", 0f, 0f, 0f, false);
            piece.Transform.SetParent(store.transform, false);
            piece.Go.AddComponent<MeshFilter>().sharedMesh = b.SaveMesh("Monster Fire", quad);
            var rend = piece.Go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = b.ShaderMaterial("BWM/Fire", "Monster Fire", m => { m.enableInstancing = true; });
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        {
            // a burnt tree, a metre tall (Winter Walk scales it to the tree that stood there): a charred trunk, bent, with stubs
            Color coal = B(20, 18, 17), ash = B(46, 43, 40);
            var snag = new MeshBuilder();
            Vector3[] trunk = { Vector3.zero, new Vector3(0.012f, 0.34f, 0.005f), new Vector3(-0.01f, 0.68f, 0.016f), new Vector3(0.006f, 1f, -0.004f) };
            float[] radii = { 0.045f, 0.032f, 0.02f, 0.006f };
            for (int k = 0; k < 3; k++) Tube(snag, trunk[k], trunk[k + 1], radii[k], radii[k + 1], k == 1 ? ash : coal, 7);
            for (int k = 0; k < 7; k++)
            {
                float h = 0.2f + 0.1f * k, a = k * 2.4f, reach = 0.2f - 0.02f * k;
                Vector3 from = new Vector3(0f, h, 0f), to = from + new Vector3(Mathf.Cos(a) * reach, 0.03f + 0.02f * (k % 3), Mathf.Sin(a) * reach);
                Tube(snag, from, to, 0.012f, 0.004f, k % 2 == 0 ? coal : ash, 5);
            }
            Piece piece = b.MeshPiece("Burnt Tree", snag.ToMesh(), bare, false);
            piece.Transform.SetParent(store.transform, false);
            piece.Transform.localPosition = Vector3.zero;
        }
        {
            // the fire's sounds (tools\firesound.py), each on a source Winter Walk copies and plays (FireSound.cs, which sets
            // the copies' distances itself: the SDK's checks fail a pack's sound that carries over 500 m)
            void Sound(string name, string file, bool loop, float min, float max, int priority)
            {
                var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Fire/" + file + ".wav");
                if (clip == null) throw new System.Exception("Dinosaurs: Assets/Audio/Fire/" + file + ".wav is missing (python tools/firesound.py makes it)");
                var go = new GameObject("Fire Sound " + name);
                go.transform.SetParent(store.transform, false);
                var source = go.AddComponent<AudioSource>();
                source.clip = clip; source.loop = loop; source.playOnAwake = false; source.volume = 1f;
                source.spatialBlend = 1f; source.dopplerLevel = 0f; source.spread = 50f; source.priority = priority;
                source.rolloffMode = AudioRolloffMode.Logarithmic; source.minDistance = min; source.maxDistance = max;
            }
            Sound("Breath", "FireBreath", true, 34f, 500f, 40);
            Sound("Strike", "FireStrike", true, 20f, 500f, 50);
            Sound("Burn A", "FireBurnA", true, 5f, 150f, 110);
            Sound("Burn B", "FireBurnB", true, 5f, 150f, 110);
            Sound("Burst", "FireBurst", false, 24f, 500f, 60);
            Sound("Catch", "FireCatch", false, 7f, 170f, 120);
        }
        store.SetActive(false);
        Debug.Log("[BWM] Dinosaurs: the monster, waiting under the sea at " + Sdk.F(MonsterStart.x) + ", " + Sdk.F(MonsterStart.y));
    }
}
