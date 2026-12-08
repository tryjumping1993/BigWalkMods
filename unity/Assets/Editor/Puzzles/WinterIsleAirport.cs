// The Winter Isle's airfield (its ground) and the summit's airstrip.
//
// The airfield is by the bridge (the user, 2026-11-29: the planes "should be available near the bridge at an airstrip
// the players can unlock in the currently designed manner (just closer to the beginning of the mod)"): a 190 m strip of
// packed snow on the shelf 120 m south-west of the bridge's landing, running east-north-east, with its apron and hangar
// on the side away from Midnight Finale. The island's build levels its ground (Outside) and keeps trees, rocks and
// puzzles off it; the Airfield pack (AirfieldPuzzle.cs) builds everything on it: the strip's markings and lights, the
// hangar with its doors ("Airport Gates"), the planes. The control tower, with the five plinths that open the hangar, is
// The Tree's (its tower list, first since 2026-11-29), at TowerSpot. Until 2026-11-29 the airport was a 320 m runway on
// the south-east shelf (-870, -1855), with biplanes. This place came from a search of the island's height grid for
// ground that needs little levelling near the landing, clear of puzzle sites, the railway, the mine and the water.
// The summit's airstrip is a timber deck on stilts running out north-west from the summit's crest over the falling
// mountainside: a place to land, with no planes of its own since 2026-11-29.
using System;
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public static class WinterIsleAirport
{
    public static readonly Vector2 Runway = new Vector2(-530f, -870f);
    public const float Heading = 70f;                       // the strip's bearing, degrees from north (+z) towards east (+x)
    public const float RunwayHalfLength = 95f, RunwayHalfWidth = 15f;
    public const float Level = 10.3f;                       // the levelled ground's height (the ground's median there)
    // the apron and the hangar's ground, in the strip's frame: u along it (east-north-east), v across (south-south-east,
    // away from Midnight Finale's site 60 m to the north)
    const float ApronU0 = -50f, ApronU1 = 50f, ApronV0 = 10f, ApronV1 = 68f;
    public const float Blend = 18f;                         // metres over which the levelled ground meets the land
    // the hangar, in the strip's frame: its middle, half its width (along u) and depth (along v); its doors face the strip
    public const float HangarU = -8f, HangarV = 54f, HangarHalfW = 21f, HangarHalfD = 7.5f;

    static Vector2 F => new Vector2(Mathf.Sin(Heading * Mathf.Deg2Rad), Mathf.Cos(Heading * Mathf.Deg2Rad));
    static Vector2 R => new Vector2(F.y, -F.x);
    public static Vector2 At(float u, float v) => Runway + F * u + R * v;
    static void UV(Vector2 p, out float u, out float v) { Vector2 d = p - Runway; u = Vector2.Dot(d, F); v = Vector2.Dot(d, R); }

    // How far outside the airport's levelled ground 'p' is (negative inside)
    public static float Outside(Vector2 p)
    {
        UV(p, out float u, out float v);
        float runway = Mathf.Max(Mathf.Abs(u) - RunwayHalfLength, Mathf.Abs(v) - RunwayHalfWidth);
        float apron = Mathf.Max(Mathf.Max(ApronU0 - u, u - ApronU1), Mathf.Max(ApronV0 - v, v - ApronV1));
        return Mathf.Min(runway, apron);
    }

    // The control tower (The Tree builds it, with its plinths) and the way it faces: across the apron to the strip
    public static Vector2 TowerSpot => At(46f, 56f);      // (east of the hangar, behind the second apron plane)
    public static Vector2 TowerFacing => -R;
    public static Vector2 ApronMiddle => At(0f, 32f);
    public static Vector2 Forward => F;
    public static Vector2 Right => R;

    // ---- the summit's airstrip ----
    public const float StripBearing = 308f, StripFrom = 34f, StripTo = 168f, StripHalf = 10f;
    static Vector2 StripDir => new Vector2(Mathf.Sin(StripBearing * Mathf.Deg2Rad), Mathf.Cos(StripBearing * Mathf.Deg2Rad));
    static Vector2 StripRight => new Vector2(StripDir.y, -StripDir.x);
    public static Vector2 StripAt(float r, float side) => WinterIslePuzzle.Summit + StripDir * r + StripRight * side;
    public static float StripOutside(Vector2 p)
    {
        Vector2 d = p - WinterIslePuzzle.Summit;
        float r = Vector2.Dot(d, StripDir), s = Vector2.Dot(d, StripRight);
        return Mathf.Max(Mathf.Max(StripFrom - r, r - StripTo), Mathf.Abs(s) - StripHalf);
    }

    // ---- building ----
    public static readonly Color Red = new Color(0.72f, 0.1f, 0.08f), Green = new Color(0.12f, 0.36f, 0.2f), Gold = new Color(0.95f, 0.72f, 0.2f);
    public static readonly Color Cream = new Color(0.92f, 0.88f, 0.78f), Dark = new Color(0.16f, 0.16f, 0.18f), Timber = new Color(0.45f, 0.32f, 0.2f);
    public static readonly Color Steel = new Color(0.52f, 0.54f, 0.58f), Blue = new Color(0.16f, 0.26f, 0.5f);

    // Where a plane's two seats are (the seat's top, in the plane's own space: facing +z, wheels on the ground at the
    // origin). A seated player's eyes are about 0.4 m behind the sitting point: nothing of the plane stands there.
    public static readonly Vector3 FrontSeat = new Vector3(0f, 0.86f, 1.35f), BackSeat = new Vector3(0f, 0.96f, 0.05f);
    public static readonly Vector3 PropellerAt = new Vector3(0f, 1.45f, -1.95f);

    // A two-seat pusher (the user, 2026-11-29: "really just a plane with a back propeller; not meant to be realistic,
    // just give it a two-seat compartment design and it just flies"), facing +z with its wheels on the ground at the
    // origin, into 'body' (its propeller, about its own middle, into 'prop'): an open pod with two seats one behind the
    // other, a low straight wing, twin booms to a tailplane and two fins, the engine at the pod's back with the propeller
    // turning between the booms, a nose wheel and two main wheels. 9.8 m long, 11 m across. The cockpit's rim is 1.15 m
    // up, so a player standing beside the pod (eyes about 0.6 m up) can see and click the seats over it.
    public static void AddPusher(MeshBuilder body, MeshBuilder prop, Color hull, Color wings, Color trim)
    {
        const float Floor = 0.55f, Rim = 1.15f;
        // the pod: a floor, two sides, the nose, and the engine's housing behind the back seat
        Kit.AddBox(body, new Vector3(0f, Floor, 0.75f), new Vector3(1.1f, 0.12f, 3.3f), hull);
        foreach (int sx in new[] { -1, 1 })
            Kit.AddBox(body, new Vector3(sx * 0.52f, Floor, 0.75f), new Vector3(0.08f, Rim - Floor, 3.3f), hull);
        Kit.AddBox(body, new Vector3(0f, Floor, 2.75f), new Vector3(1.1f, Rim - Floor + 0.05f, 0.75f), hull);          // the nose's box
        Kit.AddBox(body, new Vector3(0f, Floor + 0.1f, 3.3f), new Vector3(0.75f, 0.5f, 0.4f), trim);                    // its tip
        Kit.AddBox(body, new Vector3(0f, Rim + 0.05f, 2.35f), new Vector3(1.0f, 0.38f, 0.05f), new Color(0.7f, 0.85f, 0.95f));      // a low windscreen
        Kit.AddBox(body, new Vector3(0f, Floor, -1.25f), new Vector3(1.0f, 1.25f, 0.75f), Dark);                       // the engine's housing
        Kit.AddBox(body, new Vector3(0f, PropellerAt.y - 0.12f, -1.72f), new Vector3(0.28f, 0.28f, 0.3f), Dark);       // its shaft
        // two seats (pans only: a back would stand where the seated player's eyes are)
        foreach (Vector3 s in new[] { FrontSeat, BackSeat })
            Kit.AddBox(body, new Vector3(s.x, s.y - 0.12f, s.z), new Vector3(0.62f, 0.12f, 0.58f), trim);
        Kit.AddBox(body, new Vector3(0f, Floor, 0.72f), new Vector3(0.9f, 0.32f, 0.08f), hull * 0.9f);                 // a low step between the seats
        // the wing, low through the pod, with tips in the trim colour; the booms run back from it to the tail
        Kit.AddBox(body, new Vector3(0f, 0.72f, -0.4f), new Vector3(11f, 0.12f, 1.5f), wings);
        foreach (int sx in new[] { -1, 1 })
        {
            Kit.AddBox(body, new Vector3(sx * 5.2f, 0.72f, -0.4f), new Vector3(0.6f, 0.14f, 1.52f), trim);
            Kit.AddBox(body, new Vector3(sx * 1.75f, 0.84f, -3.3f), new Vector3(0.22f, 0.22f, 5.8f), hull);            // a boom
            Kit.AddBox(body, new Vector3(sx * 1.75f, 0.95f, -5.95f), new Vector3(0.08f, 1.15f, 0.9f), trim);           // its fin
            Kit.AddBox(body, new Vector3(sx * 3.2f, 0.4f, -0.25f), new Vector3(0.3f, 0.3f, 1.5f), Dark);               // a missile launcher under the wing (Winter Walk's DinoDriver.Missile.cs)
            Kit.AddBox(body, new Vector3(sx * 3.2f, 0.45f, 0.55f), new Vector3(0.2f, 0.2f, 0.22f), trim);              // the missile's nose in its mouth
            Kit.AddBox(body, new Vector3(sx * 1.0f, 0f, -0.5f), new Vector3(0.18f, 0.5f, 0.5f), Dark);                 // a main wheel
            Kit.AddBox(body, new Vector3(sx * 0.8f, 0.25f, -0.5f), new Vector3(0.06f, 0.5f, 0.06f), Dark);             // its leg
        }
        Kit.AddBox(body, new Vector3(0f, 2.05f, -5.95f), new Vector3(3.72f, 0.1f, 0.9f), wings);                       // the tailplane
        Kit.AddBox(body, new Vector3(0f, 0f, 2.55f), new Vector3(0.14f, 0.44f, 0.44f), Dark);                          // the nose wheel
        Kit.AddBox(body, new Vector3(0f, 0.22f, 2.55f), new Vector3(0.05f, 0.4f, 0.05f), Dark);                        // its leg
        // the propeller: two blades about the origin, turning about z (1.1 m each way: it clears the booms and the snow)
        Kit.AddBox(prop, new Vector3(0f, -1.1f, 0f), new Vector3(0.18f, 2.2f, 0.06f), Timber * 0.8f);
        Kit.AddBox(prop, new Vector3(0f, -0.08f, -0.03f), new Vector3(0.16f, 0.16f, 0.12f), Gold);
    }

    // The island's own part: the summit's airstrip, a timber deck on stilts, level with the crest where it starts (the
    // airfield's strip, hangar and planes are the Airfield pack's)
    public static void Build(PuzzleBuilder b, Vector3 root, Func<Vector2, float> heightAt)
    {
        var glow = new MeshBuilder();
        Material snowy = b.ShaderMaterial("BWM/Snowy", "Snowy"), bare = b.ShaderMaterial("BWM/Snowy", "Bare", m => m.SetFloat("_SnowLine", 2f));
        {
            var deck = new MeshBuilder();
            var deckMarks = new MeshBuilder();
            Vector2 start = StripAt(StripFrom, 0f);
            float deckY = heightAt(start);
            if (float.IsNaN(deckY)) deckY = 575f;
            Vector3 D(float r, float side, float up) { Vector2 w = StripAt(r, side); return new Vector3(w.x - root.x, deckY + up - root.y, w.y - root.z); }
            float yawStrip = StripBearing;
            for (float r = StripFrom; r < StripTo; r += 10f)
            {
                float len = Mathf.Min(10f, StripTo - r);
                Kit.AddBox(deck, D(r + len * 0.5f, 0f, -0.6f), new Vector3(StripHalf * 2f, 0.6f, len + 0.05f), Timber, yawStrip);       // the deck
                foreach (int side in new[] { -1, 1 })
                {
                    Kit.AddBox(deck, D(r + len * 0.5f, side * (StripHalf - 0.15f), 0f), new Vector3(0.3f, 0.35f, len), Timber * 0.8f, yawStrip);      // a kerb
                    Kit.AddGlow(glow, D(r, side * (StripHalf - 0.15f), 0.5f), new Vector3(0.3f, 0.22f, 0.3f), yawStrip, new Color(1f, 0.9f, 0.6f), r * 0.03f);
                }
                Kit.AddBox(deckMarks, D(r + len * 0.5f, 0f, 0.01f), new Vector3(0.7f, 0.03f, len * 0.5f), Cream, yawStrip);      // the centre line
                // a bent of stilts under every other joint, down to the mountainside, braced (one under every joint
                // read as a cage)
                if (Mathf.RoundToInt((r - StripFrom) / 10f) % 2 == 0 && r + len < StripTo - 0.5f) continue;
                foreach (float side in new[] { -StripHalf + 1.2f, 0f, StripHalf - 1.2f })
                {
                    Vector2 w = StripAt(r + len, side);
                    float ground = heightAt(w);
                    if (float.IsNaN(ground)) ground = deckY - 80f;
                    float tall = deckY - 0.6f - ground + 1f;
                    if (tall < 0.6f) continue;
                    Kit.AddBox(deck, new Vector3(w.x - root.x, ground - 1f - root.y, w.y - root.z), new Vector3(0.7f, tall, 0.7f), Timber * 0.9f, yawStrip);
                }
                float lowGround = Mathf.Min(heightAt(StripAt(r + len, -StripHalf)), heightAt(StripAt(r + len, StripHalf)));
                for (float y = deckY - 10f; !float.IsNaN(lowGround) && y > lowGround + 1.5f; y -= 10f)
                    Kit.AddBox(deck, D(r + len, 0f, y - deckY), new Vector3(StripHalf * 2f - 1.2f, 0.25f, 0.25f), Timber * 0.85f, yawStrip + 0f);
            }
            for (int k = 0; k < 8; k++)      // threshold bars at the outer end
                Kit.AddBox(deckMarks, D(StripTo - 6f, -7f + k * 2f, 0.01f), new Vector3(1f, 0.03f, 8f), Cream, yawStrip);
            // (posts drawn here, from the deck: LightString's own start at the pack's root, the sea floor)
            foreach (var (side, h) in new[] { (-StripHalf, 2.4f), (0f, 3.2f), (StripHalf, 2.4f) }) Kit.AddBox(deck, D(StripFrom, side, 0f), new Vector3(0.12f, h + 0.08f, 0.12f), Timber, yawStrip);
            b.MeshPiece("Summit Airstrip", deck.ToMesh(), snowy, true);
            b.MeshPiece("Summit Airstrip Marks", deckMarks.ToMesh(), bare, false);
            Kit.LightString(b, "Summit Airstrip Lights", new List<Vector3> { D(StripFrom, -StripHalf, 2.4f), D(StripFrom, 0f, 3.2f), D(StripFrom, StripHalf, 2.4f) }, 0.3f, 0.45f, false, false, 911);
        }
        b.MeshPiece("Summit Airstrip Lamps", glow.ToMesh(), b.ShaderMaterial("BWM/FairyLight", "Lantern Glow", m => { m.SetFloat("_Twinkle", 0.12f); m.SetFloat("_Glow", 2.2f); m.SetFloat("_Speed", 3.1f); }), false);
        Debug.Log("[BWM] Winter Isle airfield's ground: strip at " + Sdk.F(Runway.x) + ", " + Sdk.F(Runway.y) + " heading " + Heading + ", level " + Sdk.F(Level) + " m (the Airfield pack builds on it); the summit's airstrip has no planes");
    }
}
