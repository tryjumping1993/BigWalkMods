// Winter Walk: a fir's boughs as flexible stems that bend only where something touches them (2026-12-16; the user, of the
// boughs that parted by formula: "they currently do not rest up against the environment realistically, and fling out of the
// way cartoonishly when a player approaches branches").
//
// Each bough (Kit.AddFir) is a main spray from the trunk, a lower layer under it and two side sprays from its middle. Here
// it is a small tree of rods: the main stem in two, the lower layer in two, each side spray in two, each rod keeping its
// length and held towards the way it grows by a damped spring, the outer ones following the one they grow on and pulling
// back on it, so a push at the tip bends the twigs first and the stem by a share. What it can meet:
//   - bodies (capsules): a rod that overlaps one is put outside it and moves with it while it presses, rubbing along it;
//     pushed aside a hand's breadth or two it rides up over the shoulder and the head (a low one goes under the feet), and
//     it drops behind the body and swings to rest. Nothing moves before it is touched, and by the trunk, where a bough is
//     thick wood, it hardly gives at all.
//   - surfaces (a plane or two a point: the snow or a rock under it, a wall before it), gathered by TreeSway's rays. Settle
//     finds how the bough lies against them when nothing else moves it, and that is its resting shape from then on.
// Positions are from the trunk's foot, along the world's axes, in metres. Plain numbers: no call into the game, so it can
// run on a worker and in tools\tests.
using System;
using System.Collections.Generic;
using V3 = System.Numerics.Vector3;

namespace WinterWalk
{
    // A fir model's sprays as its build listed them (WinterIsle.boughs), from the trunk's foot in the model's own frame
    public sealed class BoughModel
    {
        public struct Spray { public int bough, part, code; public V3 start, middle, tip; }
        public Spray[] sprays;         // by number - 1
        public int[] part;             // bough * 4 + part: the spray's index, or -1
        public int Boughs;

        public static BoughModel From(List<(int id, Spray spray)> list)
        {
            var m = new BoughModel { sprays = new Spray[list.Count] };
            foreach (var (id, spray) in list) { m.sprays[id - 1] = spray; if (spray.bough >= m.Boughs) m.Boughs = spray.bough + 1; }
            m.part = new int[m.Boughs * 4];
            for (int i = 0; i < m.part.Length; i++) m.part[i] = -1;
            for (int i = 0; i < m.sprays.Length; i++) m.part[m.sprays[i].bough * 4 + m.sprays[i].part] = i;
            return m;
        }
    }

    // Something among the boughs: a capsule from its low end (a) to its high one (b), each with its radius, where it was at the
    // frame's start and where it is at its end
    public struct TouchBody { public V3 a, b, wasA, wasB; public float radius, radiusB; }

    public sealed class BoughSim
    {
        // ---- live ----
        public static float StemHz = 2.5f;         // a one metre bough's own swing; a longer one's is slower (over the root of its length)
        public static float StemDamping = 0.3f, TwigDamping = 0.5f;
        public static float TwigHz = 1.5f;         // the outer rods' swing, against their bough's
        public static float Back = 0.14f;          // how much of a rod's pull its parent takes
        public static float Rub = 0.3f;            // friction along a body, a share of the press
        public static float Skin = 0.05f;          // a stem's needles keep it this far off what it meets (m)
        public static float FirmTo = 0.12f, GivesFrom = 0.5f;      // by the trunk a bough is wood as thick as a wrist: it does not give to a body up to this share of its reach, and gives all the way from this one on
        public static float RideFrom = 0.14f, RideTo = 0.42f, RideSpeed = 1.7f;      // put aside this far (m) a bough begins to ride up over the body (a low one goes down under it), and from the second on does nothing else, at most so fast (m/s)
        public static float Fastest = 3.4f;          // no point of a bough moves faster than this (m/s)
        public static float StemBend = 24f, OuterBend = 48f, TwigBend = 70f;      // the most each rod turns from the way it grows (degrees)

