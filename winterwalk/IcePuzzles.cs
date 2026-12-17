// Winter Walk: the ice island's three puzzles (2026-12-16; the packs BlackIce, FrozenFreight, SnowballDrop; the rules in IceRules.cs).
//
// Only the host decides. It publishes one line a puzzle through the pack's IceControl script (a SyncedString, read here by reflection), and every PC
// draws the puzzle from that line and the network clock: late joiners hear the latest. What a player does (a push, a lever, a ball let go) is judged on
// their own PC by where they look and stand, and asked of the host, which checks it against its own state. Each puzzle is a part of its own
// (IcePuzzles.BlackIce.cs, .Freight.cs, .Drop.cs); this file is the link, the presses, the players and the sounds.
// Tests (live): State, Last; the parts' own Test switches.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;

namespace WinterWalk
{
    public partial class IcePuzzles : MonoBehaviour
    {
        public IcePuzzles(IntPtr ptr) : base(ptr) { }

        public static string State => (black != null ? "black ice: " + black.Say : "") + " | " + (freight != null ? "freight: " + freight.Say : "") + " | " + (drop != null ? "drop: " + drop.Say : "") + " | " + (rex != null ? "the T-rex: " + rex.Say : "") + " | " + BridgeState;
        public static string BridgeState => bridge != null ? "bridge: " + bridge.Say : "bridge: not here";
        public static string Last = "";
        static void Log(string s) { Last = s; Diag.Event("ice island: " + s); }

        internal abstract class Part
        {
            public readonly string kind;
            protected Part(string kind) { this.kind = kind; }
            protected Transform root;
            IntPtr seen; string text;
            protected bool running, was;
            public string Say = "not here";
            protected virtual bool Always => false;             // (a part with nothing to start: the host thinks all the time)
            protected readonly Dictionary<string, Transform> named = new Dictionary<string, Transform>(StringComparer.Ordinal);
            protected Transform T(string n) => named.TryGetValue(n, out Transform t) && t != null ? t : null;
            protected Transform store;

            protected abstract void Found();                     // its pieces are here (again)
            protected abstract void Begin();                     // host: started, stopped, and while it runs
            protected abstract void End();
            protected abstract void Host(double now);
            public abstract void Asked(string[] f, double now);  // host: a player's PC asks for something
            protected abstract void Heard(string[] f);           // every PC: the host's word has changed
            protected abstract void Draw(double now, Vector3 eye, bool near);

            protected void Publish(string s) => Lnk.publish.Invoke(null, new object[] { kind, s });
            protected void Ask(string s) => Lnk.ask.Invoke(null, new object[] { kind, s });
            protected void Win() { Lnk.win.Invoke(null, new object[] { kind }); Log(kind + ": won"); }
            public bool Won => (bool)Lnk.won.Invoke(null, new object[] { kind });

            public void Step(double now, Vector3 eye)
            {
                Transform r = Lnk.root.Invoke(null, new object[] { kind }) as Transform;
                if (r == null) { Say = "not here"; root = null; seen = IntPtr.Zero; return; }
                if (root == null || r.Pointer != seen)
                {
                    root = r; seen = r.Pointer; text = null; was = false; named.Clear();
                    for (int i = 0, n = r.childCount; i < n; i++) { Transform t = r.GetChild(i); named[t.name] = t; }
                    store = T("Ice Sounds");
                    Found();
                }
                running = Always || (bool)Lnk.running.Invoke(null, new object[] { kind });
                if (IsHost)
                {
                    if (running && !was) { was = true; Begin(); }
                    else if (!running && was) { was = false; End(); }
                    if (running) Host(now);
                }
                string s = Lnk.state.Invoke(null, new object[] { kind }) as string ?? "";
                if (s != text)
                {
                    text = s;
                    try { Heard(s.Split('|')); } catch (Exception e) { WalkRuntime.Warn("ice island: the host's word (" + kind + ")", e); }
                }
                float dx = eye.x - r.position.x, dz = eye.z - r.position.z;
                Draw(now, eye, dx * dx + dz * dz < 160f * 160f && Math.Abs(eye.y - r.position.y) < 160f);
            }

