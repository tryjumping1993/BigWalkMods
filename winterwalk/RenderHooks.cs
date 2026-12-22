// Winter Walk: a way into the game's renderer for our own full-screen work (2026-12-16; BounceLight.cs and ExtraFrames.cs).
//
// The game draws with Unity's render graph (URP 17.3): what happens in a frame is written down by "passes" first and run
// afterwards, and only a pass can reach the frame's own textures. A class of ours cannot be a pass (its methods would have to
// override the game's compiled ones), but the renderer has one made for strangers: CapturePass, which hands a command buffer
// to whoever wants to copy the picture. The game never uses it. So we make CapturePasses of our own at the moments we want,
// hand them to the renderer as each camera begins (ScriptableRenderer.EnqueuePass, as Unity's documents say to), and when one
// of OURS is asked to write itself down (a Harmony prefix on CapturePass.RecordRenderGraph) we write what we need instead:
// the textures it reads, and a function of ours that gets the command buffer. Anybody else's CapturePass runs as it did.
//
// The shaders come from WinterWalk.graphics beside the plugin (bwm.ps1 graphics), opened with the SDK's own bundle loader,
// which knows which of Unity's entry points this game kept.
//
// 2026-12-21 (the review of every effect; the user: "improve them as much as you think they can be within Unity"): the way
// in is made fit for passes that are on for everybody (HeatHaze.cs, FireGlow.cs, SunShafts.cs, Frost.cs), not only for
// the two options somebody has to ask for:
//  - a pass may declare the sun's shadow map (Hook.shadows: the graph makes that texture, and may hand its memory on
//    before a pass that never said it reads it);
//  - passes of ours at one moment run in the order of Hook.order;
//  - PlayerOrFilm: the player's own camera and the companion's that film (follow + grab, shot), so a trailer has what the
//    players see; never the sky cube's, the map's or a panel's;
//  - the steps' lines are put together only while Trace is on (they were built, and each camera's name fetched from the
//    game, for every camera of every frame);
//  - everything a pass reads is asked for, and looked at, BEFORE the pass is written into the graph: a pass half written
//    could not be taken back;
//  - a pass that reads the GBuffer (bounced light; none of the new ones) reads its handles by raw pointer, so it is made
//    only on the engine version that was tried (TestedUnity; AnyUnity for a test after a game update);
//  - a guarded pass (Hook.guarded: on without being asked for) is switched off by its first fault, with one line in the
//    log, and PassGuard (below) keeps it from being what stops somebody getting into the game twice.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace WinterWalk
{
    internal static class RenderHooks
    {
        // what a pass of ours is given when it runs
        internal sealed class Frame
        {
            public Camera camera;
            public RenderTargetIdentifier color, depth, albedo, normals, motion;
            public bool hasMotion, hasShadows;      // (the sun's shadow map itself is URP's own global, _MainLightShadowmapTexture: only whether it is there this frame)
        }

        internal sealed class Hook
        {
            public string name;
            public RenderPassEvent when;
            public int order;                             // among passes of ours at the same moment: the lower first
            public bool gbuffer, motion, shadows;         // what it reads besides the picture and the depth
            public bool guarded;                          // on without being asked for: its first fault switches it off, and PassGuard watches its first runs
            public Func<Camera, bool> wanted;             // asked for each camera, each frame (keep it cheap: a static switch first)
            public Action<CommandBuffer, Frame> run;
            internal CapturePass pass;
            internal Frame frame = new Frame();
            internal TextureHandle color, depth, albedo, normals, motionColor, shadowMap;
            internal bool added;
            internal Il2CppSystem.Object keep;            // (the function handed to the graph: kept, or it is collected while the graph holds it)
            internal BaseRenderFunc<CapturePass.UnsafePassData, UnsafeGraphContext> func;
            internal ProfilingSampler sampler;
            public int ran, failed;
        }

        static readonly List<Hook> hooks = new List<Hook>();
        static bool patched, broken;
        public static string State = "not used";
        static int told;
        public static bool Trace;        // set it before a pass first runs
        // (the first frames' steps, written through at once: a fault in here takes the game with it. Every call that puts a
        // line together is behind "if (Trace)": the lines were built for every camera of every frame, Trace or no)
        static void Step(string s) { if (Trace && told < 60) { told++; Plugin.L.LogInfo("Winter Walk: renderer: " + s); } }

        // A pass that reads the GBuffer takes its textures' handles by raw pointer out of the game's own array (At, below):
        // right for the engine this was tried on, and on another a wrong handle "takes the game down". So such a pass is
        // made only there; after a game update that changes the engine: try it with AnyUnity, then change TestedUnity.
        public const string TestedUnity = "6000.3.17f1";
        public static bool AnyUnity;
        static int gbufferKnown = -1;
        static bool GBufferKnown()
        {
            if (AnyUnity) return true;
            if (gbufferKnown < 0)
            {
                string have = "?";
                try { have = Application.unityVersion; } catch (Exception) { }
                gbufferKnown = have == TestedUnity ? 1 : 0;
                if (gbufferKnown == 0)
                {
                    State = "the game's engine is " + have + ", not " + TestedUnity + ": no pass of ours that reads the GBuffer (bounced light)";
                    Plugin.L.LogWarning("Winter Walk: " + State + ". (RenderHooks.AnyUnity tries it all the same.)");
                }
            }
            return gbufferKnown == 1;
        }

        internal static bool Add(Hook h)
        {
            if (broken || h.added) return h.added;
            if (h.gbuffer && !GBufferKnown()) return false;
            if (h.guarded && !PassGuard.May(h.name)) return false;
            try
            {
                if (!patched)
                {
                    patched = true;
                    var harmony = new Harmony("bwm.winterwalk.render");
                    harmony.Patch(AccessTools.Method(typeof(CapturePass), nameof(CapturePass.RecordRenderGraph)), prefix: new HarmonyMethod(typeof(RenderHooks), nameof(Recording)));
                    RenderPipelineManager.add_beginCameraRendering(DelegateSupport.ConvertDelegate<Il2CppSystem.Action<ScriptableRenderContext, Camera>>(new Action<ScriptableRenderContext, Camera>(Begins)));
                }
                Step("patched and listening");
                h.pass = new CapturePass(h.when); Step("pass made");
                h.sampler = new ProfilingSampler(h.name);
                var input = ScriptableRenderPassInput.Depth;
                if (h.motion) input |= ScriptableRenderPassInput.Motion;
                h.pass.ConfigureInput(input); Step("input set");
                Hook mine = h;
                h.func = DelegateSupport.ConvertDelegate<BaseRenderFunc<CapturePass.UnsafePassData, UnsafeGraphContext>>(new Action<CapturePass.UnsafePassData, UnsafeGraphContext>((_, context) => Runs(mine, context)));
                Step("function made");
                // (passes at one moment are written into the graph in the order they were handed over: kept sorted here)
                int at = hooks.Count;
                while (at > 0 && (hooks[at - 1].when > h.when || (hooks[at - 1].when == h.when && hooks[at - 1].order > h.order))) at--;
                hooks.Insert(at, h); h.added = true;
                State = hooks.Count + " passes of ours";
                return true;
            }
            catch (Exception e) { broken = true; State = "broken: " + e.GetType().Name + ": " + e.Message; Plugin.L.LogWarning("Winter Walk: cannot get into the renderer: " + e); return false; }
        }

        // a pass has thrown: one that is on unasked is off at once, with one line; one that was asked for has four tries
        static void Fail(Hook h, string how, Exception e)
        {
            h.failed++;
            State = h.name + " " + how + ": " + e.GetType().Name + ": " + e.Message;
            if (h.guarded)
            {
                h.failed = 100;
                PassGuard.Stopped(h.name);      // (it threw, the game went on: not what the guard is for)
                Plugin.L.LogWarning("Winter Walk: " + h.name + " " + how + " and is switched off until the game is started again: " + e);
                return;
            }
            if (h.failed == 1) Plugin.L.LogWarning("Winter Walk: " + h.name + " " + how + ": " + e);
            else if (h.failed == 4) Plugin.L.LogWarning("Winter Walk: " + h.name + " " + how + " four times and is switched off until the game is started again");
        }

        // The player's own camera, and the companion's that film (its follow camera with grab, and shot: "BwmFollowCamera",
        // "BwmShotCamera"), so that a trailer is filmed with what the players see. Never the sky cube's, the map's, a
        // panel's or a small one. (Which cameras are ours is asked once each, then remembered a few seconds: a camera's
        // name is fetched from the game)
        static readonly Dictionary<IntPtr, bool> filmCameras = new Dictionary<IntPtr, bool>();
        static float filmLooked;
        internal static bool PlayerOrFilm(Camera c)
        {
            Camera main = Camera.main;
            if (main != null && main.Pointer == c.Pointer) return true;
            float now = Time.unscaledTime;
            if (now - filmLooked > 5f) { filmLooked = now; filmCameras.Clear(); }
            if (filmCameras.TryGetValue(c.Pointer, out bool film)) return film;
            film = false;
            try { film = c.cameraType == CameraType.Game && !c.orthographic && c.pixelWidth >= 640 && c.name.StartsWith("Bwm", StringComparison.Ordinal); } catch (Exception) { }
            filmCameras[c.Pointer] = film;
            return film;
        }

        // a camera is about to be drawn
        static void Begins(ScriptableRenderContext context, Camera camera)
        {
            if (broken || camera == null) return;
            try
            {
                if (Trace) Step("camera " + camera.name);
                ScriptableRenderer renderer = null;
                for (int i = 0; i < hooks.Count; i++)
                {
                    Hook h = hooks[i];
                    if (h.failed > 3 || !h.wanted(camera)) continue;
                    if (renderer == null)
                    {
                        UniversalAdditionalCameraData data = camera.GetComponent<UniversalAdditionalCameraData>();
                        renderer = data != null ? data.scriptableRenderer : null;
                        if (renderer == null) return;
                    }
                    h.frame.camera = camera;
                    renderer.EnqueuePass(h.pass); Step("enqueued");
                }
            }
            catch (Exception e) { WalkRuntime.Warn("render hooks", e); }
        }

        // one of ours writes itself down
        static bool Recording(CapturePass __instance, RenderGraph renderGraph, ContextContainer frameData)
        {
            Hook h = null;
            for (int i = 0; i < hooks.Count; i++) if (hooks[i].pass.Pointer == __instance.Pointer) { h = hooks[i]; break; }
            if (h == null) return true;
            try
            {
                Step("recording");
                // everything it reads, asked for and looked at first: once the pass is in the graph it cannot be taken back
                UniversalResourceData res = frameData.Get<UniversalResourceData>(); Step("resources");
                h.color = res.activeColorTexture; h.depth = res.cameraDepthTexture;
                if (!h.color.IsValid() || !h.depth.IsValid()) return false;      // (a camera with no picture or no depth of its own this frame: nothing to do)
                if (h.gbuffer)
                {
                    var g = res._gBuffer; if (Trace) Step("gbuffer of " + (g != null ? g.Length : -1));
                    if (g == null || g.Length < 3) throw new Exception("no GBuffer here");
                    h.albedo = At(g, 0); h.normals = At(g, 2); if (Trace) Step("gbuffer " + h.albedo.handle.m_Value.ToString("X") + " " + h.normals.handle.m_Value.ToString("X"));
                    if (!h.albedo.IsValid() || !h.normals.IsValid()) throw new Exception("the GBuffer's textures are not where they were");
                }
                bool hasMotion = false, hasShadows = false;
                if (h.motion) { h.motionColor = res.motionVectorColor; hasMotion = h.motionColor.IsValid(); }
                // (the sun's shadow map is the graph's own texture, published as a global after the shadow pass: whoever samples
                // it later has to say so, or its memory may be handed on first)
                if (h.shadows) { h.shadowMap = res.mainShadowsTexture; hasShadows = h.shadowMap.IsValid(); }
                h.frame.hasMotion = hasMotion; h.frame.hasShadows = hasShadows;

                CapturePass.UnsafePassData passData;
                IUnsafeRenderGraphBuilder builder = renderGraph.AddUnsafePass<CapturePass.UnsafePassData>(h.name, out passData, h.sampler, "", 0); Step("pass added");
                IBaseRenderGraphBuilder b = builder.Cast<IBaseRenderGraphBuilder>();
                b.AllowPassCulling(false);
                b.AllowGlobalStateModification(true);
                b.UseTexture(ref h.color, AccessFlags.ReadWrite);
                b.UseTexture(ref h.depth, AccessFlags.Read); Step("textures");
                if (h.gbuffer) { b.UseTexture(ref h.albedo, AccessFlags.Read); b.UseTexture(ref h.normals, AccessFlags.Read); }
                if (hasMotion) b.UseTexture(ref h.motionColor, AccessFlags.Read);
                if (hasShadows) b.UseTexture(ref h.shadowMap, AccessFlags.Read);
                Step("gbuffer"); builder.SetRenderFunc(h.func); Step("function set");
                builder.Cast<Il2CppSystem.IDisposable>().Dispose(); Step("recorded");
            }
            catch (Exception e) { Fail(h, "could not be recorded", e); }
            return false;
        }

        // (a texture's handle is 16 bytes in the game's arrays; the interop's struct has 13, without the padding, so its own
        // array indexing reads the wrong places, and a handle that is not one takes the game down)
        static unsafe TextureHandle At(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<TextureHandle> all, int k) => *(TextureHandle*)(all.Pointer + 4 * IntPtr.Size + k * 16);

        // ... and runs
        static void Runs(Hook h, UnsafeGraphContext context)
        {
            try
            {
                Step("running");
                if (h.failed > 3) return;
                if (h.guarded && h.ran == 0) PassGuard.Running(h.name);      // (written to the disk before its first draw)
                CommandBuffer cmd = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
                h.frame.color = h.color; h.frame.depth = h.depth;
                if (h.gbuffer) { h.frame.albedo = h.albedo; h.frame.normals = h.normals; }
                if (h.frame.hasMotion) h.frame.motion = h.motionColor;
                Step("drawing"); h.run(cmd, h.frame); h.ran++; Step("drawn");
            }
            catch (Exception e) { Fail(h, "failed as it ran", e); }
        }

        internal static void Draw(CommandBuffer cmd, Material m, int pass) => cmd.DrawProcedural(Matrix4x4.identity, m, pass, MeshTopology.Triangles, 3, 1);

        // ---- the shaders ----
        static AssetBundle bundle;
        static bool looked;
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        public static bool TestReload;      // (a new WinterWalk.graphics has been put beside the plugin: take it up)
        internal static int Loads;          // (counts up as one is: a pass that found its shader missing looks again)

        internal static Material MaterialOf(string file)
        {
            if (materials.TryGetValue(file, out Material m) && m != null) return m;
            try
            {
                Type access = typeof(BigPuzzleSDK.PuzzleItem).Assembly.GetType("BigPuzzleSDK.BundleAccess"), native = typeof(BigPuzzleSDK.PuzzleItem).Assembly.GetType("BigPuzzleSDK.NativeBundle");
                const BindingFlags any = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                if (bundle == null)
                {
                    if (looked) return null;
                    looked = true;
                    string path = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "WinterWalk.graphics");
                    if (!File.Exists(path)) { Plugin.L.LogWarning("Winter Walk: no WinterWalk.graphics beside the plugin: no heat shimmer, glow in the air, sun shafts, frost, bounced light or extra frames"); return null; }
                    bundle = (AssetBundle)access.GetMethod("LoadBundle", any).Invoke(null, new object[] { path });
                }
                var pointer = (IntPtr)native.GetMethod("LoadAssetPointer", any).Invoke(null, new object[] { bundle, "Assets/Shaders/" + file + ".shader", Il2CppType.Of<Shader>() });
                if (pointer == IntPtr.Zero) { Plugin.L.LogWarning("Winter Walk: " + file + " is not in WinterWalk.graphics"); return null; }
                var shader = new Shader(pointer);
                if (!shader.isSupported) Plugin.L.LogWarning("Winter Walk: this graphics card cannot run " + shader.name);
                m = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                materials[file] = m;
                return m;
            }
            catch (Exception e) { Plugin.L.LogWarning("Winter Walk: " + file + ": " + (e.InnerException ?? e)); return null; }
        }

        internal static void Tick()
        {
            if (!TestReload) return;
            TestReload = false;
            foreach (Material m in materials.Values) if (m != null) UnityEngine.Object.Destroy(m);
            materials.Clear();
            if (bundle != null) bundle.Unload(true);
            bundle = null; looked = false; Loads++;
            foreach (Hook h in hooks) h.failed = 0;
        }
    }

    // The guard on passes that are on without being asked for (2026-12-21). A fault in a pass can take the whole game down
    // with nothing in its log (the notes on RenderHooks say so twice), and a pass that is on for everybody would then do it
    // to every player at the same moment of every start: at the first fire, the first dawn. The footprints' hook earned its
    // config switch that way. So: just before such a pass draws for the first time since the plugin, the game or the
    // graphics interface changed, its name is written to a small file ("running"); five seconds later, the game still
    // being up, it is written down as "proven" and never watched again. A start that finds a pass still "running" knows
    // the game stopped within seconds of that pass's first frame: the pass is left off for that start (one line in the
    // log), tried once more at the start after, and after a second time stays off until the plugin or the game is updated
    // (or the file is deleted: BepInEx/config/bwm.winterwalk.passes.txt). If the file cannot be read or written the
    // passes run unwatched. Tests: PassGuard.State, Off (no watch kept).
    internal static class PassGuard
    {
        public static bool Off;
        public static string State = "not asked yet";
        static string path, stamp;
        static bool read, unusable;
        static readonly Dictionary<string, int> failed = new Dictionary<string, int>();
        static readonly Dictionary<string, float> running = new Dictionary<string, float>();
        static readonly HashSet<string> proven = new HashSet<string>(), held = new HashSet<string>();
        static readonly List<string> due = new List<string>();

        static void Read()
        {
            read = true;
            try
            {
                path = Path.Combine(BepInEx.Paths.ConfigPath, "bwm.winterwalk.passes.txt");
                // (what a proof holds for: this plugin, this game and engine, this graphics interface)
                stamp = "for " + File.GetLastWriteTimeUtc(typeof(Plugin).Assembly.Location).Ticks + " " + Application.version + " " + Application.unityVersion + " " + SystemInfo.graphicsDeviceType;
                if (!File.Exists(path)) { State = "nothing proven yet"; return; }
                string[] lines = File.ReadAllLines(path);
                if (lines.Length == 0 || lines[0] != stamp) { State = "the plugin or the game is new: every pass is proven afresh"; return; }
                var died = new List<string>();
                for (int i = 1; i < lines.Length; i++)
                {
                    string[] w = lines[i].Split('\t');
                    if (w.Length < 2 || w[1].Length == 0) continue;
                    if (w[0] == "proven") proven.Add(w[1]);
                    else if (w[0] == "running") died.Add(w[1]);
                    else if (w[0] == "failed" && w.Length > 2 && int.TryParse(w[2], out int n)) failed[w[1]] = n;
                }
                foreach (string name in died)
                {
                    failed.TryGetValue(name, out int n); failed[name] = ++n; proven.Remove(name);
                    held.Add(name);
                    Plugin.L.LogWarning("Winter Walk: the game last stopped within seconds of \"" + name + "\" first drawing: it is left off this time"
                        + (n >= 2 ? ", and from now on until the mod or the game is updated (or " + path + " is deleted)" : " and tried once more at the next start"));
                }
                foreach (var f in failed) if (f.Value >= 2) held.Add(f.Key);
                if (died.Count > 0) Write();
                State = proven.Count + " proven, " + held.Count + " left off";
            }
            catch (Exception e) { unusable = true; State = "no watch kept: " + e.GetType().Name + ": " + e.Message; }
        }

        static void Write()
        {
            if (unusable || path == null) return;
            try
            {
                var s = new System.Text.StringBuilder();
                s.Append(stamp).Append('\n');
                foreach (string name in proven) s.Append("proven\t").Append(name).Append('\n');
                foreach (var r in running) s.Append("running\t").Append(r.Key).Append('\n');
                foreach (var f in failed) s.Append("failed\t").Append(f.Key).Append('\t').Append(f.Value).Append('\n');
                // (written through: the line must be on the disk before the pass draws)
                using (var file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read))
                {
                    byte[] bytes = System.Text.Encoding.UTF8.GetBytes(s.ToString());
                    file.Write(bytes, 0, bytes.Length); file.Flush(true);
                }
            }
            catch (Exception e) { unusable = true; State = "no watch kept: " + e.GetType().Name + ": " + e.Message; }
        }

        // may this pass be made at all, this start?
        internal static bool May(string name)
        {
            if (Off) return true;
            if (!read) Read();
            return !held.Contains(name);
        }
        // it is about to draw for the first time this start
        internal static void Running(string name)
        {
            if (Off || unusable || !read || proven.Contains(name) || running.ContainsKey(name)) return;
            running[name] = Time.unscaledTime;
            Write();
        }
        // it threw (and was switched off): the game itself went on
        internal static void Stopped(string name)
        {
            if (running.Remove(name)) Write();
        }
        // a few times a second (Atmosphere): whatever first drew five seconds ago, with the game still up, is proven
        internal static void Tick()
        {
            if (running.Count == 0) return;
            float now = Time.unscaledTime;
            due.Clear();
            foreach (var r in running) if (now - r.Value > 5f) due.Add(r.Key);
            if (due.Count == 0) return;
            foreach (string name in due) { running.Remove(name); proven.Add(name); failed.Remove(name); }
            Write();
            State = proven.Count + " proven, " + held.Count + " left off";
        }
    }
}
