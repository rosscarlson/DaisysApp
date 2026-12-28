namespace DaisysApp.Applets.AudioTools.Noise;

/// <summary>
/// A mic's channels as one: the average of those that carry it. An interface gives a mic on one input as stereo with
/// the other side empty, and averaging that in would halve it. Chosen only while there's sound (a quiet room's hiss is
/// alike on both sides) and faded over 10 ms, so a change doesn't click.
/// </summary>
internal sealed class ChannelPick
{
    private const float Loud = 0.01f;     // -40 dBFS: enough to tell a mic from an empty input
    private const float Empty = 0.1f;     // 20 dB under the loudest channel
    private readonly float[] held, weight, target, peak;
    private readonly float decay, fade;
    private readonly int block;
    private int seen;

    public ChannelPick(int channels, int rate)
    {
        held = new float[channels];
        peak = new float[channels];
        weight = new float[channels];
        target = new float[channels];
        Array.Fill(weight, 1f / channels);
        Array.Fill(target, 1f / channels);
        block = rate / 100;
        fade = 1f / block;
        decay = 0.999f;     // per 10 ms: 10 s to a third, so a second person on the other input soon counts
    }

    /// <summary>One sample of each channel, as one.</summary>
    public float Mix(ReadOnlySpan<float> samples)
    {
        float sum = 0;
        for (int c = 0; c < weight.Length; c++)
        {
            float x = samples[c], d = target[c] - weight[c];
            peak[c] = Math.Max(peak[c], Math.Abs(x));
            if (d != 0) weight[c] = Math.Abs(d) <= fade ? target[c] : weight[c] + Math.Sign(d) * fade;
            sum += x * weight[c];
        }
        if (++seen == block) Choose();
        return sum;
    }

    private void Choose()
    {
        seen = 0;
        float now = 0, most = 0;
        for (int c = 0; c < held.Length; c++)
        {
            now = Math.Max(now, peak[c]);
            held[c] = Math.Max(held[c] * decay, peak[c]);
            most = Math.Max(most, held[c]);
            peak[c] = 0;
        }
        if (now < Loud) return;
        int used = 0;
        foreach (float h in held) if (h >= most * Empty) used++;
        for (int c = 0; c < held.Length; c++) target[c] = held[c] >= most * Empty ? 1f / used : 0;
    }
}
