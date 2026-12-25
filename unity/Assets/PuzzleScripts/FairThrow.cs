// FairThrow: stands between a basket's sensor and the Tally, and passes a hit on only if the ball in the basket was let go from the place
// throws are made from (Summit Shot: the pen). Since its gallery has a door anybody can walk through (2026-12-17), a ball could otherwise be
// picked up in there and dropped in.
//
// On an empty in the puzzle (b.AddCustomScript(empty, "FairThrow"), fields set with Sdk.Set):
//   itemPrefix     the balls: Custom Items under the puzzle's root whose object's name starts with this
//   basketPrefix   basket k is the object named basketPrefix + k (k from 1)
//   from           an empty whose own box (its scale: x across, y up, z forward, about its middle) is where a throw must be let go
//   tally          the object with the Tally or CallShot script
// Wire each basket's onItemEntered to Hit(k). Only the host acts. An item's place is read from the SDK mod's own PuzzleItem (its private
// 'prop'), by reflection, as ItemReturn does; if that fails every hit counts. Runs inside the game (IL2CPP): plain C# and Transform only.
using System;
using System.Collections.Generic;
using System.Reflection;
using BigPuzzleSDK;
using UnityEngine;

public class FairThrow : MonoBehaviour
{
    [SerializeField] private string itemPrefix = "Snowball ";
    [SerializeField] private string basketPrefix = "Basket ";
    [SerializeField] private Transform from;
    [SerializeField] private Transform tally;

    private PuzzleSDK sdk;
    private Tally counts;
    private CallShot called;
    private readonly List<PuzzleItem> items = new List<PuzzleItem>();
    private readonly Dictionary<string, Transform> baskets = new Dictionary<string, Transform>();
    private bool[] fair;          // was it let go in the box?
    private bool found, broken;
    private static FieldInfo propField;

    void Update()
    {
        if (!PuzzleSDK.IsHost || broken || !Resolve()) return;
        for (int i = 0; i < items.Count; i++)
        {
            Vector3 at;
            if (items[i] == null || !items[i].IsHeld || !Place(items[i], out at)) continue;
            Vector3 p = from.InverseTransformPoint(at);
            fair[i] = p.x > -0.5f && p.x < 0.5f && p.y > -0.5f && p.y < 0.5f && p.z > -0.5f && p.z < 0.5f;
        }
    }

    // Wired to basket k's onItemEntered
    public void Hit(int k)
    {
        if (!PuzzleSDK.IsHost) return;
        if (!Resolve()) return;
        Transform basket;
        if (!broken && baskets.TryGetValue(basketPrefix + k, out basket) && basket != null)
        {
            int nearest = -1; float best = 1.5f * 1.5f;
            for (int i = 0; i < items.Count; i++)
            {
                Vector3 at;
                if (items[i] == null || !Place(items[i], out at)) continue;
                float d = (at - basket.position).sqrMagnitude;
                if (d < best) { best = d; nearest = i; }
            }
            if (nearest >= 0 && (items[nearest].IsHeld || !fair[nearest])) { Debug.Log("[FairThrow] " + name + ": a ball in basket " + k + " that was not thrown from the pen"); return; }
        }
        if (counts != null) counts.Hit(k);
        if (called != null) called.Hit(k);
    }

    bool Place(PuzzleItem item, out Vector3 at)
    {
        at = Vector3.zero;
        try
        {
            Component prop = propField.GetValue(item) as Component;
            if (prop == null) return false;
            at = prop.transform.position;
            return true;
        }
        catch (Exception) { return false; }
    }

    bool Resolve()
    {
        if (found) return true;
        if (sdk == null) sdk = PuzzleSDK.Of(transform);
        if (sdk == null || from == null || tally == null) return false;
        counts = tally.GetComponent<Tally>();
        called = tally.GetComponent<CallShot>();
        propField = typeof(PuzzleItem).GetField("prop", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (propField == null) { broken = true; Debug.LogWarning("[FairThrow] " + name + ": the SDK's PuzzleItem has no 'prop': every hit counts"); }
        List<Transform> all = BwmFind.All(sdk.transform);
        for (int i = 0; i < all.Count; i++)
        {
            Transform t = all[i];
            if (t.name.StartsWith(itemPrefix)) { PuzzleItem item = t.GetComponent<PuzzleItem>(); if (item != null) items.Add(item); }
            if (t.name.StartsWith(basketPrefix) && !baskets.ContainsKey(t.name)) baskets[t.name] = t;
        }
        fair = new bool[items.Count];
        found = true;
        Debug.Log("[FairThrow] " + name + ": " + items.Count + " balls, tally " + (counts != null || called != null ? "found" : "MISSING"));
        return true;
    }
}
