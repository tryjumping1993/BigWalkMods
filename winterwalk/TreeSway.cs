// Winter Walk: boughs that part round the players walking through them and swing back after (the user, 2026-12-13:
// "give the trees and their branches realistic interactions with the environment and the players (i.e., players should
// push branches aside as they walk realistically, and instead of clipping, branches brush up against buildings and other
// geometry)").
//
// Only the island's firs from WinterIsle.dressing (TreeSnow's list), and only those a player is in. Each body in a fir has
// two pushers there: its own, a point that follows the body on a spring (a little behind it as it moves, staying where the
// body left the crown) with a strength that springs up while the body is in the crown and back down when it has gone,
// past nothing, so the boughs swing back past where they hang; and its wake, trailing further behind it with a strength
// below nothing while it moves, so each bough it passes dips below where it hangs and bounces back. BWM/Fir (BwmCanopy.hlsl,
// BwmFirSway) moves each bough as one piece: every spray of a bough carries the bough's frame (its root's height, angle,
// length and droop: Kit.AddFir bakes it into the island firs' third UV channel), and from it, for each pusher, the shader
// works out whether the bough's lowest spray meets the body at the body's distance from the trunk (and how wide the bough is
// there: the main card widest at its middle, the side sprays fanning beyond), lifts the bough about its root until it clears
// the body's top (as far as 0.6 rad: up to the body it turns, beyond it it is carried, bending there), and swings it round
// the trunk to its own side of the body for what the lift leaves; whole within the contact's reach, fading beyond it, so a
// bough rises and settles as a body comes and goes. And no frond is drawn within EyeClip of this PC's player's eye (the
// camera is in the head). Every pass of the shader does the same, so the shadows and the depth follow. Every PC works this
// out from the players it sees: nothing is sent. (Two earlier versions moved single vertices, by one spring for each eighth
// round the trunk and then straight away from each pusher: a spray is two cards each 1.2 to 1.6 m long, and a card with
// corners either side of a body still passed through it, or was stretched across it, a frond across the neck.)
//
// Against what is there: a fir's boughs rest on the snow rather than going under it (on a slope the uphill boughs reached
// most of a metre into it: 5,664 of the 8,603 firs have ground higher than their lowest boughs' tips round them): the shader
// lifts any bough under the snow's surface to lie on it, from the island's height grid (SnowClimate's, 8 m; as a texture,
// _BwmGroundTex, relative to the tree's foot so the coarse grid only gives the rise across the crown). And short of what is
// built, or a rock: at the start of every walk each fir's crown (as far as its sprays reach: TreeSnow's `reach`, from
// WinterIsle.boughs) is tried against the colliders round it: 7 firs reach into something built. Rocks of the dressing are
// solid only while the Dresser has their cell switched on (by distance from the camera), so the firs within 150 m of the
// camera are tried again whenever it has gone 60 m (StepLocal; at Big Air 67 of them drawn in, 65 by rocks, which the
// walk's first scan at the plaza never saw). For those, rays from the trunk eight ways at three heights find how far each
// way its boughs may reach, and the shader draws those boughs in (and a little up) short of it, for the nearest eight such
// firs (_BwmReachTree, _BwmReach).
//
// Tests: Off, State, EyeClip, Wake, WakeLag, FollowHz, PressHz, Hz, Damping (live); TestPush puts a still body at
// TestX/TestZ (this PC's camera's place when 0) for TestSeconds, as if a player stood there.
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
        public static float Hz = 1.7f, Damping = 0.28f, PressHz = 2.7f, PressDamping = 0.9f, FollowHz = 2.6f, FollowDamping = 0.55f;
        public static float BodyRadius = 0.36f, Influence = 0.45f, Reach = 60f;
        public static float Wake = 0.35f, WakeLag = 0.4f;      // the wake's pull below where boughs hang (a share of the lift) and how far it trails
        public static float EyeClip = 0.35f;      // no frond drawn within this of this PC's player's eye (0: none; for shots from outside)
        public static bool TestPush; public static float TestX, TestZ, TestSeconds = 3f;
        // For tests: TestScan counts the firs whose crowns reach into something built (a collider of a pack's, not the
        // ground, the dressing, a trigger or anything over 40 m), into Scan and Z:\Temp\claude\BigWalkMods\tree-clips.txt
        public static bool TestScan; public static string Scan = "";
        public static bool NoGround, NoReach;      // (for tests: the boughs go under the snow, or through what is built, as before)
        public static int Listed, Bodies;

        const int MaxTrees = 16, Sectors = 8, MaxBodies = 4, Pushers = 6;

        sealed class Pusher
        {
            public long body; public bool here, wake;
            public float aim = 1f;                 // the strength it springs to while its body is there
            public float x, z, vx, vz, s, sv;      // where it is and how fast it moves; its strength and how fast that changes
            public float tx, tz, top;              // where its body is, and the height of its top
        }
        sealed class Tree
        {
            public int index; public float x, y, z, height, crown, low, high, touched;
            public readonly List<Pusher> pushers = new List<Pusher>();
        }
        struct Body { public float x, z, feet, top, vx, vz, d2; public long key; }

        static readonly Dictionary<int, Tree> active = new Dictionary<int, Tree>();
        static readonly List<int> near = new List<int>();
        static readonly List<Body> bodies = new List<Body>();
        static readonly Dictionary<IntPtr, Vector3> lastPos = new Dictionary<IntPtr, Vector3>();
        static readonly List<Tree> send = new List<Tree>();
        static readonly List<int> gone = new List<int>();
        static Il2CppStructArray<Vector4> trees, sectors;
        static int idCount, idTrees, idSectors, idEye;
        static bool sent;
        static float testUntil, nextState;
        static Vector3 testAt;

        static int scanAt = -1, scannedGen = -1;
        static readonly HashSet<int> flagged = new HashSet<int>();
        sealed class Limits { public int index; public float x, y, z, height; public readonly float[] limit = new float[24]; }
        static readonly Dictionary<int, Limits> reaches = new Dictionary<int, Limits>();      // by fir (a rescan replaces its own)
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
        static Limits Rays(int index)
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
            return r;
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
                foreach (Limits r in reaches.Values) { float dx = r.x - camera.x, dz = r.z - camera.z; if (dx * dx + dz * dz < 150f * 150f) reachSend.Add(r); }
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
        // Whether a fir's crown (spheres at 0.25 and 0.5 of its height, as far as its sprays reach) meets something built or a
        // rock of the dressing switched on now (the Dresser switches its cells by distance from the camera), and whether the
        // ground round it stands over its lowest boughs' tips
        static readonly HashSet<int> seen = new HashSet<int>();
        static bool Probe(int i, bool count, out bool built, out bool rocky, out string what, out Vector3 rockAt, out bool groundOver)
        {
            built = false; rocky = false; what = ""; rockAt = default; groundOver = false;
            TreeSnow.FirInfo(i, out float x, out float y, out float z, out float height, out float crown);
            if (height < 1.5f) return false;
            seen.Clear();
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
                    if (dressing != null && ct.IsChildOf(dressing))
                    {
                        string pn = ct.parent != null ? ct.parent.name : "";
                        if ((nm.StartsWith("rock") || pn.StartsWith("rock")) && up < 0.3f && !rocky) { rocky = true; rockAt = ct.position; if (!built) what = nm; }
                        continue;
                    }
                    Bounds bb = col.bounds; Vector3 ext = bb.extents;
                    if (ext.x > 20f || ext.y > 20f || ext.z > 20f) continue;
                    built = true; what = nm;
                    if (count) { scanColliders++; scanNames[nm] = scanNames.TryGetValue(nm, out int k) ? k + 1 : 1; }
                }
            }
            if (count)
                for (int k = 0; k < 8; k++)
                {
                    double a = k * Math.PI / 4.0;
                    Vector3 from = new Vector3(x + (float)Math.Cos(a) * crown * 0.9f, y + 6f, z + (float)Math.Sin(a) * crown * 0.9f);
                    if (Physics.Raycast(from, Vector3.down, out RaycastHit g, 12f, 1 << 10, QueryTriggerInteraction.Ignore) && g.collider.name.StartsWith("Island ", StringComparison.Ordinal))
                    { Vector3 gp = g.point; if (gp.y > y + 0.35f + 0.04f * height) { groundOver = true; break; } }
                }
            return built || rocky;
        }

        // Round the camera, as it goes: the walk's first scan finds the rocks of the dressing switched on where it ran (where
        // the player first came onto the isle), and none further off, since the Dresser switches its cells on by distance from
        // the camera (it found 8, 32 or 231 firs into rocks by where it ran). So once the camera is LocalStep from where the
        // last look was (or a second or two after a jump, when the cells round the new place have woken), the firs within
        // LocalRadius are tried again (every tier is on within the Dresser's NearAll 200 m), a few hundred a frame, and their
        // limits replaced; SendReach sends only firs within 150 m anyway
        public static float LocalRadius = 150f, LocalStep = 60f;
        public static string Local = "";
        static readonly List<int> localList = new List<int>();
        static int localAt = -1, localDrawn, localRocks, localBuilt;
        static Vector3 localCenter = new Vector3(1e9f, 0f, 1e9f), lastCamera = new Vector3(1e9f, 0f, 1e9f);
        static float localDueAt = -1f;
        static void StepLocal(Vector3 camera)
        {
            float now = Time.time;
            float jx = camera.x - lastCamera.x, jz = camera.z - lastCamera.z;
            if (jx * jx + jz * jz > 30f * 30f) localDueAt = now + 2f;      // (a jump: let the dressing round the new place wake first)
            lastCamera = camera;
            if (localAt < 0)
            {
                if (localDueAt > 0f) { if (now < localDueAt) return; }
                else { float dx = camera.x - localCenter.x, dz = camera.z - localCenter.z; if (dx * dx + dz * dz < LocalStep * LocalStep) return; }
                localDueAt = -1f;
                localCenter = camera;
                TreeSnow.FirsNear(camera.x, camera.z, LocalRadius, localList);
                localAt = 0; localDrawn = 0; localRocks = 0; localBuilt = 0;
            }
            int end = Math.Min(localList.Count, localAt + 250);
            for (; localAt < end; localAt++)
            {
                int i = localList[localAt];
                TreeSnow.FirInfo(i, out float x, out float y, out float z, out float height, out float crown);
                float dx = x - localCenter.x, dz = z - localCenter.z;
                if (dx * dx + dz * dz > LocalRadius * LocalRadius) continue;
                if (Probe(i, false, out bool built, out bool rocky, out string what, out Vector3 rockAt, out bool groundOver))
                { reaches[i] = Rays(i); localDrawn++; if (built) localBuilt++; else localRocks++; }
                else reaches.Remove(i);
            }
            if (localAt < localList.Count) return;
            localAt = -1;
            Local = "round " + localCenter.x.ToString("0") + ", " + localCenter.z.ToString("0") + ": " + localDrawn + " firs within " + LocalRadius.ToString("0") + " m drawn in short of what is there (" + localBuilt + " built, " + localRocks + " rocks); " + reaches.Count + " in all";
        }

        static readonly List<string> scanHits = new List<string>();
        static readonly Dictionary<string, int> scanNames = new Dictionary<string, int>();
        static int scanTrees, scanColliders, scanRocks, scanGround;
        static Transform dressing;
        static void StepScan()
        {
            // every walk (the packs' buildings can change with them), and on TestScan
            if (TestScan || scannedGen != WalkRuntime.Generation) { TestScan = false; scannedGen = WalkRuntime.Generation; scanAt = 0; scanHits.Clear(); scanNames.Clear(); flagged.Clear(); reaches.Clear(); localCenter = new Vector3(1e9f, 0f, 1e9f); localAt = -1; scanTrees = 0; scanColliders = 0; scanRocks = 0; scanGround = 0; Scan = "scanning"; }
            if (scanAt < 0) return;
            if (dressing == null) { GameObject d = GameObject.Find("Winter Dressing"); dressing = d != null ? d.transform : null; }
            int n = TreeSnow.FirCount, end = Math.Min(n, scanAt + 1500);
            for (int i = scanAt; i < end; i++)
            {
                if (!Probe(i, true, out bool built, out bool rocky, out string what, out Vector3 rockAt, out bool groundOver)) { if (groundOver) scanGround++; continue; }
                if (groundOver) scanGround++;
                if (rocky) scanRocks++;
                flagged.Add(i);
                TreeSnow.FirInfo(i, out float x, out float y, out float z, out float height, out float crown);
                if (built) scanTrees++;
                if (scanHits.Count < 600) scanHits.Add(x.ToString("0.0") + "\t" + z.ToString("0.0") + "\t" + height.ToString("0.0") + "\t" + crown.ToString("0.0") + "\t"
                    + (built ? what : "rock " + what + " at " + rockAt.x.ToString("0.0") + " " + rockAt.z.ToString("0.0")));
            }
            scanAt = end;
            if (scanAt < n) { Scan = "scanning " + scanAt + " of " + n; return; }
            scanAt = -1;
            foreach (int f in flagged) reaches[f] = Rays(f);
            var top = new List<KeyValuePair<string, int>>(scanNames);
            top.Sort((a, b) => b.Value.CompareTo(a.Value));
            var sb = new System.Text.StringBuilder();
            sb.Append(reaches.Count + " firs drawn in short of what is there; " + scanTrees + " of " + n + " firs reach into something built (" + scanColliders + " touches); " + scanRocks + " into a rock of the dressing switched on now (rocks are looked for again round the camera as it goes); " + scanGround + " have ground higher than their lowest boughs' tips round them; built, by what:");
            for (int i = 0; i < Math.Min(12, top.Count); i++) sb.Append(" " + top[i].Key + " " + top[i].Value + ",");
            Scan = sb.ToString();
            try { System.IO.File.WriteAllText(@"Z:\Temp\claude\BigWalkMods\tree-clips.txt", Scan + "\n" + string.Join("\n", scanHits)); } catch (Exception) { }
            Plugin.L.LogInfo("Winter Walk: tree sway: " + Scan.Substring(0, Math.Min(Scan.Length, 300)));
        }

        internal static void Tick(Vector3 camera, bool ready)
        {
            if (trees == null)
            {
                trees = new Il2CppStructArray<Vector4>(MaxTrees); sectors = new Il2CppStructArray<Vector4>(MaxTrees * Pushers);
                idCount = Shader.PropertyToID("_BwmSwayCount"); idTrees = Shader.PropertyToID("_BwmSwayTree"); idSectors = Shader.PropertyToID("_BwmSwayPush");
                idEye = Shader.PropertyToID("_BwmEye");
                reachTree = new Il2CppStructArray<Vector4>(8); reachData = new Il2CppStructArray<Vector4>(48);
                idReachCount = Shader.PropertyToID("_BwmReachCount"); idReachTree = Shader.PropertyToID("_BwmReachTree"); idReachData = Shader.PropertyToID("_BwmReach");
                idGroundOn = Shader.PropertyToID("_BwmGroundOn"); idGroundTex = Shader.PropertyToID("_BwmGroundTex");
            }
            if (ready) Ground();
            Shader.SetGlobalFloat(idGroundOn, !Off && !NoGround && ready && groundTex != null ? 1f : 0f);
            if (ready && !Off) SendReach(camera); else if (reachSent) { Shader.SetGlobalFloat(idReachCount, 0f); reachSent = false; }
            if (ready) StepScan();
            if (ready && scanAt < 0 && !Off) StepLocal(camera);
            Shader.SetGlobalVector(idEye, new Vector4(camera.x, camera.y, camera.z, !Off && ready ? EyeClip : 0f));
            if (Off || !ready)
            {
                if (sent) { Shader.SetGlobalFloat(idCount, 0f); sent = false; }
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
                var b = new Body { x = p.x, z = p.z, feet = p.y - 0.75f, top = p.y + 0.75f, d2 = d2, key = pc.Pointer.ToInt64() };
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
                bodies.Add(new Body { x = testAt.x, z = testAt.z, feet = ground, top = ground + 1.5f, key = -1 });
            }
            bodies.Sort((a, b) => a.d2.CompareTo(b.d2));
            if (bodies.Count > MaxBodies) bodies.RemoveRange(MaxBodies, bodies.Count - MaxBodies);

            // the trees they are in, and their pushers there
            foreach (var kv in active) foreach (Pusher q in kv.Value.pushers) q.here = false;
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
                    // two pushers a body: its own, and its wake further behind it, which pulls the boughs it has just passed a
                    // little below where they hang, so each bounces as the body goes by (no wake while it stands)
                    float speed = (float)Math.Sqrt(b.vx * b.vx + b.vz * b.vz);
                    for (int w = 0; w < 2; w++)
                    {
                        long key = w == 0 ? b.key : b.key ^ 0x5bd1e995L;
                        Pusher q = null;
                        foreach (Pusher o in t.pushers) if (o.body == key) { q = o; break; }
                        if (q == null)
                        {
                            if (w == 1 && speed < 0.3f) continue;
                            if (t.pushers.Count >= Pushers) { Pusher weakest = t.pushers[0]; foreach (Pusher o in t.pushers) if (Math.Abs(o.s) < Math.Abs(weakest.s)) weakest = o; t.pushers.Remove(weakest); }
                            q = new Pusher { body = key, wake = w == 1, x = b.x, z = b.z, top = b.top };
                            t.pushers.Add(q);
                        }
                        q.here = true;
                        q.aim = w == 0 ? 1f : -Wake * Math.Min(1f, speed / 1.6f);
                        q.tx = b.x; q.tz = b.z; q.top = b.top;      // (the point follows the body; where it left the crown it stays)
                    }
                }
            }

            // the springs: each pusher's point after its body, its strength up while the body is there and back down after,
            // past nothing (the boughs swing back past where they hang)
            float follow = (float)(2.0 * Math.PI * FollowHz), kf = follow * follow, cf = 2f * FollowDamping * follow;
            float trail = (float)(2.0 * Math.PI * FollowHz * WakeLag), kw = trail * trail, cw = 2f * 0.75f * trail;
            float stiff = (float)(2.0 * Math.PI * Hz), ks = stiff * stiff, cs = 2f * Damping * stiff;
            float press = (float)(2.0 * Math.PI * PressHz), kIn = press * press, cIn = 2f * PressDamping * press;
            int steps = Math.Max(1, (int)Math.Ceiling(dt / (1f / 120f)));
            float h = dt / steps;
            gone.Clear();
            foreach (var kv in active)
            {
                Tree t = kv.Value;
                for (int k = t.pushers.Count - 1; k >= 0; k--)
                {
                    Pusher q = t.pushers[k];
                    // (pressed by a body the boughs follow it, well damped: they lie against it; let go they spring back past
                    // where they hang and swing to rest)
                    float aimS = q.here ? q.aim : 0f, kq = q.here ? kIn : ks, cq = q.here ? cIn : cs;
                    float kp = q.wake ? kw : kf, cp = q.wake ? cw : cf;
                    for (int n = 0; n < steps; n++)
                    {
                        if (q.here)
                        {
                            q.vx += (kp * (q.tx - q.x) - cp * q.vx) * h; q.vz += (kp * (q.tz - q.z) - cp * q.vz) * h;
                            q.x += q.vx * h; q.z += q.vz * h;
                        }
                        q.sv += (kq * (aimS - q.s) - cq * q.sv) * h;
                        q.s += q.sv * h;
                    }
                    if (!q.here && Math.Abs(q.s) < 0.004f && Math.Abs(q.sv) < 0.02f) t.pushers.RemoveAt(k);
                }
                if (t.pushers.Count == 0 && now - t.touched > 0.2f) gone.Add(kv.Key);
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
                for (int k = 0; k < Pushers; k++)
                    sectors[i * Pushers + k] = k < t.pushers.Count ? new Vector4(t.pushers[k].x, t.pushers[k].z, t.pushers[k].s, t.pushers[k].top) : Vector4.zero;
            }
            int nb = bodies.Count;
            if (count > 0 || sent)
            {
                Shader.SetGlobalFloat(idCount, count);
                if (count > 0) { Shader.SetGlobalVectorArray(idTrees, trees); Shader.SetGlobalVectorArray(idSectors, sectors); }
                sent = count > 0;
            }
            Listed = count; Bodies = nb;
            if (Time.unscaledTime < nextState) return;
            nextState = Time.unscaledTime + 0.5f;
            int pushers = 0; foreach (var kv in active) pushers += kv.Value.pushers.Count;
            State = active.Count + " firs swaying (" + count + " sent, " + pushers + " pushers), " + nb + " bodies near" + (now < testUntil ? "; a test body at " + testAt.x.ToString("0.0") + ", " + testAt.z.ToString("0.0") : "");
        }
    }
}
