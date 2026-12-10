// Winter Walk: the Dino Fight Club in the mine's hall (release S, 2026-11-29; the user: "a 'dinosaur fight club' where
// players can bet on which dinosaur will win in combat. If a player guesses correctly, they are rewarded with an item. The
// fights happen every 60s regardless of player interaction").
//
// The Dinosaurs pack builds it (DinosaursPuzzle.FightClub): "Fight Club" (its frame: +x from Red's corner to Blue's, +z
// towards the hall's middle) with "Fighter Red" and "Fighter Blue" (parts Body, Head, Tail, Leg FL/FR/BL/BR, Head/Angry
// Eyes, as the wandering dinosaurs), "Bet Pad Red" / "Bet Pad Blue" (the pads' middles), the lamps "Fight Lamp Open",
// "Fight Lamp Fight", "Win Lamp Red", "Win Lamp Blue", and the items "Fight Trophy n" in a cabinet.
//
// Every PC runs the same minute from Mirror's network clock, so nothing is sent: 0-40 s bets are open (green lamps; the
// fighters paw the sand), 40 s betting closes (red lamps), three charges at 42, 45.5 and 49 s, the loser is knocked over
// at 50 s and lies until 57, the winner's lamp is lit from 50 s, and they are back in their corners by 60. Who wins is a
// hash of the minute's number: every PC knows it, nobody can choose it. The host alone looks at who stands on each pad
// (within PadReach of its middle) as betting closes, and at 52 s sends a trophy from the cabinet to the winner's pad for
// each player who stood on it (DiscGolf takes trophies left lying back to the cabinet after its RestSeconds).
// For tests: Shift (seconds added to the clock: to reach a moment of the minute), State, Last.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace WinterWalk
{
    public class FightClub : MonoBehaviour
    {
        public FightClub(IntPtr ptr) : base(ptr) { }

        public const float Minute = 60f, BetsClose = 40f, Prize = 52f;
        public static float PadReach = 2.3f;      // metres from a pad's middle that count as standing on it
        public static float Shift;                // for tests: added to the network clock
        public static string State = "not loaded";
        public static string Last = "";           // the last minute's result, as the host saw it
        public static string Trophies = "";       // read-only: how many trophies lie within 3 m of each pad, and in the cabinet

        Transform club, red, blue, padRed, padBlue;
        GameObject lampOpen, lampFight, winRed, winBlue, eyesRed, eyesBlue;
        readonly Transform[][] parts = new Transform[2][];
        float nextLook;
        long counted = -1, rewarded = -1;
        readonly List<IntPtr> onRed = new List<IntPtr>(), onBlue = new List<IntPtr>();
        sealed class Trophy { public BigPuzzleSDK.PuzzleItem item; public Prop prop; public Vector3 home; }
        readonly List<Trophy> trophies = new List<Trophy>();

        static bool IsHost { get { try { return Mirror.NetworkServer.active; } catch (Exception) { return false; } } }

        // who wins the minute: 0 Red, 1 Blue (the same on every PC)
        public static int Winner(long minute)
        {
            unchecked
            {
                ulong h = (ulong)minute * 0x9E3779B97F4A7C15UL;
                h ^= h >> 29; h *= 0xBF58476D1CE4E5B9UL; h ^= h >> 32;
                return (int)(h & 1UL);
            }
        }

        bool Find()
        {
            GameObject go = GameObject.Find("Fight Club");
            if (go == null) return false;
            club = go.transform;
            red = club.Find("Fighter Red"); blue = club.Find("Fighter Blue");
            padRed = club.Find("Bet Pad Red"); padBlue = club.Find("Bet Pad Blue");
            Transform t;
            lampOpen = (t = club.Find("Fight Lamp Open")) != null ? t.gameObject : null;
            lampFight = (t = club.Find("Fight Lamp Fight")) != null ? t.gameObject : null;
            winRed = (t = club.Find("Win Lamp Red")) != null ? t.gameObject : null;
            winBlue = (t = club.Find("Win Lamp Blue")) != null ? t.gameObject : null;
            if (red == null || blue == null || padRed == null || padBlue == null) { State = "the fight club is missing parts"; club = null; return false; }
            string[] names = { "Body", "Head", "Tail", "Leg FL", "Leg FR", "Leg BL", "Leg BR" };
            for (int k = 0; k < 2; k++)
            {
                Transform f = k == 0 ? red : blue;
                parts[k] = new Transform[names.Length];
                for (int i = 0; i < names.Length; i++) parts[k][i] = f.Find(names[i]);
            }
            eyesRed = red.Find("Head/Angry Eyes")?.gameObject;
            eyesBlue = blue.Find("Head/Angry Eyes")?.gameObject;
            trophies.Clear();
            counted = -1; rewarded = -1; onRed.Clear(); onBlue.Clear();      // (a new walk: the minutes count from 0 again)
            foreach (BigPuzzleSDK.PuzzleItem item in FindObjectsOfType<BigPuzzleSDK.PuzzleItem>())
            {
                if (item == null || !item.gameObject.name.StartsWith("Fight Trophy", StringComparison.Ordinal)) continue;
                Prop prop = DiscGolf.PropOf(item);
                if (prop != null && prop.rb != null) trophies.Add(new Trophy { item = item, prop = prop, home = prop.rb.position });
            }
            Plugin.L.LogInfo("Winter Walk: fight club found: " + trophies.Count + " trophies");
            return true;
        }

        static float Smooth(float t) { t = t < 0f ? 0f : t > 1f ? 1f : t; return t * t * (3f - 2f * t); }
        static float Ramp(float p, float a, float b) => Smooth((p - a) / (b - a));

        // A fighter's pose at moment p of the minute: how far it has come out of its corner towards the middle, how far it
        // has rolled over (degrees), its nose up (degrees), its head's nod, its tail's swing, its legs' swing
        static void Pose(int k, int winner, float p, float t, out float along, out float roll, out float rear, out float nod, out float tail, out float legs)
        {
            bool wins = k == winner;
            along = 0f; roll = 0f; rear = 0f;
            nod = 6f * (float)Math.Sin(t * 1.7 + k * 2.1);
            tail = 14f * (float)Math.Sin(t * 1.3 + k);
            legs = 0f;
            float paw = (float)Math.Sin(t * 3.1 + k * 1.3);
            if (p < BetsClose) { legs = paw > 0.6f ? (paw - 0.6f) * 50f : 0f; return; }      // pawing the sand
            // backing up, head down
            along = -0.35f * Ramp(p, 40f, 41.5f);
            nod = 18f * Ramp(p, 40f, 41f);
            float[] charges = { 42f, 45.5f, 49f };
            for (int c = 0; c < charges.Length; c++)
            {
                float s = charges[c];
                if (p < s) break;
                bool final = c == charges.Length - 1;
                float run = Ramp(p, s, s + 0.8f);                 // the charge
                float back = Ramp(p, s + 0.8f, s + 1.3f);         // the clash throws them back
                float home = Ramp(p, s + 1.6f, s + 3.0f);         // and they walk back
                along = Mathf.Lerp(-0.35f, 1.1f, run);
                if (!final) along = Mathf.Lerp(along, 0.4f, back) * (1f - home) + -0.35f * home;
                else if (wins) along = Mathf.Lerp(along, 1.7f, back);                       // the winner drives on...
                else along = Mathf.Lerp(along, -0.9f, back);                                // ...and the loser is thrown back
                legs = (float)Math.Sin(t * 14.0) * 28f * (run - back * 0.6f + (final ? 0f : home * 0.6f));
                nod = 22f - 30f * Ramp(p, s + 0.75f, s + 0.9f) * (1f - Ramp(p, s + 1.0f, s + 1.4f));
            }
            if (p >= 49f)
            {
                if (!wins)
                {
                    roll = 82f * Ramp(p, 50.1f, 50.7f) * (1f - Ramp(p, 57.2f, 58.2f));   // knocked over, and up again
                    legs = roll > 40f ? 20f * (float)Math.Sin(t * 9.0) : legs;           // legs kicking in the air
                    along = Mathf.Lerp(along, 0f, Ramp(p, 58.2f, 59.6f));
                }
                else
                {
                    rear = -14f * Ramp(p, 51f, 51.6f) * (1f - Ramp(p, 56.5f, 57.5f)) * (0.7f + 0.3f * (float)Math.Sin(t * 6.0));   // rearing up
                    tail = 30f * (float)Math.Sin(t * 8.0) * Ramp(p, 51f, 52f);
                    along = Mathf.Lerp(along, 0f, Ramp(p, 57.5f, 59.6f));
                }
            }
        }

        void Place(int k, int winner, float p, float t)
        {
            Transform f = k == 0 ? red : blue;
            Pose(k, winner, p, t, out float along, out float roll, out float rear, out float nod, out float tail, out float legs);
            float side = k == 0 ? -1f : 1f;
            float x = side * (DinoCorner - along);
            float bob = roll < 1f ? 0.03f * (float)Math.Sin(t * 2.0 + k) : 0f;
            f.localPosition = new Vector3(x, 0.06f + bob + roll / 82f * 0.85f, 0f);      // (lying on its side, its body clear of the sand)
            f.localRotation = Quaternion.Euler(0f, k == 0 ? 90f : -90f, 0f) * Quaternion.Euler(rear, 0f, roll * (k == 0 ? 1f : -1f));
            Transform[] ps = parts[k];
            if (ps[1] != null) ps[1].localRotation = Quaternion.Euler(nod, 0f, 0f);
            if (ps[2] != null) ps[2].localRotation = Quaternion.Euler(0f, tail, 0f);
            for (int l = 3; l < 7; l++)
                if (ps[l] != null) ps[l].localRotation = Quaternion.Euler((l == 3 || l == 6 ? 1f : -1f) * legs, 0f, 0f);
        }
        const float DinoCorner = 2.4f;      // DinosaursPuzzle.Corner

        static void Show(GameObject go, bool on) { if (go != null && go.activeSelf != on) go.SetActive(on); }

        void Update()
        {
            using var diag = Diag.Time("fight club");
            try
            {
                float now = Time.unscaledTime;
                if (club == null)
                {
                    if (now < nextLook || !Setup.Turn()) return;
                    nextLook = now + 5f;
                    if (!Find()) return;
                }
                double clock = Mirror.NetworkTime.time + Shift + DinoDriver.ClockOffset;      // (the film clock: DinoDriver.TestClockRate)
                long minute = (long)Math.Floor(clock / Minute);
                float p = (float)(clock - minute * (double)Minute), t = (float)(clock % 1000.0);
                int winner = Winner(minute);
                Camera cam = Camera.main;
                bool near = cam != null && (cam.transform.position - club.position).sqrMagnitude < 90f * 90f;
                if (near)
                {
                    Place(0, winner, p, t);
                    Place(1, winner, p, t);
                    Show(lampOpen, p < BetsClose);
                    Show(lampFight, p >= BetsClose && p < 52f);
                    Show(winRed, p >= 50.2f && winner == 0);
                    Show(winBlue, p >= 50.2f && winner == 1);
                    Show(eyesRed, p >= BetsClose && p < 51f);
                    Show(eyesBlue, p >= BetsClose && p < 51f);
                }
                if (IsHost)
                {
                    if (p >= BetsClose && counted != minute) { counted = minute; Count(); }
                    if (p >= Prize && rewarded != minute && counted == minute) { rewarded = minute; Reward(minute, winner); }
                }
                if (near && Time.frameCount % 30 == 0)
                {
                    int r = 0, bl = 0, home = 0;
                    foreach (Trophy tr in trophies)
                    {
                        if (tr.prop == null || tr.prop.rb == null) continue;
                        Vector3 q = tr.prop.rb.position;
                        if (On(q, padRed.position, 3f)) r++; else if (On(q, padBlue.position, 3f)) bl++; else if ((q - tr.home).sqrMagnitude < 2.25f) home++;
                    }
                    Trophies = "red pad " + r + ", blue pad " + bl + ", cabinet " + home + " of " + trophies.Count;
                }
                State = (p < BetsClose ? "bets open (" + (BetsClose - p).ToString("0") + " s left)" : p < 50f ? "fighting" : (winner == 0 ? "Red Horn" : "Blue Plates") + " won")
                    + (IsHost ? "; on the pads at the bell: red " + onRed.Count + ", blue " + onBlue.Count : "");
            }
            catch (Exception e)
            {
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                Plugin.L.LogWarning("Winter Walk: fight club stopped: " + e.GetType().Name + ": " + e.Message);
                club = null; nextLook = Time.unscaledTime + 30f;
            }
        }

        // host: who stands on each pad as betting closes
        void Count()
        {
            onRed.Clear(); onBlue.Clear();
            var all = PlayerCharacter.allPlayerCharacters;
            if (all == null) return;
            for (int i = 0; i < all.Count; i++)
            {
                PlayerCharacter pc = all[i];
                if (pc == null) continue;
                Vector3 at = pc.transform.position;
                if (On(at, padRed.position)) onRed.Add(pc.Pointer);
                else if (On(at, padBlue.position)) onBlue.Add(pc.Pointer);
            }
        }
        static bool On(Vector3 at, Vector3 pad, float reach = -1f)
        {
            if (reach < 0f) reach = PadReach;
            float dx = at.x - pad.x, dz = at.z - pad.z, dy = at.y - pad.y;
            return dx * dx + dz * dz < reach * reach && dy > -0.5f && dy < 3f;
        }

        // host: a trophy from the cabinet to the winner's pad for every player who stood on it
        void Reward(long minute, int winner)
        {
            List<IntPtr> right = winner == 0 ? onRed : onBlue;
            Transform pad = winner == 0 ? padRed : padBlue;
            int given = 0;
            for (int n = 0; n < right.Count; n++)
            {
                Trophy free = null;
                foreach (Trophy tr in trophies)
                {
                    if (tr.item == null || tr.prop == null) continue;
                    bool held = false;
                    try { held = tr.prop._collidersAreHeld || tr.prop._isInInventory; } catch (Exception) { }
                    // (by the prop's body: the item's own object is only a marker in the game, and stays where it was built)
                    if (!held && tr.prop.rb != null && (tr.prop.rb.position - tr.home).sqrMagnitude < 1.5f * 1.5f) { free = tr; break; }
                }
                if (free == null) break;
                float a = n * 2.4f;
                free.item.SendTo(pad.position + new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a)) * 0.7f + Vector3.up * 0.45f);
                given++;
            }
            if (onRed.Count + onBlue.Count > 0)
            {
                Last = "minute " + minute + ": " + (winner == 0 ? "Red Horn" : "Blue Plates") + " won; " + onRed.Count + " bet on red, " + onBlue.Count + " on blue; " + given + " trophies given";
                Diag.Event("fight club: " + Last);
            }
        }
    }
}
