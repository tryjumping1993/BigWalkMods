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
    // Held until the SDK and the dressing are ready and the set-up work quiets down, with a snowflake pulsing in a corner.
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
                // While the screen is held dark, a small snowflake in the lower right corner pulses slowly: something is
                // happening, in no words (the user, 2026-12-12, chose it over Codex's "Loading puzzles...", "Preparing the
                // island...", "Starting the walk...": the game's own style has no helper text). It fades out with the black.
                if (!markFailed)
                {
                    try
                    {
                        if (flake == null) flake = Snowflake(96);
                        float t = Time.unscaledTime;
                        float pulse = 0.5f + 0.5f * Mathf.Sin(t * (6.2831853f / MarkPeriod));
                        float size = Screen.height * MarkSize * (1f + 0.04f * pulse), margin = Screen.height * 0.045f;
                        GUI.color = new Color(0.94f, 0.97f, 1f, alpha * (0.35f + 0.5f * pulse));
                        GUI.DrawTexture(new Rect(Screen.width - margin - size, Screen.height - margin - size, size, size), flake);
                    }
                    catch (Exception ex)
                    {
                        markFailed = true;
                        Plugin.L.LogWarning("Winter Walk: start fade cannot draw its snowflake (" + ex.GetType().Name + ": " + ex.Message + ")");
                    }
                    finally { GUI.color = was; }
                }
            }
            catch (Exception ex)
            {
                guiFailed = true;
                Plugin.L.LogWarning("Winter Walk: start fade cannot draw (" + ex.GetType().Name + ": " + ex.Message + ")");
            }
        }

        // the loading screen's snowflake (live: its size as a share of the screen's height, its pulse in seconds)
        public static float MarkSize = 0.055f, MarkPeriod = 2.4f;
        bool markFailed;
        Texture2D flake;

        // A six-armed snowflake, white on clear, drawn once into a small texture: six arms, each with two pairs of
        // branches, round a small hexagonal heart. Each pixel's cover is how far it lies inside the nearest stroke, eased
        // over a pixel, so the edges are smooth at any size it is drawn.
        static Texture2D Snowflake(int px)
        {
            var strokes = new System.Collections.Generic.List<(float ax, float ay, float bx, float by, float half)>();
            for (int arm = 0; arm < 6; arm++)
            {
                float a = arm * MathF.PI / 3f + MathF.PI / 2f, ux = MathF.Cos(a), uy = MathF.Sin(a);
                strokes.Add((ux * 0.1f, uy * 0.1f, ux * 0.9f, uy * 0.9f, 0.05f));
                foreach (var (at, length) in new[] { (0.44f, 0.27f), (0.66f, 0.19f) })
                    foreach (float side in new[] { -1f, 1f })
                    {
                        float b = a + side * 0.9f, bx = MathF.Cos(b), by = MathF.Sin(b);
                        strokes.Add((ux * at, uy * at, ux * at + bx * length, uy * at + by * length, 0.038f));
                    }
            }
            var tex = new Texture2D(px, px);      // (the two-number constructor, as the black's: the game calls it, so IL2CPP kept it)
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            float pixel = 2f / px;
            for (int y = 0; y < px; y++)
                for (int x = 0; x < px; x++)
                {
                    float qx = (x + 0.5f) / px * 2f - 1f, qy = (y + 0.5f) / px * 2f - 1f;
                    float cover = 0f;
                    // the heart: a hexagon of radius 0.16
                    float r = MathF.Sqrt(qx * qx + qy * qy), ang = MathF.Atan2(qy, qx);
                    float hex = 0.16f * MathF.Cos(MathF.PI / 6f) / MathF.Cos(((ang % (MathF.PI / 3f)) + MathF.PI / 3f) % (MathF.PI / 3f) - MathF.PI / 6f);
                    cover = Math.Max(cover, Math.Clamp((hex - r) / pixel + 0.5f, 0f, 1f));
                    foreach (var s in strokes)
                    {
                        float dx = s.bx - s.ax, dy = s.by - s.ay;
                        float t = Math.Clamp(((qx - s.ax) * dx + (qy - s.ay) * dy) / (dx * dx + dy * dy), 0f, 1f);
                        float ex = qx - (s.ax + dx * t), ey = qy - (s.ay + dy * t);
                        cover = Math.Max(cover, Math.Clamp((s.half - MathF.Sqrt(ex * ex + ey * ey)) / pixel + 0.5f, 0f, 1f));
                    }
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, cover));
                }
            tex.Apply();
            return tex;
        }
    }
}
