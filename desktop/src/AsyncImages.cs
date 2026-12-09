using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace FmGraphicsStudio;

public sealed record ImageDetails(BitmapSource? Image, int Width, int Height, long Bytes);

public static class AsyncImageCache
{
    private const int Capacity = 2048;
    private static readonly SemaphoreSlim Slots = new(2);
    private static readonly object Sync = new();
    private static readonly Dictionary<string, LinkedListNode<(string Key, ImageDetails? Details)>> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly LinkedList<(string Key, ImageDetails? Details)> Recent = new();
    private static int _generation;

    public static void Clear()
    {
        lock (Sync) { Cache.Clear(); Recent.Clear(); _generation++; }
    }

    private static bool TryGet(string key, out ImageDetails? details)
    {
        lock (Sync)
        {
            if (Cache.TryGetValue(key, out var node))
            {
                Recent.Remove(node); Recent.AddFirst(node); details = node.Value.Details; return true;
            }
        }
        details = null; return false;
    }

    public static async Task<ImageDetails?> Load(string path, int width, CancellationToken token)
    {
        var key = width + "|" + path;
        token.ThrowIfCancellationRequested();
        if (TryGet(key, out var cached)) return cached;
        await Slots.WaitAsync(token);
        try
        {
            if (TryGet(key, out cached)) return cached;
            int generation;
            lock (Sync) generation = _generation;
            var details = await Task.Run(() => Decode(path, width), token);
            lock (Sync)
            {
                if (generation == _generation && !Cache.ContainsKey(key))
                {
                    var node = Recent.AddFirst((key, details)); Cache.Add(key, node);
                    while (Cache.Count > Capacity)
                    {
                        var oldest = Recent.Last!; Recent.RemoveLast(); Cache.Remove(oldest.Value.Key);
                    }
                }
            }
            token.ThrowIfCancellationRequested();
            return details;
        }
        finally { Slots.Release(); }
    }

    private static ImageDetails? Decode(string path, int width)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            var frame = decoder.Frames[0];
            var originalWidth = frame.PixelWidth;
            var originalHeight = frame.PixelHeight;
            stream.Position = 0;
            return new(ThumbnailConverter.Load(stream, width), originalWidth, originalHeight, stream.Length);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) { return null; }
    }
}

public sealed class AsyncThumbnail : Image
{
    public static readonly DependencyProperty FilePathProperty = DependencyProperty.Register(nameof(FilePath), typeof(string),
        typeof(AsyncThumbnail), new PropertyMetadata(null, (d, _) => ((AsyncThumbnail)d).Reload()));
    public string? FilePath { get => (string?)GetValue(FilePathProperty); set => SetValue(FilePathProperty, value); }
    private CancellationTokenSource? _request;

    public AsyncThumbnail()
    {
        Loaded += (_, _) => Reload();
        Unloaded += (_, _) => { _request?.Cancel(); Source = null; };
    }

    private async void Reload()
    {
        _request?.Cancel();
        Source = null;
        if (!IsLoaded || string.IsNullOrEmpty(FilePath)) return;
        using var request = new CancellationTokenSource();
        _request = request;
        try
        {
            var details = await AsyncImageCache.Load(FilePath, 40, request.Token);
            if (!request.IsCancellationRequested && ReferenceEquals(_request, request) && IsLoaded) Source = details?.Image;
        }
        catch (OperationCanceledException) { }
        finally { if (ReferenceEquals(_request, request)) _request = null; }
    }
}
