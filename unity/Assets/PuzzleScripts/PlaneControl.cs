// PlaneControl: where every plane of the Airfield pack is, the same on every PC.
//
// On an empty in the Airfield pack (b.AddCustomScript(empty, "PlaneControl")). Winter Walk's PlaneDriver flies the
// planes; this only carries their poses between PCs (PlaneDriver reaches it by reflection: another assembly).
// A guest pilot reports position, rotation and velocity about ten times a second. The host publishes the table for
// every plane, including its own and any plane it is landing after the pilot leaves.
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
    public static readonly List<(PuzzleSeat seat, string pose)> Inbox = new List<(PuzzleSeat, string)>();
    static PlaneControl live;
    public static bool Present { get { return live != null; } }
    public static bool Host { get { return PuzzleSDK.IsHost; } }

    void Awake()
    {
        live = this;
        poses.Changed += OnPoses;
        reports.FiredFromClient += OnReport;
    }

    void OnDestroy()
    {
        if (live != this) return;
        live = null;
        Poses = "";
        PosesVersion++;
        Inbox.Clear();
    }

    // Guest: report the pose of the plane they are flying.
    public static void Report(string text)
    {
        if (live != null && !PuzzleSDK.IsHost && text != null) live.reports.Fire(text);
    }

    void OnReport(PuzzlePlayer player, string text)
    {
        PuzzleSeat seat = player?.seat;
        if (seat != null && text != null && Inbox.Count < 100) Inbox.Add((seat, text));
    }

    // Host: every plane's pose
    public static void Publish(string text)
    {
        if (live == null || !PuzzleSDK.IsHost || text == null) return;
        live.poses.Set(text);
    }

    void OnPoses(string text) { Poses = text ?? ""; PosesVersion++; }
}
