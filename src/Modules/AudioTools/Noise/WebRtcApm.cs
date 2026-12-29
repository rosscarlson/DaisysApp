using System.IO;
using System.Runtime.InteropServices;

namespace DaisysApp.Applets.AudioTools.Noise;

/// <summary>
/// WebRTC's audio processing (the echo canceller AEC3, noise suppression, gain), as Chrome and Discord use it, through
/// webrtc-apm.dll beside the module (SoundFlow.Extensions.WebRtc.Apm's build of PulseAudio's webrtc-audio-processing,
/// BSD-3; its C functions). Mono, 10 ms frames at each side's own rate (it resamples inside). The render side (what's
/// played) and the capture side (the mic) may be fed from different threads: it locks each itself.
/// </summary>
internal sealed unsafe class WebRtcApm : IDisposable
{
    private static nint lib;
    private static delegate* unmanaged<nint> create;
    private static delegate* unmanaged<nint, void> destroy;
    private static delegate* unmanaged<nint> configCreate;
    private static delegate* unmanaged<nint, void> configDestroy;
    private static delegate* unmanaged<nint, int, int, void> setEcho;
    private static delegate* unmanaged<nint, int, int, void> setNoise;
    private static delegate* unmanaged<nint, int, void> setGain2;
    private static delegate* unmanaged<nint, int, void> setHighPass;
    private static delegate* unmanaged<nint, nint, int> applyConfig;
    private static delegate* unmanaged<int, nuint, nint> streamCreate;
    private static delegate* unmanaged<nint, void> streamDestroy;
    private static delegate* unmanaged<nint, float**, nint, nint, float**, int> processStream;
    private static delegate* unmanaged<nint, float**, nint, nint, float**, int> processReverse;
    private static delegate* unmanaged<nint, int, void> setDelay;

    /// <summary>AEC3's suppressor by <see cref="NoiseSettings.KeepVoice"/>: null as it comes, which mutes a voice as loud as
    /// the game most of the time. Its "someone's talking" mode is made to notice a voice under a loud game, and to turn
    /// down far less while it does (chosen by simulation: CLAUDE.md, 4.34.0j). Numbers under 1 need their 0.</summary>
    private static readonly string?[] Tunings =
    {
        null,
        Tuning(nearTransparent: "1.5", nearSuppress: "3", enter: "1", exit: "10", hold: 75, trigger: 4),
        Tuning(nearTransparent: "3", nearSuppress: "6", enter: "2", exit: "20", hold: 50, trigger: 2),
    };
    private static readonly nint[] tuningTexts = new nint[Tunings.Length];
    private static nint* tuningSlot;

    private static string Tuning(string nearTransparent, string nearSuppress, string enter, string exit, int hold, int trigger) =>
        "WebRTC-Aec3SuppressorTuningOverride/"
        + "normal_tuning_mask_lf_enr_transparent:0.3,normal_tuning_mask_lf_enr_suppress:0.4,"
        + "normal_tuning_mask_hf_enr_transparent:0.3,normal_tuning_mask_hf_enr_suppress:0.4,"
        + $"nearend_tuning_mask_lf_enr_transparent:{nearTransparent},nearend_tuning_mask_lf_enr_suppress:{nearSuppress},"
        + $"nearend_tuning_mask_hf_enr_transparent:{nearTransparent},nearend_tuning_mask_hf_enr_suppress:{nearSuppress},"
        + "normal_tuning_max_inc_factor:4,nearend_tuning_max_inc_factor:4,"
        + $"dominant_nearend_detection_enr_threshold:{enter},dominant_nearend_detection_enr_exit_threshold:{exit},"
        + $"dominant_nearend_detection_snr_threshold:10,dominant_nearend_detection_hold_duration:{hold},"
        + $"dominant_nearend_detection_trigger_threshold:{trigger}/";

    private nint apm, captureConfig, renderConfig;
    private readonly float[] renderOut;

    public int CaptureFrame { get; }
    public int RenderFrame { get; }

    /// <param name="noise">-1 off, else 0–3: low, moderate, high, very high.</param>
    /// <param name="keepVoice">0 off, 1 balanced, 2 most.</param>
    public WebRtcApm(int captureRate, int renderRate, int noise, bool autoGain, int keepVoice = 0)
    {
        Load();
        Tune(Math.Clamp(keepVoice, 0, Tunings.Length - 1));
        CaptureFrame = captureRate / 100;
        RenderFrame = renderRate / 100;
        renderOut = new float[RenderFrame];
        apm = create();
        if (apm == 0) throw new InvalidOperationException("webrtc-apm couldn't start");
        nint config = configCreate();
        try
        {
            setEcho(config, 1, 0);
            setNoise(config, noise >= 0 ? 1 : 0, Math.Clamp(noise, 0, 3));
            setGain2(config, autoGain ? 1 : 0);
            setHighPass(config, 1);
            int r = applyConfig(apm, config);
            if (r != 0) throw new InvalidOperationException($"webrtc-apm's settings: error {r}");
        }
        finally { configDestroy(config); }
        captureConfig = streamCreate(captureRate, 1);
        renderConfig = streamCreate(renderRate, 1);
    }

