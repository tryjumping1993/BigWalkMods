// Winter Walk: Frozen Freight (see FrozenFreightPuzzle.cs). The host's word: "F1|running|goals|where they started|where they are|block:from:when,..."
using System;
using System.Collections.Generic;
using System.Linq;
using BigPuzzleSDK;
using UnityEngine;

namespace WinterWalk
{
    public partial class IcePuzzles
    {
        public static int TestPush = -1;      // (host: block * 4 + way: 0 east, 1 west, 2 north, 3 south)
        public static bool TestSolve;         // (host: play the answer, a push every 0.7 s)

        sealed class FreightGame : Part
        {
            public FreightGame() : base("freight") { }
            const int Cols = 9, Rows = 8;
            const float C = 2f, PlanCell = 0.24f, SlideTime = 0.55f;
            Transform yardAt, plan;
            FreightYard yard;
            readonly Transform[] blocks = new Transform[6], marks = new Transform[6], homes = new Transform[6];
            readonly Vector3[] rest = new Vector3[6];

            // host
            int[] goals = new int[0], start = new int[0], at = new int[0];
            readonly int[] from = new int[6]; readonly double[] when = new double[6];
            double doneAt = -1, nextSolve;
            readonly List<int> answer = new List<int>();
            readonly System.Random random = new System.Random(Guid.NewGuid().GetHashCode());

            // as heard
            int[] hGoals = new int[0], hAt = new int[0];
            readonly int[] hFrom = new int[6]; readonly double[] hWhen = new double[6];
            bool hOn; int hHome = -1;

            protected override void Found()
            {
                yardAt = T("Freight Yard"); plan = T("Freight Plan");
                var pillars = new List<int>(); int gate = 4;
                foreach (string n in named.Keys)
                {
                    if (n.StartsWith("Freight Pillar ", StringComparison.Ordinal)) pillars.Add(int.Parse(n.Substring(15)));
                    else if (n.StartsWith("Freight Entrance ", StringComparison.Ordinal)) gate = int.Parse(n.Substring(17));
                }
                yard = new FreightYard(Cols, Rows, gate, pillars);
                for (int i = 0; i < 6; i++)
                {
                    blocks[i] = T("Freight Block " + i); marks[i] = T("Freight Mark " + i); homes[i] = T("Freight Home " + i);
                    if (blocks[i] != null) rest[i] = blocks[i].localPosition;
                }
                hHome = -1;
            }
            Vector3 Spot(int cell) => yardAt.localPosition + new Vector3(cell % Cols * C, 0f, cell / Cols * C);
            void Tell(bool on)
            {
                var moves = new List<string>();
                for (int i = 0; i < at.Length; i++) if (when[i] > 0) moves.Add(i + ":" + from[i] + ":" + F(when[i], "0.00"));
                Publish("F1|" + (on ? 1 : 0) + "|" + Join(goals) + "|" + Join(start) + "|" + Join(at) + "|" + string.Join(",", moves));
            }

            protected override void Begin()
            {
                int players = Online();
                answer.Clear();
                yard.Deal(players <= 2 ? 4 : players == 3 ? 5 : 6, random, out goals, out start, answer);
                at = (int[])start.Clone(); Array.Clear(when, 0, 6); doneAt = -1;
                Tell(true);
                Log("frozen freight: " + at.Length + " blocks dealt, " + answer.Count + " pushes from home");
            }
            protected override void End()
            {
                if (!Won) { goals = new int[0]; at = new int[0]; start = new int[0]; }
                Tell(false);
            }

            bool Push(int k, int d, double now)
            {
                if (k < 0 || k >= at.Length || d < 0 || d > 3 || !yard.CanPush(at, k, d) || now - when[k] < SlideTime) return false;
                int to = yard.Step(at[k], d);
                Vector3 spot = root.TransformPoint(Spot(to));
                IReadOnlyList<PuzzlePlayer> all = PuzzleSDK.players;
                for (int i = 0; all != null && i < all.Count; i++)      // (nobody is crushed)
                {
                    PuzzlePlayer p = all[i];
                    if (p == null || !p.isOnline) continue;
                    Vector3 o = p.position - spot;
                    if (Math.Abs(o.x) < 1.15f && Math.Abs(o.z) < 1.15f && o.y < 2.6f && o.y > -0.5f) return false;
                }
                from[k] = at[k]; at[k] = to; when[k] = now;
                Tell(true);
                return true;
            }
            public override void Asked(string[] f, double now)
            {
                if (!running) return;
                if (f[0] == "reset")
                {
                    at = (int[])start.Clone(); Array.Clear(when, 0, 6); doneAt = -1;
                    Tell(true);
                    Log("frozen freight: the blocks set back");
                }
                else if (f[0] == "push") Push(int.Parse(f[1]), int.Parse(f[2]), now);
            }
            protected override void Host(double now)
            {
                if (TestPush >= 0) { int m = TestPush; TestPush = -1; Last = "push " + m / 4 + " " + m % 4 + ": " + Push(m / 4, m % 4, now); }
                if (TestSolve && now > nextSolve)
                {
                    nextSolve = now + 0.7;
                    if (answer.Count == 0) TestSolve = false;
                    else if (Push(answer[0] / 4, answer[0] % 4, now)) answer.RemoveAt(0);
                }
                bool home = at.Length > 0;
                for (int i = 0; i < at.Length; i++) if (at[i] != goals[i]) home = false;
                if (!home) doneAt = -1;
                else if (doneAt < 0) doneAt = now + SlideTime + 0.6;
                else if (now > doneAt) { doneAt = now + 99999; Win(); }
            }

