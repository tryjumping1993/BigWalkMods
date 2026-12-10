// The Dino Fight Club's link between the host and the players (on the FightClub pack's "Fight Club Control" object).
// Winter Walk's FightClub.cs does the work; this only carries messages through the SDK's synced variables, and wins the
// puzzle:
//  - "fight club": the host's word ("C1|minute|red backers|blue backers|streaks|awards|won"), which every PC reads to light
//    the bet posts' pips, its own player's ring and streak lamps, and to play the prize chimes (late joiners get the latest);
//  - "fight club asks": what a player's PC tells the host ("bet <netId> <minute> <side>"). Client to host only: the SDK drops
//    events from the host to guests.
//  - Award(): the host wins the puzzle, which opens the gourd's vice (the first player in a save to back the winner three
//    times in a row; the SDK's Win() does nothing the second time).
// Winter Walk reaches the statics by reflection (another assembly). This runs inside the game (IL2CPP): plain C# only.
using System.Collections.Generic;
using BigPuzzleSDK;
using UnityEngine;

public class FightClubControl : MonoBehaviour
{
    private readonly SyncedString state = new SyncedString("fight club");
    private readonly SyncedEvent<string> asks = new SyncedEvent<string>("fight club asks");

    public static string State = "";
    public static int Version;
    public static readonly Queue<string> Asks = new Queue<string>();      // host: every player's asks, its own too
    static FightClubControl live;
    private PuzzleSDK sdk;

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

    // host: has the gourd been won in this save?
    public static bool Won()
    {
        if (live == null) return false;
        if (live.sdk == null) live.sdk = PuzzleSDK.Of(live.transform);
        return live.sdk != null && live.sdk.IsWon;
    }

    // host: win the puzzle (the gourd's vice opens). True if it was not won before.
    public static bool Award()
    {
        if (live == null || !PuzzleSDK.IsHost) return false;
        if (live.sdk == null) live.sdk = PuzzleSDK.Of(live.transform);
        if (live.sdk == null || live.sdk.IsWon) return false;
        live.sdk.Win();
        return true;
    }
}
