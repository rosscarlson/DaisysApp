using System.IO;
using System.Net.Http;
using System.Security.Cryptography;

namespace DaisysApp.Shared.Network;

/// <summary>A file fetched from the web, checked against its SHA-256, with its progress (bytes so far, of the size). (Music → Tracker's
/// until Core 0.72.)</summary>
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
