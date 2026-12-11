// Renders a built puzzle inside the SDK's reference map to PNG files, so a build can be looked at without
// starting the game. The SDK's parts show as the game's own models. A preview never fails a build.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Bwm
{
    public static class Preview
    {
        public static void Render(GameObject root, string name, string outDir, float radius)
        {
            var temp = new List<UnityEngine.Object>();
            try
            {
                Type previews = Sdk.T("GamePreviews");
                FieldInfo next = previews.GetField("nextTick", Sdk.Any);
                if (next != null) next.SetValue(null, 0.0);
                Sdk.Call(previews, null, "Tick");      // the game's models, standing in for the SDK's marker objects

                var lightGo = new GameObject("BwmPreviewLight") { hideFlags = HideFlags.HideAndDontSave };
                temp.Add(lightGo);
                Light light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.2f;
                lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

                var camGo = new GameObject("BwmPreviewCamera") { hideFlags = HideFlags.HideAndDontSave };
                temp.Add(camGo);
                Camera cam = camGo.AddComponent<Camera>();
                cam.fieldOfView = 55f;
                cam.nearClipPlane = 0.2f;
                cam.farClipPlane = 3000f;
                cam.clearFlags = CameraClearFlags.Skybox;

                Vector3 c = root.transform.position + Vector3.up;
                float r = Mathf.Max(radius, 6f);
                Quaternion q = root.transform.rotation;
                var shots = new (string tag, Vector3 offset)[]
                {
                    ("front", q * new Vector3(0f, r * 0.45f, -r * 1.3f)),
                    ("side", q * new Vector3(r * 1.3f, r * 0.6f, -r * 0.7f)),
                    ("top", new Vector3(0.01f, r * 2.2f, -0.01f)),
                    ("wide", q * new Vector3(-r * 4f, r * 3f, -r * 5f)),
                };
                Directory.CreateDirectory(outDir);
                foreach (var shot in shots)
                {
                    camGo.transform.position = c + shot.offset;
                    camGo.transform.LookAt(c);
                    var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
                    temp.Add(rt);
                    if (GraphicsSettings.currentRenderPipeline != null)
                        RenderPipeline.SubmitRenderRequest(cam, new UniversalRenderPipeline.SingleCameraRequest { destination = rt });
                    else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
                    RenderTexture.active = rt;
                    var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                    temp.Add(tex);
                    tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    string file = Path.Combine(outDir, name + "-" + shot.tag + ".png");
                    File.WriteAllBytes(file, tex.EncodeToPNG());
                    Debug.Log("[BWM] Preview: " + file);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BWM] Preview skipped: " + Sdk.Unwrap(e));
            }
            finally
            {
                foreach (UnityEngine.Object o in temp) if (o != null) UnityEngine.Object.DestroyImmediate(o);
            }
        }

        // Close-ups of one model (a creature, a vehicle) from five sides, framed on its renderers' bounds, into
        // previews\<name>-close-<view>.png. Only when the environment variable BWM_CLOSEUPS is set (a puzzle's build calls
        // it for what it wants looked at), so ordinary builds are not slowed.
        // the same, with the object lifted high over everything round it first (a vehicle parked in a tunnel or a station)
        public static void CloseUpsAloft(GameObject target, string name, float lift = 400f)
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BWM_CLOSEUPS")) || target == null) return;
            Vector3 was = target.transform.position;
            target.transform.position = was + Vector3.up * lift;
            try { CloseUps(target, name); } finally { target.transform.position = was; }
        }

        public static void CloseUps(GameObject target, string name)
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BWM_CLOSEUPS")) || target == null) return;
            var temp = new List<UnityEngine.Object>();
            try
            {
                var bounds = new Bounds(target.transform.position, Vector3.zero); bool any = false;
                foreach (Renderer rr in target.GetComponentsInChildren<Renderer>())
                {
                    Bounds bb = rr is SkinnedMeshRenderer smr && smr.sharedMesh != null ? TransformBounds(smr.rootBone != null ? smr.rootBone : smr.transform, smr.sharedMesh.bounds) : rr.bounds;
                    if (!any) { bounds = bb; any = true; } else bounds.Encapsulate(bb);
                }
                var lightGo = new GameObject("BwmCloseLight") { hideFlags = HideFlags.HideAndDontSave }; temp.Add(lightGo);
                Light light = lightGo.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.25f;
                lightGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
                var camGo = new GameObject("BwmCloseCamera") { hideFlags = HideFlags.HideAndDontSave }; temp.Add(camGo);
                Camera cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 35f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 2000f; cam.clearFlags = CameraClearFlags.Skybox;
                Vector3 c = bounds.center; float r = bounds.extents.magnitude;
                float dist = r / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.62f;      // (the bounding sphere is generous: closer, the model fills the frame)
                Quaternion q = Quaternion.Euler(0f, target.transform.eulerAngles.y, 0f);
                var shots = new (string tag, Vector3 dir)[]
                {
                    ("side", q * new Vector3(1f, 0.25f, 0.05f)),
                    ("front", q * new Vector3(0.55f, 0.3f, 1f)),
                    ("back", q * new Vector3(-0.6f, 0.45f, -1f)),
                    ("head", q * new Vector3(0.7f, 0.15f, 1f)),
                    ("top", q * new Vector3(0.15f, 1f, -0.25f)),
                };
                Directory.CreateDirectory(OutDir);
                foreach (var shot in shots)
                {
                    Vector3 aim = c; float d = dist;
                    if (shot.tag == "head")
                    {
                        Transform head = Deep(target.transform, "Skull") ?? Deep(target.transform, "Head");
                        if (head == null) continue;
                        aim = head.position; d = Mathf.Max(1.6f, r * 0.45f);
                    }
                    camGo.transform.position = aim + shot.dir.normalized * d;
                    camGo.transform.LookAt(aim);
                    var rt = new RenderTexture(1280, 800, 24, RenderTextureFormat.ARGB32); temp.Add(rt);
                    if (GraphicsSettings.currentRenderPipeline != null)
                        RenderPipeline.SubmitRenderRequest(cam, new UniversalRenderPipeline.SingleCameraRequest { destination = rt });
                    else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
                    RenderTexture.active = rt;
                    var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); temp.Add(tex);
                    tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
                    RenderTexture.active = null;
                    string file = Path.Combine(OutDir, name + "-close-" + shot.tag + ".png");
                    File.WriteAllBytes(file, tex.EncodeToPNG());
                    Debug.Log("[BWM] Close-up: " + file);
                }
            }
            catch (Exception e) { Debug.LogWarning("[BWM] Close-ups skipped: " + Sdk.Unwrap(e)); }
            finally { foreach (UnityEngine.Object o in temp) if (o != null) UnityEngine.Object.DestroyImmediate(o); }
        }

        // One picture from 'from' looking at 'at' into previews\<file>.png, with the sun and, if given, a warm point light
        // (a room's lamp: the inside of a house). Only with BWM_CLOSEUPS set, as CloseUps.
        public static void Shot(string file, Vector3 from, Vector3 at, float fov = 60f, Vector3? lamp = null)
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BWM_CLOSEUPS"))) return;
            var temp = new List<UnityEngine.Object>();
            try
            {
                var lightGo = new GameObject("BwmShotLight") { hideFlags = HideFlags.HideAndDontSave }; temp.Add(lightGo);
                Light light = lightGo.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.25f;
                lightGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
                if (lamp.HasValue)
                {
                    var lampGo = new GameObject("BwmShotLamp") { hideFlags = HideFlags.HideAndDontSave }; temp.Add(lampGo);
                    Light point = lampGo.AddComponent<Light>(); point.type = LightType.Point; point.range = 7f; point.intensity = 2.2f; point.color = new Color(1f, 0.8f, 0.55f);
                    lampGo.transform.position = lamp.Value;
                }
                var camGo = new GameObject("BwmShotCamera") { hideFlags = HideFlags.HideAndDontSave }; temp.Add(camGo);
                Camera cam = camGo.AddComponent<Camera>(); cam.fieldOfView = fov; cam.nearClipPlane = 0.03f; cam.farClipPlane = 2000f; cam.clearFlags = CameraClearFlags.Skybox;
                camGo.transform.position = from;
                camGo.transform.LookAt(at);
                var rt = new RenderTexture(1280, 800, 24, RenderTextureFormat.ARGB32); temp.Add(rt);
                if (GraphicsSettings.currentRenderPipeline != null)
                    RenderPipeline.SubmitRenderRequest(cam, new UniversalRenderPipeline.SingleCameraRequest { destination = rt });
                else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); temp.Add(tex);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
                RenderTexture.active = null;
                Directory.CreateDirectory(OutDir);
                string path = Path.Combine(OutDir, file + ".png");
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Debug.Log("[BWM] Shot: " + path);
            }
            catch (Exception e) { Debug.LogWarning("[BWM] Shot skipped: " + Sdk.Unwrap(e)); }
            finally { foreach (UnityEngine.Object o in temp) if (o != null) UnityEngine.Object.DestroyImmediate(o); }
        }

        static string OutDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "previews"));

        static Transform Deep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++) { Transform f = Deep(t.GetChild(i), name); if (f != null) return f; }
            return null;
        }

        static Bounds TransformBounds(Transform t, Bounds local)
        {
            Vector3 c = local.center, e = local.extents;
            var b = new Bounds(t.TransformPoint(c), Vector3.zero);
            for (int i = 0; i < 8; i++) b.Encapsulate(t.TransformPoint(c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z)));
            return b;
        }
    }
}
