// The ice island's puzzles' link between the host and the players (one on each of the packs BlackIce, FrozenFreight and SnowballDrop,
// told apart by 'kind'). Winter Walk's IcePuzzles.*.cs does the work; this only carries its messages through the SDK's synced
// variables, says whether the puzzle is running, and wins it:
//  - the host's word, one line, which every PC reads (late joiners get the latest);
//  - what a player's PC asks of the host. Client to host only: the SDK drops events from the host to guests.
// Winter Walk reaches the statics by reflection (another assembly). This runs inside the game (IL2CPP): plain C# only.
using System.Collections.Generic;
using BigPuzzleSDK;
using UnityEngine;

public class IceControl : MonoBehaviour
{
    [SerializeField] private string kind = "";
    private readonly SyncedString state = new SyncedString("ice puzzle");
    private readonly SyncedEvent<string> asks = new SyncedEvent<string>("ice puzzle asks");

    static readonly Dictionary<string, IceControl> live = new Dictionary<string, IceControl>();
    static readonly Queue<string> asked = new Queue<string>();      // host: "kind|what was asked", everyone's, its own too
    private PuzzleSDK sdk;

    void Awake()
    {
        live[kind] = this;
        asks.FiredFromClient += OnAsk;
    }
    void OnDestroy() { IceControl c; if (live.TryGetValue(kind, out c) && c == this) live.Remove(kind); }
    void OnAsk(PuzzlePlayer player, string text) { if (text != null && asked.Count < 256) asked.Enqueue(kind + "|" + text); }

    // wired to an SDK button's event in the pack (it fires on the host): the press goes the way a player's ask goes
    public void Press(int which) { if (PuzzleSDK.IsHost && asked.Count < 256) asked.Enqueue(kind + "|press " + which); }

    static IceControl Of(string k) { IceControl c; return live.TryGetValue(k, out c) && c != null ? c : null; }
    PuzzleSDK Puzzle() { if (sdk == null) sdk = PuzzleSDK.Of(transform); return sdk; }

    public static bool Present(string k) => Of(k) != null;
    public static string State(string k) { IceControl c = Of(k); return c != null ? c.state.Value ?? "" : ""; }
    public static bool Running(string k) { IceControl c = Of(k); PuzzleSDK p = c != null ? c.Puzzle() : null; return p != null && p.IsRunning; }
    public static bool Won(string k) { IceControl c = Of(k); PuzzleSDK p = c != null ? c.Puzzle() : null; return p != null && p.IsWon; }
    public static Transform Root(string k) { IceControl c = Of(k); PuzzleSDK p = c != null ? c.Puzzle() : null; return p != null ? p.transform : null; }
    public static string NextAsk() => asked.Count > 0 ? asked.Dequeue() : null;

    // host
    public static void Publish(string k, string text) { IceControl c = Of(k); if (c != null && PuzzleSDK.IsHost) c.state.Set(text ?? ""); }
    public static void Win(string k) { IceControl c = Of(k); PuzzleSDK p = c != null ? c.Puzzle() : null; if (p != null && PuzzleSDK.IsHost) p.Win(); }
    // any PC
    public static void Ask(string k, string text)
    {
        IceControl c = Of(k);
        if (c == null || text == null) return;
        if (PuzzleSDK.IsHost) { if (asked.Count < 256) asked.Enqueue(k + "|" + text); }
        else c.asks.Fire(text);
    }
}
