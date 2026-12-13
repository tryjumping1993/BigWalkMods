// Winter Walk: the snow's tracks kept with the host's save and handed to the other players (docs/winter-isle-snow-plan.md,
// stage 3).
//
// The host's record is the one that counts. It is saved beside the game's save, one file per save (user_data/WinterWalk/
// snow-<save>.bwsnow): the snowpack's bands, the weather's clock (so a storm resumes where it was) and every 2 m block
// that has been pressed, each deflated, with the fingerprint of the ground under it (a block whose ground the island's
// build has changed is dropped, the rest kept). A checkpoint every CheckpointEvery seconds, when the game saves and when
// the walk ends: the blocks changed since the last are copied on the main thread, deflated and written on a worker,
// through a temporary file swapped in for the last one (which is kept as .prev, read when the newest will not read).
//
// A friend's PC records what it sees itself, as before, and is handed the rest. It says hello on our own network message,
// only when the host's lobby says it has the snow's protocol ("bcwsnow", JoinVersion): the game drops a player who is
// sent a message it has no handler for, and a host likewise. The host then sends it the snowpack every ClimateEvery
// seconds, and every block, nearest to that friend first: those that existed when it said hello and every block changed
// since, at most ChunkBytes a message and CatchUpBytesPerSecond, held while the puzzles' state is being sent again for a
// join (JoinFlood) and for HoldAfterHello. A block from the host replaces the friend's copy, and the friend then presses
// again what it pressed itself in the ReplayOverlap seconds before the host's copy was taken (a press is a texel's
// minimum, so twice is once: a stroke made during the transfer is in it exactly once). When nothing is left to send, the
// host sends a checksum of all its blocks, which the friend compares with its own and logs.
//
// Tests (the companion): get?path=WinterWalk.SnowTrails.SyncState ; set ...TestCheckpoint=true (write now) ;
// set ...TestPeer=true (the host streams to itself through Mirror's local connection, into a copy, and compares the copy
// with its own blocks when caught up: get ...RoundTrip) ; set ...TestPeerStay=true first and the copy stays, gets each
// block a walk changes once it settles (SettleSeconds, MostHold) and is compared again after: tools/snow/synctest.py.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Mirror;
using UnityEngine;

namespace WinterWalk
{
    public partial class SnowTrails
    {
        public const int Protocol = 1;                    // the snow's network protocol (the lobby says it: JoinVersion)
        const ushort MessageId = 0xB5A1;                  // our network message (the SDK's is 0xB15D; checked for clashes)
        const byte KindHello = 1, KindClimate = 2, KindBlocks = 3, KindSum = 4;
        const int SaveVersion = 1;
        public static int ChunkBytes = 4096;              // the most in one message
        public static int CatchUpBytesPerSecond = 32768;  // to each friend
        public static float CheckpointEvery = 30f;
        public static float ClimateEvery = 5f;
        public static float HoldAfterHello = 3f;
        public static float ReplayOverlap = 2f;
        // A block that changes goes to friends once nobody has changed it for SettleSeconds, or MostHold after its first
        // change if it keeps changing (0: at once, as until 2026-11-30, when a walked block was sent again on every
        // step: a friend received 104,818 blocks for 3,459 in a 55 minute walk). Joiners still get every block at once.
        public static float SettleSeconds = 3f;
        public static float MostHold = 20f;
        public static bool TestPeerStay;                  // for tests: the host's test copy stays after catching up, so a walk's sending can be counted
        public static int ChangedCalls, Settled;
        public static int ChangedDistinct => changedSince.Count;
        static readonly HashSet<long> changedSince = new HashSet<long>();
        public static string SyncState = "no walk";
        public static string SaveState = "nothing saved";
        public static string RoundTrip = "";
        public static bool TestCheckpoint, TestPeer;
        public static long BytesSent, BytesReceived;
        public static int BlocksSent, BlocksReceived, Peers;

        string session;                                   // "host <save>", "client", or null between walks
        string uid;                                       // the host's save
        float sessionStart, nextHandlers, nextCheckpoint;
        static volatile bool gameSaved;                   // the game saved (its own hook): checkpoint on the next frame
        static string deletedUid;                         // the game deleted this save
        readonly HashSet<long> saveDirty = new HashSet<long>();
        readonly Dictionary<long, float> lastChange = new Dictionary<long, float>(), firstChange = new Dictionary<long, float>();
        readonly List<long> settledKeys = new List<long>();
        float nextSettle;
        bool sumDue;
        SaveFile saveFile;                                // the current save's blocks as written (owned by the worker once made)

        // ---- the walk ----

        static string CurrentUid()
        {
            try
            {
                SaveManager manager = SaveManager.instance;
                SaveData data = manager != null ? manager.currentData : null;
                string u = data != null ? data.filenameUid : null;
                if (string.IsNullOrEmpty(u)) return null;
                foreach (char ch in Path.GetInvalidFileNameChars()) u = u.Replace(ch, '_');
                return u;
            }
            catch (Exception) { return null; }
        }

        bool Hosting => session != null && session.StartsWith("host ", StringComparison.Ordinal);

