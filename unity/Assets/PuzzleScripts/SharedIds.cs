// The link Winter Walk's SharedIds check rides on (on The Tree pack's "Shared Ids" object). Every puzzle part that changes
// during play (lamps, doors, displays, buttons, seats) is kept in step between PCs by the game's switch states, each named
// by a network id ("ticket"). The ids are handed out on each PC separately, so anything that differs between PCs (what
// the game has loaded, a vanilla copy made from another original) shifts them, and then that part silently stops
// syncing on that PC (2026-12-09: Light the Tree's lamps lit only for the host). Winter Walk lists every such part with
// its id on each PC; the host publishes a fingerprint of its list by puzzle; a joiner whose fingerprint differs asks for
// that puzzle's list and takes the host's ids. A PC that sees a game object arrive with an id one of ours holds tells
// the host, which moves ours to a free id and publishes again.
//  - "shared ids summary": the host's fingerprints ("S1|<n>|<puzzle>:<count>:<hash>;...")
//  - "shared ids detail": one puzzle's list on request ("D1|<puzzle>|<part>/<parts>|<key>:<id>,...")
//  - "shared ids ask": what a joiner asks the host ("need <puzzle>", "clash <id> <key>", "resend")
//  - "unlocks": what the towers have opened, by the host's count (Winter Walk's Unlocks.cs)
//  - "session seed": the walk's own random seed, which the host picks when it starts a walk (Winter Walk's Session.cs), so
//    what every PC works out alike from the network clock (the fight club's bouts, the dinosaurs' walks, the blizzards)
//    is new each walk instead of the same from the clock's zero
// Winter Walk reaches the statics by reflection (another assembly). This runs inside the game (IL2CPP): plain C# only.
using System.Collections.Generic;
using BigPuzzleSDK;
using UnityEngine;

public class SharedIds : MonoBehaviour
{
    private readonly SyncedString summary = new SyncedString("shared ids summary");
    private readonly SyncedString detail = new SyncedString("shared ids detail");
    private readonly SyncedEvent<string> ask = new SyncedEvent<string>("shared ids ask");
    // the host's mask of what the towers have unlocked (Winter Walk's Unlocks.cs): every PC goes by the host's
    private readonly SyncedString unlocks = new SyncedString("unlocks");
    private readonly SyncedString session = new SyncedString("session seed");

    public static string Unlocks = "";
    public static int UnlocksVersion;
    public static string Session = "";
    public static int SessionVersion;
    public static int Generation;      // one more each time the pack is built (each walk): the walk's seed is picked again
    public static string Summary = "";
    public static int SummaryVersion;
    public static readonly Queue<string> Details = new Queue<string>();     // joiner: every detail as it arrives
    public static readonly Queue<string> Asks = new Queue<string>();        // host: what joiners asked
    static SharedIds live;

    void Awake()
    {
        live = this;
        Generation++;
        Session = ""; SessionVersion++;
        session.Changed += OnSession;
        summary.Changed += OnSummary;
        detail.Changed += OnDetail;
        ask.FiredFromClient += OnAsk;
        unlocks.Changed += OnUnlocks;
    }

    void OnDestroy()
    {
        if (live != this) return;
        live = null;
        Details.Clear();
        Asks.Clear();
    }

    void OnUnlocks(string text) { Unlocks = text ?? ""; UnlocksVersion++; }
    void OnSession(string text) { Session = text ?? ""; SessionVersion++; }

    public static void PublishSession(string text)
    {
        if (live == null || !PuzzleSDK.IsHost) return;
        live.session.Set(text);
        Session = text;
        SessionVersion++;
    }

    public static void PublishUnlocks(string text)
    {
        if (live == null || !PuzzleSDK.IsHost) return;
        live.unlocks.Set(text);
        Unlocks = text;
        UnlocksVersion++;
    }

    void OnSummary(string text) { Summary = text ?? ""; SummaryVersion++; }
    void OnDetail(string text) { if (text != null && Details.Count < 256) Details.Enqueue(text); }
    void OnAsk(PuzzlePlayer player, string text) { if (text != null && Asks.Count < 256) Asks.Enqueue(text); }

    public static bool Present => live != null;

    public static void PublishSummary(string text)
    {
        if (live == null || !PuzzleSDK.IsHost) return;
        live.summary.Set(text);
        Summary = text;
        SummaryVersion++;
    }

    public static void PublishDetail(string text)
    {
        if (live == null || !PuzzleSDK.IsHost) return;
        live.detail.Set(text);
    }

    // any PC: tell the host (the host's own asks are queued directly)
    public static void Ask(string text)
    {
        if (live == null || text == null) return;
        if (PuzzleSDK.IsHost) { if (Asks.Count < 256) Asks.Enqueue(text); }
        else live.ask.Fire(text);
    }
}
