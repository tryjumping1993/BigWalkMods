using System.Collections.Generic;
using BigPuzzleSDK;
using UnityEngine;

// The mine's shared hold (release S, 2026-11-29; the user: "allow players to stop the mantrip so that they can get out of
// it"). Every mantrip has a stop button (a push button on its front deck, wired to Stop(trip) by the island's build); the
// SDK runs button events on the host, which holds every mantrip at once (one stopped alone would be run into by the next
// on the same track) for Winter Walk's MineDriver.HoldSeconds, or sets them off again if they are held. The host
// publishes the hold here as "offset pausedSince" in Mirror's network seconds; every PC's MineDriver moves the mantrips
// by the network clock less the offset, frozen at pausedSince while it is not negative. This script only carries the
// text and the presses, because synced variables can only be made by a pack's own scripts.
//
// This runs inside the game (IL2CPP): keep to plain C# and the SDK's types.
public class MineControl : MonoBehaviour
{
    // made as a field, so every PC makes it in the same order
    private readonly SyncedString hold = new SyncedString("mine hold");
    // The fixed radios' network ids, as the host worked them out (Winter Walk's Radios; carried here because this
    // script is in the island's pack already): "v1;" and the ids the host passed over, counting up from the first
    private readonly SyncedString radioIds = new SyncedString("radio ids");
    public static string RadioIds = "";

    // The latest hold on this PC (the host's own, or what it sent)
    public static string Hold = "";
    // Host: stop buttons pressed (the mantrip's number), waiting for MineDriver to take them
    public static readonly Queue<int> Stops = new Queue<int>();
    public static int Version;          // counts changes to Hold, so a reader can tell it changed

    static MineControl live;

    void Awake()
    {
        live = this;
        // (a new walk: no hold from the walk before, and no presses left over)
        Hold = "";
        Stops.Clear();
        Version++;
        hold.Changed += OnChanged;
        RadioIds = "";
        radioIds.Changed += OnRadioIds;
    }

    void OnChanged(string text)
    {
        Hold = text ?? "";
        Version++;
    }

    void OnRadioIds(string text) { RadioIds = text ?? ""; }

    // Host: the radios' ids, for every player
    public static void PublishRadios(string text)
    {
        if (live == null) return;
        live.radioIds.Set(text);
        RadioIds = text;
    }

    void OnDestroy() { if (live == this) live = null; }

    // A stop button was pressed (button events run on the host)
    public void Stop(int trip)
    {
        if (Stops.Count < 64) Stops.Enqueue(trip);
    }

    // Host: the new hold, for every player (ignored on other PCs by the SDK)
    public static void Publish(string text)
    {
        if (live == null) return;
        live.hold.Set(text);
        Hold = text;
        Version++;
    }

    public static bool Present => live != null;
}
