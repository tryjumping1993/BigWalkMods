// CrystalShots: the Crystal Cavern's puzzle. Great crystals are shot out in the order the altar shows.
//
// On an empty in the puzzle (b.AddCustomScript(empty, "CrystalShots")). Its parts are found by name under the root:
//   "Target k"       (k from 1 to count) with children "Lit" and "Out": the great crystal glowing, and shot out
//   "Key s"          (s from 1 to need) with children "Gem c" (c from 1 to count: the colour of target c), "Blank"
//                    (shown while the puzzle is not running) and "Done" (a ring, shown once that one is shot out)
//   "Heart Dim" / "Heart Bright"   the cluster over the mound: bright once the puzzle is won
//   "Fizzle"         shown for a moment after a wrong shot
// Wire On Puzzle Start to Begin() and On Puzzle Stop to End().
//
// The host decides: it picks the order (need of the count, no crystal twice), and judges each shot. A shot comes from
// the player's own PC, which knows where that player aimed (Winter Walk's CrystalDriver calls Report): a client's goes
// to the host as a synced event, the host's own is judged at once. The state ("running|order|done|fizzles|won") is a
// synced text every PC shows; so is the last beam ("number k ox oy oz ex ey ez"), which CrystalDriver draws.
// Right crystal: it goes out, the next is wanted. One already out: nothing. Any other: all relight, the row starts
// again (no clock, nothing else lost). All of the row out: the puzzle is won.
//
// This runs inside the game (IL2CPP): keep to Transform, GetChild, the generic GetComponent and plain C#.
using System.Collections.Generic;
using System.Globalization;
using BigPuzzleSDK;
using UnityEngine;

public class CrystalShots : MonoBehaviour
{
    [SerializeField] private int count = 7;
    [SerializeField] private int need = 5;

    private readonly SyncedString state = new SyncedString("crystal state");
    private readonly SyncedString beam = new SyncedString("crystal beam");
    private readonly SyncedEvent<string> shots = new SyncedEvent<string>("crystal shots");

    // for Winter Walk's CrystalDriver (another assembly: it reaches these by reflection)
    public static string Beam = "";
    public static int BeamVersion;
    public static string State = "";
    static CrystalShots live;
    public static bool Present => live != null;

    private PuzzleSDK sdk;
    private bool found, warned;
    private Transform[] lit, gone, blank, done;
    private Transform[,] gems;
    private Transform heartDim, heartBright, fizzle;
    // the host's own copy of the state
    private bool running, won;
    private int[] order = new int[0];
    private int reached, fizzles, beams;
    private int shownFizzles = -1;
    private float fizzleUntil;

    void Awake()
    {
        live = this;
        state.Changed += Show;
        beam.Changed += OnBeam;
        shots.FiredFromClient += OnShot;
    }

    void OnDestroy() { if (live == this) live = null; }

    // Wired to On Puzzle Start: a new order, nothing shot yet
    public void Begin()
    {
        if (!PuzzleSDK.IsHost || !Resolve()) return;
        var pool = new List<int>();
        for (int k = 1; k <= count; k++) pool.Add(k);
        var random = new System.Random(unchecked((int)System.DateTime.Now.Ticks));
        order = new int[Mathf.Min(need, count)];
        for (int s = 0; s < order.Length; s++)
        {
            int pick = random.Next(pool.Count);
            order[s] = pool[pick];
            pool.RemoveAt(pick);
        }
        running = true; won = false; reached = 0;
        Debug.Log("[CrystalShots] " + name + ": the order is " + Join(order));
        Publish();
    }

    // Wired to On Puzzle Stop (it also fires when the puzzle spawns): every great crystal lit again, the altar blank
    public void End()
    {
        if (!PuzzleSDK.IsHost || !Resolve()) return;
        running = false; reached = 0;
        if (sdk != null && sdk.IsWon) won = true;
        Publish();
    }

    // Any PC: its own player shot. text is "k ox oy oz ex ey ez" (k = 0: nothing hit), in world metres
    public static void Report(string text)
    {
        if (live == null || text == null) return;
        if (PuzzleSDK.IsHost) live.Judge(text);
        else live.shots.Fire(text);
    }

    void OnShot(PuzzlePlayer player, string text) { if (text != null) Judge(text); }

