// Winter Walk: Snowball Drop (see SnowballDropPuzzle.cs). The host's word:
// "D1|running|each slot's symbol|slots filled, in order|symbols to come|bars|the ball: symbol:u:angle:when, or -|how the last one ended: 0, 1 right, 2 wrong:when:slot:symbol"
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WinterWalk
{
    public partial class IcePuzzles
    {
        // (host, for tests: let one go from TestU at TestAngle degrees; or find a good line for each ball and let it go)
        public static bool TestGo, TestAuto;
        public static float TestU, TestAngle;

        sealed class DropGame : Part
        {
            public DropGame() : base("drop") { }
            const double After = 0.7;
            Transform ramp, aim, slider;
            readonly DropRun run = new DropRun(), probe = new DropRun();      // what is seen; what the host works out ahead
            readonly Transform[] balls = new Transform[6], symbols = new Transform[6], slots = new Transform[6], catches = new Transform[6], lits = new Transform[6], bars = new Transform[3], arms = new Transform[3];

            // host
            List<int> slot = new List<int>(), filled = new List<int>(), order = new List<int>();
            int tips, settleSlot; string ball = "-", end = "0:0:0:0"; double settle = -1, nextAuto;
            readonly System.Random random = new System.Random(Guid.NewGuid().GetHashCode());

            // as heard
            List<int> hSlot = new List<int>(), hFilled = new List<int>(), hOrder = new List<int>();
            int hTips, bSym = -1, eHow, eSlot, eSym, knocks; bool hOn, aiming; double bWhen, eWhen = -99; string hBall = "";
            AudioSource rolling; Vector3 lastAt; float myU;

            protected override void Found()
            {
                ramp = T("Drop Ramp"); aim = T("Drop Aim"); slider = T("Drop Slider");
                var pegs = new List<(int n, DropRun.Peg p)>();
                foreach (var t in named)
                {
                    if (!t.Key.StartsWith("Drop Peg ", StringComparison.Ordinal)) continue;
                    string[] f = t.Key.Split(' ');
                    Vector3 p = ramp.InverseTransformPoint(t.Value.position);
                    pegs.Add((int.Parse(f[3]), new DropRun.Peg { u = Math.Round(p.x, 2), v = Math.Round(p.z, 2), r = int.Parse(f[2]) / 1000.0 }));
                }
                pegs.Sort((a, b) => a.n.CompareTo(b.n));      // (the same order on every PC)
                foreach (DropRun r in new[] { run, probe })
                {
                    r.pegs.Clear(); r.bars.Clear(); r.sliders.Clear();
                    foreach (var p in pegs) r.pegs.Add(p.p);
                    r.sliders.Add(new DropRun.Slider { u = 0, v = 18.8, half = 1.1, r = 0.16, swing = 3.6, period = 7, phase = 0 });
                }
                for (int i = 0; i < 6; i++) { balls[i] = T("Drop Ball " + i); symbols[i] = T("Drop Symbol " + i); slots[i] = T("Drop Slot " + i); catches[i] = T("Drop Catch " + i); lits[i] = T("Drop Lit " + i); }
                for (int i = 0; i < 3; i++) { bars[i] = T("Drop Bar " + i); arms[i] = T("Drop Arm " + i); }
                hBall = ""; bSym = -1;
            }
            static void Tip(DropRun r, int tips)
            {
                r.bars.Clear();
                for (int i = 0; i < 3; i++) r.bars.Add(new DropRun.Bar { u = -3.6 + 3.6 * i, v = 10.2, half = 0.95, slope = (tips >> i & 1) == 0 ? 0.7 : -0.7, r = 0.14 });
            }
            void Tell(bool on) => Publish("D1|" + (on ? 1 : 0) + "|" + Join(slot) + "|" + Join(filled) + "|" + Join(order) + "|" + tips + "|" + ball + "|" + end);
            void Mix(List<int> l) { for (int i = l.Count - 1; i > 0; i--) { int j = random.Next(i + 1); int t = l[i]; l[i] = l[j]; l[j] = t; } }

            protected override void Begin()
            {
                slot = Enumerable.Range(0, 6).ToList(); Mix(slot);
                order = Enumerable.Range(0, 6).ToList(); Mix(order);
                filled = new List<int>(); tips = random.Next(8); ball = "-"; end = "0:0:0:0"; settle = -1;
                Tell(true);
                Log("snowball drop: dealt, the slots " + Join(slot));
            }
            protected override void End()
            {
                ball = "-"; settle = -1;
                if (!Won) { slot.Clear(); filled.Clear(); order.Clear(); end = "0:0:0:0"; }
                Tell(false);
            }
            void Go(double u, double angle, double now)
            {
                if (settle >= 0 || order.Count == 0) return;
                u = Math.Round(Math.Max(-5.5, Math.Min(5.5, u)), 3); angle = Math.Round(Math.Max(-1.13, Math.Min(1.13, angle)), 4);
                double when = Math.Round(now + 0.12, 2);
                Tip(probe, tips); probe.Start(u, angle, when); probe.Run(60);
                settleSlot = probe.Slot(6); settle = when + probe.Time + After;
                ball = order[0] + ":" + F(u) + ":" + F(angle, "0.####") + ":" + F(when, "0.00");
                Tell(true);
            }
            public override void Asked(string[] f, double now)
            {
                if (!running) return;
                if (f[0] == "go") Go(D(f[1]), D(f[2]), now);
                else if (f[0] == "bar" && settle < 0) { tips ^= 1 << (int.Parse(f[1]) % 3); Tell(true); }      // (not while a ball runs)
            }
            protected override void Host(double now)
            {
                if (TestGo) { TestGo = false; Go(TestU, TestAngle * Math.PI / 180, now); }
                if (TestAuto && settle < 0 && order.Count > 0 && now > nextAuto) Auto(now);
                if (settle < 0 || now < settle) return;
                settle = -1; ball = "-";
                int s = settleSlot, sym = order[0];
                bool right = !filled.Contains(s) && slot[s] == sym;
                order.RemoveAt(0);
                if (right)
                {
                    filled.Add(s);      // and the open slots' symbols change places
                    var open = Enumerable.Range(0, 6).Where(i => !filled.Contains(i)).ToList();
                    var left = open.Select(i => slot[i]).ToList();
                    Mix(left);
                    for (int i = 0; i < open.Count; i++) slot[open[i]] = left[i];
                }
                else
                {
                    order.Add(sym);
                    if (filled.Remove(s)) order.Add(slot[s]);      // (it knocked out the one that lay there)
                }
                end = (right ? 1 : 2) + ":" + F(now, "0.00") + ":" + s + ":" + sym;
                nextAuto = now + 1.5;
                Tell(true);
                Log("snowball drop: symbol " + sym + " into slot " + s + (right ? ", right: " : ", wrong: ") + filled.Count + " of 6");
                if (filled.Count >= 6) Win();
            }
            // (a test: the line that lands in the right slot most surely)
            void Auto(double now)
            {
                int want = slot.IndexOf(order[0]), bt = 0; double best = -1, bu = 0, ba = 0;
                nextAuto = now + 2;
                for (int tries = 0; tries < 220; tries++)
                {
                    int t = random.Next(8), hit = 0; double u = -5 + 10 * random.NextDouble(), a = (-55 + 110 * random.NextDouble()) * Math.PI / 180;
                    Tip(probe, t);
                    foreach (int i in new[] { 2, 0, 1, 3, 4 })      // (the line itself first)
                    {
                        probe.Start(Math.Round(u + 0.05 * (i - 2), 3), Math.Round(a + 0.006 * (i - 2), 4), Math.Round(now + 0.12, 2) + 0.05 * (i - 2)); probe.Run(60);
                        if (probe.Slot(6) == want) hit++; else if (i == 2) break;
                    }
                    if (hit > best) { best = hit; bu = u; ba = a; bt = t; }
                }
                tips = bt; Go(bu, ba, now);
            }

            protected override void Heard(string[] f)
            {
                hOn = false; hSlot = new List<int>(); hFilled = new List<int>(); hOrder = new List<int>(); string word = "-";
                if (f.Length == 8 && f[0] == "D1")
                {
                    hOn = f[1] == "1"; hSlot = Ints(f[2]); hFilled = Ints(f[3]); hOrder = Ints(f[4]); hTips = int.Parse(f[5]); word = f[6];
                    string[] e = f[7].Split(':'); double w = D(e[1]);
                    if (Math.Abs(w - eWhen) > 0.01)
                    {
                        eWhen = w; eHow = int.Parse(e[0]); eSlot = int.Parse(e[2]); eSym = int.Parse(e[3]);
                        if (eHow > 0 && Mirror.NetworkTime.time - w < 2 && slots[eSlot] != null) Sound(eHow == 1 ? "Chime" : "Wrong", slots[eSlot].position, 1f);
                    }
                }
                if (word != hBall)
                {
                    hBall = word; bSym = -1;
                    if (word != "-") { string[] p = word.Split(':'); bSym = int.Parse(p[0]); bWhen = D(p[3]); Tip(run, hTips); run.Start(D(p[1]), D(p[2]), bWhen); knocks = 0; }
                }
                for (int i = 0; i < 6; i++)
                {
                    int s = hSlot.IndexOf(i); Transform where = slots[s >= 0 ? s : i];
                    if (symbols[i] != null && where != null) symbols[i].localPosition = where.localPosition;
                    Show(lits[i], hFilled.Contains(i));
                }
                for (int i = 0; i < 3; i++)
                {
                    bool left = (hTips >> i & 1) == 0; float deg = Mathf.Atan(left ? 0.7f : -0.7f) * Mathf.Rad2Deg;
                    if (bars[i] != null && ramp != null) bars[i].localRotation = ramp.localRotation * Quaternion.Euler(0f, -deg, 0f);
                    if (arms[i] != null) arms[i].localRotation = Quaternion.Euler(0f, 0f, left ? -26f : 26f);
                }
                Say = (hOn ? "running" : "still") + ", slots " + Join(hSlot) + ", filled " + Join(hFilled) + ", to come " + Join(hOrder) + ", bars " + hTips + ", ball " + hBall;
            }

            Vector3 On(double u, double v, float h = 0.5f) => ramp.localPosition + ramp.localRotation * new Vector3((float)u, h, (float)v);
            void Place(int i, Vector3 p, float size = 1f)
            {
                Transform b = balls[i];
                if (b == null) return;
                Show(b, true); b.localPosition = p; b.localScale = new Vector3(size, size, size);
            }
            void Quiet() { if (rolling != null) UnityEngine.Object.Destroy(rolling.gameObject); rolling = null; }

            protected override void Draw(double now, Vector3 eye, bool near)
            {
                if (ramp == null) return;
                if (!near) { Quiet(); if (bSym >= 0) run.Run(now - bWhen); return; }
                if (slider != null) slider.localPosition = On(DropRun.SliderAt(run.sliders[0], now, out _), 18.8, 0f);

                // whoever stands on the deck aims, on their own PC
                Transform deck = T("Drop Deck"); Camera cam = Camera.main; float angle = 0f;
                Vector3 d = deck != null ? deck.InverseTransformPoint(eye) : new Vector3(9f, 9f, 9f);
                aiming = hOn && bSym < 0 && hOrder.Count > 0 && Math.Abs(d.x) < 0.5f && Math.Abs(d.y) < 0.5f && Math.Abs(d.z) < 0.5f;
                if (aiming)
                {
                    myU = Mathf.Clamp(ramp.InverseTransformPoint(eye).x, -5.4f, 5.4f);
                    Vector3 l = ramp.InverseTransformDirection(cam.transform.forward); angle = Mathf.Atan2(l.x, l.z);
                    if (Math.Abs(angle) > 1.4f) aiming = false; else angle = Mathf.Clamp(angle, -1.12f, 1.12f);
                }
                Show(aim, aiming);
                if (aiming && aim != null) { aim.localPosition = On(myU, 0.6, 0f); aim.localRotation = ramp.localRotation * Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f); }
                if (pressed && hOn)
                {
                    bool lever = false;
                    for (int i = 0; i < 3 && bSym < 0; i++) if (Looks(T("Drop Lever " + i), 3f)) { Ask("bar " + i); lever = true; break; }
                    if (!lever && aiming) Ask("go " + F(myU) + " " + F(angle, "0.####"));
                }

                // the balls: caught ones in their pens, the one to come at the top, one that went wrong melting away; the rest out of sight
                for (int i = 0; i < 6; i++)
                {
                    if (hSlot.Count == 0) { Show(balls[i], true); continue; }
                    if (i == bSym) continue;
                    int s = -1;
                    foreach (int x in hFilled) if (hSlot[x] == i) s = x;
                    if (eHow == 2 && i == eSym && now - eWhen < 1.3)
                    {
                        float t = Mathf.Clamp01((float)(now - eWhen) / 1.3f);
                        Place(i, catches[eSlot].localPosition + new Vector3(0f, -0.35f * t, -1.2f * t), Math.Max(0.02f, 1f - t));
                    }
                    else if (s >= 0) Place(i, catches[s].localPosition);
                    else if (hOrder.Count > 0 && hOrder[0] == i && bSym < 0)
                    {
                        Place(i, On(aiming ? myU : 0f, 0.6));
                        if (balls[i] != null) balls[i].localRotation = Quaternion.Slerp(balls[i].localRotation, ramp.localRotation * Quaternion.Euler(0f, 180f, 0f), Time.deltaTime * 8f);
                    }
                    else Show(balls[i], false);
                }
                if (bSym < 0) { Quiet(); return; }

                // the one that runs
                double age = now - bWhen; run.Run(age);
                Transform b = balls[bSym];
                if (b == null) return;
                Vector3 p = On(run.U, run.V);
                if (run.Done) p = Vector3.Lerp(p, catches[run.Slot(6)].localPosition, Mathf.Clamp01((float)(age - run.Time) / 0.45f));
                Vector3 go = p - lastAt; lastAt = p; float far = go.magnitude;
                Place(bSym, p);
                if (far > 1e-4f && far < 1.5f) b.localRotation = Quaternion.AngleAxis(far / 0.5f * Mathf.Rad2Deg, Vector3.Cross(ramp.localRotation * Vector3.up, go / far)) * b.localRotation;
                if (run.Hits > knocks) { knocks = run.Hits; Sound("Knock", b.position, 0.9f, 0.9f + 0.05f * (knocks % 5)); }
                if (rolling == null && !run.Done && age > 0) rolling = Sound("Roll", b.position, 0.6f, 1f, true);
                if (rolling == null) return;
                rolling.transform.position = b.position;
                rolling.pitch = 0.7f + 0.06f * Math.Min(9f, (float)Math.Sqrt(run.SpeedU * run.SpeedU + run.SpeedV * run.SpeedV));
                if (run.Done) Quiet();
            }
        }
    }
}
