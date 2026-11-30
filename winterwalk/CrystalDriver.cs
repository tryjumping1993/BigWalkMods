// The Crystal Cavern: the lances' shots, the beams, and being inside the mountain.
//
// The cavern's pack (CrystalCavernPuzzle.cs) has crystal lances to pick up. A player holding one who presses use fires
// it: a beam from where they look. Only that player's own PC knows where they aimed, so each PC judges its own
// player's shot (a ray from the camera to the first solid thing; a great crystal's collider is named
// "Crystal Target k") and tells the pack's CrystalShots script, which passes it to the host; the host decides what
// the shot did and tells every PC to draw the beam ("Crystal Beam n" and "Crystal Spark n", four of each, in the
// pack). The shooter's own beam is drawn at once and its echo from the host is not drawn twice.
//
// Cave (0..1) says how far this PC's camera is inside the cavern ("Indoors Crystal Cavern" and "Indoors Crystal
// Passage", boxes in the pack): SkyDriver takes the mist and most of the sky's light away by it, and MineDriver stops
// the snowfall in the same boxes.
//
// For tests: get?path=WinterWalk.CrystalDriver.State ; TestShot = k fires at great crystal k from where the player
// stands (-1: straight ahead), whatever they hold; Off.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;

namespace WinterWalk
{
    internal static class CrystalDriver
    {
        public static bool Off;
        public static int TestShot;
        public static float Cave;
        public static string State = "not started";
        public static int Shots, Hits;
        public static float BeamSeconds = 0.35f;      // live setting: how long a beam shows

        static GameObject root;
        static readonly Transform[] beams = new Transform[4], sparks = new Transform[4];
        static readonly float[] beamUntil = new float[4];
        static Transform hall, way, down;
        static readonly List<Prop> lances = new List<Prop>();
        static float nextLook, nextLances, nextFire, nextInside, inside;
        static int useAction = -1, beamAt, beamSeen = -1;
        static float nextAction;
        static bool wasUse, told;
        static string ownBeam = "";

        // CrystalShots (in the packs' script assembly), by reflection
        static MethodInfo report;
        static FieldInfo beamText, beamVersion;
        static bool Bind()
        {
            if (report != null) return true;
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = asm.GetType("CrystalShots");
                if (t == null) continue;
                report = t.GetMethod("Report"); beamText = t.GetField("Beam"); beamVersion = t.GetField("BeamVersion");
                return report != null;
            }
            return false;
        }

        static string F(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);

        static bool Use()
        {
            if (useAction < 0 && Time.unscaledTime >= nextAction)
            {
                nextAction = Time.unscaledTime + 5f;
                try
                {
                    for (int id = 0; id < 256; id++)
                    {
                        Rewired.InputAction a = Rewired.ReInput.mapping.GetAction(id);
                        if (a != null && a.name == "use") { useAction = a.id; break; }
                    }
                }
                catch (Exception) { }
            }
            if (useAction < 0) return false;
            try { Rewired.Player p = Rewired.ReInput.players.GetPlayer(0); return p != null && p.GetButton(useAction); }
            catch (Exception) { return false; }
        }

        static void Find()
        {
            root = GameObject.Find("CrystalCavern");
            hall = null; way = null; down = null; lances.Clear(); beamSeen = -1;
            for (int i = 0; i < 4; i++) { beams[i] = null; sparks[i] = null; beamUntil[i] = 0f; }
            if (root == null) { State = "no Crystal Cavern pack loaded"; return; }
            Transform t = root.transform;
            for (int i = 0; i < t.childCount; i++)
            {
                Transform c = t.GetChild(i);
                string n = c.name;
                if (n == "Indoors Crystal Cavern") hall = c;
                else if (n == "Indoors Crystal Passage") way = c;
                else if (n == "Indoors Crystal Descent") down = c;      // (the way down to the mine)
                else if (n.StartsWith("Crystal Beam ", StringComparison.Ordinal) && int.TryParse(n.Substring(13), out int b) && b >= 1 && b <= 4) beams[b - 1] = c;
                else if (n.StartsWith("Crystal Spark ", StringComparison.Ordinal) && int.TryParse(n.Substring(14), out int s) && s >= 1 && s <= 4) sparks[s - 1] = c;
            }
            State = "found: " + (hall != null ? "hall, " : "no hall, ") + (way != null ? "passage, " : "no passage, ") + (beams[0] != null ? "beams" : "no beams");
            Plugin.L.LogInfo("Winter Walk: Crystal Cavern " + State);
        }

