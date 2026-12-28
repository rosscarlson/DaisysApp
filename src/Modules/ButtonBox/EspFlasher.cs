using System.IO;
using System.Security.Cryptography;
using System.Text;
using DaisysApp.Shared;

namespace DaisysApp.Applets.ButtonBox;

/// <summary>
/// (4.33.0g) Flashes the box's or the knob's firmware over USB, as esptool does, with no esptool: the ESP32-S3's ROM
/// bootloader protocol (SLIP frames: SYNC, SPI_ATTACH, SPI_SET_PARAMS, FLASH_BEGIN / FLASH_DATA, SPI_FLASH_MD5) on the
/// ROM's USB-Serial/JTAG port (Espressif's PID 1001). Into the bootloader: the box (TinyUSB, PID 8271) by the
/// 1200-baud touch, its ROM's port then a new one; the knob (USB-Serial/JTAG already) by DTR / RTS. The app goes to
/// 0x10000 (app0 of default_16MB.csv, both boards), and otadata (0xE000) is erased so the bootloader runs app0 even
/// after a WiFi update left app1 in use. Then the force-download flag is cleared and RTS resets the chip into it.
/// </summary>
internal static class EspFlasher
{
    public const int Espressif = 0x303A;
    private const uint AppAt = 0x10000, OtaDataAt = 0xE000, OtaDataSize = 0x2000, Block = 0x400;
    private const uint FlashSize = 16 * 1024 * 1024;
    // ESP32-S3's RTC_CNTL_OPTION1_REG, its FORCE_DOWNLOAD_BOOT bit (set by the 1200-baud touch's restart)
    private const uint ForceDownloadReg = 0x60008000 + 0x012C;

    /// <summary>What a firmware file is: "box" or "knob" (by the hello it answers, "bbbox 2.6" / "bbknob 1.7") and its
    /// version; null if it isn't an ESP32-S3 app of either.</summary>
    public static (string Device, string Version)? Identify(byte[] image)
    {
        // an ESP app image (0xE9) for chip id 9, the ESP32-S3
        if (image.Length < 0x1000 || image[0] != 0xE9 || image[12] != 9 || image[13] != 0) return null;
        foreach (var (device, tag) in new[] { ("box", "bbbox "), ("knob", "bbknob ") })
        {
            int i = IndexOf(image, Encoding.ASCII.GetBytes(tag));
            if (i < 0) continue;
            var v = new StringBuilder();
            for (int j = i + tag.Length; j < image.Length && v.Length < 12 && (char.IsAsciiDigit((char)image[j]) || image[j] == '.'); j++) v.Append((char)image[j]);
            if (v.Length > 0) return (device, v.ToString().TrimEnd('.'));
        }
        return null;
    }

    private static int IndexOf(byte[] data, byte[] what)
    {
        for (int i = 0; i <= data.Length - what.Length; i++)
        {
            int k = 0;
            while (k < what.Length && data[i + k] == what[k]) k++;
            if (k == what.Length) return i;
        }
        return -1;
    }

    /// <summary>Espressif's ports in the ROM's (or the knob's) USB-Serial/JTAG mode.</summary>
    public static List<string> JtagPorts() => SerialPorts.OfVendor(Espressif)
        .Where(p => p.HardwareId.Contains("PID_1001", StringComparison.OrdinalIgnoreCase)).Select(p => p.Port).ToList();

