// Winter Walk: four of the Winter Isle's puzzles played on the ice island's link and base (Part), reworked on 2026-12-17 from the user's comments on the
// puzzle gallery (each puzzle's definition quotes its own): Build Three Snowmen ("snowmen"), Snowball Range ("range"), Blizzard Walk ("maze") and Sleigh Run
// ("run"). The host decides and publishes one line a puzzle; every PC draws from it. The rules that can be tested apart are in IceRules.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using BigPuzzleSDK;
using UnityEngine;

namespace WinterWalk
{
    public partial class IcePuzzles
    {
        public static string IsleState => (men != null ? "snowmen: " + men.Say : "") + " | " + (range != null ? "range: " + range.Say : "") + " | " + (maze != null ? "maze: " + maze.Say : "") + " | " + (sleighRun != null ? "run: " + sleighRun.Say : "");
        static SnowmenGame men; static RangeGame range; static MazeGame maze; static RunGame sleighRun;
        static readonly System.Random dealer = new System.Random(Guid.NewGuid().GetHashCode());

        // A set of a puzzle's items, as the host sees them: where each is, whether somebody has it, where it was last in a hand, how long it has lain still
        sealed class Things
        {
            public readonly int n; readonly PuzzleItem[] items; readonly Prop[] props;
            public readonly bool[] held, here; public readonly Vector3[] at, let; public readonly double[] still, free;      // (in the root's frame; 'let': where it was let go)
            static readonly Vector3 Nowhere = new Vector3(0f, -999f, 0f);
            public Things(int n) { this.n = n; items = new PuzzleItem[n]; props = new Prop[n]; held = new bool[n]; here = new bool[n]; at = new Vector3[n]; let = new Vector3[n]; still = new double[n]; free = new double[n]; }
            public void Set(int k, Transform t) { items[k] = t != null ? t.GetComponent<PuzzleItem>() : null; props[k] = null; held[k] = here[k] = false; still[k] = free[k] = -1; let[k] = Nowhere; }
            public Vector3 Home(int k) => items[k] != null ? items[k].transform.position : Vector3.zero;
            public void Look(Transform root, double now)
            {
                for (int k = 0; k < n; k++)
                {
                    here[k] = false;
                    if (items[k] == null) continue;
                    if (props[k] == null) { props[k] = DiscGolf.PropOf(items[k]); if (props[k] == null) continue; }
                    Vector3 p = root.InverseTransformPoint(props[k].transform.position); here[k] = true;
                    bool h = items[k].IsHeld;
                    try { h |= props[k].exclusiveHolder != null || props[k]._collidersAreHeld || props[k]._isInInventory; } catch (Exception) { }
                    if (h) { let[k] = p; still[k] = free[k] = -1; }
                    else
                    {
                        if (free[k] < 0) free[k] = now;
                        if ((p - at[k]).sqrMagnitude > 0.0004f) still[k] = -1;
                        if (still[k] < 0) still[k] = now;
                    }
                    held[k] = h; at[k] = p;
                }
            }
            public bool Loose(int k) => here[k] && !held[k];
            public double Still(int k, double now) => still[k] < 0 ? 0 : now - still[k];
            public void Lay(int k, Vector3 world, Quaternion turn)
            {
                if (items[k] == null || props[k] == null) return;
                Fix(k, false); items[k].SendTo(world);
                try { props[k].transform.rotation = turn; if (props[k].rb != null) props[k].rb.rotation = turn; } catch (Exception) { }
                still[k] = free[k] = -1; let[k] = Nowhere;
            }
            public void LayHome(int k) { if (items[k] != null) Lay(k, Home(k) + Vector3.up * 0.02f, items[k].transform.rotation); }
            // fixed in the air: put where it is wanted and kept there
            public void Put(int k, Vector3 world) { try { props[k].transform.position = world; if (props[k].rb != null) props[k].rb.position = world; } catch (Exception) { } }
            public void Fix(int k, bool on)
            {
                try
                {
                    Rigidbody body = props[k] != null ? props[k].rb : null;
                    if (body == null || body.isKinematic == on) return;
                    if (on) { props[k].ServerSetUnpinned(); body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
                    body.isKinematic = on;
                }
                catch (Exception) { }
            }
        }
        static bool Within(Transform box, Vector3 world) { if (box == null) return false; Vector3 q = box.InverseTransformPoint(world); return Math.Abs(q.x) < 0.5f && Math.Abs(q.y) < 0.5f && Math.Abs(q.z) < 0.5f; }
        static int Players(Func<Vector3, bool> where)
        {
            int n = 0; IReadOnlyList<PuzzlePlayer> all = PuzzleSDK.players;
            for (int i = 0; all != null && i < all.Count; i++) if (all[i] != null && all[i].isOnline && where(all[i].position)) n++;
            return n;
        }
        // the SDK's own lamps and bars (the host switches them, and they reach everyone by themselves)
        static void Lamp(Transform t, bool on) { PuzzleLight l = t != null ? t.GetComponent<PuzzleLight>() : null; if (l == null || l.IsOn == on) return; if (on) l.TurnOn(); else l.TurnOff(); }
        static void Bar(Transform t, int value) { PuzzleProgressBar p = t != null ? t.GetComponent<PuzzleProgressBar>() : null; if (p == null || p.Progress == value) return; if (value == 0) p.Reset(); else if (value == p.Progress + 1) p.Increment(); else p.SetProgress(value); }

