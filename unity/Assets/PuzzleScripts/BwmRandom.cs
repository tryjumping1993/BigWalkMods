// The puzzles' own random numbers (2026-12-10; the user: "all random effects are reseeded whenever a host starts a new
// session"). The puzzle scripts deal from this rather than UnityEngine.Random, whose seed is the game's to set: seeded
// afresh each time the game starts, from the clock and a GUID, whatever the game does with Unity's. Only the host deals.
// Plain C# (IL2CPP): System.Random is in every build.
public static class BwmRandom
{
    static System.Random random;

    static System.Random R
    {
        get
        {
            if (random == null) random = new System.Random(unchecked(System.Guid.NewGuid().GetHashCode() ^ System.Environment.TickCount));
            return random;
        }
    }

    // a whole number from min up to but not including max (as UnityEngine.Random.Range does for ints)
    public static int Range(int min, int max) => max <= min ? min : R.Next(min, max);
}
