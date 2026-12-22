// Smooth and bevelled pieces for detailed models (the vehicles, 2026-12-10; the user: "significant visual upgrades for all
// generated models"): surfaces P(u, v) with their own normals, chamfered boxes, cylinders and cones, tori (tyres, steering
// wheels), discs, aerofoils (wings, fins, blades). All write into a MeshBuilder; every face is turned by Creature.SQuad to
// the side its normals point. Colours keep their alpha (BWM/Snowy reads it as how much snow a face may take: Kit.Dry is 0),
// so shade them with Shade, never by multiplying the Color (that scales the alpha too).
using System;
using UnityEngine;

namespace Bwm
{
    public static class Shapes
    {
        public static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
        public static Color Mix(Color a, Color b, float t) { Color c = Color.Lerp(a, b, t); c.a = Mathf.Lerp(a.a, b.a, t); return c; }

        static Vector3 Any(Vector3 axis) => Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right;

        // ---- a surface P(u, v), u and v from 0 to 1, nu x nv quads; normals from the surface, turned away from inside(u, v)
        // when given (then flip turns them in: the inner skin of a shell) ----
        public static void Surface(MeshBuilder mb, Func<float, float, Vector3> P, int nu, int nv, Func<float, float, Color> col, Func<float, float, Vector3> inside = null, bool flip = false)
        {
            Vector3 Raw(float u, float v, float e)
            {
                float u0 = Mathf.Clamp01(u - e), u1 = Mathf.Clamp01(u + e), v0 = Mathf.Clamp01(v - e), v1 = Mathf.Clamp01(v + e);
                return Vector3.Cross(P(u1, v) - P(u0, v), P(u, v1) - P(u, v0));
            }
            Vector3 N(float u, float v)
            {
                Vector3 n = Raw(u, v, 1e-3f);
                // (a tip, where a whole row meets in one point: take the normal a little way in)
                if (n.sqrMagnitude < 1e-12f) n = Raw(u < 0.5f ? u + 0.03f : u - 0.03f, v, 1e-3f);
                if (n.sqrMagnitude < 1e-12f) n = Raw(u, v < 0.5f ? v + 0.03f : v - 0.03f, 1e-3f);
                if (n.sqrMagnitude < 1e-12f) return Vector3.up;
                n /= n.magnitude;      // (not Normalize: it makes nothing of a vector under 1e-5 long, and the middle of a small drift had no normal)
                if (inside != null && Vector3.Dot(n, P(u, v) - inside(u, v)) < 0f) n = -n;
                return flip ? -n : n;
            }
            var pts = new Vector3[nu + 1, nv + 1]; var nrm = new Vector3[nu + 1, nv + 1]; var cs = new Color[nu + 1, nv + 1];
            for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    float u = i / (float)nu, v = j / (float)nv;
                    pts[i, j] = P(u, v); nrm[i, j] = N(u, v); cs[i, j] = col(u, v);
                }
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                    Creature.SQuad(mb, pts[i, j], pts[i + 1, j], pts[i + 1, j + 1], pts[i, j + 1], nrm[i, j], nrm[i + 1, j], nrm[i + 1, j + 1], nrm[i, j + 1], cs[i, j], cs[i + 1, j], cs[i + 1, j + 1], cs[i, j + 1]);
        }

