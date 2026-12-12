using System;
using System.Globalization;
using BepInEx.Logging;
using UnityEngine;

namespace WinterWalk
{
    // The start of a walk, held dark until it is set up (2026-12-09; the user: about 8 s "before the player can control the
    // character without hitching"). Two seconds after the local player appears the SDK builds every puzzle in one frame
    // (3.4 s on this PC), then each of our drivers looks for its puzzle on a frame of its own (30 to 120 ms each: twenty
    // hitches in two seconds) while the dressing is copied and switched on. The trace in the debug log ("[start]" lines,
    // DiagDriver.StartTrace) showed it frame by frame.
    // Show the current stage until the SDK and dressing are ready and setup work quiets down.
    // Always time out. Slow display cadence alone must not trap a player behind the fade.
    public class StartFade : MonoBehaviour
    {
        public StartFade(IntPtr ptr) : base(ptr) { }

        public static float Longest = 25f, Quiet = 1f, HitchMs = 40f, FadeOut = 0.6f, AfterBuild = 0.5f;
        public static bool Holding;      // the screen is held dark: set up all at once
        public static string State = "not in a walk";
        public static bool TestHold;     // for tests: hold it again now, as at a walk's start

        // The SDK's line once it has built the puzzles (a host's, or a joiner's from the host's list), from BepInEx's log
        static volatile bool built;
        internal static volatile int Builds;      // how many times the SDK has built the puzzles this game start (SharedIds rescans after each)
        sealed class Listener : ILogListener
        {
            public LogLevel LogLevelFilter => LogLevel.Info | LogLevel.Message | LogLevel.Warning;
            public void LogEvent(object sender, LogEventArgs e)
            {
                try
                {
                    if (e.Source == null || e.Source.SourceName != "Big Puzzle SDK" || e.Data == null) return;
                    string s = e.Data.ToString();
                    if (!s.StartsWith("[Puzzle] ", StringComparison.Ordinal)) return;
                    if (s.Contains(" puzzle(s) loaded") || s.Contains(" of the host's ") || s.StartsWith("[Puzzle] No .puzzlepack", StringComparison.Ordinal)) { built = true; Builds++; }
                }
                catch (Exception) { }
            }
            public void Dispose() { }
        }
        internal static void Apply() => BepInEx.Logging.Logger.Listeners.Add(new Listener());

        IntPtr meAt = IntPtr.Zero;
        bool held, fading, guiFailed;
        float since, builtAt, lastHitch, alpha, fadeFrom;
        Texture2D black;

        void Update()
        {
            try
            {
                float now = Time.unscaledTime;
                IntPtr me = IntPtr.Zero;
                try { var id = Mirror.NetworkClient.localPlayer; if (id != null) me = id.Pointer; } catch (Exception) { }
                WalkRuntime.Tick(me, now);
                if (me == IntPtr.Zero) { meAt = IntPtr.Zero; Release("not in a walk", now, false); return; }
                if (me != meAt || TestHold)
                {
                    bool fresh = me != meAt;
                    meAt = me;
                    TestHold = false;
                    if (fresh) built = false;
                    if (Plugin.StartFadeOn != null && !Plugin.StartFadeOn.Value) { State = "off (config)"; return; }
                    held = true; fading = false; Holding = true; alpha = 1f;
                    Diag.Event("[entry] focused=" + Application.isFocused + " cap=" + Application.targetFrameRate + " vsync=" + QualitySettings.vSyncCount + " host=" + Mirror.NetworkServer.active);
                    since = now; builtAt = built ? now : -1f; lastHitch = now;
                    State = "holding: waiting for the puzzles";
                    return;
                }
                if (fading)
                {
                    alpha = 1f - Mathf.Clamp01((now - fadeFrom) / FadeOut);
                    if (alpha <= 0f) fading = false;
                    return;
                }
                if (!held)
                {
                    if (WalkRuntime.Stage == WalkRuntime.Phase.SettingUp && (Dresser.Culling || Dresser.Count == 0))
                        WalkRuntime.Finish(true);
                    return;
                }
                // A frame limiter or an unfocused window can pace every frame above 40 ms.
                // Wait on real stalls and setup work, never on a constant low refresh rate.
                float ms = Time.unscaledDeltaTime * 1000f;
                float cadence = Mathf.Clamp(Time.smoothDeltaTime * 1600f, HitchMs, 500f);
                if (ms > cadence || Diag.LastFrameMs() > 12) lastHitch = now;
                if (built && builtAt < 0f) builtAt = now;
                bool dressed = Dresser.Culling || Dresser.Count == 0;
                State = "holding " + (now - since).ToString("0.0", CultureInfo.InvariantCulture) + " s: " + (builtAt < 0f ? "waiting for the puzzles" : !dressed ? "dressing the island" : "waiting for a quiet " + Quiet.ToString("0.0", CultureInfo.InvariantCulture) + " s");
                if (builtAt >= 0f && now - builtAt >= AfterBuild && dressed && now - lastHitch >= Quiet) Release("released " + (now - since).ToString("0.0", CultureInfo.InvariantCulture) + " s after the walk began", now, true);
                else if (now - since >= Longest) Release("released at the limit of " + Longest.ToString("0", CultureInfo.InvariantCulture) + " s (" + (builtAt < 0f ? "no puzzles built" : !dressed ? "the island not dressed" : "still hitching") + ")", now, true);
            }
            catch (Exception ex)
            {
                Release("released: " + ex.GetType().Name + ": " + ex.Message, Time.unscaledTime, true);
            }
        }

        void Release(string why, float now, bool log)
        {
            if (!held) { if (meAt == IntPtr.Zero) { State = why; alpha = 0f; fading = false; } return; }
            held = false; Holding = false;
            fading = true; fadeFrom = now;
            State = why;
            if (log)
            {
                WalkRuntime.Finish(why.StartsWith("released ", StringComparison.Ordinal) && !why.Contains("limit"));
                Plugin.L.LogInfo("Winter Walk: start fade " + why);
            }
        }

        void OnGUI()
        {
            if (guiFailed || alpha <= 0f) return;
            try
            {
                if (black == null)
                {
                    black = new Texture2D(1, 1);
                    black.SetPixel(0, 0, Color.black);
                    black.Apply();
                    black.hideFlags = HideFlags.HideAndDontSave;
                }
                GUI.depth = -10000;
                Color was = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), black);
                GUI.color = was;
                try
                {
                    GUI.color = new Color(1, 1, 1, alpha);
                    string stage = !built ? "Loading puzzles" : !Dresser.Culling && Dresser.Count > 0 ? "Preparing the island" : "Starting the walk";
                    GUI.Label(new Rect(36f, Screen.height - 66f, 340f, 30f), stage + "...");
                }
                finally { GUI.color = was; }
            }
            catch (Exception ex)
            {
                guiFailed = true;
                Plugin.L.LogWarning("Winter Walk: start fade cannot draw (" + ex.GetType().Name + ": " + ex.Message + ")");
            }
        }
    }
}
