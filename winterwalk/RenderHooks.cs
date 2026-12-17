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
            public RenderTargetIdentifier color, depth, albedo, normals, motion, depthTarget;
            public bool hasMotion;
        }

        internal sealed class Hook
        {
            public string name;
            public RenderPassEvent when;
            public bool gbuffer, motion;                  // what it reads besides the picture and the depth
            public bool target;                           // it draws things of the world: it needs the depth to draw against, the sun's shadows and the rest
            public Func<Camera, bool> wanted;             // asked for each camera, each frame
            public Action<CommandBuffer, Frame> run;
            internal CapturePass pass;
            internal Frame frame = new Frame();
            internal TextureHandle color, depth, albedo, normals, motionColor, depthTarget;
            internal Il2CppSystem.Object keep;            // (the function handed to the graph: kept, or it is collected while the graph holds it)
            internal BaseRenderFunc<CapturePass.UnsafePassData, UnsafeGraphContext> func;
            internal ProfilingSampler sampler;
            public int ran, failed;
        }

        static readonly List<Hook> hooks = new List<Hook>();
        static bool patched, broken;
        public static string State = "not used";
        static int told;
        public static bool Trace;        // set it before either option is switched on
        static void Step(string s) { if (Trace && told < 60) { told++; Plugin.L.LogInfo("Winter Walk: renderer: " + s); } }      // (the first frames' steps, written through at once: a fault in here takes the game with it)

        internal static void Add(Hook h)
        {
            if (broken) return;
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
                hooks.Add(h);
                State = hooks.Count + " passes of ours";
            }
            catch (Exception e) { broken = true; State = "broken: " + e.GetType().Name + ": " + e.Message; Plugin.L.LogWarning("Winter Walk: cannot get into the renderer: " + e); }
        }

        // a camera is about to be drawn
        static void Begins(ScriptableRenderContext context, Camera camera)
        {
            if (broken || camera == null) return;
            try
            {
                Step("camera " + camera.name);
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
                UniversalResourceData res = frameData.Get<UniversalResourceData>(); Step("resources");
                h.color = res.activeColorTexture; h.depth = res.cameraDepthTexture;
                CapturePass.UnsafePassData passData;
                IUnsafeRenderGraphBuilder builder = renderGraph.AddUnsafePass<CapturePass.UnsafePassData>(h.name, out passData, h.sampler, "", 0); Step("pass added");
                IBaseRenderGraphBuilder b = builder.Cast<IBaseRenderGraphBuilder>();
                b.AllowPassCulling(false);
                b.AllowGlobalStateModification(true);
                b.UseTexture(ref h.color, AccessFlags.ReadWrite);
                b.UseTexture(ref h.depth, AccessFlags.Read); Step("textures");
                if (h.gbuffer)
                {
                    var g = res._gBuffer; Step("gbuffer of " + (g != null ? g.Length : -1));
                    h.albedo = At(g, 0); h.normals = At(g, 2); Step("gbuffer " + h.albedo.handle.m_Value.ToString("X") + " " + h.normals.handle.m_Value.ToString("X"));
                    b.UseTexture(ref h.albedo, AccessFlags.Read); b.UseTexture(ref h.normals, AccessFlags.Read);
                }
                if (h.target) { h.depthTarget = res.activeDepthTexture; b.UseTexture(ref h.depthTarget, AccessFlags.ReadWrite); b.UseAllGlobalTextures(true); Step("depth to draw against"); }
                h.frame.hasMotion = false;
                if (h.motion)
                {
                    h.motionColor = res.motionVectorColor;
                    if (h.motionColor.IsValid()) { b.UseTexture(ref h.motionColor, AccessFlags.Read); h.frame.hasMotion = true; }
                }
                Step("gbuffer"); builder.SetRenderFunc(h.func); Step("function set");
                builder.Cast<Il2CppSystem.IDisposable>().Dispose(); Step("recorded");
            }
            catch (Exception e) { h.failed++; State = h.name + " failed: " + e.GetType().Name + ": " + e.Message; Plugin.L.LogWarning("Winter Walk: " + h.name + " could not be recorded: " + e); }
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
                CommandBuffer cmd = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
                h.frame.color = h.color; h.frame.depth = h.depth;
                if (h.gbuffer) { h.frame.albedo = h.albedo; h.frame.normals = h.normals; }
                if (h.target) h.frame.depthTarget = h.depthTarget;
                if (h.frame.hasMotion) h.frame.motion = h.motionColor;
                Step("drawing"); h.run(cmd, h.frame); h.ran++; Step("drawn");
            }
            catch (Exception e) { h.failed++; State = h.name + " failed as it ran: " + e.GetType().Name + ": " + e.Message; Plugin.L.LogWarning("Winter Walk: " + h.name + " failed: " + e); }
        }

        internal static void Draw(CommandBuffer cmd, Material m, int pass) => cmd.DrawProcedural(Matrix4x4.identity, m, pass, MeshTopology.Triangles, 3, 1);

        // ---- the shaders ----
        static AssetBundle bundle;
        static bool looked;
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        public static bool TestReload;      // (a new WinterWalk.graphics has been put beside the plugin: take it up)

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
                    if (!File.Exists(path)) { Plugin.L.LogWarning("Winter Walk: no WinterWalk.graphics beside the plugin: no bounced light or extra frames"); return null; }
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
            bundle = null; looked = false;
            foreach (Hook h in hooks) h.failed = 0;
        }
    }
}