    /// <summary>Cleans one 10 ms frame of the mic (<see cref="CaptureFrame"/> samples, -1…1) into <paramref name="output"/>.</summary>
    public int ProcessCapture(float[] input, float[] output)
    {
        fixed (float* i = input, o = output)
        {
            float* ip = i, op = o;
            setDelay(apm, 0);
            return processStream(apm, &ip, captureConfig, captureConfig, &op);
        }
    }

    /// <summary>Tells it one 10 ms frame of what's being played (<see cref="RenderFrame"/> samples).</summary>
    public int ProcessRender(float[] frame)
    {
        fixed (float* i = frame, o = renderOut)
        {
            float* ip = i, op = o;
            return processReverse(apm, &ip, renderConfig, renderConfig, &op);
        }
    }

    public void Dispose()
    {
        if (apm != 0) destroy(apm);
        if (captureConfig != 0) streamDestroy(captureConfig);
        if (renderConfig != 0) streamDestroy(renderConfig);
        apm = captureConfig = renderConfig = 0;
    }

    /// <summary>
    /// Sets the text of WebRTC's "field trials", its own way to tune AEC3, which its C functions leave out: the one
    /// pointer its lookup reads, found from that lookup's first load instruction (this DLL's: another version doesn't
    /// match, and it runs untuned). Read when a canceller is created; the texts stay allocated, as it keeps the pointer.
    /// </summary>
    private static void Tune(int keepVoice)
    {
        if (tuningSlot == null)
        {
            if (keepVoice > 0) Logging.Log.Here.Warn("Audio → Noise: this webrtc-apm.dll can't be tuned: Keep my voice does nothing");
            return;
        }
        if (Tunings[keepVoice] is { } text && tuningTexts[keepVoice] == 0) tuningTexts[keepVoice] = Marshal.StringToHGlobalAnsi(text);
        *tuningSlot = tuningTexts[keepVoice];
    }

    private const long TuningDllSize = 4266236;
    private const int TuningLookup = 0x8DD00;     // mov r14, [rip + disp32]

    private static nint* FindTuningSlot(nint dll, string path)
    {
        if (new FileInfo(path).Length != TuningDllSize) return null;
        byte* code = (byte*)dll + TuningLookup;
        if (code[0] != 0x4C || code[1] != 0x8B || code[2] != 0x35 || *(int*)(code + 3) != 0x17D699) return null;
        return (nint*)(code + 7 + *(int*)(code + 3));
    }

    private static void Load()
    {
        if (lib != 0) return;
        string path = Path.Combine(Path.GetDirectoryName(typeof(WebRtcApm).Assembly.Location)!, "webrtc-apm.dll");
        var h = NativeLibrary.Load(path);
        nint Export(string name) => NativeLibrary.GetExport(h, name);
        create = (delegate* unmanaged<nint>)Export("webrtc_apm_create");
        destroy = (delegate* unmanaged<nint, void>)Export("webrtc_apm_destroy");
        configCreate = (delegate* unmanaged<nint>)Export("webrtc_apm_config_create");
        configDestroy = (delegate* unmanaged<nint, void>)Export("webrtc_apm_config_destroy");
        setEcho = (delegate* unmanaged<nint, int, int, void>)Export("webrtc_apm_config_set_echo_canceller");
        setNoise = (delegate* unmanaged<nint, int, int, void>)Export("webrtc_apm_config_set_noise_suppression");
        setGain2 = (delegate* unmanaged<nint, int, void>)Export("webrtc_apm_config_set_gain_controller2");
        setHighPass = (delegate* unmanaged<nint, int, void>)Export("webrtc_apm_config_set_high_pass_filter");
        applyConfig = (delegate* unmanaged<nint, nint, int>)Export("webrtc_apm_apply_config");
        streamCreate = (delegate* unmanaged<int, nuint, nint>)Export("webrtc_apm_stream_config_create");
        streamDestroy = (delegate* unmanaged<nint, void>)Export("webrtc_apm_stream_config_destroy");
        processStream = (delegate* unmanaged<nint, float**, nint, nint, float**, int>)Export("webrtc_apm_process_stream");
        processReverse = (delegate* unmanaged<nint, float**, nint, nint, float**, int>)Export("webrtc_apm_process_reverse_stream");
        setDelay = (delegate* unmanaged<nint, int, void>)Export("webrtc_apm_set_stream_delay_ms");
        tuningSlot = FindTuningSlot(h, path);
        lib = h;
    }
}