        // ---- the rods' ends ----
        // 0 the main stem's root, 1 its middle, 2 its tip; 3 the lower layer's root, 4 its middle, 5 its tip; 6 and 7 one
        // side spray's middle and tip (it grows from 1), 8 and 9 the other's
        public const int N = 10;
        static readonly int[] Parent = { -1, 0, 1, -1, 3, 4, 1, 6, 1, 8 };
        static readonly int[] Order = { 1, 2, 4, 5, 6, 7, 8, 9 };
        static readonly float[] Light = { 0f, 0.4f, 1f, 0f, 0.8f, 1.2f, 1.1f, 1.8f, 1.1f, 1.8f };      // how easily a constraint moves it (its mass turned over)
        static readonly float[] Share = { 0f, 0f, 0.4f, 0f, 0.3f, 0.3f, 0.18f, 0.4f, 0.18f, 0.4f };     // its mass against its parent's

        public BoughModel Model;
        public int Boughs;
        public V3[] rest = new V3[0];              // as it grows, nothing touching it
        public V3[] settled = new V3[0];           // as it lies with nothing moving it (rest, but where a surface holds it)
        public V3[] at = new V3[0], speed = new V3[0];
        V3[] old = new V3[0], rub = new V3[0], aim = new V3[0];      // (aim: where each point was pulled to the step before)
        float[] press = new float[0];      // (this step: how far it has been pushed)
        public V3[] n1 = new V3[0], n2 = new V3[0]; public float[] d1 = new float[0], d2 = new float[0];      // each point's surfaces (normal 0: none)
        public float[] length = new float[0];      // of rod 0-1 ... by its outer end
        public bool[] has = new bool[0];           // the point exists (the top's shoots have only a stem)
        public float[] hz = new float[0];          // by bough
        public float[] wide = new float[0];        // by bough: how far it reaches from its stem's line (m)
        public float[] far = new float[0];         // of each point: how far out it grows, a share of its bough's reach
        public bool[] awake = new bool[0]; public float[] still = new float[0];
        public bool[] surfaced = new bool[0];      // by bough: a surface is near it
        public float[] struck = new float[0];      // by bough: how far a body has put it aside since it was last asked (m)

        public void Reset(BoughModel model, float[] turn, float scale)
        {
            Model = model; Boughs = model.Boughs;
            int n = Boughs * N;
            if (rest.Length < n)
            {
                rest = new V3[n]; settled = new V3[n]; at = new V3[n]; speed = new V3[n]; old = new V3[n]; rub = new V3[n]; aim = new V3[n]; press = new float[n];
                n1 = new V3[n]; n2 = new V3[n]; d1 = new float[n]; d2 = new float[n]; length = new float[n]; far = new float[n]; has = new bool[n];
                hz = new float[Boughs]; wide = new float[Boughs]; awake = new bool[Boughs]; still = new float[Boughs]; surfaced = new bool[Boughs]; struck = new float[Boughs];
            }
            V3 W(V3 p) => new V3((turn[0] * p.X + turn[1] * p.Y + turn[2] * p.Z) * scale, (turn[3] * p.X + turn[4] * p.Y + turn[5] * p.Z) * scale, (turn[6] * p.X + turn[7] * p.Y + turn[8] * p.Z) * scale);
            for (int b = 0; b < Boughs; b++)
            {
                int o = b * N;
                for (int k = 0; k < N; k++) { has[o + k] = false; n1[o + k] = n2[o + k] = V3.Zero; d1[o + k] = d2[o + k] = 0f; speed[o + k] = V3.Zero; rest[o + k] = V3.Zero; length[o + k] = 0f; }
                for (int part = 0; part < 4; part++)
                {
                    int i = model.part[b * 4 + part];
                    if (i < 0) continue;
                    var s = model.sprays[i];
                    int mid = part == 0 ? 1 : part == 1 ? 4 : part == 2 ? 6 : 8;
                    if (part < 2) { rest[o + mid - 1] = W(s.start); has[o + mid - 1] = true; }
                    rest[o + mid] = W(s.middle); rest[o + mid + 1] = W(s.tip);
                    has[o + mid] = has[o + mid + 1] = true;
                }
                float reach = 0.1f, side = 0.1f;
                for (int k = 1; k < N; k++)
                {
                    if (!has[o + k] || Parent[k] < 0) continue;
                    length[o + k] = (rest[o + k] - rest[o + Parent[k]]).Length();
                    reach = Math.Max(reach, (rest[o + k] - rest[o]).Length());
                }
                for (int k = 0; k < N; k++) far[o + k] = has[o + k] ? Math.Min(1f, (rest[o + k] - rest[o]).Length() / reach) : 0f;
                V3 way = rest[o + 2] - rest[o]; way /= Math.Max(way.Length(), 1e-4f);
                for (int k = 4; k < N; k++) if (has[o + k]) { V3 off = rest[o + k] - rest[o]; off -= way * V3.Dot(off, way); side = Math.Max(side, off.Length()); }
                hz[b] = Math.Min(3.6f, StemHz / (float)Math.Sqrt(reach)); wide[b] = side;
                awake[b] = false; still[b] = 0f; surfaced[b] = false; struck[b] = 0f;
                for (int k = 0; k < N; k++) { settled[o + k] = rest[o + k]; at[o + k] = rest[o + k]; aim[o + k] = rest[o + k]; }
            }
        }

