using System.Collections.Concurrent;
using InfestCard.Services.Interfaces;

namespace InfestCard.ViewModels.Albums;

internal sealed class AlbumImageLoader
{
    private const int MaximumConcurrentDownloads = 4;
    private readonly ICardImageService cardImageService;
    private readonly SynchronizationContext? uiContext;
    private readonly SemaphoreSlim downloadSemaphore = new(MaximumConcurrentDownloads);
    private readonly ConcurrentDictionary<(string Key, string Url), Lazy<Task<string?>>> pendingDownloads = new();

    public AlbumImageLoader(ICardImageService cardImageService)
    {
        this.cardImageService = cardImageService;
        uiContext = SynchronizationContext.Current;
    }

    public async Task LoadAsync<TItem>(
        IEnumerable<TItem> items,
        Func<TItem, string> getKey,
        Func<TItem, string> getImageUrl,
        Action<TItem, string> setLocalImagePath)
        where TItem : class
    {
        var tasks = items
            .Where(item => !string.IsNullOrWhiteSpace(getImageUrl(item)))
            .Select(async item =>
            {
                var imageUrl = getImageUrl(item);
                var key = getKey(item);
                var cacheKey = (key, imageUrl);
                var download = pendingDownloads.GetOrAdd(
                    cacheKey,
                    _ => new Lazy<Task<string?>>(
                        () => DownloadAsync(key, imageUrl),
                        LazyThreadSafetyMode.ExecutionAndPublication));

                try
                {
                    var localPath = await download.Value;
                    if (!string.IsNullOrWhiteSpace(localPath))
                    {
                        if (uiContext is null)
                            setLocalImagePath(item, localPath);
                        else
                            uiContext.Post(_ => setLocalImagePath(item, localPath), null);
                    }
                }
                catch (Exception exception)
                {
                    pendingDownloads.TryRemove(cacheKey, out _);
                    Console.WriteLine(
                        $"[INFESTCard][AlbumImage] No se pudo cargar {key}: {exception}");
                }
            });

        await Task.WhenAll(tasks);
    }

    private async Task<string?> DownloadAsync(string key, string imageUrl)
    {
        await downloadSemaphore.WaitAsync();
        try
        {
            return await cardImageService.GetOrDownloadImageAsync(key, imageUrl);
        }
        finally
        {
            downloadSemaphore.Release();
        }
    }
}