        static void FindLances()
        {
            lances.Clear();
            foreach (BigPuzzleSDK.PuzzleItem item in UnityEngine.Object.FindObjectsOfType<BigPuzzleSDK.PuzzleItem>())
            {
                if (item == null || !item.gameObject.name.StartsWith("Crystal Lance", StringComparison.Ordinal)) continue;
                Prop prop = DiscGolf.PropOf(item);
                if (prop != null) lances.Add(prop);
            }
            if (!told && lances.Count > 0) { told = true; Plugin.L.LogInfo("Winter Walk: Crystal Cavern: " + lances.Count + " crystal lances"); }
        }

        static bool InBox(Transform box, Vector3 p)
        {
            if (box == null) return false;
            Vector3 q = box.InverseTransformPoint(p);
            return Math.Abs(q.x) < 0.5f && Math.Abs(q.y) < 0.5f && Math.Abs(q.z) < 0.5f;
        }

        static void Draw(Vector3 from, Vector3 to, float now)
        {
            int slot = beamAt++ % 4;
            Vector3 along = to - from;
            float length = along.magnitude;
            if (length < 0.05f) return;
            Transform beam = beams[slot], spark = sparks[slot];
            if (beam != null)
            {
                beam.position = from;
                beam.rotation = Quaternion.LookRotation(along / length);
                beam.localScale = new Vector3(1f, 1f, length);
                beam.gameObject.SetActive(true);
            }
            if (spark != null)
            {
                spark.position = to - along / length * 0.15f;
                spark.rotation = Quaternion.LookRotation(along / length);
                spark.gameObject.SetActive(true);
            }
            beamUntil[slot] = now + BeamSeconds;
        }

        // This PC's player fires from 'eye' along 'dir'
        static void Fire(Transform player, Vector3 eye, Vector3 dir, Vector3 muzzle, float now)
        {
            nextFire = now + 0.4f;
            float nearest = 170f; string hitName = null;
            foreach (RaycastHit hit in Physics.RaycastAll(eye, dir, 170f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider == null || hit.distance >= nearest || (player != null && hit.collider.transform.IsChildOf(player))) continue;
                nearest = hit.distance; hitName = hit.collider.name;
            }
            Vector3 end = eye + dir * nearest;
            int k = 0;
            if (hitName != null && hitName.StartsWith("Crystal Target ", StringComparison.Ordinal)) int.TryParse(hitName.Substring(15), out k);
            Shots++; if (k > 0) Hits++;
            string text = k.ToString(CultureInfo.InvariantCulture) + " " + F(muzzle.x) + " " + F(muzzle.y) + " " + F(muzzle.z) + " " + F(end.x) + " " + F(end.y) + " " + F(end.z);
            ownBeam = text;
            Draw(muzzle, end, now);
            State = "shot " + Shots + ": " + (k > 0 ? "great crystal " + k : hitName ?? "nothing") + " at " + nearest.ToString("0.0", CultureInfo.InvariantCulture) + " m";
            Diag.Event("crystal lance: " + State);
            if (Bind()) try { report.Invoke(null, new object[] { text }); } catch (Exception e) { Plugin.L.LogWarning("Winter Walk: the Crystal Cavern's script did not take the shot: " + (e.InnerException ?? e).Message); }
        }

