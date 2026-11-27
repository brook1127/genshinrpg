using System.Net;
using System.Text;
using App.Core.Catalog;
using App.Infra.Api;
using Moq;

namespace Tests.Infra;

public class PortraitCacheServiceTests : IDisposable
{
    private sealed class CountingImageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            return Task.FromResult(responder(request));
        }
    }

    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"prac15_cache_test_{Guid.NewGuid()}");

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
            Directory.Delete(_tempRoot, recursive: true);
    }

    [Fact]
    public void GetOrDownloadPortrait_BuffersLocallyAndAvoidsRepeatedServerRequests()
    {
        var fakePngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 1, 2, 3, 4, 5 };
        var handler = new CountingImageHandler(_ =>
        {
            var resp = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(fakePngBytes)
            };
            resp.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
            return resp;
        });

        using var httpClient = new HttpClient(handler);
        var cacheDir = Path.Combine(_tempRoot, "portraits");
        var service = new LocalPortraitCacheService(cacheDir, httpClient);

        var first = service.GetOrDownloadPortrait("diluc", "https://genshin.jmp.blue/characters/diluc/portrait");
        Assert.True(first.Success);
        Assert.False(first.FromCache);
        Assert.Equal(1, handler.RequestCount);
        Assert.NotNull(first.LocalFilePath);
        Assert.True(File.Exists(first.LocalFilePath));
        Assert.Equal(fakePngBytes, File.ReadAllBytes(first.LocalFilePath));

        var second = service.GetOrDownloadPortrait("diluc", "https://genshin.jmp.blue/characters/diluc/portrait");
        Assert.True(second.Success);
        Assert.True(second.FromCache);
        Assert.Equal(1, handler.RequestCount);
        Assert.Equal(first.LocalFilePath, second.LocalFilePath);

        var restartedService = new LocalPortraitCacheService(cacheDir, httpClient);
        var third = restartedService.GetOrDownloadPortrait("diluc", "https://genshin.jmp.blue/characters/diluc/portrait");
        Assert.True(third.Success);
        Assert.True(third.FromCache);
        Assert.Equal(1, handler.RequestCount);
    }

    [Fact]
    public void GetOrDownloadPortrait_ForceRefreshAndDeletedFile_ReDownloadsFromServer()
    {
        int version = 0;
        var handler = new CountingImageHandler(_ =>
        {
            version++;
            var bytes = Encoding.UTF8.GetBytes($"IMG_V{version}");
            var resp = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(bytes)
            };
            resp.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/webp");
            return resp;
        });

        using var httpClient = new HttpClient(handler);
        var service = new LocalPortraitCacheService(Path.Combine(_tempRoot, "portraits"), httpClient);

        var res1 = service.GetOrDownloadPortrait("raiden", "https://genshin.jmp.blue/characters/raiden/portrait");
        Assert.True(res1.Success);
        Assert.EndsWith(".webp", res1.LocalFilePath);
        Assert.Equal(1, handler.RequestCount);

        var refreshed = service.GetOrDownloadPortrait("raiden", "https://genshin.jmp.blue/characters/raiden/portrait", forceRefresh: true);
        Assert.True(refreshed.Success);
        Assert.False(refreshed.FromCache);
        Assert.Equal(2, handler.RequestCount);
        Assert.Equal("IMG_V2", File.ReadAllText(refreshed.LocalFilePath!));

        File.Delete(refreshed.LocalFilePath!);
        var afterDelete = service.GetOrDownloadPortrait("raiden", "https://genshin.jmp.blue/characters/raiden/portrait");
        Assert.True(afterDelete.Success);
        Assert.False(afterDelete.FromCache);
        Assert.Equal(3, handler.RequestCount);
    }

    [Fact]
    public void GetOrDownloadPortrait_HttpFailureOrHtmlErrorPage_DoesNotPoisonCache()
    {
        var handler = new CountingImageHandler(req =>
        {
            if (req.RequestUri!.AbsolutePath.Contains("html"))
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("<html>Error</html>", Encoding.UTF8, "text/html")
                };
            }
            return new HttpResponseMessage((HttpStatusCode)521);
        });

        using var httpClient = new HttpClient(handler);
        var service = new LocalPortraitCacheService(Path.Combine(_tempRoot, "portraits"), httpClient);

        var err521 = service.GetOrDownloadPortrait("zhongli", "https://genshin.jmp.blue/characters/zhongli/portrait");
        Assert.False(err521.Success);
        Assert.False(service.HasCachedPortrait("zhongli"));

        var htmlErr = service.GetOrDownloadPortrait("kaeya", "https://genshin.jmp.blue/characters/html/portrait");
        Assert.False(htmlErr.Success);
        Assert.False(service.HasCachedPortrait("kaeya"));
        Assert.Empty(service.ListCachedPortraits());
    }

    [Fact]
    public void GetOrDownloadPortrait_SupportsVariantsLocalFilesStatsAndClear()
    {
        var sourceImg = Path.Combine(_tempRoot, "custom_avatar.png");
        Directory.CreateDirectory(_tempRoot);
        var bytes = new byte[] { 1, 2, 3, 4 };
        File.WriteAllBytes(sourceImg, bytes);

        var service = new LocalPortraitCacheService(Path.Combine(_tempRoot, "portraits"));
        var resPortrait = service.GetOrDownloadPortrait("custom-hero", sourceImg, "portrait");
        var resIcon = service.GetOrDownloadPortrait("custom-hero", sourceImg, "icon-big");

        Assert.True(resPortrait.Success);
        Assert.True(resIcon.Success);
        Assert.NotEqual(resPortrait.LocalFilePath, resIcon.LocalFilePath);
        Assert.Equal(2, service.ListCachedPortraits().Count);

        var stats = service.GetStats();
        Assert.Equal(2, stats.CachedFilesCount);
        Assert.Equal(8, stats.TotalSizeBytes);

        int removed = service.ClearCache("custom-hero");
        Assert.Equal(2, removed);
        Assert.Empty(service.ListCachedPortraits());
    }

    [Fact]
    public void CachedCatalogProvider_BuffersJsonOnDiskAcrossInstances()
    {
        var stub = new StubGenshinCatalogProvider();
        var mockInner = new Mock<ICharacterCatalogProvider>();
        mockInner.Setup(p => p.GetAvailableIds()).Returns(["diluc", "barbara"]);
        mockInner.Setup(p => p.GetRawCharacterJson("diluc")).Returns(stub.GetRawCharacterJson("diluc"));

        var catalogCacheDir = Path.Combine(_tempRoot, "catalog");
        var cached1 = new CachedCatalogProvider(mockInner.Object, catalogCacheDir);

        var ids1 = cached1.GetAvailableIds();
        var diluc1 = cached1.GetCharacter("diluc");
        Assert.Equal(2, ids1.Count);
        Assert.NotNull(diluc1);
        Assert.Equal(2, cached1.ServerRequests);

        var cached2 = new CachedCatalogProvider(mockInner.Object, catalogCacheDir);
        var ids2 = cached2.GetAvailableIds();
        var diluc2 = cached2.GetCharacter("diluc");

        Assert.Equal(2, ids2.Count);
        Assert.NotNull(diluc2);
        Assert.Equal("Diluc", diluc2.Name);
        Assert.Equal(0, cached2.ServerRequests);
        Assert.Equal(2, cached2.CacheHits);

        mockInner.Verify(p => p.GetAvailableIds(), Times.Once);
        mockInner.Verify(p => p.GetRawCharacterJson("diluc"), Times.Once);
    }
}
