using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace WinterWalk
{
    // The base game's animal calls on the Winter Isle (2026-12-09; the user: "incorporate the natural sounds of animals
    // that the original game has throughout the winter isle").
    //
    // The game places no animals: its AmbiencePlayer plays each biome's beds and, at baked positions over the base island
    // (AmbienceSampleData), the biome's "scatter" calls: AudioScatterContainers of bird and other calls, each with its own
    // intervals and distances round a listener. The isle lies outside those maps, so it heard only the sea and the wind.
    // Here each kind of ground on the isle (woods, shore, open lowland, high ground) has a set of the game's scatter
    // containers, chosen from the game's own sounds by name (Pick; IsleFauna.TestList logs them all); while the camera is
    // well onto the isle, each set plays at the container's own intervals, at the container's own next position round
    // the camera, through the game's own Play (its buses and volume sliders apply), more or less often by how much of
    // that ground is round the listener, thinned in a blizzard, with the night's calls after dark. Nothing underground,
    // in the cavern or indoors. Each PC plays its own: nothing is sent.
    // Tests: TestList (logs every biome's scatter containers and their cues), State, Last, Off, Rate (how often, 1 as the
    // game), Sets (what was chosen).
    internal static class IsleFauna
    {
        public static bool Off, TestList;
        public static float Rate = 1f;
        public static string State = "not started", Last = "", Sets = "";

        // which of the game's scatter containers go where, by name (IsleFauna.TestList lists all 69 of the game's, by
        // biome: 2026-12-09). The calls of the warm months (crickets, frogs) are left out. At night only the quiet calls
        // play, and sparsely.
        static readonly string[][] Table =
        {
            new[] { "ambScatter_bird_woodland_chirp_scrt", "ambScatter_bird_woodland_quiet_scrt", "ambScatter_bird_woodland_sing_scrt", "ambScatter_bird_magpie_sctr", "ambScatter_bird_magpie_quiet_scrt", "ambScatter_bird_kookaburra_sctr" },      // woods
            new[] { "ambScatter_bird_coastal_gull_scrt", "ambScatter_bird_coastal_gull_quiet_scrt" },      // shore
            new[] { "ambScatter_bird_heath_chirp_scrt", "ambScatter_bird_heath_quiet_scrt", "ambScatter_bird_heath_whip_scrt", "ambScatter_bird_marsh_chirp_scrt" },      // open
            new[] { "ambScatter_bird_magpie_quiet_scrt", "ambScatter_bird_heath_quiet_scrt" },      // high
        };
        public static float NightRate = 0.3f;

        sealed class Kind
        {
            public string name;
            public readonly List<AudioScatterContainer> day = new List<AudioScatterContainer>(), night = new List<AudioScatterContainer>();
            public float next;
        }
        static readonly Kind[] kinds = { new Kind { name = "woods" }, new Kind { name = "shore" }, new Kind { name = "open" }, new Kind { name = "high" } };
        static bool picked, warned;
        static float nextPick;
        static readonly System.Random random = new System.Random();
        static Transform follow;

        // once a frame from SkyDriver: weight is how far the camera is onto the island (0..1)
        internal static void Tick(float weight, Vector3 at, float now)
        {
            try
            {
                if (TestList) { TestList = false; List(); }
                if (Off) { State = "off"; return; }
                if (!picked && now >= nextPick) { nextPick = now + 20f; Pick(); }
                if (!picked) return;
                float isle = weight <= 0.9f ? 0f : (weight - 0.9f) / 0.1f;
                if (isle <= 0f) { State = "off the isle"; return; }
                if (MineDriver.Sheltered || CrystalDriver.Cave > 0.3f) { State = "indoors or underground: quiet"; return; }
                if (at.y > 150f && at.y > SnowClimate.ElevAt(at.x, at.z) + 120f) { State = "high over the isle: quiet"; return; }      // (the floating ice island, a plane)
                // how much of each ground is round the listener (sampled over 60 m), and the weather
                float woods = 0f, shore = 0f, open = 0f, high = 0f;
                int n = 0;
                for (int i = 0; i < 9; i++)
                {
                    float ox = i == 0 ? 0f : (float)Math.Cos(i * Math.PI / 4.0) * 45f, oz = i == 0 ? 0f : (float)Math.Sin(i * Math.PI / 4.0) * 45f;
                    float e = SnowClimate.ElevAt(at.x + ox, at.z + oz);
                    if (e < 0f) { shore += 1f; n++; continue; }      // (sea within reach)
                    n++;
                    if (e > 300f) { high += 1f; continue; }
                    if (SnowClimate.ShelterAt(at.x + ox, at.z + oz) > 60) woods += 1f; else open += 1f;
                }
                if (n == 0) return;
                float[] share = { woods / n, Math.Min(1f, shore / n * 2f), open / n * 0.5f, high / n * 0.4f };
                float calm = 1f - 0.85f * Mathf.Clamp01(WeatherDriver.Blizzard);
                bool night = WeatherDriver.Night > 0.5f;
                var sb = new StringBuilder();
                for (int k = 0; k < kinds.Length; k++)
                {
                    Kind kind = kinds[k];
                    var set = night ? kind.night : kind.day;
                    float w = share[k] * calm * isle * Rate * (night ? NightRate : 1f);
                    if (sb.Length > 0) sb.Append(", ");
                    sb.Append(kind.name).Append(' ').Append(w.ToString("0.00", CultureInfo.InvariantCulture));
                    if (set == null || set.Count == 0 || w < 0.05f) { kind.next = Math.Max(kind.next, now + 2f); continue; }
                    if (now < kind.next) continue;
                    AudioScatterContainer c = set[random.Next(set.Count)];
                    float wait = 8f;
                    try { wait = c.GetNextInterval(); } catch (Exception) { }
                    kind.next = now + Math.Max(1.5f, wait) / Math.Max(0.1f, w);
                    Play(c, at);
                }
                State = (night ? "night" : "day") + ": " + sb;
            }
            catch (Exception e)
            {
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                if (!warned) { warned = true; Plugin.L.LogWarning("Winter Walk: animal sounds stopped: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
                Off = true;
            }
        }

        static void Play(AudioScatterContainer c, Vector3 at)
        {
            if (follow == null)
            {
                var go = new GameObject("Isle Fauna Listener");
                UnityEngine.Object.DontDestroyOnLoad(go);
                follow = go.transform;
            }
            follow.position = at;
            // somewhere in the trees or over the shore round the listener (the game's containers all reach 0 m: its own
            // scatter positions are baked, so the distance is ours to give)
            double ang = random.NextDouble() * Math.PI * 2.0, r = 15.0 + random.NextDouble() * 45.0;
            Vector3 where = at + new Vector3((float)(Math.Cos(ang) * r), 3f + (float)random.NextDouble() * 9f, (float)(Math.Sin(ang) * r));
            // the game's own play: its bus, volume and the player's sliders
            c.Play(where, follow.gameObject, null, false, null, -1.0, -1f, null, null, null, null);
            Last = c.name + " at " + where.x.ToString("0") + ", " + where.y.ToString("0") + ", " + where.z.ToString("0");
        }

        static IEnumerable<(string biome, AudioScatterContainer c)> All()
        {
            AmbiencePlayer player = AmbiencePlayer.Instance;
            AmbienceSoundData data = player != null ? player.SoundData : null;
            if (data == null || data.Sounds == null) yield break;
            foreach (AmbienceSound s in data.Sounds)
            {
                if (s == null || s.ScatterSounds == null) continue;
                foreach (AudioScatterContainer c in s.ScatterSounds) if (c != null) yield return (s.BiomeName ?? "", c);
            }
        }

        static void Pick()
        {
            foreach (Kind k in kinds) { k.day.Clear(); k.night.Clear(); }
            var byName = new Dictionary<string, AudioScatterContainer>();
            foreach (var (biome, c) in All()) if (!byName.ContainsKey(c.name)) byName[c.name] = c;
            if (byName.Count == 0) { State = "the game's ambience is not loaded yet"; return; }
            var missing = new List<string>();
            for (int k = 0; k < kinds.Length; k++)
                foreach (string n in Table[k])
                {
                    if (!byName.TryGetValue(n, out var c)) { missing.Add(n); continue; }
                    kinds[k].day.Add(c);
                    if (n.Contains("quiet")) kinds[k].night.Add(c);
                }
            picked = true;
            var sb = new StringBuilder();
            foreach (Kind k in kinds) sb.Append(sb.Length > 0 ? "; " : "").Append(k.name).Append(' ').Append(k.day.Count).Append(" calls (").Append(k.night.Count).Append(" at night)");
            Sets = sb.ToString();
            Plugin.L.LogInfo("Winter Walk: animal sounds: " + Sets + (missing.Count > 0 ? "; not in this game: " + string.Join(", ", missing) : ""));
        }

        static void List()
        {
            var sb = new StringBuilder("Winter Walk: the game's scatter sounds:");
            foreach (var (biome, c) in All())
            {
                sb.Append("\n  ").Append(biome).Append(" / ").Append(c.name)
                  .Append(": every ").Append(c.MinInterval.ToString("0.#")).Append('-').Append(c.MaxInterval.ToString("0.#"))
                  .Append(" s, ").Append(c.MinDistance.ToString("0")).Append('-').Append(c.MaxDistance.ToString("0")).Append(" m; cues");
                try
                {
                    if (c.Cues != null) foreach (SoundCue cue in c.Cues) if (cue != null) sb.Append(' ').Append(cue.name).Append(cue.Clip != null ? " (" + cue.Clip.name + ", " + cue.Clip.length.ToString("0.0") + " s)" : "");
                }
                catch (Exception) { }
            }
            Plugin.L.LogInfo(sb.ToString());
        }
    }
}
