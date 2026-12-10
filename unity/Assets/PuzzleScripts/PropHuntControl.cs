// Prop hunt's link between the host and the players (on the PropHunt pack's "Prop Hunt Control" object). Winter Walk's
// PropHunt.cs does the work; this only carries messages through the SDK's synced variables:
//  - "prop hunt": the host's round state ("P1|phase|t0|seeker|tries|players|found|disguises|winner"), which every PC reads
//    to blind the seeker, dress the hiders and light the tries board (late joiners get the latest);
//  - "prop hunt asks": what a player's PC tells the host ("seek <netId>", "disguise <netId> <kind>", "tag <seeker> <hider>",
//    "miss <seeker> <name>", "giveup <netId>"). Client to host only: the SDK drops events from the host to guests.
// Winter Walk reaches the statics by reflection (another assembly). This runs inside the game (IL2CPP): plain C# only.
using System.Collections.Generic;
using BigPuzzleSDK;
using UnityEngine;

public class PropHuntControl : MonoBehaviour
{
    private readonly SyncedString state = new SyncedString("prop hunt");
    private readonly SyncedEvent<string> asks = new SyncedEvent<string>("prop hunt asks");

    public static string State = "";
    public static int Version;
    public static readonly Queue<string> Asks = new Queue<string>();      // host: every player's asks, its own too
    static PropHuntControl live;

    void Awake()
    {
        live = this;
        state.Changed += OnState;
        asks.FiredFromClient += OnAsk;
    }

    void OnDestroy()
    {
        if (live != this) return;
        live = null;
        Asks.Clear();
    }

    void OnState(string text) { State = text ?? ""; Version++; }
    void OnAsk(PuzzlePlayer player, string text) { if (text != null && Asks.Count < 256) Asks.Enqueue(text); }

    public static bool Present => live != null;

    // host: tell everyone
    public static void Publish(string text)
    {
        if (live == null || !PuzzleSDK.IsHost) return;
        live.state.Set(text);
        State = text;
        Version++;
    }

    // any PC: tell the host
    public static void Ask(string text)
    {
        if (live == null || text == null) return;
        if (PuzzleSDK.IsHost) { if (Asks.Count < 256) Asks.Enqueue(text); }
        else live.asks.Fire(text);
    }
}
