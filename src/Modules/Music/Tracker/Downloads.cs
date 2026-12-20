using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using DaisysApp.Shared.Network;

namespace DaisysApp.Applets.Music.Tracker;

/// <summary>A file fetched from the web, checked against its SHA-256, with its progress (bytes so far, of the size).</summary>
public static class Download
{
    public static async Task File(string url, string path, string? sha256, Action<long, long>? progress, CancellationToken cancel)
    {
        using var http = Http.Client(TimeSpan.FromHours(2));
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancel);
        response.EnsureSuccessStatusCode();
        long total = response.Content.Headers.ContentLength ?? -1;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string part = path + ".part";
        using (var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
        {
            await using (var source = await response.Content.ReadAsStreamAsync(cancel))
            await using (var file = System.IO.File.Create(part))
            {
                var buffer = new byte[1 << 20];
                long done = 0;
                int n;
                while ((n = await source.ReadAsync(buffer, cancel)) > 0)
                {
                    await file.WriteAsync(buffer.AsMemory(0, n), cancel);
                    hash.AppendData(buffer, 0, n);
                    done += n;
                    progress?.Invoke(done, total);
                }
            }
            string got = Convert.ToHexString(hash.GetHashAndReset());
            if (sha256 != null && !got.Equals(sha256, StringComparison.OrdinalIgnoreCase))
            {
                System.IO.File.Delete(part);
                throw new InvalidDataException(F("{0} didn't download correctly (its checksum is wrong)", Path.GetFileName(path)));
            }
        }
        System.IO.File.Move(part, path, overwrite: true);
    }
}

/// <summary>
/// The separation model: HT-Demucs 6-stem (Meta's Demucs v4, MIT), exported to ONNX by StemSplit (MIT), its weights in
/// 16 bits (136 MB; what it splits is the same as the full model's to well past hearing). Downloaded the first time a
/// song is split.
/// </summary>
public static class Model
{
    public const string Url = "https://huggingface.co/StemSplitio/htdemucs-6s-onnx/resolve/main/htdemucs_6s_fp16weights.onnx?download=true";
    public const string Sha256 = "7ce55792e2231c93fbf92de95f5fd5b3a5e6c89f7db690dfd693e8f1dce56869";
    public const long Size = 136428532;
    public static string Path => System.IO.Path.Combine(MusicPaths.Models, "htdemucs_6s_fp16weights.onnx");
    public static bool IsInstalled => System.IO.File.Exists(Path) && new FileInfo(Path).Length == Size;

    public static Task Get(Action<long, long>? progress, CancellationToken cancel) => Download.File(Url, Path, Sha256, progress, cancel);
}

/// <summary>
/// The NVIDIA GPU pack: ONNX Runtime's CUDA build (the same version as the module's) and the NVIDIA libraries it needs
/// (CUDA 12.9's runtime, cuBLAS and cuFFT, cuDNN 9.10 and NVRTC), taken from their Python packages on PyPI (a wheel is
/// a zip) into one folder. These versions run on GeForce 10 (Pascal) up to RTX 50 (Blackwell): newer cuDNN and CUDA 13
/// dropped Pascal. About 1.7 GB to download, 2.4 GB on disk.
/// </summary>
public static class GpuPack
{
    /// <summary>The packages, their versions and which of their files are kept.</summary>
    private static readonly (string Package, string Version, string[] Files)[] Parts =
    {
        ("onnxruntime-gpu", "1.22.0", new[] { "onnxruntime.dll", "onnxruntime_providers_shared.dll", "onnxruntime_providers_cuda.dll" }),
        ("nvidia-cuda-runtime-cu12", "12.9.79", new[] { "cudart64_12.dll" }),
        ("nvidia-cublas-cu12", "12.9.2.10", new[] { "cublas64_12.dll", "cublasLt64_12.dll" }),
        ("nvidia-cufft-cu12", "11.4.1.4", new[] { "cufft64_11.dll" }),
        ("nvidia-cudnn-cu12", "9.10.2.21", new[] { "cudnn*" }),
        ("nvidia-cuda-nvrtc-cu12", "12.9.86", new[] { "nvrtc64_120_0.dll", "nvrtc-builtins64_129.dll" }),
    };

