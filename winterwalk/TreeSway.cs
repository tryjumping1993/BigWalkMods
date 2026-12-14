// Winter Walk: boughs that part round the players walking through them and swing back after (the user, 2026-12-13:
// "give the trees and their branches realistic interactions with the environment and the players (i.e., players should
// push branches aside as they walk realistically, and instead of clipping, branches brush up against buildings and other
// geometry)").
//
// Only the island's firs from WinterIsle.dressing (TreeSnow's list), and only those a player is in: each gets eight
// springs, one for each eighth round its trunk (world-aligned), which the players' bodies push (the boughs where the body
// meets them are pushed out of its way and dragged a little the way it goes) and which swing back with a lag and an
// overshoot once nothing pushes them. BWM/Fir (BwmCanopy.hlsl, BwmFirSway) moves a listed tree's boughs by the springs
// either side of each, more towards their tips (the trunk never moves), in the band of height the bodies were in, and
// pushes any bough still inside a body out round it. Every pass of the shader moves them alike, so the shadows and the
// depth follow. Every PC works this out from the players it sees: nothing is sent.
//
// Against what is there: a fir's boughs rest on the snow rather than going under it (on a slope the uphill boughs reached
// most of a metre into it: 5,032 of the 8,603 firs have ground higher than their lowest boughs' tips round them): the shader
// lifts any bough under the snow's surface to lie on it, from the island's height grid (SnowClimate's, 8 m; as a texture,
// _BwmGroundTex, relative to the tree's foot so the coarse grid only gives the rise across the crown). And short of what is
// built, or a rock: at the start of every walk each fir's crown is tried against the colliders round it (4 firs reached into
// something built and 13 into a rock on 2026-12-13); for those, rays from the trunk eight ways at three heights find how
// far each way its boughs may reach, and the shader draws those boughs in (and a little up) short of it, for the nearest
// eight such firs (_BwmReachTree, _BwmReach).
//
// Tests: Off, State, Hz, Damping, BodyRadius, Influence, Drag (live); TestPush puts a still body at TestX/TestZ (this
// PC's camera's place when 0) for TestSeconds, as if a player stood there.
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace WinterWalk
{
    internal static class TreeSway
    {
        public static bool Off;
        public static string State = "not started";
        public static float Hz = 1.7f, Damping = 0.17f, BodyRadius = 0.36f, Influence = 0.45f, Drag = 0.12f, Reach = 60f;
        public static bool TestPush; public static float TestX, TestZ, TestSeconds = 3f;
        // For tests: TestScan counts the firs whose crowns reach into something built (a collider of a pack's, not the
        // ground, the dressing, a trigger or anything over 40 m), into Scan and Z:\Temp\claude\BigWalkMods\tree-clips.txt
        public static bool TestScan; public static string Scan = "";
        public static bool NoGround, NoReach;      // (for tests: the boughs go under the snow, or through what is built, as before)
        public static int Listed, Bodies;

        const int MaxTrees = 16, Sectors = 8, MaxBodies = 4;

        sealed class Tree
        {
            public int index; public float x, y, z, height, crown, low, high, touched;
            public readonly float[] px = new float[Sectors], pz = new float[Sectors], vx = new float[Sectors], vz = new float[Sectors];
            public readonly float[] tx = new float[Sectors], tz = new float[Sectors];
        }
        struct Body { public float x, z, feet, top, vx, vz, d2; }

        static readonly Dictionary<int, Tree> active = new Dictionary<int, Tree>();
        static readonly List<int> near = new List<int>();
        static readonly List<Body> bodies = new List<Body>();
        static readonly Dictionary<IntPtr, Vector3> lastPos = new Dictionary<IntPtr, Vector3>();
        static readonly List<Tree> send = new List<Tree>();
        static readonly List<int> gone = new List<int>();
        static Il2CppStructArray<Vector4> trees, sectors, bodyAt, bodyTop;
        static int idCount, idTrees, idSectors, idBodyCount, idBody, idBodyTop;
        static bool sent;
        static float testUntil, nextState;
        static Vector3 testAt;

        static int scanAt = -1, scannedGen = -1;
        static readonly HashSet<int> flagged = new HashSet<int>();
        sealed class Limits { public int index; public float x, y, z, height; public readonly float[] limit = new float[24]; }
        static readonly List<Limits> reaches = new List<Limits>();
        static readonly List<Limits> reachSend = new List<Limits>();
        static Il2CppStructArray<Vector4> reachTree, reachData;
        static int idReachCount, idReachTree, idReachData, idGroundOn, idGroundTex;
        static bool reachSent, groundMade;
        static Texture2D groundTex;

        // the island's height grid as a texture for the boughs to rest on the snow (made once a game)
        static void Ground()
        {
            if (groundMade || !SnowClimate.GroundGrid(out ushort[] heights, out int w, out int d)) return;
            groundMade = true;
            try
            {
                groundTex = new Texture2D(w, d, TextureFormat.R16, false, true);
                groundTex.name = "Winter Walk ground heights";
                groundTex.wrapMode = TextureWrapMode.Clamp; groundTex.filterMode = FilterMode.Point; groundTex.hideFlags = HideFlags.HideAndDontSave;
                var bytes = new byte[w * d * 2];
                for (int i = 0; i < w * d && i < heights.Length; i++) { bytes[2 * i] = (byte)(heights[i] & 0xFF); bytes[2 * i + 1] = (byte)(heights[i] >> 8); }
                groundTex.LoadRawTextureData(new Il2CppStructArray<byte>(bytes));
                groundTex.Apply(false, true);
                Shader.SetGlobalTexture(idGroundTex, groundTex);
            }
            catch (Exception e) { Plugin.L.LogWarning("Winter Walk: tree sway: no ground for the boughs to rest on (" + e.GetType().Name + ": " + e.Message + ")"); groundTex = null; }
        }

        // rays from a flagged fir's trunk, eight ways at three heights: how far its boughs may reach each way
        static void Rays(int index)
        {
            TreeSnow.FirInfo(index, out float x, out float y, out float z, out float height, out float crown);
            var r = new Limits { index = index, x = x, y = y, z = z, height = height };
            float[] ups = { 0.9f, Math.Max(1.4f, height * 0.3f), Math.Max(2.2f, height * 0.55f) };
            int mask = ~((1 << 8) | (1 << 11) | (1 << 13) | (1 << 15));
            for (int t = 0; t < 3; t++)
                for (int s = 0; s < Sectors; s++)
                {
                    double a = s * (2.0 * Math.PI / Sectors);
                    var dir = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                    float start = 0.35f, far = crown + 0.4f, limit = 99f;
                    for (int tries = 0; tries < 5 && start < far; tries++)
                    {
                        Vector3 from = new Vector3(x, y + ups[t], z) + dir * start;
                        if (!Physics.Raycast(from, dir, out RaycastHit hit, far - start, mask, QueryTriggerInteraction.Ignore)) break;
                        float d = start + hit.distance;
                        if (Accept(hit.collider)) { limit = Math.Max(0.6f, d - 0.3f); break; }
                        start = d + 0.05f;
                    }
                    r.limit[t * Sectors + s] = limit;
                }
            reaches.Add(r);
        }
        static bool Accept(Collider col)
        {
            if (col == null) return false;
            Transform ct = col.transform;
            string nm = ct.name;
            if (nm.StartsWith("Island ", StringComparison.Ordinal) || nm.StartsWith("Piste Sheet", StringComparison.Ordinal) || nm == "Shed Lids") return false;      // (the ground: the boughs rest on it instead)
            if (dressing != null && ct.IsChildOf(dressing)) { string pn = ct.parent != null ? ct.parent.name : ""; return nm.StartsWith("rock") || pn.StartsWith("rock"); }
            Vector3 ext = col.bounds.extents;
            return ext.x <= 20f && ext.y <= 20f && ext.z <= 20f;
        }

        static void SendReach(Vector3 camera)
        {
            reachSend.Clear();
            if (!NoReach)
                foreach (Limits r in reaches) { float dx = r.x - camera.x, dz = r.z - camera.z; if (dx * dx + dz * dz < 150f * 150f) reachSend.Add(r); }
            if (reachSend.Count > 8) reachSend.Sort((a, b) => ((a.x - camera.x) * (a.x - camera.x) + (a.z - camera.z) * (a.z - camera.z)).CompareTo((b.x - camera.x) * (b.x - camera.x) + (b.z - camera.z) * (b.z - camera.z)));
            int n = Math.Min(8, reachSend.Count);
            if (n == 0 && !reachSent) return;
            for (int i = 0; i < n; i++)
            {
                Limits r = reachSend[i];
                reachTree[i] = new Vector4(r.x, r.y, r.z, r.height);
                for (int t = 0; t < 3; t++)
                {
                    reachData[i * 6 + t * 2] = new Vector4(r.limit[t * 8], r.limit[t * 8 + 1], r.limit[t * 8 + 2], r.limit[t * 8 + 3]);
                    reachData[i * 6 + t * 2 + 1] = new Vector4(r.limit[t * 8 + 4], r.limit[t * 8 + 5], r.limit[t * 8 + 6], r.limit[t * 8 + 7]);
                }
            }
            Shader.SetGlobalFloat(idReachCount, n);
            if (n > 0) { Shader.SetGlobalVectorArray(idReachTree, reachTree); Shader.SetGlobalVectorArray(idReachData, reachData); }
            reachSent = n > 0;
        }
        static readonly List<string> scanHits = new List<string>();
        static readonly Dictionary<string, int> scanNames = new Dictionary<string, int>();
        static int scanTrees, scanColliders, scanRocks, scanGround;
        static Transform dressing;
        static void StepScan()
        {
            // every walk (the packs' buildings can change with them), and on TestScan
            if (TestScan || scannedGen != WalkRuntime.Generation) { TestScan = false; scannedGen = WalkRuntime.Generation; scanAt = 0; scanHits.Clear(); scanNames.Clear(); flagged.Clear(); reaches.Clear(); scanTrees = 0; scanColliders = 0; scanRocks = 0; scanGround = 0; Scan = "scanning"; }
            if (scanAt < 0) return;
            if (dressing == null) { GameObject d = GameObject.Find("Winter Dressing"); dressing = d != null ? d.transform : null; }
            int n = TreeSnow.FirCount, end = Math.Min(n, scanAt + 1500);
            var seen = new HashSet<int>();
            for (int i = scanAt; i < end; i++)
            {
                TreeSnow.FirInfo(i, out float x, out float y, out float z, out float height, out float crown);
                if (height < 1.5f) continue;
                seen.Clear();
                bool hit = false, rocky = false; string what = "";
                foreach (float up in new[] { 0.25f, 0.5f })
                {
                    Vector3 c = new Vector3(x, y + height * up, z);
                    float rad = crown * (up < 0.3f ? 0.85f : 0.6f);
                    foreach (Collider col in Physics.OverlapSphere(c, rad, ~((1 << 8) | (1 << 11) | (1 << 13) | (1 << 15)), QueryTriggerInteraction.Ignore))
                    {
                        if (col == null || !seen.Add(col.GetInstanceID())) continue;
                        Transform ct = col.transform;
                        string nm = ct.name;
                        if (nm.StartsWith("Island ", StringComparison.Ordinal) || nm.StartsWith("Piste Sheet", StringComparison.Ordinal) || nm == "Shed Lids") continue;
                        if (dressing != null && ct.IsChildOf(dressing)) { string pn = ct.parent != null ? ct.parent.name : ""; if ((nm.StartsWith("rock") || pn.StartsWith("rock")) && up < 0.3f) rocky = true; continue; }
                        Bounds bb = col.bounds; Vector3 ext = bb.extents;
                        if (ext.x > 20f || ext.y > 20f || ext.z > 20f) continue;
                        hit = true; what = nm;
                        scanColliders++;
                        scanNames[nm] = scanNames.TryGetValue(nm, out int k) ? k + 1 : 1;
                    }
                }
                if (rocky) { scanRocks++; flagged.Add(i); }
                if (hit) flagged.Add(i);
                // the ground round it higher than its lowest boughs' tips (a fir on a slope: its uphill boughs in the snow)
                for (int k = 0; k < 8; k++)
                {
                    double a = k * Math.PI / 4.0;
                    Vector3 from = new Vector3(x + (float)Math.Cos(a) * crown * 0.9f, y + 6f, z + (float)Math.Sin(a) * crown * 0.9f);
                    if (Physics.Raycast(from, Vector3.down, out RaycastHit g, 12f, 1 << 10, QueryTriggerInteraction.Ignore) && g.collider.name.StartsWith("Island ", StringComparison.Ordinal))
                    { Vector3 gp = g.point; if (gp.y > y + 0.35f + 0.04f * height) { scanGround++; break; } }
                }
                if (hit) { scanTrees++; if (scanHits.Count < 400) scanHits.Add(x.ToString("0.0") + "\t" + z.ToString("0.0") + "\t" + height.ToString("0.0") + "\t" + crown.ToString("0.0") + "\t" + what); }
            }
            scanAt = end;
            if (scanAt < n) { Scan = "scanning " + scanAt + " of " + n; return; }
            scanAt = -1;
            foreach (int f in flagged) Rays(f);
            var top = new List<KeyValuePair<string, int>>(scanNames);
            top.Sort((a, b) => b.Value.CompareTo(a.Value));
            var sb = new System.Text.StringBuilder();
            sb.Append(reaches.Count + " firs drawn in short of what is there; " + scanTrees + " of " + n + " firs reach into something built (" + scanColliders + " touches); " + scanRocks + " into a rock of the dressing; " + scanGround + " have ground higher than their lowest boughs' tips round them; built, by what:");
            for (int i = 0; i < Math.Min(12, top.Count); i++) sb.Append(" " + top[i].Key + " " + top[i].Value + ",");
            Scan = sb.ToString();
            try { System.IO.File.WriteAllText(@"Z:\Temp\claude\BigWalkMods\tree-clips.txt", Scan + "\n" + string.Join("\n", scanHits)); } catch (Exception) { }
            Plugin.L.LogInfo("Winter Walk: tree sway: " + Scan.Substring(0, Math.Min(Scan.Length, 300)));
        }

        internal static void Tick(Vector3 camera, bool ready)
        {
            if (trees == null)
            {
                trees = new Il2CppStructArray<Vector4>(MaxTrees); sectors = new Il2CppStructArray<Vector4>(MaxTrees * Sectors);
                bodyAt = new Il2CppStructArray<Vector4>(MaxBodies); bodyTop = new Il2CppStructArray<Vector4>(MaxBodies);
                idCount = Shader.PropertyToID("_BwmSwayCount"); idTrees = Shader.PropertyToID("_BwmSwayTree"); idSectors = Shader.PropertyToID("_BwmSwaySector");
                idBodyCount = Shader.PropertyToID("_BwmBodyCount"); idBody = Shader.PropertyToID("_BwmBody"); idBodyTop = Shader.PropertyToID("_BwmBodyTop");
                reachTree = new Il2CppStructArray<Vector4>(8); reachData = new Il2CppStructArray<Vector4>(48);
                idReachCount = Shader.PropertyToID("_BwmReachCount"); idReachTree = Shader.PropertyToID("_BwmReachTree"); idReachData = Shader.PropertyToID("_BwmReach");
                idGroundOn = Shader.PropertyToID("_BwmGroundOn"); idGroundTex = Shader.PropertyToID("_BwmGroundTex");
            }
            if (ready) Ground();
            Shader.SetGlobalFloat(idGroundOn, !Off && !NoGround && ready && groundTex != null ? 1f : 0f);
            if (ready && !Off) SendReach(camera); else if (reachSent) { Shader.SetGlobalFloat(idReachCount, 0f); reachSent = false; }
            if (ready) StepScan();
            if (Off || !ready)
            {
                if (sent) { Shader.SetGlobalFloat(idCount, 0f); Shader.SetGlobalFloat(idBodyCount, 0f); sent = false; }
                active.Clear();
                State = Off ? "off" : "waiting for the firs";
                return;
            }
            float now = Time.time, dt = Math.Min(Time.deltaTime, 0.05f);

            // the bodies: the players nearest the camera (this PC's own reaching up to its eyes, so boughs part round the view)
            bodies.Clear();
            Il2CppSystem.Collections.Generic.List<PlayerCharacter> all = PlayerCharacter.allPlayerCharacters;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                PlayerCharacter pc = all[i];
                if (pc == null) continue;
                Vector3 p = pc.transform.position;
                float cx = p.x - camera.x, cz = p.z - camera.z, d2 = cx * cx + cz * cz;
                if (d2 > Reach * Reach) continue;
                var b = new Body { x = p.x, z = p.z, feet = p.y - 0.75f, top = p.y + 0.75f, d2 = d2 };
                if (lastPos.TryGetValue(pc.Pointer, out Vector3 was) && dt > 1e-4f)
                {
                    float vx = (p.x - was.x) / dt, vz = (p.z - was.z) / dt;
                    if (vx * vx + vz * vz < 400f) { b.vx = vx; b.vz = vz; }      // (a teleport is no push)
                }
                lastPos[pc.Pointer] = p;
                if (pc.isLocalPlayer && Math.Abs(camera.x - p.x) + Math.Abs(camera.z - p.z) < 0.6f) b.top = Math.Max(b.top, camera.y + 0.15f);
                bodies.Add(b);
            }
            if (lastPos.Count > 32) lastPos.Clear();
            if (TestPush) { TestPush = false; testUntil = now + TestSeconds; testAt = TestX != 0f || TestZ != 0f ? new Vector3(TestX, 0f, TestZ) : camera; }
            if (now < testUntil)
            {
                float ground = testAt.y;
                if (Physics.Raycast(new Vector3(testAt.x, testAt.y + 50f, testAt.z), Vector3.down, out RaycastHit hit, 120f, 1 << 10, QueryTriggerInteraction.Ignore)) { Vector3 hp = hit.point; ground = hp.y; }
                bodies.Add(new Body { x = testAt.x, z = testAt.z, feet = ground, top = ground + 1.5f });
            }
            bodies.Sort((a, b) => a.d2.CompareTo(b.d2));
            if (bodies.Count > MaxBodies) bodies.RemoveRange(MaxBodies, bodies.Count - MaxBodies);

            // the trees they are in
            foreach (var kv in active) { Tree t = kv.Value; for (int s = 0; s < Sectors; s++) { t.tx[s] = 0f; t.tz[s] = 0f; } }
            float r = BodyRadius, reachOut = BodyRadius + Influence;
            foreach (Body b in bodies)
            {
                TreeSnow.FirsNear(b.x, b.z, 8f, near);
                foreach (int i in near)
                {
                    TreeSnow.FirInfo(i, out float fx, out float fy, out float fz, out float height, out float crown);
                    if (height < 1.5f) continue;
                    float dx = b.x - fx, dz = b.z - fz, rb = (float)Math.Sqrt(dx * dx + dz * dz);
                    if (rb > crown + reachOut || b.top < fy + 0.2f || b.feet > fy + height * 0.85f) continue;
                    if (!active.TryGetValue(i, out Tree t))
                    {
                        t = new Tree { index = i, x = fx, y = fy, z = fz, height = height, crown = crown, low = b.feet, high = b.top };
                        active[i] = t;
                    }
                    if (now - t.touched > 0.5f) { t.low = b.feet; t.high = b.top; }
                    t.low = Math.Min(t.low, b.feet); t.high = Math.Max(t.high, b.top);
                    t.touched = now;
                    // each eighth's boughs where the body meets them (at the body's own distance from the trunk), pushed out
                    // of its way and dragged a little the way it goes
                    float at = Math.Max(0.3f, Math.Min(rb, crown));
                    float speed = (float)Math.Sqrt(b.vx * b.vx + b.vz * b.vz);
                    for (int s = 0; s < Sectors; s++)
                    {
                        double a = s * (2.0 * Math.PI / Sectors);
                        float ux = (float)Math.Cos(a), uz = (float)Math.Sin(a);
                        float qx = fx + ux * at - b.x, qz = fz + uz * at - b.z, d = (float)Math.Sqrt(qx * qx + qz * qz);
                        if (d >= reachOut) continue;
                        float k = 1f - d / reachOut; k = k * k * (3f - 2f * k);
                        float m = (r + 0.1f) * k;
                        float nx, nz;
                        if (d > 0.04f) { nx = qx / d; nz = qz / d; }
                        else if (speed > 0.2f) { nx = b.vx / speed; nz = b.vz / speed; }
                        else { nx = -uz; nz = ux; }
                        t.tx[s] += nx * m + b.vx * Drag * k; t.tz[s] += nz * m + b.vz * Drag * k;
                    }
                }
            }

            // the springs: towards the push, swinging back with a lag and an overshoot when it is gone
            float stiff = (float)(2.0 * Math.PI * Hz), kk = stiff * stiff, cc = 2f * Damping * stiff;
            int steps = Math.Max(1, (int)Math.Ceiling(dt / (1f / 120f)));
            float h = dt / steps;
            gone.Clear();
            foreach (var kv in active)
            {
                Tree t = kv.Value;
                float most = 0f;
                for (int s = 0; s < Sectors; s++)
                {
                    for (int n = 0; n < steps; n++)
                    {
                        t.vx[s] += (kk * (t.tx[s] - t.px[s]) - cc * t.vx[s]) * h; t.vz[s] += (kk * (t.tz[s] - t.pz[s]) - cc * t.vz[s]) * h;
                        t.px[s] += t.vx[s] * h; t.pz[s] += t.vz[s] * h;
                    }
                    // (never further than a bough bends)
                    float len = (float)Math.Sqrt(t.px[s] * t.px[s] + t.pz[s] * t.pz[s]);
                    if (len > 0.9f) { t.px[s] *= 0.9f / len; t.pz[s] *= 0.9f / len; }
                    most = Math.Max(most, Math.Abs(t.px[s]) + Math.Abs(t.pz[s]) + 0.1f * (Math.Abs(t.vx[s]) + Math.Abs(t.vz[s])));
                }
                if (now - t.touched > 0.2f && most < 0.002f) gone.Add(kv.Key);
            }
            foreach (int i in gone) active.Remove(i);

            // to the shaders: the trees nearest the camera
            send.Clear();
            foreach (var kv in active) send.Add(kv.Value);
            if (send.Count > MaxTrees) send.Sort((a, b) => ((a.x - camera.x) * (a.x - camera.x) + (a.z - camera.z) * (a.z - camera.z)).CompareTo((b.x - camera.x) * (b.x - camera.x) + (b.z - camera.z) * (b.z - camera.z)));
            int count = Math.Min(MaxTrees, send.Count);
            for (int i = 0; i < count; i++)
            {
                Tree t = send[i];
                trees[i] = new Vector4(t.x, t.low - 0.2f, t.z, t.high + 0.2f);
                for (int s = 0; s < Sectors; s++) sectors[i * Sectors + s] = new Vector4(t.px[s], 0f, t.pz[s], 0f);
            }
            int nb = 0;
            foreach (Body b in bodies)
            {
                if (nb >= MaxBodies) break;
                bodyAt[nb] = new Vector4(b.x, b.feet, b.z, BodyRadius + 0.08f);
                bodyTop[nb] = new Vector4(b.top, 0f, 0f, 0f);
                nb++;
            }
            if (count > 0 || sent)
            {
                Shader.SetGlobalFloat(idCount, count);
                Shader.SetGlobalFloat(idBodyCount, count > 0 ? nb : 0);
                if (count > 0)
                {
                    Shader.SetGlobalVectorArray(idTrees, trees); Shader.SetGlobalVectorArray(idSectors, sectors);
                    Shader.SetGlobalVectorArray(idBody, bodyAt); Shader.SetGlobalVectorArray(idBodyTop, bodyTop);
                }
                sent = count > 0;
            }
            Listed = count; Bodies = nb;
            if (Time.unscaledTime < nextState) return;
            nextState = Time.unscaledTime + 0.5f;
            State = active.Count + " firs swaying (" + count + " sent), " + nb + " bodies near" + (now < testUntil ? "; a test body at " + testAt.x.ToString("0.0") + ", " + testAt.z.ToString("0.0") : "");
        }
    }
}
