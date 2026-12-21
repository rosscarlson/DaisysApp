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

    private nint apm, captureConfig, renderConfig;
    private readonly float[] renderOut;

    public int CaptureFrame { get; }
    public int RenderFrame { get; }

    /// <param name="noise">-1 off, else 0–3: low, moderate, high, very high.</param>
    public WebRtcApm(int captureRate, int renderRate, int noise, bool autoGain)
    {
        Load();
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
        lib = h;
    }
}
