// Winter Walk: Snow Bridge (see SnowBridgePuzzle.cs; 2026-12-17, the user: "Rework snow bridge to require at least two players, one that has information
// regarding how symbol marked (using the game's original set of symbols) blocks need to be placed in the slots before the bridges come up").
// Not on the ice island: it only runs on the same link and base (Part). The host's word: "B1|running|read|first order|second order|spans up|slots filled (bits)|wrong tries"
//
// The order is there only while somebody stands in the lookout: left empty for Grace seconds it is dealt anew, and nothing is judged meanwhile. So one
// player alone can neither carry the order over in their head nor try the slots one after another, and nobody is shut in.
using System;
using System.Collections.Generic;
using BigPuzzleSDK;
using UnityEngine;

namespace WinterWalk
{
    public partial class IcePuzzles
    {
        public static bool TestRead;          // (host: as if somebody stood in the lookout)
        public static int TestBlock = -1;     // (host: block * 10 + slot: lays that block in that slot; slots 0-2 the first cradle's, 3-5 the second's; slot 9: home)
        public static float BridgeGrace = 4f;

        sealed class BridgeGame : Part
        {
            public BridgeGame() : base("bridge") { }
            const int N = BridgeOrders.All;
            const float Up = 3.6f, PierHalf = 1.8f, Lip = 7.2f, Slot = 0.8f;      // (SnowBridgePuzzle.cs has them too)
            readonly PuzzleItem[] items = new PuzzleItem[N]; readonly Prop[] props = new Prop[N];
            readonly Transform[] marks = new Transform[N], slots = new Transform[6], cells = new Transform[6], lit = new Transform[6];
            Transform lookout;

            // host
            int[] first = new int[0], second = new int[0];
            readonly int[] seat = new int[6];                                     // which block lies in each slot, or -1
            readonly Vector3[] last = new Vector3[N]; readonly double[] still = new double[N], over = new double[N], nextSeat = new double[N];
            bool read; int done, wrong, told; double lastRead, nextLook, full, homeAt;
            readonly System.Random random = new System.Random(Guid.NewGuid().GetHashCode());

            // as heard
            int hDone = -1, hWrong, hFill;

            protected override void Found()
            {
                lookout = T("Bridge Lookout");
                for (int k = 0; k < N; k++)
                {
                    Transform t = T("Snow Block " + (k + 1));
                    items[k] = t != null ? t.GetComponent<PuzzleItem>() : null; props[k] = null; marks[k] = T("Bridge Mark " + k);
                }
                for (int s = 0; s < 6; s++) { slots[s] = T("Bridge Slot " + s); cells[s] = T("Bridge Cell " + s); lit[s] = T("Bridge Filled " + s); }
                hDone = -1; done = 0; read = false;
            }
            int Fill() { int f = 0; for (int s = 0; s < 6; s++) if (seat[s] >= 0) f |= 1 << s; return f; }
            void Tell(bool on) { told = Fill(); Publish("B1|" + (on ? 1 : 0) + "|" + (read ? 1 : 0) + "|" + Join(first) + "|" + Join(second) + "|" + done + "|" + told + "|" + wrong); }

            protected override void Begin()
            {
                done = 0; wrong = 0; read = false; full = homeAt = -1; first = second = new int[0]; lastRead = -99;
                for (int s = 0; s < 6; s++) seat[s] = -1;
                BridgeOrders.Deal(random, 0, ref first, ref second);
                for (int k = 0; k < N; k++) { still[k] = over[k] = -1; nextSeat[k] = 0; if (Lies(k, out Vector3 at) && items[k] != null && (root.TransformPoint(at) - items[k].transform.position).magnitude > 0.3f) Home(k); }
                Tell(true);
                Log("snow bridge: dealt");
            }
            protected override void End()
            {
                read = false; if (!Won) done = 0;      // (a bridge that was crossed stays; a fall from one that goes is 3.6 m, and a walk round)
                for (int s = 0; s < 6; s++) seat[s] = -1;
                first = second = new int[0];
                Tell(false);
            }

