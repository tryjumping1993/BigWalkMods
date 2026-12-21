// Winter Walk: what stands round the player, as the graphics card's ray tracing needs it (2026-12-16; for BounceLight's hardware ray tracing).
//
// The card traces rays through an "acceleration structure": a list of things, each a mesh and where it is. Unity can keep one
// of everything by itself, but everything is half a million objects here, and its call to pick by distance was left out of
// the game. So the things are put in and taken out by hand: the packs' objects and the dressing's cells near the camera are
// looked through a few at a time (Budget ms a frame), and what is within Range and big enough to matter is in. What moves (vehicles)
// has its place told again every frame. Creatures and players are left out: their shapes are bent on the way to the screen.
// Each thing's number is its colour as light bounces off it, since a ray learns nothing else about what it meets.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace WinterWalk
{
    internal static class RayScene
    {
        public static float Range = 70f, Budget = 1.2f;
        public static string State = "";
        internal static RayTracingAccelerationStructure Scene;

        sealed class Thing { public Renderer r; public float x, y, z, hx, hy, hz; public uint colour; public bool moves, on, shifts, turns, refused; public int parts; }

        // (the friendly way to add a thing hands its list of parts through a wrapper that has lost it by the time it is read, so
        // the engine's own entry is called: every part solid, met at its nearest)
        struct Parts { public IntPtr begin; public int length; }      // (as the engine's ManagedSpanWrapper lies)
        static unsafe bool Add(Thing it)
        {
            int* parts = stackalloc int[it.parts];
            for (int i = 0; i < it.parts; i++) parts[i] = (int)(RayTracingSubMeshFlags.Enabled | RayTracingSubMeshFlags.ClosestHitOnly);
            var list = new Parts { begin = (IntPtr)parts, length = it.parts };
            return RayTracingAccelerationStructure.AddInstanceSubMeshFlagsArray_Injected(Scene.m_Ptr, it.r.m_CachedPtr, ref System.Runtime.CompilerServices.Unsafe.As<Parts, UnityEngine.Bindings.ManagedSpanWrapper>(ref list), false, false, 0xFFu, it.colour & 0xFFFFFFu) != 0;
        }

        // the packs' things, found once a build; each dressing cell's, found as it comes near
        static readonly List<Thing> things = new List<Thing>(), moving = new List<Thing>(), shifting = new List<Thing>();
        internal static bool Ready;      // the isle's things are in: rays have something to meet (not on the mainland, whose own things are never in it)
        static readonly Dictionary<IntPtr, List<Thing>> cells = new Dictionary<IntPtr, List<Thing>>();
        static readonly List<(Transform t, bool moves)> todo = new List<(Transform, bool)>();
        static readonly List<Transform> near = new List<Transform>();
        static int builds = -1, cursor, inside;
        static float nextCells;
        static bool asked, can;

        internal static bool Can
        {
            get
            {
                if (!asked) { asked = true; try { can = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Direct3D12 && SystemInfo.supportsRayTracing && SystemInfo.supportsInlineRayTracing; } catch (Exception) { can = false; } }
                return can;
            }
        }

        // why not, in a few words (the settings' row says it)
        internal static string Why => Can ? "" : SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D12 ? "needs Direct3D 12" : "not on this card";

        internal static void Drop()
        {
            if (Scene != null) { try { Scene.Release(); } catch (Exception) { } }
            Scene = null; things.Clear(); moving.Clear(); shifting.Clear(); cells.Clear(); todo.Clear(); builds = -1; cursor = inside = 0; Ready = false; State = "";
        }

        // how a thing looks to light that bounces off it, by what it is drawn with; 0: not in the scene at all
        static uint Colour(Material m)
        {
            if (m == null || m.renderQueue >= 2500 || m.shader == null) return 0;
            string s = m.shader.name;
            uint C(double r, double g, double b) => 1u | ((uint)(r * 255) << 16) | ((uint)(g * 255) << 8) | (uint)(b * 255);
            if (s == "BWM/Snow" || s == "BWM/SnowOverlay") return C(0.82, 0.86, 0.92);
            if (s == "BWM/Ice") return C(0.6, 0.74, 0.82);
            if (s == "BWM/SymbolBall") return C(0.82, 0.86, 0.92);
            if (s == "BWM/Fir") return C(0.36, 0.42, 0.4);
            if (s == "BWM/Snowy") return C(0.5, 0.42, 0.36);
            if (s == "BWM/Mine") return C(0.2, 0.2, 0.22);
            if (s == "BWM/Belt") return C(0.1, 0.12, 0.1);
            if (s == "BWM/Warehouse" || s == "BWM/Picture") return C(0.42, 0.38, 0.34);
            if (s.StartsWith("Better Lit", StringComparison.Ordinal) || s.StartsWith("househouse", StringComparison.Ordinal))
            {
                Color c = new Color(0.4f, 0.36f, 0.32f);
                if (m.HasProperty("_Tint")) { Color t = m.GetColor("_Tint"); if (t.r + t.g + t.b > 0.05f && t.r + t.g + t.b < 2.9f) c = t; }
                return C(Math.Min(0.9, Math.Max(0.02, c.r)), Math.Min(0.9, Math.Max(0.02, c.g)), Math.Min(0.9, Math.Max(0.02, c.b)));
            }
            return 0;
        }

        static Thing Look(Transform t, bool moves)
        {
            MeshRenderer r = t.GetComponent<MeshRenderer>();
            if (r == null || !r.enabled) return null;
            uint colour = Colour(r.sharedMaterial);
            if (colour == 0) return null;
            MeshFilter f = t.GetComponent<MeshFilter>();
            Mesh mesh = f != null ? f.sharedMesh : null;
            if (mesh == null || mesh.vertexCount < 3) return null;
            Bounds b = r.bounds; Vector3 c = b.center, e = b.extents;
            if (!(e.x < 5000f) || e.x + e.y + e.z < 0.12f) return null;
            int n = mesh.subMeshCount;
            return new Thing { r = r, x = c.x, y = c.y, z = c.z, hx = e.x, hy = e.y, hz = e.z, colour = colour, moves = moves, parts = Math.Min(n, 16) };
        }

        static bool Moves(string n) => n == "Mine Trips" || n == "Trains" || n == "Planes" || n.EndsWith(" Cabins", StringComparison.Ordinal) || n.EndsWith(" Chairs", StringComparison.Ordinal);

        // the ice island's puzzles' own moving things, each a thing by itself (in by distance, and followed while they are in)
        static bool Shifts(string n) => n.StartsWith("Freight Block ", StringComparison.Ordinal) || n.StartsWith("Plate ", StringComparison.Ordinal) || n.StartsWith("Drop Ball ", StringComparison.Ordinal) || n.StartsWith("Drop Bar ", StringComparison.Ordinal) || n == "Drop Slider" || n.StartsWith("Ice Figure ", StringComparison.Ordinal);

        internal static void Tick(Vector3 eye)
        {
            Ready = false;
            if (Scene == null)
            {
                var s = new RayTracingAccelerationStructure.Settings { managementMode = RayTracingAccelerationStructure.ManagementMode.Manual, rayTracingModeMask = RayTracingAccelerationStructure.RayTracingModeMask.Everything, layerMask = -1 };
                s.buildFlagsStaticGeometries = RayTracingAccelerationStructureBuildFlags.PreferFastTrace; s.buildFlagsDynamicGeometries = RayTracingAccelerationStructureBuildFlags.PreferFastBuild; s.enableCompaction = true;
                Scene = new RayTracingAccelerationStructure(s);
            }
            long until = System.Diagnostics.Stopwatch.GetTimestamp() + (long)(Budget * System.Diagnostics.Stopwatch.Frequency / 1000.0);
            bool Time() => System.Diagnostics.Stopwatch.GetTimestamp() < until;
            if (builds != StartFade.Builds)      // (the packs were built anew: their objects are others)
            {
                var roots = WalkRuntime.Roots();
                if (roots.Length == 0) return;
                Scene.ClearInstances(); things.Clear(); moving.Clear(); shifting.Clear(); cells.Clear(); todo.Clear(); cursor = inside = 0; builds = StartFade.Builds;
                foreach (var root in roots) if (root != null) todo.Add((root.transform, false));
            }
            while (todo.Count > 0 && Time())
            {
                var (t, moves) = todo[todo.Count - 1]; todo.RemoveAt(todo.Count - 1);
                if (t == null || !t.gameObject.activeSelf) continue;
                Thing it = Look(t, moves);
                if (it != null) { things.Add(it); if (moves) moving.Add(it); else if (Shifts(t.name)) { it.shifts = true; it.turns = !t.name.StartsWith("Plate ", StringComparison.Ordinal); shifting.Add(it); } }
                moves |= Moves(t.name);
                for (int i = t.childCount - 1; i >= 0; i--) todo.Add((t.GetChild(i), moves));
            }
            // the dressing's cells in reach
            float now = UnityEngine.Time.unscaledTime;
            if (now > nextCells)
            {
                nextCells = now + 0.7f; near.Clear(); Dresser.CellsNear(eye.x, eye.z, Range, near);
                foreach (Transform cell in near)
                {
                    if (cells.ContainsKey(cell.Pointer)) continue;
                    if (!Time()) { nextCells = 0f; break; }
                    var of = new List<Thing>(); cells[cell.Pointer] = of;
                    for (int i = 0; i < cell.childCount; i++) Copy(cell.GetChild(i), of, 0);
                    foreach (Thing x in of) things.Add(x);
                }
            }
            // in and out by distance, a share of them a frame
            int look = Math.Min(things.Count, 1500), changes = 0;
            for (int k = 0; k < look && changes < 60 && Time(); k++)
            {
                cursor = (cursor + 1) % things.Count; Thing it = things[cursor];
                if (it.refused) continue;
                float dx = Math.Max(0f, Math.Abs(eye.x - it.x) - it.hx), dy = Math.Max(0f, Math.Abs(eye.y - it.y) - it.hy), dz = Math.Max(0f, Math.Abs(eye.z - it.z) - it.hz), d = dx * dx + dy * dy + dz * dz, size = it.hx + it.hy + it.hz;
                float reach = Math.Min(Range, 12f + size * 40f) * (it.on ? 1.15f : 1f);
                bool want = it.moves || d < reach * reach;
                if (want && it.shifts && it.r != null && !it.r.gameObject.activeInHierarchy) want = false;      // (a ball that is put away)
                if (want == it.on) continue;
                if (it.r == null) { it.on = false; continue; }
                changes++;
                if (want) { if (Add(it)) { it.on = true; inside++; } else it.refused = true; }
                else { Scene.RemoveInstance(it.r); it.on = false; inside--; }
            }
            foreach (Thing it in moving) if (it.on && it.r != null) Scene.UpdateInstanceTransform(it.r);
            foreach (Thing it in shifting)
            {
                if (!it.on || it.r == null) continue;
                Vector3 p = it.r.transform.position; float mx = p.x - it.x, my = p.y - it.y, mz = p.z - it.z;
                it.x = p.x; it.y = p.y; it.z = p.z;
                if (it.turns || mx * mx + my * my + mz * mz > 1e-8f) Scene.UpdateInstanceTransform(it.r);
            }
            Ready = todo.Count == 0 && inside > moving.Count && (eye.y > 450f || (eye.x > Dresser.X0 - 50f && eye.x < Dresser.X1 + 50f && eye.z > Dresser.Z0 - 50f && eye.z < Dresser.Z1 + 50f));
            State = inside + " things in the rays' scene of " + things.Count + " known" + (todo.Count > 0 ? ", still looking" : "");
        }

        static void Copy(Transform t, List<Thing> of, int deep)
        {
            if (!t.gameObject.activeSelf) return;
            string n = t.name;
            if (deep > 0 && (n == "Far" || n.Contains("LOD1") || n.Contains("LOD2") || n.Contains("LOD3"))) return;      // (the nearest look only: the rays start from what is on the screen)
            Thing it = Look(t, false);
            if (it != null) of.Add(it);
            if (deep < 4) for (int i = 0; i < t.childCount; i++) Copy(t.GetChild(i), of, deep + 1);
        }
    }
}