        // Once a frame (SkyDriver.Update)
        internal static void Tick(float now)
        {
            if (Off) { Cave = 0f; return; }
            try
            {
                if (root == null)
                {
                    Cave = Math.Max(0f, Cave - Time.unscaledDeltaTime);
                    if (now < nextLook) return;
                    nextLook = now + 3f;
                    if (Mirror.NetworkClient.localPlayer == null) return;
                    Find();
                    if (root == null) return;
                }
                for (int i = 0; i < 4; i++)
                    if (beamUntil[i] > 0f && now >= beamUntil[i])
                    {
                        beamUntil[i] = 0f;
                        if (beams[i] != null) beams[i].gameObject.SetActive(false);
                        if (sparks[i] != null) sparks[i].gameObject.SetActive(false);
                    }
                Camera cam = Camera.main;
                if (cam == null) return;
                Transform camT = cam.transform;
                // inside the mountain? (five times a second)
                if (now >= nextInside)
                {
                    nextInside = now + 0.2f;
                    Vector3 at = camT.position;
                    inside = InBox(hall, at) || InBox(way, at) || InBox(down, at) ? 1f : 0f;
                }
                float step = Time.unscaledDeltaTime / 1.5f;
                Cave = inside > Cave ? Math.Min(inside, Cave + step) : Math.Max(inside, Cave - step);
                // beams the host tells of (other players', and this one's own echo, which is not drawn twice)
                if (Bind() && beamVersion != null)
                {
                    int version = (int)beamVersion.GetValue(null);
                    if (version != beamSeen)
                    {
                        bool first = beamSeen < 0;
                        beamSeen = version;
                        string text = beamText.GetValue(null) as string;
                        if (!first && !string.IsNullOrEmpty(text))
                        {
                            int space = text.IndexOf(' ');
                            string rest = space > 0 ? text.Substring(space + 1) : "";
                            if (rest == ownBeam) ownBeam = "";
                            else
                            {
                                string[] p = rest.Split(' ');
                                if (p.Length >= 7)
                                    Draw(new Vector3(float.Parse(p[1], CultureInfo.InvariantCulture), float.Parse(p[2], CultureInfo.InvariantCulture), float.Parse(p[3], CultureInfo.InvariantCulture)),
                                         new Vector3(float.Parse(p[4], CultureInfo.InvariantCulture), float.Parse(p[5], CultureInfo.InvariantCulture), float.Parse(p[6], CultureInfo.InvariantCulture)), now);
                            }
                        }
                    }
                }
                // this PC's player and their lance
                Mirror.NetworkIdentity me = Mirror.NetworkClient.localPlayer;
                if (me == null) return;
                bool stale = false;
                foreach (Prop lance in lances) if (lance == null) { stale = true; break; }
                if ((lances.Count == 0 || stale) && now >= nextLances && Setup.Turn()) { nextLances = now + 6f; FindLances(); }
                bool use = Use();
                bool pressed = use && !wasUse;
                wasUse = use;
                if (TestShot != 0)
                {
                    int k = TestShot; TestShot = 0;
                    Vector3 dir = camT.forward;
                    if (k > 0)
                    {
                        Transform target = root.transform.Find("Target " + k + "/Crystal Target " + k);
                        if (target == null) { State = "no great crystal " + k; return; }
                        dir = (target.position - camT.position).normalized;
                    }
                    Fire(me.transform, camT.position, dir, camT.position + dir * 0.7f - Vector3.up * 0.2f, now);
                    return;
                }
                if (!pressed || now < nextFire || lances.Count == 0) return;
                PlayerCharacter pc = me.GetComponent<PlayerCharacter>();
                Prop held = pc != null && pc.hands != null ? pc.hands.heldProp : null;
                if (held == null) return;
                bool holding = false;
                foreach (Prop lance in lances) if (lance != null && lance.Pointer == held.Pointer) { holding = true; break; }
                if (!holding) return;
                Vector3 forward = camT.forward;
                Fire(me.transform, camT.position, forward, camT.position + forward * 0.55f - camT.up * 0.27f, now);
            }
            catch (Exception e)
            {
                Off = true;
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                Plugin.L.LogWarning("Winter Walk: the Crystal Cavern's driver stopped: " + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