        // Once a frame, before anything is recorded: which walk this is, and its business
        void Session()
        {
            using var diag = Diag.Time("snow sync");
            if (sceneGeneration != WalkRuntime.Generation)
            {
                sceneGeneration = WalkRuntime.Generation;
                snowCollider.Clear();
            }
            string now = null, u = null;
            try
            {
                if (NetworkServer.active) { u = CurrentUid(); if (u != null) now = "host " + u; }
                else if (NetworkClient.active && NetworkClient.isConnected) now = "client";
            }
            catch (Exception) { }
            if (now != session)
            {
                // another walk (or none): the last one's snow saved and forgotten, this one's loaded
                if (Hosting) Checkpoint(true);
                if (saveFile != null) saveFile.Close();
                saveFile = null;
                if (session == "client") JoinVersion.HostSnow = 0;      // (what the last lobby said is no guide to the next host: unknown means no hello)
                ClearStore();
                changedSince.Clear(); lastChanged = null;
                SnowClimate.Reset();
                session = now; uid = u; sessionStart = Time.unscaledTime;
                SnowClimate.Paused = session == null;
                peers.Clear(); Peers = 0; lastChange.Clear(); firstChange.Clear(); helloSent = false; helloTries = 0; gotClimate = false; replayLog.Clear(); ghost.Clear();
                BytesSent = BytesReceived = 0; BlocksSent = BlocksReceived = 0;
                nextHandlers = 0f; nextCheckpoint = Time.unscaledTime + CheckpointEvery;
                Plugin.L.LogInfo("Winter Walk: snow tracks for " + (session == null ? "no walk" : Hosting ? "this host's save " + uid : "a friend's walk"));
                if (Hosting && SnowClimate.Loaded) Load();
            }
            if (session == null) { SyncState = "no walk"; return; }
            try
            {
                if (Time.unscaledTime >= nextHandlers)
                {
                    nextHandlers = Time.unscaledTime + 1f;
                    if (Hosting) EnsureHandler(NetworkServer.handlers, ref serverHandler, OnServerMessage);
                    EnsureHandler(NetworkClient.handlers, ref clientHandler, OnClientMessage);
                }
                if (Hosting) HostTick(); else ClientTick();
            }
            catch (Exception e)
            {
                if (!toldSync) { toldSync = true; Plugin.L.LogWarning("Winter Walk: the snow's sharing stopped: " + e.GetType().Name + ": " + e.Message); }
            }
        }
        bool toldSync;

        int sceneGeneration = -1;
        void ClearStore()
        {
            tiles.Clear(); Tiles = 0; Blocks = 0;
            cachedTile = null; cachedTileKey = long.MinValue;
            walkers.Clear(); windowBlocks.Clear(); windowBlockSet.Clear(); refreshAt = 0;
            for (int k = 0; k < window.Length; k++) window[k] = 128;
            haveOrigin = false; dirty = true;
            if (sender != null) sender.MarkAll();
            SnowSteps.Clear();      // (the feet's prints belong to the walk too)
            saveDirty.Clear();
            snowCollider.Clear();
        }

        // A block changed here (the host's record: to be saved, and sent to every friend once it has settled)
        void Changed(int bx, int bz)
        {
            if (!Hosting) return;
            long key = Key(bx, bz);
            saveDirty.Add(key);
            ChangedCalls++; changedSince.Add(key);
            if (peers.Count == 0) return;
            if (SettleSeconds <= 0f) { foreach (Peer peer in peers.Values) peer.pending.Add(key); return; }
            float now = Time.unscaledTime;
            lastChange[key] = now;
            if (!firstChange.ContainsKey(key)) firstChange[key] = now;
        }

        // The changed blocks nobody has touched for a while (or that have kept changing too long) go to every friend
        void Settle(float now)
        {
            if (lastChange.Count == 0 || now < nextSettle) return;
            nextSettle = now + 0.25f;
            settledKeys.Clear();
            foreach (var kv in lastChange)
                if (now - kv.Value >= SettleSeconds || now - firstChange[kv.Key] >= MostHold) settledKeys.Add(kv.Key);
            foreach (long key in settledKeys)
            {
                lastChange.Remove(key); firstChange.Remove(key);
                foreach (Peer peer in peers.Values) { peer.pending.Add(key); if (peer.self) sumDue = true; }
                Settled++;
            }
        }

        // ---- a block as bytes: its relief rows, then its net0 rows (pass ids are this PC's own: not kept) ----