        // ================================================================ Build Three Snowmen
        // "N1|running|stacked balls (bits: plot * 3 + size)". A large ball let go in a bowl settles in its middle; a medium one that comes near the large
        // one's upper half sticks on top of it, and a small one on that. A ball lifted off takes away what held up those over it. Whole snowmen are dressed
        public static int TestSnowman = -1;      // (host: plot (0 to 2) * 10 + size: drops a ball of that size at the side of where it belongs)
        sealed class SnowmenGame : Part
        {
            public SnowmenGame() : base("snowmen") { }
            static readonly string[] Sizes = { "Large", "Medium", "Small" };
            readonly Things balls = new Things(9);                 // (size * 3 + which)
            readonly Transform[] plots = new Transform[3], dress = new Transform[3], lamps = new Transform[9];
            readonly int[] seat = new int[9];                      // (plot * 3 + size: the ball there, or -1)
            readonly Vector3[] from = new Vector3[9]; readonly double[] when = new double[9]; readonly bool[] lifted = new bool[9];
            int told, heard = -1;

            protected override void Found()
            {
                for (int s = 0; s < 3; s++) for (int i = 0; i < 3; i++) balls.Set(s * 3 + i, T("Snowball " + Sizes[s] + " " + (i + 1)));
                for (int p = 0; p < 3; p++) { plots[p] = T("Snowman Plot " + (p + 1)); dress[p] = T("Snowman Dress " + (p + 1)); }
                for (int k = 0; k < 9; k++) { lamps[k] = T("Plot Lamp " + (k + 1)); seat[k] = -1; }
                heard = -1;
            }
            int Bits() { int b = 0; for (int k = 0; k < 9; k++) if (seat[k] >= 0) b |= 1 << k; return b; }
            void Tell(bool on) { told = Bits(); Publish("N1|" + (on ? 1 : 0) + "|" + told); }
            protected override void Begin() { for (int k = 0; k < 9; k++) seat[k] = -1; Tell(true); }
            protected override void End()
            {
                if (!Won) { for (int k = 0; k < 9; k++) { if (seat[k] >= 0) balls.Fix(seat[k], false); seat[k] = -1; Lamp(lamps[k], false); } Bar(T("Tally Bar Fort"), 0); }
                Tell(false);
            }
            public override void Asked(string[] f, double now) { }
            Vector3 Seat(int k) => plots[k / 3].position + Vector3.up * (float)SnowmanRules.Height(k % 3);
            int SeatOf(int ball) { for (int k = 0; k < 9; k++) if (seat[k] == ball) return k; return -1; }

