// Winter Walk: the rules of the ice island's three puzzles (2026-12-16), in plain numbers: no Unity here, so they run in
// tools/tests too (Ice.cs), where they were tuned. IcePuzzles.*.cs plays them in the game.
using System;
using System.Collections.Generic;

namespace WinterWalk
{
    // Snow Bridge: which three blocks each cradle wants, left to right. The first order asks only for blocks on the near bank (the rest lie beyond the gap it
    // closes); the second for three of those left over, one of them at least from the near bank, so something is always carried across
    public static class BridgeOrders
    {
        public const int Near = 5, All = 8;
        public static void Deal(Random random, int done, ref int[] first, ref int[] second)
        {
            if (done >= 2) return;
            string before = string.Join(",", first) + "|" + string.Join(",", second), now;
            do
            {
                if (done == 0) first = Three(random, new List<int> { 0, 1, 2, 3, 4 });
                do
                {
                    var left = new List<int>();
                    for (int k = 0; k < All; k++) if (Array.IndexOf(first, k) < 0) left.Add(k);
                    second = Three(random, left);
                } while (second[0] >= Near && second[1] >= Near && second[2] >= Near);
                now = string.Join(",", first) + "|" + string.Join(",", second);
            } while (now == before);
        }
        static int[] Three(Random random, List<int> of)
        {
            var got = new int[3];
            for (int i = 0; i < 3; i++) { int j = random.Next(of.Count); got[i] = of[j]; of.RemoveAt(j); }
            return got;
        }
    }

    // Black Ice: a way over a field of plates, dealt afresh: from the first row to the last, winding, and never touching itself
    // except one step after another, so that no plate beside the way is ever a short cut
    public static class IcePath
    {
        public static List<int> Deal(int cols, int rows, int least, Random random)
        {
            List<int> best = null;
            for (int tries = 0; tries < 400; tries++)
            {
                var on = new bool[cols * rows]; var way = new List<int>(); var can = new int[6]; int at = random.Next(cols); way.Add(at); on[at] = true;
                while (at / cols < rows - 1)
                {
                    int c = at % cols, r = at / cols, n = 0;
                    for (int d = 0; d < 4; d++)
                    {
                        int c2 = c + (d == 0 ? 1 : d == 1 ? -1 : 0), r2 = r + (d == 2 ? 1 : d == 3 ? -1 : 0);
                        if (c2 < 0 || c2 >= cols || r2 < 0 || r2 >= rows || (r2 == 0 && way.Count > 1) || on[r2 * cols + c2]) continue;
                        int touch = 0;
                        for (int e = 0; e < 4; e++)
                        {
                            int c3 = c2 + (e == 0 ? 1 : e == 1 ? -1 : 0), r3 = r2 + (e == 2 ? 1 : e == 3 ? -1 : 0);
                            if (c3 >= 0 && c3 < cols && r3 >= 0 && r3 < rows && on[r3 * cols + c3]) touch++;
                        }
                        if (touch > 1) continue;
                        can[n++] = r2 * cols + c2; if (d < 2) can[n++] = r2 * cols + c2;      // (sideways twice as often as on or back)
                        if (n >= 5) break;
                    }
                    if (n == 0) break;
                    at = can[random.Next(n)]; way.Add(at); on[at] = true;
                }
                if (at / cols < rows - 1) continue;
                if (way.Count >= least) return way;
                if (best == null || way.Count > best.Count) best = way;
            }
            return best;
        }
    }

