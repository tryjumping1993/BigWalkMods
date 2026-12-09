// Winter Walk: the planes' missiles (the user, 2026-12-08: "give the planes missile launchers that do 15% max hp to
// godzilla"). Each plane carries a launcher under each wing (the Airfield pack's model). The pilot fires with a short
// press of use while flying, once every MissileReload seconds: their PC tells the host where the plane was and which way
// it pointed (through DinoControl's reports, as noise is told); the host judges the shot against the monster and the
// world, publishes it through the pack's bolt channel (a ninth word, "m"), and every PC draws the missile from that:
// a flame flying at MissileSpeed, and a burst where it ends. A hit takes MonsterMissileShare of the monster's whole
// life when the missile arrives. Missiles harm nothing else.
// For tests: MissileTest (fire from the piloted plane now, or, with no plane, from this player's camera), MissileState.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace WinterWalk
{
    public partial class DinoDriver
    {
        public static float MissileSpeed = 90f, MissileReach = 540f, MissileReload = 8f;
        public static bool MissileTest;
        public static string MissileState = "";

        sealed class Missile { public Vector3 from, dir; public float length; public double t0; public bool hit, burst; public GameObject body; public double burstUntil; }
        readonly List<Missile> missiles = new List<Missile>();
        readonly List<(double at, float damage, uint shooter, bool moth)> missileHits = new List<(double, float, uint, bool)>();
        int useAction = -2; float useDownAt = -1f, nextMissile; bool useWas, missileSide;

        bool UseHeld()
        {
            try
            {
                if (useAction == -2)
                {
                    useAction = -1;
                    for (int id = 0; id < 256 && useAction < 0; id++)
                    {
                        Rewired.InputAction a = Rewired.ReInput.mapping.GetAction(id);
                        if (a == null || a.name == null) continue;
                        string n = a.name.ToLowerInvariant().Replace(" ", "");
                        if (n == "use" || n == "interact" || n == "useitem") useAction = a.id;
                    }
                    Plugin.L.LogInfo("Winter Walk: missiles read use from " + (useAction >= 0 ? "Rewired action " + useAction : "the E key"));
                }
                if (useAction >= 0)
                {
                    Rewired.Player player = Rewired.ReInput.players.GetPlayer(0);
                    if (player != null) return player.GetButton(useAction);
                }
            }
            catch (Exception) { useAction = -1; }
            try { return Input.GetKey(KeyCode.E); } catch (Exception) { return false; }
        }

        // every frame, every PC
        void Missiles(PlayerCharacter me, bool host, double now, float dt)
        {
            // the pilot's trigger: a short press of use (a long one is the radio's switch being held)
            if (me != null)
            {
                Transform plane = PlaneDriver.Piloting ? PlaneDriver.PilotedModel : null;
                bool held = plane != null && UseHeld();
                bool fire = false;
                if (held && !useWas) useDownAt = Time.unscaledTime;
                if (!held && useWas && useDownAt >= 0f && Time.unscaledTime - useDownAt < 0.4f) fire = true;
                useWas = held;
                if (MissileTest) { MissileTest = false; fire = true; nextMissile = 0f; }
                if (fire && Time.unscaledTime >= nextMissile && (plane == null || PlaneDriver.Speed > 8f) && !(plane != null && Radios.Talking(plane, "Front")))
                {
                    nextMissile = Time.unscaledTime + MissileReload;
                    missileSide = !missileSide;
                    Vector3 from, dir;
                    if (plane != null) { dir = plane.forward; from = plane.position + plane.right * (missileSide ? 3.2f : -3.2f) + plane.up * 0.4f + dir * 1.5f; }
                    else { Camera cam = Camera.main; if (cam == null) return; dir = cam.transform.forward; from = cam.transform.position + dir * 2f; }
                    Report("missile " + NetId(me) + " " + F(from.x) + " " + F(from.y) + " " + F(from.z) + " " + dir.x.ToString("0.####", CultureInfo.InvariantCulture) + " " + dir.y.ToString("0.####", CultureInfo.InvariantCulture) + " " + dir.z.ToString("0.####", CultureInfo.InvariantCulture));
                }
                MissileState = plane == null ? "not piloting" : Time.unscaledTime < nextMissile ? "reloading, " + (nextMissile - Time.unscaledTime).ToString("0") + " s" : "ready";
            }
            // host: the hits that have arrived
            if (host)
                for (int i = missileHits.Count - 1; i >= 0; i--)
                {
                    if (now < missileHits[i].at) continue;
                    Kaiju k = kaiju;
                    if (missileHits[i].moth)
                    {
                        Moth mo = moth;
                        if (mo != null && mo.phase == 1)
                        {
                            mo.hp -= missileHits[i].damage; mo.hitAt = now; mAggro = missileHits[i].shooter; mAggroUntil = now + MonsterProvoked; mDirty = true;
                            MothLast = "a missile struck Mothra (life " + Mathf.Max(0f, mo.hp).ToString("0") + ")";
                            Diag.Event(MothLast);
                        }
                    }
                    else if (k != null && k.phase == 1)
                    {
                        k.hp -= missileHits[i].damage; k.hitAt = now; kAggro = missileHits[i].shooter; kAggroUntil = now + MonsterProvoked; kDirty = true;
                        MonsterLast = "a missile struck the monster (life " + Mathf.Max(0f, k.hp).ToString("0") + ")";
                        Diag.Event(MonsterLast);
                    }
                    missileHits.RemoveAt(i);
                }
            // the missiles in the air
            for (int i = missiles.Count - 1; i >= 0; i--)
            {
                Missile m = missiles[i];
                float flown = (float)(now - m.t0) * MissileSpeed;
                if (flown < m.length)
                {
                    Vector3 at = m.from + m.dir * flown;
                    if (m.body != null) { m.body.transform.position = at; }
                    MonsterFire.Kindle(at - m.dir * 1.2f, dt, 0.9f);
                    continue;
                }
                Vector3 end = m.from + m.dir * m.length;
                if (!m.burst)
                {
                    m.burst = true; m.burstUntil = now + (m.hit ? 1.1 : 0.6);
                    if (m.body != null) { Destroy(m.body); m.body = null; }
                    FireSound.Hit(end);
                }
                if (now < m.burstUntil) { MonsterFire.Ground(end, m.hit ? 6f : 3.5f, dt); continue; }
                missiles.RemoveAt(i);
            }
        }

        // host: a pilot's PC says it fired
        void MissileFired(string[] w, double now)
        {
            if (w.Length < 8) return;
            uint shooter = uint.Parse(w[1], CultureInfo.InvariantCulture);
            var from = new Vector3(P(w[2]), P(w[3]), P(w[4]));
            var dir = new Vector3(P(w[5]), P(w[6]), P(w[7]));
            if (dir.sqrMagnitude < 0.5f) return;
            dir.Normalize();
            float length = MissileReach;
            foreach (RaycastHit hit in Physics.RaycastAll(from, dir, MissileReach, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider == null || hit.distance >= length || hit.distance < 6f) continue;      // (not the plane it left, nor its riders)
                if (hit.rigidbody != null && hit.rigidbody.GetComponent<PlayerCharacter>() != null) continue;
                length = hit.distance;
            }
            bool struck = false;
            Kaiju k = kaiju;
            if (k != null && k.phase == 1 && k.root.gameObject.activeInHierarchy)
                foreach (var (part, bounds, isHead) in k.targets)
                {
                    var ray = new Ray(part.InverseTransformPoint(from), part.InverseTransformDirection(dir));
                    if (!bounds.IntersectRay(ray, out float d) || d <= 0f || d >= length) continue;
                    length = d; struck = true;
                }
            bool atMoth = false;
            if (MothRay(from, dir, length, out float md, out _)) { length = md; struck = true; atMoth = true; }      // (Mothra, if she is nearer)
            if (struck) missileHits.Add((now + length / MissileSpeed, (atMoth ? MothMaxHP : MonsterMaxHP) * MonsterMissileShare, shooter, atMoth));
            Vector3 end = from + dir * length;
            MonsterLast = "player " + shooter + " fired a missile: " + (struck ? "it will strike " + (atMoth ? "Mothra " : "the monster ") : "it flies ") + length.ToString("0") + " m";
            Diag.Event(MonsterLast);
            if (publishBolt == null) return;
            string payload = string.Join(" ", new[] { now.ToString("0.###", CultureInfo.InvariantCulture), "0", F(from.x), F(from.y), F(from.z), F(end.x), F(end.y), F(end.z), struck ? "M" : "m" });
            try { publishBolt.Invoke(null, new object[] { payload }); } catch (Exception) { }
        }

        // every PC: the host's word of a missile
        void ReceiveMissile(string[] parts, double now)
        {
            if (!double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double shotAt) || Math.Abs(now - shotAt) > 8.0) return;
            var from = new Vector3(P(parts[2]), P(parts[3]), P(parts[4]));
            var end = new Vector3(P(parts[5]), P(parts[6]), P(parts[7]));
            Vector3 d = end - from;
            if (d.sqrMagnitude < 1f) return;
            var m = new Missile { from = from, dir = d.normalized, length = d.magnitude, t0 = shotAt, hit = parts[8] == "M" };
            MeshRenderer eyes = dinos.Count > 0 && dinos[0].eyes != null ? dinos[0].eyes.GetComponent<MeshRenderer>() : null;
            if (eyes != null && eyes.sharedMaterial != null)
            {
                m.body = new GameObject("Missile");
                LineRenderer line = m.body.AddComponent<LineRenderer>();
                line.sharedMaterial = eyes.sharedMaterial; line.useWorldSpace = false; line.positionCount = 2; line.widthMultiplier = 1f;
                try { line.startWidth = 0.34f; line.endWidth = 0.08f; line.startColor = new Color(1f, 0.95f, 0.8f); line.endColor = new Color(1f, 0.5f, 0.1f); } catch (Exception) { line.widthMultiplier = 0.3f; }
                line.SetPosition(0, Vector3.zero); line.SetPosition(1, new Vector3(0f, 0f, -3.2f));
                m.body.transform.rotation = Quaternion.LookRotation(m.dir);
                m.body.transform.position = from;
            }
            missiles.Add(m);
        }
    }
}