            protected override void Host(double now)
            {
                if (plots[0] == null || plots[1] == null || plots[2] == null) return;
                balls.Look(root, now);
                if (TestSnowman >= 0)
                {
                    int p = TestSnowman / 10, s = TestSnowman % 10; TestSnowman = -1;
                    for (int i = 0; i < 3 && p < 3 && s < 3; i++) { int b = s * 3 + i; if (!balls.Loose(b) || SeatOf(b) >= 0) continue; balls.Lay(b, Seat(p * 3 + s) + new Vector3(0.35f, s == 0 ? 0.3f : 0.15f, 0.1f), root.rotation); break; }
                    return;
                }
                for (int k = 0; k < 9; k++)
                {
                    int b = seat[k];
                    if (b < 0) continue;
                    bool bare = k % 3 > 0 && seat[k - 1] < 0;      // (what carried it has been taken away)
                    if (!balls.here[b] || balls.held[b] || bare)
                    {
                        // (never while it is held: the game holds a thing in a hand by fixing its body itself, and one set free there fell through the ground)
                        if (balls.held[b]) lifted[b] = true; else balls.Fix(b, false);
                        seat[k] = -1;
                        Log("snowmen: the " + Sizes[k % 3].ToLowerInvariant() + " ball of plot " + (k / 3 + 1) + (bare ? " has fallen" : " was lifted off"));
                        continue;
                    }
                    float t = Mathf.Clamp01((float)(now - when[k]) / 0.22f); Vector3 want = Vector3.Lerp(from[k], Seat(k), t * t * (3f - 2f * t));
                    balls.Fix(b, true);
                    if ((root.TransformPoint(balls.at[b]) - want).sqrMagnitude > 0.00005f) balls.Put(b, want);
                }
                for (int b = 0; b < 9; b++)
                {
                    if (!balls.Loose(b) || SeatOf(b) >= 0) continue;
                    if (lifted[b]) { lifted[b] = false; balls.Fix(b, false); }
                    int s = b / 3; Vector3 at = root.TransformPoint(balls.at[b]);
                    for (int p = 0; p < 3; p++)
                    {
                        int k = p * 3 + s;
                        if (seat[k] >= 0 || s > 0 && (seat[k - 1] < 0 || now - balls.free[b] > 4)) continue;      // (only one just let go: a ball lying in the bowl does not hop up)
                        Vector3 d = at - (s == 0 ? plots[p].position : Seat(k - 1)); double across = Math.Sqrt(d.x * d.x + d.z * d.z);
                        if (s == 0 ? !(across < SnowmanRules.BowlReach && d.y > -0.5f && d.y < 1.1f && now - balls.free[b] > 0.25) : !SnowmanRules.Sticks(s, across, d.y)) continue;
                        seat[k] = b; from[k] = at; when[k] = now; balls.Fix(b, true);
                        Log("snowmen: a " + Sizes[s].ToLowerInvariant() + " ball on plot " + (p + 1));
                        break;
                    }
                }
                int bits = Bits();
                if (bits == told) return;
                int count = 0; for (int k = 0; k < 9; k++) { bool on = (bits >> k & 1) != 0; Lamp(lamps[k], on); if (on) count++; }
                Bar(T("Tally Bar Fort"), count);
                Tell(true);
                if (bits == 511 && !Won) Win();
            }
            protected override void Heard(string[] f)
            {
                bool on = f.Length == 3 && f[0] == "N1" && f[1] == "1"; int bits = f.Length == 3 && f[0] == "N1" ? int.Parse(f[2]) : 0;
                for (int p = 0; p < 3; p++)
                {
                    bool whole = (bits >> (p * 3) & 7) == 7, was = heard >= 0 && (heard >> (p * 3) & 7) == 7; Show(dress[p], whole);
                    if (heard < 0 || plots[p] == null) continue;
                    if (whole && !was) Sound("Chime", plots[p].position + Vector3.up, 0.9f);
                    else if (((bits & ~heard) >> (p * 3) & 7) != 0) Sound("Knock", plots[p].position + Vector3.up * 0.6f, 0.6f, 0.65f);
                }
                heard = bits; Say = (on ? "running" : "still") + ", stacked " + Convert.ToString(bits, 2).PadLeft(9, '0');
            }
            protected override void Draw(double now, Vector3 eye, bool near) { }
        }