    /// <summary>
    /// Flashes <paramref name="image"/> through <paramref name="port"/>: <paramref name="touch"/> for the box (its
    /// TinyUSB port, restarted into the ROM by the 1200-baud touch), else the knob's USB-Serial/JTAG port (or a ROM port
    /// already). <paramref name="progress"/>: what's happening, and 0–1. On a thread of its own.
    /// </summary>
    public static void Flash(string port, bool touch, byte[] image, Action<string, double> progress)
    {
        SerialLink link;
        if (touch)
        {
            progress(T("Restarting it into its bootloader…"), 0);
            var before = JtagPorts();
            // The touch. The app's link lets go of the port on its own thread (it may still have it for a moment: busy, try
            // again); and the box may restart into its bootloader during the open itself (4.34.0d: the port's gone, so it
            // worked: on to the bootloader's port, not "COMx isn't there").
            for (int i = 0; ; i++)
            {
                try
                {
                    using var t = SerialPorts.Open(port, 1200, rts: false);
                    Thread.Sleep(100);
                    t.SetDtr(false);
                    Thread.Sleep(100);
                    break;
                }
                catch (IOException)
                {
                    if (JtagPorts().Any(p => !before.Contains(p, StringComparer.OrdinalIgnoreCase))
                        || !SerialPorts.List().Any(p => p.Port.Equals(port, StringComparison.OrdinalIgnoreCase))) break;
                    if (i >= 25) throw;
                    Thread.Sleep(200);
                }
            }
            string? rom = null;
            for (int i = 0; i < 75 && rom == null; i++)
            {
                Thread.Sleep(200);
                rom = JtagPorts().FirstOrDefault(p => !before.Contains(p, StringComparer.OrdinalIgnoreCase));
            }
            port = rom ?? throw new IOException(T("Its bootloader's port didn't appear (try holding BOOT while plugging it in, then flash again)"));
            link = OpenRetrying(port);
        }
        else
        {
            progress(T("Restarting it into its bootloader…"), 0);
            link = OpenRetrying(port);
            // esptool's USB-Serial/JTAG reset: through (1,1), not (0,0), so the chip resets with IO0 low
            link.SetRts(false);
            link.SetDtr(false);
            Thread.Sleep(100);
            link.SetDtr(true);
            link.SetRts(false);
            Thread.Sleep(100);
            link.SetRts(true);
            link.SetDtr(false);
            link.SetRts(true);
            Thread.Sleep(100);
            link.SetDtr(false);
            link.SetRts(false);
            Thread.Sleep(400);
        }
        try
        {
            var rom = new Rom(link);
            if (!rom.Sync())
            {
                // (the port came back as a new device after the reset)
                link.Dispose();
                Thread.Sleep(1500);
                link = OpenRetrying(port);
                rom = new Rom(link);
                if (!rom.Sync()) throw new IOException(T("Its bootloader didn't answer"));
            }
            progress(T("Connected to its bootloader"), 0.02);
            rom.Command(0x0D, new byte[8]); // SPI_ATTACH (the default flash pins)
            rom.Command(0x0B, U32(0, FlashSize, 64 * 1024, 4 * 1024, 256, 0xFFFF)); // SPI_SET_PARAMS
            progress(T("Erasing…"), 0.03);
            var blank = new byte[OtaDataSize];
            Array.Fill(blank, (byte)0xFF);
            rom.Write(OtaDataAt, blank, null);
            rom.Write(AppAt, image, f => progress(F("Writing… {0:P0}", f), 0.05 + f * 0.9));
            progress(T("Checking…"), 0.96);
            string want = Convert.ToHexString(MD5.HashData(image)).ToLowerInvariant();
            string got = rom.Md5(AppAt, (uint)image.Length);
            if (got != want) throw new IOException(F("What was written doesn't match the file (MD5 {0}, not {1}): flash it again", got, want));
            // out of the bootloader: the 1200-baud touch's flag cleared (or it would stay there), then RTS resets it
            try { rom.Command(0x09, U32(ForceDownloadReg, 0, 1, 0)); } catch (IOException) { }
            link.SetDtr(false);
            link.SetRts(true);
            Thread.Sleep(200);
            link.SetRts(false);
            Thread.Sleep(200);
            progress(T("Done: it restarts"), 1);
        }
        finally { link.Dispose(); }
    }

    /// <summary>Opens the port, trying again for about 5 s (busy: still closing, or the device coming back).</summary>
    private static SerialLink OpenRetrying(string port, int baud = 115200)
    {
        for (int i = 0; ; i++)
        {
            try { return SerialPorts.Open(port, baud, rts: false); }
            catch (IOException) when (i < 25) { Thread.Sleep(200); }
            catch (IOException ex) { throw new IOException(F("{0} (a serial monitor, or another copy of Daisy's App, has it?)", ex.Message)); }
        }
    }

    private static byte[] U32(params uint[] values)
    {
        var b = new byte[values.Length * 4];
        for (int i = 0; i < values.Length; i++) BitConverter.GetBytes(values[i]).CopyTo(b, i * 4);
        return b;
    }

    /// <summary>The ROM bootloader's commands over one open port.</summary>
    private sealed class Rom(SerialLink link)
    {
        private readonly List<byte> frame = new();
        private bool inFrame, escaped;
        private readonly byte[] buffer = new byte[4096];
        private readonly Queue<byte> pending = new();

        public bool Sync()
        {
            var data = new byte[36];
            data[0] = 0x07; data[1] = 0x07; data[2] = 0x12; data[3] = 0x20;
            for (int i = 4; i < 36; i++) data[i] = 0x55;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                try
                {
                    Command(0x08, data, timeoutMs: 150);
                    // (it answers a SYNC several times: the rest dropped)
                    var until = Environment.TickCount64 + 150;
                    while (ReadFrame(until) != null) { }
                    return true;
                }
                catch (IOException) { }
                catch (TimeoutException) { }
            }
            return false;
        }