            // block k's place in the root's frame, if nobody has it
            bool Lies(int k, out Vector3 at)
            {
                at = Vector3.zero;
                if (items[k] == null) return false;
                if (props[k] == null) props[k] = DiscGolf.PropOf(items[k]);
                if (props[k] == null || items[k].IsHeld) return false;
                at = root.InverseTransformPoint(props[k].transform.position);
                return true;
            }
            void Lay(int k, Vector3 world)
            {
                items[k].SendTo(world);
                try { props[k].transform.rotation = root.rotation; if (props[k].rb != null) props[k].rb.rotation = root.rotation; } catch (Exception) { }
                still[k] = over[k] = -1;
            }
            void Home(int k) { if (items[k] != null && props[k] != null) Lay(k, items[k].transform.position + Vector3.up * 0.03f); }

            int Standing(Func<Vector3, bool> where)
            {
                int n = 0; IReadOnlyList<PuzzlePlayer> all = PuzzleSDK.players;
                for (int i = 0; all != null && i < all.Count; i++) if (all[i] != null && all[i].isOnline && where(all[i].position)) n++;
                return n;
            }
            bool InLookout(Vector3 p) { if (lookout == null) return false; Vector3 q = lookout.InverseTransformPoint(p); return Math.Abs(q.x) < 0.5f && Math.Abs(q.y) < 0.5f && Math.Abs(q.z) < 0.5f; }
            bool OnPier(Vector3 p) { Vector3 q = root.InverseTransformPoint(p); return q.y > Up - 0.4f && q.y < Up + 4f && Math.Abs(q.x) < 4.2f && Math.Abs(q.z) < PierHalf + 0.1f; }
            bool OnFarBank(Vector3 p) { Vector3 q = root.InverseTransformPoint(p); return q.y > Up - 0.4f && q.y < Up + 3f && Math.Abs(q.x) < 5.1f && q.z > Lip + 0.2f && q.z < 13.1f; }

            public override void Asked(string[] f, double now) { }
            protected override void Host(double now)
            {
                if (TestBlock >= 0) { int k = TestBlock / 10, s = TestBlock % 10; TestBlock = -1; if (k < N && Lies(k, out _)) { if (s < 6) Lay(k, slots[s].position + Vector3.up * 0.05f); else Home(k); } }
                if (now < nextLook) return;
                nextLook = now + 0.1;

                bool someone = TestRead || Standing(InLookout) > 0;
                if (someone) { lastRead = now; if (!read) { read = true; Tell(true); } }
                else if (read && now - lastRead > BridgeGrace)
                {
                    read = false;
                    BridgeOrders.Deal(random, done, ref first, ref second);
                    Tell(true);
                    Log("snow bridge: the lookout left empty, a new order");
                }

                // the blocks: one that has come to rest in a free slot is set square in its middle
                for (int s = 0; s < 6; s++) seat[s] = -1;
                bool pier = done == 0 && Standing(OnPier) > 0;
                for (int k = 0; k < N; k++)
                {
                    if (!Lies(k, out Vector3 at)) { still[k] = over[k] = -1; continue; }
                    if ((at - last[k]).sqrMagnitude > 0.0004f) still[k] = -1;
                    last[k] = at;
                    if (still[k] < 0) still[k] = now;
                    if (now - still[k] < 0.35) continue;
                    int slot = -1;
                    for (int s = 0; s < 6 && slot < 0; s++)
                    {
                        if (slots[s] == null || seat[s] >= 0) continue;
                        Vector3 q = at - slots[s].localPosition;
                        if (Math.Abs(q.x) < Slot / 2f && Math.Abs(q.z) < 0.56f && q.y > -0.3f && q.y < 0.3f) slot = s;
                    }
                    if (slot >= 0)
                    {
                        seat[slot] = k; over[k] = -1;
                        Vector3 q = at - slots[slot].localPosition;
                        if ((q.x * q.x + q.z * q.z > 0.0016f || Vector3.Dot(props[k].transform.up, root.up) < 0.995f) && now > nextSeat[k]) { nextSeat[k] = now + 1.5; Lay(k, slots[slot].position + Vector3.up * 0.02f); }
                        continue;
                    }
                    // a near block thrown on to the pier while nobody can have carried it there, or can fetch it
                    if (done == 0 && k < BridgeOrders.Near && !pier && OnPier(root.TransformPoint(at))) { if (over[k] < 0) over[k] = now; else if (now - over[k] > 4) Home(k); }
                    else over[k] = -1;
                }

                if (homeAt > 0)
                {
                    if (now > homeAt) { homeAt = -1; full = -1; for (int s = done * 3; s < done * 3 + 3 && s < 6; s++) if (seat[s] >= 0) { Home(seat[s]); seat[s] = -1; } }
                }
                else if (done < 2)
                {
                    int a = done * 3; int[] order = done == 0 ? first : second;
                    if (seat[a] < 0 || seat[a + 1] < 0 || seat[a + 2] < 0 || !read) full = -1;
                    else if (full < 0) full = now;
                    else if (now - full > 0.8)
                    {
                        full = -1;
                        if (seat[a] == order[0] && seat[a + 1] == order[1] && seat[a + 2] == order[2]) { done++; Log("snow bridge: span " + done + " up"); }
                        else { wrong++; homeAt = now + 1.6; Log("snow bridge: wrong blocks (" + seat[a] + "," + seat[a + 1] + "," + seat[a + 2] + " for " + Join(order) + ")"); }
                        Tell(true);
                    }
                }
                else if (!Won && Standing(OnFarBank) > 0) Win();
                if (Fill() != told) Tell(true);
            }