        static V3 Turned(V3 v, V3 from, V3 to)
        {
            float l = from.Length() * to.Length();
            if (l < 1e-8f) return v;
            from /= from.Length(); to /= to.Length();
            float c = V3.Dot(from, to);
            if (c > 0.99999f) return v;
            V3 k = V3.Cross(from, to), kv = V3.Cross(k, v);
            return v + kv + V3.Cross(k, kv) / (1f + Math.Max(c, -0.9f));
        }

        // Where a point of the main stem 's' of the way along has moved to from where it grows
        V3 StemMove(int o, float s) => (at[o + 1] - rest[o + 1]) * (4f * s * (1f - s)) + (at[o + 2] - rest[o + 2]) * (s * (2f * s - 1f));

        // Where a point would hang, were only it free: its rod turned as the one it grows on is
        V3 Towards(int o, int k)
        {
            if (k == 4) return rest[o + 4] + StemMove(o, 0.43f);      // (the lower layer is the same wood: it goes with the stem over it)
            if (k == 5) return rest[o + 5] + StemMove(o, 0.86f);
            int q = Parent[k], g = Parent[q];
            V3 rod = rest[o + k] - rest[o + q];
            return g < 0 ? rest[o + k] : at[o + q] + Turned(rod, rest[o + q] - rest[o + g], at[o + q] - at[o + g]);
        }

        // The nearest points of two stretches, as shares along each
        static void Nearest(V3 p, V3 u, V3 q, V3 v, out float s, out float t)
        {
            V3 w = p - q;
            float a = V3.Dot(u, u), b = V3.Dot(u, v), c = V3.Dot(v, v), d = V3.Dot(u, w), e = V3.Dot(v, w), D = a * c - b * b;
            s = D < 1e-7f ? 0.5f : Math.Clamp((b * e - c * d) / D, 0f, 1f);
            t = c < 1e-7f ? 0f : Math.Clamp((b * s + e) / c, 0f, 1f);
            s = a < 1e-7f ? 1f : Math.Clamp((b * t - d) / a, 0f, 1f);
        }

