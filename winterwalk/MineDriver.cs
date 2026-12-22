// Winter Walk: the Winter Isle's mine railway.
//
// The island's pack carries the mine (WinterIsleMine in the Unity project): the hall, the low tunnels, the track,
// the mantrips ("Mine Trips/Mantrip 0"..) and the gates across every tunnel mouth ("Mine Gates"). Its build also
// writes the line the mantrips follow beside this plugin, as WinterIsle.mineline: one closed round, a point every
// two metres ("x y z kind stop": kind 0 in the open at a station, 1 in a tunnel, 2 in the hall; stop 1 where a
// mantrip halts).
//
// This moves the mantrips round the line. As with the gondola, each one's place comes from the network clock
// (Mirror's NetworkTime), so every player sees the same mantrip in the same place and nothing is sent. They run
// fast in the tunnels, slow down for a stop and wait there a while.
//
// The mine opens when the mine tower's five plinths ("Mine Plinth 1".."5") all hold a gourd: the gates go and
// the mantrips start. The plinths are read every second, never counted from events (a save puts gourds back
// without firing them).
//
// It also stops the island's snowfall for a player whose camera is underground, in a railway tunnel or in the summit's
// pizzeria.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace WinterWalk
{
    public class MineDriver : MonoBehaviour
    {
        public MineDriver(IntPtr ptr) : base(ptr) { }

        const float LineSpeed = 20f;         // metres a second in the tunnels
        const float StopSpeed = 1.4f;        // ...and creeping into a stop
        const float Ease = 34f;              // metres over which a mantrip slows for a stop or picks up after it
        const float Dwell = 7f;              // seconds waiting at a station
        const float DwellLong = 15f;         // ...and at the hall and the Crystal Cavern's halt, to get off and on (release S)

        // The hold (release S, 2026-11-29; the user: "allow players to stop the mantrip so that they can get out of it"):
        // a stop button in every mantrip asks the host, through the island pack's MineControl script, to hold every mantrip
        // for HoldSeconds (all at once: one alone would be run into by the next), or to let them go if they are held. The
        // host publishes "offset pausedSince" in network seconds; every PC runs the mantrips by the network clock less
        // the offset, frozen at pausedSince while that is not negative. Nothing else is sent.
        public static float HoldSeconds = 20f;
        public static int TestStop = -1;     // for testing: as if mantrip k's stop button were pressed (host)
        public static string HoldState = "running";
        double holdOffset, holdSince = -1;
        int holdSeen = -1;
        static Type mineControlType;
        static FieldInfo controlHold, controlVersion, controlStops;
        static MethodInfo controlPublish;
        static bool BindControl()
        {
            if (mineControlType != null) return true;
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t;
                try { t = asm.GetType("MineControl"); } catch (Exception) { continue; }
                if (t == null) continue;
                mineControlType = t;
                controlHold = t.GetField("Hold", BindingFlags.Public | BindingFlags.Static);
                controlVersion = t.GetField("Version", BindingFlags.Public | BindingFlags.Static);
                controlStops = t.GetField("Stops", BindingFlags.Public | BindingFlags.Static);
                controlPublish = t.GetMethod("Publish", BindingFlags.Public | BindingFlags.Static);
                Plugin.L.LogInfo("Winter Walk: mine found the pack's MineControl in " + asm.GetName().Name);
                return true;
            }
            return false;
        }
        static bool IsHost { get { try { return Mirror.NetworkServer.active; } catch (Exception) { return false; } } }

        // The mantrips' clock: the network's, less the time they have been held
        double Clock(double now)
        {
            if (BindControl())
            {
                try
                {
                    if (IsHost)
                    {
                        var presses = (Queue<int>)controlStops.GetValue(null);
                        int pressed = presses.Count > 0 ? presses.Dequeue() : -1;
                        if (TestStop >= 0) { pressed = TestStop; TestStop = -1; }
                        bool changed = false;
                        if (pressed >= 0)
                        {
                            if (holdSince < 0) holdSince = now;
                            else { holdOffset += now - holdSince; holdSince = -1; }
                            changed = true;
                            Plugin.L.LogInfo("Winter Walk: mine: mantrip " + pressed + "'s stop button: " + (holdSince >= 0 ? "every mantrip held for " + HoldSeconds.ToString("0") + " s" : "let go"));
                        }
                        else if (holdSince >= 0 && now - holdSince >= HoldSeconds) { holdOffset += now - holdSince; holdSince = -1; changed = true; }
                        if (changed) controlPublish.Invoke(null, new object[] { holdOffset.ToString("R", CultureInfo.InvariantCulture) + " " + holdSince.ToString("R", CultureInfo.InvariantCulture) });
                    }
                    else
                    {
                        int version = (int)controlVersion.GetValue(null);
                        if (version != holdSeen)
                        {
                            holdSeen = version;
                            string[] p = ((string)controlHold.GetValue(null) ?? "").Split(' ');
                            if (p.Length >= 2 && double.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double o) && double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double s))
                            { holdOffset = o; holdSince = s; }
                        }
                    }
                }
                catch (Exception e) { HoldState = "hold failed: " + e.Message; }
            }
            HoldState = holdSince >= 0 ? "held (" + (now - holdSince).ToString("0") + " s)" : "running (held " + holdOffset.ToString("0") + " s in all)";
            return holdSince >= 0 ? holdSince - holdOffset : now - holdOffset;
        }

        public static bool ForceOpen;        // for testing (the companion: set?path=WinterWalk.MineDriver.ForceOpen&value=true)
        public static bool Open;             // read-only: whether the mine is open
        bool placedOnce, openWas;
        public static bool Underground;      // read-only: whether this player's camera is in the mine
        public static bool NoSnow;           // for testing: the snowfall off, to measure what it costs
        public static bool Sheltered;        // no snow falls where the camera is: underground, a railway tunnel, a room, under a roof (every airborne snow effect asks this)
        public static bool Enclosed;         // (snow-air) where no ray from above can tell what is overhead: underground, a railway tunnel, an "Indoors ..." room. No snow at all there; under a plain roof the falling snow lands on it instead (SnowRoof)
        public static string State = "not loaded";

        readonly List<Transform> trips = new List<Transform>();
        // Whether a box (a rock's, a log's, a bush's) reaches into the mine's bore or onto its open track: within 1.5 m of
        // the line's middle, between its floor and its roof. The Dresser asks for every copy it has made: the rocks that
        // touch a tunnel's wall it finds itself, but a log or a bush lying in a tunnel's mouth touches no wall (two were
        // still in the way in the recording of 2026-11-28).
        static readonly List<Vector3> boreLine = new List<Vector3>();
        static readonly Dictionary<long, List<int>> boreCells = new Dictionary<long, List<int>>();
        internal static bool InBore(Vector3 min, Vector3 max)
        {
            if (boreLine.Count == 0) return false;
            if (boreCells.Count == 0)
                for (int i = 0; i < boreLine.Count; i++)
                {
                    long key = ((long)(int)Math.Floor(boreLine[i].x / 8f) << 32) ^ (uint)(int)Math.Floor(boreLine[i].z / 8f);
                    if (!boreCells.TryGetValue(key, out List<int> list)) boreCells[key] = list = new List<int>();
                    list.Add(i);
                }
            int x0 = (int)Math.Floor((min.x - 1.6f) / 8f), x1 = (int)Math.Floor((max.x + 1.6f) / 8f), z0 = (int)Math.Floor((min.z - 1.6f) / 8f), z1 = (int)Math.Floor((max.z + 1.6f) / 8f);
            if (x1 - x0 > 12 || z1 - z0 > 12) return false;      // (a cliff of rock: the wall check has those)
            for (int cx = x0; cx <= x1; cx++)
                for (int cz = z0; cz <= z1; cz++)
                {
                    if (!boreCells.TryGetValue(((long)cx << 32) ^ (uint)cz, out List<int> list)) continue;
                    foreach (int i in list)
                    {
                        Vector3 p = boreLine[i];
                        float nx = p.x < min.x ? min.x : p.x > max.x ? max.x : p.x, nz = p.z < min.z ? min.z : p.z > max.z ? max.z : p.z;
                        float dx = nx - p.x, dz = nz - p.z;
                        if (dx * dx + dz * dz > 1.5f * 1.5f) continue;
                        if (max.y > p.y + 0.15f && min.y < p.y + 2.45f) return true;      // (up to the timber caps: riders stand since release S)
                    }
                }
            return false;
        }

        readonly List<Vector3> points = new List<Vector3>();      // the line as built, for telling who is underground
        int haltIndex = -1;                                        // the halt at the Crystal Cavern's way down (its chamber, 28 m by 13)
        readonly List<int> kinds = new List<int>();
        // where the mantrips stand while the mine is shut: the middle of each stop's wait on the timetable, the stations in the
        // open first, then the hall, then the halt (the user, 2026-12-12: "I could see some of the mantrips but not others":
        // placed where the running timetable had them, most stood in the tunnels)
        readonly List<(float t, int rank)> parkAt = new List<(float, int)>();
        readonly List<Vector3> loop = new List<Vector3>();        // the line with its waits, against time
        readonly List<float> loopTime = new List<float>();
        float period;
        readonly List<BigPuzzleSDK.PuzzleGourdPlinth> plinths = new List<BigPuzzleSDK.PuzzleGourdPlinth>();
        float nextLook, nextPlinthCheck, nextUnderCheck;
        GameObject tripRoot, gates, snowfall;
        string file;
        bool dressed;
        // The lamps' light: a few real lights, moved every quarter second to the lamps nearest this player's camera
        // (hundreds of lamps hang in the mine; only those near enough to see cost anything)
        const int LightCount = 14;
        const float LightReach = 48f;
        readonly List<Vector3> lamps = new List<Vector3>();
        readonly List<Light> lights = new List<Light>();
        GameObject lightRoot;
        float nextDress;
        public static string Look = "not dressed";      // read-only: which of the game's materials the mine wears

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        bool Find()
        {
            tripRoot = WalkRuntime.Find("Mine Trips");
            gates = WalkRuntime.Find("Mine Gates");
            Transform particles = WalkRuntime.PackChild("Snowfall");      // (switched off while the simulated snow runs: WalkRuntime.Find would not see it)
            snowfall = particles != null ? particles.gameObject : null;
            if (tripRoot == null) return false;
            if (file == null) file = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "WinterIsle.mineline");
            if (!File.Exists(file)) { State = "no WinterIsle.mineline beside the plugin"; tripRoot = null; return false; }
            points.Clear(); kinds.Clear(); lamps.Clear(); boreLine.Clear(); boreCells.Clear(); haltIndex = -1;
            // (a new walk: the network clock starts again near 0, so a hold kept from the walk before would freeze the
            // mantrips, and a client would run them off the host's time until the host next changed the hold)
            holdOffset = 0; holdSince = -1; holdSeen = -1;
            var stops = new List<int>();
            foreach (string text in File.ReadAllLines(file))
            {
                if (text.Length == 0 || text[0] == '#') continue;
                string[] parts = text.Split(' ');
                if (parts[0] == "L" && parts.Length >= 4)
                {
                    lamps.Add(new Vector3(float.Parse(parts[1], CultureInfo.InvariantCulture), float.Parse(parts[2], CultureInfo.InvariantCulture), float.Parse(parts[3], CultureInfo.InvariantCulture)));
                    continue;
                }
                if (parts.Length < 5) continue;
                if (parts[4] != "0") stops.Add(points.Count);      // (1 a station or the hall, 2 the halt at the Crystal Cavern's junction)
                if (parts[4] == "2") haltIndex = points.Count;
                points.Add(new Vector3(float.Parse(parts[0], CultureInfo.InvariantCulture), float.Parse(parts[1], CultureInfo.InvariantCulture), float.Parse(parts[2], CultureInfo.InvariantCulture)));
                kinds.Add(int.Parse(parts[3], CultureInfo.InvariantCulture));
                if (kinds[kinds.Count - 1] != 2) boreLine.Add(points[points.Count - 1]);      // (not the hall)
            }
            trips.Clear();
            for (int i = 0; ; i++)
            {
                Transform c = tripRoot.transform.Find("Mantrip " + i);
                if (c == null) break;
                trips.Add(c);
            }
            if (points.Count < 3 || trips.Count == 0) { tripRoot = null; return false; }
            BuildLoop(stops);
            Plugin.L.LogInfo("Winter Walk: mine found: " + points.Count + " track points, " + stops.Count + " stops, " + trips.Count + " mantrips, a round trip of " + period.ToString("0") + " s");
            return true;
        }

        void BuildLoop(List<int> stops)
        {
            int n = points.Count;
            var along = new float[n + 1];
            for (int i = 0; i < n; i++) along[i + 1] = along[i] + (points[(i + 1) % n] - points[i]).magnitude;
            float total = along[n];
            // the time to each point: slow near a stop, a wait at it, fast between
            loop.Clear(); loopTime.Clear(); parkAt.Clear();
            float time = 0f;
            for (int i = 0; i <= n; i++)
            {
                Vector3 p = points[i % n];
                if (i > 0)
                {
                    float mid = (along[i] + along[i - 1]) * 0.5f, toStop = float.MaxValue;
                    foreach (int s in stops)
                    {
                        float d = Mathf.Abs(mid - along[s]);
                        toStop = Mathf.Min(toStop, Mathf.Min(d, total - d));
                    }
                    time += (along[i] - along[i - 1]) / Mathf.Lerp(StopSpeed, LineSpeed, Smooth(toStop / Ease));
                }
                loop.Add(p); loopTime.Add(time);
                if (i < n && stops.Contains(i))
                {
                    float wait = kinds[i] == 2 || i == haltIndex ? DwellLong : Dwell;
                    parkAt.Add((time + wait * 0.5f, i == haltIndex ? 2 : kinds[i] == 2 ? 1 : 0));
                    time += wait; loop.Add(p); loopTime.Add(time);
                }
            }
            period = time;
            // (stable: in the line's order within each kind)
            var ordered = new List<(float t, int rank)>();
            for (int rank = 0; rank <= 2; rank++) foreach (var stop in parkAt) if (stop.rank == rank) ordered.Add(stop);
            parkAt.Clear(); parkAt.AddRange(ordered);
        }

        // the timetable's time a shut mine's mantrip i stands at (a stop's; with more mantrips than stops, spread between)
        float ParkTime(int i)
        {
            if (parkAt.Count == 0) return period * i / Math.Max(1, trips.Count);
            if (i < parkAt.Count) return parkAt[i].t;
            return (parkAt[i % parkAt.Count].t + period * 0.5f * (i / parkAt.Count) / Math.Max(1, trips.Count)) % period;
        }

        Vector3 At(float t, out Vector3 heading)
        {
            t = Mathf.Repeat(t, period);
            int lo = 0, hi = loopTime.Count - 1;
            while (hi - lo > 1) { int m = (lo + hi) / 2; if (loopTime[m] <= t) lo = m; else hi = m; }
            float f = (t - loopTime[lo]) / Mathf.Max(loopTime[hi] - loopTime[lo], 1e-5f);
            heading = loop[hi] - loop[lo];
            // waiting at a stop the two ends are one point: face the way the line goes on (a mantrip parked at a stop
            // while the mine was closed was left as the build made it, which was across the track)
            for (int ahead = 1; ahead <= 6 && heading.sqrMagnitude < 1e-8f; ahead++) heading = loop[(hi + ahead) % loop.Count] - loop[lo];
            return Vector3.Lerp(loop[lo], loop[hi], f);
        }

        bool TowerComplete()
        {
            if (Time.unscaledTime < nextPlinthCheck) return Open;
            nextPlinthCheck = Time.unscaledTime + 1f;
            plinths.RemoveAll(p => p == null);      // a new walk builds the packs again: plinths of the walk before are gone
            if (plinths.Count < 5)
            {
                plinths.Clear();
                for (int i = 1; i <= 5; i++)
                {
                    GameObject p = WalkRuntime.Find("Mine Plinth " + i);
                    if (p == null) continue;
                    BigPuzzleSDK.PuzzleGourdPlinth plinth = p.GetComponent<BigPuzzleSDK.PuzzleGourdPlinth>();
                    if (plinth != null) plinths.Add(plinth);
                }
            }
            if (plinths.Count < 5) { State = "waiting: the mine tower shows " + plinths.Count + " of 5 plinths (the tower shows one plinth per puzzle loaded, The Tree's five first, so the mine needs ten puzzles)"; return false; }
            int filled = 0;
            foreach (BigPuzzleSDK.PuzzleGourdPlinth plinth in plinths)
                if (Towers.Filled(plinth)) filled++;
            State = filled >= 5 ? "open" : "waiting: " + filled + " of 5 gourds on the mine tower";
            return filled >= 5;
        }

        // The mine wears the game's own materials, so it is drawn to the same standard as the game's tunnels: their
        // concrete (a 2048 px surface with a normal map, tinted by our vertex colours, lit and shadowed by the game)
        // on the rock, and the game's flat vertex-colour material on timber and track. The pack's own material is
        // only what shows until these are found.
        void Dress()
        {
            Material concrete = null, flat = null;
            // among the loaded materials (a few thousand) rather than every renderer in the world's (93 to 140 ms of the
            // frame after joining a walk)
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<Material>()))
            {
                Material m = o != null ? o.TryCast<Material>() : null;
                if (m == null) continue;
                if (concrete == null && m.name == "Concrete_Mottle_Vertex") concrete = m;
                else if (flat == null && m.name == "hhVertexColors") flat = m;
                if (concrete != null && flat != null) break;
            }
            if (concrete == null) { Look = "the game's tunnel material is not loaded yet"; return; }
            var rock = new Material(concrete) { name = "Mine Rock" };
            // our texture coordinates are in metres: one repeat of the surface a metre, as in the game's tunnels
            foreach (string map in new[] { "_AlbedoMap", "_NormalMap", "_MaskMap" })
                if (rock.HasProperty(map)) { rock.SetTextureScale(map, Vector2.one); rock.SetTextureOffset(map, Vector2.zero); }
            int rocks = 0, others = 0;
            Transform island = tripRoot.transform.parent;
            for (int i = 0; i < island.childCount; i++)
            {
                Transform child = island.GetChild(i);
                string n = child.name;
                if (!n.StartsWith("Mine ")) continue;
                MeshRenderer renderer = child.GetComponent<MeshRenderer>();
                if (renderer == null) continue;
                if (n.StartsWith("Mine Tunnel") || n == "Mine Hall" || n == "Mine Mouths") { renderer.sharedMaterial = rock; rocks++; }
                else if ((n == "Mine Props" || n == "Mine Track") && flat != null) { renderer.sharedMaterial = flat; others++; }
            }
            dressed = true;
            Look = "rock: " + concrete.name + " (" + concrete.shader.name + ") on " + rocks + " meshes; timber and track: " + (flat != null ? flat.name + " on " + others : "the pack's own");
            Plugin.L.LogInfo("Winter Walk: mine dressed: " + Look);
        }

        void MoveLights()
        {
            Camera cam = Camera.main;
            if (cam == null || lamps.Count == 0) return;
            if (lightRoot == null)
            {
                lightRoot = new GameObject("Mine Lights");
                lights.Clear();
                for (int i = 0; i < LightCount; i++)
                {
                    var go = new GameObject("Mine Light " + i);
                    go.transform.SetParent(lightRoot.transform, false);
                    Light light = go.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.range = 9f;
                    light.intensity = 2.2f;
                    light.color = new Color(1f, 0.76f, 0.47f);
                    light.shadows = LightShadows.None;
                    light.enabled = false;
                    lights.Add(light);
                }
            }
            Vector3 eye = cam.transform.position;
            // the nearest lamps, by insertion into a short sorted list
            var best = new List<int>();
            var bestD = new List<float>();
            for (int i = 0; i < lamps.Count; i++)
            {
                float d = (lamps[i] - eye).sqrMagnitude;
                if (d > LightReach * LightReach) continue;
                int at = bestD.Count;
                while (at > 0 && bestD[at - 1] > d) at--;
                if (at >= LightCount) continue;
                best.Insert(at, i); bestD.Insert(at, d);
                if (best.Count > LightCount) { best.RemoveAt(LightCount); bestD.RemoveAt(LightCount); }
            }
            for (int i = 0; i < lights.Count; i++)
            {
                if (lights[i] == null) { lightRoot = null; return; }
                bool on = i < best.Count;
                if (on) lights[i].transform.position = lamps[best[i]] - Vector3.up * 0.25f;
                if (lights[i].enabled != on) lights[i].enabled = on;
            }
        }

        // Whether the camera is in a tunnel or the hall: near a point of the line that is roofed
        void CheckUnderground()
        {
            Camera cam = Camera.main;
            bool under = false;
            if (cam != null)
            {
                Vector3 eye = cam.transform.position;
                for (int i = 0; i < points.Count && !under; i++)
                {
                    if (kinds[i] == 0) continue;
                    Vector3 d = eye - points[i];
                    if (kinds[i] == 2) under = d.y > -2f && d.y < 14f && d.x * d.x + d.z * d.z < 30f * 30f;
                    else if (haltIndex >= 0 && Math.Abs(i - haltIndex) <= 8) under = d.y > -1.5f && d.y < 5.5f && d.x * d.x + d.z * d.z < 7f * 7f;
                    else under = d.y > -1.5f && d.y < 2.6f && d.x * d.x + d.z * d.z < 3f * 3f;
                }
            }
            Underground = under;
            Rescue();
            Enclosed = under || NoSnow || TrainDriver.InTunnel || (cam != null && Indoors(cam.transform.position));      // (snow-air) the same tests in the same order, Roofed's apart
            under = Enclosed || (cam != null && Roofed(cam.transform.position));      // a railway tunnel, a room or any roof of ours stops the snowfall too      // (snow-air)
            Sheltered = under;
            bool particles = !under && !SnowFall.Running;      // (the particle snowfall only when the simulated one cannot run: SnowFall)
            if (snowfall != null && snowfall.activeSelf != particles) snowfall.SetActive(particles);
        }

        // Under a roof it does not snow (the user, 2026-11-24, after snow fell in Stocking Sort's room and every other
        // roofed room of the puzzles): five rays go up from round the camera, and where four or more meet one of our
        // own colliders (layer 10, the packs' objects; not the dressing's trees and rocks) within RoofHeight, the
        // camera is under a roof and the snowfall is switched off for this player. A lone post or a branch overhead
        // meets one ray or two. (Tried first: the flakes themselves colliding with layer 10, so they stopped at every
        // roof. It worked, and cost 19 fps at the plaza and 25 in the belfry against 3 and 0 without: 9,000 particles
        // tested against the world every frame.)
        public static float RoofHeight = 16f;
        public static bool NoRoofs;         // for testing: roofs do not stop the snowfall
        public static int RoofRays;         // read-only: how many of the five rays met a roof at the last look
        static readonly float[] roofX = { 0f, 0.9f, -0.9f, 0f, 0f }, roofZ = { 0f, 0f, 0f, 0.9f, -0.9f };
        bool Roofed(Vector3 eye)
        {
            if (NoRoofs) return false;
            int met = 0;
            try
            {
                for (int i = 0; i < 5; i++)
                {
                    bool hitRoof = false;
                    foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(eye.x + roofX[i], eye.y + 0.2f, eye.z + roofZ[i]), Vector3.up, RoofHeight, 1 << 10, QueryTriggerInteraction.Ignore))
                    {
                        Collider c = hit.collider;
                        if (c == null || c.transform.root.name == "Winter Dressing") continue;
                        hitRoof = true;
                        break;
                    }
                    if (hitRoof) met++;
                }
            }
            catch (Exception) { met = 0; }
            RoofRays = met;
            return met >= 4;
        }

        // Rooms where it must not snow: empty objects named "Indoors ..." whose position, turn and size are the room's box
        // (the summit restaurants', "Indoors Pizzeria" and "Indoors Carreta")
        readonly List<Transform> rooms = new List<Transform>();
        float nextRoomLook;
        bool Indoors(Vector3 eye)
        {
            if (rooms.Count == 0 && Time.unscaledTime >= nextRoomLook)
            {
                nextRoomLook = Time.unscaledTime + 5f;
                foreach (string roomName in new[] { "Indoors Pizzeria", "Indoors Carreta", "Indoors Crystal Cavern", "Indoors Crystal Passage", "Indoors Crystal Descent", "Indoors Warehouse" })
                {
                    GameObject room = WalkRuntime.Find(roomName);
                    if (room != null) rooms.Add(room.transform);
                }
            }
            for (int i = 0; i < rooms.Count; i++)
            {
                if (rooms[i] == null) { rooms.Clear(); return false; }
                Vector3 p = rooms[i].InverseTransformPoint(eye);
                if (Mathf.Abs(p.x) < 0.5f && Mathf.Abs(p.y) < 0.5f && Mathf.Abs(p.z) < 0.5f) return true;
            }
            return false;
        }

        // Nobody is left under the mine: the ground is cut away over the sheds, so a player shoved through a tunnel's
        // floor (a mantrip can do it) would fall to the sea under the island. Anyone well below the track, straight
        // under it, is set back on it.
        void Rescue()
        {
            Mirror.NetworkIdentity me = Mirror.NetworkClient.localPlayer;
            if (me == null) return;
            Vector3 at = me.transform.position;
            for (int i = 0; i < points.Count; i += 2)
            {
                Vector3 d = at - points[i];
                if (d.y > -2.5f || d.y < -60f || d.x * d.x + d.z * d.z > 4.5f * 4.5f) continue;
                Vector3 back = points[i] + Vector3.up * 1.2f;
                PlayerCharacter pc = me.GetComponent<PlayerCharacter>();
                Rigidbody body = pc != null ? pc.rb : null;
                Diag.Touched("mine rescue");
                me.transform.position = back;
                if (body != null) { body.position = back; body.linearVelocity = Vector3.zero; }
                Plugin.L.LogInfo("Winter Walk: mine: set a player who had fallen under the track back on it");
                return;
            }
        }

        // A gate lets a mantrip through. The gourds open the gates for walkers, but the mantrips run whatever the tower
        // holds, and with the mine shut they drove through closed plank gates at every tunnel mouth (the rider's view in
        // the recording of 2026-11-28). Each gate is now out of the way while a mantrip is within GateReach of it, and
        // back when it has passed. Four times a second, from the places the mantrips were last set at.
        public static float GateReach = 16f;

        // Rays through the room a mantrip and its riders need, the whole line round (not the hall): from each point to
        // the next at five heights in the middle and 0.9 m either side, and 1 m across the bore each way at three heights.
        // That room is clear of the mine's own timber sets (posts 1.25 m from the middle, caps 2.45 m over the rails), so
        // whatever a ray meets is something standing in the bore. (Since release S, 2026-11-29, riders may stand: a
        // standing rider on a mantrip's deck reaches 2.04 m over the rails. The rays went to 1.3 m before, a seated rider's.)
        internal static void SweepBore(Action<RaycastHit> met, out int spans, out int rays)
        {
            spans = 0; rays = 0;
            int n = boreLine.Count;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = boreLine[i], along = boreLine[(i + 1) % n] - a;
                float length = along.magnitude;
                if (length < 0.2f || length > 6f) continue;      // (the gap where the hall is)
                Vector3 dir = along / length;
                float rl = (float)Math.Sqrt(dir.x * dir.x + dir.z * dir.z);
                if (rl < 1e-4f) continue;
                var right = new Vector3(dir.z / rl, 0f, -dir.x / rl);
                spans++;
                foreach (float up in new[] { 0.45f, 0.9f, 1.3f, 1.7f, 2.15f })
                    foreach (float across in new[] { -0.9f, 0f, 0.9f })
                    {
                        rays++;
                        foreach (RaycastHit hit in Physics.RaycastAll(a + Vector3.up * up + right * across, dir, length, ~0, QueryTriggerInteraction.Ignore)) met(hit);
                    }
                foreach (float up in new[] { 0.5f, 1.15f, 2.0f })
                    foreach (int side in new[] { -1, 1 })
                    {
                        rays++;
                        foreach (RaycastHit hit in Physics.RaycastAll(a + Vector3.up * up, right * side, 1f, ~0, QueryTriggerInteraction.Ignore)) met(hit);
                    }
            }
        }

        // For testing (set?path=WinterWalk.MineDriver.TestAudit&value=true, then get ...Audit, or the log): is anything
        // solid standing in the bore? Whatever SweepBore's rays meet that is not the track, a mantrip, a gate or a
        // player is counted by name, with the first places. Run it with every dressing cell switched on
        // (Dresser.NearAll, NearMid and NearFar = 99999) and the gates open or shut as wanted. Things with no collider
        // (grass, a light's stake) it cannot find: those the build leaves out by rule, and a recorded lap
        // (tools\record\ride_full.py, lap_sheets.py) is the check. The post of a mouth's timber frame stood in the
        // bore through three recorded laps, in three frames of 2,900 each: hence this.
        public static bool TestAudit;
        public static string Audit = "not run";
        void RunAudit()
        {
            var count = new Dictionary<string, int>();
            var first = new Dictionary<string, string>();
            Transform tripsAt = tripRoot != null ? tripRoot.transform : null, gatesAt = gates != null ? gates.transform : null;
            SweepBore(hit =>
            {
                Collider c = hit.collider;
                if (c == null || c.name == "Mine Track") return;
                Transform t = c.transform;
                if ((tripsAt != null && t.IsChildOf(tripsAt)) || (gatesAt != null && t.IsChildOf(gatesAt))) return;
                if (t.root.name.StartsWith("PlayerCharacter", StringComparison.Ordinal)) return;
                string name = t.root.name + "/" + c.name;
                int had = count.TryGetValue(name, out int before) ? before : 0;
                count[name] = had + 1;
                if (had == 0) first[name] = Diag.V(hit.point);
                else if (had < 6) first[name] += "; " + Diag.V(hit.point);
            }, out int spans, out int rays);
            var text = new System.Text.StringBuilder();
            text.Append("mine audit: ").Append(spans).Append(" spans of the line, ").Append(rays).Append(" rays; ");
            if (count.Count == 0) text.Append("nothing solid stands in the bore");
            else
            {
                text.Append(count.Count).Append(" kinds of thing in the bore:");
                foreach (KeyValuePair<string, int> kv in count) text.Append(" [").Append(kv.Key).Append(" x").Append(kv.Value).Append(" at ").Append(first[kv.Key]).Append("]");
            }
            Audit = text.ToString();
            Plugin.L.LogInfo("Winter Walk: " + Audit);
        }
        readonly List<Transform> gateList = new List<Transform>();
        readonly List<Vector3> gateAt = new List<Vector3>();
        void GatesForTrips()
        {
            if (gates == null) return;
            if (gateList.Count == 0 || gateList[0] == null)
            {
                gateList.Clear(); gateAt.Clear();
                Transform root = gates.transform;
                for (int i = 0; i < root.childCount; i++) { Transform g = root.GetChild(i); gateList.Add(g); gateAt.Add(g.position); }
            }
            var near = new List<Vector3>(trips.Count);
            foreach (Transform trip in trips) if (trip != null) near.Add(trip.position);
            float reach = GateReach * GateReach;
            for (int i = 0; i < gateList.Count; i++)
            {
                bool clear = true;
                Vector3 g = gateAt[i];
                foreach (Vector3 t in near)
                {
                    float dx = t.x - g.x, dy = t.y - g.y, dz = t.z - g.z;
                    if (dx * dx + dy * dy + dz * dz < reach) { clear = false; break; }
                }
                GameObject go = gateList[i].gameObject;
                if (go.activeSelf != clear) go.SetActive(clear);
            }
        }

        // While the mine is closed the mantrips stand still: they are placed once, not every frame (each placing is
        // several calls into the game and moves colliders), and the tower is asked four times a second
        bool parked;
        float nextOpenCheck;

        void Update()
        {
            using var diag = Diag.Time("mine");
            try
            {
                if (tripRoot == null)
                {
                    if (Underground && snowfall != null && !SnowFall.Running) snowfall.SetActive(true);
                    Underground = false; Sheltered = false; Enclosed = false;      // (snow-air)
                    if (Time.unscaledTime < nextLook || !Setup.Turn()) return;
                    nextLook = Time.unscaledTime + 2f;
                    trips.Clear();
                    plinths.Clear();
                    dressed = false;
                    parked = false; nextOpenCheck = 0f; placedOnce = false;      // (a new walk: the shut mine's mantrips are placed again)
                    if (!Find()) return;
                }
                if (!dressed && Time.unscaledTime >= nextDress && Setup.Turn()) { nextDress = Time.unscaledTime + 10f; Dress(); }
                if (TestAudit) { TestAudit = false; RunAudit(); }
                if (Time.unscaledTime >= nextOpenCheck)
                {
                    nextOpenCheck = Time.unscaledTime + 0.25f;
                    Open = ForceOpen || Unlocks.Mantrips;      // (the mine tower complete: Unlocks.cs)
                    if (Open != openWas) { openWas = Open; placedOnce = false; }      // (shut again: back to the stations)
                    State = ForceOpen ? "open (forced open for testing)" : Open ? "open" : "shut: the mine tower is not complete";
                    if (gates != null && gates.activeSelf == Open) gates.SetActive(!Open);
                    if (!Open) GatesForTrips();
                }
                // The mantrips run once the mine tower is complete, and stand at the stations until then (the user,
                // 2026-12-09: no traversal until its tower is unlocked; from 2026-11-24 they had run whatever the towers held)
                double now = Clock(Mirror.NetworkTime.time + DinoDriver.ClockOffset);      // (the film clock: DinoDriver.TestClockRate)
                bool place = Open || !placedOnce;
                placedOnce = true;
                parked = false;
                float nearestTrip = float.MaxValue;
                for (int i = 0; place && i < trips.Count; i++)
                {
                    if (trips[i] == null) { tripRoot = null; return; }
                    float t = Open ? (float)((now + (double)period * i / trips.Count) % period) : ParkTime(i);      // (shut: at a station)
                    Vector3 at = At(t, out Vector3 heading);
                    trips[i].position = at;
                    nearestTrip = Math.Min(nearestTrip, PhysicsSync.NearSq(at));
                    if (heading.sqrMagnitude > 1e-8f) trips[i].rotation = Quaternion.LookRotation(heading.normalized, Vector3.up);      // nose up or down on the ramps
                }
                PhysicsSync.Moved(nearestTrip);      // (the colliders where the mantrips are drawn, for this frame's rays: the radios, the stop buttons)
                if (Time.unscaledTime >= nextUnderCheck)
                {
                    nextUnderCheck = Time.unscaledTime + 0.25f;
                    CheckUnderground();
                    MoveLights();
                }
            }
            catch (Exception e)
            {
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                Plugin.L.LogWarning("Winter Walk: mine stopped: " + e.GetType().Name + ": " + e.Message);
                tripRoot = null;
                nextLook = Time.unscaledTime + 30f;
            }
        }
    }
}
