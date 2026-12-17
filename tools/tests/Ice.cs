// The ice island's rules (winterwalk/IceRules.cs): every path can be walked, every yard solved, and the ball's odds
using WinterWalk;
public static class IceTests
{
    static void Check(bool ok, string msg) { if (!ok) throw new Exception("ice: " + msg); }
    public static readonly int[] Pillars = P("..#...#..", ".........", "#..#.#..#", ".........", "..#...#..", ".........", "#..#.#..#", ".........");
    static int[] P(params string[] rows) { var l = new List<int>(); for (int r = 0; r < rows.Length; r++) for (int c = 0; c < rows[r].Length; c++) if (rows[r][c] == '#') l.Add(r * rows[r].Length + c); return l.ToArray(); }

    public static void Run(bool tune)
    {
        var random = new Random(5); int shortest = 999, longest = 0;
        for (int i = 0; i < 400; i++)
        {
            var way = IcePath.Deal(9, 11, 26, random); Check(way != null && way[0] < 9 && way[^1] >= 90, "no way over the field");
            for (int k = 1; k < way.Count; k++) Check(Math.Abs(way[k] % 9 - way[k - 1] % 9) + Math.Abs(way[k] / 9 - way[k - 1] / 9) == 1, "a step that is none");
            for (int k = 0; k < way.Count; k++) for (int j = k + 2; j < way.Count; j++) Check(Math.Abs(way[k] % 9 - way[j] % 9) + Math.Abs(way[k] / 9 - way[j] / 9) > 1, "the way touches itself");
            shortest = Math.Min(shortest, way.Count); longest = Math.Max(longest, way.Count);
        }
        Check(shortest >= 26, "a way of " + shortest);
        var yard = new FreightYard(9, 8, 4, Pillars); int pushes = 0, deals = 0, off = 0;
        for (int n = 4; n <= 6; n++)
            for (int i = 0; i < 60; i++)
            {
                var answer = new List<int>(); yard.Deal(n, random, out int[] goals, out int[] at, answer); Check(goals != null, "no deal of " + n + " blocks");
                int[] first = (int[])at.Clone();
                foreach (int m in answer)
                {
                    int k = m / 4, d = m % 4, hand = yard.Step(at[k], d ^ 1);
                    Check(yard.CanPush(at, k, d) && yard.Reach(at)[hand], "a push in the answer that cannot be made"); at[k] = yard.Step(at[k], d);
                }
                for (int k = 0; k < n; k++) { Check(at[k] == goals[k], "the answer does not solve it"); off += Math.Abs(first[k] % 9 - goals[k] % 9) + Math.Abs(first[k] / 9 - goals[k] / 9); }
                pushes += answer.Count; deals++;
            }
        int[] maze = null, one = new int[0], two = new int[0];      // Snow Bridge's orders
        for (int i = 0; i < 4000; i++)
        {
            int up = i % 5 == 4 ? 1 : 0; int[] was1 = one, was2 = two; BridgeOrders.Deal(random, up, ref one, ref two);
            Check(one.Length == 3 && two.Length == 3 && new HashSet<int>(one.Concat(two)).Count == 6, "an order with a block twice");
            Check(one.All(k => k >= 0 && k < BridgeOrders.Near) && two.All(k => k >= 0 && k < BridgeOrders.All), "a first order that asks for a block beyond the gap");
            Check(two.Any(k => k < BridgeOrders.Near), "a second order with nothing to carry over");
            Check(up == 0 || one.SequenceEqual(was1), "a span that is up dealt again"); Check(!(one.SequenceEqual(was1) && two.SequenceEqual(was2)), "the same order again");
        }
        for (int i = 0; i < 4000; i++)      // Sleigh Run's lists and Blizzard Walk's orders
        {
            int[] list = RunOrders.Deal(random); Check(list.Length == 5 && list.Select(k => k / 2).Distinct().Count() == 5 && list.All(k => k >= 0 && k < 16), "a list with both of a pair");
            Check(RunOrders.Right(list, list.ToList()) == 5 && RunOrders.Right(list, list.Select(k => k ^ 1).ToList()) == 0, "a load counted wrongly");
            int[] before = maze; maze = MazeOrders.Deal(random, before); Check(maze.Distinct().Count() == 5 && maze.All(k => k >= 0 && k < 12) && (before == null || !maze.SequenceEqual(before)), "an order of alcoves");
        }
        for (int round = 0; round < 3; round++)      // Snowball Range's baskets: inside the fence, out of a jumping hand's reach, clear of each other
            for (double s = 0; s < 40; s += 0.05)
            {
                var xs = new double[4]; for (int k = 0; k < 4; k++) { RangeRules.At(k, round, s, true, out xs[k], out double y, out double z); Check(y > 2.5 && y < 3.6 && z > RangeRules.Line + 4 && z < 3 && xs[k] > -11 && xs[k] < 9, $"a basket at {xs[k]:0.0} {y:0.0} {z:0.0}"); if (k > 0) Check(xs[k] - xs[k - 1] > 1.6, "two baskets that meet"); }
            }
        Check(RangeRules.All(6, new[] { 0, 10.0, 11.9, 0 }, 12) && !RangeRules.All(6, new[] { 0, 10.0, 12.1, 0 }, 12.2) && !RangeRules.All(7, new[] { 0, 10.0, 11.9, 0 }, 12), "hits together");
        Check(SnowmanRules.Sticks(1, 0, 0.72) && SnowmanRules.Sticks(1, 0.6, 0.5) && !SnowmanRules.Sticks(1, 0.9, -0.1) && !SnowmanRules.Sticks(2, 0.3, 1.2) && SnowmanRules.Sticks(2, 0.6, -0.2) && !SnowmanRules.Sticks(2, 0.3, -0.9), "balls that stick");
        Console.WriteLine($"Ice tests passed: ways of {shortest} to {longest} plates; {deals} yards solved, blocks {off / (double)deals:0.0} cells out in all");
        if (tune) Tune();
    }