        static byte[] RawRows(Block block, int row0, int rows)
        {
            var raw = new byte[rows * BlockSide * 3];
            int n = rows * BlockSide;
            Buffer.BlockCopy(block.relief, row0 * BlockSide, raw, 0, n);
            Buffer.BlockCopy(block.net0, row0 * BlockSide * 2, raw, n, n * 2);
            return raw;
        }
        static void PutRows(Block block, int row0, int rows, byte[] raw)
        {
            int n = rows * BlockSide;
            Buffer.BlockCopy(raw, 0, block.relief, row0 * BlockSide, n);
            Buffer.BlockCopy(raw, n, block.net0, row0 * BlockSide * 2, n * 2);
            Array.Clear(block.pass, row0 * BlockSide, n);
        }
        static byte[] Deflate(byte[] raw)
        {
            using var ms = new MemoryStream();
            using (var d = new DeflateStream(ms, System.IO.Compression.CompressionLevel.Fastest, true)) d.Write(raw, 0, raw.Length);
            return ms.ToArray();
        }
        static byte[] Inflate(byte[] data, int offset, int count, int size)
        {
            var raw = new byte[size];
            using var d = new DeflateStream(new MemoryStream(data, offset, count), CompressionMode.Decompress);
            int got = 0;
            while (got < size) { int r = d.Read(raw, got, size - got); if (r <= 0) break; got += r; }
            if (got != size) throw new InvalidDataException("a block of " + got + " bytes, not " + size);
            return raw;
        }
        static uint Mix(uint h, byte b) => (h ^ b) * 16777619u;
        static uint BlockSum(uint h, long key, Block block)
        {
            for (int s = 0; s < 64; s += 8) h = Mix(h, (byte)(key >> s));
            for (int i = 0; i < block.relief.Length; i++) h = Mix(h, (byte)block.relief[i]);
            for (int i = 0; i < block.net0.Length; i++) { h = Mix(h, (byte)block.net0[i]); h = Mix(h, (byte)(block.net0[i] >> 8)); }
            return h;
        }
        // Every block's key in a store, and a checksum of all of them in key order
        static uint StoreSum(IEnumerable<KeyValuePair<long, Block>> blocks, out int count)
        {
            var list = new List<KeyValuePair<long, Block>>(blocks);
            list.Sort((a, b) => a.Key.CompareTo(b.Key));
            uint h = 2166136261u;
            foreach (var kv in list) h = BlockSum(h, kv.Key, kv.Value);
            count = list.Count;
            return h;
        }
        IEnumerable<KeyValuePair<long, Block>> AllBlocks()
        {
            foreach (var tk in tiles)
            {
                int tx = (int)(tk.Key >> 32), tz = (int)(uint)(tk.Key & 0xffffffffL);
                Block[] bl = tk.Value.blocks;
                for (int bi = 0; bi < bl.Length; bi++)
                    if (bl[bi] != null)
                        yield return new KeyValuePair<long, Block>(Key((tx << (TileBits - BlockBits)) + (bi % BlocksPerSide), (tz << (TileBits - BlockBits)) + (bi / BlocksPerSide)), bl[bi]);
            }
        }
        Block BlockOf(long key, bool make)
        {
            int bx = (int)(key >> 32), bz = (int)(uint)(key & 0xffffffffL);
            return BlockAt(bx << BlockBits, bz << BlockBits, make);
        }
        static float BlockCentreX(long key) => (((int)(key >> 32) << BlockBits) + BlockSide * 0.5f) * Texel;
        static float BlockCentreZ(long key) => (((int)(uint)(key & 0xffffffffL) << BlockBits) + BlockSide * 0.5f) * Texel;
        void Redraw(long key)
        {
            int bx = (int)(key >> 32), bz = (int)(uint)(key & 0xffffffffL);
            if (!haveOrigin || !InWindowBlock(bx, bz)) return;
            DrawBlock(bx, bz, BlockAt(bx << BlockBits, bz << BlockBits, false));
            if (windowBlockSet.Add(key)) windowBlocks.Add(key);
        }

        // ---- the save ----

        static string folder;
        static string Folder
        {
            get
            {
                if (folder == null) folder = Path.Combine(Application.persistentDataPath, "user_data", "WinterWalk");
                return folder;
            }
        }
        static string FileFor(string u) => Path.Combine(Folder, "snow-" + u + ".bwsnow");

        // The current save's blocks as last written: deflated, with their ground's fingerprint. Made on the main thread at
        // load, then only touched by the worker (under its lock), which merges each checkpoint's changed blocks into it and
        // writes it all out.
        sealed class SaveFile
        {
            public readonly string uid, path;
            public readonly Dictionary<long, KeyValuePair<uint, byte[]>> blocks = new Dictionary<long, KeyValuePair<uint, byte[]>>();
            public volatile bool closed, busy;
            public string result = "";
            public SaveFile(string u) { uid = u; path = FileFor(u); }
            public System.Threading.Tasks.Task pending;
            public void Drain() { pending?.GetAwaiter().GetResult(); pending = null; }
            public void Close() { closed = true; Drain(); }
        }
        sealed class Checkpointing
        {
            public SaveFile file;
            public byte[] header;                         // the climate and the weather's clock, as at the checkpoint
            public byte[] trailer;                        // the firs' crowns (after the blocks: an older reader stops before them)
            public readonly List<long> keys = new List<long>();
            public readonly List<uint> prints = new List<uint>();
            public readonly List<byte[]> raws = new List<byte[]>();

