// Winter Walk: riding the island's vehicles on foot.
//
// The game's own train carries whoever stands in it. Ours (the mantrips, the trains' cars, the gondola's cabins) are
// set down at a new place every frame by their drivers, and a player standing in one was not carried: the floor slid
// from under them and the back wall shoved them along, off the end, or into the tunnel's wall, where they hung
// without ground under them and could not jump (players, 2026-11-24: "players get stuck (example: mantrip)"; the test
// player left behind by a mantrip ended wedged at -575.6, 12.5, -749.6). Seats were never the trouble: a seated
// player is held by the game's own pose and rides anything.
//
// So this PC's player, while the thing under their feet is one of our vehicles, is moved each frame by exactly what
// that vehicle moved, as the game's train does, and stays with it through a jump (for Hold seconds off its floor, while
// still over it). Nobody is sat down for them (release S, 2026-11-29, the user: no automatic seating): until then anyone
// standing in a mantrip as it set off was sat in a free seat, since its tunnel was lower than a standing player; the
// tunnels now have room for a rider standing on a deck.
// Each PC carries only its own player; the others see them through the game's ordinary position updates, a little
// behind the vehicle at speed. Seated players are exact, as before.
using System;
using UnityEngine;

namespace WinterWalk
{
    public class Riders : MonoBehaviour
    {
        public Riders(IntPtr ptr) : base(ptr) { }

        public static bool Off;                 // live, for tests
        public static float Hold = 1.2f;        // seconds a rider stays with a vehicle after their feet leave it
        public static float Reach = 9f;         // metres from the vehicle's own origin within which someone can be aboard it
        public static string State = "not started";
        public static int Carried;              // frames a player was carried
        internal static float MovingAt = -1f;   // when this PC's player last stood on a vehicle that was moving
        // How the game's own mover is kept from carrying the player a second time while Riders carries them (release S:
        // a rider standing on a mantrip's deck crept forward 0.6 m in 5 s as it picked up speed, walked off its nose and
        // was run over): 0 tells it to ignore the platform under them (PlayerMover.ignorePlatform), 1 holds it off
        // altogether while the vehicle moves (Driven), 2 leaves it alone (as before), 3 (the default) also makes the player's
        // body kinematic while the vehicle moves, so nothing but Riders places them: with 0 and 1 a rider still lost the deck
        // at about 5 m/s, pushed by the deck's own collider as it was set down each frame
        public static int Carry = 3;
        bool platformIgnored, driven, kinematic;
        bool held;                              // the vehicle is a mantrip or a gondola cabin: Carry applies (trains and chairs are carried as before)
        // (a cabin never stops: whoever is on foot in one is held until they jump out at a station, LiftDismount; let go as it slowed
        // to 2 m/s, a rider was shoved up its side by its own moving floor and out: tried on 2026-12-25)
        internal static Transform HeldIn;       // the vehicle this PC's player is held in now, or null

        // Puts this PC's player at a place in a vehicle (its own coordinates) and holds them there from that very frame
        // (LiftDismount, for someone standing up in a cabin out on the line: at 19 m/s it had left them in the air before the game
        // found its floor under them, and they fell from it)
        static Transform board; static Vector3 boardAt;
        internal static void Board(Transform car, Vector3 at) { board = car; boardAt = at; }
        internal static void LetGo() { letGo = true; }
        static bool letGo;
        float ashoreUntil;
        void Take(Transform car)
        {
            vehicle = car; haveLast = false; offSince = -1f;
            bool cabin = car.name.StartsWith("Gondola Cabin", StringComparison.Ordinal);
            held = cabin || car.name.StartsWith("Mantrip", StringComparison.Ordinal);
        }

        static readonly string[] Groups = { "Mine Trips", "Trains", "Gondola Cabins", "Ski Lift Chairs", "Summit Lift Chairs" };

        PlayerCharacter player;
        float nextPlayer;
        IntPtr colliderSeen = IntPtr.Zero;      // the ground collider last looked up, and what it belongs to
        Transform colliderVehicle;
        Transform vehicle;                      // the one being ridden
        Vector3 lastPosition;
        Quaternion lastRotation;
        bool haveLast;
        float offSince = -1f, speed;

