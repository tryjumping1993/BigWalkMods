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
// (Since 2026-12-21 "Plates Glow" is five pieces, lit in turn; the store also holds "Monster Breath", the core of his breath,
// and the burnt tree has "Embers".)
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

        // ---- the body (2026-12-10: one skinned body on the bones the animator always turned, at the same pivots and
        // unturned, so its poses mean what they did; and Tail 4, 5, the forearms, hands and feet, which it now moves too) ----
        var c = new Creature { PaintSoft = 0.3f };
        int bodyB = c.Bone("Body", -1, Vector3.zero);
        int neckB = c.Bone("Neck", bodyB, new Vector3(0f, 30f, 3.5f));
        int headB = c.Bone("Head", neckB, new Vector3(0f, 34.5f, 6.7f));
        int jawB = c.Bone("Jaw", headB, new Vector3(0f, 34.0f, 8.9f));
        int t1 = c.Bone("Tail 1", bodyB, new Vector3(0f, 17f, -7f)), t2 = c.Bone("Tail 2", t1, new Vector3(0f, 13f, -17f)), t3 = c.Bone("Tail 3", t2, new Vector3(0f, 8.5f, -27f));
        int t4 = c.Bone("Tail 4", t3, new Vector3(0f, 6.2f, -33f)), t5 = c.Bone("Tail 5", t4, new Vector3(0f, 5.1f, -37f));
        Creature.Paint Hide(float pale)
        {
            return (p, n, t) =>
            {
                Color col = Color.Lerp(Color.Lerp(under, hide, 0.35f), hide, Mathf.Clamp01((n.y + 0.6f) / 0.9f + pale));
                col = Color.Lerp(col, dark, Mathf.Clamp01((Creature.Noise(p * 0.22f, 9) - 0.58f) * 6f) * 0.5f);
                col *= 1f + (Creature.Noise(p * 1.3f, 3) - 0.5f) * 0.28f;      // (scales)
                col.a = 1f; return col;
            };
        }
        Color Cloth(Color baseC, Vector3 p) { Color col = baseC * (1f + (Creature.Noise(p * 2.2f, 17) - 0.5f) * 0.14f); col.a = 1f; return col; }
        Color Fur(Vector3 p) { Color col = fur * (1f - Creature.Noise(p * 3.1f, 23) * 0.16f); col.a = 1f; return col; }
        Creature.Paint hideP = Hide(0f);
        // the coat over hips, belly, chest and shoulders: fur at the hem, the collar and down the front, a black belt
        Creature.Paint coat = (p, n, t) =>
        {
            if (p.y > 30.6f) return p.y < 32.6f ? Fur(p) : hideP(p, n, t);
            if (p.y < 13.6f) return p.y > 11.4f ? Fur(p) : hideP(p, n, t);
            if (Mathf.Abs(p.y - 20.6f) < 0.85f) return Cloth(boot, p);
            if (Mathf.Abs(p.x) < 1.05f && n.z > 0.35f) return Fur(p);
            return Cloth(red, p);
        };
        c.Shape(new[] { new Vector3(0f, 13.0f, -3.2f), new Vector3(0f, 16.5f, -2.4f), new Vector3(0f, 20.5f, -1.0f), new Vector3(0f, 24.5f, 0.4f), new Vector3(0f, 28.0f, 1.6f), new Vector3(0f, 30.8f, 2.6f) },
                new[] { new Vector2(6.2f, 5.8f), new Vector2(7.0f, 6.8f), new Vector2(7.0f, 6.9f), new Vector2(6.6f, 6.4f), new Vector2(5.8f, 5.4f), new Vector2(4.6f, 4.3f) },
                new[] { bodyB, bodyB, bodyB, bodyB, bodyB, bodyB }, 2f, coat);
        c.Shape(new[] { new Vector3(0f, 15f, 2f), new Vector3(0f, 20f, 3.6f), new Vector3(0f, 25f, 3.2f) }, new[] { new Vector2(5.4f, 4.6f), new Vector2(5.6f, 4.8f), new Vector2(5.0f, 4.4f) }, new[] { bodyB, bodyB, bodyB }, 2f, coat);
        // the neck, the head and its brows (the lower jaw is a piece of its own: below)
        Creature.Paint throat = (p, n, t) => { Color col = hideP(p, n, t); if (n.z > 0.3f && n.y < 0.1f) col = Color.Lerp(col, under, 0.5f); col.a = 1f; return col; };
        c.Shape(new[] { new Vector3(0f, 29.0f, 2.0f), new Vector3(0f, 31.2f, 3.9f), new Vector3(0f, 33.2f, 5.5f), new Vector3(0f, 34.9f, 7.0f) },
                new[] { new Vector2(4.6f, 4.4f), new Vector2(4.0f, 3.8f), new Vector2(3.3f, 3.1f), new Vector2(2.8f, 2.6f) }, new[] { bodyB, neckB, neckB, headB }, 1.8f, throat);
        Vector3[] sockets = { new Vector3(-2.12f, 36.15f, 10.2f), new Vector3(2.12f, 36.15f, 10.2f) }, nostrils = { new Vector3(-0.6f, 35.75f, 14.0f), new Vector3(0.6f, 35.75f, 14.0f) };
        Creature.Paint headP = (p, n, t) =>
        {
            Color col = Hide(-0.15f)(p, n, t);
            if (n.y < -0.55f && p.z > 8.2f) col = Color.Lerp(mouth, B(70, 12, 12), 0.3f);      // the roof of the mouth, seen when it opens
            foreach (Vector3 q in sockets) if ((p - q).sqrMagnitude < 1.1f * 1.1f) col = Color.Lerp(col, B(20, 16, 14), 0.6f);
            foreach (Vector3 q in nostrils) if ((p - q).sqrMagnitude < 0.32f * 0.32f) col = B(14, 12, 12);
            col.a = 1f; return col;
        };
        c.Shape(new[] { new Vector3(0f, 35.9f, 6.9f), new Vector3(0f, 35.75f, 8.9f), new Vector3(0f, 35.5f, 10.9f), new Vector3(0f, 35.4f, 12.6f), new Vector3(0f, 35.35f, 13.9f) },
                new[] { new Vector2(2.7f, 2.3f), new Vector2(2.6f, 2.0f), new Vector2(2.15f, 1.25f), new Vector2(1.8f, 1.05f), new Vector2(1.3f, 0.75f) }, new[] { headB, headB, headB, headB, headB }, 0.7f, headP);
        foreach (int s in new[] { -1, 1 })
            c.Shape(new[] { new Vector3(1.7f * s, 36.75f, 9.0f), new Vector3(1.6f * s, 36.7f, 10.4f) }, new[] { new Vector2(0.9f, 0.55f), new Vector2(0.7f, 0.42f) }, new[] { headB, headB }, 0.5f, Hide(-0.3f));
        // the tail, in five lengths now (the animator turns the first three; 4 and 5 follow them)
        c.Shape(new[] { new Vector3(0f, 17f, -5f), new Vector3(0f, 15f, -12f), new Vector3(0f, 12.5f, -18f), new Vector3(0f, 10f, -24f), new Vector3(0f, 8f, -29.5f), new Vector3(0f, 6.3f, -34f), new Vector3(0f, 5.2f, -37.5f), new Vector3(0f, 4.6f, -39.5f) },
                new[] { new Vector2(5.4f, 5.4f), new Vector2(4.6f, 4.5f), new Vector2(3.8f, 3.7f), new Vector2(3.0f, 2.9f), new Vector2(2.2f, 2.1f), new Vector2(1.4f, 1.35f), new Vector2(0.7f, 0.7f), new Vector2(0.25f, 0.25f) },
                new[] { bodyB, t1, t2, t2, t3, t4, t5, t5 }, 2.2f, hideP);
        // legs: red trousers, black boots with a fur top, the feet bare with three claws
        var limbBits = new Dictionary<int, MeshBuilder>();
        MeshBuilder On(int bone) { if (!limbBits.TryGetValue(bone, out MeshBuilder m)) limbBits[bone] = m = new MeshBuilder(); return m; }
        foreach (var (name, s) in new[] { ("L", -1), ("R", 1) })
        {
            int leg = c.Bone("Leg " + name, bodyB, new Vector3(4.4f * s, 17f, -1.5f)), shin = c.Bone("Shin " + name, leg, new Vector3(4.4f * s, 9.4f, 0.1f)), foot = c.Bone("Foot " + name, shin, new Vector3(4.4f * s, 2.0f, -1.5f));
            Creature.Paint legP = (p, n, t) => p.y > 10.4f ? Cloth(red, p) : p.y > 9.0f ? Fur(p) : p.y > 2.7f ? Cloth(boot, p) : Hide(-0.2f)(p, n, t);
            c.Shape(new[] { new Vector3(4.2f * s, 19f, -1.6f), new Vector3(4.4f * s, 14f, -0.6f), new Vector3(4.4f * s, 10.4f, 0f), new Vector3(4.4f * s, 9.4f, 0.1f), new Vector3(4.4f * s, 5.5f, -0.8f), new Vector3(4.4f * s, 2.7f, -1.3f), new Vector3(4.4f * s, 1.4f, 0.6f), new Vector3(4.4f * s, 1.15f, 3.2f) },
                    new[] { new Vector2(4.3f, 4.6f), new Vector2(4.0f, 4.2f), new Vector2(3.2f, 3.3f), new Vector2(3.0f, 3.0f), new Vector2(2.5f, 2.4f), new Vector2(2.3f, 2.2f), new Vector2(2.6f, 1.35f), new Vector2(2.2f, 1.1f) },
                    new[] { leg, leg, leg, shin, shin, shin, foot, foot }, 2.2f, legP, Vector3.forward);
            for (int k = -1; k <= 1; k++)
                Creature.Tube(On(foot), new[] { new Vector3(4.4f * s + 1.4f * k, 1.0f, 3.6f), new Vector3(4.4f * s + 1.7f * k, 0.75f, 5.0f), new Vector3(4.4f * s + 1.9f * k, 0.25f, 6.2f) }, new[] { 0.62f, 0.4f, 0f }, f => Color.Lerp(ivory * 0.7f, ivory, f), 10, true);
            // arms: a red sleeve to a fur cuff, the hands bare with three claws
            int arm = c.Bone("Arm " + name, bodyB, new Vector3(5.6f * s, 26.5f, 4f)), fore = c.Bone("Forearm " + name, arm, new Vector3(6.2f * s, 22.9f, 6.6f)), hand = c.Bone("Hand " + name, fore, new Vector3(5.8f * s, 22.1f, 10.2f));
            c.Shape(new[] { new Vector3(4.6f * s, 27.5f, 2.2f), new Vector3(5.4f * s, 26.8f, 3.4f) }, new[] { new Vector2(2.8f, 2.8f), new Vector2(2.2f, 2.2f) }, new[] { bodyB, arm }, 1.5f, coat);
            Creature.Paint armP = (p, n, t) => t < 0.6f ? Cloth(red, p) : t < 0.76f ? Fur(p) : Hide(0f)(p, n, t);
            c.Shape(new[] { new Vector3(5.4f * s, 27f, 3.4f), new Vector3(5.9f * s, 24.6f, 5.1f), new Vector3(6.2f * s, 22.9f, 6.6f), new Vector3(6.0f * s, 22.4f, 8.5f), new Vector3(5.8f * s, 22.1f, 10.2f), new Vector3(5.75f * s, 21.9f, 11.1f) },
                    new[] { new Vector2(1.8f, 1.8f), new Vector2(1.5f, 1.5f), new Vector2(1.35f, 1.35f), new Vector2(1.2f, 1.2f), new Vector2(1.0f, 0.95f), new Vector2(1.15f, 0.75f) },
                    new[] { arm, arm, fore, fore, hand, hand }, 1.2f, armP);
            for (int k = -1; k <= 1; k++)
                Creature.Tube(On(hand), new[] { new Vector3(5.75f * s + 0.5f * k, 21.95f, 11.4f), new Vector3(5.75f * s + 0.7f * k, 21.6f, 12.4f), new Vector3(5.75f * s + 0.8f * k, 21.1f, 13.2f) }, new[] { 0.3f, 0.18f, 0f }, f => Color.Lerp(ivory * 0.7f, ivory, f), 8, true);
            // a wing in three lengths, the membrane stretched across its joints (weighted, so it bends with them): about
            // 30 m from shoulder to tip. Winter Walk folds them along his back on the ground and spreads and beats them in the air
            int w = c.Bone("Wing " + name, bodyB, new Vector3(4.0f * s, 30f, -2.2f)), wm = c.Bone("Wing Mid " + name, w, new Vector3(13.5f * s, 32.4f, -1.8f)), wt = c.Bone("Wing Tip " + name, wm, new Vector3(24f * s, 33.2f, -1.8f));
            Vector3 S = new Vector3(4.0f * s, 30f, -2.2f), M = new Vector3(13.5f * s, 32.4f, -1.8f), T = new Vector3(24f * s, 33.2f, -1.8f), F = new Vector3(29f * s, 32.3f, -8.8f);
            c.Shape(new[] { S, M, T, F }, new[] { new Vector2(1.0f, 0.9f), new Vector2(0.75f, 0.7f), new Vector2(0.5f, 0.45f), new Vector2(0.15f, 0.15f) }, new[] { w, wm, wt, wt }, 0.8f, Hide(0.3f));
            Creature.Tube(On(wt), new[] { T, T + new Vector3(0f, 1.1f, 0.8f), T + new Vector3(0f, 1.9f, 1.3f) }, new[] { 0.42f, 0.25f, 0f }, f => ivory, 8, true);      // the thumb's claw
            var mem = new MeshBuilder(); var mw = new List<BoneWeight>();
            Vector3[] lead = { S, M, T, F }, trail = { new Vector3(4.5f * s, 22.5f, -7.7f), new Vector3(13.5f * s, 31.2f, -11.3f), new Vector3(24f * s, 32.2f, -9.8f), F };
            int[] bonesAt = { w, wm, wt, wt };
            const int NU = 30, NV = 10;
            Vector3 MP(float u, float v, out BoneWeight bw)
            {
                float x = u * 3f; int i = Mathf.Min((int)x, 2); float f = x - i;
                Vector3 l = Vector3.Lerp(lead[i], lead[i + 1], f), r = Vector3.Lerp(trail[i], trail[i + 1], f);
                bw = Creature.Blend2(bonesAt[i], bonesAt[i + 1], f);
                if (i == 0 && v > 0.6f) bw = Creature.Blend2(bw.boneIndex0, bodyB, (v - 0.6f) / 0.4f * (1f - f));      // (its root held to his back)
                return Vector3.Lerp(l, r, v) + Vector3.down * (0.9f * Mathf.Sin(Mathf.PI * v) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 1.4f)));      // (it billows)
            }
            Color MC(float u, float v) { float vein = Mathf.Abs(Mathf.Repeat(u * 9f + v * 1.5f, 1f) - 0.5f); Color col = Color.Lerp(membrane, dark, v > 0.92f ? 0.5f : vein < 0.06f ? 0.35f : 0f); col.a = 1f; return col; }
            for (int i = 0; i < NU; i++)
                for (int j = 0; j < NV; j++)
                {
                    float u0 = i / (float)NU, u1 = (i + 1) / (float)NU, v0 = j / (float)NV, v1 = (j + 1) / (float)NV;
                    Vector3 a = MP(u0, v0, out BoneWeight wa), bq = MP(u1, v0, out BoneWeight wb), cq = MP(u1, v1, out BoneWeight wc), d = MP(u0, v1, out BoneWeight wd);
                    Vector3 nm = Vector3.Cross(bq - a, d - a).normalized;
                    foreach (float side2 in new[] { 1f, -1f })
                    {
                        Vector3 nn = nm * side2, off = nn * 0.06f;
                        float shade = side2 > 0f ? 1f : 0.8f;
                        Creature.WQuad(mem, mw, a + off, bq + off, cq + off, d + off, nn, nn, nn, nn, MC(u0, v0) * shade, MC(u1, v0) * shade, MC(u1, v1) * shade, MC(u0, v1) * shade, wa, wb, wc, wd);
                    }
                }
            c.DetailWeighted(mem, mw);
        }

        // ---- plates: three rows down the back (alight in "Plates Glow"), along the neck, along the tail ----
        // (the glow in five pieces, 0 at the tail's end .. 4 at the neck: Winter Walk lights them in turn as he draws breath, his
        // tell from across the island, and puts them out the same way. 2026-12-21; it was one piece, switched on in one frame)
        var plates = new MeshBuilder(); var platesGlow = new MeshBuilder[5];
        for (int pg = 0; pg < platesGlow.Length; pg++) platesGlow[pg] = new MeshBuilder();
        Vector3[] spine = { new Vector3(0f, 31.6f, -0.2f), new Vector3(0f, 29.6f, -3.4f), new Vector3(0f, 26.4f, -5.2f), new Vector3(0f, 23.2f, -8.0f), new Vector3(0f, 20f, -9.0f) };
        Vector3 heart = new Vector3(0f, 22f, -1f);
        for (int k = 0; k < 9; k++)
        {
            float f = k / 8f * (spine.Length - 1);
            int i = Mathf.Min((int)f, spine.Length - 2);
            Vector3 at = Vector3.Lerp(spine[i], spine[i + 1], f - i), along = (spine[i] - spine[i + 1]).normalized;
            float size = Mathf.Sin(Mathf.PI * (k + 1.2f) / 10.4f);
            MeshBuilder glowPiece = platesGlow[4 - k * 5 / 9];      // (k runs from the neck down to the tail)
            Plate(plates, glowPiece, at, at - heart, along, 2.2f + 3.6f * size, 1.1f + 0.9f * size);
            if (k % 2 == 1)
                foreach (int s in new[] { -1, 1 })
                {
                    Vector3 off = at + new Vector3(2.6f * s, -0.9f, 0.4f);
                    Plate(plates, glowPiece, off, off - heart, along, 1.2f + 1.8f * size, 0.7f + 0.5f * size);
                }
        }
        c.Detail(plates, bodyB, false);
        var neckPlates = new MeshBuilder();
        Vector3[] neckTop = { new Vector3(0f, 32.2f, -0.6f), new Vector3(0f, 33.6f, 1.1f), new Vector3(0f, 35.0f, 2.8f) };      // (on the neck's back: its middle plus its depth along the up-and-back)
        for (int k = 0; k < 3; k++) Plate(neckPlates, null, neckTop[k], new Vector3(0f, 0.66f, -0.75f), new Vector3(0f, -0.75f, -0.66f), 2.4f - 0.5f * k, 0.9f - 0.12f * k);
        c.Detail(neckPlates, neckB, false);
        Vector3[] tailTop = { new Vector3(0f, 22.4f, -6f), new Vector3(0f, 19.4f, -12.5f), new Vector3(0f, 16.0f, -18.5f), new Vector3(0f, 12.7f, -24.5f), new Vector3(0f, 10.0f, -30f), new Vector3(0f, 7.6f, -34.3f) };
        int[] tailBones = { t1, t1, t2, t2, t3, t4 };
        for (int k = 0; k < tailTop.Length; k++)
        {
            var tp = new MeshBuilder();
            Vector3 along = k + 1 < tailTop.Length ? (tailTop[k] - tailTop[k + 1]).normalized : new Vector3(0f, 0.3f, 1f).normalized;
            Plate(tp, null, tailTop[k], new Vector3(0f, 1f, 0.25f), along, 2.8f - 0.36f * k, 0.95f - 0.1f * k);
            c.Detail(tp, tailBones[k], false);
        }
        foreach (var kv in limbBits) c.Detail(kv.Value, kv.Key);

        // ---- the head's pieces: horns, teeth, the eyes' amber globes, the hat; the lower jaw with its teeth and the beard ----
        var headBits = new MeshBuilder();
        foreach (int s in new[] { -1, 1 })
        {
            Creature.Tube(headBits, new[] { new Vector3(1.7f * s, 36.9f, 7.4f), new Vector3(2.35f * s, 38.6f, 6.0f), new Vector3(2.8f * s, 39.8f, 4.9f), new Vector3(2.95f * s, 40.2f, 4.3f) }, new[] { 0.78f, 0.5f, 0.2f, 0f }, f => Color.Lerp(bone, ivory, f), 12, true);
            Creature.Tube(headBits, new[] { new Vector3(2.3f * s, 35.7f, 6.5f), new Vector3(3.0f * s, 36.3f, 5.5f), new Vector3(3.6f * s, 36.7f, 4.7f) }, new[] { 0.52f, 0.28f, 0f }, f => Color.Lerp(bone, ivory, f), 10, true);
            for (int k = 0; k < 6; k++)
                Creature.Tube(headBits, new[] { new Vector3((1.62f - 0.08f * k) * s, 34.45f, 9.0f + 0.82f * k), new Vector3((1.6f - 0.08f * k) * s, 33.75f - 0.12f * (k % 2), 9.05f + 0.82f * k) }, new[] { 0.24f, 0f }, f => ivory, 7, true);
            Creature.Ellipsoid(headBits, new Vector3(2.0f * s, 36.15f, 10.2f), new Vector3(0.42f, 0.5f, 0.62f), Quaternion.identity, u => Color.Lerp(amber, B(40, 10, 0), Mathf.Clamp01(u.x * s - 0.6f) * 2f), 12, 8);
        }
        Color redHat = B(196, 30, 34);
        var brim = new Vector3[29]; var brimR = new float[29];
        for (int i = 0; i <= 28; i++) { float a = 2f * Mathf.PI * i / 28; brim[i] = new Vector3(Mathf.Cos(a) * 2.25f, 37.6f, 7.9f + Mathf.Sin(a) * 2.45f); brimR[i] = 0.75f; }
        Creature.Tube(headBits, brim, brimR, f => Fur(new Vector3(f * 30f, 0f, 0f)), 12);
        Creature.Tube(headBits, new[] { new Vector3(0f, 37.7f, 7.9f), new Vector3(0.6f, 39.8f, 6.6f), new Vector3(1.4f, 41.5f, 4.8f), new Vector3(1.9f, 42.2f, 3.6f) }, new[] { 2.1f, 1.5f, 0.8f, 0.2f }, f => Color.Lerp(redHat, redHat * 0.75f, f), 16, true);
        Creature.Ellipsoid(headBits, new Vector3(1.95f, 42.2f, 3.4f), Vector3.one * 0.95f, Quaternion.identity, u => Fur(u * 9f), 12, 8);
        c.Detail(headBits, headB);
        var jawBits = new MeshBuilder();
        Creature.Ellipsoid(jawBits, new Vector3(0f, 33.4f, 10.6f), new Vector3(1.85f, 0.8f, 3.2f), Quaternion.identity, u => u.y > 0.55f ? mouth : Color.Lerp(under, hide, 0.4f), 18, 10);
        Creature.Ellipsoid(jawBits, new Vector3(0f, 33.78f, 10.4f), new Vector3(1.35f, 0.35f, 2.7f), Quaternion.identity, u => B(170, 60, 64), 14, 6);      // the tongue
        foreach (int s in new[] { -1, 1 })
            for (int k = 0; k < 6; k++)
                Creature.Tube(jawBits, new[] { new Vector3((1.45f - 0.08f * k) * s, 33.85f, 9.4f + 0.72f * k), new Vector3((1.45f - 0.08f * k) * s, 34.5f, 9.45f + 0.72f * k) }, new[] { 0.2f, 0f }, f => ivory, 6, true);
        // the beard, under the jaw (it moves with it)
        Creature.Ellipsoid(jawBits, new Vector3(0f, 32.3f, 11.1f), new Vector3(1.75f, 1.45f, 2.4f), Quaternion.identity, u => Fur(u * 7f), 16, 10);
        Creature.Tube(jawBits, new[] { new Vector3(0f, 31.4f, 11.6f), new Vector3(0f, 30.0f, 12.2f), new Vector3(0f, 28.6f, 12.8f), new Vector3(0f, 27.9f, 13.0f) }, new[] { 1.35f, 0.95f, 0.45f, 0f }, f => Fur(new Vector3(0f, f * 12f, 0f)), 12, true);
        c.Detail(jawBits, jawB);
        // the buckle on the belt
        var buckle = new MeshBuilder();
        Creature.Ellipsoid(buckle, new Vector3(0f, 20.6f, 8.6f), new Vector3(1.45f, 1.3f, 0.5f), Quaternion.identity, u => gold, 12, 8);
        Creature.Ellipsoid(buckle, new Vector3(0f, 20.6f, 8.95f), new Vector3(0.8f, 0.7f, 0.3f), Quaternion.identity, u => boot, 10, 6);
        c.Detail(buckle, bodyB);
        // hit boxes, for the light guns and the missiles ("Head" in the name: a head shot)
        c.Hit("Hit Body", bodyB, new Vector3(0f, 21f, 0.5f), new Vector3(14f, 19f, 15f));
        c.Hit("Hit Neck", neckB, new Vector3(0f, 32.2f, 4.8f), new Vector3(8f, 6f, 7f));
        c.Hit("Hit Head", headB, new Vector3(0f, 35.7f, 10.4f), new Vector3(5.6f, 4.6f, 8.4f));
        c.Hit("Hit Head Jaw", jawB, new Vector3(0f, 33.2f, 10.8f), new Vector3(4f, 2.6f, 6.4f));
        c.Hit("Hit Tail 1", t1, new Vector3(0f, 14.5f, -12f), new Vector3(9f, 9f, 12f));
        c.Hit("Hit Tail 2", t2, new Vector3(0f, 10.5f, -22f), new Vector3(6.6f, 6.6f, 11f));
        c.Hit("Hit Tail 3", t3, new Vector3(0f, 7f, -32f), new Vector3(4f, 4f, 12f));
        foreach (var (name, s) in new[] { ("L", -1), ("R", 1) })
        {
            c.Hit("Hit Leg " + name, c.Find("Leg " + name), new Vector3(4.4f * s, 13.8f, -0.6f), new Vector3(8.4f, 9.6f, 8.6f));
            c.Hit("Hit Shin " + name, c.Find("Shin " + name), new Vector3(4.4f * s, 4.8f, 0.2f), new Vector3(5.4f, 9.6f, 7f));
            c.Hit("Hit Arm " + name, c.Find("Forearm " + name), new Vector3(6f * s, 23.5f, 7f), new Vector3(3.2f, 5f, 9f));
        }
        Creature.Built built = c.Build(b, monster.transform, "Monster Skin", bare, 0.32f, 0.5f, 2.4f);
        Debug.Log("[BWM] Monster Skin: " + built.vertices + " vertices on " + built.bones.Length + " bones");
        // the glowing plates and eyes, as before: rigid, on the root and the head (the body is not turned)
        // (the parent switched off with its pieces on: a plugin from before the pieces switches the whole of it, as it did)
        var glowGo = new GameObject("Plates Glow");
        glowGo.transform.SetParent(monster.transform, false);
        for (int pg = 0; pg < platesGlow.Length; pg++) Put(glowGo, "Plates Glow " + pg, platesGlow[pg], Vector3.zero, glowMat);
        glowGo.SetActive(false);
        var eyes = new MeshBuilder();
        foreach (int s in new[] { -1, 1 }) Kit.AddGlow(eyes, new Vector3(2.12f * s, 1.65f, 3.5f), new Vector3(0.5f, 0.6f, 1.0f), 0f, amber, 0.3f + 0.2f * s);
        Transform headT = built.bones[headB];
        Piece eyesP = b.MeshPiece("Monster Eyes", eyes.ToMesh(), glowMat, false);
        eyesP.Go.name = "Eyes";
        eyesP.Transform.SetParent(headT, false);
        eyesP.Transform.localPosition = Vector3.zero; eyesP.Transform.localRotation = Quaternion.identity;
        // (the close-ups from above the sea: where he waits, under its floor, the camera would be in the ground)
        Vector3 waits = monster.transform.position;
        monster.transform.position = new Vector3(waits.x, 150f, waits.z);
        Preview.CloseUps(monster, "Monster");
        monster.transform.position = waits;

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
            // its embers (2026-12-21): specks that glow at the stubs' roots and at its foot for a while after the fire, breathing
            // out of step (Winter Walk's Dresser switches "Embers" off a minute and a half after its flames)
            var emberMb = new MeshBuilder();
            for (int ek = 0; ek < 8; ek++)
            {
                float eh = ek == 7 ? 0.03f : 0.2f + 0.1f * ek, ea = ek * 2.4f, er = ek == 7 ? 0.035f : 0.03f - 0.002f * ek;
                Kit.AddGlow(emberMb, new Vector3(Mathf.Cos(ea) * er, eh + 0.01f, Mathf.Sin(ea) * er), new Vector3(0.02f, 0.015f, 0.02f), ek * 40f, new Color(1f, 0.32f, 0.06f), (ek * 0.31f) % 1f);
            }
            Piece emberPiece = b.MeshPiece("Burnt Tree Embers", emberMb.ToMesh(), b.ShaderMaterial("BWM/FairyLight", "Snag Embers", m => { m.SetFloat("_Twinkle", 0.75f); m.SetFloat("_Glow", 3f); m.SetFloat("_Speed", 0.9f); }), false);
            emberPiece.Go.name = "Embers";
            emberPiece.Transform.SetParent(piece.Transform, false);
            emberPiece.Transform.localPosition = Vector3.zero;
        }
        {
            // The breath's core (2026-12-21; the user's own word for the fire was "focused", and the breath was a spray of
            // separate tongues with nothing continuous in it): thin shells one in another, as the jetpack's exhaust is built, a
            // unit cone down -y that widens from the jaws. Winter Walk stands a copy at the mouth along the breath, as long as
            // the jet has flown, under the particles (render queue 3008), which stay as its ragged sheath. Faint on purpose: a
            // solid bright bar 60 m long by day is the white cloud this fire began as. DinoDriver.BreathCore scales it live.
            var cone = new MeshBuilder(); int shellAt = 0;
            foreach (var (coneR, coneLen) in new[] { (0.45f, 0.86f), (0.65f, 0.93f), (0.85f, 0.97f), (1.0f, 1.0f) })
            {
                float hot = shellAt++ / 3f, ownNo = 0.11f + hot * 0.23f;
                Shapes.Surface(cone, (cu, cv) =>
                {
                    float ang = cv * 2f * Mathf.PI, wid = coneR * (0.32f + 0.68f * Mathf.Sqrt(cu)) * (cu > 0.9f ? Mathf.Sqrt(Mathf.Max(0f, (1f - cu) / 0.1f)) : 1f);
                    return new Vector3(Mathf.Cos(ang) * wid, -coneLen * cu, Mathf.Sin(ang) * wid);
                }, 24, 16, (cu, cv) => new Color(cu, hot, cv, ownNo), (cu, cv) => Vector3.down * (coneLen * cu));
            }
            Piece breath = b.MeshPiece("Monster Breath", cone.ToMesh(), b.ShaderMaterial("BWM/JetFlame", "Monster Breath", m =>
            {
                m.SetFloat("_Bright", 2f); m.SetFloat("_Cover", 0.15f); m.SetFloat("_Stream", 9f); m.SetFloat("_Flutter", 0.05f);
                m.SetFloat("_Cells", 14f); m.SetFloat("_Beads", 0f); m.SetFloat("_TearFrom", 0.75f); m.SetFloat("_Fall", 0.3f); m.SetFloat("_Cull", 0f);
                m.renderQueue = 3008;
            }), false);
            breath.Transform.SetParent(store.transform, false);
            breath.Transform.localPosition = Vector3.zero;
            breath.Go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
