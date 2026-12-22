// Winter Walk: what travels with the player (2026-12-16, for ExtraFrames).
//
// A made frame moves the last picture to where the world lies in the view of this moment. Our shaders write no motion of
// their own, so whatever keeps its place before the eyes (the mitts, a thing in the hand, the cabin or cockpit one sits in)
// was moved with the world: a held hookshot slid aside in every made frame of a turn, and a plane's panel would have hung half a
// metre behind. But nothing needs guessing there: by the time a made frame is drawn the game has put all of it in its new place. So
// each such thing is a box, where it was as the picture was kept and where it is now; a point of the picture inside a box goes
// with that box. The nearest vehicles are boxes too, so a train going by is where it is and not where it was.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WinterWalk
{
    internal static class Travellers
    {
        internal const int Most = 24;
        internal static bool Off;                // live, for tests
        internal static string State => boxes.Count + " boxes, " + kept + " in the kept picture";
        internal static float VehicleNear = 60f;

        sealed class Box
        {
            public Transform t, end;             // a thing, or a limb from t to end
            public Vector3 c, e;                 // its middle and half its size, in its own frame
            public Matrix4x4 inverse;            // the world to the box, as the picture was kept
            public bool live;
            public Matrix4x4 Now()
            {
                if (end == null) return t.localToWorldMatrix * Matrix4x4.TRS(c, Quaternion.identity, e);
                Vector3 a = t.position, d = end.position - a; float l = d.magnitude;
                if (l < 0.02f) return Matrix4x4.TRS(a, Quaternion.identity, new Vector3(0.08f, 0.08f, 0.08f));
                return Matrix4x4.TRS(a + d * 0.5f, Quaternion.LookRotation(d), new Vector3(0.1f, 0.1f, l * 0.5f + 0.06f));
            }
        }
        static readonly List<Box> boxes = new List<Box>();
        static readonly Box[] inPicture = new Box[Most];
        static int kept;
        static float nextLook;
        static readonly Dictionary<IntPtr, Bounds> sizes = new Dictionary<IntPtr, Bounds>();
        static readonly string[] Groups = { "Mine Trips", "Trains", "Planes", "Gondola Cabins", "Ski Lift Chairs", "Summit Lift Chairs" };
        // (the game's own kind of array, made once: a Vector4[] handed to the game is copied into a new one of these at every call, twice a frame)
        static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector4> was, goes;
        static readonly int idWas = Shader.PropertyToID("_BefBox"), idGoes = Shader.PropertyToID("_BefGoes"), idCount = Shader.PropertyToID("_BefBoxes");
        static int generation = -1;

        // which things are near: twice a second
        static void Look(Vector3 eye)
        {
            boxes.Clear();
            if (generation != WalkRuntime.Generation) { generation = WalkRuntime.Generation; sizes.Clear(); }
            Mirror.NetworkIdentity id = Mirror.NetworkClient.localPlayer;
            PlayerCharacter pc = id != null ? id.GetComponent<PlayerCharacter>() : null;
            if (pc != null)
            {
                Prop held = pc.hands != null ? pc.hands.heldProp : null;
                if (held != null && held.kernal != null) Parts(held.kernal.transform, 8);
                Transform body = pc.kernal;
                if (body != null)
                {
                    Parts(body, 18);
                    foreach (Component c in body.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<LimbSpline>(), false))
                    {
                        LimbSpline l = c != null ? c.TryCast<LimbSpline>() : null;
                        if (l == null || boxes.Count >= 22 || l.name.IndexOf("local", StringComparison.Ordinal) < 0 || l.startTransform == null || l.endTransform == null) continue;
                        boxes.Add(new Box { t = l.startTransform, end = l.endTransform });
                    }
                }
            }
            Transform mount = DinoDriver.Mount;
            if (mount != null) boxes.Add(new Box { t = mount, c = new Vector3(0f, 2.9f, 0.5f), e = new Vector3(1.8f, 2.6f, 6f) });
            // the nearest vehicles, one's own first
            var near = new List<(float d, Transform t)>();
            foreach (string g in Groups)
            {
                GameObject root = WalkRuntime.Find(g);
                if (root == null) continue;
                Transform r = root.transform;
                for (int i = 0, n = r.childCount; i < n; i++)
                {
                    Transform t = r.GetChild(i);
                    if (g == "Planes") { t = t.Find("Model"); if (t == null) continue; }
                    float d = (t.position - eye).sqrMagnitude;
                    if (d < VehicleNear * VehicleNear && t.gameObject.activeInHierarchy) near.Add((d, t));
                }
            }
            near.Sort((a, b) => a.d.CompareTo(b.d));
            for (int i = 0; i < near.Count && boxes.Count < Most; i++)
            {
                Bounds b = SizeOf(near[i].t);
                if (b.extents.x > 0.05f) boxes.Add(new Box { t = near[i].t, c = b.center, e = b.extents });
            }
        }

        static void Parts(Transform root, int upTo)
        {
            foreach (Component c in root.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<MeshRenderer>(), false))
            {
                if (boxes.Count >= upTo) return;
                MeshRenderer r = c != null ? c.TryCast<MeshRenderer>() : null;
                if (r == null || !r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
                Transform t = r.transform;
                if (t.name.StartsWith("BWM", StringComparison.Ordinal) || t.name.IndexOf("LOD1", StringComparison.Ordinal) >= 0 || t.GetComponent<LimbSpline>() != null) continue;
                MeshFilter f = t.GetComponent<MeshFilter>(); Mesh m = f != null ? f.sharedMesh : null;
                if (m == null) continue;
                bool seen = false; foreach (Box o in boxes) if (o.t != null && o.t.Pointer == t.Pointer) seen = true;
                if (seen) continue;
                Bounds b = m.bounds; Vector3 w = r.bounds.extents;
                if (!(w.x + w.y + w.z < 4f)) continue;
                Vector3 s = t.lossyScale; float g = 0.03f;
                boxes.Add(new Box { t = t, c = b.center, e = b.extents + new Vector3(g / Math.Max(Math.Abs(s.x), 0.01f), g / Math.Max(Math.Abs(s.y), 0.01f), g / Math.Max(Math.Abs(s.z), 0.01f)) });
            }
        }

        static Bounds SizeOf(Transform v)
        {
            if (sizes.TryGetValue(v.Pointer, out Bounds known)) return known;
            float x0 = 1e9f, y0 = 1e9f, z0 = 1e9f, x1 = -1e9f, y1 = -1e9f, z1 = -1e9f;
            Matrix4x4 to = v.worldToLocalMatrix;
            foreach (Component c in v.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<MeshRenderer>(), true))
            {
                MeshFilter f = c != null ? c.GetComponent<MeshFilter>() : null; Mesh m = f != null ? f.sharedMesh : null;
                if (m == null) continue;
                Matrix4x4 k = to * c.transform.localToWorldMatrix; Bounds b = m.bounds; Vector3 a = b.min, z = b.max;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = k.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? a.x : z.x, (i & 2) == 0 ? a.y : z.y, (i & 4) == 0 ? a.z : z.z));
                    x0 = Math.Min(x0, p.x); y0 = Math.Min(y0, p.y); z0 = Math.Min(z0, p.z); x1 = Math.Max(x1, p.x); y1 = Math.Max(y1, p.y); z1 = Math.Max(z1, p.z);
                }
            }
            Bounds size = x1 < x0 || x1 - x0 > 40f || z1 - z0 > 40f ? new Bounds(Vector3.zero, Vector3.zero)
                : new Bounds(new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f + 0.02f, (z0 + z1) / 2f), new Vector3(x1 - x0 + 0.04f, y1 - y0, z1 - z0 + 0.04f));      // (its foot a little up: not the ground it stands on)
            sizes[v.Pointer] = size;
            return size;
        }

        // (Matrix4x4.determinant is not in the game)
        static float Size(Matrix4x4 m) => m.m00 * (m.m11 * m.m22 - m.m12 * m.m21) - m.m01 * (m.m10 * m.m22 - m.m12 * m.m20) + m.m02 * (m.m10 * m.m21 - m.m11 * m.m20);

        static void Rows(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector4> into, int k, Matrix4x4 m)
        {
            into[k * 3] = new Vector4(m.m00, m.m01, m.m02, m.m03); into[k * 3 + 1] = new Vector4(m.m10, m.m11, m.m12, m.m13); into[k * 3 + 2] = new Vector4(m.m20, m.m21, m.m22, m.m23);
        }

        // a picture is being kept: where each thing is in it
        internal static void Keep(Vector3 eye)
        {
            kept = 0;
            if (!Off)
            {
                try
                {
                    if (was == null) { was = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector4>(Most * 3); goes = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector4>(Most * 3); }
                    if (Time.unscaledTime > nextLook) { nextLook = Time.unscaledTime + 0.5f; Look(eye); }
                    foreach (Box b in boxes)
                    {
                        if (kept >= Most) break;
                        if (b.t == null) continue;
                        Matrix4x4 now = b.Now();
                        if (!(Math.Abs(Size(now)) > 1e-12f)) continue;
                        b.inverse = now.inverse; Rows(was, kept, b.inverse); inPicture[kept++] = b;
                    }
                    if (kept > 0) Shader.SetGlobalVectorArray(idWas, was);
                }
                catch (Exception e) { kept = 0; WalkRuntime.Warn("extra frames: what travels with the player", e); }
            }
            Shader.SetGlobalFloat(idCount, kept);
        }

        // a frame is being made from it: where each has gone since
        internal static int Go()
        {
            if (kept == 0 || goes == null) return 0;
            for (int i = 0; i < kept; i++)
            {
                Box b = inPicture[i];
                Rows(goes, i, b.t != null ? b.Now() * b.inverse : Matrix4x4.identity);
            }
            Shader.SetGlobalVectorArray(idGoes, goes);
            return kept;
        }
    }
}
