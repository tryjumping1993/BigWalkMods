// PlaneControl: where every plane of the Airfield pack is, the same on every PC.
//
// On an empty in the Airfield pack (b.AddCustomScript(empty, "PlaneControl")). Winter Walk's PlaneDriver flies the
// planes; this only carries their poses between PCs (PlaneDriver reaches it by reflection: another assembly).
// The pilot's PC flies its plane and reports its pose about ten times a second ("k x y z yaw pitch bank speed"): the
// host's own report goes straight into Inbox, a client's goes to the host as a synced event. The host keeps the table of
// every plane (its pilots' reports, and the planes nobody flies, which it brings down and puts back on their stands)
// and publishes it as a synced text ("k x y z yaw pitch bank speed;..."), which every other PC moves its planes from.
// The 2026-11-24 planes were each PC's own business: other players saw nobody flying (the user, 2026-11-29).
//
// This runs inside the game (IL2CPP): plain C# and the SDK's synced values only.
using System.Collections.Generic;
using BigPuzzleSDK;
using UnityEngine;

public class PlaneControl : MonoBehaviour
{
    private readonly SyncedString poses = new SyncedString("plane poses");
    private readonly SyncedEvent<string> reports = new SyncedEvent<string>("plane reports");

    // for Winter Walk's PlaneDriver
    public static string Poses = "";
    public static int PosesVersion;
    public static readonly List<string> Inbox = new List<string>();      // host: pilots' reports not yet taken
    static PlaneControl live;
    public static bool Present { get { return live != null; } }
    public static bool Host { get { return PuzzleSDK.IsHost; } }

    void Awake()
    {
        live = this;
        poses.Changed += OnPoses;
        reports.FiredFromClient += OnReport;
    }

    void OnDestroy() { if (live == this) live = null; }

    // Any PC: its pilot's plane is here
    public static void Report(string text)
    {
        if (live == null || text == null) return;
        if (PuzzleSDK.IsHost) { if (Inbox.Count < 100) Inbox.Add(text); }
        else live.reports.Fire(text);
    }

    void OnReport(PuzzlePlayer player, string text) { if (text != null && Inbox.Count < 100) Inbox.Add(text); }

    // Host: every plane's pose
    public static void Publish(string text)
    {
        if (live == null || !PuzzleSDK.IsHost || text == null) return;
        live.poses.Set(text);
    }

    void OnPoses(string text) { Poses = text ?? ""; PosesVersion++; }
}