        // The vehicle a collider belongs to: the object straight under one of our vehicle groups, or null
        static Transform VehicleOf(Collider c)
        {
            Transform t = c.transform;
            for (int up = 0; up < 6 && t != null; up++)
            {
                Transform parent = t.parent;
                if (parent == null) return null;
                string name = parent.name;
                for (int g = 0; g < Groups.Length; g++) if (name == Groups[g]) return t;
                t = parent;
            }
            return null;
        }

        void Release()
        {
            if (platformIgnored) { try { if (player != null && player.mover != null) player.mover.ignorePlatform = false; } catch (Exception e) { WalkRuntime.Warn("riders: holding or giving back the player", e); } platformIgnored = false; }
            if (kinematic) { try { if (player != null && player.rb != null) { player.rb.isKinematic = false; player.rb.linearVelocity = Vector3.zero; } } catch (Exception e) { WalkRuntime.Warn("riders: holding or giving back the player", e); } kinematic = false; }
            if (driven) { Driven.Give("riding"); driven = false; }
        }

        void LateUpdate()
        {
            using var diag = Diag.Time("riders");
            try
            {
                float now = Time.unscaledTime;
                HeldIn = kinematic ? vehicle : null;
                if (Off) { vehicle = null; haveLast = false; Release(); State = "off"; return; }
                if (player == null || now >= nextPlayer)
                {
                    nextPlayer = now + 1f;
                    Mirror.NetworkIdentity me = Mirror.NetworkClient.localPlayer;
                    player = me != null ? me.GetComponent<PlayerCharacter>() : null;
                    if (player == null) { vehicle = null; haveLast = false; colliderSeen = IntPtr.Zero; State = "not in a walk"; return; }
                }
                if (letGo) { letGo = false; Release(); vehicle = null; haveLast = false; colliderSeen = IntPtr.Zero; ashoreUntil = now + 0.5f; }
                if (now < ashoreUntil) { State = "watching"; return; }      // (set down: the game still holds the car's floor for the ground under them, for a few steps)
                if (board != null)
                {
                    Transform car = board; board = null;
                    Release(); Take(car);
                    Rigidbody own = player.rb;
                    if (own != null && Carry == 3)
                    {
                        if (player.mover != null) { player.mover.ignorePlatform = true; platformIgnored = true; }
                        Driven.Take(player, "riding", false); driven = true;
                        own.linearVelocity = Vector3.zero; own.isKinematic = true; kinematic = true;
                    }
                    Vector3 there = car.TransformPoint(boardAt);
                    Diag.Touched("riding");
                    player.transform.position = there;
                    if (own != null) own.position = there;
                    lastPosition = car.position; lastRotation = car.rotation; haveLast = true;
                    State = "put aboard " + car.name;
                    return;
                }
                PlayerGround ground = player.ground;
                if (ground == null) return;
                Collider under = ground.groundCollider;
                Transform on = null;
                if (under != null)
                {
                    if (under.Pointer != colliderSeen) { colliderSeen = under.Pointer; colliderVehicle = VehicleOf(under); }
                    on = colliderVehicle;
                }
                else colliderSeen = IntPtr.Zero;
                if (on == null && kinematic && vehicle != null) on = vehicle;      // (held kinematic, the game may not look for ground: still aboard)

                if (on != null)
                {
                    if (vehicle == null || on.Pointer != vehicle.Pointer) { Release(); Take(on); }
                    offSince = -1f;
                }
                else if (vehicle != null)
                {
                    // feet off it: stay with it through a jump, but not once standing on something else or the time is up
                    if (offSince < 0f) offSince = now;
                    if (under != null || now - offSince > Hold) { vehicle = null; haveLast = false; }
                }
                if (vehicle == null) { Release(); State = "watching"; return; }

                Vector3 position = vehicle.position;
                Quaternion rotation = vehicle.rotation;
                bool sitting = false;
                try { sitting = player.poser != null && player.poser.currentPose != null; } catch (Exception) { }      // (a read: none is no pose)
                if (haveLast && !sitting)
                {
                    Vector3 at = player.transform.position;
                    // only someone still at the vehicle: a player set down elsewhere (a teleport, a rescue) within the hold
                    // was swung about the far-off vehicle as it turned (the test player ended 28 m from where it was put)
                    if ((at - lastPosition).sqrMagnitude > Reach * Reach) { vehicle = null; haveLast = false; colliderSeen = IntPtr.Zero; Release(); State = "watching"; return; }
                    Vector3 moved = position + rotation * (Quaternion.Inverse(lastRotation) * (at - lastPosition)) - at;
                    float step = moved.magnitude, dt = Math.Max(Time.unscaledDeltaTime, 1e-4f);
                    speed = (position - lastPosition).magnitude / dt;
                    if (speed > 0.3f) MovingAt = Time.unscaledTime;      // (the hookshot is not for a rider on a moving vehicle)
                    // (a vehicle set down somewhere else altogether, as when a line opens, is not a ride: let it go)
                    // (a vehicle set down far off in one frame is not a ride; at 20 m/s a slow frame moves a mantrip 4 m, and a
                    // fixed 4 m let go of riders at the first stall)
                    if (step >= Math.Max(4f, 32f * dt + 1.5f)) { vehicle = null; haveLast = false; colliderSeen = IntPtr.Zero; Release(); State = "watching"; return; }
                    bool moving = held && speed > 0.3f;      // (Carry on a mantrip and a cabin: the rest was never tried held)
                    if ((Carry == 0 || Carry == 3) && moving && !platformIgnored) { try { if (player.mover != null) { player.mover.ignorePlatform = true; platformIgnored = true; } } catch (Exception e) { WalkRuntime.Warn("riders: holding or giving back the player", e); } }
                    if ((Carry == 1 || Carry == 3) && moving) { Driven.Take(player, "riding", false); driven = true; }
                    if (Carry == 3 && moving && !kinematic) { try { Rigidbody rb = player.rb; if (rb != null) { rb.linearVelocity = Vector3.zero; rb.isKinematic = true; kinematic = true; } } catch (Exception e) { WalkRuntime.Warn("riders: holding or giving back the player", e); } }
                    if (!moving || (Carry != 1 && Carry != 3)) { if (driven) { Driven.Give("riding"); driven = false; } }
                    if ((!moving || Carry != 3) && kinematic) { try { if (player.rb != null) { player.rb.isKinematic = false; player.rb.linearVelocity = Vector3.zero; } } catch (Exception e) { WalkRuntime.Warn("riders: holding or giving back the player", e); } kinematic = false; }
                    if (Carry != 0 && Carry != 3 && platformIgnored) { try { if (player.mover != null) player.mover.ignorePlatform = false; } catch (Exception e) { WalkRuntime.Warn("riders: holding or giving back the player", e); } platformIgnored = false; }
                    if (step > 1e-5f)
                    {
                        Vector3 to = at + moved;
                        Diag.Touched("riding");
                        player.transform.position = to;
                        Rigidbody body = player.rb;
                        if (body != null) body.position = to;
                        Carried++;
                    }
                    State = "riding " + vehicle.name + " at " + speed.ToString("0.0") + " m/s";
                }
                else State = (sitting ? "seated in " : "aboard ") + vehicle.name;
                if (sitting && (kinematic || driven || platformIgnored)) Release();      // (a seat clicked while carried: the seat holds them now)
                lastPosition = position; lastRotation = rotation; haveLast = true;
            }
            catch (Exception e)
            {
                if (!State.StartsWith("stopped")) Plugin.L.LogWarning("Winter Walk: riders: " + e.GetType().Name + ": " + e.Message);
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                try { Release(); } catch (Exception e2) { WalkRuntime.Warn("riders: giving back the player after a failure", e2); }      // (never leave the player kinematic, or the mover held off)
                vehicle = null; haveLast = false; player = null; nextPlayer = Time.unscaledTime + 5f;
            }
        }
    }
}