            public void Run()
            {
                SaveFile f = file;
                lock (f)
                {
                    try
                    {
                        if (f.closed) return;
                        float t0 = (float)Environment.TickCount;
                        for (int i = 0; i < keys.Count; i++) f.blocks[keys[i]] = new KeyValuePair<uint, byte[]>(prints[i], Deflate(raws[i]));
                        Directory.CreateDirectory(Path.GetDirectoryName(f.path));
                        string tmp = f.path + ".tmp", prev = f.path + ".prev";
                        long bytes;
                        using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write))
                        using (var w = new BinaryWriter(fs))
                        {
                            w.Write(header);
                            w.Write(f.blocks.Count);
                            foreach (var kv in f.blocks)
                            {
                                w.Write((int)(kv.Key >> 32)); w.Write((int)(uint)(kv.Key & 0xffffffffL));
                                w.Write(kv.Value.Key); w.Write(kv.Value.Value.Length); w.Write(kv.Value.Value);
                            }
                            w.Write(trailer);
                            w.Flush(); fs.Flush(true);
                            bytes = fs.Length;
                        }
                        if (f.closed) { File.Delete(tmp); return; }      // the save was deleted or left meanwhile
                        if (File.Exists(f.path)) File.Replace(tmp, f.path, prev, true); else File.Move(tmp, f.path);
                        f.result = "saved " + f.blocks.Count + " blocks (" + keys.Count + " changed), " + (bytes / 1024) + " KB, in " + ((float)Environment.TickCount - t0).ToString("0") + " ms at " + DateTime.Now.ToString("HH:mm:ss");
                    }
                    catch (Exception e) { f.result = "the save failed: " + e.GetType().Name + ": " + e.Message; }
                    finally { f.busy = false; }
                }
            }
        }

        // A checkpoint: the changed blocks copied now, deflated and written on a worker (or here and now when the walk ends)
        void Checkpoint(bool now)
        {
            if (!Hosting || uid == null || !SnowClimate.Loaded || saveFile == null) return;
            // A queued checkpoint may not have taken its lock yet. Finish it before the
            // final snapshot or its dirty blocks could be lost or overwrite newer changes.
            if (now) saveFile.Drain();
            if (saveFile.closed || saveFile.busy) return;      // the last is still being written: next frame
            var job = new Checkpointing { file = saveFile };
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                w.Write(new[] { (byte)'B', (byte)'W', (byte)'S', (byte)'N' }); w.Write(SaveVersion); w.Write(uid);
                double clock = 0;
                try { clock = NetworkTime.time; } catch (Exception) { }
                w.Write(clock + SnowClimate.WeatherOffset);
                SnowClimate.Write(w);
                w.Flush();
                job.header = ms.ToArray();
            }
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                SnowClimate.WriteCrowns(w);
                w.Flush();
                job.trailer = ms.ToArray();
            }
            foreach (long key in saveDirty)
            {
                Block block = BlockOf(key, false);
                if (block == null) continue;
                job.keys.Add(key); job.prints.Add(SnowClimate.FingerprintAt(BlockCentreX(key), BlockCentreZ(key))); job.raws.Add(RawRows(block, 0, BlockSide));
            }
            saveDirty.Clear();
            saveFile.busy = true;
            if (now) job.Run(); else saveFile.pending = System.Threading.Tasks.Task.Run(job.Run);
        }

        // The host's save read back (a new walk on it): the snowpack, the weather's clock and every block whose ground is
        // as it was. The newest file, else the one before it.
        void Load()
        {
            saveFile = new SaveFile(uid);
            float t0 = Time.realtimeSinceStartup;
            string said = null;
            foreach (string path in new[] { saveFile.path, saveFile.path + ".prev" })
            {
                if (!File.Exists(path)) continue;
                try { said = Read(path); if (path != saveFile.path) said += " (the newest would not read: this is the one before it)"; break; }
                catch (Exception e)
                {
                    Plugin.L.LogWarning("Winter Walk: the snow's save " + Path.GetFileName(path) + " would not read: " + e.GetType().Name + ": " + e.Message);
                    ClearStore(); SnowClimate.Reset(); saveFile.blocks.Clear();
                }
            }
            SaveState = said ?? "no snow saved for this save yet: the island's own winter";
            Plugin.L.LogInfo("Winter Walk: snow tracks: " + SaveState + " (" + ((Time.realtimeSinceStartup - t0) * 1000f).ToString("0") + " ms)");
        }

        string Read(string path)
        {
            byte[] all = File.ReadAllBytes(path);
            using var r = new BinaryReader(new MemoryStream(all));
            if (new string(r.ReadChars(4)) != "BWSN") throw new InvalidDataException("not a snow save");
            int version = r.ReadInt32();
            if (version != SaveVersion) throw new InvalidDataException("version " + version);
            string u = r.ReadString();
            if (u != uid) throw new InvalidDataException("the save of " + u);
            double clock = r.ReadDouble();
            bool climate = SnowClimate.Read(r);
            double net = 0;
            try { net = NetworkTime.time; } catch (Exception) { }
            SnowClimate.WeatherOffset = clock - net;
            int count = r.ReadInt32(), kept = 0, moved = 0;
            if (count < 0 || count > (r.BaseStream.Length - r.BaseStream.Position) / 16)
                throw new InvalidDataException("invalid snow block count");
            for (int i = 0; i < count; i++)
            {
                int bx = r.ReadInt32(), bz = r.ReadInt32();
                uint print = r.ReadUInt32();
                int len = r.ReadInt32();
                long pos = r.BaseStream.Position;
                if (len <= 0 || len > r.BaseStream.Length - pos) throw new InvalidDataException("truncated snow block");
                r.BaseStream.Position = pos + len;
                long key = Key(bx, bz);
                if (print != SnowClimate.FingerprintAt(BlockCentreX(key), BlockCentreZ(key))) { moved++; continue; }      // the island's ground changed here
                byte[] raw = Inflate(all, (int)pos, len, BlockSide * BlockSide * 3);
                Block block = BlockOf(key, true);
                PutRows(block, 0, BlockSide, raw);
                if (!climate) Array.Clear(block.net0, 0, block.net0.Length);      // (another layout of bands: the tracks as if just made)
                var copy = new byte[len]; Buffer.BlockCopy(all, (int)pos, copy, 0, len);
                saveFile.blocks[key] = new KeyValuePair<uint, byte[]>(print, copy);
                kept++;
            }
            if (climate) SnowClimate.ReadCrowns(r);      // (a save from before the crowns held snow: they start as authored)
            return "read " + kept + " blocks" + (moved > 0 ? ", dropped " + moved + " where the island's ground has changed" : "") + (climate ? "" : ", the snowpack of another layout (the island's own winter instead)")
                + "; weather " + (SnowClimate.Seconds / 60.0).ToString("0.0") + " min in, its clock at " + clock.ToString("0");
        }

        // The game's own save and its deletion (hooked once, from Plugin.Load)
        internal static void ApplySaveHooks()
        {
            try
            {
                var h = new Harmony("bwm.winterwalk.snowsave");
                var write = AccessTools.Method(typeof(SaveManager), "WriteCurrentSaveData");
                if (write != null) h.Patch(write, postfix: new HarmonyMethod(typeof(SnowTrails), nameof(AfterGameSaved)));
                var delete = AccessTools.Method(typeof(SaveManager), "Delete");
                if (delete != null) h.Patch(delete, prefix: new HarmonyMethod(typeof(SnowTrails), nameof(BeforeGameDeleted)));
                Plugin.L.LogInfo("Winter Walk: snow tracks are saved with the game's saves" + (write == null || delete == null ? " (but a hook was not found: write " + (write != null) + ", delete " + (delete != null) + ")" : ""));
            }
            catch (Exception e) { Plugin.L.LogWarning("Winter Walk: the snow's save is not hooked to the game's: " + e.GetType().Name + ": " + e.Message + " (it still saves every half minute)"); }
        }
        static void AfterGameSaved() { gameSaved = true; }
        static void BeforeGameDeleted(SaveData __0)
        {
            try
            {
                string u = __0 != null ? __0.filenameUid : null;
                if (string.IsNullOrEmpty(u)) return;
                foreach (char ch in Path.GetInvalidFileNameChars()) u = u.Replace(ch, '_');
                deletedUid = u;
                if (live != null && live.saveFile != null && live.saveFile.uid == u) live.saveFile.Close();
                foreach (string p in new[] { FileFor(u), FileFor(u) + ".prev", FileFor(u) + ".tmp" }) if (File.Exists(p)) File.Delete(p);
                Plugin.L.LogInfo("Winter Walk: the game deleted a save; its snow went with it");
            }
            catch (Exception e) { Plugin.L.LogWarning("Winter Walk: the deleted save's snow could not be removed: " + e.GetType().Name + ": " + e.Message); }
        }

        void OnApplicationQuit()
        {
            try { if (Hosting) Checkpoint(true); } catch (Exception e) { WalkRuntime.Warn("final snow checkpoint", e); }
        }

        // ---- the network ----

        static NetworkMessageDelegate serverHandler, clientHandler;
        static bool clashTold;
        static void EnsureHandler(Il2CppSystem.Collections.Generic.Dictionary<ushort, NetworkMessageDelegate> handlers, ref NetworkMessageDelegate handler, Action<NetworkConnection, NetworkReader, int> method)
        {
            if (handlers == null) return;
            if (handler == null) handler = DelegateSupport.ConvertDelegate<NetworkMessageDelegate>(method);
            if (handlers.ContainsKey(MessageId))
            {
                if (handlers[MessageId].Pointer != handler.Pointer && !clashTold) { clashTold = true; Plugin.L.LogError("Winter Walk: network message " + MessageId + " is taken by something else: the snow is not shared"); }
                return;
            }
            handlers[MessageId] = handler;
        }

        static void Send(NetworkConnection conn, byte[] payload)
        {
            var writer = new NetworkWriter();
            writer.WriteByte((byte)(MessageId & 0xFF));
            writer.WriteByte((byte)(MessageId >> 8));
            int length = payload.Length;
            for (int i = 0; i < 4; i++) writer.WriteByte((byte)(length >> (8 * i)));
            writer.WriteBytes((Il2CppStructArray<byte>)payload, 0, payload.Length);
            conn.Send(writer.ToArraySegment(), 0);      // channel 0: reliable
            BytesSent += payload.Length + 6;
        }
        static byte[] ReadPayload(NetworkReader reader)
        {
            int length = 0;
            for (int i = 0; i < 4; i++) length |= reader.ReadByte() << (8 * i);
            if (length <= 0 || length > 65536 || length > reader.Remaining) return null;
            var data = new Il2CppStructArray<byte>(length);
            reader.ReadBytes(data, length);
            var bytes = new byte[length];
            for (int i = 0; i < length; i++) bytes[i] = data[i];
            BytesReceived += length + 6;
            return bytes;
        }

        // ---- the host ----

        sealed class Peer
        {
            public NetworkConnectionToClient conn;
            public int id;
            public string name = "a friend";
            public bool self;                             // the host itself, for tests (TestPeer)
            public float hello, credit, nextClimate;
            public readonly HashSet<long> pending = new HashSet<long>();
            public bool caughtUp;
            public long bytes; public int blocks;
            public PlayerCharacter pc;
        }
        readonly Dictionary<int, Peer> peers = new Dictionary<int, Peer>();

        static string NameOf(NetworkConnectionToClient conn)
        {
            try { string n = NetworkConnectionToClientExtension.GetAuthedCredentials(conn).displayName; if (!string.IsNullOrWhiteSpace(n)) return n.Trim(); } catch (Exception) { }
            return "a friend";
        }

        void AddPeer(NetworkConnectionToClient conn, bool self)
        {
            var peer = new Peer { conn = conn, id = conn.connectionId, self = self, hello = Time.unscaledTime, name = self ? "this PC (test)" : NameOf(conn) };
            foreach (var kv in AllBlocks()) peer.pending.Add(kv.Key);
            peers[peer.id] = peer; Peers = peers.Count;
            if (self) { ghost.Clear(); changedSince.Clear(); ChangedCalls = 0; Settled = 0; BlocksSent = 0; }
            SendClimate(peer);
            Plugin.L.LogInfo("Winter Walk: " + peer.name + " has the snow's protocol: sending them the snowpack and " + peer.pending.Count + " blocks of tracks");
        }

        void OnServerMessage(NetworkConnection conn, NetworkReader reader, int channelId)
        {
            try
            {
                byte[] p = ReadPayload(reader);
                if (p == null || p.Length < 2 || p[0] != KindHello) return;
                if (p[1] != Protocol) { Plugin.L.LogWarning("Winter Walk: a friend's snow protocol is " + p[1] + ", this host's " + Protocol + ": their snow is their own"); return; }
                NetworkConnectionToClient c = conn.TryCast<NetworkConnectionToClient>();
                if (c != null && Hosting) AddPeer(c, false);
            }
            catch (Exception e) { Plugin.L.LogWarning("Winter Walk: a friend's snow hello: " + e.GetType().Name + ": " + e.Message); }
        }

        void SendClimate(Peer peer)
        {
            using var ms = new MemoryStream();
            using var w = new BinaryWriter(ms);
            w.Write(KindClimate); w.Write(SnowClimate.WeatherOffset); SnowClimate.Write(w); SnowClimate.WriteCrowns(w); w.Flush();
            byte[] payload = ms.ToArray();
            Send(peer.conn, payload);
            peer.bytes += payload.Length;
            peer.nextClimate = Time.unscaledTime + ClimateEvery;
        }

        Vector3 PeerPlace(Peer peer)
        {
            try
            {
                if (peer.pc == null || peer.pc.WasCollected)
                {
                    peer.pc = null;
                    Il2CppSystem.Collections.Generic.List<PlayerCharacter> all = PlayerCharacter.allPlayerCharacters;
                    for (int i = 0; all != null && i < all.Count; i++)
                    {
                        PlayerCharacter pc = all[i];
                        if (pc == null) continue;
                        NetworkConnectionToClient c = pc.connectionToClient;
                        if (peer.self ? pc.isLocalPlayer : c != null && c.connectionId == peer.id) { peer.pc = pc; break; }
                    }
                }
                if (peer.pc != null) return peer.pc.transform.position;
            }
            catch (Exception) { peer.pc = null; }
            return Vector3.zero;
        }

        void HostTick()
        {
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            if (gameSaved) { gameSaved = false; Checkpoint(false); nextCheckpoint = now + CheckpointEvery; }
            if (TestCheckpoint) { TestCheckpoint = false; Checkpoint(false); nextCheckpoint = now + CheckpointEvery; }
            if (now >= nextCheckpoint) { nextCheckpoint = now + CheckpointEvery; if (saveDirty.Count > 0 || SnowClimate.Snowing > 0f || SnowClimate.Sun > 0f) Checkpoint(false); }
            if (saveFile != null && saveFile.result.Length > 0) SaveState = saveFile.result;
            if (TestPeer)
            {
                TestPeer = false;
                NetworkConnectionToClient local = NetworkServer.localConnection;
                if (local != null) AddPeer(local, true); else RoundTrip = "no local connection to test with";
            }

            Settle(now);
            List<int> gone = null;
            foreach (Peer peer in peers.Values)
            {
                if (!peer.self && (NetworkServer.connections == null || !NetworkServer.connections.ContainsKey(peer.id))) { (gone ??= new List<int>()).Add(peer.id); continue; }
                peer.credit = Math.Min(peer.credit + CatchUpBytesPerSecond * dt, ChunkBytes * 2f);
                if (now >= peer.nextClimate) SendClimate(peer);
                if (now - peer.hello < HoldAfterHello || JoinFlood.Busy) continue;      // the puzzles' state goes first
                if (peer.pending.Count == 0)
                {
                    if (!peer.caughtUp) { peer.caughtUp = true; SendSum(peer); }
                    else if (peer.self && sumDue && lastChange.Count == 0) { sumDue = false; SendSum(peer); }      // (the test copy compared again after a walk)
                    continue;
                }
                if (peer.credit < ChunkBytes) continue;
                int sent = SendBlocks(peer);
                peer.credit -= sent;
            }
            if (gone != null) foreach (int id in gone) { Plugin.L.LogInfo("Winter Walk: " + peers[id].name + " left (" + (peers[id].bytes / 1024) + " KB of snow sent)"); peers.Remove(id); }
            Peers = peers.Count;
            if (Peers == 0 && lastChange.Count > 0) { lastChange.Clear(); firstChange.Clear(); }

            if (!tell) return;
            string ps = lastChange.Count > 0 ? "; " + lastChange.Count + " settling" : "";
            foreach (Peer peer in peers.Values) ps += "; " + peer.name + (peer.caughtUp ? " caught up" : " " + peer.pending.Count + " blocks to go") + " (" + (peer.bytes / 1024) + " KB, " + peer.blocks + " blocks)";
            SyncState = "host of " + uid + ": " + Blocks + " blocks (" + (Blocks * 4.2f / 1024f).ToString("0.0") + " MB), " + saveDirty.Count + " unsaved; " + SaveState + ps;
        }

        // The nearest blocks still owed to a friend, as many as fit one message
        int SendBlocks(Peer peer)
        {
            Vector3 at = PeerPlace(peer);
            float px = at.x, pz = at.z;
            const int K = 32;
            var near = new List<KeyValuePair<float, long>>(K + 1);
            foreach (long key in peer.pending)
            {
                float dx = BlockCentreX(key) - px, dz = BlockCentreZ(key) - pz, d = dx * dx + dz * dz;
                if (near.Count == K && d >= near[K - 1].Key) continue;
                int i = near.Count;
                while (i > 0 && near[i - 1].Key > d) i--;
                near.Insert(i, new KeyValuePair<float, long>(d, key));
                if (near.Count > K) near.RemoveAt(K);
            }
            using var ms = new MemoryStream();
            using var w = new BinaryWriter(ms);
            double t = 0;
            try { t = NetworkTime.time; } catch (Exception) { }
            w.Write(KindBlocks); w.Write(t); w.Write((byte)0);      // the count, filled in below
            int parts = 0, blocks = 0;
            foreach (var kv in near)
            {
                long key = kv.Value;
                Block block = BlockOf(key, false);
                if (block == null) { peer.pending.Remove(key); continue; }
                // the whole block, or its rows in halves, quarters... where it will not go in one message
                var pieces = new List<KeyValuePair<int, byte[]>>();
                for (int rows = BlockSide; rows >= 4; rows /= 2)
                {
                    pieces.Clear();
                    bool fits = true;
                    for (int r0 = 0; r0 < BlockSide; r0 += rows)
                    {
                        byte[] z = Deflate(RawRows(block, r0, rows));
                        if (z.Length + 12 > ChunkBytes - 16) { fits = false; break; }
                        pieces.Add(new KeyValuePair<int, byte[]>(r0 | (rows << 8), z));
                    }
                    if (fits) break;
                }
                int need = 0;
                foreach (var pc in pieces) need += pc.Value.Length + 12;
                if (ms.Length + need > ChunkBytes && parts > 0) break;      // (the next message takes it)
                if (parts + pieces.Count > 255) break;
                int bx = (int)(key >> 32), bz = (int)(uint)(key & 0xffffffffL);
                foreach (var pc in pieces)
                {
                    w.Write(bx); w.Write(bz); w.Write((byte)(pc.Key & 0xff)); w.Write((byte)(pc.Key >> 8)); w.Write((ushort)pc.Value.Length); w.Write(pc.Value);
                    parts++;
                }
                peer.pending.Remove(key);
                blocks++;
                if (ms.Length > ChunkBytes) break;      // (a block in pieces: those go alone)
            }
            if (parts == 0) return 0;
            w.Flush();
            byte[] payload = ms.ToArray();
            payload[9] = (byte)parts;
            Send(peer.conn, payload);
            peer.bytes += payload.Length; peer.blocks += blocks; BlocksSent += blocks;
            return payload.Length;
        }

        void SendSum(Peer peer)
        {
            uint sum = StoreSum(AllBlocks(), out int count);
            using var ms = new MemoryStream();
            using var w = new BinaryWriter(ms);
            w.Write(KindSum); w.Write(count); w.Write(sum); w.Flush();
            Send(peer.conn, ms.ToArray());
            Plugin.L.LogInfo("Winter Walk: " + peer.name + " has every block of snow now (" + peer.blocks + " blocks, " + (peer.bytes / 1024) + " KB in " + (Time.unscaledTime - peer.hello).ToString("0") + " s); the host's checksum of " + count + " blocks is " + sum.ToString("x8"));
        }

        // ---- a friend ----

        bool helloSent, gotClimate;
        int helloTries;
        float helloAt;
        // what this PC pressed itself lately, to press again over a block the host sends
        struct Press { public double t; public float x, z, inner, outer, depth, bank, cover, net, fresh, wall, wallPerMm, freshShare; }
        readonly List<Press> replayLog = new List<Press>();
        readonly Dictionary<long, Block> ghost = new Dictionary<long, Block>();      // the host's test copy (TestPeer)

        void Log(float x, float z, float inner, float outer, float depth, float bank, float cover, float net, float fresh, float wall, float wallPerMm, float freshShare)
        {
            if (session != "client" || !helloSent) return;
            double t = 0;
            try { t = NetworkTime.time; } catch (Exception) { }
            replayLog.Add(new Press { t = t, x = x, z = z, inner = inner, outer = outer, depth = depth, bank = bank, cover = cover, net = net, fresh = fresh, wall = wall, wallPerMm = wallPerMm, freshShare = freshShare });
        }

        void ClientTick()
        {
            float now = Time.unscaledTime;
            // forget presses older than any block the host can still be sending (its copy is taken as it is sent)
            if (replayLog.Count > 0)
            {
                double t = 0;
                try { t = NetworkTime.time; } catch (Exception) { }
                int drop = 0;
                while (drop < replayLog.Count && replayLog[drop].t < t - ReplayOverlap - 8.0) drop++;
                if (drop > 0) replayLog.RemoveRange(0, drop);
            }
            bool ready = false;
            try { ready = NetworkClient.ready && NetworkClient.connection != null; } catch (Exception) { }
            if (ready && JoinVersion.HostSnow >= Protocol && now - sessionStart > 2f && (!helloSent || (!gotClimate && helloTries < 4 && now - helloAt > 10f)))
            {
                using var ms = new MemoryStream();
                ms.WriteByte(KindHello); ms.WriteByte(Protocol);
                Send(NetworkClient.connection, ms.ToArray());
                helloSent = true; helloAt = now; helloTries++;
                Plugin.L.LogInfo("Winter Walk: asked the host for its snow (try " + helloTries + ")");
            }
            if (!tell) return;
            SyncState = "a friend's walk: " + (JoinVersion.HostSnow >= Protocol ? helloSent ? gotClimate ? "the host's snowpack and " + BlocksReceived + " blocks received (" + (BytesReceived / 1024) + " KB)" : "asked the host, no answer yet" : "the host's lobby did not say it has the snow's protocol, waiting" : "the host's lobby does not say it shares snow: this PC's own record only")
                + "; " + Blocks + " blocks (" + (Blocks * 4.2f / 1024f).ToString("0.0") + " MB)";
        }

        void OnClientMessage(NetworkConnection conn, NetworkReader reader, int channelId)
        {
            try
            {
                byte[] p = ReadPayload(reader);
                if (p == null || p.Length < 1) return;
                using var r = new BinaryReader(new MemoryStream(p));
                byte kind = r.ReadByte();
                bool test = Hosting;      // on the host, only its own test sends here
                if (kind == KindClimate)
                {
                    double offset = r.ReadDouble();
                    if (test) { if (!SnowClimate.ReadCheck(r)) RoundTrip = "the snowpack came back in another layout"; return; }
                    if (SnowClimate.Read(r)) { SnowClimate.ReadCrowns(r); SnowClimate.WeatherOffset = offset; if (!gotClimate) Plugin.L.LogInfo("Winter Walk: the host's snowpack arrived (weather " + (SnowClimate.Seconds / 60.0).ToString("0.0") + " min in)"); gotClimate = true; }
                    else if (!gotClimate) { gotClimate = true; Plugin.L.LogWarning("Winter Walk: the host's snowpack is of another layout of bands: this PC keeps its own"); }
                }
                else if (kind == KindBlocks)
                {
                    double t = r.ReadDouble();
                    int parts = r.ReadByte();
                    var keys = new HashSet<long>();
                    for (int i = 0; i < parts; i++)
                    {
                        int bx = r.ReadInt32(), bz = r.ReadInt32(), row0 = r.ReadByte(), rows = r.ReadByte(), len = r.ReadUInt16();
                        int at = (int)r.BaseStream.Position;
                        r.BaseStream.Position = at + len;
                        if (rows <= 0 || row0 + rows > BlockSide) continue;
                        byte[] raw = Inflate(p, at, len, rows * BlockSide * 3);
                        long key = Key(bx, bz);
                        Block block;
                        if (test) { if (!ghost.TryGetValue(key, out block)) ghost[key] = block = new Block(); }
                        else block = BlockOf(key, true);
                        PutRows(block, row0, rows, raw);
                        keys.Add(key);
                    }
                    BlocksReceived += keys.Count;
                    if (test) return;
                    Replay(t - ReplayOverlap, keys);
                    foreach (long key in keys) Redraw(key);
                }
                else if (kind == KindSum)
                {
                    int count = r.ReadInt32(); uint sum = r.ReadUInt32();
                    uint mine = test ? StoreSum(ghost, out int n) : StoreSum(AllBlocks(), out n);
                    string said = (sum == mine && count == n ? "the same as the host's: " : "not the same as the host's: ") + n + " blocks here (" + mine.ToString("x8") + "), " + count + " there (" + sum.ToString("x8") + ")";
                    if (test)
                    {
                        RoundTrip = "the test copy is " + said + "; " + BlocksReceived + " blocks received, " + (BytesReceived / 1024) + " KB";
                        if (!TestPeerStay) { peers.Remove(NetworkServer.localConnection != null ? NetworkServer.localConnection.connectionId : -1); Peers = peers.Count; }
                        Plugin.L.LogInfo("Winter Walk: " + RoundTrip);
                    }
                    else Plugin.L.LogInfo("Winter Walk: every block of the host's snow has arrived; this PC's is " + said + " (they differ a little where this PC saw a walker differently)");
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("Winter Walk: snow from the host: " + e.GetType().Name + ": " + e.Message); }
        }

        // This PC's own presses again, over blocks the host's copies have just replaced
        void Replay(double since, HashSet<long> keys)
        {
            if (replayLog.Count == 0 || keys.Count == 0) return;
            // the blocks' extent, in metres
            float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
            foreach (long key in keys)
            {
                float cx = BlockCentreX(key), cz = BlockCentreZ(key);
                if (cx < x0) x0 = cx; if (cx > x1) x1 = cx; if (cz < z0) z0 = cz; if (cz > z1) z1 = cz;
            }
            float half = BlockSide * Texel * 0.5f;
            int again = 0;
            foreach (Press p in replayLog)
            {
                if (p.t < since) continue;
                if (p.x + p.outer < x0 - half || p.x - p.outer > x1 + half || p.z + p.outer < z0 - half || p.z - p.outer > z1 + half) continue;
                // (only presses over one of the blocks)
                int gx0 = Floor((p.x - p.outer) / Texel) >> BlockBits, gx1 = Floor((p.x + p.outer) / Texel) >> BlockBits;
                int gz0 = Floor((p.z - p.outer) / Texel) >> BlockBits, gz1 = Floor((p.z + p.outer) / Texel) >> BlockBits;
                bool over = false;
                for (int bz = gz0; bz <= gz1 && !over; bz++) for (int bx = gx0; bx <= gx1 && !over; bx++) over = keys.Contains(Key(bx, bz));
                if (!over) continue;
                StampWith(p.x, p.z, p.inner, p.outer, p.depth, p.bank, p.cover, p.net, p.fresh, false, p.wall, p.wallPerMm, p.freshShare);
                again++;
            }
            Replays += again;
        }
        public static int Replays;
    }
}
