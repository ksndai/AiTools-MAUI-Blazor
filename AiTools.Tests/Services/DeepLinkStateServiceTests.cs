namespace AiTools.Tests.Services;

public class DeepLinkStateServiceTests
{
    [Fact]
    public async Task PublishSharedUrlAsync_StoresNotifiesAndConsumesOnce()
    {
        var service = new DeepLinkStateService();
        int notifiedCount = 0;
        service.OnDeepLinkReceivedAsync += () =>
        {
            notifiedCount++;
            return Task.CompletedTask;
        };

        await service.PublishSharedUrlAsync("https://news.yahoo.co.jp/articles/abc");

        Assert.Equal(1, notifiedCount);
        Assert.True(service.TryConsumeSharedUrl(out var url));
        Assert.Equal("https://news.yahoo.co.jp/articles/abc", url);
        Assert.False(service.TryConsumeSharedUrl(out var second));
        Assert.Null(second);
    }

    [Fact]
    public async Task PublishNavigationPayloadAsync_StoresNotifiesAndConsumesOnce()
    {
        var service = new DeepLinkStateService();
        int notifiedCount = 0;
        service.OnDeepLinkReceivedAsync += () =>
        {
            notifiedCount++;
            return Task.CompletedTask;
        };

        await service.PublishNavigationPayloadAsync("{\"Page\":1}");

        Assert.Equal(1, notifiedCount);
        Assert.True(service.TryConsumeNavigationPayload(out var payload));
        Assert.Equal("{\"Page\":1}", payload);
        Assert.False(service.TryConsumeNavigationPayload(out var second));
        Assert.Null(second);
    }

    [Fact]
    public async Task PublishBeforeSubscriberAttaches_PreservesValueForStartupConsume()
    {
        var service = new DeepLinkStateService();

        await service.PublishSharedUrlAsync("https://youtu.be/dQw4w9WgXcQ");
        await service.PublishNavigationPayloadAsync("{\"Page\":2}");

        Assert.True(service.TryConsumeNavigationPayload(out var payload));
        Assert.Equal("{\"Page\":2}", payload);
        Assert.True(service.TryConsumeSharedUrl(out var url));
        Assert.Equal("https://youtu.be/dQw4w9WgXcQ", url);
    }

    [Fact]
    public async Task PublishWhitespace_DoesNotOverwritePendingValueOrNotify()
    {
        var service = new DeepLinkStateService();
        await service.PublishSharedUrlAsync("https://example.com/1");
        await service.PublishNavigationPayloadAsync("{\"Page\":1}");

        int notifiedCount = 0;
        service.OnDeepLinkReceivedAsync += () =>
        {
            notifiedCount++;
            return Task.CompletedTask;
        };

        await service.PublishSharedUrlAsync("   ");
        await service.PublishNavigationPayloadAsync("");

        Assert.Equal(0, notifiedCount);
        Assert.True(service.TryConsumeSharedUrl(out var url));
        Assert.Equal("https://example.com/1", url);
        Assert.True(service.TryConsumeNavigationPayload(out var payload));
        Assert.Equal("{\"Page\":1}", payload);
    }

    [Fact]
    public async Task PublishTwiceBeforeConsume_KeepsLatestValue()
    {
        var service = new DeepLinkStateService();

        await service.PublishSharedUrlAsync("https://example.com/old");
        await service.PublishSharedUrlAsync("https://example.com/new");

        Assert.True(service.TryConsumeSharedUrl(out var url));
        Assert.Equal("https://example.com/new", url);
    }

    [Fact]
    public async Task TryConsumeSharedUrl_IsAtomicUnderConcurrentAccess()
    {
        var service = new DeepLinkStateService();
        await service.PublishSharedUrlAsync("https://example.com/once");

        int consumedCount = 0;
        var tasks = Enumerable.Range(0, 16)
            .Select(_ => Task.Run(() =>
            {
                if (service.TryConsumeSharedUrl(out string? _))
                {
                    Interlocked.Increment(ref consumedCount);
                }
            }, TestContext.Current.CancellationToken));

        await Task.WhenAll(tasks);

        Assert.Equal(1, consumedCount);
    }
}
