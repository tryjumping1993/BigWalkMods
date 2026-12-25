using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;

namespace WinterWalk
{
    public partial class DinoDriver
    {
        const float BoltRange = 45f, ReloadSeconds = 1.25f, StunSeconds = 5f;
        const double BoltLifetime = 3.0;
        static readonly CultureInfo BoltCulture = CultureInfo.InvariantCulture;
        static FieldInfo bowsUsedField, boltsField;
        static MethodInfo publishBolt;

        readonly Dictionary<int, float> bowReadyAt = new Dictionary<int, float>();
        readonly Dictionary<int, BigPuzzleSDK.PuzzleItem> bows = new Dictionary<int, BigPuzzleSDK.PuzzleItem>();
        readonly List<(GameObject trace, float expiry)> traces = new List<(GameObject, float)>();

        public static string CrossbowLast = "";
        float nextMountLine;

        void ResetCrossbows()
        {
            bows.Clear();
            bowReadyAt.Clear();
            CrossbowLast = "";
        }

        void Crossbows(PlayerCharacter me, bool host, double now)
        {
            float time = Time.unscaledTime;
            for (int i = traces.Count - 1; i >= 0; i--)
            {
                if (traces[i].expiry > time) continue;
                Destroy(traces[i].trace);
                traces.RemoveAt(i);
            }

            if (me == null || !Present) return;
            if (boltsField == null)
            {
                Type type = ctlReport.DeclaringType;
                bowsUsedField = type.GetField("BowsUsed");
                boltsField = type.GetField("Bolts");
                publishBolt = type.GetMethod("PublishBolt");
                if (boltsField == null) return;
            }

            if (host)
            {
                var uses = (Queue<int>)bowsUsedField.GetValue(null);
                while (uses.Count > 0) FireCrossbow(uses.Dequeue(), time, now);
            }

            var impacts = (Queue<string>)boltsField.GetValue(null);
            while (impacts.Count > 0) ReceiveBolt(me, impacts.Dequeue(), time, now);
        }

        void FireCrossbow(int number, float time, double now)
        {
            if (bowReadyAt.TryGetValue(number, out float ready) && time < ready) return;
            if (!bows.TryGetValue(number, out BigPuzzleSDK.PuzzleItem item) || item == null)
            {
                Transform marker = packRoot.transform.Find("Crossbow " + number);
                item = marker != null ? marker.GetComponent<BigPuzzleSDK.PuzzleItem>() : null;
                if (item == null) return;
                bows[number] = item;
            }

            Prop bow = DiscGolf.PropOf(item);
            var players = PlayerCharacter.allPlayerCharacters;
            if (bow == null || players == null) return;
            PlayerCharacter shooter = null;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerCharacter candidate = players[i];
                if (candidate == null || candidate.hands == null || candidate.hands.heldProp != bow) continue;
                shooter = candidate;
                break;
            }
            if (shooter == null || shooter.cameraTransform == null) return;
            // the press that got the holder onto a dinosaur reaches the host as a bolt too, often once they sit in its saddle
            // (2026-12-12: got on, and a beam went up from the saddle): no shot from a ride under 1.5 s old
            uint holder = NetId(shooter);
            for (int i = 0; i < dinos.Count; i++)
                if (dinos[i].mode == 5 && dinos[i].target == holder && now - dinos[i].t0 < 1.5)
                {
                    bowReadyAt[number] = time;
                    CrossbowLast = "Crossbow " + number + ": the press that got its holder onto dinosaur " + i + ": not a shot";
                    return;
                }

            bowReadyAt[number] = time + ReloadSeconds;
            Vector3 from = shooter.cameraTransform.position;
            Vector3 aim = shooter.cameraTransform.forward;
            float distance = BoltRange;
            PlayerCharacter victim = null;
            foreach (RaycastHit hit in Physics.RaycastAll(from, aim, BoltRange, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider == null || hit.distance >= distance) continue;
                Rigidbody body = hit.rigidbody;
                if ((body != null && (body == shooter.rb || body == bow.rb)) || hit.collider.transform.IsChildOf(shooter.transform)) continue;
                distance = hit.distance;
                victim = body != null ? body.GetComponent<PlayerCharacter>() : null;
            }

            // Player collider sizes change while sitting and holding things. Include the visible head as well.
            for (int i = 0; i < players.Count; i++)
            {
                PlayerCharacter other = players[i];
                if (other == null || other == shooter || other.cameraTransform == null) continue;
                Vector3 head = other.cameraTransform.position - Vector3.up * 0.08f;
                Vector3 to = head - from;
                float along = Vector3.Dot(aim, to);
                float inside = 0.23f * 0.23f - (to - aim * along).sqrMagnitude;
                if (along <= 0f || inside <= 0f) continue;
                float impact = Mathf.Max(0f, along - Mathf.Sqrt(inside));
                if (impact >= distance) continue;
                distance = impact;
                victim = other;
            }