            protected override void Heard(string[] f)
            {
                bool on = false, shown = false; int[] a = new int[0], b = new int[0]; int up = 0, fill = 0, bad = 0;
                if (f.Length == 8 && f[0] == "B1")
                {
                    on = f[1] == "1"; shown = on && f[2] == "1"; a = Ints(f[3]).ToArray(); b = Ints(f[4]).ToArray();
                    up = int.Parse(f[5]); fill = int.Parse(f[6]); bad = int.Parse(f[7]);
                }
                for (int k = 0; k < N; k++)
                {
                    int cell = Array.IndexOf(a, k); if (cell < 0) { cell = Array.IndexOf(b, k); if (cell >= 0) cell += 3; }
                    bool here = shown && cell >= 0 && cell < 6 && cells[cell] != null;
                    if (here && marks[k] != null) marks[k].localPosition = cells[cell].localPosition;
                    Show(marks[k], here);
                }
                Show(T("First Span"), up >= 1); Show(T("Second Span"), up >= 2);
                for (int c = 0; c < 2; c++) { Show(T("Cradle Glow " + c), up > c); Show(T("Bridge Plan Span " + c), up > c); }
                for (int s = 0; s < 6; s++) Show(lit[s], (fill >> s & 1) != 0);
                if (hDone >= 0)
                {
                    if (up > hDone && T("Cradle Glow " + (up - 1)) != null) Sound("Chime", T("Cradle Glow " + (up - 1)).position, 1f);
                    int more = fill & ~hFill;
                    for (int s = 0; s < 6; s++) if ((more >> s & 1) != 0 && slots[s] != null) Sound("Knock", slots[s].position, 0.5f, 0.8f + 0.05f * (s % 3));
                    if (bad > hWrong && up < 2 && slots[up * 3 + 1] != null) Sound("Wrong", slots[up * 3 + 1].position, 0.9f);
                }
                hDone = up; hWrong = bad; hFill = fill;
                Say = (on ? "running" : "still") + ", " + (shown ? "read" : "not read") + ", first " + Join(a) + ", second " + Join(b) + ", spans " + up + ", filled " + fill + ", wrong " + bad;
            }
            protected override void Draw(double now, Vector3 eye, bool near) { }
        }
    }
}