        // ================================================================ Snowball Range
        // "R1|running|round|lanes in play (bits)|the round's start|lanes lit (bits)|rounds done". A ball counts if it was let go from a stand, and lights its basket for
        // Together seconds; every basket in play lit at once ends the round. A ball goes back to its bucket as soon as it has come to rest
        public static int TestThrow = -1;         // (host: drops a ball into that lane's basket, 0 to 3, as if thrown from its stand; 4: into every one in play; + 10: as if let go out on the range)
        public static int TestThrowers;           // (host: as if that many players were in the walk)
        sealed class RangeGame : Part
        {
            public RangeGame() : base("range") { }
            const int L = RangeRules.Lanes, Each = 6, N = L * Each;
            readonly Things balls = new Things(N); readonly double[] counted = new double[N], hit = new double[L];
            readonly Transform[] baskets = new Transform[L], lit = new Transform[L], flags = new Transform[L];
            int round, mask = 15, lights, finished; double t0, nextCount; float foot;
            int hRound, hMask = 15, hLit, hDone = -1, flashed; double hT0 = -99, flash = -9; bool hOn;

            protected override void Found()
            {
                for (int b = 0; b < N; b++) { balls.Set(b, T("Snowball " + (b + 1))); counted[b] = -1; }
                for (int k = 0; k < L; k++) { baskets[k] = T("Range Basket " + k); lit[k] = baskets[k] != null ? baskets[k].Find("Lit") : null; flags[k] = T("Range Flag " + k); }
                Transform f = T("Range Floor"); foot = f != null ? f.localPosition.y : 0f; hDone = -1;
            }
            void Tell(bool on) => Publish("R1|" + (on ? 1 : 0) + "|" + round + "|" + mask + "|" + F(t0, "0.00") + "|" + lights + "|" + finished);
            static int Throwers() => RangeRules.Mask(TestThrowers > 0 ? TestThrowers : Online());
            static int Count(int m) { int n = 0; for (; m != 0; m >>= 1) n += m & 1; return n; }
            protected override void Begin() { round = finished = lights = 0; mask = Throwers(); t0 = Mirror.NetworkTime.time; Array.Clear(hit, 0, L); Bar(T("Tally Bar Range"), 0); Tell(true); Log("range: lanes " + mask); }
            protected override void End()
            {
                if (Won) lights = mask; else { round = finished = lights = 0; mask = 15; t0 = Mirror.NetworkTime.time - 60; Bar(T("Tally Bar Range"), 0); }
                Tell(false);
            }
            public override void Asked(string[] f, double now) { }
            Vector3 Rim(int lane, double now, int r, int m, double start) { RangeRules.At(lane, r, now - start, (m >> lane & 1) != 0, out double x, out double y, out double z); return new Vector3((float)x, foot + (float)y, (float)z); }
            static bool FromStand(Vector3 p) => p.z < RangeRules.Line + 0.45 && p.z > RangeRules.Line - 5 && p.x > RangeRules.First - 3 && p.x < RangeRules.LaneX(L - 1) + 3;

