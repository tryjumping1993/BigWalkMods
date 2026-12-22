// Winter Walk's set dressing: trees a fire has burnt, and trees the monster has trodden down (DinoDriver.Monster.cs).
//
// Fire(x, z, radius, at, now, flatten) takes every tree, bush and log of the dressing within the radius ("fir:" and
// "tree:" kinds; rocks do not burn). Burnt, a tree stands alight (MonsterFire draws the flames, FlameSeconds, starting
// later the further from the fire's middle), is charred CharAfter seconds in (its copy is switched off, and for a tree of
// 3 m or more a copy of the Dinosaurs pack's "Burnt Tree" stands in its place), and grows back RegrowSeconds after the
// fire. Trodden down ('flatten'), it is simply gone until it grows back. Times are the network clock's, so every PC, given
// the same fires, shows the same trees at the same moments; a fire heard of late (a friend who joins) is caught up.
// The copies are found by a grid over the dressing, made once it is all there.
//
// A fir burns before it is a snag (2026-12-21; it stood snow-laden and green inside its flames until the swap): as it
// catches, its own renderers are told when it caught and when it will be charred through (BWM/Fir's _Burn, on the fire's
// clock: FireDriver.OnClock), and the shader runs a front up the tree: the snow goes ahead of it, the needles glow at it
// and char and shrivel behind it (BwmBurn.hlsl). Set once a tree; nothing a frame, and no limit to how many burn at once.
// By the swap it is a black skeleton. The snag's embers (its "Embers" child, in packs since that day) glow for EmberSeconds
// after its flames. Grown back, a tree waits while this PC's camera is within RegrowHold metres (a whole snowy fir
// appearing beside a player in one frame).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace WinterWalk
{
    public partial class Dresser
    {
        public static float FlameSeconds = 26f, CharAfter = 9f, RegrowSeconds = 720f;
        public static float EmberSeconds = 90f, RegrowHold = 60f;
        public static int Burning, Charred, Trodden;      // read-only: trees alight now, burnt down, trodden down
        public static string FireState = "no fires";
        internal static GameObject SnagProto;             // the Dinosaurs pack's "Burnt Tree" (DinoDriver finds it)

        internal sealed class Burn
        {
            public int copy; public float x, y, z, height, radius;
            public double from, flamesTo, charAt, until;
            public bool flatten, changed; public GameObject snag;
            public bool told, embersOut;      // its renderers have _Burn; its snag's embers are out
        }
        static MaterialPropertyBlock burnBlock; static int idBurn; static bool burnFailed;

        // A fir's own renderers told that it burns (or, 'on' false, that it does not any more)
        static void Tell(Transform copy, Burn b, bool on)
        {
            b.told = on;
            if (burnFailed || copy == null) return;
            try
            {
                if (burnBlock == null) { burnBlock = new MaterialPropertyBlock(); idBurn = Shader.PropertyToID("_Burn"); }
                burnBlock.Clear();
                if (on) burnBlock.SetVector(idBurn, new Vector4(FireDriver.OnClock(b.from), FireDriver.OnClock(Math.Max(b.charAt, b.from + 0.5)), b.y, 1f / Math.Max(1f, b.height)));
                foreach (Component c in copy.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<Renderer>(), true))
                {
                    Renderer r = c != null ? c.TryCast<Renderer>() : null;
                    if (r != null) r.SetPropertyBlock(burnBlock);
                }
            }
            catch (Exception e) { burnFailed = true; WalkRuntime.Warn("a burning fir", e); }
        }
        internal static readonly List<Burn> Burns = new List<Burn>();
        static readonly Dictionary<int, Burn> burnOf = new Dictionary<int, Burn>();
        static Dresser live;
        const float GridCell = 32f; const int MostBurns = 3000;
        Dictionary<long, List<int>> treeGrid; int gridFor = -1;
        GameObject snagHolder; float nextFireTick;

        static long GridKey(float x, float z) => ((long)(int)Math.Floor(x / GridCell) << 32) ^ (uint)(int)Math.Floor(z / GridCell);

        void MakeGrid()
        {
            treeGrid = new Dictionary<long, List<int>>();
            int n = Math.Min(copies.Count, placedEntry.Count);
            for (int i = 0; i < n; i++)
            {
                Entry e = entries[placedEntry[i]];
                if (!e.kind.StartsWith("fir:", StringComparison.Ordinal) && !e.kind.StartsWith("tree:", StringComparison.Ordinal)) continue;
                long key = GridKey(e.at.x, e.at.z);
                if (!treeGrid.TryGetValue(key, out List<int> list)) treeGrid[key] = list = new List<int>();
                list.Add(i);
            }
            gridFor = copies.Count;
        }

        static float HeightOf(Transform copy)
        {
            try
            {
                MeshFilter mf = copy.GetComponentInChildren<MeshFilter>(true);
                if (mf != null && mf.sharedMesh != null) return Math.Max(0.3f, mf.sharedMesh.bounds.max.y * Math.Abs(mf.transform.lossyScale.y));
            }
            catch (Exception) { }
            return 4f;
        }

        // How many trees it took; -1 when the dressing is not there yet (ask again later)
        internal static int Fire(float x, float z, float radius, double at, double now, bool flatten)
        {
            Dresser d = live;
            if (d == null || !d.culling || d.copies.Count == 0) return -1;
            if (now - at >= RegrowSeconds) return 0;
            if (d.treeGrid == null || d.gridFor != d.copies.Count) d.MakeGrid();
            int taken = 0;
            int i0 = (int)Math.Floor((x - radius) / GridCell), i1 = (int)Math.Floor((x + radius) / GridCell), j0 = (int)Math.Floor((z - radius) / GridCell), j1 = (int)Math.Floor((z + radius) / GridCell);
            for (int gi = i0; gi <= i1; gi++)
                for (int gj = j0; gj <= j1; gj++)
                {
                    if (!d.treeGrid.TryGetValue(((long)gi << 32) ^ (uint)gj, out List<int> list)) continue;
                    foreach (int i in list)
                    {
                        Entry e = entries[d.placedEntry[i]];
                        float dx = e.at.x - x, dz = e.at.z - z, dd = dx * dx + dz * dz;
                        if (dd > radius * radius || burnOf.ContainsKey(i) || Burns.Count >= MostBurns) continue;
                        Transform t = d.copies[i];
                        if (t == null) continue;
                        uint h = (uint)(i * 2654435761u); h ^= h >> 15;
                        float chance = (h & 0xFFFF) / 65535f, far = (float)Math.Sqrt(dd) / Math.Max(radius, 1f);
                        float height = HeightOf(t);
                        var b = new Burn { copy = i, x = e.at.x, y = e.at.y, z = e.at.z, height = height, radius = Math.Max(0.4f, height * 0.22f), flatten = flatten, until = at + RegrowSeconds * (0.85f + 0.3f * chance) };
                        b.from = flatten ? at : at + far * 3.5 + chance * 1.5;
                        b.flamesTo = b.from + FlameSeconds * (0.6f + 0.4f * chance) * (height < 3f ? 0.5f : 1f);
                        b.charAt = flatten ? at : b.from + CharAfter * (0.7f + 0.6f * chance);
                        Burns.Add(b); burnOf[i] = b;
                        taken++;
                    }
                }
            if (taken > 0) d.nextFireTick = 0f;
            return taken;
        }

        void FireTick()
        {
            live = this;
            if (Burns.Count == 0 || Time.unscaledTime < nextFireTick) return;
            nextFireTick = Time.unscaledTime + 0.25f;
            double now;
            try { now = Mirror.NetworkTime.time + DinoDriver.ClockOffset; } catch (Exception) { return; }
            int alight = 0, charred = 0, trodden = 0;
            for (int k = Burns.Count - 1; k >= 0; k--)
            {
                Burn b = Burns[k];
                Transform t = b.copy < copies.Count ? copies[b.copy] : null;
                if (now >= b.until || t == null)
                {
                    // grown back (or the dressing was made again); not in a player's face: it waits until they have gone
                    if (t != null && now < b.until + 600.0 && RegrowHold > 0f && MonsterFire.Near(b.x, b.z, RegrowHold)) { if (b.flatten) trodden++; else if (b.changed) charred++; continue; }
                    if (t != null && b.told) Tell(t, b, false);
                    if (t != null && b.changed) t.gameObject.SetActive(true);
                    if (b.snag != null) Destroy(b.snag);
                    burnOf.Remove(b.copy);
                    Burns.RemoveAt(k);
                    continue;
                }
                if (!b.flatten && !b.told && !b.changed && now >= b.from) Tell(t, b, true);
                if (b.snag != null && !b.embersOut && now > b.flamesTo + EmberSeconds)
                {
                    b.embersOut = true;
                    Transform embers = b.snag.transform.Find("Embers");
                    if (embers != null) embers.gameObject.SetActive(false);
                }
                if (!b.changed && now >= b.charAt)
                {
                    b.changed = true;
                    t.gameObject.SetActive(false);
                    if (!b.flatten && b.height >= 3f && SnagProto != null)
                    {
                        if (snagHolder == null) snagHolder = new GameObject("Winter Walk burnt trees");
                        b.snag = Instantiate((UnityEngine.Object)SnagProto, snagHolder.transform).Cast<GameObject>();
                        b.snag.name = "Burnt Tree";
                        Transform s = b.snag.transform;
                        Vector3 p = default; p.x = b.x; p.y = b.y - 0.1f; p.z = b.z;
                        s.position = p;
                        s.rotation = Quaternion.Euler(0f, (b.copy * 47) % 360, 0f);
                        float size = b.height * 0.72f;
                        Vector3 scale = default; scale.x = size; scale.y = size; scale.z = size;
                        s.localScale = scale;
                        b.snag.SetActive(true);
                    }
                }
                if (b.flatten) trodden++; else { if (b.changed) charred++; if (now >= b.from && now <= b.flamesTo) alight++; }
            }
            Burning = alight; Charred = charred; Trodden = trodden;
            FireState = Burns.Count == 0 ? "no fires" : alight + " trees alight, " + charred + " burnt down, " + trodden + " trodden down";
        }

        // The dressing is made again: what was burnt is whole again
        void ForgetFires()
        {
            foreach (Burn b in Burns)
            {
                if (b.snag != null) Destroy(b.snag);
                if (b.told && b.copy < copies.Count && copies[b.copy] != null) Tell(copies[b.copy], b, false);
            }
            Burns.Clear(); burnOf.Clear(); treeGrid = null; gridFor = -1;
        }
    }
}
