// The dinosaurs' bodies (2026-12-10; the user: "significant visual upgrades for all generated models for dinosaurs ...
// Give the animals fluid animations"). Each species is one skinned creature (Bwm.Creature): a body of shapes that flow
// into one another, on bones Winter Walk's CreatureRig moves (a gait with knees and planted feet, a spine that sways, a
// neck and a tail that follow through, a jaw that chews, eyelids that blink).
//
// Bones (every species; creature space: +z forward, the ground at y 0): "Body" (the root, at the ground under the
// middle; it carries the SkinnedMeshRenderer) > "Hips" > "Spine" > "Chest"; "Neck 1".."Neck n" > "Skull" > "Jaw", "Lid L",
// "Lid R" (each turned to its eye's look: it closes about its own x); "Tail 1".."Tail n" from the hips; each leg "Upper F/B
// L/R" > "Lower ..." > "Foot ...", the front ones from the chest, the hind ones from the hips. "Angry Eyes" (glowing red,
// switched off until it chases) hangs on the skull. Hit boxes ("Hit Body", "Hit Neck", "Hit Head", "Hit Tail", "Hit Leg
// ..", and "Hit Mount", the torso's box down to 2.5 m below its feet for a rider's aim) are what a light gun's beam and a
// rider's use test against (a skinned body has no mesh of its own to take bounds from).
// The sizes are the old bodies' (the riders' seats, the fight club's spacing and the dinosaurs' walks were tuned to them).
using System;
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public sealed partial class DinosaursPuzzle
{
    internal sealed class Look
    {
        public Color skin, belly, dark, accent, scarf, iris = new Color(0.75f, 0.45f, 0.12f).linear;
        public Color? cloth;      // a fighter's team colour over its back
        public bool hat;          // the long-neck's Santa hat
        public bool rideable = true;
        public int seed;
    }

    internal sealed class Made { public Creature.Built built; public Vector3 seat; public Transform skull; }

    static float Smooth01(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

    // a leg, left side (mirrored for the right by 'side' +1): the joints at the shoulder or hip, the elbow or knee and the
    // ankle; radii at the top, the joint, the ankle and the foot
    static void Leg(Creature c, string tag, int parent, float side, Vector3 top, Vector3 joint, Vector3 ankle, Vector2 rTop, Vector2 rJoint, Vector2 rAnkle, Vector2 rFoot, float blend, Creature.Paint paint)
    {
        Vector3 M(Vector3 v) => new Vector3(v.x * side, v.y, v.z);
        string lr = side < 0f ? "L" : "R";
        int upper = c.Bone("Upper " + tag + lr, parent, M(top));
        int lower = c.Bone("Lower " + tag + lr, upper, M(joint));
        int foot = c.Bone("Foot " + tag + lr, lower, M(ankle));
        Vector3 groundFoot = new Vector3(ankle.x, Mathf.Min(rFoot.x, rFoot.y), ankle.z + 0.04f);
        var p = new[]
        {
            M(top + new Vector3(-0.08f, 0.12f, 0f)), M(Vector3.Lerp(top, joint, 0.5f)), M(Vector3.Lerp(top, joint, 0.86f)), M(joint),
            M(Vector3.Lerp(joint, ankle, 0.45f)), M(Vector3.Lerp(joint, ankle, 0.75f)), M(ankle), M(groundFoot),
        };
        var r = new[] { rTop, Vector2.Lerp(rTop, rJoint, 0.5f), Vector2.Lerp(rTop, rJoint, 0.9f), rJoint, Vector2.Lerp(rJoint, rAnkle, 0.6f), Vector2.Lerp(rAnkle, rFoot, 0.25f), Vector2.Lerp(rAnkle, rFoot, 0.7f), rFoot };
        var bone = new[] { upper, upper, upper, lower, lower, lower, foot, foot };
        c.Shape(p, r, bone, blend, paint, Vector3.forward);
        // toenails: three at the front of the foot
        var nails = new MeshBuilder();
        Color ivory = B(214, 204, 180);
        for (int i = -1; i <= 1; i++)
        {
            Vector3 at = M(groundFoot + new Vector3(i * rFoot.x * 0.55f, -rFoot.y * 0.55f + 0.06f, rFoot.y * 0.88f));
            Creature.Ellipsoid(nails, at, new Vector3(rFoot.x * 0.22f, rFoot.y * 0.24f, rFoot.y * 0.22f), Quaternion.identity, u => Color.Lerp(ivory, ivory * 0.7f, Mathf.Clamp01(-u.y)), 8, 6);
        }
        c.Detail(nails, foot);
        c.Hit("Hit Leg " + tag + lr, upper, M((top + ankle) * 0.5f), new Vector3(rTop.x * 2f, (top - groundFoot).magnitude + 0.3f, rTop.y * 2f));
    }

    // an eye on the skull, looking along 'look', with its lid on a bone of its own (closing about its x)
    static void Eye(Creature c, int skull, string lr, Vector3 at, Vector3 look, float r, Look lk, MeshBuilder onSkull)
    {
        look.Normalize();
        Quaternion q = Quaternion.LookRotation(look, Vector3.up);
        Color sclera = B(236, 230, 214), pupil = B(12, 10, 10);
        Creature.Ellipsoid(onSkull, at, Vector3.one * r, q, u => u.z > 0.93f ? pupil : u.z > 0.74f ? Color.Lerp(lk.iris, lk.iris * 0.55f, (u.z - 0.74f) / 0.19f) : sclera, 18, 12);
        Creature.Ellipsoid(onSkull, at + q * new Vector3(0.28f, 0.34f, 0.9f) * r, Vector3.one * (r * 0.16f), q, u => Color.white * 1.6f, 6, 4);      // the glint
        // the lower lid, fixed on the skull; the upper on its bone
        Color lid = Color.Lerp(lk.skin, lk.dark, 0.35f);
        Creature.Ellipsoid(onSkull, at, Vector3.one * (r * 1.14f), q, u => lid, 16, 4, 2.1f, Mathf.PI);
        int b = c.Bone("Lid " + lr, skull, at, q);
        var upper = new MeshBuilder();
        Creature.Ellipsoid(upper, at, Vector3.one * (r * 1.16f), q, u => Color.Lerp(lid, lk.dark, Mathf.Clamp01(u.y)), 16, 5, 0f, 0.95f);
        c.Detail(upper, b);
    }

    // a closed band round a neck at 'at' (ellipse half sizes 'r', its plane square to 'axis'), with two ends hanging
    static void Scarf(MeshBuilder mb, Vector3 at, Vector3 axis, Vector2 r, float thick, Color colour)
    {
        axis.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, axis).sqrMagnitude > 1e-4f ? Vector3.Cross(axis, Vector3.up).normalized : Vector3.right;
        Vector3 up = Vector3.Cross(side, axis).normalized;
        if (up.y < 0f) up = -up;
        const int n = 28;
        var p = new Vector3[n + 1]; var rr = new float[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float a = 2f * Mathf.PI * i / n;
            p[i] = at + side * (Mathf.Cos(a) * (r.x + thick * 0.6f)) + up * (Mathf.Sin(a) * (r.y + thick * 0.6f));
            rr[i] = thick * (1f + 0.15f * Mathf.Sin(a * 3f));
        }
        Color white = B(240, 238, 232);
        Creature.Tube(mb, p, rr, t => Mathf.Repeat(t * 7f, 1f) < 0.22f ? white : colour, 10);
        // the ends, hanging from the front of the left side
        Vector3 knot = at - side * (r.x * 0.75f) + axis * (thick * 0.4f) - up * (r.y * 0.35f);
        float L = Mathf.Max(r.x, r.y);      // (the ends as long as the neck is thick)
        foreach (float s0 in new[] { -0.08f, 0.12f })
        {
            float s = s0 * L / 0.5f;
            var q = new[] { knot, knot + side * s - up * (0.25f * L / 0.5f) + axis * 0.08f, knot + side * (s * 1.6f) - up * (0.5f * L / 0.5f) + axis * 0.05f, knot + side * (s * 1.8f) - up * (0.62f * L / 0.5f) };
            Creature.Tube(mb, q, new[] { thick * 0.9f, thick * 0.85f, thick * 0.8f, thick * 0.75f }, t => t > 0.88f ? white : colour, 8, true);
        }
    }

    static Creature.Paint HidePaint(Look lk, float scale)
    {
        return (p, n, t) =>
        {
            // (the pale belly only underneath: from the flanks up it is the hide's colour. With the change over the flanks
            // the whole animal looked washed out)
            float dorsal = Smooth01(-0.8f, -0.15f, n.y);
            Color c = Color.Lerp(lk.belly, lk.skin, dorsal);
            // a darker saddle of blotches along the back, a speckle of scales everywhere
            float blot = Smooth01(0.58f, 0.7f, Creature.Noise(p * (1.4f / scale), lk.seed)) * Smooth01(0.1f, 0.6f, n.y);
            c = Color.Lerp(c, lk.dark, blot * 0.6f);
            float fine = Creature.Noise(p * (11f / scale), lk.seed + 7) - 0.5f;
            c *= 1f + fine * 0.1f;
            if (p.y < 0.12f * scale) c = Color.Lerp(c, lk.dark * 0.7f, 0.5f);      // the soles
            if (lk.cloth.HasValue && n.y > 0.5f && p.y > 1.2f * scale && Mathf.Abs(p.z) < 1.15f * scale) c = n.y < 0.58f ? B(212, 170, 58) : lk.cloth.Value;      // a fighter's cloth, gold at its edge
            c.a = 1f;
            return c;
        };
    }

    static Creature.Paint HeadPaint(Look lk, Vector3[] nostrils, float scale)
    {
        Creature.Paint hide = HidePaint(lk, scale);
        return (p, n, t) =>
        {
            Color c = hide(p, n, t);
            c = Color.Lerp(c, Color.Lerp(lk.belly, lk.skin, 0.4f), Smooth01(0.6f, 1f, t) * 0.5f);      // a paler muzzle
            foreach (Vector3 q in nostrils) if ((p - q).sqrMagnitude < 0.04f * 0.04f * scale * scale) c = B(30, 22, 20);
            c.a = 1f;
            return c;
        };
    }

    static Creature.Paint JawPaint(Look lk, float scale)
    {
        Creature.Paint hide = HidePaint(lk, scale);
        Color lip = B(110, 52, 52);
        return (p, n, t) => { Color c = hide(p, n, t); if (n.y > 0.55f) c = Color.Lerp(c, lip, 0.75f); c.a = 1f; return c; };      // the mouth's line, where the jaw meets the skull
    }

    // Builds one dinosaur of 'kind' (0 long-neck, 1 plated, 2 three-horned) under 'root' (its creature space). 'cell' is
    // the skin's grid (smaller: finer)
    internal static Made BuildDino(PuzzleBuilder b, Transform root, int kind, string meshName, Look lk, Material bare, Material glow, float cell)
    {
        var c = new Creature();
        int body = c.Bone("Body", -1, Vector3.zero);
        Creature.Paint hide = HidePaint(lk, 1f);
        var skullBits = new MeshBuilder(); var glowEyes = new MeshBuilder();
        Vector3 seat; int skull; Vector3 eyeAt; float eyeR; Vector3 neckBase; Vector2 neckR; Vector3 neckAxis; int neckBone;

        if (kind == 0)
        {
            // ---- the long-neck: a deep barrel of a body, pillar legs, a neck rising in a long S, a whip of a tail ----
            int hips = c.Bone("Hips", body, new Vector3(0f, 3.0f, -1.1f)), spine = c.Bone("Spine", hips, new Vector3(0f, 3.15f, 0f)), chest = c.Bone("Chest", spine, new Vector3(0f, 3.1f, 1.15f));
            int n1 = c.Bone("Neck 1", chest, new Vector3(0f, 3.45f, 1.85f)), n2 = c.Bone("Neck 2", n1, new Vector3(0f, 4.15f, 2.3f)), n3 = c.Bone("Neck 3", n2, new Vector3(0f, 4.9f, 2.7f)), n4 = c.Bone("Neck 4", n3, new Vector3(0f, 5.6f, 3.0f));
            skull = c.Bone("Skull", n4, new Vector3(0f, 6.15f, 3.22f));
            int jaw = c.Bone("Jaw", skull, new Vector3(0f, 6.02f, 3.2f));
            int t1 = c.Bone("Tail 1", hips, new Vector3(0f, 2.95f, -2.1f)), t2 = c.Bone("Tail 2", t1, new Vector3(0f, 2.6f, -3.0f)), t3 = c.Bone("Tail 3", t2, new Vector3(0f, 2.2f, -3.9f)), t4 = c.Bone("Tail 4", t3, new Vector3(0f, 1.8f, -4.8f)), t5 = c.Bone("Tail 5", t4, new Vector3(0f, 1.45f, -5.6f));
            float[] tz = { -2.5f, -1.8f, -1.0f, -0.1f, 0.8f, 1.6f, 2.25f }, ty = { 2.85f, 2.98f, 3.0f, 2.95f, 2.98f, 3.05f, 3.15f }, rx = { 0.62f, 0.98f, 1.18f, 1.22f, 1.12f, 0.92f, 0.66f }, ry = { 0.6f, 0.92f, 1.08f, 1.12f, 1.04f, 0.88f, 0.66f };
            Torso(c, tz, ty, rx, ry, new[] { hips, hips, hips, spine, chest, chest, chest }, hide);
            // a ridge of knobs along the spine
            var rp = new List<Vector3>(); var rr = new List<Vector2>(); var rb = new List<int>();
            for (int i = 0; i <= 16; i++)
            {
                float z = Mathf.Lerp(-2.3f, 2.0f, i / 16f);
                float top = Interp(tz, ty, z) + Interp(tz, ry, z) - 0.06f;
                rp.Add(new Vector3(0f, top, z)); float k = i % 2 == 0 ? 0.15f : 0.08f; rr.Add(new Vector2(k * 0.9f, k)); rb.Add(z < -0.5f ? hips : z < 0.6f ? spine : chest);
            }
            c.Shape(rp.ToArray(), rr.ToArray(), rb.ToArray(), 0.1f, (p, n, t) => Color.Lerp(lk.dark, lk.skin, 0.25f));
            c.Shape(new[] { new Vector3(0f, 3.05f, 1.55f), new Vector3(0f, 3.45f, 1.9f), new Vector3(0f, 3.95f, 2.2f), new Vector3(0f, 4.55f, 2.5f), new Vector3(0f, 5.15f, 2.78f), new Vector3(0f, 5.7f, 3.0f), new Vector3(0f, 6.1f, 3.16f) },
                    new[] { new Vector2(0.66f, 0.72f), new Vector2(0.56f, 0.6f), new Vector2(0.47f, 0.5f), new Vector2(0.4f, 0.42f), new Vector2(0.34f, 0.36f), new Vector2(0.3f, 0.31f), new Vector2(0.27f, 0.28f) },
                    new[] { chest, n1, n1, n2, n3, n4, n4 }, 0.35f, hide);
            Vector3[] nostrils = { new Vector3(-0.07f, 6.27f, 3.82f), new Vector3(0.07f, 6.27f, 3.82f) };
            c.Shape(new[] { new Vector3(0f, 6.32f, 3.06f), new Vector3(0f, 6.34f, 3.3f), new Vector3(0f, 6.26f, 3.55f), new Vector3(0f, 6.17f, 3.76f) },
                    new[] { new Vector2(0.27f, 0.27f), new Vector2(0.27f, 0.25f), new Vector2(0.22f, 0.19f), new Vector2(0.16f, 0.13f) }, new[] { skull, skull, skull, skull }, 0.18f, HeadPaint(lk, nostrils, 1f));
            c.Shape(new[] { new Vector3(0f, 6.07f, 3.18f), new Vector3(0f, 6.03f, 3.45f), new Vector3(0f, 6.01f, 3.68f) }, new[] { new Vector2(0.2f, 0.11f), new Vector2(0.17f, 0.09f), new Vector2(0.12f, 0.07f) }, new[] { jaw, jaw, jaw }, 0.05f, JawPaint(lk, 1f));
            c.Shape(new[] { new Vector3(0f, 2.95f, -1.9f), new Vector3(0f, 2.85f, -2.4f), new Vector3(0f, 2.55f, -3.1f), new Vector3(0f, 2.15f, -3.95f), new Vector3(0f, 1.75f, -4.8f), new Vector3(0f, 1.42f, -5.55f), new Vector3(0f, 1.2f, -6.2f) },
                    new[] { new Vector2(0.6f, 0.62f), new Vector2(0.5f, 0.52f), new Vector2(0.4f, 0.4f), new Vector2(0.3f, 0.3f), new Vector2(0.2f, 0.2f), new Vector2(0.12f, 0.12f), new Vector2(0.05f, 0.05f) },
                    new[] { hips, t1, t2, t3, t4, t5, t5 }, 0.3f, hide);
            foreach (float s in new[] { -1f, 1f })
            {
                Leg(c, "F", chest, s, new Vector3(0.72f, 2.85f, 1.2f), new Vector3(0.8f, 1.5f, 1.12f), new Vector3(0.8f, 0.36f, 1.2f), new Vector2(0.46f, 0.5f), new Vector2(0.33f, 0.35f), new Vector2(0.3f, 0.31f), new Vector2(0.36f, 0.38f), 0.32f, hide);
                Leg(c, "B", hips, s, new Vector3(0.72f, 2.85f, -1.15f), new Vector3(0.82f, 1.55f, -0.98f), new Vector3(0.82f, 0.38f, -1.18f), new Vector2(0.52f, 0.6f), new Vector2(0.35f, 0.37f), new Vector2(0.3f, 0.31f), new Vector2(0.37f, 0.39f), 0.34f, hide);
            }
            eyeAt = new Vector3(0.235f, 6.36f, 3.36f); eyeR = 0.07f;
            neckBase = new Vector3(0f, 4.25f, 2.36f); neckR = new Vector2(0.46f, 0.49f); neckAxis = new Vector3(0f, 0.86f, 0.5f); neckBone = n2;
            seat = new Vector3(0f, Interp(tz, ty, 0.55f) + Interp(tz, ry, 0.55f) + 0.06f, 0.55f);
            c.Hit("Hit Body", spine, new Vector3(0f, 2.95f, -0.1f), new Vector3(2.4f, 2.2f, 4.8f));
            c.Hit("Hit Neck", n2, new Vector3(0f, 4.6f, 2.5f), new Vector3(0.9f, 2.6f, 1.2f));
            c.Hit("Hit Head", skull, new Vector3(0f, 6.25f, 3.4f), new Vector3(0.6f, 0.6f, 0.9f));
            c.Hit("Hit Tail", t2, new Vector3(0f, 2.2f, -4.0f), new Vector3(0.9f, 1.4f, 4.4f));
            c.Hit("Hit Mount", body, new Vector3(0f, 0.75f, -0.1f), new Vector3(2.5f, 6.5f, 4.6f));
            if (lk.hat)
            {
                Color red = B(200, 30, 36), white = B(242, 240, 236);
                var hat = new MeshBuilder();
                Creature.Tube(hat, new[] { new Vector3(0f, 6.5f, 3.18f), new Vector3(0f, 6.82f, 3.04f), new Vector3(0f, 7.05f, 2.84f), new Vector3(0.04f, 7.1f, 2.62f), new Vector3(0.07f, 7.02f, 2.46f) },
                             new[] { 0.25f, 0.18f, 0.11f, 0.05f, 0.01f }, t => Color.Lerp(red, red * 0.75f, t), 14, true);
                var brim = new Vector3[25];
                for (int i = 0; i <= 24; i++) { float a = 2f * Mathf.PI * i / 24; brim[i] = new Vector3(Mathf.Cos(a) * 0.27f, 6.5f, 3.18f + Mathf.Sin(a) * 0.27f); }
                var brimR = new float[25]; for (int i = 0; i <= 24; i++) brimR[i] = 0.075f;
                Creature.Tube(hat, brim, brimR, t => white, 10);
                Creature.Ellipsoid(hat, new Vector3(0.08f, 6.98f, 2.42f), Vector3.one * 0.1f, Quaternion.identity, u => white, 12, 8);
                c.Detail(hat, skull);
            }
        }
        else if (kind == 1)
        {
            // ---- the plated one: high over the hips, low at the shoulders, a small low head, plates in two rows ----
            int hips = c.Bone("Hips", body, new Vector3(0f, 2.05f, -0.85f)), spine = c.Bone("Spine", hips, new Vector3(0f, 2.1f, 0.05f)), chest = c.Bone("Chest", spine, new Vector3(0f, 1.8f, 0.9f));
            int n1 = c.Bone("Neck 1", chest, new Vector3(0f, 1.65f, 1.45f)), n2 = c.Bone("Neck 2", n1, new Vector3(0f, 1.45f, 1.9f));
            skull = c.Bone("Skull", n2, new Vector3(0f, 1.27f, 2.22f));
            int jaw = c.Bone("Jaw", skull, new Vector3(0f, 1.14f, 2.24f));
            int t1 = c.Bone("Tail 1", hips, new Vector3(0f, 1.95f, -1.75f)), t2 = c.Bone("Tail 2", t1, new Vector3(0f, 1.75f, -2.45f)), t3 = c.Bone("Tail 3", t2, new Vector3(0f, 1.5f, -3.1f)), t4 = c.Bone("Tail 4", t3, new Vector3(0f, 1.3f, -3.65f));
            float[] tz = { -2.0f, -1.4f, -0.6f, 0.2f, 0.95f, 1.5f }, ty = { 1.75f, 1.98f, 2.05f, 1.95f, 1.75f, 1.6f }, rx = { 0.55f, 0.82f, 0.95f, 0.92f, 0.78f, 0.55f }, ry = { 0.55f, 0.78f, 0.86f, 0.82f, 0.68f, 0.5f };
            Torso(c, tz, ty, rx, ry, new[] { hips, hips, hips, spine, chest, chest }, hide);
            c.Shape(new[] { new Vector3(0f, 1.75f, 1.35f), new Vector3(0f, 1.62f, 1.62f), new Vector3(0f, 1.48f, 1.88f), new Vector3(0f, 1.35f, 2.1f) },
                    new[] { new Vector2(0.45f, 0.5f), new Vector2(0.36f, 0.4f), new Vector2(0.28f, 0.3f), new Vector2(0.23f, 0.24f) }, new[] { chest, n1, n2, n2 }, 0.25f, hide);
            Vector3[] nostrils = { new Vector3(-0.05f, 1.27f, 2.73f), new Vector3(0.05f, 1.27f, 2.73f) };
            c.Shape(new[] { new Vector3(0f, 1.35f, 2.2f), new Vector3(0f, 1.31f, 2.45f), new Vector3(0f, 1.21f, 2.68f) }, new[] { new Vector2(0.2f, 0.19f), new Vector2(0.19f, 0.16f), new Vector2(0.12f, 0.1f) }, new[] { skull, skull, skull }, 0.12f, HeadPaint(lk, nostrils, 0.7f));
            c.Shape(new[] { new Vector3(0f, 1.15f, 2.28f), new Vector3(0f, 1.12f, 2.62f) }, new[] { new Vector2(0.14f, 0.07f), new Vector2(0.1f, 0.05f) }, new[] { jaw, jaw }, 0.04f, JawPaint(lk, 0.7f));
            float[] kz = { -1.6f, -2.05f, -2.6f, -3.15f, -3.7f, -4.05f }, ky = { 1.95f, 1.88f, 1.68f, 1.48f, 1.3f, 1.2f }, kr = { 0.5f, 0.4f, 0.3f, 0.2f, 0.12f, 0.06f };
            var tp = new Vector3[6]; var tr = new Vector2[6];
            for (int i = 0; i < 6; i++) { tp[i] = new Vector3(0f, ky[i], kz[i]); tr[i] = new Vector2(kr[i], kr[i] * 1.08f); }
            c.Shape(tp, tr, new[] { hips, t1, t2, t3, t4, t4 }, 0.28f, hide);
            foreach (float s in new[] { -1f, 1f })
            {
                Leg(c, "F", chest, s, new Vector3(0.52f, 1.55f, 0.95f), new Vector3(0.58f, 0.92f, 1.0f), new Vector3(0.58f, 0.26f, 1.05f), new Vector2(0.32f, 0.36f), new Vector2(0.23f, 0.25f), new Vector2(0.21f, 0.22f), new Vector2(0.24f, 0.25f), 0.24f, hide);
                Leg(c, "B", hips, s, new Vector3(0.58f, 1.9f, -0.85f), new Vector3(0.62f, 1.05f, -0.62f), new Vector3(0.62f, 0.27f, -0.88f), new Vector2(0.42f, 0.5f), new Vector2(0.25f, 0.27f), new Vector2(0.22f, 0.23f), new Vector2(0.25f, 0.26f), 0.28f, hide);
            }
            // the plates, alternating either side of the spine, tallest over the hips; none over the shoulders, where a
            // rider sits, on a rideable one
            var plates = new Dictionary<int, MeshBuilder>();
            float zEnd = lk.rideable ? 0.35f : 1.25f;
            int count = lk.rideable ? 11 : 13;
            for (int i = 0; i < count; i++)
            {
                float z = Mathf.Lerp(-3.0f, zEnd, i / (float)(count - 1));
                bool onTail = z < -1.9f;
                float top = onTail ? Interp(Reverse(kz), Reverse(ky), z) + Interp(Reverse(kz), Reverse(kr), z) * 1.08f : Interp(tz, ty, z) + Interp(tz, ry, z);
                float h = 0.3f + 0.48f * Mathf.Exp(-Sq((z + 0.7f) / 1.25f)), w = h * 0.85f;
                float side = i % 2 == 0 ? -1f : 1f;
                Vector3 foot = new Vector3(side * 0.07f, top - 0.08f, z);
                Vector3 ay = Quaternion.AngleAxis(side * -9f, Vector3.forward) * Vector3.up, ax = Vector3.forward;
                var outline = new Vector2[10];
                for (int k = 0; k < 10; k++)
                {
                    float a = Mathf.PI * k / 9f;      // round the top, from the back to the front
                    float rad = 1f - 0.12f * Mathf.Abs(Mathf.Sin(a * 2f));
                    outline[k] = new Vector2(-Mathf.Cos(a) * w * 0.5f * rad, Mathf.Sin(a) * h * rad + (k == 0 || k == 9 ? -0.06f : 0f));
                }
                int bone = onTail ? (z < -2.7f ? t2 : t1) : z < -0.4f ? hips : z < 0.6f ? spine : chest;
                if (!plates.TryGetValue(bone, out MeshBuilder pm)) plates[bone] = pm = new MeshBuilder();
                Color baseC = Color.Lerp(lk.dark, lk.skin, 0.3f), tip = lk.accent, rim = Color.Lerp(lk.accent, Color.white, 0.35f);
                Creature.Slab(pm, outline, foot, ax, ay, 0.07f, q => { float u = Mathf.Clamp01(q.y / h); Color cc = Color.Lerp(baseC, tip, Smooth01(0.15f, 0.8f, u)); if (u > 0.9f) cc = Color.Lerp(cc, rim, 0.6f); cc.a = 1f; return cc; });
            }
            foreach (var kv in plates) c.Detail(kv.Value, kv.Key);
            // the tail's four spikes
            var spikes = new MeshBuilder();
            Color bone2 = B(222, 212, 188);
            foreach (Vector3 dir in new[] { new Vector3(-0.75f, 0.35f, -0.55f), new Vector3(0.75f, 0.35f, -0.55f), new Vector3(-0.62f, 0.45f, -0.15f), new Vector3(0.62f, 0.45f, -0.15f) })
            {
                Vector3 at = new Vector3(0f, 1.32f, dir.z < -0.3f ? -3.75f : -3.5f);
                Creature.Tube(spikes, new[] { at, at + dir.normalized * 0.3f, at + dir.normalized * 0.55f }, new[] { 0.065f, 0.035f, 0f }, t => Color.Lerp(bone2 * 0.8f, bone2, t), 8, false);
            }
            c.Detail(spikes, t4);
            eyeAt = new Vector3(0.165f, 1.35f, 2.42f); eyeR = 0.048f;
            neckBase = new Vector3(0f, 1.56f, 1.74f); neckR = new Vector2(0.33f, 0.36f); neckAxis = new Vector3(0f, -0.45f, 1f); neckBone = n1;
            seat = new Vector3(0f, Interp(tz, ty, 1.0f) + Interp(tz, ry, 1.0f) + 0.02f, 1.0f);
            c.Hit("Hit Body", spine, new Vector3(0f, 2.0f, -0.2f), new Vector3(1.9f, 1.8f, 3.6f));
            c.Hit("Hit Neck", n1, new Vector3(0f, 1.55f, 1.75f), new Vector3(0.7f, 0.7f, 0.8f));
            c.Hit("Hit Head", skull, new Vector3(0f, 1.27f, 2.45f), new Vector3(0.42f, 0.42f, 0.7f));
            c.Hit("Hit Tail", t2, new Vector3(0f, 1.6f, -2.8f), new Vector3(0.8f, 1.0f, 2.4f));
            c.Hit("Hit Mount", body, new Vector3(0f, 0.2f, -0.2f), new Vector3(2.0f, 5.4f, 3.8f));
        }
        else
        {
            // ---- the three-horned: a broad barrel of a body, a great head with its frill and horns, a beak ----
            int hips = c.Bone("Hips", body, new Vector3(0f, 1.75f, -0.85f)), spine = c.Bone("Spine", hips, new Vector3(0f, 1.8f, 0.05f)), chest = c.Bone("Chest", spine, new Vector3(0f, 1.7f, 0.9f));
            int n1 = c.Bone("Neck 1", chest, new Vector3(0f, 1.72f, 1.4f));
            skull = c.Bone("Skull", n1, new Vector3(0f, 1.8f, 1.8f));
            int jaw = c.Bone("Jaw", skull, new Vector3(0f, 1.55f, 1.92f));
            int t1 = c.Bone("Tail 1", hips, new Vector3(0f, 1.65f, -1.65f)), t2 = c.Bone("Tail 2", t1, new Vector3(0f, 1.45f, -2.25f)), t3 = c.Bone("Tail 3", t2, new Vector3(0f, 1.2f, -2.85f));
            float[] tz = { -1.85f, -1.3f, -0.5f, 0.3f, 1.0f, 1.5f }, ty = { 1.55f, 1.7f, 1.75f, 1.72f, 1.62f, 1.55f }, rx = { 0.62f, 0.92f, 1.05f, 1.02f, 0.88f, 0.66f }, ry = { 0.6f, 0.85f, 0.95f, 0.93f, 0.82f, 0.62f };
            Torso(c, tz, ty, rx, ry, new[] { hips, hips, hips, spine, chest, chest }, hide);
            c.Shape(new[] { new Vector3(0f, 1.65f, 1.35f), new Vector3(0f, 1.72f, 1.55f), new Vector3(0f, 1.78f, 1.75f) }, new[] { new Vector2(0.55f, 0.58f), new Vector2(0.48f, 0.5f), new Vector2(0.44f, 0.45f) }, new[] { chest, n1, n1 }, 0.3f, hide);
            Vector3[] nostrils = { new Vector3(-0.08f, 1.6f, 2.68f), new Vector3(0.08f, 1.6f, 2.68f) };
            Creature.Paint headP = HeadPaint(lk, nostrils, 1f);
            c.Shape(new[] { new Vector3(0f, 1.88f, 1.78f), new Vector3(0f, 1.86f, 2.12f), new Vector3(0f, 1.72f, 2.45f), new Vector3(0f, 1.56f, 2.7f), new Vector3(0f, 1.45f, 2.85f) },
                    new[] { new Vector2(0.42f, 0.42f), new Vector2(0.4f, 0.4f), new Vector2(0.3f, 0.31f), new Vector2(0.17f, 0.19f), new Vector2(0.08f, 0.09f) }, new[] { skull, skull, skull, skull, skull }, 0.2f,
                    (p, n, t) => { Color cc = headP(p, n, t); if (t > 0.78f) cc = Color.Lerp(cc, B(64, 56, 50), Smooth01(0.78f, 0.9f, t)); cc.a = 1f; return cc; });      // a dark horny beak
            c.Shape(new[] { new Vector3(0f, 1.55f, 1.95f), new Vector3(0f, 1.45f, 2.35f), new Vector3(0f, 1.38f, 2.62f) }, new[] { new Vector2(0.3f, 0.16f), new Vector2(0.22f, 0.12f), new Vector2(0.11f, 0.07f) }, new[] { jaw, jaw, jaw }, 0.05f, JawPaint(lk, 1f));
            foreach (float sx in new[] { -1f, 1f })
            {
                // a heavy brow over each eye, and a cheek that juts out into a point
                c.Shape(new[] { new Vector3(0.2f * sx, 2.12f, 2.05f), new Vector3(0.3f * sx, 2.08f, 2.27f), new Vector3(0.3f * sx, 2.0f, 2.42f) }, new[] { new Vector2(0.09f, 0.08f), new Vector2(0.08f, 0.07f), new Vector2(0.05f, 0.05f) }, new[] { skull, skull, skull }, 0.12f, headP);
                c.Shape(new[] { new Vector3(0.3f * sx, 1.7f, 1.95f), new Vector3(0.44f * sx, 1.62f, 2.02f), new Vector3(0.56f * sx, 1.55f, 2.02f) }, new[] { new Vector2(0.13f, 0.13f), new Vector2(0.09f, 0.09f), new Vector2(0.035f, 0.035f) }, new[] { skull, skull, skull }, 0.14f, headP);
            }
            // the beak's hook
            c.Shape(new[] { new Vector3(0f, 1.52f, 2.78f), new Vector3(0f, 1.44f, 2.9f), new Vector3(0f, 1.33f, 2.95f) }, new[] { new Vector2(0.09f, 0.09f), new Vector2(0.06f, 0.07f), new Vector2(0.025f, 0.03f) }, new[] { skull, skull, skull }, 0.06f, (p, n, t) => B(58, 50, 46));
            c.Shape(new[] { new Vector3(0f, 1.62f, -1.55f), new Vector3(0f, 1.58f, -1.95f), new Vector3(0f, 1.42f, -2.45f), new Vector3(0f, 1.22f, -2.95f), new Vector3(0f, 1.05f, -3.35f) },
                    new[] { new Vector2(0.5f, 0.52f), new Vector2(0.42f, 0.44f), new Vector2(0.3f, 0.3f), new Vector2(0.18f, 0.18f), new Vector2(0.07f, 0.07f) }, new[] { hips, t1, t2, t3, t3 }, 0.28f, hide);
            foreach (float s in new[] { -1f, 1f })
            {
                Leg(c, "F", chest, s, new Vector3(0.6f, 1.45f, 0.95f), new Vector3(0.7f, 0.82f, 0.9f), new Vector3(0.7f, 0.28f, 1.0f), new Vector2(0.38f, 0.42f), new Vector2(0.26f, 0.28f), new Vector2(0.24f, 0.25f), new Vector2(0.28f, 0.29f), 0.28f, hide);
                Leg(c, "B", hips, s, new Vector3(0.62f, 1.6f, -0.85f), new Vector3(0.68f, 0.9f, -0.68f), new Vector3(0.68f, 0.29f, -0.9f), new Vector2(0.46f, 0.54f), new Vector2(0.27f, 0.29f), new Vector2(0.24f, 0.25f), new Vector2(0.28f, 0.29f), 0.3f, hide);
            }
            // the frill: a broad scalloped shield behind the head, leaning back, with two pale eye-spots
            var frill = new MeshBuilder();
            const int fn = 26;
            var outline = new Vector2[fn + 2];
            for (int k = 0; k <= fn; k++)
            {
                float a = Mathf.Lerp(-1.75f, 1.75f, k / (float)fn);      // radians from straight up
                float rad = 1f + 0.07f * Mathf.Cos(a * 11f);
                outline[k] = new Vector2(Mathf.Sin(a) * 0.9f * rad, 0.1f + Mathf.Cos(a) * 0.72f * rad);
            }
            outline[fn + 1] = new Vector2(0f, -0.2f);
            Vector3 fo = new Vector3(0f, 1.95f, 1.62f), fay = new Vector3(0f, 0.7f, -0.71f).normalized;
            Color inner = Color.Lerp(lk.skin, lk.dark, 0.2f), outer = lk.accent, spotC = Color.Lerp(lk.accent, Color.white, 0.6f);
            Creature.Slab(frill, outline, fo, Vector3.right, fay, 0.08f, q =>
            {
                float rr = new Vector2(q.x / 0.9f, (q.y - 0.1f) / 0.72f).magnitude;
                Color cc = Color.Lerp(inner, outer, Smooth01(0.35f, 0.85f, rr));
                if (rr > 0.94f) cc = Color.Lerp(cc, lk.dark, 0.5f);
                foreach (float sx in new[] { -0.42f, 0.42f }) if ((q - new Vector2(sx, 0.5f)).magnitude < 0.14f) cc = spotC;
                cc.a = 1f; return cc;
            }, 0.35f);
            // knobs along the frill's rim
            for (int k = 1; k < fn; k += 2)
            {
                Vector2 q = outline[k] * 1.0f;
                Vector3 at = fo + Vector3.right * q.x + fay * q.y + Vector3.Cross(Vector3.right, fay).normalized * (0.35f * q.x * q.x);
                Creature.Ellipsoid(frill, at, new Vector3(0.05f, 0.05f, 0.05f), Quaternion.identity, u => Color.Lerp(lk.dark, lk.accent, 0.4f), 8, 5);
            }
            c.Detail(frill, skull);
            var horns = new MeshBuilder();
            Color horn = B(232, 222, 198), hornBase = B(150, 138, 118);
            foreach (float sx in new[] { -1f, 1f })
                Creature.Tube(horns, new[] { new Vector3(0.24f * sx, 2.04f, 2.1f), new Vector3(0.28f * sx, 2.3f, 2.42f), new Vector3(0.32f * sx, 2.45f, 2.82f), new Vector3(0.33f * sx, 2.5f, 3.02f) }, new[] { 0.09f, 0.06f, 0.025f, 0f }, t => Color.Lerp(hornBase, horn, Smooth01(0f, 0.4f, t)), 10, false);
            Creature.Tube(horns, new[] { new Vector3(0f, 1.74f, 2.58f), new Vector3(0f, 1.9f, 2.7f), new Vector3(0f, 2.03f, 2.8f) }, new[] { 0.075f, 0.04f, 0f }, t => Color.Lerp(hornBase, horn, Smooth01(0f, 0.4f, t)), 10, false);
            c.Detail(horns, skull);
            eyeAt = new Vector3(0.33f, 1.95f, 2.24f); eyeR = 0.062f;
            neckBase = new Vector3(0f, 1.66f, 1.4f); neckR = new Vector2(0.62f, 0.66f); neckAxis = Vector3.forward; neckBone = n1;
            seat = new Vector3(0f, Interp(tz, ty, 0.1f) + Interp(tz, ry, 0.1f) + 0.02f, 0.1f);
            c.Hit("Hit Body", spine, new Vector3(0f, 1.72f, -0.15f), new Vector3(2.1f, 1.9f, 3.4f));
            c.Hit("Hit Neck", n1, new Vector3(0f, 1.72f, 1.5f), new Vector3(1.0f, 1.0f, 0.6f));
            c.Hit("Hit Head", skull, new Vector3(0f, 1.85f, 2.15f), new Vector3(2.0f, 1.6f, 1.6f));
            c.Hit("Hit Tail", t2, new Vector3(0f, 1.35f, -2.5f), new Vector3(0.8f, 0.9f, 1.8f));
            c.Hit("Hit Mount", body, new Vector3(0f, 0.25f, -0.15f), new Vector3(2.2f, 5.6f, 3.6f));
        }

        // eyes, lids and the red eyes of a chase
        foreach (float s in new[] { -1f, 1f })
        {
            Vector3 at = new Vector3(eyeAt.x * s, eyeAt.y, eyeAt.z);
            Vector3 look = new Vector3(s * 0.86f, 0.1f, 0.5f);
            Eye(c, skull, s < 0f ? "L" : "R", at, look, eyeR, lk, skullBits);
            Kit.AddGlow(glowEyes, at + look.normalized * (eyeR * 0.5f), Vector3.one * (eyeR * 2.3f), 0f, new Color(1f, 0.08f, 0.04f), s);
        }
        c.Detail(skullBits, skull);
        if (kind != 2)      // (the three-horned's short neck is under its frill: a scarf there stood over its head like a halo)
        {
            var scarfMesh = new MeshBuilder();
            Scarf(scarfMesh, neckBase, neckAxis, neckR, kind == 0 ? 0.09f : 0.07f, lk.scarf);
            c.Detail(scarfMesh, neckBone);
        }

        Made made = new Made { built = c.Build(b, root, meshName, bare, cell), seat = seat };
        made.skull = made.built.bones[skull];
        Piece eyes = b.MeshPiece(meshName + " Angry Eyes", glowEyes.ToMesh(), glow, false);
        eyes.Go.name = "Angry Eyes";
        eyes.Transform.SetParent(root, false);
        eyes.Transform.SetParent(made.skull, true);
        eyes.Go.SetActive(false);
        Debug.Log("[BWM] " + meshName + ": " + made.built.vertices + " vertices on " + made.built.bones.Length + " bones");
        return made;
    }

    static void Torso(Creature c, float[] z, float[] y, float[] rx, float[] ry, int[] bones, Creature.Paint paint)
    {
        var p = new Vector3[z.Length]; var r = new Vector2[z.Length];
        for (int i = 0; i < z.Length; i++) { p[i] = new Vector3(0f, y[i], z[i]); r[i] = new Vector2(rx[i], ry[i]); }
        c.Shape(p, r, bones, 0.3f, paint);
    }

    static float Interp(float[] xs, float[] ys, float x)
    {
        if (x <= xs[0]) return ys[0];
        for (int i = 0; i < xs.Length - 1; i++) if (x <= xs[i + 1]) return Mathf.Lerp(ys[i], ys[i + 1], (x - xs[i]) / (xs[i + 1] - xs[i]));
        return ys[ys.Length - 1];
    }
    static float[] Reverse(float[] a) { var r = (float[])a.Clone(); Array.Reverse(r); return r; }
    static float Sq(float x) => x * x;
}
