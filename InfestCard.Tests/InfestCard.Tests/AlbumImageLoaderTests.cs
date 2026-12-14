using InfestCard.Models;
using InfestCard.Services.Interfaces;
using InfestCard.ViewModels.Albums;

namespace InfestCard.Tests;

public class AlbumImageLoaderTests
{
    [Fact]
    public async Task LoadAsync_DeduplicatesDownloadsAndUpdatesEveryItem()
    {
        var imageService = new TestCardImageService();
        var loader = new AlbumImageLoader(imageService);
        var items = new[]
        {
            new TestAlbumItem { Name = "First", ImageUrl = "https://example.test/card.png" },
            new TestAlbumItem { Name = "Second", ImageUrl = "https://example.test/card.png" }
        };

        await loader.LoadAsync(
            items,
            _ => "shared-card",
            item => item.ImageUrl,
            (item, path) => item.SetLocalImagePath(path));

        Assert.Equal(1, imageService.RequestCount);
        Assert.All(items, item => Assert.Equal(TestCardImageService.LocalPath, item.LocalImagePath));
    }

    private sealed class TestAlbumItem : AlbumItemBase
    {
    }

    private sealed class TestCardImageService : ICardImageService
    {
        public const string LocalPath = "local-card.png";

        private int requestCount;

        public int RequestCount => requestCount;

        public Task<Card> PrepareImageAsync(
            Card card,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(card);

        public Task<string?> GetOrDownloadImageAsync(
            string key,
            string imageUrl,
            CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref requestCount);
            return Task.FromResult<string?>(LocalPath);
        }
    }
}
