// The dinosaurs' link between the host and the players (on the Dinosaurs pack's "Dino Control" object). Winter Walk's
// DinoDriver does the work; this only carries messages, through the SDK's synced variables (made during pack load, so
// they line up on every PC):
//  - "dino orders": the host's text of what every dinosaur is doing (calm, chasing whom, where, how fast), which every
//    PC reads to place them (late joiners get the latest);
//  - "dino reports": what a player's PC tells the host: how much noise its player is making ("noise <netId> <amount>
//    <safe>"), and that a dinosaur caught its player ("caught <netId> <dino>"). On the host its own reports are queued
//    directly.
// DinoDriver reaches these statics by reflection (it is in another assembly).
using System.Collections.Generic;
using BigPuzzleSDK;
using UnityEngine;

public class DinoControl : MonoBehaviour
{
    private readonly SyncedString orders = new SyncedString("dino orders");
    private readonly SyncedEvent<string> reports = new SyncedEvent<string>("dino reports");
    // SDK 0.1.7 routes synced text to guests but drops host-to-guest synced events in its receive handler.
    // The driver timestamps each bolt so a snapshot delivered during join cannot replay an old hit.
    private readonly SyncedString bolts = new SyncedString("crossbow bolt");
    // The monster (DinoDriver.Monster.cs): the host's text of where it is going, what it breathes fire at, what it has
    // burnt lately and how much life it has left; every PC places it and burns the same trees from that.
    private readonly SyncedString monster = new SyncedString("monster orders");
    // Mothra (DinoDriver.Moth.cs): the host's text of where she flies, what she throws her scales at, her life, and whether
    // she is fighting the monster
    private readonly SyncedString moth = new SyncedString("moth orders");

    public static string Orders = "";
    public static int Version;
    public static readonly Queue<string> Reports = new Queue<string>();      // host: reports from every player, its own too
    public static readonly Queue<int> BowsUsed = new Queue<int>();
    public static readonly Queue<string> Bolts = new Queue<string>();
    public static string Monster = "";
    public static int MonsterVersion;
    public static string Moth = "";
    public static int MothVersion;
    static DinoControl live;

    void Awake()
    {
        live = this;
        orders.Changed += OnOrders;
        reports.FiredFromClient += OnReport;
        bolts.Changed += OnBolt;
        monster.Changed += OnMonster;
        moth.Changed += OnMoth;
    }

    void OnDestroy()
    {
        if (live != this) return;
        live = null;
        BowsUsed.Clear();
        Bolts.Clear();
    }

    // The SDK fires On Use on the host after checking that the sender actually holds the item.
    public void UseCrossbow(int bow) { if (PuzzleSDK.IsHost && BowsUsed.Count < 32) BowsUsed.Enqueue(bow); }

    public static void PublishBolt(string text) { if (live != null && PuzzleSDK.IsHost) live.bolts.Set(text); }

    void OnBolt(string text) { if (Bolts.Count < 32) Bolts.Enqueue(text); }

    void OnMonster(string text) { Monster = text ?? ""; MonsterVersion++; }

    void OnMoth(string text) { Moth = text ?? ""; MothVersion++; }

    public static void PublishMoth(string text)
    {
        if (live == null || !PuzzleSDK.IsHost) return;
        live.moth.Set(text);
        Moth = text;
        MothVersion++;
    }

    public static void PublishMonster(string text)
    {
        if (live == null || !PuzzleSDK.IsHost) return;
        live.monster.Set(text);
        Monster = text;
        MonsterVersion++;
    }

    void OnOrders(string text) { Orders = text ?? ""; Version++; }

    void OnReport(PuzzlePlayer player, string text) { if (text != null && Reports.Count < 512) Reports.Enqueue(text); }

    // host: send the orders to everyone
    public static void Publish(string text)
    {
        if (live == null) return;
        live.orders.Set(text);
        Orders = text;
        Version++;
    }

    // any PC: tell the host
    public static void Report(string text)
    {
        if (live == null || text == null) return;
        if (PuzzleSDK.IsHost) { if (Reports.Count < 512) Reports.Enqueue(text); }
        else live.reports.Fire(text);
    }

    public static bool Present => live != null;
}
