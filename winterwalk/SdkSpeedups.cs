// Winter Walk's help for the puzzle SDK: lookups it is slow at that we can answer, so the frame that builds every puzzle
// on joining a walk is shorter. Nothing here changes what the SDK builds: only how quickly it finds the game's objects.
using System;
using System.Collections.Generic;
using HarmonyLib;

namespace WinterWalk
{
    internal static class SdkSpeedups
    {
        // The SDK's "Circle" lamp (PuzzleLightType.Circle) has no known place in the world (GameRefs.Light.ExactPath gives
        // none), so every one was found by going through every lamp in the game, our own lamp copies too: 13 ms each and
        // slower as copies add lamps. Our puzzles have 40 of them, half a second of the build frame (2026-11-23). The search
        // always finds the train's flood light at this place, so the SDK is told it and looks it up directly (and keeps
        // it for the next lamp). Where it is not, the SDK searches as before.
        internal const string CircleLamp = "TrainSystem/TrainNew/TrainCarNew B(5)/CarriageBody/CarriageContentsFront/TrainLightFlood";

        internal static void Apply()
        {
            try
            {
                Type light = AccessTools.TypeByName("BigPuzzleSDK.GameRefs+Light");
                var target = light != null ? AccessTools.Method(light, "ExactPath") : null;
                if (target == null) { Plugin.L.LogWarning("Winter Walk: the SDK's lamp places were not found (another SDK version?): its Circle lamps are found by searching"); return; }
                new Harmony("bwm.winterwalk.sdk").Patch(target, postfix: new HarmonyMethod(typeof(SdkSpeedups), nameof(ExactPathPostfix)));
                Plugin.L.LogInfo("Winter Walk: the SDK looks its Circle lamps up at " + CircleLamp);
            }
            catch (Exception e) { Plugin.L.LogWarning("Winter Walk: the SDK's lamp lookup was not sped up: " + e.GetType().Name + ": " + e.Message); }
            ApplyMovedModel();
            ApplyTickets();
        }

        // ---- the network ids the SDK passes over ----
        // The SDK numbers every switch, state, pose and holder of the puzzles it builds from 1000 up, passing over the
        // ids the game's own objects hold ON THAT PC (Tickets.CollectVanilla), and the host tells joiners only where each
        // puzzle's numbers start. The game's ids lie at random all through the range and which objects are loaded
        // differs by lobby size and by when a PC looks (this PC as a joiner on 2026-12-07 passed over 532 ids and ended
        // at 6628; hosting alone, 557 and 6518), so inside a puzzle the numbers slipped between PCs after the first id
        // one passed over and the other did not: lamps, displays, doors and telescopes after that point never heard the
        // host (players: "only the host can see the puzzle progress indicator lights"). So every PC passes over one
        // list instead, shipped beside the plugin: WinterIsle.tickets, every id the game uses at any lobby size, made
        // from the game itself (start it with BWM_TICKET_DUMP naming a file and host: the set is written there; see
        // tools	ickets.py). The list is for one build of the game; with another the SDK is left as it is.
        static HashSet<ushort> shipped; static string shippedFor = "";
        public static string Tickets = "not applied";
        static void ApplyTickets()
        {
            try
            {
                Type tickets = AccessTools.TypeByName("BigPuzzleSDK.Tickets");
                var target = tickets != null ? AccessTools.Method(tickets, "CollectVanilla") : null;
                if (target == null) { Plugin.L.LogWarning("Winter Walk: the SDK's network id numbering was not found (another SDK version?): ids may differ between PCs"); return; }
                string file = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "WinterIsle.tickets");
                if (System.IO.File.Exists(file))
                {
                    var set = new HashSet<ushort>();
                    foreach (string line in System.IO.File.ReadAllLines(file))
                    {
                        if (line.StartsWith("game ", StringComparison.Ordinal)) { shippedFor = line.Substring(5).Trim(); continue; }
                        if (ushort.TryParse(line.Trim(), out ushort id)) set.Add(id);
                    }
                    if (set.Count > 0) shipped = set;
                }
                new Harmony("bwm.winterwalk.sdk.tickets").Patch(target, postfix: new HarmonyMethod(typeof(SdkSpeedups), nameof(CollectPostfix)));
                Tickets = shipped != null ? "list of " + shipped.Count + " ids for game " + shippedFor : "no WinterIsle.tickets beside the plugin";
                if (shipped == null) Plugin.L.LogWarning("Winter Walk: no WinterIsle.tickets beside the plugin: the SDK numbers its parts by what this PC has loaded, which may differ from the host's");
            }
            catch (Exception e) { Plugin.L.LogWarning("Winter Walk: the SDK's network id numbering was not patched: " + e.GetType().Name + ": " + e.Message); }
        }

