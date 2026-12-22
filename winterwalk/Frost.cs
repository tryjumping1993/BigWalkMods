// Winter Walk: frost at the screen's edge in a blizzard (2026-12-21; the review of every effect proposed it as "the one
// proposal here that is a matter of taste for this game", and its verifier: "show the user a still before it ships").
// So it is built, and OFF: config [Graphics] Frost = true switches it on, and Frost.TestAmount shows it for a still
// without a storm. BWM/Frost says what is drawn.
//
// While a blizzard blows and this PC's player is out in it, ice grows in from the picture's corners and edges over about
// half a minute (Grow); under a roof, in a tunnel or a room, or within NearFire metres of a fire, it thaws in five seconds
// (Thaw). Never while the game's own screen states are up (asleep, it would be pale crystals round a black screen), never
// on the companion's film cameras (it would frost the trailer), never off the isle.
// It is drawn after the picture frame generation keeps, and over made frames too (ExtraFrames calls DrawOver), so it stays
// on the lens while the world is moved under it. Each PC for itself.
//
// Tests: get?path=WinterWalk.Frost.State ; live: Off, TestAmount (0..1 holds it there, whatever the weather and the
// config; -1 lets go), Reach (how far in along the sides, of the picture's height), Corners (how much further at the
// corners), Cover (how much it hides at its thickest), Bright, Crystals (to the picture's height), Grow, Thaw (seconds).
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WinterWalk
{
    internal static class Frost
    {
        public static bool Off;
        public static float TestAmount = -1f;
        public static float Amount;      // read: how much there is now, 0..1
        public static float Reach = 0.09f, Corners = 0.10f, Cover = 0.5f, Bright = 1f, Crystals = 26f, Grow = 28f, Thaw = 5f, NearFire = 9f;
        public static string State = "off";

        static float want, thawing, nextBusy, nextSay; static bool busy;
        static int missingAt = -1;
        static bool Missing => missingAt == RenderHooks.Loads;      // (its shader is not in the bundle that is loaded)
        static RenderHooks.Hook hook;
        static readonly int idHow = Shader.PropertyToID("_FrHow"), idHow2 = Shader.PropertyToID("_FrHow2"), idLight = Shader.PropertyToID("_FrLight"), idSun = Shader.PropertyToID("_FrSun"), idSize = Shader.PropertyToID("_FrSize");

        static bool Asked => TestAmount >= 0f || (!Off && Atmosphere.Level >= 1 && Atmosphere.FrostOn != null && Atmosphere.FrostOn.Value);

        internal static void Make()
        {
            if (hook != null || !Asked) return;      // (nothing is made for it until somebody asks: it is off for everybody else)
            // (at the moment frame generation keeps the picture, and after it: the kept picture has no frost in it)
            hook = new RenderHooks.Hook { name = "Winter Walk frost", when = RenderPassEvent.AfterRenderingPostProcessing, order = 10, guarded = true, wanted = Wanted, run = Run };
            if (!RenderHooks.Add(hook)) { State = "not made (" + RenderHooks.State + "; " + PassGuard.State + ")"; return; }
            if (RenderHooks.MaterialOf("BwmFrost") == null) { missingAt = RenderHooks.Loads; State = "no BwmFrost in WinterWalk.graphics"; }
        }

        static float S(float t) { t = t < 0f ? 0f : t > 1f ? 1f : t; return t * t * (3f - 2f * t); }

        // the game's own full-screen states: sleep, dreams, the blindfold, x-ray, the lobby's view
        static bool Busy()
        {
            try
            {
                PostProcessingManager ppm = PostProcessingManager.instance;
                if (ppm == null) return false;
                foreach (Volume v in new[] { ppm.sleepingPPVolume, ppm.dreamingPPVolume, ppm.blindfoldPPVolume, ppm.xRayPPVolume, ppm.lobbyVisionPPVolume })
                    if (v != null && v.isActiveAndEnabled && v.weight > 0.05f) return true;
            }
            catch (Exception) { }
            return false;
        }

        // five times a second (Atmosphere): how far on the isle, and whether under a roof
        internal static void Tick(float isle, float roofed)
        {
            if (!Asked) { want = 0f; if (Amount <= 0f) State = "off"; return; }
            if (hook == null) Make();
            if (hook == null || !hook.added || Missing) { want = 0f; return; }
            float now = Time.unscaledTime;
            if (now >= nextBusy) { nextBusy = now + 1f; busy = Busy(); }
            if (TestAmount >= 0f) want = Math.Min(1f, TestAmount);      // (a test shows it whatever the weather, the roof or the game's own screen states)
            else
            {
                float storm = S((WeatherDriver.Blizzard - 0.15f) / 0.6f) * 0.85f * isle;
                bool warm = roofed > 0.5f || Atmosphere.Indoors > 0.5f || busy || StartFade.Holding;
                if (!warm && storm > 0f)
                {
                    // by a fire: FireLights' own fires, as they stand
                    Camera cam = Camera.main;
                    if (cam != null)
                    {
                        Vector3 p = cam.transform.position;
                        for (int i = 0; i < FireLights.Lights && !warm; i++)
                        {
                            if (!FireLights.Standing(i, out float fx, out float fy, out float fz, out float radius, out float power, out float range, out bool moves)) continue;
                            float dx = fx - p.x, dy = fy - p.y, dz = fz - p.z, r = NearFire + radius;
                            if (radius >= 0.8f && dx * dx + dy * dy + dz * dz < r * r) warm = true;      // (not a jetpack's own exhaust)
                        }
                    }
                }
                want = warm ? 0f : storm;
            }
            if (now < nextSay) return;
            nextSay = now + 1f;
            State = (Amount > 0.005f ? Amount.ToString("0.00") : "none") + (want > Amount + 0.01f ? ", growing" : want < Amount - 0.01f ? ", thawing" : "") + (busy ? " (the game has the screen)" : "") + (hook != null ? ", drawn " + hook.ran + " times" : "");
        }

        // every frame: it grows slowly and thaws fast
        internal static void Ease(float dt)
        {
            if (Amount <= 0f && want <= 0f) return;
            bool melts = want < Amount - 1e-4f;
            if (melts) Amount = Math.Max(want, Amount - dt / Math.Max(0.5f, Thaw));
            else Amount = Math.Min(want, Amount + dt / Math.Max(0.5f, Grow));
            thawing += Math.Max(-dt * 3f, Math.Min(dt * 3f, (melts ? 1f : 0f) - thawing));
            if (Amount < 0f) Amount = 0f;
        }

        // this PC's own view only (never a camera that films)
        static bool Wanted(Camera c)
        {
            if (Amount <= 0.01f || Missing || c.targetTexture != null) return false;
            Camera main = Camera.main;
            return main != null && main.Pointer == c.Pointer;
        }

        static void Say(CommandBuffer cmd, int w, int h, bool footUp)
        {
            // (the picture after the game's post-processing is linear: the frost's own colour by how the scene is lit)
            float lit = (1f - WeatherDriver.Night) * (1f - 0.5f * WeatherDriver.Gloom);
            float r = (0.10f + 0.72f * lit) * Bright, g = (0.12f + 0.75f * lit) * Bright, b = (0.16f + 0.78f * lit) * Bright;
            cmd.SetGlobalVector(idHow, new Vector4(Amount, Reach, Math.Max(0f, Math.Min(1f, Cover)), thawing));
            cmd.SetGlobalVector(idHow2, new Vector4(Corners, Crystals, 0f, 0f));
            cmd.SetGlobalVector(idLight, new Vector4(r, g, b, footUp ? 1f : 0f));
            cmd.SetGlobalVector(idSun, new Vector4(lit * Bright, lit * Bright, lit * Bright, 0.5f));
            cmd.SetGlobalVector(idSize, new Vector4(w, h, 1f / w, 1f / h));
        }

        static void Run(CommandBuffer cmd, RenderHooks.Frame f)
        {
            Material m = RenderHooks.MaterialOf("BwmFrost");
            if (m == null) { missingAt = RenderHooks.Loads; return; }
            Camera cam = f.camera;
            Say(cmd, Math.Max(8, cam.pixelWidth), Math.Max(8, cam.pixelHeight), false);
            cmd.SetRenderTarget(f.color); RenderHooks.Draw(cmd, m, 0);
        }

        // over a made frame (ExtraFrames.Stack: the target is set already, the game's panels come after)
        internal static void DrawOver(CommandBuffer cmd, int w, int h)
        {
            if (Amount <= 0.01f || Missing || hook == null || !hook.added || hook.failed > 3) return;
            Material m = RenderHooks.MaterialOf("BwmFrost");
            if (m == null) return;
            Say(cmd, w, h, true);
            RenderHooks.Draw(cmd, m, 0);
        }
    }
}
