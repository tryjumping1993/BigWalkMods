// Winter Walk: buildings the monster's fire sets alight (the user, 2026-12-12: "Allow buildings to also catch on fire when
// Godzilla attacks them"). Where his breath strikes (the same burns on every PC: DinoDriver.ApplyBurns, from the host's
// orders), every building within the burn's reach and Reach more catches, the whole of it ablaze for FlameSeconds, about a
// minute (MonsterFire.Building draws it, FireSound crackles), then smoke while it smoulders (SmokeSeconds); from
// CharAfter seconds in it stands charred (its own meshes darkened, CharTint, and bare of snow) until RepairSeconds after
// the fire, as the trees grow back. Times are the network clock's, so every PC shows the same buildings burning at the same
// moments, and a friend who joins is caught up. Nothing is sent.
//
// What is a building: the island's houses (the "Cabin <name>" meshes: the hamlet's nine, the lodge and its hut, the mine's
// lamp house); the solid twin of every drawn building ("<name> Collider": the hangar, the gourd towers, the summit's
// pavilion, Island Gear's stalls) with the look beside it ("<name>"); and every hand-drawn "... Dressing" (the puzzles'
// buildings, Buildings.Hand) whose box is one building's size. Only boxes from 3 to 40 m across (25 for a dressing) and
// 2.5 m tall or more count, so the bridge, the railway's platforms, the lifts' lines, posts and vehicles do not. Found
// once a walk among the packs' objects (two levels down: the lobby groups' dressings too), in a set-up turn.
//
// It chars as it burns (2026-12-21; it turned charcoal in one frame at CharAfter, under unchanged flames, which read as a
// texture swapped): the char creeps up its walls and over its roof in ragged patches over CharSeconds, with a glowing
// edge, and fire shows in the cracks of what is charred while the flames last (BWM/Snowy's _Char, BwmBurn.hlsl's
// BwmCharOn; set on the building's own renderers a few times a second while its numbers move); mended, it runs back over
// MendSeconds. A pack built before that has no _Char: its buildings turn dark at CharAfter as they did.
//
// Tests: set ...BuildingFire.TestNearest=true (the building nearest this PC's player catches now, on this PC alone);
// State, Burning, Charred, Known, Last; Off; the times above are live.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace WinterWalk
{
    internal static class BuildingFire
    {
        public static float FlameSeconds = 60f, SmokeSeconds = 80f, CharAfter = 12f, RepairSeconds = 720f, Reach = 3f;      // (about a minute ablaze: the user, 2026-12-12)
        public static float CharSeconds = 25f, MendSeconds = 3f;      // the char creeps over it this long; mended, it runs back this fast
        public static Color CharTint = new Color(0.24f, 0.21f, 0.19f, 1f);
        public static bool Off, TestNearest;
        public static string State = "no buildings found yet", Last = "";
        public static int Burning, Charred, Known;

        sealed class Building
        {
            public string name;
            public float x0, z0, x1, z1, bottom, top;
            public readonly List<Renderer> looks = new List<Renderer>();
            public double from, flamesTo, smokeTo, charAt, until = double.MinValue;
            public bool charred;
            public bool creeps;                    // its materials have _Char (a pack since 2026-12-21)
            public float saidBurnt = -1f, saidFlames = -1f, nextSay;
        }
        static int idChar;
        static readonly List<Building> buildings = new List<Building>();
        static int foundFor = -1;
        static MaterialPropertyBlock charBlock;
        static bool charFailed;

        static void Find()
        {
            foreach (Building b in buildings) if (b.charred || b.saidBurnt >= 0f) Restore(b);
            buildings.Clear();
            foreach (var sdk in WalkRuntime.Roots())
            {
                if (sdk == null) continue;
                Transform root = sdk.transform;
                for (int i = 0; i < root.childCount; i++)
                {
                    Transform child = root.GetChild(i);
                    Consider(child, root);
                    int under = child.childCount;
                    for (int j = 0; j < under && j < 400; j++) Consider(child.GetChild(j), child);
                }
            }
            foundFor = WalkRuntime.Generation;
            Known = buildings.Count;
            State = Known + " buildings that can burn";
            Plugin.L.LogInfo("Winter Walk: buildings that can catch fire: " + Known);
        }

        static void Consider(Transform t, Transform parent)
        {
            if (t == null) return;
            string n = t.name;
            bool cabin = n.StartsWith("Cabin ", StringComparison.Ordinal) && !n.StartsWith("Cabin Walls", StringComparison.Ordinal) && !n.StartsWith("Cabin Seat", StringComparison.Ordinal);
            bool solid = n.EndsWith(" Collider", StringComparison.Ordinal);
            bool dressing = n.EndsWith("Dressing", StringComparison.Ordinal);
            if (!cabin && !solid && !dressing) return;
            // (vehicles move, and their colliders with them)
            if (n.StartsWith("Plane", StringComparison.Ordinal) || n.StartsWith("Train", StringComparison.Ordinal) || n.StartsWith("Gondola Cabin", StringComparison.Ordinal)
                || n.StartsWith("Mine Trip", StringComparison.Ordinal) || n.Contains("Chair")) return;
            var b = new Building { name = n };
            Bounds box;
            if (solid)
            {
                Collider col = t.GetComponent<Collider>();
                if (col == null) return;
                box = col.bounds;
                Transform look = parent != null ? parent.Find(n.Substring(0, n.Length - " Collider".Length)) : null;
                if (look != null)
                {
                    Renderer r = look.GetComponent<Renderer>();
                    if (r != null) b.looks.Add(r);
                    for (int i = 0; i < look.childCount && i < 64; i++) { Renderer rc = look.GetChild(i).GetComponent<Renderer>(); if (rc != null) b.looks.Add(rc); }
                }
            }
            else
            {
                Renderer r = t.GetComponent<Renderer>();
                if (r == null) return;
                box = r.bounds;
                b.looks.Add(r);
            }
            Vector3 size = box.size, min = box.min, max = box.max;
            float widest = dressing ? 25f : 40f;
            if (size.y < 2.5f || size.x < 3f || size.z < 3f || size.x > widest || size.z > widest) return;
            b.x0 = min.x; b.z0 = min.z; b.x1 = max.x; b.z1 = max.z; b.bottom = min.y; b.top = max.y;
            try
            {
                foreach (Renderer look in b.looks) { Material m = look != null ? look.sharedMaterial : null; if (m != null && m.HasProperty("_Char")) { b.creeps = true; break; } }
            }
            catch (Exception) { }
            buildings.Add(b);
        }

        // Whether a point is in (or right by) a building that is alight, smouldering or charred (its chimney does not smoke)
        internal static bool Burnt(float x, float z)
        {
            foreach (Building b in buildings)
                if (b.until != double.MinValue && x > b.x0 - 1.5f && x < b.x1 + 1.5f && z > b.z0 - 1.5f && z < b.z1 + 1.5f) return true;
            return false;
        }

        static uint Hash(string s, double at)
        {
            uint h = 2166136261u;
            foreach (char c in s) { h ^= c; h *= 16777619u; }
            h ^= (uint)(long)(at * 10.0); h *= 2654435761u; h ^= h >> 15;
            return h;
        }

        // A burn of the monster's breath: what it sets alight. False while the buildings are not found yet (ask again later).
        internal static bool Ignite(float x, float z, float radius, double at, double now)
        {
            if (Off) return true;
            if (foundFor != WalkRuntime.Generation) return false;
            if (now - at >= RepairSeconds) return true;
            foreach (Building b in buildings)
            {
                float dx = Math.Max(Math.Max(b.x0 - x, 0f), x - b.x1), dz = Math.Max(Math.Max(b.z0 - z, 0f), z - b.z1);
                float d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d > radius + Reach) continue;
                if (b.until > at && b.from <= at + 20.0) continue;      // (already burning, or burnt by an earlier fire not yet repaired)
                float chance = (Hash(b.name, at) & 0xFFFF) / 65535f;
                b.from = at + 1.5 + d * 0.25 + chance * 2.0;
                b.flamesTo = b.from + FlameSeconds * (0.95f + 0.1f * chance);
                b.smokeTo = b.flamesTo + SmokeSeconds;
                b.charAt = b.from + CharAfter;
                b.until = at + RepairSeconds * (0.9f + 0.2f * chance);
                Last = b.name + " caught fire at " + at.ToString("0.0") + " (" + d.ToString("0.0") + " m from the burn)";
                Plugin.L.LogInfo("Winter Walk: " + Last);
            }
            return true;
        }

        // Once a frame (MonsterFire.Tick): finds the buildings once a walk, draws the fires, chars and repairs
        internal static void Tick(double now, float dt)
        {
            if (foundFor != WalkRuntime.Generation)
            {
                if (WalkRuntime.CanDiscover && Setup.Turn()) { try { Find(); } catch (Exception e) { WalkRuntime.Warn("building fire", e); foundFor = WalkRuntime.Generation; } }
                return;
            }
            if (TestNearest)
            {
                TestNearest = false;
                Camera cam = Camera.main;
                if (cam != null && buildings.Count > 0)
                {
                    Vector3 c = cam.transform.position; Building best = null; float bestD = float.MaxValue;
                    foreach (Building b in buildings)
                    {
                        float dx = (b.x0 + b.x1) * 0.5f - c.x, dz = (b.z0 + b.z1) * 0.5f - c.z, d = dx * dx + dz * dz;
                        if (d < bestD) { bestD = d; best = b; }
                    }
                    if (best != null)
                    {
                        best.from = now + 0.5; best.flamesTo = best.from + FlameSeconds; best.smokeTo = best.flamesTo + SmokeSeconds;
                        best.charAt = best.from + CharAfter; best.until = now + RepairSeconds;
                        Last = "test: " + best.name + " set alight, " + Math.Sqrt(bestD).ToString("0") + " m from the camera";
                        Plugin.L.LogInfo("Winter Walk: " + Last);
                    }
                }
            }
            int burning = 0, charred = 0;
            foreach (Building b in buildings)
            {
                if (b.until == double.MinValue) continue;
                if (now >= b.until) { if (b.charred || b.saidBurnt >= 0f) Restore(b); b.until = double.MinValue; continue; }
                if (!b.creeps) { if (!b.charred && now >= b.charAt) Char(b); }
                else b.charred = now >= b.charAt;
                if (b.charred) charred++;
                if (now < b.from) continue;
                float strength = 0f, smoke = 0f;
                if (now <= b.flamesTo)
                {
                    float done = (float)((now - b.from) / Math.Max(1.0, b.flamesTo - b.from));
                    // (ablaze within 4 s, dying down over the last 8)
                    strength = done < 0.07f ? done / 0.07f : done > 0.87f ? (1f - done) / 0.13f : 1f;
                    strength = Math.Max(0.12f, strength);
                    smoke = 1f;
                    burning++;
                    float mx = (b.x0 + b.x1) * 0.5f, mz = (b.z0 + b.z1) * 0.5f;
                    FireSound.Burning(mx, b.bottom + (b.top - b.bottom) * 0.7f, mz, strength, Math.Max(b.x1 - b.x0, b.z1 - b.z0) / 10f, true, done < 0.08f);
                }
                else if (now <= b.smokeTo) smoke = 0.05f + 0.4f * (float)(1.0 - (now - b.flamesTo) / Math.Max(1.0, b.smokeTo - b.flamesTo));
                if (strength > 0f || smoke > 0f) MonsterFire.Building(b.x0, b.z0, b.x1, b.z1, b.bottom, b.top, strength, smoke, dt);
                if (b.creeps)
                {
                    // how far the char has crept, and back again as it is mended; said only while it moves
                    float burnt = (float)((now - b.from) / Math.Max(1f, CharSeconds));
                    burnt = burnt < 0f ? 0f : burnt > 1f ? 1f : burnt;
                    double left = b.until - now;
                    if (left < MendSeconds) burnt *= (float)Math.Max(0.0, left / Math.Max(0.1f, MendSeconds));
                    if ((Math.Abs(burnt - b.saidBurnt) > 0.003f || Math.Abs(strength - b.saidFlames) > 0.03f) && Time.unscaledTime >= b.nextSay)
                    {
                        b.nextSay = Time.unscaledTime + 0.1f;
                        Say(b, burnt, strength);
                    }
                }
            }
            Burning = burning; Charred = charred;
            State = Known + " buildings that can burn; " + burning + " alight, " + charred + " charred";
        }

        static void Say(Building b, float burnt, float flames)
        {
            b.saidBurnt = burnt; b.saidFlames = flames;
            if (charFailed) return;
            try
            {
                if (charBlock == null) charBlock = new MaterialPropertyBlock();
                if (idChar == 0) idChar = Shader.PropertyToID("_Char");
                charBlock.Clear();
                charBlock.SetVector(idChar, new Vector4(burnt, flames, b.bottom, 1f / Math.Max(1f, b.top - b.bottom)));
                foreach (Renderer r in b.looks) if (r != null) r.SetPropertyBlock(charBlock);
            }
            catch (Exception e) { charFailed = true; WalkRuntime.Warn("charring a building", e); }
        }

        static void Char(Building b)
        {
            b.charred = true;
            if (charFailed) return;
            try
            {
                if (charBlock == null) charBlock = new MaterialPropertyBlock();
                charBlock.Clear();
                charBlock.SetColor("_Tint", CharTint);
                charBlock.SetFloat("_SnowLine", 2f);      // (burnt bare: BWM/Snowy puts no snow on faces over its snow line)
                foreach (Renderer r in b.looks) if (r != null) r.SetPropertyBlock(charBlock);
            }
            catch (Exception e) { charFailed = true; WalkRuntime.Warn("charring a building", e); }
        }

        static void Restore(Building b)
        {
            b.charred = false; b.saidBurnt = -1f; b.saidFlames = -1f;
            if (charFailed) return;
            try
            {
                if (charBlock == null) charBlock = new MaterialPropertyBlock();
                charBlock.Clear();
                foreach (Renderer r in b.looks) if (r != null) r.SetPropertyBlock(charBlock);
            }
            catch (Exception e) { charFailed = true; WalkRuntime.Warn("repairing a building", e); }
        }
    }
}
