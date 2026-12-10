using System.IO;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace FmGraphicsStudio;

public static class ImageCacheTests
{
    public static async Task<int> Run(string output)
    {
        Directory.CreateDirectory(output);
        var results = new List<object>(); var failures = 0;
        void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
        string Image(string name, int width = 200, int height = 200, byte blue = 30)
        {
            var path = Path.Combine(output, name + ".png");
            var pixels = new byte[width * height * 4];
            for (var i = 0; i < pixels.Length; i += 4) { pixels[i] = blue; pixels[i + 1] = 100; pixels[i + 3] = 255; }
            var bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
            var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream = File.Create(path); png.Save(stream); return path;
        }
        async Task Test(string name, Func<Task> action)
        {
            AsyncImageCache.Clear();
            try { await action(); results.Add(new { name, passed = true }); }
            catch (Exception ex) { failures++; results.Add(new { name, passed = false, error = ex.ToString() }); }
            finally { AsyncImageCache.Clear(); }
        }
        await Test("Preview pixels stay within 32 MiB and least-recently-used images are evicted", async () => {
            var source = Image("budget-source");
            ImageDetails? first = null, last = null;
            for (var i = 0; i < 512; i++)
            {
                var path = Path.Combine(output, $"budget-{i}.png"); File.Copy(source, path, true);
                var loaded = await AsyncImageCache.Load(path, 200, CancellationToken.None);
                Require(loaded?.Image is not null, "Image did not decode");
                if (i == 0) first = loaded; last = loaded;
                Require(AsyncImageCache.Snapshot().PixelBytes <= AsyncImageCache.MemoryBudgetBytes, "Cache exceeded memory budget");
            }
            var snapshot = AsyncImageCache.Snapshot();
            Require(snapshot.Entries < 512 && snapshot.Evictions > 0, "Memory pressure did not evict images");
            Require(ReferenceEquals(last, await AsyncImageCache.Load(Path.Combine(output, "budget-511.png"), 200, CancellationToken.None)), "Most recent image was lost");
            Require(!ReferenceEquals(first, await AsyncImageCache.Load(Path.Combine(output, "budget-0.png"), 200, CancellationToken.None)), "Oldest image survived LRU eviction");
        });
        await Test("Replacing a file at the same path refreshes the preview", async () => {
            var path = Image("replacement", blue: 20);
            var before = await AsyncImageCache.Load(path, 200, CancellationToken.None);
            Image("replacement", blue: 230); File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddSeconds(2));
            var after = await AsyncImageCache.Load(path, 200, CancellationToken.None);
            var pixels = new byte[4]; after!.Image!.CopyPixels(new System.Windows.Int32Rect(0, 0, 1, 1), pixels, 4, 0);
            Require(!ReferenceEquals(before, after) && pixels[0] == 230, "Stale preview reused");
            Require(AsyncImageCache.Snapshot().Invalidations > 0, "Replacement not observed");
        });
        await Test("A deleted file is removed from cache and can be recreated", async () => {
            var path = Image("deleted"); await AsyncImageCache.Load(path, 40, CancellationToken.None);
            File.Delete(path);
            Require(await AsyncImageCache.Load(path, 40, CancellationToken.None) is null, "Deleted image still returned");
            Require(AsyncImageCache.Snapshot().Entries == 0, "Deleted pixels retained");
            Image("deleted"); Require((await AsyncImageCache.Load(path, 40, CancellationToken.None))?.Image is not null, "Recreated image did not load");
        });
        await Test("A failed decode does not permanently cache an error", async () => {
            var path = Path.Combine(output, "bad.png"); await File.WriteAllTextAsync(path, "not a PNG");
            Require(await AsyncImageCache.Load(path, 40, CancellationToken.None) is null, "Invalid image decoded");
            Image("bad"); Require((await AsyncImageCache.Load(path, 40, CancellationToken.None))?.Image is not null, "Recovered file stayed broken");
        });
        await Test("Simultaneous requests share one decode and the same frozen image", async () => {
            var path = Image("shared", 2048, 2048);
            var images = await Task.WhenAll(Enumerable.Range(0, 32).Select(_ => AsyncImageCache.Load(path, 200, CancellationToken.None)));
            Require(images.All(d => d?.Image is { IsFrozen: true }), "Image not safe to share between threads");
            Require(images.All(d => ReferenceEquals(d, images[0])), "Requests decoded separate image instances");
            Require(AsyncImageCache.Snapshot().Decodes == 1, "Duplicate decode work");
        });
        await Test("Canceling one reader leaves other readers working", async () => {
            var path = Image("cancel-reader", 2048, 2048);
            using var cancellation = new CancellationTokenSource();
            var first = AsyncImageCache.Load(path, 200, cancellation.Token);
            var second = AsyncImageCache.Load(path, 200, CancellationToken.None);
            cancellation.Cancel();
            try { await first; } catch (OperationCanceledException) { }
            Require((await second)?.Image is not null, "Another reader was canceled");
        });
        await Test("A replacement reader survives the last reader leaving", async () => {
            var path = Image("replacement-reader", 1024, 1024);
            for (var round = 0; round < 40; round++)
            {
                AsyncImageCache.Clear();
                using var cancellation = new CancellationTokenSource();
                var first = AsyncImageCache.Load(path, 200, cancellation.Token);
                while (AsyncImageCache.Snapshot().InFlight == 0 && !first.IsCompleted) await Task.Yield();
                cancellation.Cancel();
                var replacement = AsyncImageCache.Load(path, 200, CancellationToken.None);
                try { await first; } catch (OperationCanceledException) { }
                Require((await replacement)?.Image is not null, "A departing reader canceled its replacement");
            }
        });
        await Test("A canceled request queues no decode", async () => {
            using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
            try { await AsyncImageCache.Load(Image("already-canceled"), 200, cancellation.Token); throw new Exception("Cancellation ignored"); }
            catch (OperationCanceledException) { }
            Require(AsyncImageCache.Snapshot().Decodes == 0, "Canceled request did work");
        });
        await Test("Clear prevents old work from repopulating the cache", async () => {
            var path = Image("clear-flight", 2048, 2048);
            var pending = Enumerable.Range(0, 32).Select(_ => AsyncImageCache.Load(path, 200, CancellationToken.None)).ToArray();
            AsyncImageCache.Clear();
            foreach (var task in pending) { try { await task; } catch (OperationCanceledException) { } }
            Require(AsyncImageCache.Snapshot().Entries == 0, "Old generation repopulated the cache");
            Require((await AsyncImageCache.Load(path, 200, CancellationToken.None))?.Image is not null, "Cache did not recover after Clear");
        });
        await Test("Tall previews are bounded on both sides and preserve original metadata", async () => {
            var image = await AsyncImageCache.Load(Image("tall", 200, 1600), 200, CancellationToken.None);
            Require(image!.Width == 200 && image.Height == 1600, "Original dimensions lost");
            Require(image.Image!.PixelWidth <= 200 && image.Image.PixelHeight <= 200, "Tall image exceeded preview dimensions");
            Require(image.Image.PixelHeight == image.Image.PixelWidth * 8, "Aspect ratio changed");
            var narrow = await AsyncImageCache.Load(Image("narrow-tall", 15, 1600), 200, CancellationToken.None);
            Require(narrow!.Image!.PixelWidth <= 200 && narrow.Image.PixelHeight <= 200, "Rounding let a narrow portrait exceed the limit");
        });
        await Test("Small originals are not enlarged and thumbnail/preview resolutions stay distinct", async () => {
            var tiny = await AsyncImageCache.Load(Image("tiny", 2, 1), 200, CancellationToken.None);
            Require(tiny!.Image!.PixelWidth == 2 && tiny.Image.PixelHeight == 1, "Tiny image was expanded in memory");
            var path = Image("resolutions");
            var thumbnail = await AsyncImageCache.Load(path, 40, CancellationToken.None);
            var preview = await AsyncImageCache.Load(path, 200, CancellationToken.None);
            Require(thumbnail!.Image!.PixelWidth == 40 && preview!.Image!.PixelWidth == 200, "Resolution keys collided");
        });
        await File.WriteAllTextAsync(Path.Combine(output, "image-cache-tests.json"), JsonSerializer.Serialize(new { passed = failures == 0, tests = results }, new JsonSerializerOptions { WriteIndented = true }));
        return failures == 0 ? 0 : 1;
    }
}