            protected override void Host(double now)
            {
                balls.Look(root, now);
                if (TestThrow >= 0)
                {
                    bool bad = TestThrow >= 10; int which = TestThrow % 10; TestThrow = -1;
                    for (int k = 0; k < L; k++)
                        for (int b = k * Each; b < (k + 1) * Each && (k == which || which == 4 && (mask >> k & 1) != 0); b++)
                        {
                            if (!balls.Loose(b) || counted[b] > 0) continue;
                            balls.Lay(b, root.TransformPoint(Rim(k, now, round, mask, t0) + Vector3.up * 0.4f), root.rotation);
                            balls.let[b] = new Vector3((float)RangeRules.LaneX(k), foot + 1.2f, (float)RangeRules.Line + (bad ? 3f : -1f)); break;
                        }
                    return;
                }
                if (Won) return;
                // fewer players than when the round began: fewer baskets (more only with the next round)
                if (now > nextCount) { nextCount = now + 2; int m = Throwers(); if (Count(m) < Count(mask)) { mask = m; lights &= m; Tell(true); } }

                for (int b = 0; b < N; b++)
                {
                    if (!balls.here[b]) continue;
                    if (balls.held[b]) { counted[b] = -1; continue; }
                    Vector3 at = balls.at[b];
                    for (int k = 0; k < L && counted[b] < 0; k++)
                    {
                        if ((mask >> k & 1) == 0) continue;
                        Vector3 d = at - Rim(k, now, round, mask, t0);
                        if (Math.Abs(d.x) > 0.56f || Math.Abs(d.z) > 0.56f || d.y > 0.02f || d.y < -0.66f) continue;
                        counted[b] = now;
                        if (!FromStand(balls.let[b])) { Log("range: a ball in basket " + k + " that was not thrown from a stand"); break; }
                        hit[k] = now; Log("range: basket " + k + " hit");
                    }
                    Vector3 home = root.InverseTransformPoint(balls.Home(b));
                    if ((at - home).sqrMagnitude < 0.09f) { if (balls.Still(b, now) > 0.3) counted[b] = -1; continue; }
                    if (counted[b] > 0 ? now - counted[b] > 0.9 : balls.Still(b, now) > 0.8 || now - balls.free[b] > 7) { balls.LayHome(b); counted[b] = -1; }
                }
                if (now - t0 > RangeRules.Rise * 0.5 && RangeRules.All(mask, hit, now))
                {
                    finished++; Array.Clear(hit, 0, L); Bar(T("Tally Bar Range"), finished); Log("range: round " + finished + " done");
                    if (finished >= RangeRules.Rounds) { lights = mask; Tell(true); Win(); return; }
                    round = finished; mask = Throwers(); t0 = now + 0.8; lights = 0; Tell(true);      // (the lamps stay lit a moment: see Draw)
                    return;
                }
                int on = 0;
                for (int k = 0; k < L; k++) if ((mask >> k & 1) != 0 && hit[k] > 0 && now - hit[k] <= RangeRules.Together) on |= 1 << k;
                if (on != lights) { lights = on; Tell(true); }
            }
            protected override void Heard(string[] f)
            {
                if (f.Length != 7 || f[0] != "R1") { hOn = false; hRound = 0; hMask = 15; hLit = 0; hT0 = -99; hDone = 0; Say = "still"; return; }
                int done = int.Parse(f[6]), more = int.Parse(f[5]) & ~hLit;
                if (hDone >= 0)
                {
                    for (int k = 0; k < L; k++) if ((more >> k & 1) != 0 && baskets[k] != null && done == hDone) Sound("Knock", baskets[k].position, 0.8f, 1.1f);
                    if (done > hDone) { flash = Mirror.NetworkTime.time; flashed = hMask; if (baskets[1] != null) Sound("Chime", baskets[1].position, 0.8f); }
                }
                hOn = f[1] == "1"; hRound = int.Parse(f[2]); hMask = int.Parse(f[3]); hT0 = D(f[4]); hLit = int.Parse(f[5]); hDone = done;
                Say = (hOn ? "running" : "still") + ", round " + hRound + ", lanes " + hMask + ", lit " + hLit + ", done " + hDone;
            }
            protected override void Draw(double now, Vector3 eye, bool near)
            {
                if (!near) return;
                for (int k = 0; k < L; k++)
                {
                    if (baskets[k] == null) continue;
                    Vector3 to = Rim(k, now, hRound, hMask, hT0);
                    if ((baskets[k].localPosition - to).sqrMagnitude > 1e-6f) baskets[k].localPosition = to;
                    Show(lit[k], (hLit >> k & 1) != 0 || now - flash < 0.8 && (flashed >> k & 1) != 0); Show(flags[k], hOn && (hMask >> k & 1) != 0);
                }
            }
        }

