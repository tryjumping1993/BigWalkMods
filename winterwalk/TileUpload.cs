// Winter Walk: a window kept in memory and its texture on the graphics card, sent in square tiles (2026-12-13).
//
// Only the tiles that changed are sent, nearest the camera first, at most a budget a frame. Each goes through a small
// texture of its own and is copied into the big one there (Graphics.CopyTexture of a region, which the game's build has:
// tried that day). The snow's tracks used to send their whole window (1 MB, 0.56 ms) at most ten times a second, so a
// track showed up to a tenth of a second after it was pressed; a tile is a few KB and goes the same frame.
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace WinterWalk
{
    sealed class TileUpload
    {
        readonly Texture2D target;
        readonly Array source;              // byte[] or ushort[]: the window, row by row (z), wrapped as its owner wraps it
        readonly int side, tile, shift, perSide, bytes, tileBytes;
        readonly bool[] dirty;
        int dirtyCount;
        readonly Texture2D staging;
        readonly byte[] buffer;
        GCHandle bufferPin, sourcePin;
        bool regions = true;                // false once a region's copy has failed here: whole sends from then on
        public int Sent, Wholes;
        public float Ms;                    // the last frame's sending, in milliseconds
        public string Problem = "";

        public TileUpload(Texture2D target, Array source, int side, int tileShift, int bytesPerTexel, TextureFormat format)
        {
            this.target = target; this.source = source; this.side = side; shift = tileShift; tile = 1 << tileShift;
            perSide = side / tile; bytes = bytesPerTexel; tileBytes = tile * tile * bytes;
            dirty = new bool[perSide * perSide];
            buffer = new byte[tileBytes];
            staging = new Texture2D(tile, tile, format, false, true);
            staging.name = target.name + " (a tile)";
            staging.hideFlags = HideFlags.HideAndDontSave;
            staging.filterMode = FilterMode.Point;
        }

        public bool Pending => dirtyCount > 0;

        // A texel of the window changed (its place in the window, 0 .. side - 1)
        public void Mark(int wx, int wz)
        {
            int k = ((wz >> shift) * perSide) + (wx >> shift);
            if (!dirty[k]) { dirty[k] = true; dirtyCount++; }
        }

        // Everything in a rectangle of world texels changed (the window wraps: world texel g is at g & (side - 1))
        public void MarkWorld(int gx0, int gz0, int gx1, int gz1)      // (upper bounds exclusive)
        {
            if (gx1 <= gx0 || gz1 <= gz0) return;
            int tx0 = gx0 >> shift, tx1 = (gx1 - 1) >> shift, tz0 = gz0 >> shift, tz1 = (gz1 - 1) >> shift;
            if (tx1 - tx0 >= perSide) { tx0 = 0; tx1 = perSide - 1; }
            if (tz1 - tz0 >= perSide) { tz0 = 0; tz1 = perSide - 1; }
            for (int tz = tz0; tz <= tz1; tz++)
                for (int tx = tx0; tx <= tx1; tx++)
                {
                    int k = ((tz & (perSide - 1)) * perSide) + (tx & (perSide - 1));
                    if (!dirty[k]) { dirty[k] = true; dirtyCount++; }
                }
        }

        public void MarkAll() { for (int k = 0; k < dirty.Length; k++) dirty[k] = true; dirtyCount = dirty.Length; }

        // Sends up to 'budget' changed tiles, those nearest the camera's place in the window first; all at once when most
        // of the window has changed (a new place)
        public void Send(int budget, int camWx, int camWz)
        {
            if (dirtyCount == 0) { Ms = 0f; return; }
            float t0 = Time.realtimeSinceStartup;
            if (!regions || dirtyCount > dirty.Length / 2) Whole();
            else
            {
                int ctx = camWx >> shift, ctz = camWz >> shift, half = perSide / 2;
                for (int n = 0; n < budget && dirtyCount > 0; n++)
                {
                    int best = -1, bestD = int.MaxValue;
                    for (int k = 0; k < dirty.Length; k++)
                    {
                        if (!dirty[k]) continue;
                        int dx = (k % perSide) - ctx, dz = (k / perSide) - ctz;
                        if (dx > half) dx -= perSide; else if (dx < -half) dx += perSide;      // (the window wraps)
                        if (dz > half) dz -= perSide; else if (dz < -half) dz += perSide;
                        int d = dx * dx + dz * dz;
                        if (d < bestD) { bestD = d; best = k; }
                    }
                    if (best < 0) break;
                    if (!SendTile(best)) { Whole(); break; }
                }
            }
            Ms = (Time.realtimeSinceStartup - t0) * 1000f;
        }

        bool SendTile(int k)
        {
            int tx = k % perSide, tz = k / perSide;
            int rowBytes = tile * bytes;
            for (int r = 0; r < tile; r++)
                Buffer.BlockCopy(source, ((tz * tile + r) * side + tx * tile) * bytes, buffer, r * rowBytes, rowBytes);
            try
            {
                if (!bufferPin.IsAllocated) bufferPin = GCHandle.Alloc(buffer, GCHandleType.Pinned);
                staging.LoadRawTextureData(bufferPin.AddrOfPinnedObject(), tileBytes);
                staging.Apply(false, false);
                Graphics.CopyTexture(staging, 0, 0, 0, 0, tile, tile, target, 0, 0, tx * tile, tz * tile);
            }
            catch (Exception e)
            {
                regions = false;
                Problem = "copying a tile failed (" + e.GetType().Name + ": " + e.Message + "): the whole window is sent instead";
                Plugin.L.LogWarning("Winter Walk: " + target.name + ": " + Problem);
                return false;
            }
            dirty[k] = false; dirtyCount--;
            Sent++;
            return true;
        }

        void Whole()
        {
            if (!sourcePin.IsAllocated) sourcePin = GCHandle.Alloc(source, GCHandleType.Pinned);
            target.LoadRawTextureData(sourcePin.AddrOfPinnedObject(), side * side * bytes);
            target.Apply(false, false);
            for (int k = 0; k < dirty.Length; k++) dirty[k] = false;
            dirtyCount = 0;
            Wholes++;
        }
    }
}
