// DoorButton: a Door (mode Control With Functions Only) that any of its buttons opens and shuts, whether the puzzle runs or not.
// (Summit Shot's gallery; the user, 2026-12-17: "Make it so a player can just enter a regular puzzle door with a button".)
//
// On an empty in the puzzle (b.AddCustomScript(empty, "DoorButton")), 'door' the name of the object carrying the PuzzleDoor. Wire each
// button's onPressed to Press(). Only the host decides; the door is the SDK's own and moves on every PC by itself.
using System.Collections.Generic;
using BigPuzzleSDK;
using UnityEngine;

public class DoorButton : MonoBehaviour
{
    [SerializeField] private string door = "Door";
    private PuzzleDoor found;

    public void Press()
    {
        if (!PuzzleSDK.IsHost) return;
        if (found == null)
        {
            PuzzleSDK sdk = PuzzleSDK.Of(transform);
            if (sdk == null) return;
            List<Transform> all = BwmFind.All(sdk.transform);
            for (int i = 0; i < all.Count && found == null; i++) if (all[i].name == door) found = all[i].GetComponent<PuzzleDoor>();
            if (found == null) { Debug.LogWarning("[DoorButton] " + name + ": no door '" + door + "'"); return; }
        }
        bool open = !found.IsOpen;
        if (open) found.Open(); else found.Close();
        Debug.Log("[DoorButton] " + name + ": '" + door + "' " + (open ? "opens" : "shuts"));
    }
}
