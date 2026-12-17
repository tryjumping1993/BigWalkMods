// Winter Walk: draws the floating ice island's clear ice (BWM/Glass; 2026-12-16, the user: "The ice should look like nearly perfect glass").
//
// The glass is drawn after everything else of the game's world, from a copy of the finished picture, so that the sea (which the game draws as a
// see-through thing) and falling snow are seen through it, bent. The order: the far sides' glints; a copy; the island's body; what stands
// on it as glints; another copy; then what stands on it. Each copy holds what is behind, the body through a spire too. While this runs the
// shader's plain pass, which the game would draw itself, is switched off in the glass's materials; far from the island, or if the renderer
// will not have us, it is on and nothing is copied. Nothing is sent.
// Tests: Off (the plain pass), State, Reach.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WinterWalk
{
    public class GlassView : MonoBehaviour
    {
        public GlassView(IntPtr ptr) : base(ptr) { }

        public static bool Off;
        public static string State = "no glass";
        public static float Reach = 1100f;      // (m from the camera to the nearest glass: beyond it, the plain pass)

        sealed class Piece { public MeshRenderer r; public Mesh mesh; public Material m; public Matrix4x4 at; public float x, y, z, size; public bool body, on; }
        static readonly List<Piece> pieces = new List<Piece>();
        static readonly List<Material> materials = new List<Material>();
        static readonly string[] Packs = { "IceIsland", "BlackIce", "FrozenFreight", "SnowballDrop" };
        static int generation = -1; static float nextLook, nextOn; static int looks;
        static bool drawing, plain = true;
        static RenderHooks.Hook hook;

        sealed class Copy { public int w, h; public RenderTexture t; }
        static readonly Dictionary<IntPtr, Copy> copies = new Dictionary<IntPtr, Copy>();
        static int Id(string s) => Shader.PropertyToID(s);
        static readonly int idScene = Id("_BwmScene"), idDepth = Id("_BwmSceneDepth"), idSize = Id("_BwmSceneSize"), idOn = Id("_BwmGlassOn"), idAmb = Id("_BwmGlassAmb"), idBef = Id("_BefColor");

        void Update()
        {
            using var diag = Diag.Time("glass");
            float now = Time.unscaledTime;
            if (generation != WalkRuntime.Generation || (pieces.Count > 0 && pieces[0].r == null)) { generation = WalkRuntime.Generation; Forget(); looks = 0; nextLook = 0f; }
            if (pieces.Count == 0 && now >= nextLook && looks < 40 && WalkRuntime.CanDiscover) { nextLook = now + 3f; looks++; if (Setup.Turn()) Find(); }
            Camera eye = Camera.main;
            bool want = !Off && pieces.Count > 0 && eye != null && (hook == null || hook.failed <= 3) && Nearest(eye.transform.position) < Reach;
            if (want && hook == null)
            {
                hook = new RenderHooks.Hook { name = "Winter Walk glass", when = RenderPassEvent.AfterRenderingTransparents, target = true, wanted = Wanted, run = Run };
                RenderHooks.Add(hook);
            }
            if (want && hook.pass == null) want = false;      // (the renderer would not have us)
            drawing = want;
            if (want && now >= nextOn) { nextOn = now + 0.5f; foreach (Piece p in pieces) p.on = p.r != null && p.r.enabled && p.r.gameObject.activeInHierarchy; }
            if (plain == want)      // (one or the other, never both)
            {
                plain = !want;
                foreach (Material m in materials) if (m != null) m.SetShaderPassEnabled("UniversalForwardOnly", plain);
                if (plain) { Shader.SetGlobalFloat(idOn, 0f); Drop(); }
            }
            if (pieces.Count > 0) State = pieces.Count + " pieces, " + (drawing ? "drawn " + hook.ran + " times, " + lastDrawn + " last" : "plain" + (Off ? " (off)" : "")) + (hook != null && hook.failed > 0 ? ", failed " + hook.failed : "");
        }

        static void Forget() { pieces.Clear(); materials.Clear(); plain = true; drawing = false; State = "no glass"; }
        static void Drop() { foreach (Copy c in copies.Values) if (c.t != null) { c.t.Release(); Destroy(c.t); } copies.Clear(); }

        static void Find()
        {
            foreach (var sdk in WalkRuntime.Roots())
            {
                Transform root = sdk != null ? sdk.transform.root : null;
                if (root == null || Array.IndexOf(Packs, root.name.Replace("(Clone)", "").Trim()) < 0) continue;
                foreach (Component c in root.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<MeshRenderer>(), true))
                {
                    MeshRenderer r = c != null ? c.TryCast<MeshRenderer>() : null; Material m = r != null ? r.sharedMaterial : null;
                    if (m == null || m.shader == null || m.shader.name != "BWM/Glass") continue;
                    MeshFilter f = r.GetComponent<MeshFilter>(); Mesh mesh = f != null ? f.sharedMesh : null;
                    if (mesh == null) continue;
                    Bounds b = r.bounds; Vector3 q = b.center, e = b.extents;
                    pieces.Add(new Piece { r = r, mesh = mesh, m = m, at = r.transform.localToWorldMatrix, x = q.x, y = q.y, z = q.z, size = (float)Math.Sqrt(e.x * e.x + e.y * e.y + e.z * e.z), body = m.GetFloat("_Body") > 0.5f, on = r.enabled && r.gameObject.activeInHierarchy });
                    bool had = false; foreach (Material o in materials) if (o.Pointer == m.Pointer) had = true;
                    if (!had) materials.Add(m);
                }
            }
            if (pieces.Count > 0) Plugin.L.LogInfo("Winter Walk: glass: " + pieces.Count + " pieces in " + materials.Count + " materials");
        }

        static float Nearest(Vector3 eye)
        {
            float best = float.MaxValue;
            foreach (Piece p in pieces) { float dx = p.x - eye.x, dy = p.y - eye.y, dz = p.z - eye.z, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz) - p.size; if (d < best) best = d; }
            return best;
        }

        static bool Wanted(Camera c) => drawing && c.cameraType == CameraType.Game && !c.orthographic && c.pixelWidth >= 320 && (c.targetTexture == null || c.pixelWidth >= 640);

        static readonly List<Piece> seen = new List<Piece>();
        static int lastDrawn;
        static void Run(CommandBuffer cmd, RenderHooks.Frame f)
        {
            Camera cam = f.camera; Transform t = cam.transform; Vector3 eye = t.position, ahead = t.forward;
            // what is in view (a cone round the picture's corners)
            double tan = Math.Tan(cam.fieldOfView * 0.5 * Math.PI / 180.0), corner = Math.Atan(tan * Math.Sqrt(1.0 + cam.aspect * (double)cam.aspect)), cos = Math.Cos(corner), sin = Math.Sin(corner);
            seen.Clear();
            foreach (Piece p in pieces)
            {
                if (!p.on || p.r == null) continue;
                double dx = p.x - eye.x, dy = p.y - eye.y, dz = p.z - eye.z, along = dx * ahead.x + dy * ahead.y + dz * ahead.z, off = Math.Sqrt(Math.Max(0.0, dx * dx + dy * dy + dz * dz - along * along));
                if (off * cos - along * sin < p.size) seen.Add(p);
            }
            lastDrawn = seen.Count;
            if (seen.Count == 0) return;
            Material copy = RenderHooks.MaterialOf("BwmExtraFrame");
            if (copy == null) { hook.failed = 99; return; }
            float scale = 1f; try { scale = UniversalRenderPipeline.asset.renderScale; } catch (Exception) { }
            int W = Math.Max(8, (int)(cam.pixelWidth * scale)), H = Math.Max(8, (int)(cam.pixelHeight * scale));
            if (!copies.TryGetValue(cam.Pointer, out Copy k)) { if (copies.Count > 3) Drop(); copies[cam.Pointer] = k = new Copy(); }
            if (k.t == null || k.w != W || k.h != H)
            {
                if (k.t != null) { k.t.Release(); Destroy(k.t); }
                k.w = W; k.h = H;
                k.t = new RenderTexture(W, H, 0, RenderTextureFormat.ARGBHalf) { name = "Bwm glass", useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                k.t.Create();
            }
            var into = new RenderTargetIdentifier(k.t);
            Color sky = RenderSettings.ambientSkyColor;
            cmd.SetGlobalFloat(idOn, 1f); cmd.SetGlobalVector(idAmb, new Vector4(sky.r, sky.g, sky.b, 1f)); cmd.SetGlobalVector(idSize, new Vector4(W, H, 1f / W, 1f / H));
            cmd.SetGlobalTexture(idDepth, f.depth);

            void Target() => cmd.SetRenderTarget(f.color, f.depthTarget);
            void Keep() { cmd.SetGlobalTexture(idBef, f.color); cmd.SetRenderTarget(into); RenderHooks.Draw(cmd, copy, 0); cmd.GenerateMips(into); cmd.SetGlobalTexture(idScene, into); Target(); }
            void All(bool body, int pass) { foreach (Piece p in seen) if (p.body == body) cmd.DrawMesh(p.mesh, p.at, p.m, 0, pass); }
            Target();
            All(true, 1); All(false, 1);
            Keep();
            All(true, 2);
            All(false, 3);
            Keep();
            All(false, 2);
        }
    }
}
