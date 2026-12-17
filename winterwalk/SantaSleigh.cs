// Winter Walk: Santa's sleigh over the isle (2026-12-17; the user: "randomly at night with a mean arrival time of every 20 minutes of nighttime, have a big
// walk player model in Santa's sleigh with all the reindeer fly over the summit and across the island accompanied with some subtle jingle bell sounds and a
// "ho, ho, ho!" The sleigh and the straps for the reindeer should be adorned with christmas lights"). The sleigh, the team and what he wears are the
// SantaSleigh pack's (SantaSleighPuzzle.cs).
//
// The host counts the real minutes the isle has spent in the dark (the sky's clock between NightFrom and NightTo: some five minutes of every fifteen) and
// sends him off each time a wait drawn anew from an exponential of MeanMinutes has gone by, so the flights come at random, one in twenty dark minutes on
// average (config SantaMeanMinutes; 0: never). It lays the way: in from the sea behind the mountain, over the summit, down over the lowland by the plaza
// and by a player or two who are about (or the lodge, the airfield, ... when nobody is), and away; and publishes it as one line, "S1|when|x,z;x,z;..." with
// the summit the second point, through the pack's IceControl of the kind "sleigh". Every PC draws the same curve through those places, as high over the
// isle's ground as it must be (Course), and sets every deer, the sleigh and the straps on it from the network clock: nothing else is sent.
//
// Santa is the game's own player model: copies of a player's parts as they are in the game (head, nose, torso, bottom, hands, feet, and the limbs, which the
// game's own LimbSpline bends), dyed red, on a rig of ours (Puppet), wearing the pack's hat, beard, belt and fur. He holds the reins, looks at this PC's
// player when he passes by and waves.
// Tests: TestFly (host: now), TestHere (host: now, by this PC's player first), TestAt s (holds the flight there, seconds; -1 lets go), TestFrom s (lets it run on from there, on this PC), TestStop, TestParts (how
// the player's parts lie: Parts); State, Last, Due.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BigPuzzleSDK;
using UnityEngine;
using static WinterWalk.QuadRig;

namespace WinterWalk
{
    public class SantaSleigh : MonoBehaviour
    {
        public SantaSleigh(IntPtr ptr) : base(ptr) { }

        public static bool TestFly, TestHere, TestStop, TestParts, NoLights;
        public static float TestAt = -1f, TestFrom = -1f;
        public static float NightFrom = 20f, NightTo = 3.5f;      // the sky's hours he may set out in (a flight takes three more)
        public static float Speed = 28f, OverSummit = 48f, OverLand = 29f, Dive = 0.56f, Beside = 44f, Big = 1.32f;      // (Beside: so far to one side of a player he passes; straight overhead there is nothing to see but runners. Big: the team and he are that much larger than life: from the ground they are small enough)
        public static float BellLevel = 1f, HoLevel = 0.6f, BellNear = 34f, HoNear = 75f;      // (the distance a sound is at full strength within)
        public static string State { get; private set; } = "not started";
        public static string Last = "", Due = "", Parts = "";

        static Flight flight;
        void Update()
        {
            using var diag = Diag.Time("santa");
            if (!WalkRuntime.CanDiscover || !IcePuzzles.Linked) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            if (flight == null) flight = new Flight();
            IcePuzzles.One(flight, Mirror.NetworkTime.time + DinoDriver.ClockOffset, cam.transform.position);      // (the film clock: DinoDriver.TestClockRate)
            State = flight.Say;
        }

