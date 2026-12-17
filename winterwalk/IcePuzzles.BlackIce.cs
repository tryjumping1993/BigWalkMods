// Winter Walk: Black Ice (see BlackIcePuzzle.cs). The host's word: "B1|running|crossings|falls|both maps whole|the way|cell:when it broke,..."
using System;
using System.Collections.Generic;
using System.Linq;
using BigPuzzleSDK;
using UnityEngine;

namespace WinterWalk
{
    public partial class IcePuzzles
    {
        public static int PathLeast = 26;
        public static string Way = "";      // (the way, as dealt: for tests)

        sealed class BlackIceGame : Part
        {
            public BlackIceGame() : base("black") { }
            const int Cols = 9, Rows = 11, Cells = Cols * Rows;
            const float C = 1.9f, Gone = 6f;
            readonly Transform[] plates = new Transform[Cells], west = new Transform[Cells], east = new Transform[Cells];
            readonly Collider[] solid = new Collider[Cells];
            readonly Vector3[] home = new Vector3[Cells];
            readonly Quaternion[] turn = new Quaternion[Cells];
            Transform field;

            // host
            List<int> way = new List<int>();
            readonly Dictionary<int, double> broke = new Dictionary<int, double>();
            int crossings, falls; bool whole;
            readonly Dictionary<string, int> step = new Dictionary<string, int>();      // how far along the way each walker has come
            readonly Dictionary<string, double> put = new Dictionary<string, double>();
            double nextLook;
            readonly System.Random random = new System.Random(Guid.NewGuid().GetHashCode());

            // as heard
            List<int> hWay = new List<int>();
            readonly Dictionary<int, double> hBroke = new Dictionary<int, double>();
            int hCross = -1; bool hWhole;
            readonly HashSet<int> moved = new HashSet<int>();

            protected override void Found()
            {
                field = T("Black Field");
                for (int i = 0; i < Cells; i++)
                {
                    plates[i] = T("Plate " + i); west[i] = T("Map W " + i); east[i] = T("Map E " + i);
                    if (plates[i] == null) continue;
                    solid[i] = plates[i].GetComponent<Collider>(); home[i] = plates[i].localPosition; turn[i] = plates[i].localRotation;
                }
                moved.Clear(); hCross = -1;
            }

            void Tell(bool on)
            {
                Way = Join(way);
                Publish("B1|" + (on ? 1 : 0) + "|" + crossings + "|" + falls + "|" + (whole ? 1 : 0) + "|" + Join(way) + "|" + string.Join(",", broke.Select(b => b.Key + ":" + F(b.Value, "0.00"))));
            }
            void DealWay()
            {
                way = IcePath.Deal(Cols, Rows, PathLeast, random);
                if (crossings % 2 == 1) way.Reverse();
                broke.Clear(); falls = 0; step.Clear();
            }
            protected override void Begin()
            {
                crossings = 0; whole = Online() <= 2; DealWay(); Tell(true);
                Log("black ice: a way of " + way.Count + " plates" + (whole ? ", both maps whole" : ""));
            }
            protected override void End() { broke.Clear(); way.Clear(); if (!Won) crossings = 0; falls = 0; Tell(false); }
            public override void Asked(string[] f, double now) { }