    private const string Marker = "pack.json";
    public const string Version = "1.22.0+cu129+cudnn9.10";

    public static bool IsInstalled(string folder) => System.IO.File.Exists(System.IO.Path.Combine(folder, Marker));
    public static bool Installed => IsInstalled(MusicPaths.Gpu);

    /// <summary>The size on disk, for Settings.</summary>
    public static long Bytes => Directory.Exists(MusicPaths.Gpu) ? new DirectoryInfo(MusicPaths.Gpu).EnumerateFiles().Sum(f => f.Length) : 0;

    /// <summary>Whether there's an NVIDIA graphics card (the pack is offered only then).</summary>
    public static bool HasNvidia => System.IO.File.Exists(System.IO.Path.Combine(Environment.SystemDirectory, "nvcuda.dll"));

    private sealed record Wheel(string Url, string Sha256, long Size, string[] Files);

    /// <summary>Downloads and unpacks every part; progress is (bytes so far, of all of them).</summary>
    public static async Task Get(Action<long, long> progress, CancellationToken cancel)
    {
        string folder = MusicPaths.Gpu, temp = System.IO.Path.Combine(MusicPaths.Root, "GPU download");
        var wheels = new List<Wheel>();
        using (var http = Http.Client(30))
            foreach (var (package, version, files) in Parts)
                wheels.Add(await Find(http, package, version, files, cancel));
        long total = wheels.Sum(w => w.Size), before = 0;
        Directory.CreateDirectory(folder);
        try { System.IO.File.Delete(System.IO.Path.Combine(folder, Marker)); } catch { }
        foreach (var w in wheels)
        {
            string zip = System.IO.Path.Combine(temp, System.IO.Path.GetFileName(new Uri(w.Url).LocalPath));
            long start = before;
            await Download.File(w.Url, zip, w.Sha256, (d, _) => progress(start + d, total), cancel);
            await Task.Run(() => Unpack(zip, folder, w.Files), cancel);
            System.IO.File.Delete(zip);
            before += w.Size;
        }
        try { Directory.Delete(temp, true); } catch { }
        System.IO.File.WriteAllText(System.IO.Path.Combine(folder, Marker), JsonSerializer.Serialize(new { Version, Installed = DateTime.Now }));
        Logging.Log.Here.Info($"Music → Tracker: GPU pack installed ({Sizes.Bytes(Bytes)})");
    }

    /// <summary>A package's Windows x64 wheel, from PyPI's JSON (its address, SHA-256 and size).</summary>
    private static async Task<Wheel> Find(HttpClient http, string package, string version, string[] files, CancellationToken cancel)
    {
        using var doc = JsonDocument.Parse(await http.GetStringAsync($"https://pypi.org/pypi/{package}/{version}/json", cancel));
        foreach (var u in doc.RootElement.GetProperty("urls").EnumerateArray())
        {
            string name = u.GetProperty("filename").GetString() ?? "";
            if (!name.EndsWith("win_amd64.whl", StringComparison.OrdinalIgnoreCase)) continue;
            return new Wheel(u.GetProperty("url").GetString()!, u.GetProperty("digests").GetProperty("sha256").GetString()!, u.GetProperty("size").GetInt64(), files);
        }
        throw new InvalidOperationException(F("{0} {1} has no Windows download", package, version));
    }

    private static void Unpack(string zip, string folder, string[] files)
    {
        using var archive = ZipFile.OpenRead(zip);
        foreach (var e in archive.Entries)
        {
            if (!e.Name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) continue;
            bool wanted = files.Any(f => f.EndsWith('*') ? e.Name.StartsWith(f[..^1], StringComparison.OrdinalIgnoreCase) : e.Name.Equals(f, StringComparison.OrdinalIgnoreCase));
            if (wanted) e.ExtractToFile(System.IO.Path.Combine(folder, e.Name), overwrite: true);
        }
    }

    public static void Remove()
    {
        try { Directory.Delete(MusicPaths.Gpu, true); }
        catch (Exception ex) { Logging.Log.Here.Warn("Music → Tracker: couldn't remove the GPU pack: " + ex.Message); }
    }
}