    // Frozen Freight: blocks of ice on a grid of cells. A push moves one a cell, away from whoever pushes it
    public sealed class FreightYard
    {
        public readonly int cols, rows, entrance;
        public readonly bool[] wall;
        public FreightYard(int cols, int rows, int entrance, IEnumerable<int> pillars) { this.cols = cols; this.rows = rows; this.entrance = entrance; wall = new bool[cols * rows]; foreach (int p in pillars) wall[p] = true; }
        public static readonly int[] Dx = { 1, -1, 0, 0 }, Dz = { 0, 0, 1, -1 };
        public int Step(int cell, int d) { int c = cell % cols + Dx[d], r = cell / cols + Dz[d]; return c < 0 || c >= cols || r < 0 || r >= rows ? -1 : r * cols + c; }
        public static int At(int[] blocks, int cell) { for (int i = 0; i < blocks.Length; i++) if (blocks[i] == cell) return i; return -1; }
        bool Free(int[] blocks, int cell) => cell >= 0 && !wall[cell] && At(blocks, cell) < 0;
        public bool CanPush(int[] blocks, int k, int d) => Free(blocks, Step(blocks[k], d));

        public bool[] Reach(int[] blocks)
        {
            var seen = new bool[cols * rows]; if (!Free(blocks, entrance)) return seen;
            var todo = new Queue<int>(); todo.Enqueue(entrance); seen[entrance] = true;
            while (todo.Count > 0) { int p = todo.Dequeue(); for (int d = 0; d < 4; d++) { int q = Step(p, d); if (Free(blocks, q) && !seen[q]) { seen[q] = true; todo.Enqueue(q); } } }
            return seen;
        }

        // Deals where the blocks belong and where they stand, by working back from the solved yard: every deal can be solved, by one player
        // alone coming in by the entrance. 'answer' (optional) is the way: block * 4 + the way it is pushed, in order
        public void Deal(int n, Random random, out int[] goals, out int[] start, List<int> answer = null)
        {
            goals = start = null; int bestScore = -1; List<int> bestWay = null;
            for (int tries = 0; tries < 60; tries++)
            {
                var goal = new int[n]; bool ok = true;
                for (int i = 0; i < n; i++)
                {
                    int cell = -1;
                    for (int t = 0; t < 200 && cell < 0; t++)
                    {
                        int p = random.Next(cols * rows); if (wall[p] || p == entrance || p == Step(entrance, 2)) continue;
                        bool clash = false; for (int j = 0; j < i; j++) if (goal[j] == p) clash = true;
                        if (!clash) cell = p;
                    }
                    if (cell < 0) { ok = false; break; }
                    goal[i] = cell;
                }
                if (!ok) continue;
                var at = (int[])goal.Clone(); var back = new List<int>(); int last = -1;
                for (int s = 0; s < 260; s++)
                {
                    int k, d; if (last >= 0 && random.Next(10) < 6) { k = last / 4; d = last % 4; } else { k = random.Next(n); d = random.Next(4); }
                    int to = Step(at[k], d), hand = to < 0 ? -1 : Step(to, d);      // (pulled from 'at' to 'to' by a player who stands at 'hand' after it: pushed the other way, they start there)
                    if (!Free(at, to) || !Free(at, hand) || to == entrance) { last = -1; continue; }
                    if (!Reach(at)[to]) { last = -1; continue; }                     // (after the push its pusher stands at 'to' and must not be shut in)
                    int was = at[k]; at[k] = to;
                    if (!Reach(at)[hand]) { at[k] = was; last = -1; continue; }
                    back.Add(k * 4 + (d ^ 1)); last = k * 4 + d;
                }
                int far = 0, least = 99;
                for (int i = 0; i < n; i++) { int m = Math.Abs(at[i] % cols - goal[i] % cols) + Math.Abs(at[i] / cols - goal[i] / cols); far += m; least = Math.Min(least, m); }
                int score = Math.Min(least, 3) * 40 + Math.Min(far, 7 * n); foreach (int g in goal) if (At(at, g) >= 0) score -= 6;
                if (least < 2 || score <= bestScore) continue;
                bestScore = score; goals = goal; start = at; back.Reverse(); bestWay = back;
            }
            if (answer != null && bestWay != null) answer.AddRange(bestWay);
        }
    }

