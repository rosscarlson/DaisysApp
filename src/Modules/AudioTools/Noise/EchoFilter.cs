using System.Numerics;

namespace DaisysApp.Applets.AudioTools.Noise;

/// <summary>
/// Audio → Noise's own echo canceller (since 4.35.1l): it learns how the speakers' left and right reach the mic (up to
/// about 270 ms, a partitioned frequency-domain Kalman filter) and subtracts that. Subtracting can't mute a voice, unlike
/// WebRTC's AEC3, which turns the mic down while it thinks it hears the game. What's left of the game is turned down a
/// little per frequency, never by more than <c>floor</c>. Not thread-safe; adds 512 samples of delay.
/// </summary>
internal sealed class EchoFilter
{
    private const int B = 512, N = 1024, Bins = B + 1, Parts = 25, Channels = 2;
    private const float Forget = 0.9995f;

    private readonly float floor;
    private readonly Fft fft = new(N);
    // the speakers' spectra, the paths learnt and how sure of them it is: [channel * Parts + part][bin]
    private readonly float[][] xr = Make(), xi = Make(), wr = Make(), wi = Make(), p = Make();
    private readonly float[] near = new float[Bins], power = new float[Bins], gain = new float[Bins];
    private readonly float[] er = new float[N], ei = new float[N], tr = new float[N], ti = new float[N], yr = new float[N], yi = new float[N];
    private readonly float[] window = new float[N], residual = new float[N], overlap = new float[B];
    private readonly float[][] last = { new float[N], new float[N] };
    private readonly float[] mic = new float[B], ready = new float[B];
    private int fill, newest, constrain, worse;
    private double micEnergy, leftEnergy;

    /// <param name="floor">The most what's left may be turned down, as a gain (1 = never).</param>
    public EchoFilter(float floor)
    {
        this.floor = floor;
        for (int i = 0; i < N; i++) window[i] = MathF.Sin(MathF.PI * (i + 0.5f) / N);
        Array.Fill(gain, 1f);
        Forgo();
        Array.Fill(near, 1e-3f);
    }

    private static float[][] Make() => Enumerable.Range(0, Channels * Parts).Select(_ => new float[Bins]).ToArray();

    /// <summary>Learns again from nothing.</summary>
    private void Forgo()
    {
        for (int i = 0; i < Channels * Parts; i++)
        {
            Array.Clear(wr[i]);
            Array.Clear(wi[i]);
            Array.Fill(p[i], 0.1f * MathF.Exp(-(i % Parts) / 8f));
        }
        worse = 0;
    }

    /// <summary>The mic's samples less the speakers', in place.</summary>
    public void Process(float[] samples, float[] left, float[] right)
    {
        for (int i = 0; i < samples.Length; i++)
        {
            mic[fill] = samples[i];
            last[0][B + fill] = left[i];
            last[1][B + fill] = right[i];
            samples[i] = ready[fill];
            if (++fill == B)
            {
                fill = 0;
                Block();
            }
        }
    }

