// Winter Walk: the mod's own row in the game's settings (2026-12-16; the user: "incorporate mod management into the game's menus as a new
// row in settings, matching the game's current style ... Installing the mod adds these menu options; uninstall restores the game to its
// original state", and "add an option in the mod menu for the host to toggle the gating on different vehicles/mobility features").
//
// Everything seen is a copy of the game's own menu: a category's button, its page, its rows (two choices, or arrows either side of a value), made
// when a settings menu first opens, in the main menu and in the pause menu alike. Each of the game's rows asks for the value of its SettingsType (an ISettingsHanger
// from the SettingsWardrobe) and does the rest itself: the clicks, the underline, the sounds, a controller's steps. So our rows have types of our own
// (from First up), and a Harmony prefix hands them hangers of our own, whose values are the mod's config entries. Our hangers are never in the
// wardrobe's list and their rows do not save themselves: nothing of ours goes into the game's saved settings. The config is the mod's own file.
// All of it is made while the game runs: with the plugin gone the menu is the game's again.
//
// The second page is the host's: what each player gate asks of the towers, or that it stands open ([Host] OpenGates, a mask of Unlocks' bits, ored
// into what the towers have earned; friends hear it with the towers' word), the puzzles' hint posts (off unless the host wants them; heard the same way), and the two monsters. A guest sees it and cannot change it.
// Tests: ModMenu.State, TestPage (1, 2: opens that page of the menu that is open).
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WinterWalk
{
    public class ModMenu : MonoBehaviour
    {
        public ModMenu(IntPtr ptr) : base(ptr) { }

        public static string State = "not opened yet";
        public static int TestPage;
        const int First = 7300;
        const float Closer = 14f;

        sealed class Option
        {
            public string title; public string[] values; public Func<int> get; public Action<int> set; public bool host; public Func<string> locked;      // (why it cannot be changed here, or empty)
           
            public SettingsHanger hanger; public int type;
        }
        static readonly List<Option> options = new List<Option>();
        sealed class Menu { public IntPtr of; public SettingsMenu menu; public SettingsCatagory mine, hosts; public readonly List<(SettingsRow row, Option option)> rows = new List<(SettingsRow, Option)>(); public Button button; }
        static readonly List<Menu> menus = new List<Menu>();
        static bool applying, failed;

        // ---- what can be set ----
        static void Define()
        {
            if (options.Count > 0) return;
            void Own(string title, string[] values, Func<int> get, Action<int> set) => options.Add(new Option { title = title, values = values, get = get, set = set });
            Own("Screen space illumination", new[] { "Off", "Low", "Medium", "High" }, () => Plugin.ScreenSpaceIllumination.Value, v => { Plugin.ScreenSpaceIllumination.Value = v; BounceLight.Level = v; });
            Own("Hardware ray tracing", new[] { "On", "Off" }, () => Plugin.HardwareRayTracing.Value && BounceLight.CanTrace ? 0 : 1, v => { Plugin.HardwareRayTracing.Value = v == 0; BounceLight.Tracing = v == 0; });
            options[options.Count - 1].locked = () => BounceLight.CanTrace ? "" : " (" + RayScene.Why + ")";
            Own("Frame generation", new[] { "On", "Off" }, () => Plugin.FrameGeneration.Value ? 0 : 1, v => { Plugin.FrameGeneration.Value = v == 0; ExtraFrames.On = v == 0; });
            Own("Snow effects", new[] { "Off", "Low", "Normal", "High" }, () => Plugin.EffectsQuality.Value, v => Plugin.EffectsQuality.Value = v);
            Own("Snow on players", new[] { "On", "Off" }, () => Plugin.SnowOnPlayers.Value ? 0 : 1, v => Plugin.SnowOnPlayers.Value = v == 0);
            Own("Snow footsteps", new[] { "Off", "Quiet", "Normal", "Loud" }, () => Plugin.SnowStepsVolume.Value, v => { bool heard = Plugin.SnowStepsVolume.Value != v; Plugin.SnowStepsVolume.Value = v; if (heard) SnowSounds.Sample(); });
            Own("Skis and boards", new[] { "New", "Old" }, () => Plugin.OldRiding.Value ? 1 : 0, v => { Plugin.OldRiding.Value = v == 1; SkiDriver.Prototype = v == 0; });

            void Gate(string title, int bit) => options.Add(new Option
            {
                title = title, values = new[] { "By tower", "Open" }, host = true,
                get = () => ((MayHost ? Plugin.OpenGates.Value : Unlocks.Mask) & bit) != 0 ? 1 : 0,      // (a guest sees what is open in this walk)
                set = v => Plugin.OpenGates.Value = v == 1 ? Plugin.OpenGates.Value | bit : Plugin.OpenGates.Value & ~bit,
            });
            Gate("Planes", Unlocks.PlanesBit); Gate("Gondola and ski lift", Unlocks.TreeBit); Gate("Mantrips", Unlocks.MineBit); Gate("Trains", Unlocks.TrainBit); Gate("Hookshots", Unlocks.HookBit); Gate("Jetpacks", Unlocks.AllBit);
            options.Add(new Option { title = "Hint posts", values = new[] { "On", "Off" }, host = true, get = () => (MayHost ? Plugin.HintPosts.Value : Unlocks.Hints) ? 0 : 1, set = v => Plugin.HintPosts.Value = v == 0 });
            options.Add(new Option { title = "Monsters", values = new[] { "On", "Off" }, host = true, get = () => Plugin.MonsterOn.Value ? 0 : 1, set = v => Plugin.MonsterOn.Value = v == 0 });

            for (int i = 0; i < options.Count; i++)
            {
                Option o = options[i]; o.type = First + i;
                o.hanger = new SettingsHanger("", 0, Il2CppInterop.Runtime.DelegateSupport.ConvertDelegate<Il2CppSystem.Action<int>>(new Action<int>(v => Changed(o, v))));
                var possible = new Il2CppSystem.Collections.Generic.List<int>(); for (int k = 0; k < o.values.Length; k++) possible.Add(k);
                o.hanger.possibleValues = possible; o.hanger._settingsType_k__BackingField = (SettingsType)o.type;
            }
        }
        static int Now(Option o) => Math.Max(0, Math.Min(o.values.Length - 1, o.get()));
        static void Load(Option o) { o.hanger._value_k__BackingField = Now(o); }
        static void Changed(Option o, int v)
        {
            if (applying || v < 0 || v >= o.values.Length) return;
            if (Locked(o) != "") { Load(o); return; }
            if (v == Now(o)) return;
            try { o.set(v); Diag.Event("mod menu: " + o.title + ": " + o.values[v]); } catch (Exception e) { WalkRuntime.Warn("mod menu: " + o.title, e); }
        }
        // in the main menu (no walk) anyone sets what their own walks will have; in a walk only its host
        static bool MayHost { get { try { return Mirror.NetworkServer.active || !Mirror.NetworkClient.active; } catch (Exception) { return true; } } }

        // ---- the game's side ----
        public static void Apply()
        {
            try
            {
                var h = new Harmony("bwm.winterwalk.menu");
                h.Patch(AccessTools.Method(typeof(SettingsWardrobe), nameof(SettingsWardrobe.GetHangerBySettingsType)), prefix: new HarmonyMethod(typeof(ModMenu), nameof(Hanger)));
                h.Patch(AccessTools.Method(typeof(SettingsHelper), nameof(SettingsHelper.GetArrayLabelValue)), prefix: new HarmonyMethod(typeof(ModMenu), nameof(Label)));
                h.Patch(AccessTools.Method(typeof(SettingsRow), nameof(SettingsRow.Refresh)), postfix: new HarmonyMethod(typeof(ModMenu), nameof(Refreshed)));
                h.Patch(AccessTools.Method(typeof(SettingsMenu), nameof(SettingsMenu.OnEnable)), prefix: new HarmonyMethod(typeof(ModMenu), nameof(Opens)));
                h.Patch(AccessTools.Method(typeof(SettingsMenu), nameof(SettingsMenu.SwapToCatagory)), postfix: new HarmonyMethod(typeof(ModMenu), nameof(Swapped)));
            }
            catch (Exception e) { failed = true; State = "not added: " + e.GetType().Name + ": " + e.Message; Plugin.L.LogWarning("Winter Walk: mod menu: " + e); }
        }
        static Option Of(SettingsType t) { int i = (int)t - First; return i >= 0 && i < options.Count ? options[i] : null; }
        static bool Hanger(SettingsType __0, ref ISettingsHanger __result)
        {
            Option o = Of(__0);
            if (o == null) return true;
            Load(o); __result = o.hanger.Cast<ISettingsHanger>();
            return false;
        }
        static bool Label(SettingsType __0, int __1, ref LocalizedText.DisplayType __2, ref string __result)
        {
            Option o = Of(__0);
            if (o == null) return true;
            __2 = LocalizedText.DisplayType.RawValue; __result = o.values[Math.Max(0, Math.Min(o.values.Length - 1, __1))];
            return false;
        }
        static void Refreshed(SettingsRow __instance)
        {
            Option o = Of(__instance.settingsType);
            if (o == null) return;
            if (__instance.arrayLabel != null) __instance.arrayLabel.Change(o.values[Now(o)], LocalizedText.DisplayType.RawValue);
            Say(Heading(__instance), Title(o));      // (a copied heading finds its own words again as it wakes)
        }
        static void Opens(SettingsMenu __instance)
        {
            if (failed || __instance == null) return;
            try
            {
                Menu m = null;
                for (int i = menus.Count - 1; i >= 0; i--) { if (menus[i].menu == null) menus.RemoveAt(i); else if (menus[i].of == __instance.Pointer) m = menus[i]; }
                if (m == null) { Define(); m = Build(__instance); menus.Add(m); }
                foreach (Option o in options) Load(o);
                LockRows(m);
                State = "in " + menus.Count + " menus, " + options.Count + " options";
            }
            catch (Exception e) { failed = true; State = "not added: " + e.GetType().Name + ": " + e.Message; Plugin.L.LogWarning("Winter Walk: mod menu: " + e); }
        }
        // the menu shows and hides the pages it knows; ours are ours to show and hide
        static void Swapped(SettingsMenu __instance, SettingsCatagory __0)
        {
            foreach (Menu m in menus)
            {
                if (m.menu == null || m.of != __instance.Pointer) continue;
                IntPtr to = __0 != null ? __0.Pointer : IntPtr.Zero;
                Show(m.mine, m.mine != null && to == m.mine.Pointer); Show(m.hosts, m.hosts != null && to == m.hosts.Pointer);
            }
        }
        static void Show(SettingsCatagory c, bool on) { if (c != null && c.gameObject.activeSelf != on) c.gameObject.SetActive(on); }

        // ---- making it ----
        static T Copy<T>(T what, Transform under) where T : Component
        {
            GameObject g = Instantiate((UnityEngine.Object)what.gameObject, under, false).Cast<GameObject>();
            return g.GetComponent<T>();
        }
        // (the row's own 'title' is empty in the game's rows: the heading is its child "Title")
        static LocalizedText Heading(SettingsRow r) { Transform t = r.transform.Find("Title"); LocalizedText l = t != null ? t.GetComponent<LocalizedText>() : null; return l != null ? l : r.title; }
        static string Locked(Option o) => o.host && !MayHost ? " (the host's)" : o.locked != null ? o.locked() : "";
        static string Title(Option o) => (o.title + Locked(o)).ToUpperInvariant();
        static void Say(LocalizedText t, string s) { if (t != null) t.Change(s, LocalizedText.DisplayType.RawValue); }
        static void Click(Button b, Action what)
        {
            b.onClick = new Button.ButtonClickedEvent();
            b.onClick.AddListener(Il2CppInterop.Runtime.DelegateSupport.ConvertDelegate<UnityAction>(what));
        }
        // (a copied button's triggers still call the page it was copied from: those that do, do ours instead)
        static void Triggers(GameObject g, Action enter)
        {
            EventTrigger t = g.GetComponent<EventTrigger>();
            if (t == null) return;
            foreach (EventTrigger.Entry e in t.triggers)
            {
                bool pages = false;
                for (int i = 0; i < e.callback.GetPersistentEventCount(); i++) { string n = e.callback.GetPersistentMethodName(i) ?? ""; if (n.StartsWith("NavigateTo") || n.StartsWith("SetTo") || n.StartsWith("ActionReset")) pages = true; }
                if (!pages) continue;
                e.callback = new EventTrigger.TriggerEvent();
                e.callback.AddListener(Il2CppInterop.Runtime.DelegateSupport.ConvertDelegate<UnityAction<BaseEventData>>(new Action<BaseEventData>(_ => enter())));
            }
        }

        static Menu Build(SettingsMenu menu)
        {
            var m = new Menu { of = menu.Pointer, menu = menu };
            SettingsCatagory like = menu.catagoryGraphics != null ? menu.catagoryGraphics : menu.catagoryInterface;
            // the rows to copy: one with two choices, one with arrows, the button at the foot
            SettingsRow two = null, arrows = null, foot = null;
            foreach (SettingsCatagory c in new[] { menu.catagoryInterface, menu.catagoryGraphics, menu.catagoryGeneral, menu.catagoryControls, menu.catagoryDisplay })
            {
                if (c == null || c.rows == null) continue;
                foreach (SettingsRow r in c.rows)
                {
                    if (r == null) continue;
                    if (two == null && r.label0 != null && r.label1 != null && r.label2 == null && r.arrayLabel == null && r.slider == null) two = r;
                    if (arrows == null && r.arrayLabel != null && r.leftButton != null) arrows = r;
                    if (foot == null && r.boringButton != null) foot = r;
                }
            }
            if (two == null || arrows == null || foot == null) throw new Exception("the game's rows are not as they were (two " + (two != null) + ", arrows " + (arrows != null) + ", foot " + (foot != null) + ")");

            m.mine = Page(m, like, "Christmas Walk", false, two, arrows, foot); m.hosts = Page(m, like, "Christmas Walk Host", true, two, arrows, foot);

            // the category's button, last in the list on the left
            Transform last = null, list = menu.catagoryRebind != null && menu.catagoryRebind.catagoryButton != null ? menu.catagoryRebind.catagoryButton.transform.parent.parent : menu.catagoryControls.catagoryButton.transform.parent.parent;
            last = menu.catagoryControls.catagoryButton.transform.parent;
            Transform entry = Instantiate((UnityEngine.Object)last.gameObject, list, false).Cast<GameObject>().transform;
            entry.gameObject.name = "Category - Christmas Walk"; entry.SetAsLastSibling(); entry.gameObject.SetActive(true);
            m.button = entry.GetComponentInChildren<Button>();
            Say(m.button.GetComponentInChildren<LocalizedText>(), "Christmas Walk");
            Click(m.button, () => menu.PressCatagoryButton(m.mine)); Triggers(m.button.gameObject, () => menu.NavigateToCatagory(m.mine));
            m.mine.catagoryButton = m.button; m.hosts.catagoryButton = m.button;

            return m;
        }
        // a controller's steps down the list on the left: the last of the game's to ours and back. The game links its own list after the menu has opened,
        // so this is looked at again while one is open (Update)
        static void Link(Menu m)
        {
            Transform entry = m.button.transform.parent, list = entry.parent;
            Selectable above = null;
            for (int i = entry.GetSiblingIndex() - 1; i >= 0 && above == null; i--) { Transform t = list.GetChild(i); if (t.gameObject.activeSelf) above = t.GetComponentInChildren<Selectable>(); }
            if (above == null) return;
            Navigation n = above.navigation;
            if (n.mode == Navigation.Mode.Explicit && (n.selectOnDown == null || n.selectOnDown.Pointer != m.button.Pointer)) { n.selectOnDown = m.button; above.navigation = n; }
            Navigation own = m.button.navigation;
            if (own.mode == Navigation.Mode.Explicit && own.selectOnUp != null && own.selectOnUp.Pointer == above.Pointer) return;
            own.mode = Navigation.Mode.Explicit; own.selectOnUp = above; own.selectOnDown = null; own.selectOnRight = FirstOf(m.mine.rows[0]); m.button.navigation = own;
        }
        static Selectable FirstOf(SettingsRow r) => r.allSelectables != null && r.allSelectables.Length > 0 ? r.allSelectables[0] : null;

        static SettingsCatagory Page(Menu m, SettingsCatagory like, string name, bool host, SettingsRow two, SettingsRow arrows, SettingsRow foot)
        {
            SettingsMenu menu = m.menu;
            // an empty page with the same frame: a copy of one, its rows taken out before it ever wakes
            bool on = like.gameObject.activeSelf; like.gameObject.SetActive(false);
            SettingsCatagory page = Copy(like, like.transform.parent); page.gameObject.name = name;
            like.gameObject.SetActive(on);
            for (int i = page.transform.childCount - 1; i >= 0; i--) DestroyImmediate(page.transform.GetChild(i).gameObject);
            var rows = new List<SettingsRow>();
            foreach (Option o in options)
            {
                if (o.host != host) continue;
                SettingsRow from = o.values.Length == 2 ? two : arrows, row = Copy(from, page.transform);
                row.gameObject.name = "Row " + o.title; row.gameObject.SetActive(true);
                row.settingsType = (SettingsType)o.type; row.saveSelf = false; row.wrap = false; row.settingsMenu = menu; row.hanger = null;
                Say(Heading(row), Title(o));
                if (o.values.Length == 2) { Say(row.label0.GetComponent<LocalizedText>(), o.values[0]); Say(row.label1.GetComponent<LocalizedText>(), o.values[1]); }
                rows.Add(row); m.rows.Add((row, o));
            }
            // (the host's page has no button back: "Christmas Walk" on the left is it)
            if (!host)
            {
                SettingsRow end = Copy(foot, page.transform); end.gameObject.name = "Row Other Page"; end.gameObject.SetActive(true); end.settingsMenu = menu; end.saveSelf = false;
                Say(end.boringButton.GetComponentInChildren<LocalizedText>(), "• For the host •");
                Click(end.boringButton, () => menu.PressCatagoryButton(m.hosts)); Triggers(end.boringButton.gameObject, () => { });
                rows.Add(end);
            }
            // (the paper takes seven rows as the game spaces them; an eighth draws them all a little closer)
            VerticalLayoutGroup lay = page.GetComponent<VerticalLayoutGroup>();
            if (lay != null && rows.Count > 7) lay.spacing -= Closer * (rows.Count - 7);
            page.rows = rows.ToArray();
            return page;
        }

        // a row that cannot be changed here is seen and says why: the host's for a guest, ray tracing without Direct3D 12 or a card for it
        static void LockRows(Menu m)
        {
            foreach (var (row, o) in m.rows)
            {
                if (row == null || (!o.host && o.locked == null)) continue;
                Say(Heading(row), Title(o));
                bool may = Locked(o) == "";
                if (o.host && o.title == "Monsters") { row.gameObject.SetActive(may); continue; }      // (a guest's PC is not told; it is the page's last row)
                foreach (Button b in row.GetComponentsInChildren<Button>(true)) b.interactable = may;
            }
        }

        // (a test: where a controller's steps go: down our first page from its first row, and down the list on the left from the game's last)
        public static string Links
        {
            get
            {
                var s = new System.Text.StringBuilder();
                foreach (Menu m in menus)
                {
                    if (m.menu == null) continue;
                    foreach (SettingsCatagory page in new[] { m.mine, m.hosts })
                    {
                        s.Append(page.gameObject.name).Append(": "); Selectable at = FirstOf(page.rows[0]);
                        for (int i = 0; i < 12 && at != null; i++) { Transform t = at.transform; while (t.parent != null && t.parent.Pointer != page.transform.Pointer) t = t.parent; s.Append(t.name).Append(" > "); at = at.navigation.selectOnDown; }
                        s.Append("end; ");
                    }
                    Selectable up = m.button.navigation.selectOnUp; s.Append("left: ").Append(up != null ? up.transform.parent.name + " (down: " + (up.navigation.mode == Navigation.Mode.Explicit ? up.navigation.selectOnDown != null ? up.navigation.selectOnDown.transform.parent.name : "-" : up.navigation.mode.ToString()) + ")" : "-").Append(" > ours; ");
                }
                return s.ToString();
            }
        }

        float nextLink;
        void Update()
        {
            if (menus.Count > 0 && Time.unscaledTime >= nextLink)
            {
                nextLink = Time.unscaledTime + 0.3f;
                foreach (Menu m in menus) if (m.menu != null && m.menu.isActiveAndEnabled) try { Link(m); } catch (Exception e) { WalkRuntime.Warn("mod menu: links", e); }
            }
            if (TestPage == 0) return;
            foreach (Menu m in menus) if (m.menu != null && m.menu.isActiveAndEnabled) m.menu.SwapToCatagory(TestPage == 2 ? m.hosts : m.mine);
            TestPage = 0;
        }
    }
}