            protected AudioSource Sound(string name, Vector3 where, float level, float pitch = 1f, bool keep = false)
            {
                try
                {
                    Transform proto = store != null ? store.Find("Ice Sound " + name) : null;
                    if (proto == null || level <= 0.002f) return null;
                    AudioSource s0 = proto.GetComponent<AudioSource>();
                    float gain = s0 != null ? Mathf.Clamp01(s0.volume) : 1f;      // (the SDK keeps the game's sliders in it)
                    GameObject copy = UnityEngine.Object.Instantiate((UnityEngine.Object)proto.gameObject).Cast<GameObject>();
                    copy.name = "Ice Voice " + name; copy.SetActive(true); copy.transform.position = where;
                    AudioSource a = copy.GetComponent<AudioSource>();
                    a.playOnAwake = false; a.loop = keep; a.pitch = pitch; a.volume = Mathf.Clamp01(level * gain * Level); a.Play();
                    if (!keep) UnityEngine.Object.Destroy(copy, (a.clip != null ? a.clip.length : 2f) / Mathf.Max(0.3f, pitch) + 0.3f);
                    return a;
                }
                catch (Exception) { return null; }
            }

            // a player's eye on a box (an empty whose scale is the box), within reach
            protected static bool Looks(Transform box, float reach)
            {
                Camera cam = Camera.main;
                if (cam == null || box == null) return false;
                Vector3 o = box.InverseTransformPoint(cam.transform.position), d = box.InverseTransformVector(cam.transform.forward);
                float t0 = 0f, t1 = reach;
                return Slab(o.x, d.x, ref t0, ref t1) && Slab(o.y, d.y, ref t0, ref t1) && Slab(o.z, d.z, ref t0, ref t1) && t1 > t0;
            }
            static bool Slab(float o, float d, ref float t0, ref float t1)
            {
                if (Math.Abs(d) < 1e-6f) return Math.Abs(o) <= 0.5f;
                float a = (-0.5f - o) / d, b = (0.5f - o) / d;
                if (a > b) { float c = a; a = b; b = c; }
                t0 = Math.Max(t0, a); t1 = Math.Min(t1, b);
                return t1 >= t0;
            }
            protected static void Show(Transform t, bool on) { if (t != null && t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }
            protected static int Online()
            {
                int n = 0; IReadOnlyList<BigPuzzleSDK.PuzzlePlayer> all = BigPuzzleSDK.PuzzleSDK.players;
                for (int i = 0; all != null && i < all.Count; i++) if (all[i] != null && all[i].isOnline) n++;
                return n;
            }
        }

        public static float Level = 0.5f;      // (all its sounds)
        static BlackIceGame black; static FreightGame freight; static DropGame drop; static RexGame rex; static BridgeGame bridge;      // (the last is Snow Bridge, down on the Winter Isle)
        internal static bool Linked => Lnk.ask != null;
        internal static bool IsHost { get { try { return Mirror.NetworkServer.active; } catch (Exception) { return false; } } }
        internal static string F(double v, string f = "0.###") => v.ToString(f, CultureInfo.InvariantCulture);
        internal static double D(string s) => double.Parse(s, CultureInfo.InvariantCulture);
        static string Join(IEnumerable<int> l) => string.Join(",", l);
        static List<int> Ints(string s) { var l = new List<int>(); foreach (string x in s.Split(',')) if (int.TryParse(x, out int v)) l.Add(v); return l; }

        // the press of use, as the game's input has it this frame (each PC its own player's)
        static int useAction = -1; static float nextAction; static bool pressed;
        static bool Pressed()
        {
            try
            {
                if (useAction < 0)
                {
                    if (Time.unscaledTime < nextAction) return false;
                    nextAction = Time.unscaledTime + 2f;
                    for (int id = 0; id < 256; id++) { Rewired.InputAction a = Rewired.ReInput.mapping.GetAction(id); if (a != null && a.name == "use") { useAction = a.id; break; } }
                    if (useAction < 0) return false;
                }
                Rewired.Player p = Rewired.ReInput.players.GetPlayer(0);
                return p != null && p.GetButtonDown(useAction);
            }
            catch (Exception) { return false; }
        }