    public static double[] PostRows = { 5.0, 14.0, 21.6 };
    public static DropRun Ramp(int flips)
    {
        var d = new DropRun();
        double[] rows = PostRows; int k = 0;
        foreach (double v in rows) { bool odd = k++ % 2 == 1; for (double u = odd ? -4.4 : -5.5 + 1.1; u <= 4.6; u += 2.2) d.pegs.Add(new DropRun.Peg { u = u + (odd ? 1.1 : 0), v = v, r = 0.2 }); }
        for (int i = 1; i < 6; i++) d.pegs.Add(new DropRun.Peg { u = -6 + 2 * i, v = 24.6, r = 0.12 });
        for (int i = 0; i < 3; i++) d.bars.Add(new DropRun.Bar { u = -3.6 + 3.6 * i, v = 10.2, half = 0.95, slope = (flips >> i & 1) == 0 ? 0.7 : -0.7, r = 0.14 });
        d.sliders.Add(new DropRun.Slider { u = 0, v = 18.8, half = 1.1, r = 0.16, swing = 3.6, period = 7, phase = 0 });
        return d;
    }
    // How a person does: they have an idea of a line that would land in the slot they want (one such line in 'ideas' they can think of: the surest), and a hand's
    // error in letting go. Then how many balls a whole game takes by the rule: a ball in a right slot stays, one that lands on a ball already there knocks it out, any other is only lost.
    static void Tune()
    {
        var random = new Random(11); double G() { double a = 0; for (int i = 0; i < 6; i++) a += random.NextDouble(); return (a - 3) * 1.4142; }
        double time = 0, hits = 0; int runs = 0; const int N = 40;
        foreach (int ideas in new[] { 3, 8 })
        {
            var lands = new double[6, 6];
            for (int want = 0; want < 6; want++)
                for (int game = 0; game < 60; game++)
                {
                    double[] best = null; int found = 0;
                    for (int tries = 0; tries < 4000 && found < ideas; tries++)
                    {
                        var d = Ramp(random.Next(8)); double u = -5 + 10 * random.NextDouble(), a = -50 + 100 * random.NextDouble(), ph = 7 * random.NextDouble(); d.Start(u, a * Math.PI / 180, ph); d.Run(60); time += d.Time; hits += d.Hits; runs++;
                        if (d.Slot(6) != want) continue; found++; var to = new double[6];
                        for (int i = 0; i < N; i++) { d.Start(u + 0.07 * G(), (a + 0.9 * G()) * Math.PI / 180, ph + 0.12 * G()); d.Run(60); to[d.Slot(6)] += 1.0 / N; }
                        if (best == null || to[want] > best[want]) best = to;
                    }
                    for (int s = 0; s < 6; s++) lands[want, s] += best[s] / 60;
                }
            var took = new List<int>();
            for (int game = 0; game < 4000; game++)
            {
                int n = 0, filled = 0;      // (bits)
                while (filled != 63 && n < 400) { n++; int want; do want = random.Next(6); while ((filled >> want & 1) != 0); double x = random.NextDouble(); int s = 0; while (s < 5 && (x -= lands[want, s]) > 0) s++; if (s == want) filled |= 1 << s; else filled &= ~(1 << s); }
                took.Add(n);
            }
            took.Sort(); Console.WriteLine($"best of {ideas} ideas: odds {string.Join(" ", Enumerable.Range(0, 6).Select(s => lands[s, s].ToString("0.00")))}; balls for a game: half within {took[2000]}, nine in ten within {took[3600]}");
        }
        Console.WriteLine($"a ball takes {time / runs:0.0} s and {hits / runs:0.0} knocks");
    }
}
