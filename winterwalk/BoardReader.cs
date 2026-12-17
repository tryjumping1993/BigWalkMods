// Reading a puzzle's board: its rules, for whoever wants them.
//
// The board over each puzzle's start switch is a name plate (the user, 2026-12-07: no prompts or helper text in the
// world; then: "have the players be able to walk up to the puzzle signs and use the action button to read the
// rules/hints if they desire"). Each pack carries two pictures on it: "How To Board" (the plate) and, switched off,
// "How To Rules" (the same board with what to do, IsleKit.HowTo). A player who looks at the board from within Reach
// and presses use sees the rules instead, on their own PC only; a second press, walking Away from it or ReadSeconds
// turns it back. Nothing is sent: the others still see the plate.
//
// The posts stand only if the host wants them (2026-12-17, the user: "in the settings menu for the host, allow for the toggling of the hint posts for
// the puzzles. They should be off by default"): [Host] HintPosts, which friends hear with the towers' word (Unlocks.Hints). Off, the whole post is
// gone: plate, rules and frame ("How To Frame"), and the start switch's own post has its cap on ("How To Cap").
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace WinterWalk
{
    public class BoardReader : MonoBehaviour
    {
        public BoardReader(IntPtr ptr) : base(ptr) { }

        public static bool Off;
        public static float Reach = 4.5f;           // metres from the eye to the board along the look
        public static float Away = 8f;              // further from the board than this, it turns back
        public static float ReadSeconds = 90f;
        public static string State = "not started", Last = "";
        public static bool TestRead;                // for tests: turn the nearest board, as if it were looked at and used

        sealed class Board
        {
            public GameObject plate, rules, frame, cap; public string puzzle;
            public float cx, cy, cz, ex, ey, ez;    // the plate's box in the world
            public bool open; public float until;
        }
        readonly List<Board> boards = new List<Board>();
        bool posts;
        float nextScan;
        int useAction = -1;
        float nextAction;

        void Scan()
        {
            boards.Clear();
            foreach (BigPuzzleSDK.PuzzleSDK sdk in WalkRuntime.Roots())
            {
                if (sdk == null) continue;
                Transform root = sdk.transform.root;
                // (the boards are the packs' roots' own children: IsleKit.HowTo's MeshPiece. Walking every transform of every
                // pack for them was a 110 ms frame, 47 s into a walk: Codex's start-up trace of 2026-12-12)
                for (int ci = 0; ci < root.childCount; ci++)
                {
                    Transform t = root.GetChild(ci);
                    if (t == null || t.name != "How To Board") continue;
                    Transform parent = t.parent, rules = null, frame = null, cap = null;
                    for (int i = 0; parent != null && i < parent.childCount; i++)
                    {
                        Transform p = parent.GetChild(i); string n = p.name;
                        if (!n.StartsWith("How To ", StringComparison.Ordinal)) continue;
                        if (n == "How To Rules") rules = p; else if (n == "How To Frame") frame = p; else if (n == "How To Cap") cap = p;
                    }
                    Renderer r = t.GetComponent<Renderer>();
                    if (rules == null || r == null) continue;
                    t.gameObject.SetActive(true); rules.gameObject.SetActive(false);      // (its box is that of a thing switched on)
                    Bounds b = r.bounds;
                    Vector3 mid = b.center, half = b.extents;
                    boards.Add(new Board { plate = t.gameObject, rules = rules.gameObject, frame = frame != null ? frame.gameObject : null, cap = cap != null ? cap.gameObject : null, puzzle = root.name, cx = mid.x, cy = mid.y, cz = mid.z, ex = half.x + 0.12f, ey = half.y + 0.12f, ez = half.z + 0.12f });
                }
            }
            posts = Unlocks.Hints; foreach (Board b in boards) Stand(b);
            if (boards.Count > 0) Plugin.L.LogInfo("Winter Walk: board reader: " + boards.Count + " puzzle boards with rules to read");
        }

        // the post stands, or it is gone
        void Stand(Board b)
        {
            if (b.plate == null || b.rules == null) return;
            b.open = false;
            b.plate.SetActive(posts); b.rules.SetActive(false);
            if (b.frame != null) b.frame.SetActive(posts);
            if (b.cap != null) b.cap.SetActive(!posts);
        }

        bool UseDown()
        {
            if (useAction < 0 && Time.unscaledTime >= nextAction)
            {
                nextAction = Time.unscaledTime + 5f;
                try
                {
                    for (int id = 0; id < 256; id++)
                    {
                        Rewired.InputAction a = Rewired.ReInput.mapping.GetAction(id);
                        if (a != null && a.name == "use") { useAction = a.id; break; }
                    }
                }
                catch (Exception) { }
            }
            if (useAction < 0) return false;
            try { Rewired.Player p = Rewired.ReInput.players.GetPlayer(0); return p != null && p.GetButtonDown(useAction); }
            catch (Exception) { return false; }
        }

        // where a ray enters a box, or -1 (plain floats: the slab test)
        static float Enter(Board b, float ox, float oy, float oz, float dx, float dy, float dz)
        {
            float near = 0f, far = float.MaxValue;
            for (int axis = 0; axis < 3; axis++)
            {
                float o = axis == 0 ? ox - b.cx : axis == 1 ? oy - b.cy : oz - b.cz;
                float d = axis == 0 ? dx : axis == 1 ? dy : dz;
                float e = axis == 0 ? b.ex : axis == 1 ? b.ey : b.ez;
                if (Math.Abs(d) < 1e-6f) { if (Math.Abs(o) > e) return -1f; continue; }
                float t1 = (-e - o) / d, t2 = (e - o) / d;
                if (t1 > t2) { float s = t1; t1 = t2; t2 = s; }
                if (t1 > near) near = t1;
                if (t2 < far) far = t2;
                if (near > far) return -1f;
            }
            return near;
        }

        void Turn(Board b, bool open, float now, string why)
        {
            if (b.plate == null || b.rules == null) return;
            b.open = open; b.until = now + ReadSeconds;
            b.plate.SetActive(!open); b.rules.SetActive(open);
            Last = b.puzzle + ": " + (open ? "rules shown" : "name plate again") + " (" + why + ")";
            Diag.Event("board reader: " + Last);
        }

        void Update()
        {
            if (Off) return;
            using var diag = Diag.Time("boards");
            try
            {
                Mirror.NetworkIdentity me = Mirror.NetworkClient.localPlayer;
                if (me == null) { State = "no player"; return; }
                float now = Time.unscaledTime;
                bool stale = false;
                foreach (Board b in boards) if (b.plate == null || b.rules == null) { stale = true; break; }
                if ((stale || (boards.Count == 0 && now >= nextScan)) && Setup.Turn()) { nextScan = now + 5f; Scan(); }
                if (boards.Count == 0) { State = "no boards in the loaded packs"; return; }

                if (posts != Unlocks.Hints)
                {
                    posts = Unlocks.Hints; foreach (Board b in boards) Stand(b);
                    Diag.Event("board reader: the hint posts " + (posts ? "stand" : "are gone"));
                }
                if (!posts) { State = boards.Count + " boards, the host has the hint posts off"; TestRead = false; return; }
                bool use = UseDown(), test = TestRead;
                TestRead = false;
                Vector3 at = me.transform.position;
                float px = at.x, py = at.y, pz = at.z;
                int open = 0;
                Board nearest = null; float nearestD = float.MaxValue;
                foreach (Board b in boards)
                {
                    float dx = px - b.cx, dy = py - b.cy, dz = pz - b.cz, d2 = dx * dx + dy * dy + dz * dz;
                    if (d2 < nearestD) { nearestD = d2; nearest = b; }
                    if (!b.open) continue;
                    if (d2 > Away * Away) Turn(b, false, now, "walked away");
                    else if (now > b.until) Turn(b, false, now, "time");
                    else open++;
                }
                State = boards.Count + " boards, " + open + " showing rules";
                if (test && nearest != null) { Turn(nearest, !nearest.open, now, "test"); return; }
                if (!use || nearest == null || nearestD > (Reach + 3f) * (Reach + 3f)) return;
                Camera cam = Camera.main;
                if (cam == null) return;
                Vector3 eye = cam.transform.position, look = cam.transform.forward;
                float hit = Enter(nearest, eye.x, eye.y, eye.z, look.x, look.y, look.z);
                if (hit >= 0f && hit <= Reach) Turn(nearest, !nearest.open, now, "use");
            }
            catch (Exception e)
            {
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                Plugin.L.LogWarning("Winter Walk: board reader stopped: " + e.GetType().Name + ": " + e.Message);
                Off = true;
            }
        }
    }
}
