// Mothra (the user, 2026-12-09: "Add a monster similar to Godzilla, aka Mothra, in an elf costume, who comes through at a
// five minute offset from godzilla and flies similar patterns. If it encounters godzilla, they fight to the death with
// breathtaking animations. Mothra also targets players in the same way as godzilla").
//
// Built here, in the Dinosaurs pack beside the monster: a giant moth about 20 m long with wings 64 m across, dressed as an
// elf: a green tunic with a white fur collar, gold buttons and a belt, a striped red and white abdomen (the stockings), a
// floppy green hat with a fur brim and a gold bell, pointed ears, curled green shoes on the front feet. "Moth" holds the
// parts Winter Walk's DinoDriver (DinoDriver.Moth.cs) moves: "Body", "Head" with "Eyes" (glowing, always), "Legs", and
// "Wing FL" / "Wing FR" / "Wing BL" / "Wing BR" (the fore and hind wings, pivoted at the shoulder), each with a "Glow"
// (its eyespots alight, shown while she gathers and throws her scales). No colliders. She waits far under the sea south
// of the isle until the host brings her in.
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

        GameObject Put(GameObject parent, string name, MeshBuilder mb, Vector3 pivot, Material mat)
        {
            Piece p = b.MeshPiece("Moth " + (parent == moth ? "" : parent.name + " ") + name, mb.ToMesh(), mat, false);
            p.Go.name = name;
            p.Transform.SetParent(parent.transform, false);
            p.Transform.localPosition = pivot;
            p.Transform.localRotation = Quaternion.identity;
            return p.Go;
        }

        // ---- the body: a furry thorax in the elf's tunic, the abdomen striped like an elf's stockings ----
        var body = new MeshBuilder();
        Blob(body, new Vector3(0f, 0f, 1f), new Vector3(3.4f, 3.2f, 4.2f), fuzz, fuzzDark, 18, 12);
        Blob(body, new Vector3(0f, 0.15f, 0.9f), new Vector3(3.7f, 3.5f, 4.0f), green, greenDark, 18, 12);      // the tunic
        Blob(body, new Vector3(0f, 0.3f, 4.5f), new Vector3(3.4f, 3.2f, 1.1f), white, white, 16, 8);           // its fur collar
        Blob(body, new Vector3(0f, -0.3f, -2.7f), new Vector3(3.2f, 3.1f, 0.9f), black, black, 16, 6);         // the belt
        Blob(body, new Vector3(0f, -3.3f, -2.7f), new Vector3(1.0f, 0.5f, 0.75f), gold, gold, 8, 5);            // its buckle, under her
        foreach (float z in new[] { 2.6f, 0.9f, -0.8f }) Blob(body, new Vector3(0f, -3.45f, z), new Vector3(0.42f, 0.32f, 0.42f), gold, gold, 8, 5);      // buttons
        for (int k = 0; k < 6; k++)
        {
            float r = 3.0f - 0.33f * k;
            Blob(body, new Vector3(0f, -0.5f - 0.28f * k, -4.4f - 2.25f * k), new Vector3(r, r * 0.92f, 1.6f), k % 2 == 0 ? red : white, k % 2 == 0 ? Color.Lerp(red, black, 0.25f) : Color.Lerp(white, fuzzDark, 0.3f), 16, 9);
        }
        Cone(body, new Vector3(0f, -2.1f, -16.8f), new Vector3(0f, -2.6f, -19.5f), 0.9f, red, 8);      // the tip
        Put(moth, "Body", body, Vector3.zero, bare);

        // ---- six legs in striped stockings; the front pair in curled green shoes ----
        var legs = new MeshBuilder();
        for (int pair = 0; pair < 3; pair++)
            foreach (int s in new[] { -1, 1 })
            {
                float z = 2.4f - 1.9f * pair;
                Vector3 hip = new Vector3(1.4f * s, -0.4f, z), knee = new Vector3(3.6f * s, -2.6f, z + 1.2f), foot = new Vector3(4.2f * s, -6.0f, z + 2.6f);
                Tube(legs, hip, Vector3.Lerp(hip, knee, 0.5f), 0.5f, 0.45f, red, 8);
                Tube(legs, Vector3.Lerp(hip, knee, 0.5f), knee, 0.45f, 0.42f, white, 8);
                Tube(legs, knee, Vector3.Lerp(knee, foot, 0.5f), 0.42f, 0.36f, red, 8);
                Tube(legs, Vector3.Lerp(knee, foot, 0.5f), foot, 0.36f, 0.3f, white, 8);
                if (pair == 0)
                {
                    Blob(legs, foot + new Vector3(0f, -0.2f, 0.6f), new Vector3(0.6f, 0.45f, 1.1f), green, greenDark, 8, 5);
                    Cone(legs, foot + new Vector3(0f, -0.1f, 1.5f), foot + new Vector3(0f, 0.9f, 2.6f), 0.35f, green, 6);      // the curled toe
                    Blob(legs, foot + new Vector3(0f, 0.95f, 2.65f), Vector3.one * 0.28f, gold, gold, 6, 4);
                }
            }
        Put(moth, "Legs", legs, new Vector3(0f, -2.4f, 0f), bare);

        // ---- the head: big blue eyes, feathered antennae, pointed ears and the hat ----
        var head = new MeshBuilder(); var eyes = new MeshBuilder();
        Blob(head, new Vector3(0f, 0f, 1.6f), new Vector3(2.4f, 2.2f, 2.2f), fuzz, fuzzDark, 14, 9);
        foreach (int s in new[] { -1, 1 })
        {
            Blob(head, new Vector3(1.75f * s, 0.4f, 2.5f), new Vector3(1.3f, 1.4f, 1.4f), B(40, 70, 120), B(20, 30, 60), 12, 8);      // the eyes' globes
            Kit.AddGlow(eyes, new Vector3(1.95f * s, 0.45f, 2.9f), new Vector3(1.6f, 1.6f, 1.6f), 0f, eyeGlow, s * 0.3f);
            Cone(head, new Vector3(2.0f * s, 0.6f, 1.2f), new Vector3(5.2f * s, 2.2f, 0.4f), 0.75f, skin, 7);      // the ear
            // an antenna: a curved stem combed with feathery barbs
            Vector3 a0 = new Vector3(0.7f * s, 1.9f, 2.6f), a1 = new Vector3(2.0f * s, 5.0f, 4.4f), a2 = new Vector3(3.6f * s, 6.8f, 6.6f);
            Tube(head, a0, a1, 0.22f, 0.17f, fuzzDark, 6);
            Tube(head, a1, a2, 0.17f, 0.08f, fuzzDark, 6);
            for (int k = 1; k <= 7; k++)
            {
                float f = k / 8f;
                Vector3 at = f < 0.5f ? Vector3.Lerp(a0, a1, f * 2f) : Vector3.Lerp(a1, a2, f * 2f - 1f);
                foreach (int side in new[] { -1, 1 }) Tube(head, at, at + new Vector3(0.5f * s, -0.3f + 0.4f * side, 0.6f * side), 0.07f, 0.02f, fuzz, 4);
            }
        }
        // the hat: a green cone that flops over backwards, a fur brim and a gold bell on its tip
        Blob(head, new Vector3(0f, 1.95f, 1.2f), new Vector3(2.5f, 0.6f, 2.5f), white, white, 14, 6);
        Cone(head, new Vector3(0f, 2.0f, 1.2f), new Vector3(0f, 5.6f, -0.4f), 2.2f, green, 12);
        Tube(head, new Vector3(0f, 5.0f, -0.1f), new Vector3(0f, 6.2f, -2.6f), 0.95f, 0.35f, green, 10);
        Cone(head, new Vector3(0f, 6.2f, -2.6f), new Vector3(0f, 5.7f, -3.9f), 0.35f, green, 8);
        Blob(head, new Vector3(0f, 5.5f, -4.2f), Vector3.one * 0.6f, gold, gold, 8, 6);
        GameObject headGo = Put(moth, "Head", head, new Vector3(0f, 0.6f, 5.4f), bare);
        Put(headGo, "Eyes", eyes, Vector3.zero, glowMat);

        // ---- the wings: gold, edged in red, each with a great eyespot (a black ring, green, a cream heart) and a lesser
        // one, double-sided; pivoted at the shoulder so Winter Walk can beat them. "Glow" holds the eyespots alight ----
        void Wing(string name, Vector3 pivot, int s, float span, float chord, float sweep, float spotU, float spotV, float spotR)
        {
            var mb = new MeshBuilder(); var glow = new MeshBuilder();
            const int NU = 30, NV = 13;      // (fine enough for round eyespots: at 14 x 7 they were blocks)
            Vector3 P(float u, float v)
            {
                Vector3 lead = new Vector3(s * span * u, 1.2f * u, -sweep * u * u);
                Vector3 trail = new Vector3(s * (1.2f + span * 0.9f * u), -0.3f + 0.9f * u, -chord - sweep * 0.55f * u);
                float shrink = 1f - 0.7f * u * u * u;      // (the tip rounds off)
                return Vector3.Lerp(lead, trail, v * shrink) + new Vector3(0f, 0.6f * Mathf.Sin(u * Mathf.PI) * (1f - v), 0f);      // (a little camber)
            }
            Color At(float u, float v)
            {
                float du = (u - spotU) * span / chord, dv = v - spotV, d = Mathf.Sqrt(du * du + dv * dv);
                float du2 = (u - spotU * 0.42f) * span / chord, dv2 = v - 0.62f, d2 = Mathf.Sqrt(du2 * du2 + dv2 * dv2);
                if (d < spotR * 0.35f) return cream;
                if (d < spotR * 0.7f) return spotGreen;
                if (d < spotR) return spotRing;
                if (d2 < spotR * 0.38f) return spotGreen;
                if (d2 < spotR * 0.55f) return spotRing;
                if (v > 0.84f || u > 0.9f) return wingEdge;
                if (Mathf.Abs(v - 0.3f - 0.15f * Mathf.Sin(u * 7f)) < 0.03f) return vein;
                return Color.Lerp(wingBase, B(240, 196, 90), u * 0.5f);
            }
            for (int i = 0; i < NU; i++)
                for (int j = 0; j < NV; j++)
                {
                    float u0 = i / (float)NU, u1 = (i + 1) / (float)NU, v0 = j / (float)NV, v1 = (j + 1) / (float)NV;
                    Vector3 a = P(u0, v0), c = P(u1, v0), d = P(u1, v1), e = P(u0, v1);
                    Color col = At((u0 + u1) * 0.5f, (v0 + v1) * 0.5f);
                    if (s > 0) { mb.Quad(a, e, d, c, col); mb.Quad(a, c, d, e, Color.Lerp(col, black, 0.15f)); }
                    else { mb.Quad(a, c, d, e, col); mb.Quad(a, e, d, c, Color.Lerp(col, black, 0.15f)); }
                }
            Tube(mb, Vector3.zero, P(1f, 0f), 0.35f, 0.08f, Color.Lerp(wingEdge, black, 0.4f), 6);      // the leading edge's vein
            Vector3 spot = P(spotU, spotV), spot2 = P(spotU * 0.42f, 0.62f);
            Kit.AddGlow(glow, spot + new Vector3(0f, 0.35f, 0f), new Vector3(spotR * chord * 1.2f, 0.3f, spotR * chord * 1.2f), 0f, spotGlow, s * 0.2f + spotU);
            Kit.AddGlow(glow, spot2 + new Vector3(0f, 0.35f, 0f), new Vector3(spotR * chord * 0.7f, 0.3f, spotR * chord * 0.7f), 0f, spotGlow, s * 0.4f);
            GameObject wing = Put(moth, name, mb, pivot, bare);
            Put(wing, "Glow", glow, Vector3.zero, glowMat).SetActive(false);
        }
        Wing("Wing FL", new Vector3(-2.8f, 1.4f, 3.0f), -1, 30f, 13f, 7f, 0.58f, 0.42f, 0.36f);
        Wing("Wing FR", new Vector3(2.8f, 1.4f, 3.0f), 1, 30f, 13f, 7f, 0.58f, 0.42f, 0.36f);
        Wing("Wing BL", new Vector3(-2.4f, 0.8f, -1.4f), -1, 21f, 11f, 9f, 0.5f, 0.5f, 0.3f);
        Wing("Wing BR", new Vector3(2.4f, 0.8f, -1.4f), 1, 21f, 11f, 9f, 0.5f, 0.5f, 0.3f);
        Debug.Log("[BWM] Dinosaurs: Mothra, waiting under the sea at " + Sdk.F(MothStart.x) + ", " + Sdk.F(MothStart.y));
    }
}