            protected override void Host(double now)
            {
                if (now < nextLook || field == null || crossings >= 3) return;
                nextLook = now + 0.08;
                bool tell = false;
                foreach (int k in broke.Where(b => now - b.Value > Gone).Select(b => b.Key).ToList()) { broke.Remove(k); tell = true; }
                IReadOnlyList<PuzzlePlayer> all = PuzzleSDK.players;
                for (int i = 0; all != null && i < all.Count; i++)
                {
                    PuzzlePlayer p = all[i];
                    if (p == null || !p.isOnline) continue;
                    Vector3 at = field.InverseTransformPoint(p.position);
                    string id = p.id ?? "";
                    float over = at.y - 0.75f;      // (a player's origin rides 0.75 m over their feet)
                    if (at.x < -C / 2f || at.x > (Cols - 0.5f) * C || at.z < -C / 2f - 3.4f || at.z > (Rows - 0.5f) * C + 3.4f) { step.Remove(id); continue; }
                    bool north = crossings % 2 == 1;      // (on their way back: they set out from the north bank)
                    if (over < -1.5f)      // in the pit: back to the bank they set out from
                    {
                        if (over < -4f || (put.TryGetValue(id, out double last) && now - last < 2.0)) continue;
                        Transform bank = T(north ? "Black North" : "Black South");
                        if (bank == null) continue;
                        put[id] = now; step.Remove(id); p.Teleport(bank.position + Vector3.up * 0.1f, bank.rotation);
                        continue;
                    }
                    if (over < -0.5f || over > 0.35f) continue;      // falling, in a jump, or flying: no plate is under their feet
                    bool arrived = north ? at.z < -C / 2f - 0.15f : at.z > (Rows - 0.5f) * C + 0.15f;
                    if (arrived)
                    {
                        if (!step.TryGetValue(id, out int s) || s < way.Count - 2) continue;      // (not by the way: flown, or thrown)
                        crossings++;
                        Log("black ice: crossing " + crossings + " of 3 by " + p.name);
                        if (crossings >= 3) { broke.Clear(); Tell(true); Win(); return; }
                        DealWay(); tell = true;
                        break;
                    }
                    if (at.z < -C / 2f || at.z > (Rows - 0.5f) * C) { step.Remove(id); continue; }      // on the bank they set out from
                    int c = (int)Math.Round(at.x / C), r = (int)Math.Round(at.z / C), cell = r * Cols + c;
                    if (c < 0 || c >= Cols || r < 0 || r >= Rows || broke.ContainsKey(cell)) continue;
                    int k2 = way.IndexOf(cell);
                    if (k2 >= 0) { int from = step.TryGetValue(id, out int s) ? s : -1; if (k2 > from && k2 <= from + 2) step[id] = k2; continue; }
                    if (Edge(at, c, r)) continue;
                    broke[cell] = now; falls++; tell = true; step.Remove(id);
                    Log("black ice: plate " + cell + " gave way under " + p.name + " (fall " + falls + ")");
                    if (falls >= 3)
                    {
                        var keep = new Dictionary<int, double>(broke);
                        // (not by the plate that has just gone: it would hold after all, and leave the walker in the middle of a way they never set out on)
                        int tries = 0; do DealWay(); while (way.Contains(cell) && ++tries < 60);
                        foreach (var b in keep) if (!way.Contains(b.Key)) broke[b.Key] = b.Value;
                        Log("black ice: the third fall: a new way");
                    }
                }
                if (tell) Tell(true);
            }
            // a foot's breadth over the edge of a plate that holds still stands on it
            bool Edge(Vector3 at, int c, int r)
            {
                const float spare = 0.22f;
                float x = at.x - c * C, z = at.z - r * C, m = C / 2f - spare;
                if (Math.Abs(x) > m) { int c2 = c + Math.Sign(x); if (c2 >= 0 && c2 < Cols && way.Contains(r * Cols + c2)) return true; }
                if (Math.Abs(z) > m) { int r2 = r + Math.Sign(z); if (r2 < 0 || r2 >= Rows || way.Contains(r2 * Cols + c)) return true; }
                return false;
            }

            protected override void Heard(string[] f)
            {
                hWay = new List<int>(); hBroke.Clear();
                bool on = false; int cross = 0, fell = 0;
                if (f.Length == 7 && f[0] == "B1")
                {
                    on = f[1] == "1"; cross = int.Parse(f[2]); fell = int.Parse(f[3]); hWhole = f[4] == "1"; hWay = Ints(f[5]);
                    foreach (string s in f[6].Split(',')) { int c = s.IndexOf(':'); if (c > 0) hBroke[int.Parse(s.Substring(0, c))] = D(s.Substring(c + 1)); }
                }
                // the maps: the way in the odd rows (1, 3, ...) to the west, in the even ones to the east
                var lit = new HashSet<int>(on && cross < 3 ? hWay : new List<int>());
                for (int i = 0; i < Cells; i++)
                {
                    bool odd = i / Cols % 2 == 0;
                    Show(west[i], lit.Contains(i) && (hWhole || odd)); Show(east[i], lit.Contains(i) && (hWhole || !odd));
                }
                for (int i = 0; i < 3; i++) { Show(T("Black Cross " + i), i < cross); Show(T("Black Life " + i), !on || i < 3 - fell); }
                if (hCross >= 0 && cross > hCross && field != null) Sound("Chime", field.position + field.forward * 10f + field.right * 8f, 1f);
                hCross = cross;
                Say = (on ? "running" : "still") + ", " + cross + " crossed, " + fell + " falls, " + hBroke.Count + " plates broken";
            }

            protected override void Draw(double now, Vector3 eye, bool near)
            {
                foreach (var b in hBroke)
                {
                    int i = b.Key; Transform p = plates[i]; float age = (float)(now - b.Value);
                    if (p == null || age > Gone) continue;
                    if (moved.Add(i))
                    {
                        if (solid[i] != null) solid[i].enabled = false;
                        if (age < 1f) Sound("Crack", p.position, 1f, 0.9f + 0.02f * (i * 37 % 10));
                    }
                    if (!near) continue;
                    float t = Math.Max(0f, age), tip = Math.Min(1f, t / 0.8f);
                    p.localPosition = home[i] + new Vector3(0f, -Math.Min(2.75f, 4.6f * t * t), 0f);
                    p.localRotation = turn[i] * Quaternion.Euler(tip * (14f + i * 7 % 13), 0f, tip * (i * 5 % 23 - 11f));
                }
                if (moved.Count == 0) return;
                foreach (int i in moved.ToList())
                {
                    if (hBroke.TryGetValue(i, out double when) && now - when <= Gone) continue;
                    moved.Remove(i);
                    if (plates[i] == null) continue;
                    plates[i].localPosition = home[i]; plates[i].localRotation = turn[i];
                    if (solid[i] != null) solid[i].enabled = true;
                }
            }
        }
    }
}