    private void Block()
    {
        newest = (newest + Parts - 1) % Parts;
        Array.Copy(last[0], tr, N);
        Array.Copy(last[1], ti, N);
        fft.Forward(tr, ti);
        Split(xr[newest], xi[newest], xr[Parts + newest], xi[Parts + newest]);
        for (int c = 0; c < Channels; c++) Array.Copy(last[c], B, last[c], 0, B);

        // the echo expected, and the mic without it
        Array.Clear(yr);
        Array.Clear(yi);
        Array.Clear(power);
        for (int c = 0; c < Channels; c++)
            for (int k = 0; k < Parts; k++)
            {
                float[] a = xr[c * Parts + (newest + k) % Parts], b = xi[c * Parts + (newest + k) % Parts], u = wr[c * Parts + k], v = wi[c * Parts + k], q = p[c * Parts + k];
                int f = 0;
                for (int n = Vector<float>.Count; f + n <= Bins; f += n)
                {
                    Vector<float> A = new(a, f), Bv = new(b, f), U = new(u, f), V = new(v, f);
                    (new Vector<float>(yr, f) + A * U - Bv * V).CopyTo(yr, f);
                    (new Vector<float>(yi, f) + A * V + Bv * U).CopyTo(yi, f);
                    (new Vector<float>(power, f) + new Vector<float>(q, f) * (A * A + Bv * Bv)).CopyTo(power, f);
                }
                for (; f < Bins; f++)
                {
                    yr[f] += a[f] * u[f] - b[f] * v[f];
                    yi[f] += a[f] * v[f] + b[f] * u[f];
                    power[f] += q[f] * (a[f] * a[f] + b[f] * b[f]);
                }
            }
        Mirror(yr, yi);
        fft.Inverse(yr, yi);
        Array.Clear(er, 0, B);
        Array.Clear(ei);
        double before = 0, after = 0;
        for (int i = 0; i < B; i++)
        {
            float x = mic[i] - yr[B + i];
            er[B + i] = x;
            before += mic[i] * mic[i];
            after += x * x;
        }
        micEnergy = 0.8 * micEnergy + 0.2 * before;
        leftEnergy = 0.8 * leftEnergy + 0.2 * after;
        // (adding to the mic instead of taking out, as when the paths change at once: the mic as it is meanwhile, and
        // after a third of a second it starts over)
        bool wrong = leftEnergy > 1.5 * micEnergy + 1e-7 || !double.IsFinite(leftEnergy);
        worse = wrong ? worse + 1 : 0;
        Array.Copy(residual, B, residual, 0, B);
        Array.Copy(wrong ? mic : er, wrong ? 0 : B, residual, B, B);
        if (worse > 30)
        {
            Forgo();
            micEnergy = leftEnergy = 0;
        }
        fft.Forward(er, ei);

        // learning: fast where it's unsure, hardly at all while something else (a voice) is loud
        for (int f = 0; f < Bins; f++)
        {
            float e = er[f] * er[f] + ei[f] * ei[f];
            near[f] = 0.8f * near[f] + 0.2f * e;
        }
        constrain = (constrain + 1) % 5;
        for (int c = 0; c < Channels; c++)
            for (int k = 0; k < Parts; k++)
            {
                float[] a = xr[c * Parts + (newest + k) % Parts], b = xi[c * Parts + (newest + k) % Parts], u = wr[c * Parts + k], v = wi[c * Parts + k], q = p[c * Parts + k];
                int f = 0;
                Vector<float> half = new(0.5f), tiny = new(1e-6f), one = Vector<float>.One, hold = new(Forget * Forget), grow = new(1 - Forget * Forget);
                for (int n = Vector<float>.Count; f + n <= Bins; f += n)
                {
                    Vector<float> A = new(a, f), Bv = new(b, f), U = new(u, f), V = new(v, f), Q = new(q, f), Er = new(er, f), Ei = new(ei, f);
                    var M = Q / (half * new Vector<float>(power, f) + new Vector<float>(near, f) + tiny);
                    U += M * (A * Er + Bv * Ei);
                    V += M * (A * Ei - Bv * Er);
                    var keep = Vector.Max(one - half * M * (A * A + Bv * Bv), Vector<float>.Zero);
                    U.CopyTo(u, f);
                    V.CopyTo(v, f);
                    (hold * keep * Q + grow * (U * U + V * V)).CopyTo(q, f);
                }
                for (; f < Bins; f++)
                {
                    float m = q[f] / (0.5f * power[f] + near[f] + 1e-6f);
                    u[f] += m * (a[f] * er[f] + b[f] * ei[f]);
                    v[f] += m * (a[f] * ei[f] - b[f] * er[f]);
                    float keep = 1 - 0.5f * m * (a[f] * a[f] + b[f] * b[f]);
                    q[f] = Forget * Forget * Math.Max(keep, 0) * q[f] + (1 - Forget * Forget) * (u[f] * u[f] + v[f] * v[f]);
                }
            }
        for (int k = constrain; k < Parts; k += 5) Constrain(k);

        Rest();
    }

    /// <summary>A part's path is half the transform long: the other half cleared (a few parts a block), left and right in one
    /// transform.</summary>
    private void Constrain(int part)
    {
        float[] u = wr[part], v = wi[part], w = wr[Parts + part], z = wi[Parts + part];
        v[0] = v[B] = z[0] = z[B] = 0;
        for (int f = 0; f < Bins; f++)
        {
            tr[f] = u[f] - z[f];
            ti[f] = v[f] + w[f];
        }
        for (int f = 1; f < B; f++)
        {
            tr[N - f] = u[f] + z[f];
            ti[N - f] = w[f] - v[f];
        }
        fft.Inverse(tr, ti);
        Array.Clear(tr, B, B);
        Array.Clear(ti, B, B);
        fft.Forward(tr, ti);
        Split(u, v, w, z);
    }

