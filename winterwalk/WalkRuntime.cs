using System;
using System.Collections.Generic;
using System.Diagnostics;
using HarmonyLib;
using UnityEngine;

namespace WinterWalk
{
    // The SDK listener only publishes a counter. All scene access stays on Unity's thread.
    internal static class WalkRuntime
    {
        internal enum Phase { Outside, WaitingForPacks, SettingUp, Ready, Degraded }
        internal static Phase Stage { get; private set; }
        internal static int Generation { get; private set; }
        static int builds;
        static IntPtr player;
        static float since;
        static BigPuzzleSDK.PuzzleSDK[] roots;
        static readonly Dictionary<string, GameObject> objects = new();
        static readonly Dictionary<string, float> warnings = new();

        internal static void Warn(string where, Exception e)
        {
            float t = Time.unscaledTime;
            if (warnings.TryGetValue(where, out float until) && t < until) return;
            warnings[where] = t + 30f;
            Diag.Warn(where + ": " + e.GetType().Name + " " + e.Message);
        }

        internal static void Tick(IntPtr current, float now)
        {
            int count = StartFade.Builds;
            if (player == current && builds == count) return;
            bool changed = player != current;
            bool loaded = count != builds;
            player = current;
            builds = count;
            Generation++;
            since = now;
            roots = null;
            objects.Clear();
            Driven.Reset();
            GearItems.Reset();
            Stage = current == IntPtr.Zero ? Phase.Outside :
                loaded ? Phase.SettingUp : Phase.WaitingForPacks;
            Diag.Event("walk generation " + Generation + " " + Stage + (changed ? " (player changed)" : " (packs loaded)"));
        }

        internal static bool CanDiscover => Stage == Phase.SettingUp || Stage == Phase.Ready ||
            Stage == Phase.Degraded || (Stage == Phase.WaitingForPacks && Time.unscaledTime - since > 8f);

        internal static void Finish(bool complete)
        {
            Stage = complete ? Phase.Ready : Phase.Degraded;
            Diag.Event("walk generation " + Generation + " " + Stage);
        }

        internal static BigPuzzleSDK.PuzzleSDK[] Roots()
        {
            if (!CanDiscover) return Array.Empty<BigPuzzleSDK.PuzzleSDK>();
            if (roots != null && builds == StartFade.Builds)
            {
                bool ok = true;
                foreach (var r in roots) if (r == null) { ok = false; break; }
                if (ok) return roots;
            }
            using var timer = Diag.Time("pack discovery");
            var result = new List<BigPuzzleSDK.PuzzleSDK>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<BigPuzzleSDK.PuzzleSDK>())
                if (r != null) result.Add(r);
            var found = result.ToArray();
            if (found.Length > 0 && Stage != Phase.WaitingForPacks && Stage != Phase.Outside &&
                builds == StartFade.Builds) roots = found;
            return found;
        }

        // Only for uniquely named objects in loaded packs. Missing objects may appear later.
        // A direct child of a pack's root, switched on or off (Transform.Find sees both; GameObject.Find and Find below only
        // what is switched on). Several drivers found the island's pack through its particle snowfall ("Snowfall"), which is
        // switched off while the simulated snow runs (SnowFall, 2026-12-13): they find their pieces here instead.
        static readonly Dictionary<string, Transform> packChildren = new Dictionary<string, Transform>();
        internal static Transform PackChild(string name)
        {
            if (packChildren.TryGetValue(name, out var t) && t != null) return t;
            foreach (var sdk in Roots())
            {
                var root = sdk != null ? sdk.transform.root : null;
                var child = root != null ? root.Find(name) : null;
                if (child != null) { packChildren[name] = child; return child; }
            }
            return null;
        }

        internal static GameObject Find(string name)
        {
            if (objects.TryGetValue(name, out var go) && go != null && go.activeInHierarchy) return go;
            // The store and vehicle groups are direct children. A global scan on this
            // island visits tens of thousands of scenery objects for every lookup.
            if (CanDiscover && !name.Contains("/"))
            {
                foreach (var sdk in Roots())
                {
                    var root = sdk.transform.root;
                    if (root == null) continue;
                    var child = root.name == name ? root : root.Find(name);
                    if (child == null || !child.gameObject.activeInHierarchy) continue;
                    objects[name] = child.gameObject;
                    return objects[name];
                }
            }
            go = GameObject.Find(name);
            if (go != null) objects[name] = go;
            return go;
        }
    }

    // Optional profiling of two synchronous SDK calls. No changes to order or ticket allocation.
    internal static class PackTrace
    {
        static string pack;
        internal static void Apply()
        {
            try
            {
                var h = new Harmony("bwm.winterwalk.packtrace");
                foreach (var pair in new[] { ("BigPuzzleSDK.PuzzleLibrary", "OpenBundle"), ("BigPuzzleSDK.BundleAccess", "LoadPrefab") })
                {
                    var method = AccessTools.Method(AccessTools.TypeByName(pair.Item1), pair.Item2);
                    if (method == null) throw new MissingMethodException(pair.Item1, pair.Item2);
                    h.Patch(method, prefix: new HarmonyMethod(typeof(PackTrace), pair.Item2 == "OpenBundle" ? nameof(Open) : nameof(Begin)),
                        postfix: new HarmonyMethod(typeof(PackTrace), nameof(End)));
                }
            }
            catch (Exception e) { Diag.Warn("SDK pack timings unavailable: " + e.Message); }
        }

        static void Open(BigPuzzleSDK.PuzzlePack __0, out long __state)
        {
            pack = __0?.fileName;
            Begin(out __state);
        }
        static void Begin(out long __state) => __state = Stopwatch.GetTimestamp();
        static void End(System.Reflection.MethodBase __originalMethod, long __state)
        {
            double ms = Diag.Ms(Stopwatch.GetTimestamp() - __state);
            Diag.Event("[pack] " + pack + " " + __originalMethod.Name + " " + ms.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + " ms");
        }
    }
}