        // ================================================================ Blizzard Walk
        // "M1|running|seen|the order|found|wrong tries". The order is marked over the alcoves, to be read from the crow's nest alone, while somebody is in it. Standing
        // in an alcove out of turn starts the whole walk again in a new order; so does leaving the nest empty
        public static bool TestNest;             // (host: as if somebody stood in the nest)
        public static int TestAlcove;            // (host: as if a player stood in that alcove, 1 to 12; 0 nobody)
        public static float NestGrace = 4f, AlcoveDwell = 1.5f;
        sealed class MazeGame : Part
        {
            public MazeGame() : base("maze") { }
            const int N = MazeOrders.All, K = MazeOrders.Wanted;
            readonly Transform[] pads = new Transform[N], lamps = new Transform[N], trays = new Transform[N], marks = new Transform[K], green = new Transform[K], bars = new Transform[4];
            int[] order = new int[0]; readonly bool[] armed = new bool[N]; readonly double[] dwell = new double[N];
            bool seen; int found, wrong, hFound = -1, hWrong; double lastSeen, nextLook, before;

            protected override void Found()
            {
                for (int i = 0; i < N; i++) { pads[i] = T("Pad " + (i + 1)); lamps[i] = T("Pad Lamp " + (i + 1)); trays[i] = T("Order Tray " + (i + 1)); }
                for (int i = 0; i < K; i++) { marks[i] = T("Order Mark " + (i + 1)); green[i] = T("Order Done " + (i + 1)); }
                string[] b = { "Seek Bar Nest", "Seek Bar Maze S", "Seek Bar Maze N", "Seek Bar Archway" }; for (int i = 0; i < 4; i++) bars[i] = T(b[i]);
                hFound = -1;
            }
            void Tell(bool on) => Publish("M1|" + (on ? 1 : 0) + "|" + (seen ? 1 : 0) + "|" + Join(order) + "|" + found + "|" + wrong);
            void Clear() { found = 0; for (int i = 0; i < N; i++) { armed[i] = false; dwell[i] = 0; Lamp(lamps[i], false); } foreach (Transform b in bars) Bar(b, 0); }
            protected override void Begin() { wrong = 0; seen = false; lastSeen = -99; order = MazeOrders.Deal(dealer, order); Clear(); Tell(true); Log("maze: dealt"); }
            protected override void End() { seen = false; if (!Won) { order = new int[0]; Clear(); } Tell(false); }
            public override void Asked(string[] f, double now) { }
            bool InPad(int i, Vector3 world) { Vector3 q = pads[i].InverseTransformPoint(world); return Math.Abs(q.x) < 1f && Math.Abs(q.z) < 1f && q.y > -0.6f && q.y < 2.6f; }

