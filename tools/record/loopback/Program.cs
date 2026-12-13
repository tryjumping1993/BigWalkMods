// Records what this PC plays (the default output device's mix, through WASAPI loopback) into a 16-bit WAV file, for a
// given number of seconds: tools\record\realtime.py runs it beside ffmpeg's screen capture, so a clip of the game carries
// the game's own sound (the user, 2026-12-13: "You could just record the system audio").
//
//   Loopback.exe <out.wav> <seconds>
//
// Windows hands loopback audio over only while something plays; the gaps (and the start) are filled with silence by the
// device's own sample position, so the file keeps time with the wall clock. It prints "started <unix ms>" once the device
// runs, for lining the sound up with the picture.
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

static class Program
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator { }

    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
        int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
    }

    [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
    }

    [Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioClient
    {
        int Initialize(int shareMode, int streamFlags, long bufferDuration, long periodicity, IntPtr format, IntPtr sessionGuid);
        int GetBufferSize(out uint frames);
        int GetStreamLatency(out long latency);
        int GetCurrentPadding(out uint padding);
        int IsFormatSupported(int shareMode, IntPtr format, out IntPtr closest);
        int GetMixFormat(out IntPtr format);
        int GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);
        int Start();
        int Stop();
        int Reset();
        int SetEventHandle(IntPtr handle);
        int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
    }

    [Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioCaptureClient
    {
        int GetBuffer(out IntPtr data, out uint frames, out uint flags, out ulong devicePosition, out ulong qpcPosition);
        int ReleaseBuffer(uint frames);
        int GetNextPacketSize(out uint frames);
    }

    static void Check(int hr, string what) { if (hr < 0) throw new InvalidOperationException(what + " failed: 0x" + hr.ToString("x8")); }

    static int Main(string[] args)
    {
        if (args.Length < 2) { Console.Error.WriteLine("Loopback.exe <out.wav> <seconds>"); return 2; }
        string file = args[0];
        double seconds = double.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture);
        var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        Check(enumerator.GetDefaultAudioEndpoint(0 /* render */, 0 /* console */, out IMMDevice device), "GetDefaultAudioEndpoint");
        Guid iidClient = typeof(IAudioClient).GUID;
        Check(device.Activate(ref iidClient, 23 /* CLSCTX_ALL */, IntPtr.Zero, out object o), "Activate");
        var client = (IAudioClient)o;
        Check(client.GetMixFormat(out IntPtr fmt), "GetMixFormat");
        // WAVEFORMATEX: tag, channels, rate, bytes/s, block align, bits; extensible adds the sub-format (float or PCM)
        short tag = Marshal.ReadInt16(fmt, 0), channels = Marshal.ReadInt16(fmt, 2);
        int rate = Marshal.ReadInt32(fmt, 4);
        short block = Marshal.ReadInt16(fmt, 12), bits = Marshal.ReadInt16(fmt, 14);
        bool isFloat = tag == 3;
        if (tag == unchecked((short)0xFFFE)) { Guid sub = Marshal.PtrToStructure<Guid>(fmt + 24); isFloat = sub == new Guid("00000003-0000-0010-8000-00aa00389b71"); }
        Check(client.Initialize(0 /* shared */, 0x00020000 /* loopback */, 2_000_000 /* 200 ms */, 0, fmt, IntPtr.Zero), "Initialize");
        Guid iidCapture = typeof(IAudioCaptureClient).GUID;
        Check(client.GetService(ref iidCapture, out object c), "GetService");
        var capture = (IAudioCaptureClient)c;

        long total = (long)(seconds * rate);
        var pcm = new short[total * 2];      // written as 16-bit stereo
        long written = 0;
        ulong firstPosition = ulong.MaxValue;
        Check(client.Start(), "Start");
        long startMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        Console.WriteLine("started " + startMs + " (" + rate + " Hz, " + channels + " channels, " + bits + " bits" + (isFloat ? " float" : "") + ")");
        Console.Out.Flush();
        var clock = Stopwatch.StartNew();
        while (written < total && clock.Elapsed.TotalSeconds < seconds + 2.0)
        {
            Thread.Sleep(5);
            while (true)
            {
                Check(capture.GetNextPacketSize(out uint packet), "GetNextPacketSize");
                if (packet == 0) break;
                Check(capture.GetBuffer(out IntPtr data, out uint frames, out uint flags, out ulong position, out ulong qpc), "GetBuffer");
                if (firstPosition == ulong.MaxValue) firstPosition = position;
                // (where this packet belongs: by the device's own count, so the silent gaps keep their length)
                long at = (long)(position - firstPosition);
                if (at > written) written = Math.Min(total, at);
                bool silent = (flags & 0x2) != 0;
                for (uint f = 0; f < frames && written < total; f++, written++)
                {
                    // folded down to stereo (the usual layout: front left, right, centre, LFE, back left, right, side left,
                    // right): each side's own channels in full, the centre and the LFE into both at -3 dB
                    float l = 0f, r = 0f;
                    if (!silent)
                        for (int ch = 0; ch < channels; ch++)
                        {
                            IntPtr p = data + (int)(f * block) + ch * (bits / 8);
                            float v = isFloat && bits == 32 ? BitConverter.Int32BitsToSingle(Marshal.ReadInt32(p)) : bits == 16 ? Marshal.ReadInt16(p) / 32768f : Marshal.ReadInt32(p) / 2147483648f;
                            if (channels == 1) { l += v; r += v; }
                            else if (ch == 0) l += v; else if (ch == 1) r += v;
                            else if (ch == 2 || ch == 3) { l += 0.707f * v; r += 0.707f * v; }
                            else if (ch % 2 == 0) l += 0.707f * v; else r += 0.707f * v;
                        }
                    pcm[written * 2] = (short)Math.Clamp((int)Math.Round(l * 32767f), -32768, 32767);
                    pcm[written * 2 + 1] = (short)Math.Clamp((int)Math.Round(r * 32767f), -32768, 32767);
                }
                Check(capture.ReleaseBuffer(frames), "ReleaseBuffer");
            }
            // nothing playing: the device's clock still runs, the samples stay silent
            long due = (long)(clock.Elapsed.TotalSeconds * rate) - rate / 10;
            if (firstPosition == ulong.MaxValue && due > 0) { /* (silence before the first packet: kept as zeros) */ }
        }
        client.Stop();
        using (var w = new BinaryWriter(File.Create(file)))
        {
            long bytes = written * 4;
            w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write((int)(36 + bytes)); w.Write(new[] { 'W', 'A', 'V', 'E' });
            w.Write(new[] { 'f', 'm', 't', ' ' }); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(rate); w.Write(rate * 4); w.Write((short)4); w.Write((short)16);
            w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write((int)bytes);
            for (long i = 0; i < written * 2; i++) w.Write(pcm[i]);
        }
        Console.WriteLine("wrote " + file + " (" + (written / (double)rate).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " s)");
        return 0;
    }
}