            int dinosaur = -1;
            for (int i = 0; i < dinos.Count; i++)
            {
                Dino d = dinos[i];
                if (!d.root.gameObject.activeInHierarchy || (d.root.position - from).sqrMagnitude > (BoltRange + 10f) * (BoltRange + 10f)) continue;
                if (d.mode == 5 && d.target == NetId(shooter)) continue;      // (a rider fires past their own dinosaur's neck)
                foreach (var (part, bounds) in d.boltTargets)
                {
                    var ray = new Ray(part.InverseTransformPoint(from), part.InverseTransformVector(aim));
                    if (!bounds.IntersectRay(ray, out float impact)) continue;
                    impact = (part.TransformPoint(ray.GetPoint(impact)) - from).magnitude;      // (a hit box is scaled: back into metres)
                    if (impact >= distance) continue;
                    distance = impact;
                    dinosaur = i;
                }
            }

            // point blank at a calm dinosaur the press was to get on it (DinoDriver.Ride.cs, TryMount): no shot, no stun, no reload
            if (dinosaur >= 0 && CalmMode(dinos[dinosaur].mode) && distance <= MountReach + 0.3f)
            {
                bowReadyAt[number] = time;
                CrossbowLast = "Crossbow " + number + ": use on dinosaur " + dinosaur + " " + distance.ToString("0.0", BoltCulture) + " m off: a mount, not a shot";
                if (time >= nextMountLine) { nextMountLine = time + 10f; Diag.Event(CrossbowLast); }
                return;
            }
            if (dinosaur >= 0)
            {
                victim = null;
                Dino d = dinos[dinosaur];
                if (d.mode != 3)
                {
                    GoHome(d, now);
                    d.pos = d.p0 = d.shown;
                    d.target = 0;
                    d.mode = 3;
                    nextPublish = 0f;
                }
            }

            // the monster: a far bigger mark, struck from much further off (DinoDriver.Monster.cs)
            bool monster = false, monsterHead = false, mothra = false;
            if (dinosaur < 0 && MonsterBolt(from, aim, distance < BoltRange ? distance : float.MaxValue, NetId(shooter), now, out float far, out monsterHead))
            {
                distance = far; victim = null; monster = true;
            }
            // (Mothra after him: a beam that strikes him does not reach her, even where she is in front of him)
            else if (dinosaur < 0 && MothBolt(from, aim, distance < BoltRange ? distance : float.MaxValue, NetId(shooter), now, out float mfar, out monsterHead))
            {
                distance = mfar; victim = null; monster = true; mothra = true;
            }

            uint target = victim != null ? NetId(victim) : 0;
            Vector3 end = from + aim * distance;
            CrossbowLast = "Crossbow " + number + " at " + from + " hit " + (monster ? (mothra ? "Mothra" : "the monster") + (monsterHead ? "'s head" : "") + " (life " + (mothra ? moth.hp : kaiju.hp).ToString("0") + ")" : dinosaur >= 0 ? "dinosaur " + dinosaur : target != 0 ? "player " + target : "no player or dinosaur") + " at " + end;
            Diag.Event(CrossbowLast);
            string payload = FormattableString.Invariant($"{now:R} {target} {from.x:R} {from.y:R} {from.z:R} {end.x:R} {end.y:R} {end.z:R}");
            publishBolt.Invoke(null, new object[] { payload });
        }

        void ReceiveBolt(PlayerCharacter me, string text, float time, double now)
        {
            string[] parts = text.Split(' ');
            if (parts.Length == 9 && (parts[8] == "m" || parts[8] == "M")) { ReceiveMissile(parts, now); return; }
            if (parts.Length == 9 && (parts[8] == "h" || parts[8] == "H" || parts[8] == "e")) { ReceiveHook(me, parts, now); return; }
            if (parts.Length != 8 || !double.TryParse(parts[0], NumberStyles.Float, BoltCulture, out double shotAt) ||
                Math.Abs(now - shotAt) > BoltLifetime || !uint.TryParse(parts[1], out uint target)) return;
            if (target != 0 && target == NetId(me) && me.faller != null && !me.faller.isDazed && !SkiDriver.Riding)
            {
                if (me.poser != null && me.poser.currentPose != null) me.actions.ActionExitPose();
                me.faller.TriggerFall();
                Diag.Event("crossbow: player " + target + " fell");
            }

            var from = new Vector3(float.Parse(parts[2], BoltCulture), float.Parse(parts[3], BoltCulture), float.Parse(parts[4], BoltCulture));
            var end = new Vector3(float.Parse(parts[5], BoltCulture), float.Parse(parts[6], BoltCulture), float.Parse(parts[7], BoltCulture));
            if ((from - me.transform.position).sqrMagnitude > 160f * 160f || (end - from).sqrMagnitude < 0.04f) return;
            MeshRenderer eyes = dinos[0].eyes != null ? dinos[0].eyes.GetComponent<MeshRenderer>() : null;
            if (eyes == null || eyes.sharedMaterial == null) return;
            // a light gun's beam (the crossbow's bolt until 2026-12-08): a pale blue line that widens from the crystal, for
            // a quarter of a second
            var trace = new GameObject("Light Gun Beam");
            traces.Add((trace, time + 0.25f));
            LineRenderer line = trace.AddComponent<LineRenderer>();
            line.sharedMaterial = eyes.sharedMaterial;
            line.widthMultiplier = 1f;
            try { line.startWidth = 0.02f; line.endWidth = 0.11f; line.startColor = line.endColor = new Color(0.55f, 0.92f, 1f); } catch (Exception) { line.widthMultiplier = 0.06f; }
            line.positionCount = 2;
            line.SetPosition(0, from + (end - from).normalized * 0.2f);
            line.SetPosition(1, end);
        }
    }
}