            protected override void Host(double now)
            {
                if (now < nextLook || Won) return;
                double step = Math.Max(0, Math.Min(0.3, now - before)); before = now; nextLook = now + 0.1;
                Transform a = T("Nest Watch 0"), c = T("Nest Watch 1");
                if (TestNest || Players(p => Within(a, p) || Within(c, p)) > 0) { lastSeen = now; if (!seen) { seen = true; Tell(true); } }
                else if (seen && now - lastSeen > NestGrace) { seen = false; order = MazeOrders.Deal(dealer, order); Clear(); Tell(true); Log("maze: the nest left empty, a new order"); }
                for (int i = 0; i < N; i++)
                {
                    if (pads[i] == null) continue;
                    int pad = i; bool someone = TestAlcove == i + 1 || Players(p => InPad(pad, p)) > 0;
                    if (!someone) { armed[i] = true; dwell[i] = 0; continue; }
                    if (!armed[i] || !seen) continue;      // (who stood there as it was dealt has to step out first)
                    dwell[i] += step;
                    if (dwell[i] < AlcoveDwell) continue;
                    armed[i] = false; dwell[i] = 0; int turn = Array.IndexOf(order, i);
                    if (turn >= 0 && turn < found) continue;      // (one already found: nothing to lose there)
                    if (turn != found) { wrong++; Log("maze: alcove " + (i + 1) + " out of turn"); order = MazeOrders.Deal(dealer, order); Clear(); Tell(true); return; }
                    found++; Lamp(lamps[i], true); foreach (Transform b in bars) Bar(b, found);
                    Log("maze: alcove " + (i + 1) + " found, " + found + " of " + K); Tell(true);
                    if (found >= K) Win();
                    return;
                }
            }
            protected override void Heard(string[] f)
            {
                bool on = false, show = false; int[] l = new int[0]; int done = 0, bad = 0;
                if (f.Length == 6 && f[0] == "M1") { on = f[1] == "1"; show = on && f[2] == "1"; l = Ints(f[3]).ToArray(); done = int.Parse(f[4]); bad = int.Parse(f[5]); }
                for (int i = 0; i < K; i++)
                {
                    bool here = (show || done >= K) && i < l.Length && trays[l[i]] != null;      // (a walk that is done stays to be seen)
                    if (here) foreach (Transform m in new[] { marks[i], green[i] }) if (m != null) m.localPosition = trays[l[i]].localPosition;
                    Show(marks[i], here && i >= done); Show(green[i], here && i < done);
                }
                if (hFound >= 0)
                {
                    if (done > hFound && done <= l.Length && pads[l[done - 1]] != null) Sound("Chime", pads[l[done - 1]].position + Vector3.up * 1.5f, 1f, 0.9f + 0.06f * done);
                    if (bad > hWrong && root != null) { Transform nest = T("Nest Watch 0"); Sound("Wrong", root.position + Vector3.up * 2f, 1f); if (nest != null) Sound("Wrong", nest.position, 0.7f); }
                }
                hFound = done; hWrong = bad;
                Say = (on ? "running" : "still") + ", " + (show ? "seen" : "not seen") + ", order " + string.Join(",", l.Select(i => i + 1)) + ", found " + done + ", wrong " + bad;
            }
            protected override void Draw(double now, Vector3 eye, bool near) { }
        }

        // ================================================================ Sleigh Run
        // "L1|running|the list|presents in the sleigh (how many, to 6)|checks|right at the last check (-1: not five in it)". The list stands as little presents by the sleigh;
        // the button there judges a load of exactly five and lights a lamp for each right one, never saying which
        public static int TestLoad = -1;         // (host: lays so many right presents, and wrong ones up to five, in the sleigh)
        public static bool TestCheck;            // (host: as if the button were pressed)
        sealed class RunGame : Part
        {
            public RunGame() : base("run") { }
            const int N = RunOrders.All, K = RunOrders.Wanted;
            readonly Things presents = new Things(N); readonly Transform[] wish = new Transform[N], places = new Transform[K], dots = new Transform[K], lamps = new Transform[K];
            int[] list = new int[0]; int load, checks, right, hLoad = -1, hChecks; double nextLook; bool check;

