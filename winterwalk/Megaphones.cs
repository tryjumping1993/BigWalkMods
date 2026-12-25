// Megaphones that everybody hears (2026-12-24, the user: "the megaphone does not work for all players (only the local
// player)"). The game has three megaphones and gives each a channel of its own ("MegaphoneA", B, C) and a mixer of its own.
// The SDK's are all copies of the first, so every megaphone on the island (and that one on the mainland) had one channel and
// one mixer between them. What that does, read from the game's own code:
//   - RadioVoiceAssigner.OnAssign: with one talker on a channel every radio on it plays the voice, each from its own place;
//     with two, none plays any (two people using two megaphones silenced both).
//   - VoicePlayer.Update: a megaphone's speaker sets its mixer's levels every frame from its own distance to the listener,
//     whether it is in use or not. So the copies lying about, hundreds of metres off, kept turning down the one in use. Its
//     holder hears themself another way, which is why it worked for them alone.
// So each megaphone gets a channel of its own, and a mixer only while its voice is playing (one with none skips all of
// that); of several playing on one mixer the nearest to the camera has it. Each PC does this for itself: which channel a
// radio is on, and what a mixer is set to, are never sent.
//
// Tests: State, Last (what each did last), Off (before the walk: as it was), Count.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace WinterWalk
{
    public class Megaphones : MonoBehaviour
    {
        public Megaphones(IntPtr ptr) : base(ptr) { }

        public static bool Off;
        public static int Count;
        public static string State = "not started", Last = "";
        const string Ours = "BCW Megaphone ";

        sealed class One
        {
            public RadioVoiceAssigner radio; public VoicePlayer voice; public Transform at; public string name;
            public AudioMixer mixer; public IntPtr id;      // its mixer, once its speaker has woken
            public bool playing, has;
        }
        readonly List<One> all = new List<One>();
        float nextLook;
        int generation = -1, named;

        void Look()
        {
            all.RemoveAll(m => m.radio == null || m.voice == null);
            var radios = RadioVoiceAssigner.allRadios;
            if (radios == null) return;
            for (int i = 0; i < radios.Count; i++)
            {
                RadioVoiceAssigner r = radios[i];
                if (r == null || r.voicePlayer == null) continue;
                string room = r.roomName;
                if (room == null || !(room.StartsWith("Megaphone", StringComparison.Ordinal) || room.StartsWith(Ours, StringComparison.Ordinal))) continue;
                bool known = false;
                foreach (One m in all) if (m.radio.Pointer == r.Pointer) { known = true; break; }
                if (known || r.isBroadcasting || r.isReceiveing) continue;      // (in use: at the next look)
                if (!room.StartsWith(Ours, StringComparison.Ordinal)) r.roomName = Ours + (++named) + " (was " + room + ")";
                all.Add(new One { radio = r, voice = r.voicePlayer, at = r.voicePlayer.transform, name = r.roomName });
                Last = r.roomName + " has a channel of its own";
            }
            if (Count != all.Count) { Count = all.Count; Plugin.L.LogInfo("Winter Walk: megaphones: " + Count + ", each on a channel of its own"); }
        }

        void Update()
        {
            using var diag = Diag.Time("megaphones");
            try
            {
                if (Off) { State = "off"; return; }
                float now = Time.unscaledTime;
                if (generation != WalkRuntime.Generation) { generation = WalkRuntime.Generation; all.Clear(); Count = 0; nextLook = 0f; }
                if (!WalkRuntime.CanDiscover) { State = "no walk"; return; }
                if (now >= nextLook) { nextLook = now + 3f; Look(); }
                int playing = 0;
                foreach (One m in all)
                {
                    if (m.radio == null || m.voice == null) { nextLook = 0f; m.playing = false; continue; }
                    // (its mixer comes from its speaker's sound as that first wakes, and again if the speaker is switched off and on)
                    AudioMixer mine = m.voice._megaphoneMixer;
                    if (mine != null) { m.mixer = mine; m.id = mine.Pointer; m.has = true; } else m.has = false;
                    bool was = m.playing;
                    m.playing = m.radio.isReceiveing;
                    if (m.playing) playing++;
                    if (m.playing != was) { Last = m.name + (m.playing ? " is heard" : " is quiet"); Diag.Event("megaphones: " + Last + (m.playing && m.at != null ? " at " + Diag.V(m.at.position) : "")); }
                }
                foreach (One m in all)
                {
                    if (m.mixer == null || m.voice == null) continue;
                    bool want = m.playing;
                    if (want && playing > 1)
                        foreach (One o in all)
                            if (o != m && o.playing && o.id == m.id && Nearer(o, m)) { want = false; break; }
                    if (want != m.has) { m.voice._megaphoneMixer = want ? m.mixer : null; m.has = want; }
                }
                State = all.Count + " megaphones, " + playing + " heard";
            }
            catch (Exception e)
            {
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                WalkRuntime.Warn("megaphones", e);
                all.Clear(); nextLook = Time.unscaledTime + 10f;
            }
        }

        static bool Nearer(One a, One b)
        {
            Camera cam = Camera.main;
            if (cam == null || a.at == null || b.at == null) return false;
            Vector3 c = cam.transform.position;
            float da = (a.at.position - c).sqrMagnitude, db = (b.at.position - c).sqrMagnitude;
            return da < db || (da == db && a.radio.Pointer.ToInt64() < b.radio.Pointer.ToInt64());
        }
    }
}
