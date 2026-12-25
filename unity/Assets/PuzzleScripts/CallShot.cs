// CallShot: targets called one at a time, for a pair where one sees them and the other shoots (Summit Shot). One target's
// lamp is lit, and only that one counts; hit, it goes dark and another lights, in an order dealt afresh each time, until every
// target has been hit once. The lamps burn only while somebody stands in the watching place: step in and one lights, leave
// and it goes dark. That is how a player finds out what the place is for, with nothing written up (the user, 2026-12-24:
// "its not clear what the other player is supposed to be doing", "The spotter's role is unclear though because you can also
// spot from outside by the scoreboard"; until then any basket counted, in any order, and a thrower could win alone by luck).
//
// On an empty in the puzzle (b.AddCustomScript(empty, "CallShot")). Its parts are found by name under the puzzle's root:
//   count        how many targets there are
//   lampPrefix   target k's lamp is the object named lampPrefix + k (k from 1), a PuzzleLight
//   barPrefix    every PuzzleProgressBar on an object whose name starts with this goes up one with each hit
//   watchName    the PuzzlePresenceSensor that is the watching place
//   watchLamp    a PuzzleLight lit while somebody is there (where the shooter can see it); "" for none
//   grace        seconds the place may stand empty before the lamps go out (a ball in the air, a step through the door)
// Wire On Puzzle Start to Begin(), On Puzzle Stop to Clear(), and each target's hit (through FairThrow) to Hit(k).
//
// Only the host decides (PuzzleSDK.IsHost); lamps and bars are the SDK's own and reach every PC by themselves.
// This runs inside the game (IL2CPP): keep to Transform, GetChild, the generic GetComponent, Time and plain C#.
using System.Collections.Generic;
using BigPuzzleSDK;
using UnityEngine;

public class CallShot : MonoBehaviour
{
    [SerializeField] private int count = 4;
    [SerializeField] private string lampPrefix = "";
    [SerializeField] private string barPrefix = "";
    [SerializeField] private string watchName = "";
    [SerializeField] private string watchLamp = "";
    [SerializeField] private float grace = 2f;

    private PuzzleSDK sdk;
    private PuzzleLight[] lamps;
    private int[] order;
    private readonly List<PuzzleProgressBar> bars = new List<PuzzleProgressBar>();
    private PuzzlePresenceSensor watch;
    private PuzzleLight watched;
    private bool found, warned, manned, running;
    private int done;               // targets hit; order[done] is the one called
    private float empty, nextCheck;

    // Wired to On Puzzle Start
    public void Begin()
    {
        if (!PuzzleSDK.IsHost || !Resolve() || sdk.IsWon) return;
        for (int i = count - 1; i > 0; i--) { int j = BwmRandom.Range(0, i + 1); int t = order[i]; order[i] = order[j]; order[j] = t; }
        done = 0;
        running = true;
        for (int i = 0; i < bars.Count; i++) bars[i].Reset();
        Show();
    }

    // Wired to On Puzzle Stop (which also fires when the puzzle spawns)
    public void Clear()
    {
        if (!PuzzleSDK.IsHost || !Resolve()) return;
        running = false;
        if (sdk.IsWon) return;
        done = 0;
        for (int i = 0; i < bars.Count; i++) bars[i].Reset();
        Show();
    }

    // Wired to target k's hit
    public void Hit(int k)
    {
        if (!PuzzleSDK.IsHost || !Resolve()) return;
        if (!running || !sdk.IsRunning || sdk.IsWon || done >= count) return;
        if (!manned || order[done] != k) { Debug.Log("[CallShot] " + name + ": target " + k + " hit, but " + (manned ? order[done] + " is called" : "nobody is watching")); return; }
        done++;
        for (int i = 0; i < bars.Count; i++) bars[i].Increment();
        Debug.Log("[CallShot] " + name + ": target " + k + " hit as called, " + done + " of " + count);
        Show();
        if (done >= count) { running = false; sdk.Win(); }
    }

    void Update()
    {
        if (!PuzzleSDK.IsHost || Time.time < nextCheck) return;
        nextCheck = Time.time + 0.2f;
        if (!Resolve() || watch == null) return;
        bool now = manned;
        if (watch.PlayerCount > 0) { empty = 0f; now = true; }
        else { empty += 0.2f; if (empty >= grace) now = false; }
        if (now == manned) return;
        manned = now;
        Debug.Log("[CallShot] " + name + ": " + (manned ? "somebody is watching" : "nobody is watching"));
        Show();
    }

    // The called target's lamp, while watched; all of them once the last is hit
    void Show()
    {
        bool won = done >= count;
        for (int k = 1; k <= count; k++)
        {
            if (lamps[k - 1] == null) continue;
            if (won || (running && manned && order[done] == k)) lamps[k - 1].TurnOn(); else lamps[k - 1].TurnOff();
        }
        if (watched != null) { if (manned) watched.TurnOn(); else watched.TurnOff(); }
    }

    // Finds the puzzle and its parts once (again while the puzzle itself is missing: the mod registers its PuzzleSDK in its
    // own Awake, which may run after this script's first call)
    bool Resolve()
    {
        if (found) return true;
        if (sdk == null) sdk = PuzzleSDK.Of(transform);
        if (sdk == null)
        {
            if (!warned) { warned = true; Debug.LogWarning("[CallShot] " + name + ": no puzzle found above this object yet"); }
            return false;
        }
        if (count < 1) count = 1;
        order = new int[count];
        for (int i = 0; i < count; i++) order[i] = i + 1;
        lamps = new PuzzleLight[count];
        int lampsFound = 0;
        List<Transform> all = BwmFind.All(sdk.transform);
        for (int i = 0; i < all.Count; i++)
        {
            Transform t = all[i];
            string n = t.name;
            if (watchName.Length > 0 && n == watchName && watch == null) watch = t.GetComponent<PuzzlePresenceSensor>();
            if (watchLamp.Length > 0 && n == watchLamp && watched == null) watched = t.GetComponent<PuzzleLight>();
            if (barPrefix.Length > 0 && n.StartsWith(barPrefix)) { PuzzleProgressBar bar = t.GetComponent<PuzzleProgressBar>(); if (bar != null) bars.Add(bar); }
            if (lampPrefix.Length > 0 && n.StartsWith(lampPrefix))
            {
                int k;
                if (!int.TryParse(n.Substring(lampPrefix.Length), out k) || k < 1 || k > count || lamps[k - 1] != null) continue;
                lamps[k - 1] = t.GetComponent<PuzzleLight>();
                if (lamps[k - 1] != null) lampsFound++;
            }
        }
        found = true;
        Debug.Log("[CallShot] " + name + ": " + count + " targets, " + lampsFound + " lamps, " + bars.Count + " bars, the watching place " + (watch != null ? "found" : "MISSING") + ", its lamp " + (watched != null ? "found" : "none"));
        return true;
    }
}
