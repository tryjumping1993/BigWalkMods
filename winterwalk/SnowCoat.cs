// Winter Walk: snow on the players, and the players' bodies in the snow (2026-12-13; the user: "further improving players'
// interactions with the snow to make it more dynamic and life like").
//
// The game's players are built of rigid parts: a head, a torso and a bottom (balls stacked like a snowman's), two hands
// (small balls) and two feet, each its own mesh, with limbs the game bends in a shader between them. For every player this
// PC sees, Winter Walk keeps how much snow lies on each part, in three patches, each a load and a direction in the part's
// own frame (so snow stays where it landed as the part turns):
//   - the top: snowfall settles on whatever faces up, quickly in a storm, slowly in the island's ordinary light snow, less
//     under the firs, not at all under a roof; a fir brushed past drops its snow on the player (TreeSnow);
//   - the windward side: a blizzard plasters the side that faces the wind;
//   - the pressed patch: a part pressed into the snow (a seat, a hand put down, a head lying in it) comes up white, and
//     feet that go deep into fresh powder (SnowSteps) or through a drift (SnowEffects) come out caked.
// It comes off again: a jump or a landing shakes it off, a sprint a little, speed (skis, a vehicle, a flier) strips it,
// waving shakes it off the hands, a part tipped over sheds its cap, and as it goes it falls as crumbs and powder
// (SnowSpray). It melts under a roof (in a few tens of seconds), slowly in sunshine, and off the island; the sea washes it
// off. BWM/SnowCoat (the island's pack, "Snow Effects/Snow Coat") draws each part again where snow lies on it.
//
// And the other way round, the parts that touch the snow press it: every few hundredths of a second each ball of every
// player on the island's snow is tested against the snow under it; a ball resting on it (sitting, a fall's daze, lying
// down, a hand put down) presses a round hollow with a rim of pushed snow into the footprints' fine window (SnowSteps) and
// a dent into the kept and shared tracks (SnowTrails), and drags a groove if it slides. A seated player treads no trough
// and lays no footprints meanwhile (SnowTrails asks Seated). A landing from a jump or a fall presses the feet deeper
// (SnowSteps asks Impact), dents the snow round them and throws it up (SnowSpray).
//
// Nothing is sent: every PC works this out from the players it sees and the island's shared weather, so friends see
// nearly the same. Tests (the companion's set/get): SnowCoat.State, Last; TestTop / TestSide / TestLow (0..1 holds every
// player's patch at that load; -1 lets go); TestSelf (this PC's own player drawn whole, as others see it, for shots from
// outside); Off.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WinterWalk
{
    // Runs SnowCoat once a frame, after the players have moved (its own line in the debug log's timings)
    public class SnowCoatDriver : MonoBehaviour
    {
        public SnowCoatDriver(IntPtr ptr) : base(ptr) { }
        void LateUpdate()
        {
            using (Diag.Time("snow coat"))
            {
                Camera cam = Camera.main;
                Vector3 c = cam != null ? cam.transform.position : Vector3.zero;
                bool isle = cam != null && c.x > Dresser.X0 - 100f && c.x < Dresser.X1 + 100f && c.z > Dresser.Z0 - 100f && c.z < Dresser.Z1 + 100f;
                SnowCoat.Tick(cam, SnowTrails.InWalk && SnowClimate.Loaded && !SnowClimate.Paused, isle);
            }
            using (Diag.Time("snow sounds")) SnowSounds.Tick();      // (the island's snow sounds like snow underfoot)
        }

        // For lining up a recorded clip's sound and picture: the screen white for SnowSounds.Flash frames
        static Texture2D white;
        void OnGUI()
        {
            if (SnowSounds.Flash <= 0) return;
            try
            {
                if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); white.hideFlags = HideFlags.HideAndDontSave; }
                GUI.depth = -20000;
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), white);
                if (Event.current != null && Event.current.type == EventType.Repaint) SnowSounds.Flash--;
            }
            catch (Exception) { SnowSounds.Flash = 0; }
        }
    }

    public static class SnowCoat
    {
        // ---- live ----
        public static bool Off, TestSelf;
        public static float FillStorm = 70f;      // seconds standing in a full storm in the open for a head's cap to reach 63 %
        public static float FillLight = 540f;    // ... in the island's ordinary light snowfall
        public static float WindFill = 80f;       // ... for a full blizzard to plaster the windward side
        public static float MeltIndoors = 35f;    // seconds under a roof for the snow to go to 37 %
        public static float MeltSun = 420f;       // ... outdoors in full sun with no snowfall
        public static float MeltAway = 60f;       // ... off the island
        public static float WalkShed = 0.004f, SprintShed = 0.05f;  // shares lost a second on foot
        public static float JumpShed = 0.45f;     // the share of a cap a jump's take-off throws off
        public static float Strip = 6f;           // m/s: faster than this the air strips the snow (skis, vehicles, fliers)
        public static float WaveShed = 3f;        // a hand moving faster than 2.2 m/s about its body loses its snow at this rate
        public static float ContactGap = 0.04f;   // a ball this near the snow's surface rests on it
        public static float Reach = 90f;          // drawn within this of the camera
        public static float TestTop = -1f, TestSide = -1f, TestLow = -1f;
        public static string State = "not started", Last = "";
        public static int Sheds, Dumps, Presses, Landings, Drawn;

        // ---- the parts ----
        const int Head = 0, Torso = 1, Bottom = 2, HandL = 3, HandR = 4, FootL = 5, FootR = 6, Slots = 7;
        static readonly float[] TopExposure = { 1f, 0.55f, 0.8f, 0.65f, 0.65f, 0.25f, 0.25f };
        static readonly float[] SideExposure = { 1f, 0.7f, 1f, 0.6f, 0.6f, 0.35f, 0.35f };
        static readonly float[] Thickness = { 0.034f, 0.022f, 0.04f, 0.016f, 0.016f, 0.018f, 0.018f };
        static readonly float[] Mass = { 1f, 0.6f, 1.4f, 0.3f, 0.3f, 0.3f, 0.3f };      // how much falls off it (particles)
        static readonly float[] PressMm = { 20f, 26f, 34f, 18f, 18f, 0f, 0f };            // a resting ball's hollow in settled snow (mm)
        static readonly float[] PressFresh = { 0.5f, 0.6f, 0.7f, 0.5f, 0.5f, 0f, 0f };    // ... and this share of the fresh snow
        static readonly float[] LowMost = { 0.6f, 0.6f, 0.55f, 0.6f, 0.6f, 1f, 1f };      // a part pressed into the snow takes it only where it touched

        sealed class View
        {
            public Transform t; public Renderer source; public bool local;
            public GameObject coat; public MeshRenderer renderer;      // ours: a child of the part, drawn with BWM/SnowCoat
            public MaterialPropertyBlock block;
            public bool on;
        }
        sealed class Slot
        {
            public Transform real;          // the part as the body has it (the frame the patches are kept in)
            public float radius;            // its ball's radius (m)
            public Vector3 topDir = Vector3.up, sideDir = Vector3.right, lowDir = Vector3.down;      // in the real part's frame
            public float top, side, low;
            public float wasTop, wasSide, wasLow;      // at the start of this frame (what went shows as falling snow)
            public Vector3 lastPos; public bool havePos; public float speed;      // the part's own speed, for waving
            public bool touching; public float markX, markZ; public bool marked; public float touchSince;
            public float peak; public int era;      // the most snow it has held since it was last nearly bare; a new era after that: the next coat's clumps lie elsewhere
            public readonly List<View> views = new List<View>();
        }
        sealed class Body
        {
            public PlayerCharacter pc; public bool local; public float seed;
            public readonly Slot[] slots = new Slot[Slots];
            public float nextLook, nextRoof, nextTouch;
            public bool roofed;
            public Vector3 last; public bool haveLast; public float vy, vx, vz, speed;
            public bool grounded; public float air, fall;
            public float impactAt = -9f, impact;
            public float seatedUntil;
            public float wet;
            public float lastSeen;
            public bool looked;
            public float lodSize, lodLast = -1f;      // the player's LOD group: its size and its last level's screen height (beyond, the game draws none of it)
            public int gen;                            // materialGen when its parts were looked for
        }
        static readonly Dictionary<IntPtr, Body> bodies = new Dictionary<IntPtr, Body>();
        static Material material;
        static int materialGen;      // counts the coat's material being found anew (a pack reload): bodies drawn with an older one look again
        static float nextBind, nextState;
        static int idTop, idSide, idLow, idInfo;
        static bool failed;

        // ---- asked by the others ----

        // SnowFall: the players within 'reach' of the camera, nearest first, at most 8: their feet and body's radius, their
        // speed and height (the falling snow lands on them and goes round them)
        static readonly List<KeyValuePair<float, Body>> near = new List<KeyValuePair<float, Body>>();
        internal static int Nearest(Vector3 c, float reach, Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector4> at, Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector4> vel)
        {
            if (Off || bodies.Count == 0) return 0;
            near.Clear();
            foreach (var kv in bodies)
            {
                Body b = kv.Value;
                if (!b.haveLast) continue;
                float dx = b.last.x - c.x, dz = b.last.z - c.z, d = dx * dx + dz * dz;
                if (d < reach * reach) near.Add(new KeyValuePair<float, Body>(d, b));
            }
            near.Sort((p, q) => p.Key.CompareTo(q.Key));
            int n = Math.Min(8, near.Count);
            for (int i = 0; i < n; i++)
            {
                Body b = near[i].Value;
                // (seated, the body is a ball on the ground: lower and shorter)
                bool seated = Time.time < b.seatedUntil;
                at[i] = new Vector4(b.last.x, b.last.y - 0.75f, b.last.z, 0.27f);
                // (this PC's own player pushes no air: the camera is in its head, and the push aside, a seventh of its speed
                // a metre ahead, would bend every flake coming at the eye; nobody has watched that, so the view is left as it was)
                vel[i] = b.local ? new Vector4(0f, 0f, 0f, seated ? 0.95f : 1.45f) : new Vector4(b.vx, b.vy, b.vz, seated ? 0.95f : 1.45f);
            }
            return n;
        }

        // Is this character sitting (or lying) in the snow, its bottom resting on it? (SnowTrails: no trough, no path prints)
        internal static bool Seated(IntPtr who) => bodies.TryGetValue(who, out Body b) && Time.time < b.seatedUntil;

        // How hard this character has just landed (0 none .. 1.5), for a quarter of a second after it (SnowSteps: deeper prints)
        internal static float Impact(IntPtr who) => bodies.TryGetValue(who, out Body b) && Time.time - b.impactAt < 0.3f ? b.impact : 0f;

        // SnowSteps: a foot set down 'depth' millimetres into the snow (the print's depth), or on ground with none
        internal static void Stepped(IntPtr who, Vector3 foot, float depthMm, bool onSnow, float fresh)
        {
            if (Off || !bodies.TryGetValue(who, out Body b)) return;
            Slot s = Nearer(b, FootL, FootR, foot);
            if (s == null) return;
            if (onSnow && fresh > 20f && depthMm > 30f)
            {
                // deep powder falls in over the foot and packs on it
                float gain = Math.Min(0.4f, (depthMm - 30f) / 150f * 0.35f + fresh / 400f);
                AddLow(s, b, gain, Vector3.down);
            }
            else s.low *= onSnow ? 0.93f : 0.85f;      // stamped off on packed snow, more on bare ground or a floor
        }

        // SnowEffects: wading through a standing drift this deep (m) at this speed
        internal static void Waded(IntPtr who, float drift)
        {
            if (Off || !bodies.TryGetValue(who, out Body b)) return;
            float dt = Math.Min(Time.deltaTime, 0.1f);
            for (int k = FootL; k <= FootR; k++) if (b.slots[k] != null) AddLow(b.slots[k], b, dt * 1.2f * Math.Min(1f, drift / 0.3f), Vector3.down);
            // a drift over the knees packs against the bottom ball's underside and front
            if (drift > 0.3f && b.slots[Bottom] != null) AddLow(b.slots[Bottom], b, dt * 0.8f * Math.Min(1f, (drift - 0.3f) / 0.4f), new Vector3(b.vx, -1.2f, b.vz));
        }

        // TreeSway: where a player's head really is (lower when they crouch or sit)
        internal static bool HeadOf(IntPtr who, out Vector3 at)
        {
            at = default;
            if (Off || !bodies.TryGetValue(who, out Body b)) return false;
            Slot s = b.slots[Head];
            if (s == null || s.real == null) return false;
            at = s.real.position;
            return true;
        }

        // Breath: what it needs of a player the coat follows (the head's ball, the body's movement, a roof over it)      // (snow-air)
        internal static bool Breather(IntPtr who, out Vector3 head, out float radius, out float vx, out float vy, out float vz, out float speed, out bool roofed, out bool local)      // (snow-air)
        {      // (snow-air)
            head = default; radius = 0f; vx = vy = vz = speed = 0f; roofed = false; local = false;      // (snow-air)
            if (Off || !bodies.TryGetValue(who, out Body b)) return false;      // (snow-air)
            Slot s = b.slots[Head];      // (snow-air)
            if (s == null || s.real == null) return false;      // (snow-air)
            head = s.real.position; radius = s.radius; vx = b.vx; vy = b.vy; vz = b.vz; speed = b.speed; roofed = b.roofed; local = b.local;      // (snow-air)
            return true;      // (snow-air)
        }      // (snow-air)

        // TreeSnow: a fir brushed past dropped this many clumps of snow (its crown's load 0..1) on the player standing at
        // dx, dz from its trunk
        internal static void Dumped(IntPtr who, int clumps, float load, float dx, float dz)
        {
            if (Off || !bodies.TryGetValue(who, out Body b)) return;
            float amount = Math.Min(0.85f, 0.16f * clumps * load);
            if (amount < 0.02f) return;
            Vector3 toTree = new Vector3(-dx, 0f, -dz);
            for (int k = Head; k <= HandR; k++)
            {
                Slot s = b.slots[k];
                if (s == null || s.real == null) continue;
                AddTop(s, amount * TopExposure[k] * (k == Head ? 1.1f : 1f), Vector3.up);
                AddSide(s, amount * 0.35f * SideExposure[k], toTree);
            }
            Dumps++;
            Last = "a fir dropped " + clumps + " clumps on a player (" + amount.ToString("0.00") + ")";
        }

        static Slot Nearer(Body b, int a, int c, Vector3 at)
        {
            Slot sa = b.slots[a], sc = b.slots[c];
            if (sa == null || sa.real == null) return sc;
            if (sc == null || sc.real == null) return sa;
            return (sa.real.position - at).sqrMagnitude <= (sc.real.position - at).sqrMagnitude ? sa : sc;
        }

        // ---- the loads ----
        static Vector3 Local(Slot s, Vector3 world)
        {
            Vector3 d = s.real.InverseTransformDirection(world);
            float l = d.magnitude;
            return l > 1e-5f ? d / l : Vector3.up;
        }
        static void Blend(ref Vector3 dir, float load, Vector3 add, float gain)
        {
            Vector3 d = load > 0.005f ? dir * load + add * gain : add;
            float l = d.magnitude;
            if (l > 1e-5f) dir = d / l;
        }
        static void AddTop(Slot s, float gain, Vector3 worldDir)
        {
            if (gain <= 0f || s.real == null) return;
            gain *= 1f - s.top;
            Blend(ref s.topDir, s.top, Local(s, worldDir), gain);
            s.top = Math.Min(1f, s.top + gain);
        }
        static void AddSide(Slot s, float gain, Vector3 worldDir)
        {
            if (gain <= 0f || s.real == null || worldDir.sqrMagnitude < 1e-6f) return;
            gain *= 1f - s.side;
            Blend(ref s.sideDir, s.side, Local(s, worldDir), gain);
            s.side = Math.Min(1f, s.side + gain);
        }
        static void AddLow(Slot s, Body b, float gain, Vector3 worldDir)
        {
            if (gain <= 0f || s.real == null || worldDir.sqrMagnitude < 1e-6f) return;
            gain *= 1f - s.low;
            Blend(ref s.lowDir, s.low, Local(s, worldDir), gain);
            s.low = Math.Min(1f, s.low + gain);
        }

        // ---- finding a player's parts ----
        // Each part's first LOD1 mesh (the head 623 corners, a ball 2,415: the LOD0 balls are 33,000) gets a child of ours
        // drawn with BWM/SnowCoat: a child, so it is drawn wherever the game has put the part by the time the frame is drawn
        // (the game sets the hands and feet late in the frame), and the player's LOD group, which lists only the game's own
        // renderers, leaves it alone. The snow's patches stay in the slot when its parts are looked for again.
        static void Look(Body b)
        {
            for (int k = 0; k < Slots; k++)
            {
                Slot s = b.slots[k];
                if (s == null) continue;
                foreach (View v in s.views) if (v.coat != null) UnityEngine.Object.Destroy(v.coat);
                s.views.Clear(); s.real = null;
            }
            // (a seated player's body is in the seat's pose, not under the player's own object)
            Transform body = b.pc.kernal;
            Component root = body != null && !body.IsChildOf(b.pc.transform) ? (Component)body : b.pc;
            foreach (Component c in root.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<MeshRenderer>(), true))
            {
                MeshRenderer r = c != null ? c.TryCast<MeshRenderer>() : null;
                if (r == null) continue;
                Transform t = r.transform;
                string n = t.name;
                if (n.IndexOf("LOD1", StringComparison.Ordinal) < 0 || n.StartsWith("BWM", StringComparison.Ordinal)) continue;
                Transform parent = t.parent;
                string pn = parent != null ? parent.name : "";
                bool local = n.IndexOf("local", StringComparison.Ordinal) >= 0;
                int k = -1;
                if (n.StartsWith("head_mesh", StringComparison.Ordinal)) k = Head;
                else if (n.EndsWith("torso", StringComparison.Ordinal)) k = Torso;
                else if (n.EndsWith("bottom", StringComparison.Ordinal)) k = Bottom;
                else if (n.StartsWith("foot_mesh", StringComparison.Ordinal)) k = n.EndsWith("left", StringComparison.Ordinal) ? FootL : FootR;
                else if (n.StartsWith("BodyBall", StringComparison.Ordinal))
                {
                    if (pn == "left_hand_mesh" || pn.EndsWith("_L", StringComparison.Ordinal)) k = HandL;
                    else if (pn == "right_hand_mesh" || pn.EndsWith("_R", StringComparison.Ordinal)) k = HandR;
                }
                if (k < 0) continue;
                MeshFilter mf = t.GetComponent<MeshFilter>();
                Mesh mesh = mf != null ? mf.sharedMesh : null;
                if (mesh == null) continue;
                Slot s = b.slots[k];
                if (s == null) b.slots[k] = s = new Slot();
                if (!local && s.real == null)
                {
                    s.real = t;
                    Vector3 e = mesh.bounds.extents, ls = t.lossyScale;
                    s.radius = Math.Max(0.02f, Math.Max(e.x, Math.Max(e.y, e.z)) * Math.Abs(ls.x));
                }
                var go = new GameObject("BWM Snow Coat");
                go.layer = t.gameObject.layer;
                go.transform.SetParent(t, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer mine = go.AddComponent<MeshRenderer>();
                mine.sharedMaterial = material;      // (one material for its first submesh: the head's second is its eyes)
                mine.shadowCastingMode = ShadowCastingMode.Off;
                mine.receiveShadows = false;
                mine.lightProbeUsage = LightProbeUsage.Off;
                mine.reflectionProbeUsage = ReflectionProbeUsage.Off;
                mine.enabled = false;
                s.views.Add(new View { t = t, source = r, local = local, coat = go, renderer = mine, block = new MaterialPropertyBlock() });
            }
            // (a part seen only in its local, first-person form keeps its patches in that form's frame)
            for (int k = 0; k < Slots; k++)
            {
                Slot s = b.slots[k];
                if (s != null && s.real == null && s.views.Count > 0) { s.real = s.views[0].t; s.radius = 0.1f; }
            }
            b.looked = true;
            b.gen = materialGen;
            // how far off the game stops drawing the player at all (its LOD group lists only its own renderers: ours would
            // go on drawing the snow alone)
            try
            {
                LODGroup g = b.pc.GetComponent<LODGroup>();
                var lods = g != null ? g.GetLODs() : null;
                if (lods != null && lods.Length > 0) { b.lodSize = g.size; b.lodLast = lods[lods.Length - 1].screenRelativeTransitionHeight; }
            }
            catch (Exception) { b.lodLast = -1f; }
        }

        // ---- every frame, from SnowTrails (after it has followed every player) ----
        internal static void Tick(Camera cam, bool walk, bool isle)
        {
            if (Off || failed || !walk || Plugin.SnowOnPlayers == null || !Plugin.SnowOnPlayers.Value)
            {
                if (bodies.Count > 0) { RestoreSelf(); foreach (var kv in bodies) Drop(kv.Value); bodies.Clear(); }
                State = Off ? "off" : failed ? State : walk ? "off (config: [General] SnowOnPlayers)" : "no walk";
                return;
            }
            try { Step(cam, isle); }
            catch (Exception e)
            {
                failed = true;
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                Plugin.L.LogWarning("Winter Walk: snow on players " + State);
                RestoreSelf();
                foreach (var kv in bodies) Drop(kv.Value);
                bodies.Clear();
            }
        }

        static bool Bind()
        {
            if (material != null) return true;
            if (Time.unscaledTime < nextBind) return false;
            nextBind = Time.unscaledTime + 3f;
            Transform found = WalkRuntime.PackChild("Snow Effects");
            Transform coat = found != null ? found.Find("Snow Coat") : null;
            MeshRenderer r = coat != null ? coat.GetComponent<MeshRenderer>() : null;
            material = r != null ? r.sharedMaterial : null;
            if (material == null) return false;
            materialGen++;
            idTop = Shader.PropertyToID("_CoatTop"); idSide = Shader.PropertyToID("_CoatSide"); idLow = Shader.PropertyToID("_CoatLow"); idInfo = Shader.PropertyToID("_CoatInfo");
            return true;
        }

        static readonly List<IntPtr> gone = new List<IntPtr>();
        static void Step(Camera cam, bool isle)
        {
            float now = Time.time, dt = Math.Min(Time.deltaTime, 0.1f);
            Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;
            bool bound = Bind();
            float snowing = Math.Max(SnowClimate.Snowing, WeatherDriver.Blizzard), blizzard = WeatherDriver.Blizzard;
            Vector3 windward = -SnowFall.WindNow; windward.y = 0f;
            Il2CppSystem.Collections.Generic.List<PlayerCharacter> all = PlayerCharacter.allPlayerCharacters;
            Drawn = 0;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                PlayerCharacter pc = all[i];
                if (pc == null) continue;
                IntPtr key = pc.Pointer;
                if (!bodies.TryGetValue(key, out Body b))
                {
                    b = new Body { pc = pc, local = pc.isLocalPlayer, seed = (bodies.Count * 7.31f + 3.7f) % 61f };
                    bodies[key] = b;
                }
                b.lastSeen = now;
                // (its parts are looked for once the coat's material is to hand, and again if one has gone, on the drivers' shared
                // set-up turn: a look took 8.6 ms in the walk's first frame, and a friend joining would cost every PC that)
                if (bound && now >= b.nextLook && Missing(b) && Setup.Turn()) { b.nextLook = now + 2f; Look(b); }
                Vector3 p = pc.transform.position;
                for (int k = 0; k < Slots; k++) { Slot s = b.slots[k]; if (s != null) { s.wasTop = s.top; s.wasSide = s.side; s.wasLow = s.low; } }
                Move(b, key, p, now, dt);
                Weather(b, p, now, dt, snowing, blizzard, windward);
                if (now >= b.nextTouch) { float since = now - (b.nextTouch - 0.05f); b.nextTouch = now + 0.05f; Touch(b, key, p, now, Math.Min(since, 0.2f)); }
                Shed(b, p);
                if (b.local) ApplySelf(b);
                float reach = Reach;
                if (b.lodLast > 0f && cam != null) reach = Math.Min(Reach, 0.95f * b.lodSize * QualitySettings.lodBias / (2f * (float)Math.Tan(cam.fieldOfView * 0.5f * Math.PI / 180.0) * b.lodLast));
                Show(b, bound && isle && (b.local || (p - camPos).sqrMagnitude < reach * reach));
            }
            // players who left
            if (bodies.Count > 0 && Time.frameCount % 120 == 0)
            {
                gone.Clear();
                foreach (var kv in bodies) if (now - kv.Value.lastSeen > 3f || kv.Value.pc == null) gone.Add(kv.Key);
                foreach (IntPtr k in gone) { Drop(bodies[k]); bodies.Remove(k); }
            }
            if (Time.unscaledTime >= nextState)
            {
                nextState = Time.unscaledTime + 0.5f;
                Body me = null;
                foreach (var kv in bodies) if (kv.Value.local) me = kv.Value;
                State = bodies.Count + " players" + (bound ? "" : "; no Snow Coat in the island's pack") + "; " + Drawn + " parts drawn; " + Sheds + " sheds, " + Dumps + " fir dumps, " + Presses + " presses, " + Landings + " landings"
                    + (me != null ? "; this player: " + Describe(me) : "");
            }
        }

        static bool Missing(Body b)
        {
            if (!b.looked || b.gen != materialGen) return true;
            for (int k = 0; k < Slots; k++)
            {
                Slot s = b.slots[k];
                if (s == null) continue;
                if (s.real == null) return true;
                foreach (View v in s.views) if (v.t == null || v.coat == null) return true;
            }
            return false;
        }

        static string Describe(Body b)
        {
            var sb = new System.Text.StringBuilder();
            string[] names = { "head", "torso", "bottom", "left hand", "right hand", "left foot", "right foot" };
            for (int k = 0; k < Slots; k++)
            {
                Slot s = b.slots[k];
                if (s == null) continue;
                sb.Append(names[k]).Append(' ').Append(s.top.ToString("0.00")).Append('/').Append(s.side.ToString("0.00")).Append('/').Append(s.low.ToString("0.00")).Append(s.touching ? " touching" : "").Append(", ");
            }
            sb.Append(b.roofed ? "roofed" : "open").Append(b.grounded ? ", grounded" : ", in the air").Append(Time.time < b.seatedUntil ? ", seated" : "");
            return sb.ToString();
        }

        // ---- how the body moves: jumps, landings, speed ----
        static void Move(Body b, IntPtr key, Vector3 p, float now, float dt)
        {
            bool onSnow = SnowTrails.WalkerOnSnow(key, out float speed, out float vx, out float vz);
            if (b.haveLast && dt > 0f)
            {
                float jx = p.x - b.last.x, jz = p.z - b.last.z, jy = p.y - b.last.y;
                if (jx * jx + jz * jz + jy * jy > 25f) { b.vy = 0f; b.air = 0f; b.fall = 0f; }      // (put somewhere else)
                else
                {
                    float k = 1f - (float)Math.Exp(-dt / 0.06f);
                    b.vy += (jy / dt - b.vy) * k;
                }
            }
            b.last = p; b.haveLast = true;
            b.vx = vx; b.vz = vz;
            b.speed = speed > 0f ? speed : 0f;
            // in the air: more than a metre between the body's origin and what is under it (a standing player's is 0.75 m
            // up), the same test as SnowTrails' for the snow
            bool grounded = onSnow || Grounded(p);
            if (!grounded)
            {
                if (b.grounded && b.vy > 2.2f) TakeOff(b);
                b.air += dt;
                if (-b.vy > b.fall) b.fall = -b.vy;
            }
            else
            {
                if (!b.grounded && b.air > 0.25f && b.fall > 2.5f) Land(b, key, p, now);
                b.air = 0f; b.fall = 0f;
            }
            b.grounded = grounded;
        }

        // Off the snow (a floor, a deck): grounded where something solid is within a metre under the body's origin
        const int NotPlayers = ~((1 << 11) | (1 << 13) | (1 << 15) | (1 << 20) | (1 << 24));
        static bool Grounded(Vector3 p) => Physics.Raycast(p + Vector3.up * 0.2f, Vector3.down, 1.2f, NotPlayers, QueryTriggerInteraction.Ignore);

        static void TakeOff(Body b)
        {
            for (int k = 0; k < Slots; k++)
            {
                Slot s = b.slots[k];
                if (s == null) continue;
                s.top *= 1f - JumpShed; s.side *= 1f - JumpShed * 0.55f; s.low *= 1f - JumpShed * 0.4f;
            }
        }

        static void Land(Body b, IntPtr key, Vector3 p, float now)
        {
            float v = b.fall;
            b.impact = Math.Min(1.5f, (v - 2.5f) / 6f + 0.25f);
            b.impactAt = now;
            float lose = Math.Min(0.75f, 0.12f + 0.06f * v);
            for (int k = 0; k < Slots; k++)
            {
                Slot s = b.slots[k];
                if (s == null) continue;
                s.top *= 1f - lose; s.side *= 1f - lose * 0.6f; s.low *= 1f - lose * 0.5f;
            }
            // the snow under the landing is pressed down in a shallow dish round the feet
            float cover = SnowClimate.CoverAt(p.x, p.z);
            if (cover > 8f && SnowTrails.WalkerOnSnow(key, out _, out _, out _))
            {
                float depth = Math.Min(cover, 10f + 4f * v + 0.35f * SnowClimate.FreshAt(p.x, p.z));
                SnowTrails.Dent(p.x, p.z, 0.18f + 0.025f * v, depth, 0.35f + 0.04f * v);
            }
            Landings++;
            Last = "a player landed at " + v.ToString("0.0") + " m/s";
        }

        // ---- the weather on the body ----
        static void Weather(Body b, Vector3 p, float now, float dt, float snowing, float blizzard, Vector3 windward)
        {
            // (where the island's snow falls: its box, a little beyond its coast)
            bool onIsle = p.x > Dresser.X0 - 50f && p.x < Dresser.X1 + 50f && p.z > Dresser.Z0 - 50f && p.z < Dresser.Z1 + 50f;
            if (now >= b.nextRoof) { b.nextRoof = now + 0.5f; b.roofed = b.local ? MineDriver.Sheltered : RoofOver(p + Vector3.up * 0.6f); }
            bool open = onIsle && !b.roofed;
            float shelter = SnowClimate.ShelterAt(p.x, p.z) / 255f;
            float fall = open ? (1f / FillLight + snowing * (1f / FillStorm - 1f / FillLight)) * (1f - 0.6f * shelter) : 0f;
            float wind = open ? blizzard / WindFill * (1f - 0.6f * shelter) : 0f;
            // what takes it off: the way the body moves, the air of its speed, melting
            float shed = b.speed > Strip ? 0.08f * (b.speed - Strip) : b.speed > 2.6f ? SprintShed : b.speed > 0.4f ? WalkShed : 0f;
            float melt = !onIsle ? 1f / MeltAway : b.roofed ? 1f / MeltIndoors : SnowClimate.Sun * (1f - snowing) / MeltSun;
            b.wet += ((b.roofed || !onIsle ? 1f : SnowClimate.Sun * 0.5f * (1f - snowing)) - b.wet) * Math.Min(1f, dt * 0.2f);
            bool washed = p.y < 0.35f && !SnowClimate.OnLand(p.x, p.z);      // (swimming)
            Vector3 up = Vector3.up;
            for (int k = 0; k < Slots; k++)
            {
                Slot s = b.slots[k];
                if (s == null || s.real == null) continue;
                if (washed) { s.top = s.side = s.low = 0f; continue; }
                Vector3 upLocal = Local(s, up);
                if (fall > 0f) AddTop(s, fall * TopExposure[k] * dt * (1f - 0.5f * s.top), up);
                if (wind > 0f) AddSide(s, wind * SideExposure[k] * dt, windward);
                float keep = (float)Math.Exp(-(shed + melt) * dt);
                s.top *= keep; s.side *= keep; s.low *= (float)Math.Exp(-(shed * 0.5f + melt) * dt);
                // a cap tipped over slides off (a nod is not enough; lying down or upside down is)
                float upright = Vector3.Dot(upLocal, s.topDir);
                if (upright < 0.45f) s.top *= (float)Math.Exp(-(upright < 0f ? 5f : 2.5f) * dt);
                // waving: a hand flung about its body throws its snow off
                if (k == HandL || k == HandR)
                {
                    Vector3 hp = s.real.position;
                    if (s.havePos && dt > 0f)
                    {
                        float hx = (hp.x - s.lastPos.x) / dt - b.vx, hy = (hp.y - s.lastPos.y) / dt - b.vy, hz = (hp.z - s.lastPos.z) / dt - b.vz;
                        float rel = (float)Math.Sqrt(hx * hx + hy * hy + hz * hz);
                        s.speed += (rel - s.speed) * Math.Min(1f, dt / 0.1f);
                        if (s.speed > 2.2f) { float w = (float)Math.Exp(-WaveShed * dt); s.top *= w; s.side *= w; s.low *= w; }
                    }
                    s.lastPos = hp; s.havePos = true;
                }
                if (TestTop >= 0f) { s.top = TestTop; s.topDir = upLocal; s.wasTop = s.top; }
                if (TestSide >= 0f) { s.side = TestSide; s.sideDir = Local(s, windward.sqrMagnitude > 1e-4f ? windward : new Vector3(-1f, 0f, 1f)); s.wasSide = s.side; }
                if (TestLow >= 0f) { s.low = TestLow; s.lowDir = Local(s, Vector3.down); s.wasLow = s.low; }
            }
        }

        // A roof over a point: one of our own colliders (the packs', not the dressing's trees and rocks) in two of three rays up
        static readonly float[] roofX = { 0f, 0.6f, -0.45f }, roofZ = { 0f, 0.3f, -0.5f };
        static bool RoofOver(Vector3 at)
        {
            int met = 0;
            for (int i = 0; i < 3; i++)
            {
                foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(at.x + roofX[i], at.y, at.z + roofZ[i]), Vector3.up, 16f, 1 << 10, QueryTriggerInteraction.Ignore))
                {
                    Collider c = hit.collider;
                    if (c == null || c.transform.root.name == "Winter Dressing") continue;
                    met++;
                    break;
                }
            }
            return met >= 2;
        }

        // ---- the balls that touch the snow press it ----
        static void Touch(Body b, IntPtr key, Vector3 p, float now, float dt)
        {
            if (!SnowClimate.OnLand(p.x, p.z)) return;
            bool seat = false;
            float impact = Impact(key);
            for (int k = Head; k <= HandR; k++)
            {
                Slot s = b.slots[k];
                if (s == null || s.real == null) { continue; }
                Vector3 c = s.real.position;
                float r = s.radius;
                bool touching = false;
                if (Physics.Raycast(c + Vector3.up * 0.02f, Vector3.down, out RaycastHit hit, r + 0.3f, NotPlayers, QueryTriggerInteraction.Ignore)
                    && SnowTrails.IsSnowCollider(hit.collider))
                {
                    float gap = hit.distance - 0.02f - r;
                    touching = gap < ContactGap;
                    if (touching)
                    {
                        if (k == Bottom) seat = true;
                        // the snow sticks to it, where it touched
                        if (s.low < LowMost[k]) AddLow(s, b, Math.Min(LowMost[k] - s.low, dt * (k == Bottom ? 1.4f : 2f)), Vector3.down);
                        float hx = hit.point.x, hz = hit.point.z;
                        if (!s.touching) { s.touchSince = now; s.marked = false; }
                        // a hollow where it rests (pressed once it has rested a moment, or at once when it hit hard), and
                        // again every half radius it slides
                        float mx = hx - s.markX, mz = hz - s.markZ;
                        bool due = !s.marked ? now - s.touchSince > 0.12f || impact > 0f : mx * mx + mz * mz > r * r * 0.25f;
                        if (due)
                        {
                            float cover = SnowClimate.CoverAt(hx, hz);
                            if (cover > 6f)
                            {
                                float fresh = SnowClimate.FreshAt(hx, hz);
                                bool piste = (SnowClimate.FlagsAt(hx, hz) & 16) != 0;
                                float depth = (PressMm[k] + PressFresh[k] * fresh) * (piste ? 0.5f : 1f) * (1f + impact * (k == Bottom ? 1.2f : 0.5f));
                                if (depth > cover) depth = cover;
                                float slide = s.marked ? (float)Math.Sqrt(mx * mx + mz * mz) : 0f;
                                float ux = slide > 1e-3f ? mx / slide : 1f, uz = slide > 1e-3f ? mz / slide : 0f;
                                float sx = s.marked ? s.markX : hx, sz = s.marked ? s.markZ : hz;
                                SnowSteps.Round(sx, sz, r, depth, ux, uz, slide);
                                SnowTrails.Dent(s.marked ? (hx + sx) * 0.5f : hx, s.marked ? (hz + sz) * 0.5f : hz, Contact(r, depth) * 0.8f, depth * 0.85f, Contact(r, depth) + 0.12f);
                                if (!s.marked || impact > 0.3f) SnowSpray.Plop(hx, hit.point.y, hz, r, depth, impact, b.vx, b.vz);
                                Presses++;
                            }
                            s.markX = hx; s.markZ = hz; s.marked = true;
                        }
                    }
                }
                s.touching = touching;
            }
            if (seat) b.seatedUntil = now + 0.35f;
        }

        // The radius of the hollow a ball of radius r leaves pressed d millimetres in
        static float Contact(float r, float depthMm)
        {
            float d = Math.Min(depthMm * 0.001f, r);
            return (float)Math.Sqrt(Math.Max(0f, 2f * r * d - d * d)) + 0.015f;
        }

        // ---- what came off shows as falling snow ----
        static void Shed(Body b, Vector3 p)
        {
            for (int k = 0; k < Slots; k++)
            {
                Slot s = b.slots[k];
                if (s == null || s.real == null) continue;
                // shaken or melted nearly bare after holding some: the next snow gathers in other clumps (BWM/SnowCoat's seed)
                float most = Math.Max(s.top, Math.Max(s.side, s.low));
                if (most > s.peak) s.peak = most;
                else if (s.peak > 0.15f && most < 0.03f) { s.era++; s.peak = most; }      // (only when nearly bare: the few specks left move)
                float lost = Math.Max(0f, s.wasTop - s.top) + Math.Max(0f, s.wasSide - s.side) * 0.8f + Math.Max(0f, s.wasLow - s.low) * 0.6f;
                if (lost < 0.004f || b.roofed) continue;      // (melting goes quietly)
                // from the patch that lost most, on the part's surface
                Vector3 dirLocal = s.wasTop - s.top >= s.wasSide - s.side ? s.topDir : s.sideDir;
                Vector3 at = s.real.position + s.real.TransformDirection(dirLocal) * s.radius;
                SnowSpray.Shed(at.x, at.y, at.z, b.vx, Math.Max(b.vy, 0f), b.vz, lost * Mass[k], p.y - 0.75f, s.radius);
                Sheds++;
            }
        }

        // ---- drawing ----
        // Our renderer under each part: on where snow lies on it and the game draws the part (not this PC's own head and
        // body, which the game draws only as shadows, unless TestSelf), with the patches in that part's frame
        static void Show(Body b, bool near)
        {
            for (int k = 0; k < Slots; k++)
            {
                Slot s = b.slots[k];
                if (s == null) continue;
                bool any = s.real != null && (s.top >= 0.004f || s.side >= 0.004f || s.low >= 0.004f);
                foreach (View v in s.views)
                {
                    if (v.renderer == null) continue;
                    bool on = near && any && v.source != null && v.source.enabled
                        && (v.source.shadowCastingMode != ShadowCastingMode.ShadowsOnly || (b.local && TestSelf));
                    if (on != v.on || v.renderer.enabled != on) { v.renderer.enabled = on; v.on = on; }
                    if (!on) continue;
                    // the patches' directions in this view's frame (the first-person hands and bottom are other objects than
                    // the body's own: their directions go through the world)
                    Vector3 top = s.topDir, side = s.sideDir, low = s.lowDir;
                    if (v.t != s.real)
                    {
                        top = v.t.InverseTransformDirection(s.real.TransformDirection(top)).normalized;
                        side = v.t.InverseTransformDirection(s.real.TransformDirection(side)).normalized;
                        low = v.t.InverseTransformDirection(s.real.TransformDirection(low)).normalized;
                    }
                    MaterialPropertyBlock mpb = v.block;
                    mpb.SetVector(idTop, new Vector4(top.x, top.y, top.z, s.top));
                    mpb.SetVector(idSide, new Vector4(side.x, side.y, side.z, s.side));
                    mpb.SetVector(idLow, new Vector4(low.x, low.y, low.z, s.low));
                    mpb.SetVector(idInfo, new Vector4(Thickness[k], b.seed + k * 13.7f + s.era * 5.31f, k >= FootL ? 0.55f : 0f, b.wet));
                    v.renderer.SetPropertyBlock(mpb);
                    Drawn++;
                }
            }
        }

        // A player gone (or the coat switched off): our renderers go with it
        static void Drop(Body b)
        {
            for (int k = 0; k < Slots; k++)
            {
                Slot s = b.slots[k];
                if (s == null) continue;
                foreach (View v in s.views) if (v.coat != null) UnityEngine.Object.Destroy(v.coat);
                s.views.Clear();
            }
        }

        // ---- this PC's own player, drawn whole for shots from outside ----
        // (The body, the game's "kernal", is moved into a seat's pose while its player sits, out from under the player's own
        // object: looked for there alone, a seated player had no parts, and in the trailer's mine car no head or chest. So the
        // body is looked through as well, and again every half second while this is on: 2026-12-16)
        static readonly List<Renderer> shown = new List<Renderer>(), hidden = new List<Renderer>();
        static readonly HashSet<IntPtr> known = new HashSet<IntPtr>();
        static bool selfOn; static float nextSelf;
        static void ApplySelf(Body b)
        {
            if (!TestSelf) { if (selfOn) RestoreSelf(); return; }
            if (!selfOn || Time.unscaledTime >= nextSelf)
            {
                selfOn = true; nextSelf = Time.unscaledTime + 0.5f;
                foreach (Transform root in new[] { b.pc.transform, b.pc.kernal })
                {
                    if (root == null) continue;
                    foreach (Component c in root.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<Renderer>(), true))
                    {
                        Renderer r = c != null ? c.TryCast<Renderer>() : null;
                        if (r == null || !known.Add(r.Pointer)) continue;
                        Transform t = r.transform, parent = t.parent;
                        string n = t.name, pn = parent != null ? parent.name : "";
                        if (n.StartsWith("BWM", StringComparison.Ordinal) || n.StartsWith("Worn ", StringComparison.Ordinal)) continue;
                        if (n.IndexOf("local", StringComparison.OrdinalIgnoreCase) >= 0 || pn == "localPlayerLimbs" || pn == "localBottom_mesh" || n.IndexOf("reticle", StringComparison.OrdinalIgnoreCase) >= 0) { if (r.enabled) { r.enabled = false; hidden.Add(r); } }
                        else if (r.shadowCastingMode == ShadowCastingMode.ShadowsOnly && r.enabled) { r.shadowCastingMode = ShadowCastingMode.On; shown.Add(r); }
                    }
                }
                Last = "this player drawn whole: " + shown.Count + " parts shown, " + hidden.Count + " first-person parts hidden";
            }
            foreach (Renderer r in hidden) if (r != null && r.enabled) r.enabled = false;
            foreach (Renderer r in shown) if (r != null && r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) r.shadowCastingMode = ShadowCastingMode.On;
        }
        static void RestoreSelf()
        {
            if (!selfOn) return;
            foreach (Renderer r in hidden) if (r != null) r.enabled = true;
            foreach (Renderer r in shown) if (r != null) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            hidden.Clear(); shown.Clear(); known.Clear();
            selfOn = false;
        }

        // A new walk
        internal static void Clear() { RestoreSelf(); foreach (var kv in bodies) Drop(kv.Value); bodies.Clear(); }
    }
}