            protected override void Heard(string[] f)
            {
                hOn = false; hGoals = new int[0]; hAt = new int[0]; Array.Clear(hWhen, 0, 6);
                if (f.Length == 6 && f[0] == "F1")
                {
                    hOn = f[1] == "1"; hGoals = Ints(f[2]).ToArray(); hAt = Ints(f[4]).ToArray();
                    foreach (string s in f[5].Split(','))
                    {
                        string[] p = s.Split(':');
                        if (p.Length == 3) { int k = int.Parse(p[0]); hFrom[k] = int.Parse(p[1]); hWhen[k] = D(p[2]); }
                    }
                }
                int home = 0; double now = Mirror.NetworkTime.time;
                for (int i = 0; i < 6; i++)
                {
                    bool live = i < hAt.Length && i < hGoals.Length, right = live && hAt[i] == hGoals[i];
                    if (right) home++;
                    Show(blocks[i], live || hAt.Length == 0); Show(marks[i], live); Show(homes[i], right);
                    if (live && plan != null)
                    {
                        Vector3 p = plan.localPosition + new Vector3(hGoals[i] % Cols * PlanCell, hGoals[i] / Cols * PlanCell, 0f);
                        if (marks[i] != null) marks[i].localPosition = p;
                        if (homes[i] != null) homes[i].localPosition = p + new Vector3(0f, 0f, 0.004f);
                    }
                    if (blocks[i] == null || yardAt == null) continue;
                    if (!live) blocks[i].localPosition = rest[i];
                    else if (hWhen[i] <= 0) blocks[i].localPosition = Spot(hAt[i]);
                    else if (now - hWhen[i] < 0.4) Sound("Slide", blocks[i].position + Vector3.up, 1f, 0.94f + 0.03f * i);
                }
                if (hHome >= 0 && home > hHome && plan != null) Sound("Chime", plan.position, 0.5f);      // (it plays in the map room)
                hHome = home;
                Say = (hOn ? "running" : "still") + ", blocks " + Join(hAt) + " to " + Join(hGoals) + ", " + home + " home";
            }

            protected override void Draw(double now, Vector3 eye, bool near)
            {
                if (yardAt == null) return;
                for (int i = 0; i < hAt.Length; i++)
                {
                    if (hWhen[i] <= 0 || blocks[i] == null) continue;
                    float t = Mathf.Clamp01((float)(now - hWhen[i]) / SlideTime);
                    blocks[i].localPosition = Vector3.Lerp(Spot(hFrom[i]), Spot(hAt[i]), t * t * (3f - 2f * t));
                    if (t >= 1f) hWhen[i] = 0;
                }
                if (!near || !pressed || !hOn) return;
                if (Looks(T("Freight Reset"), 3f)) { Ask("reset"); return; }

                // a push: the block this player looks at, from the cell beside it (not from a corner), away from them
                Camera cam = Camera.main;
                Vector3 o = cam.transform.position, d = cam.transform.forward;
                float best = 3.2f; int k = -1;
                foreach (RaycastHit hit in Physics.RaycastAll(o, d, best, ~0, QueryTriggerInteraction.Ignore))
                {
                    Collider c = hit.collider;
                    if (c == null || hit.distance >= best || !c.name.StartsWith("Freight Block ", StringComparison.Ordinal)) continue;
                    best = hit.distance; k = int.Parse(c.name.Substring(14));
                }
                if (k < 0 || k >= hAt.Length) return;
                Vector3 me = root.InverseTransformPoint(o) - Spot(hAt[k]);
                float ax = Math.Abs(me.x), az = Math.Abs(me.z);
                if (Math.Max(ax, az) > 2.7f || Math.Min(ax, az) > 1.05f) return;
                Ask("push " + k + " " + (ax > az ? (me.x > 0f ? 1 : 0) : (me.z > 0f ? 3 : 2)));
            }
        }
    }
}