        // One bough for h seconds. 'share' is how much of the frame has gone at the step's end (the bodies move through it),
        // 'frame' its length. heavy: overdamped, for finding how it settles.
        public void Step(int b, float h, TouchBody[] bodies, int count, float share, float frame, bool heavy = false)
        {
            int o = b * N;
            float w0 = 2f * (float)Math.PI * hz[b];
            foreach (int k in Order)
            {
                int i = o + k;
                if (!has[i]) continue;
                bool stem = k == 1;
                float w = stem ? w0 : w0 * TwigHz, z = heavy ? 1.1f : stem ? StemDamping : TwigDamping;
                V3 to = Towards(o, k), off = to - at[i];
                // (wood stiffens as it bends: from half of the most it turns the pull grows, to five times at the most)
                float far1 = off.Length() / Math.Max(0.05f, length[i] * (k == 1 ? StemBend : k == 2 ? OuterBend : TwigBend) * 0.0174533f), more = Math.Clamp(far1 - 0.5f, 0f, 1f);
                V3 pull = off * (w * w * h * (1f + 16f * more * more));
                float damp = 2f * z * w * h;
                // (damped against the way its bough carries it, or a bough swinging back as one piece would only creep)
                speed[i] = (speed[i] + pull + (heavy ? V3.Zero : (to - aim[i]) * (damp / h))) / (1f + damp);
                aim[i] = to;
                // ... and what it grows on is pulled back by it
                int q = k == 4 ? 1 : k == 5 ? 2 : Parent[k];
                if (q > 0 && Light[q] > 0f && has[o + q]) speed[o + q] -= pull * (Share[k] * Back / 0.35f);
            }
            foreach (int k in Order)
            {
                int i = o + k;
                if (!has[i]) continue;
                old[i] = at[i]; press[i] = 0f; rub[i] = V3.Zero;
                float v = speed[i].Length();
                if (v > Fastest) speed[i] *= Fastest / v;
                at[i] += speed[i] * h;
            }
            for (int pass = 0; pass < 4; pass++)
            {
                // the rods keep their lengths
                foreach (int k in Order)
                {
                    int i = o + k;
                    if (!has[i]) continue;
                    int q = o + Parent[k];
                    V3 rod = at[i] - at[q];
                    float l = rod.Length(), wi = Light[k], wq = Light[Parent[k]] * 0.5f;
                    if (l < 1e-5f) continue;
                    V3 fix = rod * ((l - length[i]) / l / (wi + wq));
                    at[i] -= fix * wi; at[q] += fix * wq;
                }
                for (int c = 0; c < count; c++) Press(o, ref bodies[c], h, share, frame);
                Hold(o);
            }
            Limit(o);
            Hold(o);
            float rubs = Rub;
            foreach (int k in Order)
            {
                int i = o + k;
                if (!has[i]) continue;
                V3 gone = at[i] - old[i];
                if (press[i] > 0f)
                {
                    // rubbed along by the body it presses on
                    V3 slip = rub[i] * h - gone;
                    float l = slip.Length();
                    if (l > 1e-6f) { V3 by = slip * Math.Min(1f, rubs * press[i] / l); at[i] += by; gone += by; }
                }
                speed[i] = heavy ? gone * (0.5f / h) : gone / h;
            }
            if (!heavy)
            {
                float most = 0f;
                foreach (int k in Order) if (has[o + k]) most = Math.Max(most, press[o + k]);
                if (most > 0f) { float off = Math.Max((at[o + 2] - settled[o + 2]).Length(), has[o + 5] ? (at[o + 5] - settled[o + 5]).Length() : 0f); if (off > struck[b]) struck[b] = off; }
            }
        }

