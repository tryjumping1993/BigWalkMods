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

    // Sleigh Run: which presents are on the list. There are All of them, in pairs that differ in one thing only (k and k ^ 1): never both of a pair, so
    // whatever is called down the line has to say what tells it from its twin
    public static class RunOrders
    {
        public const int All = 16, Wanted = 5;
        public static int[] Deal(Random random)
        {
            var pairs = new List<int>(); for (int i = 0; i < All / 2; i++) pairs.Add(i);
            var l = new int[Wanted];
            for (int i = 0; i < Wanted; i++) { int at = random.Next(pairs.Count); l[i] = pairs[at] * 2 + random.Next(2); pairs.RemoveAt(at); }
            return l;
        }
        public static int Right(int[] wanted, List<int> load) { int n = 0; foreach (int k in wanted) if (load.Contains(k)) n++; return n; }
    }

    // Blizzard Walk: Wanted of the maze's All alcoves, in the order they are to be visited; never the same order twice running
    public static class MazeOrders
    {
        public const int All = 12, Wanted = 5;
        public static int[] Deal(Random random, int[] before)
        {
            while (true)
            {
                var left = new List<int>(); for (int i = 0; i < All; i++) left.Add(i);
                var l = new int[Wanted]; bool same = before != null && before.Length == Wanted;
                for (int i = 0; i < Wanted; i++) { int at = random.Next(left.Count); l[i] = left[at]; left.RemoveAt(at); if (same && before[i] != l[i]) same = false; }
                if (!same && (before == null || before.Length == 0 || before[0] != l[0])) return l;
            }
        }
    }

    // Snowball Range: where each lane's basket stands in each round (the middle of its rim, in the range's own frame: x along the stands, y over the pad, z out from them).
    // SnowballRangePuzzle.cs builds the stands and the fence to the same numbers
    public static class RangeRules
    {
        public const int Lanes = 4, Rounds = 3;
        public const double First = -8.8, Apart = 5.2, Line = -7.2, Rise = 2.0, Swing = 1.2, Period = 9.0, Sunk = -0.2, Together = 2.0;
        public static double LaneX(int lane) => First + Apart * lane;
        // which lanes are in play for so many players: the middle ones first
        public static int Mask(int players) => players <= 1 ? 2 : players == 2 ? 6 : players == 3 ? 7 : 15;
        static void Rest(int lane, int round, out double y, out double z)
        {
            int odd = lane % 2;
            if (round <= 0) { y = 2.6 + 0.15 * odd; z = Line + 4.6 + 0.5 * odd; }
            else if (round == 1) { y = 3.3 - 0.2 * odd; z = Line + 7.6 + 0.8 * odd; }
            else { y = 3.0 + 0.15 * odd; z = Line + 6.0 + 0.5 * odd; }
        }
        // 'since': seconds since the round began (the baskets glide there from the round before in Rise seconds); 'up': this lane is in play
        public static void At(int lane, int round, double since, bool up, out double x, out double y, out double z)
        {
            x = LaneX(lane); Rest(lane, round, out y, out z);
            double e = Math.Max(0, Math.Min(1, since / Rise)); e = e * e * (3 - 2 * e);
            if (round > 0 && e < 1) { Rest(lane, round - 1, out double y0, out double z0); y = y0 + (y - y0) * e; z = z0 + (z - z0) * e; }
            if (round >= 2 && since > Rise)
            {
                double p = (since - Rise) / Period + (lane % 2) * 0.5; double sway = Math.Sin(p * 2 * Math.PI) * Swing, ease = Math.Min(1, (since - Rise) / 3);
                x += sway * ease;
            }
            if (!up) y = y + (Sunk - y) * (round > 0 ? 1 : e);
        }
        // every lane in play hit, all within Together seconds of each other
        public static bool All(int mask, double[] hit, double now)
        {
            double first = double.MaxValue, last = double.MinValue;
            for (int k = 0; k < Lanes; k++) { if ((mask >> k & 1) == 0) continue; if (hit[k] <= 0) return false; first = Math.Min(first, hit[k]); last = Math.Max(last, hit[k]); }
            return last - first <= Together && now - first < 60;
        }
    }

    // Build Three Snowmen: how high each ball's middle stands over the bowl's floor in a snowman (large, medium, small), each sunk a little into the one below,
    // and whether a ball let go at (across, up) from the middle of the one below catches on it: the small one even from a little below that (a player holds
    // a ball about 1 m up, and the medium one's middle is 1.15 m up)
    public static class SnowmanRules
    {
        public static readonly double[] Radius = { 0.46, 0.34, 0.24 };
        public const double Catch = 0.32, BowlReach = 1.2;
        public static double Height(int size) { double y = Radius[0] - 0.03; for (int i = 1; i <= size; i++) y += (Radius[i - 1] + Radius[i]) * 0.9; return y; }
        public static bool Sticks(int size, double across, double up)
            => size > 0 && up > (size == 1 ? 0.0 : -0.4) && across * across + up * up < (Radius[size - 1] + Radius[size] + Catch) * (Radius[size - 1] + Radius[size] + Catch);
    }
}