            protected override void Found()
            {
                for (int k = 0; k < N; k++) { presents.Set(k, T("Present " + (k + 1))); wish[k] = T("Wish " + k); }
                for (int i = 0; i < K; i++) { places[i] = T("Wish Place " + i); dots[i] = T("Load Dot " + i); lamps[i] = T("Check Lamp " + i); }
                hLoad = -1;
            }
            void Tell(bool on) => Publish("L1|" + (on ? 1 : 0) + "|" + Join(list) + "|" + load + "|" + checks + "|" + right);
            protected override void Begin()
            {
                list = RunOrders.Deal(dealer); load = checks = 0; right = -1; check = false; presents.Look(root, Mirror.NetworkTime.time);
                for (int k = 0; k < N; k++) if (presents.Loose(k) && (root.TransformPoint(presents.at[k]) - presents.Home(k)).magnitude > 0.35f) presents.LayHome(k);
                Tell(true); Log("run: the list is " + Join(list));
            }
            protected override void End() { if (!Won) { list = new int[0]; right = -1; } Tell(false); }
            public override void Asked(string[] f, double now) { if (f[0] == "press" && running) check = true; }
            List<int> Load() { var l = new List<int>(); Transform bed = T("Sleigh Bed"); for (int k = 0; k < N; k++) if (presents.Loose(k) && Within(bed, root.TransformPoint(presents.at[k]))) l.Add(k); return l; }
            protected override void Host(double now)
            {
                if (TestCheck) { TestCheck = false; check = true; }
                if (TestLoad >= 0)
                {
                    presents.Look(root, now); int good = TestLoad; TestLoad = -1; Transform bed = T("Sleigh Bed");
                    foreach (int k in Load()) presents.LayHome(k);
                    for (int i = 0; i < K; i++) { int k = i < good ? list[i] : list[i] ^ 1; presents.Lay(k, bed.TransformPoint(new Vector3(-0.38f + 0.19f * i, 0f, i % 2 == 0 ? -0.22f : 0.22f)), root.rotation); }
                    nextLook = now + 1.5; return;
                }
                if (now < nextLook && !check) return;
                nextLook = now + 0.2; presents.Look(root, now);
                List<int> l = Load(); int n = Math.Min(6, l.Count);
                if (check)
                {
                    check = false; checks++; load = n; right = l.Count == K ? RunOrders.Right(list, l) : -1;
                    Log("run: checked, " + l.Count + " in the sleigh, right " + right); Tell(true);
                    if (right == K && !Won) Win();
                    return;
                }
                if (n != load) { load = n; Tell(true); }
            }
            protected override void Heard(string[] f)
            {
                bool on = false; int[] l = new int[0]; int n = 0, c = 0, r = -1;
                if (f.Length == 6 && f[0] == "L1") { on = f[1] == "1"; l = Ints(f[2]).ToArray(); n = int.Parse(f[3]); c = int.Parse(f[4]); r = int.Parse(f[5]); }
                for (int k = 0; k < N; k++)
                {
                    int at = Array.IndexOf(l, k); bool here = at >= 0 && at < K && places[at] != null;
                    if (here && wish[k] != null) wish[k].localPosition = places[at].localPosition;
                    Show(wish[k], here);
                }
                for (int i = 0; i < K; i++) { Show(dots[i], i < n && n <= K); Show(lamps[i], i < r); }
                Transform b = T("Sleigh Bed");
                if (hLoad >= 0 && b != null)
                {
                    if (c > hChecks) Sound(r == K ? "Chime" : "Wrong", b.position, 0.9f);
                    else if (n > hLoad) Sound("Knock", b.position, 0.5f);
                }
                hLoad = n; hChecks = c;
                Say = (on ? "running" : "still") + ", list " + Join(l) + ", in the sleigh " + n + ", checks " + c + ", right " + r;
            }
            protected override void Draw(double now, Vector3 eye, bool near) { }
        }
    }
}