        // A body against a bough's rods: each rod that comes within the body is put out to its surface, its ends by their
        // share of the place it is touched
        void Press(int o, ref TouchBody body, float h, float share, float frame)
        {
            V3 a = body.wasA + (body.a - body.wasA) * share, axis = body.wasB + (body.b - body.wasB) * share - a;
            V3 going = frame > 1e-5f ? (body.a - body.wasA) / frame : V3.Zero;
            float hip = Math.Min(a.Y, a.Y + axis.Y) - 0.1f, quick = (going.Length() * 1.1f + 0.4f) * h;
            foreach (int k in Order)
            {
                int i = o + k;
                if (!has[i]) continue;
                int q = o + Parent[k];
                V3 rod = at[i] - at[q];
                Nearest(at[q], rod, a, axis, out float s, out float t);
                V3 out3 = at[q] + rod * s - (a + axis * t);
                float d2s = out3.LengthSquared(), need = body.radius + (body.radiusB - body.radius) * t + Skin;
                if (d2s >= need * need) continue;
                float d = (float)Math.Sqrt(d2s);
                V3 side = V3.Cross(V3.UnitY, rod); float sl = side.Length();
                side = sl > 1e-4f ? side / sl : V3.UnitX;
                V3 n;
                if (d < 0.03f) n = side * (((o / N) & 1) == 0 ? 1f : -1f);
                else
                {
                    n = out3 / d;
                    // pushed straight along itself a rod would only be pressed shorter: it gives to the side it is already on
                    float l = Math.Max(rod.Length(), 1e-4f), along = Math.Abs(V3.Dot(n, rod)) / l;
                    if (along > 0.6f)
                    {
                        float lean = V3.Dot(n, side);
                        n += side * ((lean >= 0f ? 1f : -1f) * (along - 0.6f) * 1.6f);
                        n /= n.Length();
                    }
                }
                float gives = Math.Clamp((far[q] + (far[i] - far[q]) * s - FirmTo) / (GivesFrom - FirmTo), 0f, 1f);
                gives *= gives * (3f - 2f * gives);
                if (gives < 0.01f) continue;
                float near = Math.Clamp(s, 0.35f, 1f), wi = Light[k] * near, wq = Light[Parent[k]] * (1f - near);
                // (put out no faster than the body comes, and gently by one that stands: nothing is kicked away)
                float by = gives * Math.Min(need - d, quick) / Math.Max(wi * near + wq * (1f - near), 0.05f);
                // put aside far enough it gives way upwards, over the body, or down under it
                V3 here = at[q] + rod * s, home = settled[q] + (settled[i] - settled[q]) * s;
                float aside = (here - home).Length(), rides = Math.Clamp((aside - RideFrom) / (RideTo - RideFrom), 0f, 1f);
                rides *= rides * (3f - 2f * rides);
                if (rides > 0f && n.Y < 0.9f)
                {
                    float up = home.Y > hip ? 1f : -1f, lift = Math.Min(RideSpeed * h, need - d) * rides * gives;
                    Lift(i, up, lift * near, h); if (Light[Parent[k]] > 0f) Lift(q, up, lift * (1f - near), h);
                    by *= 1f - rides;
                }
                Push(i, n, by * wi, quick, going); if (wq > 0f) Push(q, n, by * wq, quick, going);
            }
        }

        // (a push or a lift only brings a point up to its pace: it is not added to the way the point already goes, or each
        // step's push rode on the last one's and a bough was flung off the body)
        void Push(int i, V3 n, float by, float most, V3 going)
        {
            by = Math.Min(by, most - V3.Dot(at[i] - old[i], n));
            if (by <= 0f) return;
            at[i] += n * by; press[i] += by; rub[i] = going;
        }
        void Lift(int i, float up, float by, float h)
        {
            by = Math.Min(by, RideSpeed * h - (at[i].Y - old[i].Y) * up);
            if (by > 0f) at[i] += V3.UnitY * (up * by);
        }

        // The surfaces each point stays in front of
        void Hold(int o)
        {
            if (!surfaced[o / N]) return;
            foreach (int k in Order)
            {
                int i = o + k;
                if (!has[i]) continue;
                if (n1[i] != V3.Zero) { float in1 = d1[i] - V3.Dot(n1[i], at[i]); if (in1 > 0f) at[i] += n1[i] * in1; }
                if (n2[i] != V3.Zero) { float in2 = d2[i] - V3.Dot(n2[i], at[i]); if (in2 > 0f) at[i] += n2[i] * in2; }
            }
        }

        // No rod turns further from the way it grows than wood does
        void Limit(int o)
        {
            foreach (int k in Order)
            {
                int i = o + k;
                if (!has[i]) continue;
                int q = o + Parent[k];
                V3 want = (k == 4 || k == 5) ? Towards(o, k) - at[q] : Towards(o, k) - at[q], rod = at[i] - at[q];
                float lw = want.Length(), lr = rod.Length();
                if (lw < 1e-4f || lr < 1e-4f) continue;
                want /= lw; rod /= lr;
                float most = (k == 1 ? StemBend : k == 2 ? OuterBend : TwigBend) * 0.0174533f, c = V3.Dot(want, rod);
                if (c >= (float)Math.Cos(most)) continue;
                V3 across = rod - want * c; float la = across.Length();
                if (la < 1e-4f) continue;
                at[i] = at[q] + (want * (float)Math.Cos(most) + across * ((float)Math.Sin(most) / la)) * length[i];
            }
        }

