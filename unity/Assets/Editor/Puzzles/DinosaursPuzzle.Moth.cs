// Mothra (the user, 2026-12-09: "Add a monster similar to Godzilla, aka Mothra, in an elf costume, who comes through at a
// five minute offset from godzilla and flies similar patterns. If it encounters godzilla, they fight to the death with
// breathtaking animations. Mothra also targets players in the same way as godzilla").
//
// Built here, in the Dinosaurs pack beside the monster: a giant moth about 20 m long with wings 64 m across, dressed as an
// elf: a green tunic with a white fur collar, gold buttons and a belt, a striped red and white abdomen (the stockings), a
// floppy green hat with a fur brim and a gold bell, pointed ears, curled green shoes on the front feet. "Moth" holds the
// parts Winter Walk's DinoDriver (DinoDriver.Moth.cs) moves: "Body", "Head" with "Eyes" (glowing, always), "Legs", and
// "Wing FL" / "Wing FR" / "Wing BL" / "Wing BR" (the fore and hind wings, pivoted at the shoulder), each with a "Glow"
// (its eyespots alight, shown while she gathers and throws her scales). No colliders. Since 2026-12-10 one skinned body on
// bones of those names (see Moth below). She waits far under the sea south
// of the isle until the host brings her in.
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public sealed partial class DinosaursPuzzle
{
    public static readonly Vector2 MothStart = new Vector2(-1250f, -2650f);      // (DinoDriver.Moth.cs has the same)

    static void Moth(PuzzleBuilder b, Material bare, Material glowMat)
    {
        Color fuzz = B(228, 210, 168), fuzzDark = B(176, 150, 106), green = B(30, 122, 58), greenDark = B(18, 78, 38), red = B(190, 30, 34), white = B(242, 240, 234);
        Color gold = B(216, 174, 62), skin = B(236, 196, 168), black = B(26, 24, 22), cream = B(250, 238, 200);
        Color wingBase = B(226, 160, 52), wingEdge = B(150, 34, 30), spotRing = B(28, 26, 24), spotGreen = B(34, 132, 64), vein = B(170, 110, 40);
        Color eyeGlow = new Color(0.35f, 0.8f, 1f), spotGlow = new Color(1f, 0.85f, 0.35f);

        var moth = new GameObject("Moth");
        moth.transform.SetParent(b.Root.transform, false);
        moth.transform.position = new Vector3(MothStart.x, -70f, MothStart.y);

        // (2026-12-10: one skinned body on bones; the animator's parts keep their names, pivots and frames: "Head", "Legs",
        // the four wings at the shoulder. New: the abdomen in four, each leg at hip, knee and foot, each wing's middle and tip,
        // the antennae, which it now moves too)
        var c = new Creature();
        int bodyB = c.Bone("Body", -1, Vector3.zero);
        int headB = c.Bone("Head", bodyB, new Vector3(0f, 0.6f, 5.4f));
        int legsB = c.Bone("Legs", bodyB, new Vector3(0f, -2.4f, 0f));
        int a1 = c.Bone("Abdomen 1", bodyB, new Vector3(0f, -0.6f, -3.6f)), a2 = c.Bone("Abdomen 2", a1, new Vector3(0f, -1.2f, -7.8f)), a3 = c.Bone("Abdomen 3", a2, new Vector3(0f, -1.8f, -12.0f)), a4 = c.Bone("Abdomen 4", a3, new Vector3(0f, -2.3f, -16.0f));
        Color Fuzzy(Color baseC, Vector3 p, float amount) { Color col = baseC * (1f + (Creature.Noise(p * 3.4f, 41) - 0.5f) * amount); col.a = 1f; return col; }
        // the thorax in the elf's tunic: a fur collar at the front, a black belt behind
        c.Shape(new[] { new Vector3(0f, 0.3f, 4.6f), new Vector3(0f, 0.15f, 2.2f), new Vector3(0f, -0.15f, -0.6f), new Vector3(0f, -0.4f, -2.8f) },
                new[] { new Vector2(2.9f, 2.7f), new Vector2(3.6f, 3.3f), new Vector2(3.5f, 3.2f), new Vector2(3.0f, 2.85f) }, new[] { bodyB, bodyB, bodyB, bodyB }, 1f,
                (p, n, t) => p.z > 3.7f ? Fuzzy(white, p, 0.3f) : p.z < -2.3f && p.z > -3.15f ? Fuzzy(black, p, 0.2f) : Fuzzy(Color.Lerp(greenDark, green, Mathf.Clamp01(n.y + 0.7f)), p, 0.35f));
        // the abdomen, striped like an elf's stockings, a dark seam between the bands
        c.Shape(new[] { new Vector3(0f, -0.5f, -3.4f), new Vector3(0f, -0.85f, -5.6f), new Vector3(0f, -1.2f, -7.8f), new Vector3(0f, -1.55f, -9.9f), new Vector3(0f, -1.8f, -12.0f), new Vector3(0f, -2.05f, -14.1f), new Vector3(0f, -2.3f, -16.0f), new Vector3(0f, -2.5f, -17.6f), new Vector3(0f, -2.65f, -19.3f) },
                new[] { new Vector2(3.0f, 2.8f), new Vector2(2.95f, 2.75f), new Vector2(2.75f, 2.55f), new Vector2(2.45f, 2.28f), new Vector2(2.1f, 1.98f), new Vector2(1.72f, 1.62f), new Vector2(1.32f, 1.26f), new Vector2(0.82f, 0.8f), new Vector2(0.22f, 0.22f) },
                new[] { bodyB, a1, a2, a2, a3, a3, a4, a4, a4 }, 1.2f,
                (p, n, t) =>
                {
                    float band = (-p.z - 3.3f) / 2.25f, f = band - Mathf.Floor(band);
                    Color col = p.z < -16.6f || ((int)Mathf.Floor(band)) % 2 == 0 ? red : white;
                    if (f < 0.06f || f > 0.94f) col = Color.Lerp(col, black, 0.45f);
                    return Fuzzy(Color.Lerp(col * 0.82f, col, Mathf.Clamp01(n.y + 0.8f)), p, 0.25f);
                });
        // the head, fuzzy
        c.Shape(new[] { new Vector3(0f, 0.75f, 5.5f), new Vector3(0f, 0.65f, 6.9f), new Vector3(0f, 0.25f, 8.0f) }, new[] { new Vector2(2.3f, 2.1f), new Vector2(2.2f, 2.0f), new Vector2(1.5f, 1.3f) }, new[] { headB, headB, headB }, 0.8f,
                (p, n, t) => Fuzzy(Color.Lerp(fuzzDark, fuzz, Mathf.Clamp01(n.y + 0.6f)), p, 0.4f));
        // six legs in striped stockings, hip, knee and foot; the front pair in curled green shoes
        var footBits = new Dictionary<int, MeshBuilder>();
        for (int pair = 0; pair < 3; pair++)
            foreach (int s in new[] { -1, 1 })
            {
                float z = 2.4f - 1.9f * pair;
                string tag = (pair + 1) + (s < 0 ? "L" : "R");
                Vector3 hip = new Vector3(1.4f * s, -2.8f, z), knee = new Vector3(3.6f * s, -5.0f, z + 1.2f), foot = new Vector3(4.2f * s, -8.4f, z + 2.6f);
                int lb = c.Bone("Leg " + tag, legsB, hip), kb = c.Bone("Knee " + tag, lb, knee), fb = c.Bone("Foot " + tag, kb, foot);
                c.Shape(new[] { new Vector3(1.3f * s, -2.2f, z), Vector3.Lerp(hip, knee, 0.5f), knee, Vector3.Lerp(knee, foot, 0.5f), foot },
                        new[] { new Vector2(0.58f, 0.58f), new Vector2(0.5f, 0.5f), new Vector2(0.46f, 0.46f), new Vector2(0.4f, 0.4f), new Vector2(0.34f, 0.34f) },
                        new[] { lb, lb, kb, kb, fb }, 0.45f, (p, n, t) => Fuzzy(((int)(t * 4.99f)) % 2 == 0 ? red : white, p, 0.15f));
                if (pair == 0)
                {
                    var shoe = new MeshBuilder();
                    Creature.Ellipsoid(shoe, foot + new Vector3(0f, -0.2f, 0.6f), new Vector3(0.6f, 0.45f, 1.1f), Quaternion.identity, u => Color.Lerp(green, greenDark, Mathf.Clamp01(-u.y)), 12, 8);
                    Creature.Tube(shoe, new[] { foot + new Vector3(0f, -0.1f, 1.5f), foot + new Vector3(0f, 0.3f, 2.3f), foot + new Vector3(0f, 0.85f, 2.6f) }, new[] { 0.36f, 0.22f, 0.05f }, f => green, 8, false);
                    Creature.Ellipsoid(shoe, foot + new Vector3(0f, 0.95f, 2.65f), Vector3.one * 0.28f, Quaternion.identity, u => gold, 8, 6);
                    footBits[fb] = shoe;
                }
            }
        foreach (var kv in footBits) c.Detail(kv.Value, kv.Key);
        // the head's pieces: the eyes' great globes, pointed ears, the hat; the antennae on bones of their own
        var headBits = new MeshBuilder();
        foreach (int s in new[] { -1, 1 })
        {
            Creature.Ellipsoid(headBits, new Vector3(1.75f * s, 1.0f, 7.9f), new Vector3(1.3f, 1.4f, 1.4f), Quaternion.identity,
                               u => Color.Lerp(B(48, 84, 140), B(18, 26, 56), Mathf.Clamp01(0.5f - u.y * 0.5f + (Creature.Noise(u * 9f, 5) - 0.5f) * 0.6f)), 18, 12);
            Creature.Tube(headBits, new[] { new Vector3(2.0f * s, 1.2f, 6.6f), new Vector3(3.6f * s, 2.0f, 6.2f), new Vector3(5.2f * s, 2.8f, 5.8f) }, new[] { 0.75f, 0.45f, 0f }, f => Color.Lerp(skin, skin * 0.85f, f), 10, true);
            int ab = c.Bone("Antenna " + (s < 0 ? "L" : "R"), headB, new Vector3(0.7f * s, 2.5f, 8.0f));
            int at2 = c.Bone("Antenna Tip " + (s < 0 ? "L" : "R"), ab, new Vector3(2.0f * s, 5.6f, 9.8f));
            Vector3 p0 = new Vector3(0.7f * s, 2.5f, 8.0f), p1 = new Vector3(2.0f * s, 5.6f, 9.8f), p2 = new Vector3(3.6f * s, 7.4f, 12.0f);
            var stem0 = new MeshBuilder(); var stem1 = new MeshBuilder();
            Creature.Tube(stem0, new[] { p0, Vector3.Lerp(p0, p1, 0.5f), p1 }, new[] { 0.22f, 0.2f, 0.17f }, f => fuzzDark, 7, false);
            Creature.Tube(stem1, new[] { p1, Vector3.Lerp(p1, p2, 0.5f), p2 }, new[] { 0.17f, 0.13f, 0.06f }, f => fuzzDark, 7, false);
            for (int k = 1; k <= 9; k++)
            {
                float f = k / 10f;
                Vector3 at = f < 0.5f ? Vector3.Lerp(p0, p1, f * 2f) : Vector3.Lerp(p1, p2, f * 2f - 1f);
                foreach (int side in new[] { -1, 1 })
                    Creature.Tube(f < 0.5f ? stem0 : stem1, new[] { at, at + new Vector3(0.5f * s, -0.3f + 0.4f * side, 0.6f * side) }, new[] { 0.07f, 0.015f }, g => Color.Lerp(fuzz, fuzzDark, g), 4, false);
            }
            c.Detail(stem0, ab); c.Detail(stem1, at2);
        }
        Color greenHat = B(36, 140, 64);
        var hatRing = new Vector3[25]; var hatR = new float[25];
        for (int i = 0; i <= 24; i++) { float a = 2f * Mathf.PI * i / 24; hatRing[i] = new Vector3(Mathf.Cos(a) * 2.45f, 2.55f, 6.6f + Mathf.Sin(a) * 2.45f); hatR[i] = 0.6f; }
        Creature.Tube(headBits, hatRing, hatR, f => white, 10);
        Creature.Tube(headBits, new[] { new Vector3(0f, 2.6f, 6.6f), new Vector3(0f, 4.6f, 6.0f), new Vector3(0f, 6.2f, 5.0f), new Vector3(0f, 6.8f, 3.4f), new Vector3(0f, 6.4f, 2.0f), new Vector3(0f, 5.9f, 1.4f) },
                       new[] { 2.2f, 1.5f, 0.9f, 0.55f, 0.3f, 0.05f }, f => Color.Lerp(greenHat, greenDark, f * 0.6f), 14, true);
        Creature.Ellipsoid(headBits, new Vector3(0f, 5.6f, 1.2f), Vector3.one * 0.6f, Quaternion.identity, u => gold, 10, 8);
        c.Detail(headBits, headB);
        // the tunic's gold buttons and the belt's buckle, under her
        var buttons = new MeshBuilder();
        foreach (float z in new[] { 2.6f, 0.9f, -0.8f }) Creature.Ellipsoid(buttons, new Vector3(0f, -3.45f, z), new Vector3(0.42f, 0.32f, 0.42f), Quaternion.identity, u => gold, 8, 6);
        Creature.Ellipsoid(buttons, new Vector3(0f, -3.3f, -2.7f), new Vector3(1.0f, 0.5f, 0.75f), Quaternion.identity, u => gold, 10, 6);
        c.Detail(buttons, bodyB);

        // ---- the wings: gold, edged in red, each with a great eyespot (a black ring, green, a cream heart) and a lesser
        // one, double-sided, each on three bones (the shoulder, the middle, the tip: the stroke runs out along the wing);
        // "Glow" (the great spot, on the middle) and "Glow 2" (the lesser, on the shoulder) hold the eyespots alight ----
        var glows = new List<(string name, MeshBuilder mb, int bone)>();
        void Wing(string name, Vector3 pivot, int s, float span, float chord, float sweep, float spotU, float spotV, float spotR)
        {
            Vector3 P(float u, float v)
            {
                Vector3 lead = new Vector3(s * span * u, 1.2f * u, -sweep * u * u);
                Vector3 trail = new Vector3(s * (1.2f + span * 0.9f * u), -0.3f + 0.9f * u, -chord - sweep * 0.55f * u);
                float shrink = 1f - 0.7f * u * u * u;      // (the tip rounds off)
                return pivot + Vector3.Lerp(lead, trail, v * shrink) + new Vector3(0f, 0.6f * Mathf.Sin(u * Mathf.PI) * (1f - v), 0f);      // (a little camber)
            }
            int wb = c.Bone(name, bodyB, pivot), mb2 = c.Bone(name + " Mid", wb, P(0.42f, 0f)), tb = c.Bone(name + " Tip", mb2, P(0.75f, 0f));
            BoneWeight W(float u) => u < 0.57f ? Creature.Blend2(wb, mb2, Smooth01(0.28f, 0.5f, u)) : Creature.Blend2(mb2, tb, Smooth01(0.64f, 0.84f, u));
            // (each band fades into the next over about a grid step: hard steps drawn by vertex colours came out as blocks and
            // diamonds)
            Color At(float u, float v)
            {
                float du = (u - spotU) * span / chord, dv = v - spotV, d = Mathf.Sqrt(du * du + dv * dv);
                float du2 = (u - spotU * 0.42f) * span / chord, dv2 = v - 0.62f, d2 = Mathf.Sqrt(du2 * du2 + dv2 * dv2);
                float soft = 0.05f;
                Color col = Color.Lerp(wingBase, B(240, 196, 90), u * 0.5f);
                float veins = Mathf.Max(1f - Mathf.Abs(v - 0.3f - 0.15f * Mathf.Sin(u * 7f)) / 0.035f, 1f - Mathf.Abs(Mathf.Repeat(u * 6f + v * 0.8f, 1f) - 0.5f) / 0.03f);
                col = Color.Lerp(col, vein, Mathf.Clamp01(veins) * 0.8f);
                col = Color.Lerp(col, wingEdge, Mathf.Max(Smooth01(0.8f, 0.88f, v), Smooth01(0.86f, 0.93f, u)));
                col = Color.Lerp(col, spotRing, 1f - Smooth01(spotR * 0.55f - soft, spotR * 0.55f + soft, d2));
                col = Color.Lerp(col, spotGreen, 1f - Smooth01(spotR * 0.38f - soft, spotR * 0.38f + soft, d2));
                col = Color.Lerp(col, spotRing, 1f - Smooth01(spotR - soft, spotR + soft, d));
                col = Color.Lerp(col, spotGreen, 1f - Smooth01(spotR * 0.7f - soft, spotR * 0.7f + soft, d));
                col = Color.Lerp(col, cream, 1f - Smooth01(spotR * 0.35f - soft, spotR * 0.35f + soft, d));
                col *= 1f + (Creature.Noise(new Vector3(u * 40f, v * 20f, s), 77) - 0.5f) * 0.12f;      // (the scales' sheen)
                col.a = 1f; return col;
            }
            var mem = new MeshBuilder(); var ws = new List<BoneWeight>();
            const int NU = 56, NV = 22;
            for (int i = 0; i < NU; i++)
                for (int j = 0; j < NV; j++)
                {
                    float u0 = i / (float)NU, u1 = (i + 1) / (float)NU, v0 = j / (float)NV, v1 = (j + 1) / (float)NV;
                    Vector3 a = P(u0, v0), bq = P(u1, v0), cq = P(u1, v1), d = P(u0, v1);
                    Vector3 nm = Vector3.Cross(bq - a, d - a).normalized;
                    foreach (float side2 in new[] { 1f, -1f })
                    {
                        Vector3 nn = nm * side2, off = nn * 0.03f;
                        float shade = side2 > 0f ? 1f : 0.85f;
                        Creature.WQuad(mem, ws, a + off, bq + off, cq + off, d + off, nn, nn, nn, nn, At(u0, v0) * shade, At(u1, v0) * shade, At(u1, v1) * shade, At(u0, v1) * shade, W(u0), W(u1), W(u1), W(u0));
                    }
                }
            c.DetailWeighted(mem, ws);
            // the leading edge's vein, in three lengths on the three bones
            Color edge = Color.Lerp(wingEdge, black, 0.4f);
            float[] cuts = { 0f, 0.44f, 0.77f, 1f }; int[] onBone = { wb, mb2, tb };
            for (int k = 0; k < 3; k++)
            {
                var v = new MeshBuilder();
                var pts = new Vector3[6]; var rr = new float[6];
                for (int q = 0; q < 6; q++) { float u = Mathf.Lerp(cuts[k] - (k > 0 ? 0.02f : 0f), cuts[k + 1], q / 5f); pts[q] = P(u, 0f); rr[q] = Mathf.Lerp(0.38f, 0.08f, u); }
                Creature.Tube(v, pts, rr, f => edge, 7, false);
                c.Detail(v, onBone[k]);
            }
            var g1 = new MeshBuilder(); var g2 = new MeshBuilder();
            Vector3 spot = P(spotU, spotV), spot2 = P(spotU * 0.42f, 0.62f);
            Kit.AddGlow(g1, spot + new Vector3(0f, 0.35f, 0f), new Vector3(spotR * chord * 1.2f, 0.3f, spotR * chord * 1.2f), 0f, spotGlow, s * 0.2f + spotU);
            Kit.AddGlow(g2, spot2 + new Vector3(0f, 0.35f, 0f), new Vector3(spotR * chord * 0.7f, 0.3f, spotR * chord * 0.7f), 0f, spotGlow, s * 0.4f);
            glows.Add((name + "|Glow", g1, mb2)); glows.Add((name + "|Glow 2", g2, wb));
            c.Hit("Hit Wing " + name.Substring(5), wb, P(0.3f, 0.45f), new Vector3(span * 0.62f, 2.4f, chord * 1.05f));
        }
        Wing("Wing FL", new Vector3(-2.8f, 1.4f, 3.0f), -1, 30f, 13f, 7f, 0.58f, 0.42f, 0.36f);
        Wing("Wing FR", new Vector3(2.8f, 1.4f, 3.0f), 1, 30f, 13f, 7f, 0.58f, 0.42f, 0.36f);
        Wing("Wing BL", new Vector3(-2.4f, -0.2f, -1.4f), -1, 21f, 11f, 9f, 0.5f, 0.5f, 0.3f);      // (lower than the fore wings,
        Wing("Wing BR", new Vector3(2.4f, -0.2f, -1.4f), 1, 21f, 11f, 9f, 0.5f, 0.5f, 0.3f);        // which lie over them, as a moth's)
        c.Hit("Hit Body", bodyB, new Vector3(0f, -0.8f, -5.5f), new Vector3(7.4f, 7f, 24f));
        c.Hit("Hit Head", headB, new Vector3(0f, 0.7f, 7.0f), new Vector3(5.8f, 5f, 4.8f));
        Creature.Built built = c.Build(b, moth.transform, "Moth Skin", bare, 0.18f, 0.45f, 0.9f);
        Debug.Log("[BWM] Moth Skin: " + built.vertices + " vertices on " + built.bones.Length + " bones");
        // the eyes and eyespots alight: rigid, on their bones
        var eyes = new MeshBuilder();
        foreach (int s in new[] { -1, 1 }) Kit.AddGlow(eyes, new Vector3(1.95f * s, 0.45f, 2.9f), new Vector3(1.6f, 1.6f, 1.6f), 0f, eyeGlow, s * 0.3f);
        Piece eyesP = b.MeshPiece("Moth Head Eyes", eyes.ToMesh(), glowMat, false);
        eyesP.Go.name = "Eyes"; eyesP.Transform.SetParent(built.bones[headB], false); eyesP.Transform.localPosition = Vector3.zero; eyesP.Transform.localRotation = Quaternion.identity;
        foreach (var (key, mb, bone) in glows)
        {
            string[] parts = key.Split('|');
            Piece gp = b.MeshPiece("Moth " + parts[0] + " " + parts[1], mb.ToMesh(), glowMat, false);
            gp.Go.name = parts[1];
            gp.Transform.SetParent(moth.transform, false);      // (its points are in her space: then onto the bone, keeping them)
            gp.Transform.SetParent(built.bones[bone], true);
            gp.Go.SetActive(false);
        }
        Vector3 waits = moth.transform.position;
        moth.transform.position = new Vector3(waits.x, 150f, waits.z);
        Preview.CloseUps(moth, "Moth");
        moth.transform.position = waits;
        Debug.Log("[BWM] Dinosaurs: Mothra, waiting under the sea at " + Sdk.F(MothStart.x) + ", " + Sdk.F(MothStart.y));
    }
}
