using System.IO;
using DaisysApp.Shared.Audio;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using SoundTouch;

namespace DaisysApp.Applets.Music.Tracker;

/// <summary>
/// Plays a split song: every instrument's WAV read in step and mixed at its own volume (muted, soloed), then through
/// SoundTouch when the tempo or pitch isn't the song's, out through WASAPI. One lock for the audio thread and the UI's
/// seeks. Volumes change smoothly across a buffer, so a slider or mute never clicks.
/// </summary>
public sealed class StemPlayer : IDisposable
{
    private readonly object gate = new();
    private Mixer? mixer;
    private Touch? touch;
    private WasapiOut? output;
    private string? device;

    public Song? Song { get; private set; }
    public bool IsPlaying => output?.PlaybackState == PlaybackState.Playing;
    public double Duration => Song?.Duration ?? 0;

    /// <summary>Where it's playing, in the song's seconds (what's been mixed: a moment ahead of what's heard).</summary>
    public double Position
    {
        get { lock (gate) return mixer == null ? 0 : mixer.Frame / (double)SeparateTask.Rate; }
        set { lock (gate) { mixer?.Seek((long)(Math.Clamp(value, 0, Duration) * SeparateTask.Rate)); touch?.Clear(); } }
    }

    public double Master { get; set; } = 1.0;

    /// <summary>The speed, 1 = the song's (the pitch stays where it is).</summary>
    public double Tempo { get => tempo; set { lock (gate) tempo = value; } }
    private double tempo = 1;

    /// <summary>The pitch in semitones (with cents as its fraction), 0 = the song's.</summary>
    public double Semitones { get => semitones; set { lock (gate) semitones = value; } }
    private double semitones;

    /// <summary>Raised on the audio thread when the song plays to its end (not when it loops).</summary>
    public event Action? Ended;

    /// <summary>Opens a song's instruments, stopped at its start (the last one closes).</summary>
    public void Open(Song song)
    {
        Close();
        lock (gate)
        {
            Song = song;
            mixer = new Mixer(song, this);
            touch = new Touch(mixer, this);
        }
    }

    public void Close()
    {
        Stop();
        lock (gate)
        {
            mixer?.Dispose();
            mixer = null;
            touch = null;
            Song = null;
        }
    }

    /// <summary>Plays on <paramref name="deviceId"/> (null: the app's output, Settings → General → Audio).</summary>
    public void Play(string? deviceId)
    {
        if (touch == null) return;
        if (Position >= Duration - 0.05) Position = Song?.Loop == true && Song.LoopStart >= 0 ? Song.LoopStart : 0;
        string? id = deviceId ?? AppAudio.Output;
        if (output == null || id != device)
        {
            Stop();
            var enumerator = new MMDeviceEnumerator();
            var dev = id != null ? TryGet(enumerator, id) : null;
            dev ??= enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            output = new WasapiOut(dev, AudioClientShareMode.Shared, true, 80);
            output.Init(touch);
            device = id;
            Logging.Log.Here.Info($"Music → Tracker: playing on {dev.FriendlyName}");
        }
        output.Play();
    }

    private static MMDevice? TryGet(MMDeviceEnumerator e, string id)
    {
        try { return e.GetDevice(id); } catch { return null; }
    }

    public void Pause() => output?.Pause();

    public void Stop()
    {
        var o = output;
        output = null;
        device = null;
        if (o == null) return;
        try { o.Stop(); } catch { }
        o.Dispose();
    }

    public void Dispose() => Close();

    // ---------------------------------------------------------------- the mix

    /// <summary>The instruments, read in step from their WAVs (16-bit stereo), each at its volume, as 44.1 kHz float.</summary>
    private sealed class Mixer : IDisposable
    {
        private readonly Song song;
        private readonly StemPlayer player;
        private readonly FileStream[] files;
        private readonly int[] stems;
        private readonly long dataStart;
        private readonly float[] gains;
        private byte[] raw = new byte[16384];
        public long Frame;

        public Mixer(Song song, StemPlayer player)
        {
            this.song = song;
            this.player = player;
            // (a song whose sax couldn't be made plays without it)
            stems = Enumerable.Range(0, Stems.All.Length).Where(i => File.Exists(Path.Combine(song.Folder, Stems.All[i].Id + ".wav"))).ToArray();
            files = stems.Select(i => new FileStream(Path.Combine(song.Folder, Stems.All[i].Id + ".wav"), FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16)).ToArray();
            dataStart = FindData(files[0]);
            gains = new float[files.Length];
            for (int i = 0; i < gains.Length; i++) gains[i] = Target(i);
            Seek(0);
        }

        /// <summary>Where the samples start in the files (all written alike): after the RIFF "data" chunk's header.</summary>
        private static long FindData(FileStream f)
        {
            var r = new BinaryReader(f);
            f.Position = 12;
            while (f.Position + 8 <= f.Length)
            {
                string id = new string(r.ReadChars(4));
                int size = r.ReadInt32();
                if (id == "data") return f.Position;
                f.Position += size + (size & 1);
            }
            throw new InvalidDataException("No samples in " + f.Name);
        }