        // How a bough lies against its surfaces with nothing moving it
        public void Settle(int b)
        {
            int o = b * N;
            for (int k = 0; k < N; k++) { at[o + k] = aim[o + k] = rest[o + k]; speed[o + k] = V3.Zero; }
            if (surfaced[b])
                for (int n = 0; n < 90; n++)
                {
                    Step(b, 1f / 60f, null, 0, 1f, 0f, true);
                    if (n < 12) continue;
                    float most = 0f;
                    for (int k = 1; k < N; k++) if (has[o + k]) most = Math.Max(most, (at[o + k] - old[o + k]).LengthSquared());
                    if (most < 4e-8f) break;
                }
            for (int k = 0; k < N; k++) { settled[o + k] = at[o + k]; speed[o + k] = V3.Zero; }
        }

        // Whether a body is near enough to a bough to touch it this frame
        public bool Near(int b, in TouchBody body)
        {
            int o = b * N;
            float top = Math.Max(Math.Max(body.a.Y, body.b.Y), Math.Max(body.wasA.Y, body.wasB.Y)) + Math.Max(body.radius, body.radiusB) + 0.4f;
            float foot = Math.Min(Math.Min(body.a.Y, body.b.Y), Math.Min(body.wasA.Y, body.wasB.Y)) - body.radius - 0.4f;
            float low = Math.Min(Math.Min(at[o + 2].Y, rest[o + 2].Y), has[o + 5] ? rest[o + 5].Y : rest[o + 2].Y), high = rest[o].Y;
            for (int k = 6; k < N; k++) if (has[o + k]) low = Math.Min(low, rest[o + k].Y);
            if (low > top || Math.Max(high, at[o + 2].Y) < foot) return false;
            V3 u = rest[o + 2] - rest[o]; u.Y = 0f;
            V3 p = rest[o]; p.Y = 0f;
            V3 q = body.a; q.Y = 0f;
            float l = Math.Max(V3.Dot(u, u), 1e-4f), s = Math.Clamp(V3.Dot(q - p, u) / l, 0f, 1.3f);      // (its side sprays reach past the stem's tip)
            float far = wide[b] + body.radius + 0.35f + (body.a - body.wasA).Length();
            V3 off = p + u * s - q;
            return V3.Dot(off, off) < far * far;
        }

        // Everything for a frame: which boughs a body is near wake, the awake ones step, and one that has swung to rest
        // sleeps. Returns how many are awake. 'changed' is called for each bough that moved.
        public int Advance(float dt, TouchBody[] bodies, int count, Action<int> changed)
        {
            int steps = Math.Clamp((int)Math.Ceiling(dt * 120f), 1, 12), on = 0;
            float h = Math.Min(dt, 0.1f) / steps;
            for (int b = 0; b < Boughs; b++)
            {
                bool near = false;
                for (int c = 0; c < count && !near; c++) near = Near(b, bodies[c]);
                if (near) { awake[b] = true; still[b] = 0f; }
                if (!awake[b]) continue;
                on++;
                for (int n = 0; n < steps; n++) Step(b, h, bodies, near ? count : 0, (n + 1f) / steps, dt);
                int o = b * N;
                float fast = 0f, off = 0f;
                for (int k = 1; k < N; k++) if (has[o + k]) { fast = Math.Max(fast, speed[o + k].LengthSquared()); off = Math.Max(off, (at[o + k] - settled[o + k]).LengthSquared()); }
                if (!near && fast < 0.02f * 0.02f && off < 0.012f * 0.012f)
                {
                    still[b] += dt;
                    if (still[b] > 0.25f) { for (int k = 0; k < N; k++) { at[o + k] = settled[o + k]; speed[o + k] = V3.Zero; } awake[b] = false; }
                }
                else if (!near && fast < 0.02f * 0.02f)
                {
                    // (come to rest a little off where Settle found it, against a surface: it lies there from now on)
                    still[b] += dt;
                    if (still[b] > 1.5f) { for (int k = 0; k < N; k++) { settled[o + k] = at[o + k]; speed[o + k] = V3.Zero; } awake[b] = false; }
                }
                else still[b] = 0f;
                changed?.Invoke(b);
            }
            return on;
        }
    }
}