        // ---- the link, by reflection (IceControl is in another assembly) ----
        static class Lnk
        {
            public static MethodInfo state, running, won, root, next, publish, win, ask;
            public static bool Bind()
            {
                if (ask != null) return true;
                foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type t;
                    try { t = asm.GetType("IceControl"); } catch (Exception) { continue; }
                    if (t == null) continue;
                    state = t.GetMethod("State"); running = t.GetMethod("Running"); won = t.GetMethod("Won"); root = t.GetMethod("Root");
                    next = t.GetMethod("NextAsk"); publish = t.GetMethod("Publish"); win = t.GetMethod("Win"); ask = t.GetMethod("Ask");
                    return ask != null;
                }
                return false;
            }
        }

        // The symbols are the base game's own peg pictures: its sheet goes to our shaders while the game runs (BWM/Symbol, BWM/SymbolBall), so no pack of
        // ours holds it
        static Texture sheetGiven; static float nextSheet;      // (the game's world owns it: gone with a walk, it is given anew in the next)
        static void GiveSheet()
        {
            if (sheetGiven != null || Time.unscaledTime < nextSheet) return;
            nextSheet = Time.unscaledTime + 5f; Shader.SetGlobalFloat("_BwmPegAtlasOn", 0f);
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<PegTileDataSet>()))
            {
                PegTileDataSet set = o != null ? o.TryCast<PegTileDataSet>() : null;
                if (set == null || set.materialPerTextureIndex == null || set.materialPerTextureIndex.Length == 0 || set.materialPerTextureIndex[0] == null) continue;
                Texture sheet = set.materialPerTextureIndex[0].GetTexture("_MainTex");
                if (sheet == null) continue;
                Shader.SetGlobalTexture("_BwmPegAtlas", sheet); Shader.SetGlobalFloat("_BwmPegAtlasOn", 1f); sheetGiven = sheet;
                return;
            }
            WalkRuntime.Warn("ice island: the game's sheet of peg pictures", new Exception("not found yet"));
        }

        float nextBind;
        void Update()
        {
            using var diag = Diag.Time("ice island");
            if (!WalkRuntime.CanDiscover) return;
            if (Lnk.ask == null)
            {
                if (Time.unscaledTime < nextBind) return;
                nextBind = Time.unscaledTime + 2f;
                if (!Lnk.Bind()) return;
            }
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 eye = cam.transform.position;
            if (black == null) { black = new BlackIceGame(); freight = new FreightGame(); drop = new DropGame(); rex = new RexGame(); bridge = new BridgeGame(); men = new SnowmenGame(); range = new RangeGame(); maze = new MazeGame(); sleighRun = new RunGame(); }
            GiveSheet();
            double now = Mirror.NetworkTime.time;
            pressed = eye.y > 450f && Pressed();
            One(black, now, eye); One(freight, now, eye); One(drop, now, eye); One(rex, now, eye); One(bridge, now, eye); One(men, now, eye); One(range, now, eye); One(maze, now, eye); One(sleighRun, now, eye);
            if (!IsHost) return;
            for (int i = 0; i < 16; i++)
            {
                string s = Lnk.next.Invoke(null, null) as string;
                if (s == null) break;
                string[] f = s.Split('|');
                Part p = f[0] == "black" ? black : f[0] == "freight" ? freight : f[0] == "rex" ? rex : f[0] == "bridge" ? bridge : f[0] == "run" ? sleighRun : f[0] == "drop" ? drop : null;
                if (p == null) continue;
                try { p.Asked(f[1].Split(' '), now); } catch (Exception e) { WalkRuntime.Warn("ice island: an ask", e); }
            }
        }
        internal static void One(Part p, double now, Vector3 eye)
        {
            try { p.Step(now, eye); }
            catch (Exception e) { WalkRuntime.Warn("ice island: " + p.kind, e is TargetInvocationException && e.InnerException != null ? e.InnerException : e); }
        }
    }
}
