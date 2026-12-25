// Winter Walk: the sky and light of the Winter Isle.
//
// The game draws its sky, sun, fog and clouds with one system (Enviro), shared by the whole world. This plugin
// leaves it alone on the mainland and, as a player's camera comes near the island, blends it towards a winter
// setting: a paler, washed-out sky, haze on the horizon, a softer sun with gentler shadows, brighter light from
// the sky so the snow stays white, and a thin high layer of cloud. Each player sees it by their own position,
// so someone on the island and someone on the mainland each get the right sky. Nothing is sent between players.
//
// The winter values were found by trying them live in the game (see shots\sky-*.png in the repo).
using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace WinterWalk
{
    [BepInPlugin("bwm.winterwalk", "Winter Walk", "0.1.0")]
    [BepInDependency("markviews.BigPuzzleSDK")]      // the gondola reads The Tree's plinths
    public class Plugin : BasePlugin
    {
        internal static ManualLogSource L;
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> Tracks;
        internal static ConfigEntry<int> EffectsQuality;
        internal static ConfigEntry<float> MonsterVolume;
        internal static ConfigEntry<float> HookRange, HookSpeed, HookBoost, HookVolume;
        internal static ConfigEntry<float> BlizzardMean, SantaMean;
        internal static ConfigEntry<bool> BreathOn;      // (snow-air) the players' breath (Breath.cs)
        internal static ConfigEntry<bool> MonsterOn;
        internal static ConfigEntry<bool> DressingCheck, StartFadeOn, SharedIdsOn, FootprintsOn, SnowOnPlayers, SnowFootsteps, WalkwayOn;
        internal static ConfigEntry<int> SnowStepsVolume, ScreenSpaceIllumination;
        internal static ConfigEntry<bool> FrameGeneration, HardwareRayTracing, OldRiding;
        internal static ConfigEntry<int> OpenGates;
        internal static ConfigEntry<bool> HintPosts;
        internal const float RockSnowRaise = 0.2f;      // rocks keep more bare granite than the list's snow line says

        public override void Load()
        {
            L = Log;
            Enabled = Config.Bind("General", "WinterSky", true, "Blend the sky and light towards winter near the Winter Isle.");
            // (the riding model of 2026-12-12 is everyone's handling: the user, 2026-12-12, "Switch it on for everyone in the
            // next release". A new setting rather than PrototypeRiding's default turned round: every player's file kept
            // PrototypeRiding = false from the release before, which would have held them on the old handling. PrototypeRiding
            // is no longer read)
            OldRiding = Config.Bind("General", "OldRiding", false,
                "Ride skis and the snowboard as before 2026-12-12 (no edge braking, tuck, weight transfer or landing recovery). False: the handling of 2026-12-12.");
            SkiDriver.Prototype = !OldRiding.Value;
            Tracks = Config.Bind("General", "SnowTracks", true, "Players leave tracks in the Winter Isle's snow.");
            EffectsQuality = Config.Bind("General", "SnowEffectsQuality", 2, "Snow falling from trees, spindrift and powder from boots and skis, on this PC only: 0 off, 1 low, 2 normal, 3 high. (The snow itself, its tracks and its weather are the same for everyone.)");
            MonsterOn = Config.Bind("General", "Monster", true, "The host's setting: a giant fire-breathing monster comes out of the sea to roam the Winter Isle until the players defeat it (crossbows), and comes back later. False keeps it away.");
            HookRange = Config.Bind("Hookshot", "HookshotRange", 100f, "How far the hookshot's beam reaches, in metres from the eyes.");
            HookSpeed = Config.Bind("Hookshot", "HookshotSpeed", 46f, "The top speed the hookshot draws its player in at, in metres a second (a walk is 2, a sprint 3.5).");
            HookBoost = Config.Bind("Hookshot", "HookshotBoost", 0.35f, "The share of the pull's speed kept along a wall or slope when the pull ends there, 0 to 1: a boost to carry on with. (Letting go of the beam with jump or use in mid-pull always keeps all the speed.)");
            HookVolume = Config.Bind("Hookshot", "HookshotVolume", 1f, "How loud the hookshot is on this PC, 0 to 1. (It also follows the game's Master and Sound Effects sliders.)");
            MonsterVolume = Config.Bind("General", "MonsterSoundVolume", 1f, "How loud the monster's fire is on this PC, 0 to 1. (It also follows the game's Master and Sound Effects sliders.)");
            DressingCheck = Config.Bind("Debug", "DressingCheck", false, "Check every copy of the island's dressing at the start of each walk, rather than reading the check's result from WinterIsle.dresscheck (for tests: the full check holds the dressing on at a low frame rate for some seconds).");
            SharedIdsOn = Config.Bind("General", "SharedIds", true, "In a friend's walk, check every puzzle part's network id against the host's and take the host's where they differ (so lamps, doors and the like stay in step). Switch off only if it is suspected of breaking a puzzle.");
            StartFadeOn = Config.Bind("General", "StartFade", true, "Show loading progress until the puzzles and scenery are ready, for at most 25 seconds.");
            FootprintsOn = Config.Bind("General", "Footprints", true, "Footprints pressed into the snow where each foot lands, and feet drawn sunk into it (this follows the game's own placing of the feet). Switch off if the game crashes a few seconds into a walk.");
            WalkwayOn = Config.Bind("General", "MovingWalkway", true, "The covered bridge's two moving walkways carry whoever stands on them (each PC moves its own player). Switch off if being carried misbehaves: the bridge is then walked as before.");
            SnowOnPlayers = Config.Bind("General", "SnowOnPlayers", true, "Snow settles on the players in the Winter Isle's snowfall, cakes their feet in deep powder and comes off as they move; a player sitting or falling in the snow leaves a hollow in it. Every PC works this out for itself; nothing is sent.");
            SnowFootsteps = Config.Bind("General", "SnowFootsteps", true, "Footsteps on the Winter Isle's snow sound like soft powder (the game's own footstep set made from the island's sounds, on a material given to the snow's ground; without it the game plays concrete there).");
            ScreenSpaceIllumination = Config.Bind("Graphics", "ScreenSpaceIllumination", 0, "Global illumination worked out from what is on the screen: light that has fallen on one thing shines on the things round it (snow lights the trees from below, lamps their walls). 0 off, 1 low, 2 medium, 3 high. Costs the graphics card, the more the higher.");
            BounceLight.Level = Math.Max(0, Math.Min(3, ScreenSpaceIllumination.Value));
            HardwareRayTracing = Config.Bind("Graphics", "HardwareRayTracing", false, "The same light by the graphics card's ray tracing, which also sees what is off the screen. Needs Big Walk's launch option -force-d3d12 on Steam and a card with ray tracing; without them it does nothing. With it on, ScreenSpaceIllumination is not used.");
            BounceLight.Tracing = HardwareRayTracing.Value;
            FrameGeneration = Config.Bind("Graphics", "FrameGeneration", false, "Frame generation: between every two frames the game draws, one made from the last and the way you are looking now. About twice the frames on screen where the graphics card is what holds the game back, on any card, with no added delay; edges near you can shimmer in fast turns. Switches vertical sync on while it runs. On this PC only.");
            ExtraFrames.On = FrameGeneration.Value;
            Atmosphere.Bind(Config);      // (screen-passes) [Graphics] Atmosphere, HeatShimmer, FireGlow, SunShafts, HourGrade, Frost: the air and lens effects (Atmosphere.cs)
            HintPosts = Config.Bind("Host", "HintPosts", false, "The host's setting (Settings, Christmas Walk, For the host): a post by each puzzle's start with its name and how many it is for, and its rules for whoever looks at it and presses use. For everyone in the walks you host.");
            OpenGates = Config.Bind("Host", "OpenGates", 0, "The host's setting (Settings, Christmas Walk, The host's settings): what stands open in your walks whatever the towers hold, as a sum: 1 planes, 2 the gondola and the ski lift, 4 mantrips, 8 trains, 16 hookshots, 32 jetpacks. 0: everything waits for its tower.");
            ModMenu.Apply();          // the mod's own row in the game's settings (ModMenu.cs)
            SnowStepsVolume = Config.Bind("General", "SnowStepsVolume", 2, "How loud the snow's footsteps are for you: 0 off, 1 quiet, 2 normal, 3 loud. Settings, Christmas Walk changes it.");
            Diag.Start(Config, "0.1.0");      // the debug log (Diag.cs), first, so it sees everything after
            Dresser.Prefetch();      // the island's lists, read on threads while the game loads
            Scatter.Prefetch();
            SdkSpeedups.Apply();      // quicker lookups for the SDK's puzzle builds
            JoinFlood.Apply();        // a joining friend gets the puzzles' state in shares the game can send
            JoinVersion.Apply();      // a friend whose copy does not match is told which version the host has
            SnowTrails.ApplySaveHooks();      // the snow's tracks are saved with the game's saves (and deleted with them)
            Radios.Apply();           // the SDK's Intercom Mic copies the lookouts' fixed radio, which every lobby has
            PackTrace.Apply();
            StartFade.Apply();        // the start of a walk is held dark until it is set up
            SharedIds.Apply();        // every puzzle part's network id checked against the host's (SharedIds.cs)
            ClassInjector.RegisterTypeInIl2Cpp<DiagDriver>();
            ClassInjector.RegisterTypeInIl2Cpp<StartFade>();
            ClassInjector.RegisterTypeInIl2Cpp<SharedIds>();
            ClassInjector.RegisterTypeInIl2Cpp<Unlocks>();
            ClassInjector.RegisterTypeInIl2Cpp<Session>();
            ClassInjector.RegisterTypeInIl2Cpp<PropHunt>();
            ClassInjector.RegisterTypeInIl2Cpp<SkyDriver>();
            ClassInjector.RegisterTypeInIl2Cpp<Dresser>();
            ClassInjector.RegisterTypeInIl2Cpp<Scatter>();
            ClassInjector.RegisterTypeInIl2Cpp<Unstuck>();
            ClassInjector.RegisterTypeInIl2Cpp<PuzzleSleep>();
            ClassInjector.RegisterTypeInIl2Cpp<SnowTrails>();
            ClassInjector.RegisterTypeInIl2Cpp<SnowEffects>();
            ClassInjector.RegisterTypeInIl2Cpp<SnowCoatDriver>();
            ClassInjector.RegisterTypeInIl2Cpp<TreeSnow>();
            ClassInjector.RegisterTypeInIl2Cpp<SkiDriver>();
            ClassInjector.RegisterTypeInIl2Cpp<GondolaDriver>();
            ClassInjector.RegisterTypeInIl2Cpp<MineDriver>();
            ClassInjector.RegisterTypeInIl2Cpp<TrainDriver>();
            ClassInjector.RegisterTypeInIl2Cpp<PlaneDriver>();
            ClassInjector.RegisterTypeInIl2Cpp<RoomLights>();
            ClassInjector.RegisterTypeInIl2Cpp<DinoDriver>();
            ClassInjector.RegisterTypeInIl2Cpp<JetpackDriver>();
            ClassInjector.RegisterTypeInIl2Cpp<HookshotDriver>();
            SantaMean = Config.Bind("General", "SantaMeanMinutes", 20f, "Santa's sleigh flies over the Winter Isle at random at night; this is the average wait between flights, in minutes of darkness (a night is about five). 0: never. Only the host's counts.");
            BlizzardMean = Config.Bind("General", "BlizzardMeanMinutes", 90f, "Blizzards arrive at random on the Winter Isle; this is the average wait between them, in minutes of play.");
            ClassInjector.RegisterTypeInIl2Cpp<WeatherDriver>();
            BreathOn = Config.Bind("General", "Breath", true, "Players' breath shows in the Winter Isle's cold: a small cloud at each breath, more after a sprint and with their words. On this PC only; nothing is sent.");      // (snow-air)
            ClassInjector.RegisterTypeInIl2Cpp<MapDriver>();
            ClassInjector.RegisterTypeInIl2Cpp<SwimDriver>();
            ClassInjector.RegisterTypeInIl2Cpp<Riders>();
            ClassInjector.RegisterTypeInIl2Cpp<Walkway>();
            ClassInjector.RegisterTypeInIl2Cpp<NightVision>();
            ClassInjector.RegisterTypeInIl2Cpp<IsleLamps>();
            ClassInjector.RegisterTypeInIl2Cpp<IsleGlow>();
            ClassInjector.RegisterTypeInIl2Cpp<TowerLog>();
            ClassInjector.RegisterTypeInIl2Cpp<Teleporter>();
            ClassInjector.RegisterTypeInIl2Cpp<DiscGolf>();
            ClassInjector.RegisterTypeInIl2Cpp<OtherGear>();
            ClassInjector.RegisterTypeInIl2Cpp<Radios>();
            ClassInjector.RegisterTypeInIl2Cpp<Megaphones>();
            ClassInjector.RegisterTypeInIl2Cpp<SeatReach>();
            ClassInjector.RegisterTypeInIl2Cpp<LiftDismount>();
            ClassInjector.RegisterTypeInIl2Cpp<FightClub>();
            ClassInjector.RegisterTypeInIl2Cpp<IcePuzzles>();
            ClassInjector.RegisterTypeInIl2Cpp<SantaSleigh>();
            ClassInjector.RegisterTypeInIl2Cpp<ModMenu>();
            ClassInjector.RegisterTypeInIl2Cpp<BoardReader>();
            ClassInjector.RegisterTypeInIl2Cpp<Telescopes>();
            ClassInjector.RegisterTypeInIl2Cpp<WornGear>();
            ClassInjector.RegisterTypeInIl2Cpp<Fireworks>();
            ClassInjector.RegisterTypeInIl2Cpp<BounceLight>();
            ClassInjector.RegisterTypeInIl2Cpp<Atmosphere>();      // (screen-passes)
            ClassInjector.RegisterTypeInIl2Cpp<ExtraFrames>();
            ClassInjector.RegisterTypeInIl2Cpp<GearLate>();
            var go = new GameObject("WinterWalk");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<DiagDriver>();
            go.AddComponent<StartFade>();
            go.AddComponent<SkyDriver>();
            go.AddComponent<Dresser>();
            go.AddComponent<Scatter>();
            go.AddComponent<Unstuck>();
            go.AddComponent<PuzzleSleep>();
            go.AddComponent<SnowTrails>();
            go.AddComponent<SnowEffects>();
            go.AddComponent<SnowCoatDriver>();      // (snow on the players, their bodies in the snow)
            go.AddComponent<TreeSnow>();
            go.AddComponent<SkiDriver>();
            go.AddComponent<GondolaDriver>();
            go.AddComponent<GondolaDriver>().ConfigureLift("Ski Lift Line", "Ski Lift Chairs", "Ski Lift Chair ", 1.6f, 9f);      // the chairlift from the lodge
            go.AddComponent<GondolaDriver>().ConfigureLift("Summit Lift Line", "Summit Lift Chairs", "Summit Lift Chair ", 1.6f, 5f);      // the summit lift, from the railway's Summit station to the crest
            go.AddComponent<MineDriver>();
            go.AddComponent<ModMenu>();        // the mod's row in the game's settings
            go.AddComponent<IcePuzzles>();     // the ice island's three puzzles (BlackIce, FrozenFreight, SnowballDrop) and its baby T-rex
            go.AddComponent<SantaSleigh>();    // Santa's sleigh over the isle, now and then at night (the SantaSleigh pack)
            go.AddComponent<FightClub>();      // the dinosaur fight club in the mine's hall (the Dinosaurs pack)
            go.AddComponent<TrainDriver>();
            go.AddComponent<PlaneDriver>();
            go.AddComponent<RoomLights>();
            go.AddComponent<DinoDriver>();
            go.AddComponent<JetpackDriver>();
            go.AddComponent<HookshotDriver>();
            go.AddComponent<WeatherDriver>();
            go.AddComponent<MapDriver>();
            go.AddComponent<SwimDriver>();
            go.AddComponent<Riders>();      // (LateUpdate: after every driver has set its vehicles down for the frame)
            go.AddComponent<Walkway>();     // the covered bridge's moving walkways: whoever stands on a belt is carried along it
            go.AddComponent<NightVision>();
            go.AddComponent<IsleLamps>();
            go.AddComponent<IsleGlow>();
            go.AddComponent<TowerLog>();      // gourds placed on and taken from the towers' plinths, for the debug log
            go.AddComponent<Teleporter>();    // the pads to Cast Iron Pizza and back
            go.AddComponent<DiscGolf>();      // baskets that stand up, discs that fly like discs and come back to the rack
            go.AddComponent<OtherGear>();     // skis, boards and jetpacks drawn on the other players who wear them
            go.AddComponent<GearLate>();      // ... and fitted to every wearer's body, last in the frame
            go.AddComponent<WornGear>();      // (worn gear as its wearer sees it)
            go.AddComponent<Radios>();        // the fixed radios in the vehicles and by the towers, on the walkie-talkies' channel
            go.AddComponent<Megaphones>();    // each megaphone its own channel and mixer, so that others hear it
            go.AddComponent<SeatReach>();     // a seated player's own seat's click box off, so they can reach what is in front
            go.AddComponent<LiftDismount>();  // off a lift chair onto the station's deck beside it (the game stands a rider up on the chair)
            go.AddComponent<BoardReader>();   // a puzzle's name plate shows its rules to whoever looks at it and presses use
            go.AddComponent<Telescopes>();    // the puzzles' telescopes look wherever their user looks
            go.AddComponent<SharedIds>();
            go.AddComponent<Session>();      // the walk's own random seed, picked by the host as each walk starts
            go.AddComponent<PropHunt>();     // prop hunt in the summit's warehouse
            go.AddComponent<Fireworks>();    // a big shell, in the launcher's colour, where each firework station's flare bursts
            go.AddComponent<BounceLight>();    // bounced light, if asked for (config [Graphics] ScreenSpaceIllumination, HardwareRayTracing)
            go.AddComponent<Atmosphere>();     // (screen-passes) heat shimmer over fires, their glow in the air, the sun's shafts, the hour's grade, frost (Atmosphere.cs)
            go.AddComponent<ExtraFrames>();    // frame generation, if asked for (config [Graphics] FrameGeneration)
            go.AddComponent<Unlocks>();      // what the towers have unlocked: planes, lifts, gear, mantrips, trains, jetpacks     // every puzzle part's network id checked against the host's
            L.LogInfo("Winter Walk loaded" + (Diag.FilePath != null ? "; debug log " + Diag.FilePath : ""));
        }
    }

    // One driver's set-up a frame. The frame that builds the puzzles on joining a walk is seconds long, so every driver's
    // look for its puzzle came due in the frame after it, and together they held that frame for 0.7 s (2026-11-23). A
    // driver that does not get the turn looks again on a later frame.
    public static class Setup
    {
        public static bool Off;      // live, for tests: every driver sets up when it is due
        static int frame = -1;
        static float deadline;
        public static float BudgetMs = 12f;
        // who had the turn, and in which frame (the debug log's start-up trace names it): the last two
        internal static string Who = "", PrevWho = "";
        internal static int WhoFrame = -1, PrevWhoFrame = -1;
        internal static bool Turn([System.Runtime.CompilerServices.CallerFilePath] string caller = "")
        {
            if (Off) return true;
            int f = Time.frameCount;
            if (!WalkRuntime.CanDiscover) return false;
            // Cooperative budget between drivers. A single Unity call can still overrun.
            if (f == frame && (!StartFade.Holding || Time.realtimeSinceStartup >= deadline)) return false;
            if (f != frame) deadline = Time.realtimeSinceStartup + BudgetMs * 0.001f;
            frame = f;
            PrevWho = Who; PrevWhoFrame = WhoFrame;
            Who = System.IO.Path.GetFileNameWithoutExtension(caller); WhoFrame = f;
            return true;
        }
        internal static string WhoIn(int f) => WhoFrame == f ? Who : PrevWhoFrame == f ? PrevWho : null;
    }

    public class SkyDriver : MonoBehaviour
    {
        public SkyDriver(IntPtr ptr) : base(ptr) { }

        // The island's box in the world comes from the dressing list (Dresser.X0...), which the island's build writes
        const float FadeDistance = 170f;      // metres outside the box over which winter fades out

        // Winter's values
        const float SkyExponent = 0.55f;
        // (an overcast island: a greyer sky, a weaker sun and a thick cloud layer; WeatherDriver moves these by the hour)
        static readonly Color SkyClear = new Color(0.8f, 0.84f, 0.92f, 1f);
        const float SunBright = 0.72f, SkyLight = 1.6f, ShadowStrength = 0.6f;
        const float FogBase = 2.9f;
        const float CloudBase = 2.1f;      // the cloud layer at full winter (the game's own value is 1.51)
        static readonly Color FogTint = new Color(0.92f, 0.95f, 1f, 1f);

        // The game's own values, read once per sky (a new walk makes a new one)
        static IntPtr captured = IntPtr.Zero;
        static float skyExponent0, sun0, skyLight0, shadow0, fog0;
        static Color skyTint0, fogTint0;
        static bool flatClouds0;
        static float cloudDensity0;
        static bool[] cloudSwitch0 = new bool[0];      // the cloud layer's switch in each quality level, default first
        static float lastWeight = -1f;

        // The game's quality levels each say whether the thin cloud layer is drawn, and the sky copies that from
        // the level in use every frame. So the switch has to be thrown there, in all of them.
        static Enviro.EnviroQuality Level(Enviro.EnviroManager env, int i)
        {
            Enviro.EnviroQualities q = env.Quality.Settings;
            return i == 0 ? q.defaultQuality : q.Qualities[i - 1];
        }
        static int Levels(Enviro.EnviroManager env)
        {
            if (env.Quality == null || env.Quality.Settings == null) return 0;
            return 1 + (env.Quality.Settings.Qualities != null ? env.Quality.Settings.Qualities.Count : 0);
        }

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        // The prop hunt warehouse (PropHunt.Indoor) and Cast Iron Pizza are lit by their own baked light; inside them the sky's
        // ambient light, which lights what carries no bake (the items players carry, the game's things), is cut to IndoorSky of
        // itself, as the Crystal Cavern's is (Cave). (2026-12-12, the user: "The bloom is too strong on characters, washing them
        // out". This was the first guess; measured from the player's own camera it changed a player's look by a few per cent.
        // What washed them out was the warehouse lamps' real lights: RoomLights.Baked.)
        public static float IndoorSky = 0.2f;
        // The summit's restaurants (each pack's own box: "Indoors Pizzeria", "Indoors Carreta"; both stand in the default build)
        static float pizzeria, nextPizzeriaLook;
        static readonly string[] restaurantRooms = { "Indoors Pizzeria", "Indoors Carreta" };
        static readonly Transform[] restaurantBoxes = new Transform[2];
        static float InPizzeria(Vector3 eye)
        {
            if (Time.unscaledTime >= nextPizzeriaLook)
            {
                nextPizzeriaLook = Time.unscaledTime + 5f;
                for (int i = 0; i < restaurantRooms.Length; i++)
                {
                    if (restaurantBoxes[i] != null) continue;
                    GameObject box = WalkRuntime.Find(restaurantRooms[i]);
                    restaurantBoxes[i] = box != null ? box.transform : null;
                }
            }
            for (int i = 0; i < restaurantBoxes.Length; i++)
            {
                if (restaurantBoxes[i] == null) continue;
                Vector3 l = restaurantBoxes[i].InverseTransformPoint(eye);
                if (Math.Abs(l.x) < 0.5f && Math.Abs(l.y) < 0.5f && Math.Abs(l.z) < 0.5f) return 1f;
            }
            return 0f;
        }

        // How the game's renderer packs the normals in its GBuffer, for our shaders' GBuffer pass (BwmGBuffer.hlsl):
        // 1 where it packs them into an octahedron ("accurate G-buffer normals"), 0 where it stores them plainly
        static float gbufferOct = -1f;
        static void GBufferNormals()
        {
            float oct = 0f;
            try
            {
                var urp = (QualitySettings.renderPipeline ?? UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline)?.TryCast<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>();
                var data = urp != null ? urp.scriptableRendererData?.TryCast<UnityEngine.Rendering.Universal.UniversalRendererData>() : null;
                oct = data != null && data.accurateGbufferNormals ? 1f : 0f;
            }
            catch (Exception) { oct = gbufferOct < 0f ? 0f : gbufferOct; }
            if (oct == gbufferOct) return;
            gbufferOct = oct;
            Shader.SetGlobalFloat("_BwmGBufferOct", oct);
            Plugin.L.LogInfo("Winter Walk: the game's GBuffer normals are " + (oct > 0f ? "packed (octahedron)" : "plain") + "; our shaders write theirs the same way");
        }

        // Our shaders' sun shadows (unity/Assets/Shaders/BwmSunShadow.hlsl) follow the quality level in use: on where it
        // draws sun shadows, off (all in sun) where it does not, as on Low
        static int shadowCheckFrame = -1000;
        static float sunShadows = -1f;
        static void SunShadows()
        {
            if (Time.frameCount - shadowCheckFrame < 30) return;
            shadowCheckFrame = Time.frameCount;
            float on = 0f;
            try
            {
                var urp = (QualitySettings.renderPipeline ?? UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline)?.TryCast<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>();
                on = urp != null && urp.supportsMainLightShadows && urp.shadowDistance > 0f ? 1f : 0f;
            }
            catch (Exception) { on = 0f; }
            GBufferNormals();
            if (on == sunShadows) return;
            sunShadows = on;
            Shader.SetGlobalFloat("_BwmSunShadows", on);
            Plugin.L.LogInfo("Winter Walk: sun shadows " + (on > 0f ? "on" : "off") + " in our shaders (quality level " + QualitySettings.GetQualityLevel() + ")");
        }

        // The game renders its sky into a cubemap every frame (one face a frame) for its reflections; our fog box
        // (BWM/FogBox) takes its colour from it, so the fog is always the colour of the sky behind it, at any hour
        static IntPtr skyCube;
        static int skyCubeCheckFrame = -1000;
        static void SkyCube()
        {
            if (Time.frameCount - skyCubeCheckFrame < 60) return;
            skyCubeCheckFrame = Time.frameCount;
            try
            {
                SkyboxToCubemapCamera sc = SkyboxToCubemapCamera.Instance;
                RenderTexture cube = sc != null ? sc.cubemapTexture : null;
                IntPtr ptr = cube != null ? cube.Pointer : IntPtr.Zero;
                if (ptr == skyCube) return;
                skyCube = ptr;
                if (cube != null) Shader.SetGlobalTexture("_BwmSkyCube", cube);
                Shader.SetGlobalFloat("_BwmSkyCubeOn", cube != null ? 1f : 0f);
                Plugin.L.LogInfo("Winter Walk: sky cubemap for the fog " + (cube != null ? cube.width + " px" : "not found"));
            }
            catch (Exception e) { Shader.SetGlobalFloat("_BwmSkyCubeOn", 0f); Plugin.L.LogWarning("Winter Walk: sky cubemap: " + e.Message); }
        }

        void LateUpdate()
        {
            using var diag = Diag.Time("sky");
            SunShadows();
            JoinFlood.Tick(Time.unscaledTime);
            CrystalDriver.Tick(Time.unscaledTime);
            SkyCube();
            try
            {
                Enviro.EnviroManager env = Enviro.EnviroManager.instance;
                Camera cam = Camera.main;
                if (env == null || cam == null || env.Sky == null || env.Lighting == null || env.Fog == null) return;

                if (env.Pointer != captured)
                {
                    captured = env.Pointer;
                    skyExponent0 = env.Sky.Settings.skyColorExponent;
                    skyTint0 = env.Sky.Settings.skyColorTint;
                    sun0 = env.Lighting.Settings.directLightIntensityModifier;
                    skyLight0 = env.Lighting.Settings.ambientIntensityModifier;
                    shadow0 = env.Lighting.Settings.shadowIntensity;
                    fog0 = env.Fog.Settings.fogDensity;
                    fogTint0 = env.Fog.Settings.fogColorMod;
                    flatClouds0 = env.FlatClouds != null && env.FlatClouds.settings.useFlatClouds;
                    cloudDensity0 = env.FlatClouds != null ? env.FlatClouds.settings.flatCloudsDensity : 0f;
                    cloudSwitch0 = new bool[Levels(env)];
                    for (int i = 0; i < cloudSwitch0.Length; i++)
                    {
                        Enviro.EnviroQuality level = Level(env, i);
                        cloudSwitch0[i] = level != null && level.flatCloudsOverride != null && level.flatCloudsOverride.flatClouds;
                    }
                    lastWeight = -1f;
                    Plugin.L.LogInfo("Winter Walk: read the game's sky settings");
                }

                Vector3 p = cam.transform.position;
                float dx = Mathf.Max(0f, Mathf.Max(Dresser.X0 - p.x, p.x - Dresser.X1)), dz = Mathf.Max(0f, Mathf.Max(Dresser.Z0 - p.z, p.z - Dresser.Z1));
                float weight = Plugin.Enabled.Value ? 1f - Smooth(Mathf.Sqrt(dx * dx + dz * dz) / FadeDistance) : 0f;
                IsleSound.Tick(weight, p.y, Time.unscaledTime);      // the sea is not heard inland on the isle
                IsleFauna.Tick(weight, p, Time.unscaledTime);        // the game's animal calls on the isle
                // the island's weather (WeatherDriver): mist and cloud by the hour, and blizzards
                float mist = WeatherDriver.Mist, cloud = WeatherDriver.Cloud, gloom = WeatherDriver.Gloom, storm = WeatherDriver.Blizzard;
                // A clear spell in the dead of night (NightSky.cs, 2026-12-21: the cloud parts and an aurora stands over the
                // mountain). The sky's own copies of the cloud and the mist thin, here and nowhere else: the snow's weather
                // reads WeatherDriver's (the ordinary snowfall goes by its Cloud at every hour) and is not to change with it
                NightSky.Tick(weight);
                float clear = NightSky.Clear;
                mist *= 1f - NightSky.ClearMist * clear; cloud *= 1f - NightSky.ClearCloud * clear;
                // In the Crystal Cavern (CrystalDriver.Cave, 0..1) there is no mist and little of the sky's light; in the prop hunt
                // warehouse (PropHunt.Indoor) no mist
                float cave = CrystalDriver.Cave, indoor = PropHunt.Indoor;
                float inPizzeria = InPizzeria(p), step = Time.unscaledDeltaTime * 1.5f;
                pizzeria = inPizzeria > pizzeria ? Math.Min(inPizzeria, pizzeria + step) : Math.Max(inPizzeria, pizzeria - step);
                float baked = Math.Max(indoor, pizzeria);      // (inside a room lit by its own baked light)
                float signature = weight + mist * 0.37f + cloud * 0.11f + storm * 1.7f + cave * 2.3f + indoor * 1.9f + pizzeria * 2.9f + IndoorSky * 0.13f + clear * 0.23f;
                if (Mathf.Abs(signature - lastWeight) < 0.002f) return;      // nothing to change: leave the sky alone
                lastWeight = signature;
                float SunStrength = Mathf.Lerp(SunBright, 0.3f, gloom);
                float FogDensity = FogBase * (1f + mist * 0.9f + storm * 3.2f);
                float CloudDensity = Mathf.Lerp(CloudBase, CloudBase * 1.7f, Mathf.Max(cloud, storm)) * (1f - NightSky.ClearCloud * clear);      // (the layer itself: thinning 'cloud' alone leaves it at CloudBase)
                Color SkyTint = Color.Lerp(SkyClear, new Color(0.62f, 0.66f, 0.72f, 1f), Mathf.Max(cloud * 0.6f, storm));

                env.Sky.Settings.skyColorExponent = Mathf.Lerp(skyExponent0, SkyExponent, weight);
                env.Sky.Settings.skyColorTint = Color.Lerp(skyTint0, SkyTint, weight);
                env.Lighting.Settings.directLightIntensityModifier = Mathf.Lerp(sun0, SunStrength, weight);
                env.Lighting.Settings.ambientIntensityModifier = Mathf.Lerp(skyLight0, SkyLight, weight) * (1f - 0.8f * cave) * Mathf.Lerp(1f, IndoorSky, baked);
                env.Lighting.Settings.shadowIntensity = Mathf.Lerp(shadow0, ShadowStrength, weight);
                env.Fog.Settings.fogDensity = Mathf.Lerp(fog0, FogDensity, weight) * (1f - Mathf.Max(cave, indoor));
                env.Fog.Settings.fogColorMod = Color.Lerp(fogTint0, FogTint, weight);
                // The thin cloud layer: where the game has it off, switch it on and fade it in by its density
                if (env.FlatClouds != null && !flatClouds0)
                {
                    bool on = weight > 0.004f;
                    for (int i = 0; i < cloudSwitch0.Length; i++)
                    {
                        Enviro.EnviroQuality level = Level(env, i);
                        if (level != null && level.flatCloudsOverride != null) level.flatCloudsOverride.flatClouds = on || cloudSwitch0[i];
                    }
                    env.FlatClouds.settings.flatCloudsDensity = on ? CloudDensity * weight : cloudDensity0;
                }
            }
            catch (Exception e)
            {
                // The sky system is not there between walks; anything else is worth one line, not one per frame
                if (lastWeight != -2f) { Plugin.L.LogWarning("Winter Walk: sky not adjusted: " + e.GetType().Name + ": " + e.Message); lastWeight = -2f; }
            }
        }
    }
}