    /// <summary>The spectra of two real signals transformed as one complex one (in tr, ti).</summary>
    private void Split(float[] ar, float[] ai, float[] br, float[] bi)
    {
        for (int f = 0; f < Bins; f++)
        {
            int g = (N - f) % N;
            ar[f] = 0.5f * (tr[f] + tr[g]);
            ai[f] = 0.5f * (ti[f] - ti[g]);
            br[f] = 0.5f * (ti[f] + ti[g]);
            bi[f] = 0.5f * (tr[g] - tr[f]);
        }
    }

    /// <summary>What's left of the game, by how unsure the paths are, turned down (overlapping windows).</summary>
    private void Rest()
    {
        for (int i = 0; i < N; i++) tr[i] = residual[i] * window[i];
        Array.Clear(ti);
        fft.Forward(tr, ti);
        for (int f = 0; f < Bins; f++)
        {
            // (the window halves the power, as half the block in the learning's transform was empty)
            float e = tr[f] * tr[f] + ti[f] * ti[f], left = power[f];
            float g = Math.Clamp(1 - left / (e + 1e-9f), floor, 1);
            gain[f] = g > gain[f] ? 0.3f * gain[f] + 0.7f * g : 0.6f * gain[f] + 0.4f * g;
        }
        for (int f = 0; f < Bins; f++)
        {
            float g = (gain[Math.Max(f - 1, 0)] + 2 * gain[f] + gain[Math.Min(f + 1, B)]) / 4;
            tr[f] *= g;
            ti[f] *= g;
        }
        Mirror(tr, ti);
        fft.Inverse(tr, ti);
        for (int i = 0; i < B; i++)
        {
            ready[i] = overlap[i] + tr[i] * window[i];
            overlap[i] = tr[B + i] * window[B + i];
        }
    }

    private static void Mirror(float[] re, float[] im)
    {
        im[0] = im[B] = 0;
        for (int f = 1; f < B; f++)
        {
            re[N - f] = re[f];
            im[N - f] = -im[f];
        }
    }

    /// <summary>A radix-2 transform (Forward unscaled, Inverse by 1/n).</summary>
    private sealed class Fft
    {
        private readonly int n;
        private readonly int[] swap;
        private readonly float[] cos, sin;

        public Fft(int n)
        {
            this.n = n;
            swap = new int[n];
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                swap[i] = j ^= bit;
            }
            // (each stage's after the last's: the stage of half h starts at h)
            cos = new float[n];
            sin = new float[n];
            for (int half = 1; half < n; half <<= 1)
                for (int k = 0; k < half; k++)
                {
                    cos[half + k] = (float)Math.Cos(Math.PI * k / half);
                    sin[half + k] = (float)-Math.Sin(Math.PI * k / half);
                }
        }

        public void Inverse(float[] re, float[] im)
        {
            Forward(im, re); // (swapped, it runs backwards)
            float s = 1f / n;
            for (int i = 0; i < n; i++)
            {
                re[i] *= s;
                im[i] *= s;
            }
        }

        public void Forward(float[] re, float[] im)
        {
            for (int i = 1; i < n; i++)
                if (i < swap[i])
                {
                    (re[i], re[swap[i]]) = (re[swap[i]], re[i]);
                    (im[i], im[swap[i]]) = (im[swap[i]], im[i]);
                }
            int wide = Vector<float>.Count;
            for (int half = 1; half < n; half <<= 1)
                for (int at = 0; at < n; at += 2 * half)
                {
                    int k = 0;
                    for (; k + wide <= half; k += wide)
                    {
                        int a = at + k, b = a + half;
                        Vector<float> c = new(cos, half + k), s = new(sin, half + k), x = new(re, b), y = new(im, b), p = new(re, a), q = new(im, a);
                        Vector<float> r = x * c - y * s, m = x * s + y * c;
                        (p - r).CopyTo(re, b);
                        (q - m).CopyTo(im, b);
                        (p + r).CopyTo(re, a);
                        (q + m).CopyTo(im, a);
                    }
                    for (; k < half; k++)
                    {
                        int a = at + k, b = a + half;
                        float c = cos[half + k], s = sin[half + k], r = re[b] * c - im[b] * s, m = re[b] * s + im[b] * c;
                        re[b] = re[a] - r;
                        im[b] = im[a] - m;
                        re[a] += r;
                        im[a] += m;
                    }
                }
        }
    }
}