        public void Seek(long frame)
        {
            Frame = Math.Clamp(frame, 0, song.Frames);
            foreach (var f in files) f.Position = dataStart + Frame * 4;
        }

        /// <summary>An instrument's volume now: its slider, muted, or out of a solo, times the master.</summary>
        private float Target(int i)
        {
            string id = Stems.All[stems[i]].Id;
            if (song.Solo.Count > 0 ? !song.Solo.Contains(id) : song.Muted.Contains(id)) return 0;
            return (float)(song.Volume(id) * player.Master);
        }

        /// <summary>Fills <paramref name="buffer"/> with up to <paramref name="frames"/> frames (looping A–B); 0 at the end.</summary>
        public int Read(float[] buffer, int frames)
        {
            int written = 0;
            while (written < frames)
            {
                long end = song.Frames;
                long loopStart = (long)(song.LoopStart * SeparateTask.Rate), loopEnd = (long)(song.LoopEnd * SeparateTask.Rate);
                bool looping = song.Loop && song.LoopStart >= 0 && loopEnd > loopStart + 2205;
                if (looping && Frame >= loopEnd) { Seek(loopStart); continue; }
                if (looping && Frame < loopEnd) end = loopEnd;
                int n = (int)Math.Min(frames - written, end - Frame);
                if (n <= 0) break;
                Mix(buffer, written, n);
                written += n;
                Frame += n;
            }
            return written;
        }

        private void Mix(float[] buffer, int at, int frames)
        {
            int bytes = frames * 4;
            if (raw.Length < bytes) raw = new byte[bytes];
            Array.Clear(buffer, at * 2, frames * 2);
            for (int s = 0; s < files.Length; s++)
            {
                int got = 0;
                while (got < bytes) { int r = files[s].Read(raw, got, bytes - got); if (r <= 0) break; got += r; }
                if (got < bytes) Array.Clear(raw, got, bytes - got);
                float from = gains[s], to = Target(s);
                gains[s] = to;
                if (from == 0 && to == 0) continue;
                float step = (to - from) / frames;
                var samples = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, short>(raw.AsSpan(0, bytes));
                for (int i = 0; i < frames; i++)
                {
                    float g = (from + step * i) / 32768f;
                    buffer[(at + i) * 2] += samples[2 * i] * g;
                    buffer[(at + i) * 2 + 1] += samples[2 * i + 1] * g;
                }
            }
        }

        public void Dispose()
        {
            foreach (var f in files) f.Dispose();
        }
    }

    // ---------------------------------------------------------------- tempo and pitch

    /// <summary>What WASAPI reads: the mix, through SoundTouch when the tempo or pitch is changed.</summary>
    private sealed class Touch : ISampleProvider
    {
        private readonly Mixer mixer;
        private readonly StemPlayer player;
        private readonly SoundTouchProcessor processor = new() { Channels = 2, SampleRate = SeparateTask.Rate };
        private float[] input = new float[8192], work = new float[8192];
        private bool active, ended;

        public Touch(Mixer mixer, StemPlayer player)
        {
            this.mixer = mixer;
            this.player = player;
            processor.SetSetting(SettingId.UseQuickSeek, 0);
            processor.SetSetting(SettingId.UseAntiAliasFilter, 1);
        }

        public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(SeparateTask.Rate, 2);

        public void Clear()
        {
            processor.Clear();
            ended = false;
        }

        /// <remarks>
        /// WASAPI's <paramref name="buffer"/> is NAudio's WaveBuffer: a byte[] seen as a float[], so Array.Clear and
        /// Array.Copy on it count bytes, not floats (that left 3/4 of the last buffer in, mixed over: a buzz). Everything
        /// is made in <see cref="work"/> and copied over as a span.
        /// </remarks>
        public int Read(float[] buffer, int offset, int count)
        {
            int frames = count / 2, got;
            bool reachedEnd;
            if (work.Length < frames * 2) work = new float[frames * 2];
            lock (player.gate)
            {
                bool change = Math.Abs(player.tempo - 1) > 0.001 || Math.Abs(player.semitones) > 0.001;
                if (change != active) { processor.Clear(); active = change; }
                if (!active)
                {
                    got = mixer.Read(work, frames);
                    reachedEnd = got < frames;
                }
                else
                {
                    processor.Tempo = player.tempo;
                    processor.PitchSemiTones = player.semitones;
                    got = 0;
                    reachedEnd = false;
                    while (got < frames)
                    {
                        got += processor.ReceiveSamples(work.AsSpan(got * 2, (frames - got) * 2), frames - got);
                        if (got >= frames) break;
                        if (ended) { reachedEnd = true; break; }
                        int n = mixer.Read(input, input.Length / 2);
                        if (n == 0) { processor.Flush(); ended = true; continue; }
                        processor.PutSamples(input.AsSpan(0, n * 2), n);
                    }
                }
            }
            work.AsSpan(got * 2, (frames - got) * 2).Clear();
            work.AsSpan(0, frames * 2).CopyTo(buffer.AsSpan(offset, frames * 2));
            if (reachedEnd)
            {
                // (stopping from the audio thread would wait on itself)
                ThreadPool.QueueUserWorkItem(_ => player.Ended?.Invoke());
                return got * 2;
            }
            return count;
        }
    }
}