        public (uint Value, byte[] Body) Command(byte op, byte[] data, uint checksum = 0, int timeoutMs = 3000)
        {
            var packet = new byte[8 + data.Length];
            packet[1] = op;
            BitConverter.GetBytes((ushort)data.Length).CopyTo(packet, 2);
            BitConverter.GetBytes(checksum).CopyTo(packet, 4);
            data.CopyTo(packet, 8);
            link.Write(Slip(packet));
            long until = Environment.TickCount64 + timeoutMs;
            while (true)
            {
                var f = ReadFrame(until) ?? throw new TimeoutException(F("No answer to command 0x{0:X2}", op));
                if (f.Length < 8 || f[0] != 1 || f[1] != op) continue;
                var body = f[8..];
                // the ROM's status: 4 bytes at the end (status, error, 0, 0)
                int at = body.Length >= 4 ? body.Length - 4 : body.Length - 2;
                if (at < 0) throw new IOException(F("A short answer to command 0x{0:X2}", op));
                if (body[at] != 0) throw new IOException(F("Its bootloader refused command 0x{0:X2} (error 0x{1:X2})", op, body[at + 1]));
                return (BitConverter.ToUInt32(f, 4), body[..at]);
            }
        }

        /// <summary>Erases and writes <paramref name="data"/> at <paramref name="at"/>, a block at a time.</summary>
        public void Write(uint at, byte[] data, Action<double>? progress)
        {
            uint blocks = (uint)((data.Length + Block - 1) / Block);
            // (erasing takes a while: up to 30 s a megabyte)
            int eraseMs = (int)Math.Max(10_000, data.Length / (1024.0 * 1024) * 30_000);
            Command(0x02, U32((uint)data.Length, blocks, Block, at, 0), timeoutMs: eraseMs); // FLASH_BEGIN (not encrypted)
            var chunk = new byte[Block];
            for (uint seq = 0; seq < blocks; seq++)
            {
                int from = (int)(seq * Block), n = Math.Min((int)Block, data.Length - from);
                Array.Fill(chunk, (byte)0xFF);
                Array.Copy(data, from, chunk, 0, n);
                byte sum = 0xEF;
                foreach (var b in chunk) sum ^= b;
                var packet = new byte[16 + Block];
                U32(Block, seq, 0, 0).CopyTo(packet, 0);
                chunk.CopyTo(packet, 16);
                Command(0x03, packet, sum, timeoutMs: 5000); // FLASH_DATA
                if (seq % 16 == 0 || seq == blocks - 1) progress?.Invoke((seq + 1) / (double)blocks);
            }
        }

        public string Md5(uint at, uint size)
        {
            var (_, body) = Command(0x13, U32(at, size, 0, 0), timeoutMs: 20_000);
            return body.Length == 32 ? Encoding.ASCII.GetString(body).ToLowerInvariant() : Convert.ToHexString(body).ToLowerInvariant();
        }

        private static byte[] Slip(byte[] packet)
        {
            var o = new List<byte>(packet.Length + 16) { 0xC0 };
            foreach (var b in packet)
                if (b == 0xC0) { o.Add(0xDB); o.Add(0xDC); }
                else if (b == 0xDB) { o.Add(0xDB); o.Add(0xDD); }
                else o.Add(b);
            o.Add(0xC0);
            return o.ToArray();
        }

        /// <summary>The next SLIP frame, or null at <paramref name="until"/> (Environment.TickCount64).</summary>
        private byte[]? ReadFrame(long until)
        {
            while (true)
            {
                while (pending.Count > 0)
                {
                    byte b = pending.Dequeue();
                    if (!inFrame) { if (b == 0xC0) { inFrame = true; frame.Clear(); } continue; }
                    if (escaped) { frame.Add(b == 0xDC ? (byte)0xC0 : b == 0xDD ? (byte)0xDB : b); escaped = false; continue; }
                    if (b == 0xDB) { escaped = true; continue; }
                    if (b == 0xC0)
                    {
                        // (an empty frame: the end of one and the start of the next)
                        if (frame.Count == 0) continue;
                        inFrame = false;
                        return frame.ToArray();
                    }
                    frame.Add(b);
                }
                if (Environment.TickCount64 > until) return null;
                int n = link.Read(buffer);
                for (int i = 0; i < n; i++) pending.Enqueue(buffer[i]);
            }
        }
    }
}
