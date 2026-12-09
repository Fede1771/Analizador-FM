using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace FmGraphicsStudio;

/// <summary>Repeatable synthetic workload; the same harness measures old and new caches.</summary>
public static class ImageCacheBenchmarks
{
    public static async Task<int> Run(string output)
    {
        Directory.CreateDirectory(output);
        var fixture = Path.Combine(output, "synthetic-images");
        Directory.CreateDirectory(fixture);
        var bitmap = BitmapSource.Create(200, 200, 96, 96, PixelFormats.Bgra32, null,
            Enumerable.Repeat(new byte[] { 80, 160, 210, 255 }, 40000).SelectMany(p => p).ToArray(), 800);
        var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bitmap));
        using var buffer = new MemoryStream(); png.Save(buffer);
        var bytes = buffer.ToArray();
        var paths = Enumerable.Range(0, 513).Select(i => Path.Combine(fixture, $"{i}.png")).ToArray();
        foreach (var path in paths) await File.WriteAllBytesAsync(path, bytes);
        var rounds = new List<object>();
        for (var round = 1; round <= 3; round++)
        {
            AsyncImageCache.Clear();
            var startBytes = GC.GetTotalAllocatedBytes(false);
            var watch = Stopwatch.StartNew();
            for (var i = 0; i < 512; i++) await AsyncImageCache.Load(paths[i], 200, CancellationToken.None);
            var coldMs = watch.Elapsed.TotalMilliseconds;
            var (entries, retainedBytes) = Inspect();
            watch.Restart();
            for (var pass = 0; pass < 3; pass++)
                for (var i = 480; i < 512; i++) await AsyncImageCache.Load(paths[i], 200, CancellationToken.None);
            var warmMs = watch.Elapsed.TotalMilliseconds;
            var results = await Task.WhenAll(Enumerable.Range(0, 32).Select(_ => AsyncImageCache.Load(paths[512], 200, CancellationToken.None)));
            var distinctBurstResults = results.Cast<object?>().Distinct(ReferenceEqualityComparer.Instance).Count();
            rounds.Add(new { round, cold512Ms = coldMs, hot96Ms = warmMs, retainedEntries = entries,
                retainedPixelBytes = retainedBytes, allocatedBytes = GC.GetTotalAllocatedBytes(false) - startBytes,
                distinctBurstResults });
        }
        var report = new { syntheticOnly = true, images = 512, pixels = "200x200 BGRA32", rounds,
            environment = new { runtime = Environment.Version.ToString(), processors = Environment.ProcessorCount,
                architecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString() } };
        await File.WriteAllTextAsync(Path.Combine(output, "image-cache-benchmark.json"), JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        AsyncImageCache.Clear();
        return 0;
    }

    private static (int Entries, long Bytes) Inspect()
    {
        // Reflection is confined to the benchmark so it also runs against 1.4.0.
        var dictionary = (IDictionary)typeof(AsyncImageCache).GetField("Cache", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        long bytes = 0;
        foreach (DictionaryEntry item in dictionary)
        {
            var nodeValue = item.Value!.GetType().GetProperty("Value")!.GetValue(item.Value)!;
            var details = nodeValue.GetType().GetField("Item2")?.GetValue(nodeValue)
                ?? nodeValue.GetType().GetProperty("Details")?.GetValue(nodeValue);
            if (details is ImageDetails { Image: { } image })
                bytes += ((long)image.PixelWidth * image.Format.BitsPerPixel + 7) / 8 * image.PixelHeight;
        }
        return (dictionary.Count, bytes);
    }
}