        // a unit superellipse (n 2: a circle; higher: squarer), angle in radians
        public static Vector2 Super(float a, float n)
        {
            float c = Mathf.Cos(a), s = Mathf.Sin(a), e = 2f / n;
            return new Vector2(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e), Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e));
        }

        // ---- a box with its edges chamfered by 'bevel', about its middle, turned by rot; flat faces ----
        public static void Bevel(MeshBuilder mb, Vector3 centre, Vector3 size, float bevel, Color col, Quaternion rot)
        {
            Vector3 h = size * 0.5f;
            float b = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.9f);
            float X = h.x, Y = h.y, Z = h.z, x = h.x - b, y = h.y - b, z = h.z - b;
            Vector3 W(float px, float py, float pz) => centre + rot * new Vector3(px, py, pz);
            void F(Vector3 a, Vector3 bb, Vector3 c, Vector3 d, Vector3 n) { n = rot * n.normalized; Creature.SQuad(mb, a, bb, c, d, n, n, n, n, col, col, col, col); }
            foreach (int s in new[] { -1, 1 })
            {
                F(W(s * X, -y, -z), W(s * X, y, -z), W(s * X, y, z), W(s * X, -y, z), new Vector3(s, 0f, 0f));
                F(W(-x, s * Y, -z), W(x, s * Y, -z), W(x, s * Y, z), W(-x, s * Y, z), new Vector3(0f, s, 0f));
                F(W(-x, -y, s * Z), W(x, -y, s * Z), W(x, y, s * Z), W(-x, y, s * Z), new Vector3(0f, 0f, s));
            }
            if (b <= 1e-5f) return;
            foreach (int p in new[] { -1, 1 })
                foreach (int q in new[] { -1, 1 })
                {
                    F(W(p * X, q * y, -z), W(p * X, q * y, z), W(p * x, q * Y, z), W(p * x, q * Y, -z), new Vector3(p, q, 0f));      // along z
                    F(W(p * X, -y, q * z), W(p * X, y, q * z), W(p * x, y, q * Z), W(p * x, -y, q * Z), new Vector3(p, 0f, q));      // along y
                    F(W(-x, p * Y, q * z), W(x, p * Y, q * z), W(x, p * y, q * Z), W(-x, p * y, q * Z), new Vector3(0f, p, q));      // along x
                }
            foreach (int sx in new[] { -1, 1 })
                foreach (int sy in new[] { -1, 1 })
                    foreach (int sz in new[] { -1, 1 })
                    {
                        Vector3 a = W(sx * X, sy * y, sz * z), bb = W(sx * x, sy * Y, sz * z), c = W(sx * x, sy * y, sz * Z);
                        Vector3 n = rot * new Vector3(sx, sy, sz).normalized;
                        Creature.SQuad(mb, a, bb, c, c, n, n, n, n, col, col, col, col);
                    }
        }

        // the same, given as Kit.AddBox is: the middle of its underside and a turn about y
        public static void BevelFoot(MeshBuilder mb, Vector3 foot, Vector3 size, float bevel, Color col, float yaw = 0f)
            => Bevel(mb, foot + Vector3.up * (size.y * 0.5f), size, bevel, col, Quaternion.Euler(0f, yaw, 0f));

        // ---- a cylinder or cone from a (radius ra) to b (radius rb), smooth sides, flat caps ----
        public static void Cyl(MeshBuilder mb, Vector3 a, Vector3 b, float ra, float rb, Color col, int seg = 12, bool capA = true, bool capB = true, Color? capCol = null)
        {
            Vector3 t = b - a; float len = t.magnitude;
            if (len < 1e-5f) return;
            t /= len;
            Vector3 s = Vector3.Cross(Any(t), t).normalized, u = Vector3.Cross(t, s);
            float slope = (ra - rb) / len;
            Color cc = capCol ?? col;
            for (int k = 0; k < seg; k++)
            {
                float a0 = 2f * Mathf.PI * k / seg, a1 = 2f * Mathf.PI * (k + 1) / seg;
                Vector3 d0 = s * Mathf.Cos(a0) + u * Mathf.Sin(a0), d1 = s * Mathf.Cos(a1) + u * Mathf.Sin(a1);
                Vector3 n0 = (d0 + t * slope).normalized, n1 = (d1 + t * slope).normalized;
                Creature.SQuad(mb, a + d0 * ra, a + d1 * ra, b + d1 * rb, b + d0 * rb, n0, n1, n1, n0, col, col, col, col);
                if (capA && ra > 0f) Creature.SQuad(mb, a, a + d1 * ra, a + d0 * ra, a, -t, -t, -t, -t, cc, cc, cc, cc);
                if (capB && rb > 0f) Creature.SQuad(mb, b, b + d0 * rb, b + d1 * rb, b, t, t, t, t, cc, cc, cc, cc);
            }
        }

        // ---- a torus about 'axis' (a tyre, a steering wheel, a wreath): ring radius R, tube radius r ----
        public static void Torus(MeshBuilder mb, Vector3 c, Vector3 axis, float R, float r, Color col, int segR = 20, int segr = 8, float from = 0f, float to = 2f * Mathf.PI)
        {
            axis.Normalize();
            Vector3 s = Vector3.Cross(Any(axis), axis).normalized, u = Vector3.Cross(axis, s);
            Surface(mb, (p, q) =>
            {
                float a = Mathf.Lerp(from, to, p), b = 2f * Mathf.PI * q;
                Vector3 radial = s * Mathf.Cos(a) + u * Mathf.Sin(a);
                return c + radial * (R + r * Mathf.Cos(b)) + axis * (r * Mathf.Sin(b));
            }, segR, segr, (p, q) => col, (p, q) =>
            {
                float a = Mathf.Lerp(from, to, p);
                return c + (s * Mathf.Cos(a) + u * Mathf.Sin(a)) * R;
            });
        }

        // ---- a flat disc facing 'normal' (one side) ----
        public static void Disc(MeshBuilder mb, Vector3 c, Vector3 normal, float radius, Color col, int seg = 16)
        {
            normal.Normalize();
            Vector3 s = Vector3.Cross(Any(normal), normal).normalized, u = Vector3.Cross(normal, s);
            for (int k = 0; k < seg; k++)
            {
                float a0 = 2f * Mathf.PI * k / seg, a1 = 2f * Mathf.PI * (k + 1) / seg;
                Creature.SQuad(mb, c, c + (s * Mathf.Cos(a0) + u * Mathf.Sin(a0)) * radius, c + (s * Mathf.Cos(a1) + u * Mathf.Sin(a1)) * radius, c, normal, normal, normal, normal, col, col, col, col);
            }
        }

        // ---- a wheel turning about 'axle' (unit): a tyre, a rim, a hub on both faces, spokes when asked ----
        public static void Wheel(MeshBuilder mb, Vector3 c, Vector3 axle, float radius, float width, Color tyre, Color rim, int spokes = 0, int seg = 22)
        {
            axle.Normalize();
            float tr = Mathf.Min(width * 0.5f, radius * 0.3f);
            Torus(mb, c, axle, radius - tr, tr, tyre, seg, 8);
            float inner = radius - tr * 1.7f;
            Cyl(mb, c - axle * (width * 0.32f), c + axle * (width * 0.32f), inner, inner, rim, seg, false, false);
            foreach (int sgn in new[] { -1, 1 })
            {
                Vector3 face = c + axle * (sgn * width * 0.3f);
                Disc(mb, face, axle * sgn, inner, spokes > 0 ? Shade(rim, 0.45f) : rim, seg);
                Cyl(mb, face, face + axle * (sgn * width * 0.12f), inner * 0.32f, inner * 0.24f, Shade(rim, 1.1f), 10, false, true);
                if (spokes <= 0) continue;
                Vector3 s = Vector3.Cross(Any(axle), axle).normalized, u = Vector3.Cross(axle, s);
                for (int k = 0; k < spokes; k++)
                {
                    float a = 2f * Mathf.PI * k / spokes;
                    Vector3 d = s * Mathf.Cos(a) + u * Mathf.Sin(a);
                    Cyl(mb, face + axle * (sgn * 0.005f) + d * (inner * 0.25f), face + axle * (sgn * 0.005f) + d * (inner * 0.97f), inner * 0.07f, inner * 0.05f, rim, 6, false, false);
                }
            }
        }

        // ---- an aerofoil (a wing, a fin, a tailplane, a blade): leading edges at 'root' and 'tip', 'back' from the leading
        // to the trailing edge, 'up' its thickness's way; chords at each end, thickness a fraction of the chord. The tip is
        // rounded over its last 'round' of the span (0: square, and capped). col(span 0..1, chord 0..1, top?) ----
        public static void Foil(MeshBuilder mb, Vector3 root, Vector3 tip, Vector3 back, Vector3 up, float chordRoot, float chordTip, float thick, Func<float, float, bool, Color> col, int ns = 12, int nc = 12, float round = 0.12f)
        {
            back.Normalize(); up = (up - back * Vector3.Dot(up, back)).normalized;
            float Half(float c) { c = Mathf.Clamp01(c); return 5f * thick * (0.2969f * Mathf.Sqrt(c) - 0.126f * c - 0.3516f * c * c + 0.2843f * c * c * c - 0.1036f * c * c * c * c); }
            float Shrink(float s) { if (round <= 0f || s < 1f - round) return 1f; float k = (s - (1f - round)) / round; return Mathf.Sqrt(Mathf.Max(0f, 1f - k * k)); }
            float ChordAt(float v, out bool top)
            {
                top = v < 0.5f;
                return top ? 0.5f * (1f + Mathf.Cos(Mathf.PI * 2f * v)) : 0.5f * (1f - Mathf.Cos(Mathf.PI * (2f * v - 1f)));
            }
            Vector3 P(float s, float v)
            {
                float c = ChordAt(v, out bool top);
                float k = Shrink(s), ch = Mathf.Lerp(chordRoot, chordTip, s);
                Vector3 lead = Vector3.Lerp(root, tip, s) + back * (ch * (1f - k) * 0.35f);      // (the rounded tip draws in from both edges)
                return lead + back * (c * ch * k) + up * ((top ? 1f : -1f) * Half(c) * ch * k);
            }
            Vector3 In(float s, float v) { float ch = Mathf.Lerp(chordRoot, chordTip, s); return Vector3.Lerp(root, tip, s) + back * (ch * 0.35f); }
            Surface(mb, P, ns, nc * 2, (s, v) => { float c = ChordAt(v, out bool top); return col(s, c, top); }, In);
            if (round <= 0f)
            {
                // a flat cap at the tip
                Vector3 n = (tip - root).normalized;
                for (int j = 0; j < nc * 2; j++)
                {
                    float v0 = j / (float)(nc * 2), v1 = (j + 1) / (float)(nc * 2);
                    Vector3 m = In(1f, 0f);
                    Color cc = col(1f, 0.5f, true);
                    Creature.SQuad(mb, m, P(1f, v0), P(1f, v1), m, n, n, n, n, cc, cc, cc, cc);
                }
            }
        }

        // ---- the buildings (2026-12-11) ----

        // a small smooth ball (a bauble, a berry, a knob)
        public static void Ball(MeshBuilder mb, Vector3 c, float r, Color col, int seg = 8, int rings = 5)
            => Creature.Ellipsoid(mb, c, new Vector3(r, r, r), Quaternion.identity, d => col, seg, rings);

        // the cut end of a log or a branch: rings from the bark at its rim to the heart, facing 'normal'; 'ring' gives the
        // edge of the section at an angle (radians), as an offset from the middle
        public static void LogEnd(MeshBuilder mb, Vector3 c, Vector3 normal, Func<float, Vector3> ring, Color bark, Color wood, int seg = 8, bool barkRim = true)
        {
            Color sap = Shade(wood, 1.12f), heart = Shade(wood, 0.72f);
            if (!barkRim)      // (a small one: its sapwood to its heart, one ring)
            {
                Surface(mb, (u, v) => c + ring(v * 2f * Mathf.PI) * (1f - u), 1, seg, (u, v) => Mix(sap, heart, u), (u, v) => c - normal);
                return;
            }
            float[] at = { 1f, 0.86f, 0f };
            Color[] cs = { bark, sap, heart };
            Surface(mb, (u, v) =>
            {
                float f = u * 2f; int i = Mathf.Min(1, (int)f); float k = Mathf.Lerp(at[i], at[i + 1], f - i);
                return c + ring(v * 2f * Mathf.PI) * k;
            }, 2, seg, (u, v) => { float f = u * 2f; int i = Mathf.Min(1, (int)f); return Mix(cs[i], cs[i + 1], f - i); }, (u, v) => c - normal);
        }

        // a hewn log from a to b: a rounded-square section (a superellipse of power n) hh high along 'up' and 2 hd deep;
        // the ends left open or capped with rings
        public static void Log(MeshBuilder mb, Vector3 a, Vector3 b, Vector3 up, float hh, float hd, Color bark, Color wood, bool capA, bool capB, float n = 2.6f, int seg = 10)
        {
            Vector3 t = b - a; float len = t.magnitude;
            if (len < 1e-4f) return;
            t /= len;
            Vector3 side = Vector3.Cross(up, t).normalized; up = Vector3.Cross(t, side).normalized;
            Vector3 Ring(float ang) { Vector2 s = Super(ang, n); return side * (s.x * hd) + up * (s.y * hh); }
            Surface(mb, (u, v) => Vector3.Lerp(a, b, u) + Ring(v * 2f * Mathf.PI), 1, seg, (u, v) => bark, (u, v) => Vector3.Lerp(a, b, u));
            if (capA) LogEnd(mb, a, -t, Ring, bark, wood, seg);
            if (capB) LogEnd(mb, b, t, Ring, bark, wood, seg);
        }

        // a stone set in a wall: its face w x h stands 'proud' out of the wall along 'outward', its sides sloping back to
        // the wall; c is the middle of its foot on the wall's face
        public static void Stone(MeshBuilder mb, Vector3 c, Vector3 right, Vector3 up, Vector3 outward, float w, float h, float proud, Color col)
        {
            float iw = Mathf.Min(proud * 0.7f, w * 0.3f), ih = Mathf.Min(proud * 0.7f, h * 0.3f);
            Vector3 f = c + outward * proud;
            Vector3[] back = { c - right * (w / 2f) - up * (h / 2f), c + right * (w / 2f) - up * (h / 2f), c + right * (w / 2f) + up * (h / 2f), c - right * (w / 2f) + up * (h / 2f) };
            Vector3[] face = { f - right * (w / 2f - iw) - up * (h / 2f - ih), f + right * (w / 2f - iw) - up * (h / 2f - ih), f + right * (w / 2f - iw) + up * (h / 2f - ih), f - right * (w / 2f - iw) + up * (h / 2f - ih) };
            Creature.SQuad(mb, face[0], face[1], face[2], face[3], outward, outward, outward, outward, col, col, col, col);
            Vector3[] dirs = { -up, right, up, -right };
            Color edge = Shade(col, 0.9f);
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Vector3 nn = (dirs[i] + outward * 0.5f).normalized;
                Creature.SQuad(mb, back[i], back[j], face[j], face[i], nn, nn, nn, nn, edge, edge, edge, edge);
            }
        }

        // An icicle hanging from 'top', 'len' long. Until 2026-12-21 a straight five-sided cone, lit as painted wood. Now a
        // carrot: six sides and four rings, swollen where it grows from the eave, rippled down its length, leaning a
        // little, no two alike; all from a hash of where it hangs (no call to anybody's random numbers: the island's
        // files must come out as they were). One shared grid of 35 points (it had 20). It marks its points for
        // BWM/Snowy in the first UV channel, which that shader reads for nothing else: x -777 says "ice" (the sky
        // mirrored and bent through it, the sun's star, the lamps in it: BwmSnowy.shader's BwmIcicle), y is 0 at the
        // root and 1 at the tip (the tip is wet in a thaw). In any other shader it is its colour, as before.
        public static void Icicle(MeshBuilder mb, Vector3 top, float len, float r, Color col)
        {
            uint h;
            unchecked
            {
                h = (uint)Mathf.RoundToInt(top.x * 977f) * 73856093u ^ (uint)Mathf.RoundToInt(top.z * 977f) * 19349663u ^ (uint)Mathf.RoundToInt(top.y * 977f) * 83492791u;
                h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
            }
            float phase = (h & 255u) / 255f * 6.2832f, lean = ((h >> 8) & 255u) / 255f - 0.5f, leanTo = ((h >> 16) & 255u) / 255f * 6.2832f;
            Vector3 aside = new Vector3(Mathf.Cos(leanTo), 0f, Mathf.Sin(leanTo)) * (0.08f * lean * len);
            const int IceSides = 6, IceRings = 4;
            var p = new Vector3[(IceRings + 1) * (IceSides + 1)]; var n = new Vector3[p.Length]; var uv = new Vector2[p.Length]; var c = new Color[p.Length];
            float taper = len > 1e-4f ? r / len : 0f;      // (the side of a cone that narrows downwards looks a little down)
            for (int ring = 0; ring <= IceRings; ring++)
            {
                float t = ring / (float)IceRings;
                float rr = r * Mathf.Pow(1f - t, 0.85f) * (1f + 0.1f * Mathf.Sin(t * len * 55f + phase)) * (ring == 0 ? 1.3f : 1f);
                Vector3 middle = top + aside * (t * t) + Vector3.down * (len * t);
                for (int s = 0; s <= IceSides; s++)
                {
                    float a = 2f * Mathf.PI * s / IceSides + phase;
                    var radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    int g = ring * (IceSides + 1) + s;
                    p[g] = middle + radial * rr; n[g] = radial + Vector3.down * taper; uv[g] = new Vector2(-777f, t); c[g] = col;
                }
            }
            mb.GridUVN(p, uv, c, n, IceRings, IceSides);
        }

        // a box along a to b (a beam, a rafter, a brace, a rail): w wide and h high across it, h along 'up'
        public static void Beam(MeshBuilder mb, Vector3 a, Vector3 b, Vector3 up, float w, float h, Color col, float bevel = 0f)
        {
            Vector3 t = b - a; float len = t.magnitude;
            if (len < 1e-4f) return;
            t /= len;
            up = (up - t * Vector3.Dot(up, t)).normalized;
            Bevel(mb, (a + b) * 0.5f, new Vector3(w, h, len), bevel, col, Quaternion.LookRotation(t, up));
        }
    }
}
