// Winter Walk: extra frames (2026-12-16; the user: "add optional ... frame generation support if possible").
//
// What the graphics cards' own frame generation does (DLSS, FSR) needs Direct3D 12 and the game's chain of screens replaced by
// theirs; this game runs on Direct3D 11. This does the part that can be done from inside, on any card: after every frame
// the game really draws, one is made from it (BWM/ExtraFrame): each point of the last picture moved to where it lies in the
// view of THIS moment, things that were moving carried on. The world is not drawn for it at all, so it costs the card about
// a millisecond, and twice as many frames reach the screen. The card-makers' kind holds back each real frame to put one
// between two and so adds delay; this one looks ahead from the last, with the player's present view, and adds none.
//
// What it cannot know is what stood behind something that has moved aside: that is filled from beside it, so edges near the
// eye shimmer in fast turns. And it helps only where the card is what holds the game back: a PC whose processor does gains little,
// since the game's own work is done for every frame, made or drawn. The frames are shown evenly only with the screen's
// own rhythm, so it switches vertical sync on while it runs, and gives the game's setting back.
//
// How: RenderHooks keeps the finished picture, its depth and the things' own movement at the end of each real frame; a Harmony prefix on
// the pipeline's RenderCameraStack draws the made frame instead, every second time. A jump of the view, a new camera or size, or
// no picture kept: the frame is drawn for real. Optional, off unless asked for: config [Graphics] FrameGeneration. Each PC for itself.
// Tests: On (live), Tint (what was made up is drawn pink), Freeze (only made frames, from the same kept one), NoVSync, State.
//
// 2026-12-21 (the review of every effect):
//  - Only where it helps. It switches vertical sync on and shows one made frame for each drawn one, so the game draws half
//    of what the screen shows: on a 60 Hz screen a PC that drew 100 frames a second unaided was taken down to 30 drawn
//    ones. Now, when it is switched on (and again when the window's size, the quality level or the walk changes) it first
//    counts a second of frames as the game draws them by itself, then a second and a half with made frames: if the PC
//    alone already draws (nearly) every frame the screen shows, it stands aside (State says so) and the game's own
//    vertical sync setting stands; standing aside it goes on counting, and steps in if the PC falls a fifth short of the
//    screen. Always (live) skips the asking. The screen's rate is measured, not asked for: the engine's call for it is
//    one nothing here has used. (A count every minute, as first proposed, would have been a hiccup every minute.)
//  - OwnSpan (live, 1): how far a thing that moves of itself is carried on in a made frame, in spans of the game's motion
//    vectors. Whether that span is one frame or two here is not settled (try 0.5 on something the GAME draws that moves
//    of itself, a thrown prop: our own shaders write no motion at all, so a dinosaur cannot answer it).
//  - Frost (Frost.cs) is drawn over a made frame as over a drawn one, after the picture is kept: it is on the lens.
//  - State is put together twice a second, not every frame.
using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WinterWalk
{
    public class ExtraFrames : MonoBehaviour
    {
        public ExtraFrames(IntPtr ptr) : base(ptr) { }

        public static bool On, Tint, Freeze, NoVSync, Always;
        public static float OwnSpan = 1f;
        public static string State = "off";
        public static int Made, Real;
        public static string TestSave = @"Z:\Temp\claude\BigWalkMods\gi\pair";      // (TestSaveIn s from now: a made frame and the real one after it, as pictures)
        public static float TestSaveIn;
        static float saveAt = -1f; static int saving;

        static RenderHooks.Hook hook;
        static RenderTexture color, depth, own;
        static CommandBuffer made;
        static IntPtr cameraKept;
        static bool have, lastWasReal, patched, broken;
        static Matrix4x4 keptVP, keptWasVP;
        static Vector3 keptAt; static Quaternion keptTurn;
        static float keptFov, keptWhen;
        static int vsyncWas = -1;
        // Some screens hold a game that waits for them to a few frames a second (2026-12-16, this PC with its picture going to a virtual
        // display: 3.9 fps with vertical sync on, with or without made frames, 132 without): then it does without
        static float slowTime; static bool slowScreen; static int slowFrames;
        static bool madeLast;      // the frame before this one was made, not drawn
        // does it help here? 0: counting what the game draws by itself; 1: counting what is shown with made frames; 2: decided
        static int phase, phaseFrames, sizeW, sizeH, qualityWas = -1, walkWas = -1;
        static float phaseTime, plainFps, shownFps, nextState;
        static bool helping = true, making;

        static int Id(string s) => Shader.PropertyToID(s);
        static readonly int idColor = Id("_BefColor"), idMotion = Id("_BefMotion"), idDepth = Id("_BefDepth"), idInvVP = Id("_BefInvVP"), idWasVP = Id("_BefWasVP"), idNowVP = Id("_BefNowVP"), idSize = Id("_BefSize"), idHow = Id("_BefHow"), idVP = Id("_BefVP"), idNowInvVP = Id("_BefNowInvVP");

        // vertical sync as the game's own setting has it now (the player may have changed it meanwhile: our 1 and theirs look the same)
        static void GiveBack()
        {
            int v = vsyncWas;
            try { SettingsHanger h = SettingsWardrobe.vsyncHanger; if (h != null) v = h.value; } catch (Exception) { }
            QualitySettings.vSyncCount = Math.Max(0, v); vsyncWas = -1;
        }
        // The game turns one face of its sky cube a frame, drawn within the player's own camera's frame: after a made frame there is no new face, and the
        // turn waits (or three faces of six would for ever keep their neighbour's picture, in the reflections and in our fog)
        static bool SkyFace() => !(On && !broken && madeLast);

        void Update()
        {
            if (!On || broken)
            {
                if (vsyncWas >= 0) GiveBack();
                if (color != null) Free();
                slowScreen = false; slowTime = 0f; slowFrames = 0; madeLast = false;      // (switched off and on, it looks at the screen again)
                making = false; sizeW = 0;
                State = broken ? State : "off"; return;
            }
            if (!patched)
            {
                patched = true;
                try
                {
                    new Harmony("bwm.winterwalk.frames").Patch(AccessTools.Method(typeof(UniversalRenderPipeline), "RenderCameraStack"), prefix: new HarmonyMethod(typeof(ExtraFrames), nameof(Stack)));
                    hook = new RenderHooks.Hook { name = "Winter Walk extra frames", when = RenderPassEvent.AfterRenderingPostProcessing, motion = true, wanted = IsMain, run = Keep };
                    RenderHooks.Add(hook);
                    try { new Harmony("bwm.winterwalk.frames.sky").Patch(AccessTools.Method(typeof(SkyboxToCubemapCamera), "Update"), prefix: new HarmonyMethod(typeof(ExtraFrames), nameof(SkyFace))); }
                    catch (Exception e) { Plugin.L.LogWarning("Winter Walk: extra frames: the sky cube's turn: " + e.Message); }
                }
                catch (Exception e) { broken = true; State = "broken: " + e.GetType().Name + ": " + e.Message; Plugin.L.LogWarning("Winter Walk: extra frames: " + e); return; }
            }
            if (TestSaveIn <= 0f) saveAt = -1f; else if (saveAt < 0f) saveAt = Time.unscaledTime + TestSaveIn;
            float took = Time.unscaledDeltaTime;
            bool steady = took < 0.5f && !StartFade.Holding;
            // ---- does it help here? asked anew when it is switched on, and when the window, the quality level or the walk changes ----
            int sw = Screen.width, sh = Screen.height, quality = QualitySettings.GetQualityLevel(), walk = WalkRuntime.Generation;
            if (sw != sizeW || sh != sizeH || quality != qualityWas || walk != walkWas)
            {
                sizeW = sw; sizeH = sh; qualityWas = quality; walkWas = walk;
                phase = 0; phaseTime = 0f; phaseFrames = 0; slowScreen = false;
            }
            if (Always || Freeze) { phase = 2; helping = true; }
            else if (phase < 2)
            {
                if (!steady) { phaseTime = 0f; phaseFrames = 0; }      // (a stall or a loading screen: the count begins again)
                else { phaseTime += took; phaseFrames++; }
                if (phaseTime >= (phase == 0 ? 1f : 1.5f))
                {
                    float fps = phaseFrames / phaseTime;
                    if (phase == 0) { plainFps = fps; phase = 1; }
                    else
                    {
                        shownFps = fps; phase = 2;
                        // (a screen that holds a game waiting for it to a few frames a second is another matter: below)
                        if (shownFps < 15f && plainFps > 2f * shownFps) { helping = true; slowScreen = true; Plugin.L.LogInfo("Winter Walk: extra frames: this screen holds a game that waits for it to a few frames a second: going on without vertical sync"); }
                        else helping = plainFps < 0.92f * shownFps;
                        Plugin.L.LogInfo("Winter Walk: extra frames: this PC draws " + plainFps.ToString("0") + " frames a second by itself and the screen shows " + shownFps.ToString("0") + " with made frames: "
                            + (helping ? "made frames are on" : "not needed here, the game draws every frame the screen shows"));
                    }
                    phaseTime = 0f; phaseFrames = 0;
                }
            }
            else if (!helping)
            {
                // standing aside, the game is drawing by itself: it goes on counting, five seconds at a time, and steps in if the
                // PC no longer fills the screen (asked in a quiet room, a busy view may answer otherwise)
                if (!steady) { phaseTime = 0f; phaseFrames = 0; }
                else { phaseTime += took; phaseFrames++; }
                if (phaseTime >= 5f)
                {
                    plainFps = phaseFrames / phaseTime; phaseTime = 0f; phaseFrames = 0;
                    if (plainFps < 0.8f * shownFps) { helping = true; Plugin.L.LogInfo("Winter Walk: extra frames: this PC now draws " + plainFps.ToString("0") + " frames a second by itself, the screen shows " + shownFps.ToString("0") + ": made frames are on"); }
                }
            }
            making = phase == 1 || (phase == 2 && helping);

            // (the screen judged by the mean of three seconds outside any loading, for drawn and made frames take turns, one slow and one quick; a stall of half a
            // second and more is something else, and begins the count again)
            if (!making || phase < 2 || vsyncWas < 0 || slowScreen || !steady) { slowTime = 0f; slowFrames = 0; }
            else
            {
                slowTime += took; slowFrames++;
                if (slowTime >= 3f)
                {
                    if (slowTime / slowFrames > 0.07f) { slowScreen = true; Plugin.L.LogInfo("Winter Walk: extra frames: this screen holds a game that waits for it to a few frames a second: going on without vertical sync"); }
                    slowTime = 0f; slowFrames = 0;
                }
            }
            if (!making) { if (vsyncWas >= 0) GiveBack(); madeLast = false; }
            else
            {
                bool none = NoVSync || slowScreen;
                if (!none && QualitySettings.vSyncCount < 1) { vsyncWas = QualitySettings.vSyncCount; QualitySettings.vSyncCount = 1; }
                else if (none && vsyncWas >= 0 && QualitySettings.vSyncCount != 0) QualitySettings.vSyncCount = 0;      // (the game's own is given back when this is switched off)
            }
            if (Time.unscaledTime < nextState) return;
            nextState = Time.unscaledTime + 0.5f;
            State = phase == 0 ? "on: counting what this PC draws by itself"
                : phase == 1 ? "on: trying made frames (" + plainFps.ToString("0") + " frames a second without)"
                : !helping ? "not needed: this PC already draws every frame this screen shows (" + plainFps.ToString("0") + " by itself, " + shownFps.ToString("0") + " shown with made frames)"
                : "on: " + Real + " frames drawn, " + Made + " made" + (hook != null && hook.frame.hasMotion ? "" : " (no motion vectors)") + "; travelling along: " + Travellers.State + (slowScreen ? "; without vertical sync (the screen is slow with it)" : "");
        }

        static bool IsMain(Camera c)
        {
            if (!On || broken || !making || c.targetTexture != null) return false;      // (while it stands aside nothing is kept either)
            Camera main = Camera.main;
            return main != null && main.Pointer == c.Pointer;
        }

        static Matrix4x4 View(Camera c) => GL.GetGPUProjectionMatrix(c.projectionMatrix, true) * c.worldToCameraMatrix;

        static void Free()
        {
            foreach (RenderTexture t in new[] { color, depth, own }) if (t != null) { t.Release(); Destroy(t); }
            color = depth = own = null; have = false;
        }
        static RenderTexture Make(int w, int h, RenderTextureFormat f, string name)
        {
            var t = new RenderTexture(w, h, 0, f, RenderTextureReadWrite.Linear) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.Create();
            return t;
        }

        // ---- at the end of a frame the game drew ----
        static void Keep(CommandBuffer cmd, RenderHooks.Frame f)
        {
            Material m = RenderHooks.MaterialOf("BwmExtraFrame");
            if (m == null) { On = false; return; }
            Camera cam = f.camera;
            int w = cam.pixelWidth, h = cam.pixelHeight;
            if (color == null || color.width != w || color.height != h)
            {
                Free();
                color = Make(w, h, RenderTextureFormat.ARGBHalf, "Bwm kept picture"); depth = Make(w, h, RenderTextureFormat.RFloat, "Bwm kept depth"); own = Make(w, h, RenderTextureFormat.ARGBHalf, "Bwm kept movement");
            }
            Matrix4x4 vp = View(cam);
            keptWasVP = have && cameraKept == cam.Pointer ? keptVP : vp;
            keptVP = vp; cameraKept = cam.Pointer;
            Transform t = cam.transform; keptAt = t.position; keptTurn = t.rotation; keptFov = cam.fieldOfView; keptWhen = Time.unscaledTime;
            cmd.SetGlobalMatrix(idInvVP, vp.inverse); cmd.SetGlobalMatrix(idWasVP, keptWasVP);
            cmd.SetGlobalVector(idSize, new Vector4(w, h, 1f / w, 1f / h));
            cmd.SetGlobalTexture(idColor, f.color); cmd.SetGlobalTexture(idDepth, f.depth);
            cmd.SetRenderTarget(new RenderTargetIdentifier(color)); RenderHooks.Draw(cmd, m, 0);
            cmd.SetRenderTarget(new RenderTargetIdentifier(depth)); RenderHooks.Draw(cmd, m, 1);
            Travellers.Keep(keptAt);
            if (f.hasMotion) { cmd.SetGlobalTexture(idMotion, f.motion); cmd.SetRenderTarget(new RenderTargetIdentifier(own)); RenderHooks.Draw(cmd, m, 2); }
            else { cmd.SetRenderTarget(new RenderTargetIdentifier(own)); cmd.ClearRenderTarget(false, true, Color.clear); }
            have = true; lastWasReal = true; Real++;
            if (saving == 2) { saving = 0; ScreenCapture.CaptureScreenshot(TestSave + "-real.png"); }
            else if (TestSaveIn > 0f && Time.unscaledTime > saveAt) { TestSaveIn = 0f; saving = 1; }
        }

        // ---- instead of every second one ----
        static bool Stack(ScriptableRenderContext context, Camera baseCamera)
        {
            if (!On || broken || !making || baseCamera == null) return true;
            try
            {
                if (!IsMain(baseCamera))
                    // (a camera that draws into a texture keeps its last picture through a made frame)
                    return !(baseCamera.targetTexture != null && have && lastWasReal && !Jumped(Camera.main));
                madeLast = false;
                if (!have || !(lastWasReal || Freeze) || Jumped(baseCamera)) { if (!Freeze) lastWasReal = false; return true; }
                lastWasReal = false;
                Material m = RenderHooks.MaterialOf("BwmExtraFrame");
                if (m == null) return true;
                if (made == null) made = new CommandBuffer { name = "Winter Walk made frame" };
                made.Clear();
                context.SetupCameraProperties(baseCamera, false);
                made.SetGlobalMatrix(idInvVP, keptVP.inverse); made.SetGlobalMatrix(idVP, keptVP);
                Matrix4x4 nowVP = View(baseCamera); made.SetGlobalMatrix(idNowVP, nowVP); made.SetGlobalMatrix(idNowInvVP, nowVP.inverse);
                made.SetGlobalVector(idSize, new Vector4(color.width, color.height, 1f / color.width, 1f / color.height));
                made.SetGlobalVector(idHow, new Vector4(OwnSpan, Tint ? 1f : 0f, 0f, 0f));
                Travellers.Go();
                made.SetGlobalTexture(idColor, new RenderTargetIdentifier(color)); made.SetGlobalTexture(idDepth, new RenderTargetIdentifier(depth)); made.SetGlobalTexture(idMotion, new RenderTargetIdentifier(own));
                made.SetRenderTarget(new RenderTargetIdentifier(BuiltinRenderTextureType.CameraTarget));
                RenderHooks.Draw(made, m, 3);
                Frost.DrawOver(made, color.width, color.height);      // (what is on the lens is drawn on a made frame as on a drawn one, not moved with the world)
                context.ExecuteCommandBuffer(made);
                context.DrawUIOverlay(baseCamera);      // (the game's panels, which are never warped)
                context.Submit();
                Made++; madeLast = true;
                if (saving == 1) { saving = 2; ScreenCapture.CaptureScreenshot(TestSave + "-made.png"); }
                return false;
            }
            catch (Exception e) { broken = true; State = "broken: " + e.GetType().Name + ": " + e.Message; Plugin.L.LogWarning("Winter Walk: extra frames: " + e); return true; }
        }

        // the view is somewhere else altogether: nothing in the kept picture is of use
        static bool Jumped(Camera c)
        {
            if (c == null || color == null || cameraKept != c.Pointer || color.width != c.pixelWidth || color.height != c.pixelHeight) return true;
            if (!Freeze && Time.unscaledTime - keptWhen > 0.25f) return true;
            Transform t = c.transform; Vector3 d = t.position - keptAt;
            return d.sqrMagnitude > 4f || Quaternion.Angle(t.rotation, keptTurn) > 25f || Math.Abs(c.fieldOfView - keptFov) > 12f;
        }
    }
}