    // Snowball Drop: a ball rolling down a ramp set with pegs, worked out alike on every PC from how it was let go (doubles, plain arithmetic
    // and square roots, fixed steps). u across, v down the slope, metres
    public sealed class DropRun
    {
        public struct Peg { public double u, v, r; }
        public struct Bar { public double u, v, half, slope, r; }                        // a bar through (u, v), 'half' to either side, falling 'slope' a metre to the right
        public struct Slider { public double u, v, half, r, swing, period, phase; }      // a level bar that goes to and fro
        public double Half = 6.0, Foot = 26.0, Pull = 3.3, Drag = 0.10, Bounce = 0.25, Radius = 0.5, LetGo = 6.0;
        public readonly List<Peg> pegs = new List<Peg>(); public readonly List<Bar> bars = new List<Bar>(); public readonly List<Slider> sliders = new List<Slider>();

        public const double Dt = 1.0 / 240.0;
        double u, v, du, dv, t, t0;
        public double U => u; public double V => v; public double SpeedU => du; public double SpeedV => dv; public double Time => t; public bool Done; public int Hits; public double LastHit = -9;

        public void Start(double atU, double angle, double clock)
        {
            u = Math.Max(-Half + Radius, Math.Min(Half - Radius, atU)); v = 0.6; du = Math.Sin(angle) * LetGo; dv = Math.Cos(angle) * LetGo; t = 0; t0 = clock; Done = false; Hits = 0; LastHit = -9;
        }
        void Meet(double cu, double cv, double r, double wu, double bounce)
        {
            double x = u - cu, y = v - cv, d2 = x * x + y * y, reach = r + Radius;
            if (d2 >= reach * reach || d2 < 1e-12) return;
            double d = Math.Sqrt(d2); x /= d; y /= d; u = cu + x * reach; v = cv + y * reach;
            double into = (du - wu) * x + dv * y; if (into >= 0) return;
            du -= (1 + bounce) * into * x; dv -= (1 + bounce) * into * y;
            if (into < -0.4) { Hits++; LastHit = t; }
        }
        void MeetBar(double cu, double cv, double half, double slope, double r, double wu)
        {
            double l = Math.Sqrt(1 + slope * slope), ax = 1 / l, ay = slope / l, k = (u - cu) * ax + (v - cv) * ay; k = Math.Max(-half, Math.Min(half, k));
            Meet(cu + ax * k, cv + ay * k, r, wu, Bounce);
        }
        public static double SliderAt(Slider s, double clock, out double speed)
        {
            // (a triangle wave with rounded ends, by a polynomial: no sine, whose last digit may differ from PC to PC)
            double p = clock / s.period + s.phase; p -= Math.Floor(p); double way = p < 0.5 ? p * 2 : 2 - p * 2, e = way * way * (3 - 2 * way), de = 6 * way * (1 - way) * (p < 0.5 ? 2 : -2) / s.period;
            speed = de * 2 * s.swing; return s.u + (e * 2 - 1) * s.swing;
        }
        // on to 'until' seconds after it was let go
        public void Run(double until)
        {
            while (!Done && t < until)
            {
                dv += Pull * Dt; double k = 1 - Drag * Dt; du *= k; dv *= k; u += du * Dt; v += dv * Dt; t += Dt;
                if (u < -Half + Radius) { u = -Half + Radius; if (du < 0) du = -du * Bounce; } else if (u > Half - Radius) { u = Half - Radius; if (du > 0) du = -du * Bounce; }
                if (v < Radius) { v = Radius; if (dv < 0) dv = -dv * Bounce; }
                foreach (Peg p in pegs) if (v > p.v - 1.2 && v < p.v + 1.2) Meet(p.u, p.v, p.r, 0, Bounce);
                foreach (Bar b in bars) MeetBar(b.u, b.v, b.half, b.slope, b.r, 0);
                foreach (Slider s in sliders) if (v > s.v - 1.2 && v < s.v + 1.2) { double c = SliderAt(s, t0 + t, out double w); MeetBar(c, s.v, s.half, 0, s.r, w); }
                if (v >= Foot || t > 60) Done = true;
            }
        }
        public int Slot(int n) => Math.Max(0, Math.Min(n - 1, (int)Math.Floor((u + Half) / (2 * Half) * n)));
    }
}