    // host
    void Judge(string text)
    {
        if (!Resolve()) return;
        string[] parts = text.Split(' ');
        int k;
        if (parts.Length < 7 || !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out k)) return;
        beams++;
        string line = beams.ToString(CultureInfo.InvariantCulture) + " " + text;
        beam.Set(line);
        OnBeam(line);
        if (!running || won || k < 1 || k > count) return;
        if (sdk != null && !sdk.IsRunning) return;      // (won before: it can be played again; the SDK's Win() then does nothing)
        if (reached < order.Length && k == order[reached])
        {
            reached++;
            Debug.Log("[CrystalShots] " + name + ": crystal " + k + " shot out, " + reached + " of " + order.Length);
            if (reached == order.Length) { won = true; Publish(); sdk.Win(); return; }
            Publish();
            return;
        }
        for (int s = 0; s < reached; s++) if (order[s] == k) return;      // out already: nothing
        fizzles++; reached = 0;
        Debug.Log("[CrystalShots] " + name + ": crystal " + k + " was not the one wanted: all relit");
        Publish();
    }

    void Publish()
    {
        string text = (running ? "1" : "0") + "|" + Join(order) + "|" + reached.ToString(CultureInfo.InvariantCulture) + "|" + fizzles.ToString(CultureInfo.InvariantCulture) + "|" + (won ? "1" : "0");
        state.Set(text);
        Show(text);
    }

    static string Join(int[] values)
    {
        string s = "";
        for (int i = 0; i < values.Length; i++) s += (i > 0 ? "," : "") + values[i].ToString(CultureInfo.InvariantCulture);
        return s;
    }

    void OnBeam(string text) { Beam = text ?? ""; BeamVersion++; }

    // every PC: what the state looks like
    void Show(string text)
    {
        State = text ?? "";
        if (!Resolve() || text == null) return;
        string[] parts = text.Split('|');
        if (parts.Length < 5) return;
        bool on = parts[0] == "1", isWon = parts[4] == "1";
        var row = new List<int>();
        foreach (string word in parts[1].Split(','))
        {
            int v;
            if (int.TryParse(word, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) row.Add(v);
        }
        int got, misses;
        int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out got);
        int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out misses);
        for (int k = 1; k <= count; k++)
        {
            bool isOut = false;
            if (on && !isWon) for (int s = 0; s < got && s < row.Count; s++) if (row[s] == k) isOut = true;
            Set(lit[k - 1], !isOut);
            Set(gone[k - 1], isOut);
        }
        for (int s = 0; s < need; s++)
        {
            int colour = on && s < row.Count ? row[s] : 0;
            for (int c = 1; c <= count; c++) Set(gems[s, c - 1], c == colour);
            Set(blank[s], colour == 0);
            Set(done[s], (on && s < got) || (isWon && colour != 0));
        }
        Set(heartDim, !isWon);
        Set(heartBright, isWon);
        if (shownFizzles >= 0 && misses > shownFizzles) { fizzleUntil = Time.unscaledTime + 1.4f; Set(fizzle, true); }
        shownFizzles = misses;
    }

    void Update()
    {
        if (fizzleUntil > 0f && Time.unscaledTime >= fizzleUntil) { fizzleUntil = 0f; Set(fizzle, false); }
    }

    static void Set(Transform t, bool on)
    {
        if (t != null && t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
    }

    bool Resolve()
    {
        if (found) return true;
        if (sdk == null) sdk = PuzzleSDK.Of(transform);
        if (sdk == null)
        {
            if (!warned) { warned = true; Debug.LogWarning("[CrystalShots] " + name + ": no puzzle found above this object yet"); }
            return false;
        }
        if (count < 1) count = 1;
        if (count > 12) count = 12;
        if (need < 1) need = 1;
        if (need > count) need = count;
        lit = new Transform[count]; gone = new Transform[count];
        blank = new Transform[need]; done = new Transform[need];
        gems = new Transform[need, count];
        int targets = 0, slots = 0;
        List<Transform> all = BwmFind.All(sdk.transform);
        for (int i = 0; i < all.Count; i++)
        {
            Transform t = all[i];
            string n = t.name;
            int k;
            if (n.StartsWith("Target ") && int.TryParse(n.Substring(7), NumberStyles.Integer, CultureInfo.InvariantCulture, out k) && k >= 1 && k <= count)
            {
                lit[k - 1] = Child(t, "Lit"); gone[k - 1] = Child(t, "Out");
                if (lit[k - 1] != null && gone[k - 1] != null) targets++;
            }
            else if (n.StartsWith("Key ") && int.TryParse(n.Substring(4), NumberStyles.Integer, CultureInfo.InvariantCulture, out k) && k >= 1 && k <= need)
            {
                blank[k - 1] = Child(t, "Blank"); done[k - 1] = Child(t, "Done");
                for (int c = 1; c <= count; c++) gems[k - 1, c - 1] = Child(t, "Gem " + c.ToString(CultureInfo.InvariantCulture));
                slots++;
            }
            else if (n == "Heart Dim") heartDim = t;
            else if (n == "Heart Bright") heartBright = t;
            else if (n == "Fizzle") fizzle = t;
        }
        found = true;
        Debug.Log("[CrystalShots] " + name + ": " + targets + " of " + count + " great crystals, " + slots + " of " + need + " sockets on the altar");
        return true;
    }

    static Transform Child(Transform t, string name)
    {
        int n = t.childCount;
        for (int i = 0; i < n; i++)
        {
            Transform c = t.GetChild(i);
            if (c.name == name) return c;
        }
        return null;
    }
}