        // ---- the way: a smooth curve through the places, as high as the ground under it asks ----
        sealed class Course
        {
            const float Step = 3f; float[] px, py, pz; public float Length; public readonly List<float> Calls = new List<float>();      // (where he calls out)
            public Course(List<Vector2> way)
            {
                // a Catmull-Rom curve through the places, stepped evenly, then eased (the team is twenty metres long: no sharp turns)
                var p = new List<Vector2>(); int n = way.Count; Vector2 W(int i) => i < 0 ? way[0] * 2f - way[1] : i >= n ? way[n - 1] * 2f - way[n - 2] : way[i];
                for (int i = 0; i < n - 1; i++)
                {
                    Vector2 a = W(i - 1), b = W(i), c = W(i + 1), d = W(i + 2); int steps = Math.Max(2, (int)((c - b).magnitude / Step));
                    for (int k = 0; k < steps; k++) { float t = k / (float)steps; p.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t)); }
                }
                p.Add(way[n - 1]);
                for (int pass = 0; pass < 3; pass++) p = Ease2(p, 34);
                // evenly again
                var q = new List<Vector2> { p[0] }; float left = Step; for (int i = 1; i < p.Count; i++) { Vector2 a = p[i - 1], d = p[i] - a; float l = d.magnitude; if (l < 1e-5f) continue; while (left <= l) { q.Add(a + d * (left / l)); left += Step; } left -= l; }
                int m = q.Count; px = new float[m]; py = new float[m]; pz = new float[m]; Length = (m - 1) * Step;
                int summit = Nearest(q, way[1]), last = Nearest(q, way[n - 2]); float top = 0f;
                for (int i = 0; i < m; i++)
                {
                    px[i] = q[i].x; pz[i] = q[i].y; float g = 0f;
                    for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) g = Math.Max(g, SnowClimate.ElevAt(px[i] + a * 22f, pz[i] + b * 22f));
                    float over = Dist(px[i], pz[i], way[1].x, way[1].y) < 150f ? OverSummit : OverLand; py[i] = g + over; if (i == summit) top = py[i];
                }
                for (int i = 0; i <= summit; i++) py[i] = Math.Max(py[i], top - 0.06f * (summit - i) * Step);                      // in: high, from far out
                for (int i = last; i < m; i++) py[i] = Math.Max(py[i], Math.Min(330f, OverLand + 0.2f * (i - last) * Step));      // away: climbing
                var need = (float[])py.Clone();
                for (int i = 1; i < m; i++) py[i] = Math.Max(py[i], py[i - 1] - Dive * Step);      // no steeper down than this
                for (int i = m - 2; i >= 0; i--) py[i] = Math.Max(py[i], py[i + 1] - 0.34f * Step);      // nor up
                for (int pass = 0; pass < 3; pass++) py = Ease1(py, 16);
                float lack = 0f; for (int i = 0; i < m; i++) lack = Math.Max(lack, need[i] - 14f - py[i]); if (lack > 0f) for (int i = 0; i < m; i++) py[i] += lack;
                for (int i = 1; i < n - 1; i++) { float s = Nearest(q, way[i]) * Step - 45f; if (Calls.Count == 0 || s - Calls[Calls.Count - 1] > 330f) Calls.Add(s); }
            }
            static float Dist(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
            static int Nearest(List<Vector2> q, Vector2 to) { int best = 0; float d = 1e18f; for (int i = 0; i < q.Count; i++) { float e = (q[i] - to).sqrMagnitude; if (e < d) { d = e; best = i; } } return best; }
            static List<Vector2> Ease2(List<Vector2> p, int half)
            {
                int n = p.Count; var sx = new double[n + 1]; var sz = new double[n + 1]; for (int i = 0; i < n; i++) { sx[i + 1] = sx[i] + p[i].x; sz[i + 1] = sz[i] + p[i].y; }
                var r = new List<Vector2>(n); for (int i = 0; i < n; i++) { int h = Math.Min(half, Math.Min(i, n - 1 - i)), a = i - h, b = i + h + 1; r.Add(new Vector2((float)((sx[b] - sx[a]) / (b - a)), (float)((sz[b] - sz[a]) / (b - a)))); } return r;
            }
            static float[] Ease1(float[] p, int half)
            {
                int n = p.Length; var s = new double[n + 1]; for (int i = 0; i < n; i++) s[i + 1] = s[i] + p[i];
                var r = new float[n]; for (int i = 0; i < n; i++) { int h = Math.Min(half, Math.Min(i, n - 1 - i)), a = i - h, b = i + h + 1; r[i] = (float)((s[b] - s[a]) / (b - a)); } return r;
            }
            public Vector3 At(float s)
            {
                float f = s / Step; int i = Math.Max(0, Math.Min(px.Length - 2, (int)Math.Floor(f))); f -= i; Vector3 r = default;      // (on past its ends, straight)
                r.x = px[i] + (px[i + 1] - px[i]) * f; r.y = py[i] + (py[i + 1] - py[i]) * f; r.z = pz[i] + (pz[i + 1] - pz[i]) * f; return r;
            }
            public void Frame(float s, out Vector3 at, out Quaternion turn)
            {
                at = (At(s - 1.5f) + At(s) * 2f + At(s + 1.5f)) * 0.25f; Vector3 f = At(s + 4f) - At(s - 4f), a = At(s + 9f) - At(s), b = At(s) - At(s - 9f);
                double bend = Math.IEEERemainder(Math.Atan2(a.x, a.z) - Math.Atan2(b.x, b.z), 2 * Math.PI) / 9.0; float lean = Clamp((float)(Math.Atan(bend * Speed * Speed / 9.81) * 180 / Math.PI) * 0.8f, -30f, 30f);      // (into the turn)
                turn = Quaternion.LookRotation(f) * Quaternion.Euler(0f, 0f, -lean);
            }
        }

        // ---- a reindeer's gallop on nothing ----
        sealed class Deer
        {
            public Transform root; public float along, aside, offset; readonly Transform spine, chest, n1, n2, skull, tail, jaw; readonly Transform[] leg = new Transform[14]; public readonly Dictionary<string, Transform> marks = new Dictionary<string, Transform>();
            static readonly string[] Names = { "Fore UL", "Fore LL", "Fore FL", "Fore UR", "Fore LR", "Fore FR", "Hind UL", "Hind KL", "Hind LL", "Hind FL", "Hind UR", "Hind KR", "Hind LR", "Hind FR" };
            public Deer(Transform t, int i)
            {
                root = t; Vector3 p = t.localPosition; along = p.z; aside = p.x; offset = Frac(i * 0.37f) * 0.35f + (i % 2) * 0.12f;
                spine = Deep(t, "Spine"); chest = Deep(t, "Chest"); n1 = Deep(t, "Neck 1"); n2 = Deep(t, "Neck 2"); skull = Deep(t, "Skull"); tail = Deep(t, "Tail 1"); jaw = Deep(t, "Jaw");
                for (int k = 0; k < Names.Length; k++) leg[k] = Deep(t, Names[k]);
                foreach (string m in new[] { "Hitch L", "Hitch R", "Ring", "Bit L", "Bit R" }) marks[m] = Deep(t, m);
            }
            static void Turn(Transform t, float x, float y = 0f, float z = 0f) { if (t != null) t.localRotation = U(Euler(x, y, z)); }
            static float S(float turns) => (float)Math.Sin(turns * 6.2831853f);
            public void Gallop(float t, float look)
            {
                float f = t * 1.72f + offset;
                for (int s = 0; s < 2; s++)
                {
                    // the forelegs reach out and fold under; the hind legs drive back from the hip, the hocks opening last
                    float a = f + s * 0.11f, h = f + 0.46f + s * 0.1f; int o = s * 3, q = 6 + s * 4;
                    Turn(leg[o], -20f - 38f * S(a)); Turn(leg[o + 1], 34f + 36f * S(a - 0.23f)); Turn(leg[o + 2], 22f + 24f * S(a - 0.3f));
                    Turn(leg[q], 8f - 36f * S(h)); Turn(leg[q + 1], 16f + 22f * S(h - 0.2f)); Turn(leg[q + 2], -14f - 20f * S(h - 0.24f)); Turn(leg[q + 3], 26f + 20f * S(h - 0.32f));
                }
                Turn(spine, 4f * S(f + 0.2f)); Turn(chest, 3.5f * S(f + 0.3f)); Turn(n1, 10f - 6f * S(f + 0.15f), look * 0.4f); Turn(n2, 4f - 4f * S(f + 0.1f), look * 0.3f); Turn(skull, -8f + 7f * S(f + 0.05f), look * 0.3f); Turn(tail, -18f + 14f * S(f * 2f)); Turn(jaw, 4f + 4f * S(f));
            }
            public float Rise(float t) => 0.075f * S(t * 1.72f + offset + 0.12f);
            public float Rock(float t) => 4.5f * S(t * 1.72f + offset + 0.3f);
        }

        // ---- Santa: a player's parts on a rig of ours ----
        sealed class Puppet
        {
            public readonly GameObject go; readonly Transform bottom, torso, head; readonly Transform[] hand = new Transform[2], cuff = new Transform[2], foot = new Transform[2], shoulder = new Transform[2], elbow = new Transform[2], hip = new Transform[2], knee = new Transform[2]; readonly LimbSpline[] limbs = new LimbSpline[4];
            readonly List<Material> dyed = new List<Material>(); float yawSm, pitchSm, waveSm; public int Made;
            public static readonly Color Suit = new Color(0.62f, 0.012f, 0.018f), Skin = new Color(0.80f, 0.42f, 0.28f), NoseRed = new Color(0.78f, 0.17f, 0.12f), Mitt = new Color(0.9f, 0.9f, 0.88f), Boot = new Color(0.02f, 0.018f, 0.018f);
            // how the game's meshes are turned in the frame of a body that faces +z (read in the game, TestParts; the body's and feet's by GearFit)
            static Transform Make(string name, Transform under) { var g = new GameObject(name); g.transform.SetParent(under, false); return g.transform; }

            public Puppet(PlayerCharacter pc, Transform sleigh, Transform dress)
            {
                go = new GameObject("Santa"); go.transform.SetParent(sleigh, false); Transform r = go.transform;
                bottom = Make("Bottom", r); torso = Make("Torso", r); head = Make("Head", r); for (int i = 0; i < 2; i++) { string lr = i == 0 ? " L" : " R"; hand[i] = Make("Hand" + lr, r); foot[i] = Make("Foot" + lr, r); shoulder[i] = Make("Shoulder" + lr, r); elbow[i] = Make("Elbow" + lr, r); hip[i] = Make("Hip" + lr, r); knee[i] = Make("Knee" + lr, r); }
                var found = new Dictionary<string, Transform>(); Names(pc.kernal, found); Transform F(string n) => found.TryGetValue(n, out Transform t) ? t : null;
                Quaternion face = Quaternion.Inverse(pc.kernal.rotation);
                Part(F("BodyBall_LOD1 - bottom"), bottom, GearFit.PelvisRest, Suit, F("pelvis_bone")); Part(F("BodyBall_LOD1 - torso"), torso, GearFit.ChestRest, Suit, F("chest_bone"));
                Transform headMesh = F("head_mesh_LOD0"), headBone = F("head_bone");
                Part(headMesh, head, HeadRest, Skin, headBone); Transform nose = F("nose_mesh_LOD0");
                if (nose != null && headMesh != null && Made > 2)      // (where it sits on the head)
                {
                    Transform n = Copy(nose, NoseRed); n.SetParent(head, false); n.localPosition = new Vector3(0f, -0.004f, 0.182f); n.localRotation = headBone != null ? Quaternion.Inverse(headBone.rotation) * nose.rotation : Quaternion.identity; n.localScale = Vector3.one * 0.43f;      // (a button of a nose: the player's own stands out twice as far)
                }
                for (int i = 0; i < 2; i++)
                {
                    Transform h = F(i == 0 ? "left_hand_mesh" : "right_hand_mesh"); if (h != null) Part(h.Find("BodyBall_LOD1"), hand[i], Quaternion.identity, Mitt, null);
                    Part(F(i == 0 ? "foot_mesh_LOD1 left" : "foot_mesh_LOD1 right"), foot[i], i == 0 ? GearFit.FootRestL : GearFit.FootRestR, Boot, F(i == 0 ? "foot_Target_bone_L" : "foot_Target_bone_R"));
                }
                PlayerArms arms = pc.arms; PlayerRegistry reg = pc.registry;
                if (arms != null) { Limb(0, arms.leftArmLimbSpline, shoulder[0], elbow[0], hand[0], Suit); Limb(1, arms.rightArmLimbSpline, shoulder[1], elbow[1], hand[1], Suit); }
                if (reg != null) { Limb(2, reg.leftLegLimbSpline, hip[0], knee[0], foot[0], Suit); Limb(3, reg.rightLegLimbSpline, hip[1], knee[1], foot[1], Suit); }
                void Wear(string name, Transform on) { Transform t = dress != null ? dress.Find(name) : null; if (t == null) return; t.SetParent(on, false); t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity; }
                Wear("Santa Hat", head); Wear("Santa Beard", head); Wear("Santa Belt", bottom); Wear("Santa Collar", torso); Wear("Santa Cuff L", r); Wear("Santa Cuff R", r); cuff[0] = r.Find("Santa Cuff L"); cuff[1] = r.Find("Santa Cuff R");
            }
            public static Quaternion HeadRest = new Quaternion(0f, 0f, 0f, 1f);
            static void Names(Transform t, Dictionary<string, Transform> found) { for (int i = 0; i < t.childCount; i++) { Transform c = t.GetChild(i); if (!found.ContainsKey(c.name)) found[c.name] = c; Names(c, found); } }

            Transform Copy(Transform from, Color dye)
            {
                var g = new GameObject("Santa's " + from.name); g.AddComponent<MeshFilter>().sharedMesh = from.GetComponent<MeshFilter>().sharedMesh; MeshRenderer mine = g.AddComponent<MeshRenderer>(), his = from.GetComponent<MeshRenderer>();
                var src = his.sharedMaterials; var mats = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Material>(src.Length); for (int i = 0; i < src.Length; i++) { var m = new Material(src[i]); if (m.HasProperty("_Color0")) m.SetColor("_Color0", dye); dyed.Add(m); mats[i] = m; }
                mine.sharedMaterials = mats; mine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; mine.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; mine.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; return g.transform;
            }
            // a part under its anchor: turned as it is on a body at rest, its ball's middle at the anchor (a foot: its bone)
            void Part(Transform from, Transform on, Quaternion rest, Color dye, Transform bone)
            {
                if (from == null) return;
                Transform t = Copy(from, dye); Quaternion inBone = bone != null ? Quaternion.Inverse(bone.rotation) * from.rotation : Quaternion.identity; t.SetParent(on, false); t.localRotation = rest * inBone; Vector3 s = from.lossyScale; t.localScale = s; Made++;
                Vector3 c = from.GetComponent<MeshFilter>().sharedMesh.bounds.center; bool isFoot = on.name.StartsWith("Foot", StringComparison.Ordinal);
                t.localPosition = isFoot && bone != null ? rest * (Quaternion.Inverse(bone.rotation) * (from.position - bone.position)) : -(t.localRotation * Vector3.Scale(c, s));
            }
            void Limb(int k, LimbSpline from, Transform a, Transform m, Transform b, Color dye)
            {
                if (from == null) return;
                var g = UnityEngine.Object.Instantiate((UnityEngine.Object)from.gameObject, go.transform).Cast<GameObject>(); g.name = "Santa's " + from.name; g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; g.layer = 0;
                for (int i = g.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(g.transform.GetChild(i).gameObject);
                LimbSpline l = g.GetComponent<LimbSpline>(); l.startTransform = a; l.handleTransform = m; l.endTransform = b; MeshRenderer r = g.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.enabled = true; g.SetActive(true);
                Material mat = new Material(from.meshRenderer != null ? from.meshRenderer.sharedMaterial : r.sharedMaterial); mat.SetColor("_Color0", dye); r.sharedMaterial = mat; l._materialInstance = mat; dyed.Add(mat); limbs[k] = l; Made++;
            }
            public void Drop() { if (go != null) UnityEngine.Object.Destroy(go); foreach (Material m in dyed) if (m != null) UnityEngine.Object.Destroy(m); }

            // on the seat (the sleigh's frame): 'laugh' 0..1, 'wave' 0..1, looking at a place or ahead
            public void Sit(Vector3 seat, float t, float laugh, float wave, bool looks, Vector3 at, float dt, Transform reinL, Transform reinR)
            {
                float S(float f) => (float)Math.Sin(t * f * 6.2831853f); waveSm = Ease(waveSm, wave, 4f, dt); float shake = laugh * Math.Abs(S(2.9f)) * 0.02f, sway = S(0.31f) * 0.012f;
                Vector3 b = seat + new Vector3(sway * 0.4f, 0.205f + shake * 0.5f, 0f), c = b + new Vector3(sway, 0.345f + shake, 0.012f - laugh * 0.02f), h = c + new Vector3(sway, 0.275f, 0.02f - laugh * 0.03f);
                bottom.localPosition = b; bottom.localRotation = U(Euler(-3f, 0f, sway * 120f)); bottom.localScale = new Vector3(1f + shake * 1.2f, 1f - shake, 1f + shake * 1.6f); torso.localPosition = c; torso.localRotation = U(Euler(4f - laugh * 10f, 0f, 0f)); head.localPosition = h;
                float yaw = S(0.11f) * 12f, pitch = 2f; if (looks) { Vector3 to = go.transform.InverseTransformPoint(at) - h; yaw = Clamp((float)(Math.Atan2(to.x, to.z) * 180 / Math.PI), -95f, 95f); pitch = Clamp(-(float)(Math.Atan2(to.y, Math.Sqrt(to.x * to.x + to.z * to.z)) * 180 / Math.PI), -40f, 42f); }
                yawSm = Ease(yawSm, yaw, 2.5f, dt); pitchSm = Ease(pitchSm, pitch - laugh * 16f, 4f, dt); head.localRotation = U(Euler(pitchSm, yawSm, S(0.17f) * 4f));
                for (int i = 0; i < 2; i++)
                {
                    float s = i == 0 ? -1f : 1f; Vector3 rest = b + new Vector3(s * 0.175f, 0.16f + 0.018f * S(1.72f + i * 0.02f), 0.36f + 0.02f * S(0.86f)), up = c + new Vector3(0.36f + 0.1f * S(1.5f), 0.42f + 0.03f * S(3f), 0.06f), p = i == 1 ? Vector3.Lerp(rest, up, waveSm * waveSm * (3f - 2f * waveSm)) : rest;
                    Vector3 sh = c + new Vector3(s * 0.06f, 0.02f, 0.01f), el = Vector3.Lerp(sh, p, 0.5f) + new Vector3(s * (0.1f + 0.06f * (i == 1 ? waveSm : 0f)), -0.085f, -0.03f); shoulder[i].localPosition = sh; elbow[i].localPosition = el; hand[i].localPosition = p;
                    if (cuff[i] != null) { Vector3 d = (p - el).normalized; cuff[i].localPosition = p - d * 0.075f; cuff[i].localRotation = Quaternion.LookRotation(d); }
                    hip[i].localPosition = b + new Vector3(s * 0.09f, -0.12f, 0.1f); knee[i].localPosition = b + new Vector3(s * 0.15f, -0.05f, 0.36f); foot[i].localPosition = new Vector3(s * 0.14f, 0.5f, seat.z + 0.5f); foot[i].localRotation = U(Euler(-8f, s * 9f, 0f));
                }
                reinL.localPosition = hand[0].localPosition; Vector3 other = hand[0].localPosition + new Vector3(0.05f, 0f, 0f); reinR.localPosition = Vector3.Lerp(hand[1].localPosition, other, waveSm);      // (both reins in one hand while he waves)
                for (int i = 0; i < 4; i++) if (limbs[i] != null) limbs[i].RefreshShaderMode();
            }
        }

        static string Describe(PlayerCharacter pc)
        {
            var sb = new StringBuilder(); Quaternion inv = Quaternion.Inverse(pc.kernal.rotation); Vector3 o = pc.kernal.position; var todo = new Stack<Transform>(); todo.Push(pc.kernal);
            string V(Vector3 v) => v.x.ToString("0.####", CultureInfo.InvariantCulture) + "," + v.y.ToString("0.####", CultureInfo.InvariantCulture) + "," + v.z.ToString("0.####", CultureInfo.InvariantCulture);
            while (todo.Count > 0)
            {
                Transform t = todo.Pop(); for (int i = 0; i < t.childCount; i++) todo.Push(t.GetChild(i)); string n = t.name;
                if (!(n.Contains("_LOD") || n.EndsWith("_empty", StringComparison.Ordinal) || n == "head_bone" || n == "chest_bone" || n == "pelvis_bone" || n.StartsWith("foot_Target", StringComparison.Ordinal))) continue;
                Quaternion q = inv * t.rotation; MeshFilter f = t.GetComponent<MeshFilter>(); Bounds b = f != null && f.sharedMesh != null ? f.sharedMesh.bounds : default;
                sb.AppendLine(n + " (" + t.parent.name + ") at " + V(inv * (t.position - o)) + " turn " + q.x.ToString("0.####", CultureInfo.InvariantCulture) + "," + q.y.ToString("0.####", CultureInfo.InvariantCulture) + "," + q.z.ToString("0.####", CultureInfo.InvariantCulture) + "," + q.w.ToString("0.####", CultureInfo.InvariantCulture) + " scale " + V(t.lossyScale) + " mesh middle " + V(b.center) + " half " + V(b.extents));
            }
            return sb.ToString();
        }

        sealed class Flight : IcePuzzles.Part
        {
            public Flight() : base("sleigh") { }
            protected override bool Always => true;

            // places worth passing over, when nobody is about (the lodge, the plaza, the airfield, the hamlet's meadow, the north shore, the lake)
            static readonly Vector2[] Sights = { new Vector2(-997f, -1190f), new Vector2(-705f, -795f), new Vector2(-530f, -870f), new Vector2(-610f, -965f), new Vector2(-1180f, -700f), new Vector2(-740f, -1050f), new Vector2(-1090f, -1560f) };
            static readonly Vector2 Summit = new Vector2(-1800f, -1490f), Plaza = new Vector2(-705f, -795f), Ice = new Vector2(-600f, -880f);

            readonly System.Random random = new System.Random(Guid.NewGuid().GetHashCode()); double dark, dueAt = -1, lastNow = -1, t0 = -1e9; int seenWalk = -1;
            Course course; Transform team, sleigh, dress, seatMark, reinL, reinR; readonly List<Deer> deer = new List<Deer>(); readonly List<(Transform node, Transform on)> ropes = new List<(Transform, Transform)>(); Puppet santa; AudioSource bells; readonly Light[] lights = new Light[6]; readonly float[] ranges = new float[6]; int calls; float laughUntil; double nextPuppet;

            protected override void Found()
            {
                End1(); if (santa != null) { santa.Drop(); santa = null; } course = null; t0 = -1e9; deer.Clear(); ropes.Clear(); foreach (Light old in lights) if (old != null) UnityEngine.Object.Destroy(old.gameObject);
                team = T("Santa Sleigh"); if (team == null) { SantaSleigh.Last = "no sleigh in the pack"; return; }
                sleigh = team.Find("Sleigh"); dress = team.Find("Santa Dress"); seatMark = sleigh.Find("Santa Seat"); reinL = sleigh.Find("Rein L"); reinR = sleigh.Find("Rein R");
                for (int i = 0; i < 9; i++) { Transform t = team.Find("Deer " + i); if (t != null) deer.Add(new Deer(t, i)); }
                for (int i = 0; i < team.childCount; i++)
                {
                    Transform n = team.GetChild(i); if (!n.name.StartsWith("Rope ", StringComparison.Ordinal)) continue; string[] f = n.name.Split('|'); Transform on = null;
                    if (f[1] == "Sleigh") on = sleigh.Find(f[2]); else if (int.TryParse(f[1].Substring(5), out int k) && k < deer.Count) deer[k].marks.TryGetValue(f[2], out on);
                    if (on != null) ropes.Add((n, on));
                }
                Transform nose = deer.Count > 0 ? Deep(deer[0].root, "Nose") : null;
                (Transform on, Vector3 at, Color c, float range)[] lamps = { (sleigh, new Vector3(0f, 2.15f, 1.15f), new Color(1f, 0.83f, 0.62f), 6.5f), (team, new Vector3(0f, 2.7f, 5.4f), new Color(1f, 0.82f, 0.62f), 8f), (team, new Vector3(0f, 2.7f, 12.4f), new Color(1f, 0.82f, 0.62f), 8f), (nose ?? team, nose != null ? new Vector3(0f, 1.42f, 1.42f) : new Vector3(0f, 1.5f, 15f), new Color(1f, 0.14f, 0.08f), 3f),
                    (team, new Vector3(0f, -1.3f, 1.8f), new Color(1f, 0.82f, 0.62f), 8f), (team, new Vector3(0f, -1.3f, 9f), new Color(1f, 0.82f, 0.62f), 9f) };      // (two from below, for whoever looks up)
                for (int i = 0; i < lights.Length; i++) { var g = new GameObject("Sleigh Light " + i); g.transform.SetParent(lamps[i].on, false); g.transform.localPosition = lamps[i].at; Light l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = lamps[i].c; l.range = ranges[i] = lamps[i].range; l.shadows = LightShadows.None; l.intensity = 0f; lights[i] = l; }
                SantaSleigh.Last = deer.Count + " reindeer, " + ropes.Count + " straps' ends";
            }

            // ---- the host: when, and by what way ----
            protected override void Begin() { }
            protected override void End() { }
            public override void Asked(string[] f, double now) { }
            double Wait() => -Math.Log(1.0 - random.NextDouble()) * 60.0 * Math.Max(0.5, Plugin.SantaMean.Value);
            static bool Dark => WeatherDriver.Hour >= NightFrom || WeatherDriver.Hour < NightTo;
            protected override void Host(double now)
            {
                double dt = lastNow < 0 ? 0 : Math.Max(0, Math.Min(1, now - lastNow)); lastNow = now;
                if (seenWalk != Session.Generation || dueAt < 0) { seenWalk = Session.Generation; dark = 0; dueAt = Wait(); }
                bool up = course != null; if (Dark && !up) dark += dt;
                Due = F(dark / 60, "0.0") + " dark minutes of " + F(dueAt / 60, "0.0");
                if (TestStop) { TestStop = false; Publish(""); return; }
                bool test = TestFly || TestHere; if (!test && (Plugin.SantaMean.Value <= 0f || !Dark || up || dark < dueAt)) return;
                if (!SnowClimate.Loaded || team == null) return;
                var way = Lay(TestHere); TestFly = TestHere = false; dark = 0; dueAt = Wait();
                var sb = new StringBuilder("S1|" + F(now + 1.5, "0.00") + "|"); for (int i = 0; i < way.Count; i++) sb.Append(i > 0 ? ";" : "").Append(F(way[i].x, "0")).Append(',').Append(F(way[i].y, "0"));
                Publish(sb.ToString()); SantaSleigh.Last = "he sets out: " + sb; Diag.Event("santa: " + SantaSleigh.Last);
            }
            static string F(double v, string f) => IcePuzzles.F(v, f);
            List<Vector2> Lay(bool here)
            {
                float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
                // who is about, down on the isle or the land beside it
                var by = new List<Vector2>(); IReadOnlyList<PuzzlePlayer> all = PuzzleSDK.players; for (int i = 0; all != null && i < all.Count; i++) { PuzzlePlayer p = all[i]; if (p == null || !p.isOnline) continue; Vector3 q = p.position; if (q.y < 160f && q.x < -330f && q.x > Dresser.X0 && q.z > Dresser.Z0 && q.z < Dresser.Z1 + 100f && (!here || p.isLocal)) { var w = new Vector2(q.x, q.z); Vector2 to = (w - Summit).normalized; by.Add(w + new Vector2(-to.y, to.x) * (Beside * (random.Next(2) == 0 ? 1f : -1f) * (here ? 1f : R(0.75f, 1.35f)))); } }
                while (by.Count > 2) by.RemoveAt(random.Next(by.Count));
                var pool = new List<Vector2>(Sights); while (by.Count < 2) { int k = random.Next(pool.Count); by.Add(pool[k]); pool.RemoveAt(k); } if (!here) by.Add(Plaza);
                by.Sort((a, b) => (a - Summit).sqrMagnitude.CompareTo((b - Summit).sqrMagnitude));
                float a0 = R(2.45f, 4.1f); var way = new List<Vector2> { Summit + new Vector2((float)Math.Cos(a0), (float)Math.Sin(a0)) * 1000f, Summit };      // (in from the sea in the west)
                foreach (Vector2 p in by) if ((p - way[way.Count - 1]).magnitude > 190f) way.Add(p);
                if (way.Count < 3) way.Add(Plaza);
                Vector2 l = way[way.Count - 1], d = (l - way[way.Count - 2]).normalized; float turn = R(-0.5f, 0.5f); d = new Vector2(d.x * (float)Math.Cos(turn) - d.y * (float)Math.Sin(turn), d.x * (float)Math.Sin(turn) + d.y * (float)Math.Cos(turn)); way.Add(l + d * 1000f); return way;
            }

            // ---- every PC ----
            protected override void Heard(string[] f)
            {
                End1(); course = null; if (f.Length < 3 || f[0] != "S1") return;
                var way = new List<Vector2>(); foreach (string s in f[2].Split(';')) { string[] p = s.Split(','); way.Add(new Vector2((float)IcePuzzles.D(p[0]), (float)IcePuzzles.D(p[1]))); }
                t0 = IcePuzzles.D(f[1]); if (way.Count < 4 || team == null || !SnowClimate.Loaded || Mirror.NetworkTime.time - t0 > 400) return;
                course = new Course(way); calls = 0;
            }
            void End1() { if (team != null && team.gameObject.activeSelf) team.gameObject.SetActive(false); if (bells != null) { UnityEngine.Object.Destroy(bells.gameObject); bells = null; } }

            protected override void Draw(double now, Vector3 eye, bool near)
            {
                if (TestParts) { TestParts = false; var id = Mirror.NetworkClient.localPlayer; Parts = id != null ? Describe(id.GetComponent<PlayerCharacter>()) : "no player"; Plugin.L.LogInfo("santa's parts:\n" + Parts); }
                if (course == null) { Say = "in the stable; " + Due; return; }
                if (TestFrom >= 0f) { t0 = now - TestFrom; calls = 0; while (calls < course.Calls.Count && course.Calls[calls] < TestFrom * Speed) calls++; TestFrom = -1f; }
                double t = TestAt >= 0f ? TestAt : now - t0; float s = (float)(t * Speed); if (t < 0) return;
                if (s > course.Length + 20f) { End1(); course = null; Say = "gone by"; if (IcePuzzles.IsHost) Publish(""); return; }
                if (!team.gameObject.activeSelf) team.gameObject.SetActive(true);
                float dt = Math.Min(Time.deltaTime, 0.1f), clock = (float)(now % 5000.0);
                if (santa == null && now > nextPuppet) { nextPuppet = now + 3; try { var id = Mirror.NetworkClient.localPlayer; PlayerCharacter pc = id != null ? id.GetComponent<PlayerCharacter>() : null; if (pc != null && pc.kernal != null) santa = new Puppet(pc, sleigh, dress); } catch (Exception e) { WalkRuntime.Warn("santa himself", e); nextPuppet = now + 60; } }

                // the team on its way, the sleigh behind, each where it is on the curve and turned along it
                course.Frame(s + 6f * Big, out _, out Quaternion mean); course.Frame(s, out Vector3 at, out Quaternion turn); at.y += 0.1f * (float)Math.Sin(clock * 1.9) + 0.05f * (float)Math.Sin(clock * 3.1);
                if (team.localScale.x != Big) team.localScale = new Vector3(Big, Big, Big);
                team.position = at; team.rotation = mean; sleigh.position = at; sleigh.rotation = turn * Quaternion.Euler(1.6f * (float)Math.Sin(clock * 1.3), 0f, 2.2f * (float)Math.Sin(clock * 0.9));
                foreach (Deer d in deer) { course.Frame(s + d.along * Big, out Vector3 p, out Quaternion q); d.root.position = p + q * new Vector3(d.aside, d.Rise(clock) + 0.16f, 0f) * Big; d.root.rotation = q * Quaternion.Euler(d.Rock(clock), 0f, 0f); d.Gallop(clock, 0f); }

                float far = (at - eye).magnitude; bool calling = Time.time < laughUntil;
                if (santa != null) santa.Sit(seatMark.localPosition, clock, calling ? 1f : 0f, far < 210f && (calling || far < 120f) ? 1f : 0f, far < 260f, eye, dt, reinL, reinR);
                foreach (var r in ropes) { r.node.position = r.on.position; r.node.rotation = mean; }
                float night = (NoLights ? 0f : 0.25f + 0.75f * WeatherDriver.Night) * (1f + 2.2f * Smooth(20f, 75f, far));      // (brighter from afar, where a lamp's light on them is all there is to know them by)
                 for (int i = 0; i < lights.Length; i++) if (lights[i] != null) { lights[i].enabled = true; lights[i].range = ranges[i] * Big; lights[i].intensity = (i == 3 ? 0.42f + 0.12f * (float)Math.Sin(clock * 2.6) : i == 0 ? 1.5f : 1.8f) * night; }

                // bells all the way, and his call over the summit and over each place he passes
                if (bells == null) { bells = Sound("Bells", at, 1f, 1f, true); if (bells != null) { bells.minDistance = BellNear; bells.maxDistance = 900f; bellGain = bells.volume; } }
                if (bells != null) { bells.transform.position = at + turn * new Vector3(0f, 1f, 7f); bells.volume = bellGain * BellLevel; bells.minDistance = BellNear; }
                while (calls < course.Calls.Count && s >= course.Calls[calls])
                {
                    if (s - course.Calls[calls] < Speed * 0.6f) { AudioSource ho = Sound("Ho", at, HoLevel * 2f, 0.97f + 0.03f * (calls % 3)); if (ho != null) { ho.minDistance = HoNear; ho.maxDistance = 1500f; ho.transform.SetParent(sleigh, true); } laughUntil = Time.time + 2.3f; }
                    calls++;
                }
                Say = "flying, " + F(t, "0") + " s of " + F(course.Length / Speed, "0") + ", at " + F(at.x, "0") + ", " + F(at.y, "0") + ", " + F(at.z, "0") + ", " + F(far, "0") + " m off; he calls at " + string.Join(" ", course.Calls.ConvertAll(c => F(c / Speed, "0"))) + "; " + (santa != null ? santa.Made + " parts of him" : "no player to make him of yet");
            }
            float bellGain = 1f;
        }
    }
}
