// The Winter Isle's night sky: the dome that BWM/Aurora draws a clear night's aurora, bright star and shooting stars on
// (2026-12-21, the final review of the lights; the user: "improve them as much as you think they can be", "much more
// striking").
//
// The island's nights are overcast and black beyond its lamps. In the dead of some nights the cloud parts for a few minutes
// (Winter Walk's NightSky.cs decides when, on the shared clock, so everyone in a walk sees the same sky), and curtains of
// green and violet light stand over the mountain that is strung like a Christmas tree.
//
// What the pack carries is only this: the upper half of a ball of directions, a point every 5.6 degrees round and 4.7 up,
// from a little under the horizon to straight overhead. The shader sets it about the camera at the far plane, so every
// solid thing hides it and nothing of the game's own sky system is touched; while nothing shows it collapses every point and
// costs nothing. The island's build calls Build once (WinterIslePuzzle.Build, after the lights).
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public static class NightSkyDome
{
    const int Around = 64, Up = 20;

    // 'middle' and 'size': the box, in the pack's root's own frame, within which a camera is to see the sky (the island and
    // some way out and up: the shader draws it about the camera wherever that is, so the mesh's own extent says nothing)
    public static void Build(PuzzleBuilder b, Vector3 middle, Vector3 size)
    {
        var ways = new List<Vector3>();
        var tris = new List<int>();
        for (int j = 0; j <= Up; j++)
            for (int i = 0; i <= Around; i++)
            {
                float el = Mathf.Lerp(-0.06f, Mathf.PI * 0.5f, (float)j / Up), az = 2f * Mathf.PI * i / Around;
                ways.Add(new Vector3(Mathf.Cos(el) * Mathf.Cos(az), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Sin(az)));
            }
        for (int j = 0; j < Up; j++)
            for (int i = 0; i < Around; i++)
            {
                int a = j * (Around + 1) + i, c = a + Around + 1;
                tris.AddRange(new[] { a, c, a + 1, a + 1, c, c + 1 });
            }
        var dome = new Mesh { name = "Night Sky" };
        dome.SetVertices(ways);
        dome.SetTriangles(tris, 0);
        dome.bounds = new Bounds(middle, size);      // (never culled while the camera is about the island)
        Piece sky = b.MeshPiece("Night Sky", dome, b.ShaderMaterial("BWM/Aurora", "Aurora"), false);
        MeshRenderer renderer = sky.Go.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Debug.Log("[BWM] Winter Isle night sky: a dome of " + ways.Count + " directions for the clear nights' aurora (BWM/Aurora; Winter Walk's NightSky says when)");
    }
}