        static void CollectPostfix(ref HashSet<ushort> __result)
        {
            try
            {
                string game = UnityEngine.Application.version;
                // The SDK counts three of the game's five kinds of ticketed object; seats' poses and moving platforms carry ids
                // too (two of our radios clashed with them, Radios.GameTickets), so the dump (tools	ickets.ps1, which makes
                // the shipped list) takes them as well. The numbering itself goes by the shipped list alone, the same on
                // every PC.
                var extra = new HashSet<ushort>();
                if (__result != null)
                    foreach (Il2CppSystem.Type type in new[] { Il2CppInterop.Runtime.Il2CppType.Of<PlayerPose>(), Il2CppInterop.Runtime.Il2CppType.Of<StickyPlatform>() })
                        foreach (UnityEngine.Object o in UnityEngine.Resources.FindObjectsOfTypeAll(type))
                        {
                            try
                            {
                                UnityEngine.Component c = o.TryCast<UnityEngine.Component>();
                                if (c == null) continue;
                                string root = c.transform.root.name;
                                if (root == "PuzzleLoadHolder" || root == "Radio Copies") continue;
                                var ticketed = o.TryCast<LobbyNetworking.ITicketed>();
                                if (ticketed != null && !__result.Contains(ticketed.ticket)) extra.Add(ticketed.ticket);
                            }
                            catch (Exception) { }
                        }
                // (Steam starts the game, so no environment variable reaches it: a file beside the plugin asks instead)
                string ask = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "tickets-dump.txt");
                string dump = System.IO.File.Exists(ask) ? System.IO.File.ReadAllText(ask).Trim() : null;
                if (!string.IsNullOrEmpty(dump) && __result != null)
                {
                    var ids = new List<ushort>(__result); ids.AddRange(extra); ids.Sort();
                    var lines = new List<string> { "game " + game };
                    foreach (ushort id in ids) lines.Add(id.ToString());
                    System.IO.File.WriteAllLines(dump, lines);
                    Plugin.L.LogInfo("Winter Walk: wrote this lobby's " + ids.Count + " game network ids to " + dump);
                }
                if (shipped == null || __result == null) return;
                if (shippedFor != game)
                {
                    Tickets = "the list is for game " + shippedFor + ", this is " + game + ": not used";
                    Plugin.L.LogWarning("Winter Walk: WinterIsle.tickets is for game " + shippedFor + " and this is " + game + ": the SDK numbers its parts by what this PC has loaded, which may differ from the host's");
                    return;
                }
                int here = __result.Count, strange = 0;
                foreach (ushort id in __result) if (!shipped.Contains(id)) strange++;
                int extraMissing = 0;
                foreach (ushort id in extra) if (!shipped.Contains(id)) extraMissing++;
                if (extraMissing > 0) Plugin.L.LogWarning("Winter Walk: " + extraMissing + " of the game's seat and platform ids here are not in WinterIsle.tickets (made before it counted them: run tools\tickets.ps1); SharedIds catches a clash with one");
                __result = new HashSet<ushort>(shipped);
                Tickets = "the SDK passes over the list's " + shipped.Count + " ids (this PC has " + here + " loaded, " + strange + " of them not in the list)";
                if (strange > 0) Plugin.L.LogWarning("Winter Walk: " + Tickets + ": the list is incomplete, and a puzzle part numbered with one of those will not sync on this PC");
                else Plugin.L.LogInfo("Winter Walk: " + Tickets + ": every PC numbers the puzzles' parts alike");
            }
            catch (Exception e) { Plugin.L.LogWarning("Winter Walk: the network id list was not applied: " + e.GetType().Name + ": " + e.Message); }
        }

        // ---- the model every custom item is copied from ----
        // The SDK makes each Grabbable Item (crossbows, jetpacks, skis, discs, snowballs, trophies...) as a copy of the big
        // cowbell on the shelf in the spawn room's teaching area, looked up at that exact place. A prop a player picks up
        // leaves its place in the hierarchy, so once anyone had carried that cowbell off (it draws the dinosaurs), a PC
        // that built its puzzles afterwards, every joiner and the host's next walk on that save, had "nothing to copy" for
        // all 122 items: none could be picked up (a walk of 2026-12-07). The SDK already looks for a moved original for
        // its Vanilla Items (PuzzleVanillaCopy.FindMovedProp); this gives its exact lookup the same answer for the
        // cowbell.
        const string ItemModel = "CowBellLargeProp", SpareModel = "LandmarksNonChallenge/SecretZone/Positioner/PropShelf2/CowBellLargeProp";
        public static bool TestNoShelf;      // for tests: as if the cowbell were off its shelf
        static System.Reflection.MethodInfo findMoved, findOne;
        static UnityEngine.GameObject movedModel;
        static bool toldMoved, toldGone;
        static void ApplyMovedModel()
        {
            try
            {
                Type templates = AccessTools.TypeByName("BigPuzzleSDK.Templates"), copy = AccessTools.TypeByName("BigPuzzleSDK.PuzzleVanillaCopy");
                var target = templates != null ? AccessTools.Method(templates, "Find", new[] { typeof(string[]) }) : null;
                findOne = templates != null ? AccessTools.Method(templates, "Find", new[] { typeof(string) }) : null;
                findMoved = copy != null ? AccessTools.Method(copy, "FindMovedProp", new[] { typeof(string[]) }) : null;
                if (target == null || findMoved == null) { Plugin.L.LogWarning("Winter Walk: the SDK's model lookup was not found (another SDK version?): custom items cannot be made once the spawn room's big cowbell has been carried off its shelf"); return; }
                new Harmony("bwm.winterwalk.sdk.model").Patch(target, postfix: new HarmonyMethod(typeof(SdkSpeedups), nameof(FindPostfix)));
                Plugin.L.LogInfo("Winter Walk: custom items are still made when the spawn room's big cowbell is off its shelf");
            }
            catch (Exception e) { Plugin.L.LogWarning("Winter Walk: the SDK's model lookup was not patched: " + e.GetType().Name + ": " + e.Message); }
        }

        static void FindPostfix(string[] __0, ref UnityEngine.GameObject __result)
        {
            try
            {
                if (__0 == null || __0.Length == 0 || __0[0] == null || !__0[0].EndsWith("/" + ItemModel, StringComparison.Ordinal)) return;
                if (TestNoShelf) __result = null;
                if (__result != null) return;
                // the game keeps a spare of every prop in its "SecretZone" (the SDK copies its pillow and others from
                // there): the same on every PC, and nobody can carry it off. Failing that, the cowbell wherever it is now.
                if (movedModel == null && findOne != null) movedModel = findOne.Invoke(null, new object[] { SpareModel }) as UnityEngine.GameObject;
                if (movedModel != null)
                {
                    // (the spare has never woken, so its Prop has not yet looked up its own body, and the SDK's "set the
                    // mass" found none on every copy: every item would have weighed what the cowbell does)
                    try { Prop spare = movedModel.GetComponent<Prop>(); if (spare != null && spare.rb == null) spare.rb = movedModel.GetComponent<UnityEngine.Rigidbody>(); } catch (Exception) { }
                }
                if (movedModel == null) movedModel = findMoved.Invoke(null, new object[] { __0 }) as UnityEngine.GameObject;
                if (movedModel == null)
                {
                    if (!toldGone) { toldGone = true; Plugin.L.LogWarning("Winter Walk: the big cowbell that custom items are copied from is nowhere in this walk: they cannot be made"); }
                    return;
                }
                __result = movedModel;
                if (!toldMoved)
                {
                    toldMoved = true;
                    string path = movedModel.name;
                    for (UnityEngine.Transform t = movedModel.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
                    Plugin.L.LogInfo("Winter Walk: the big cowbell is off its shelf; custom items are copied from " + path);
                }
            }
            catch (Exception e) { if (!toldGone) { toldGone = true; Plugin.L.LogWarning("Winter Walk: looking for the moved cowbell failed: " + e.GetType().Name + ": " + e.Message); } }
        }

        static void ExactPathPostfix(BigPuzzleSDK.PuzzleLightType kind, ref string __result)
        {
            if (string.IsNullOrEmpty(__result) && kind == BigPuzzleSDK.PuzzleLightType.Circle) __result = CircleLamp;
        }
    }
}
