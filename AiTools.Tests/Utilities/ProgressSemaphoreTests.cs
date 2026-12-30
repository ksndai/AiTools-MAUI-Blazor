namespace AiTools.Tests.Utilities;

public class ProgressSemaphoreTests
{
    [Fact]
    public async Task WaitAsync_WhenSlotAvailable_AcquiresImmediatelyWithoutReportingProgress()
    {
        using var semaphore = new ProgressSemaphore(1, 1);
        var messages = new List<string>();

        Assert.Equal(1, semaphore.CurrentCount);

        await semaphore.WaitAsync(
            msg => { messages.Add(msg); return Task.CompletedTask; },
            "待機中...",
            "開始中...",
            TestContext.Current.CancellationToken);

        Assert.Equal(0, semaphore.CurrentCount);
        Assert.Empty(messages);

        semaphore.Release();
        Assert.Equal(1, semaphore.CurrentCount);
    }

    [Fact]
    public async Task WaitAsync_WhenContended_ReportsWaitMessageAndClearsOrSetsActiveMessageAfterRelease()
    {
        using var semaphore = new ProgressSemaphore(1, 1);
        await semaphore.WaitAsync(null, "wait", cancellationToken: TestContext.Current.CancellationToken);

        var messages = new List<string>();
        var waitNotified = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var waiterTask = semaphore.WaitAsync(
            msg =>
            {
                messages.Add(msg);
                if (msg == "待機中...")
                {
                    waitNotified.TrySetResult();
                }
                return Task.CompletedTask;
            },
            "待機中...",
            activeMessage: "実行再開",
            cancellationToken: TestContext.Current.CancellationToken);

        // 待機メッセージが通知されるまで待機してから解放
        await waitNotified.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.False(waiterTask.IsCompleted);
        Assert.Equal(["待機中..."], messages);

        semaphore.Release();
        await waiterTask.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.Equal(["待機中...", "実行再開"], messages);
        Assert.Equal(0, semaphore.CurrentCount);

        // activeMessage 省略時は空文字でクリア通知されること
        var secondMessages = new List<string>();
        var secondWaitNotified = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var secondWaiter = semaphore.WaitAsync(
            msg =>
            {
                secondMessages.Add(msg);
                if (msg == "2回目待機")
                {
                    secondWaitNotified.TrySetResult();
                }
                return Task.CompletedTask;
            },
            "2回目待機",
            activeMessage: null,
            cancellationToken: TestContext.Current.CancellationToken);

        await secondWaitNotified.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        semaphore.Release();
        await secondWaiter.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.Equal(["2回目待機", string.Empty], secondMessages);
        semaphore.Release();
    }

    [Fact]
    public async Task WaitAsync_WhenCancelledWhileWaiting_ThrowsAndDoesNotReportActiveMessage()
    {
        using var semaphore = new ProgressSemaphore(1, 1);
        await semaphore.WaitAsync(null, "wait", cancellationToken: TestContext.Current.CancellationToken);

        using var cts = new CancellationTokenSource();
        var messages = new List<string>();
        var waitNotified = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var waiterTask = semaphore.WaitAsync(
            msg =>
            {
                messages.Add(msg);
                waitNotified.TrySetResult();
                return Task.CompletedTask;
            },
            "待機中...",
            activeMessage: "再開",
            cancellationToken: cts.Token);

        await waitNotified.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiterTask);
        Assert.Equal(["待機中..."], messages);

        // 元の所有者が解放すれば空き枠が1に戻る
        semaphore.Release();
        Assert.Equal(1, semaphore.CurrentCount);
    }

    [Fact]
    public async Task WaitAsync_WhenReportProgressThrows_StillAcquiresSemaphore()
    {
        using var semaphore = new ProgressSemaphore(1, 1);
        await semaphore.WaitAsync(null, "wait", cancellationToken: TestContext.Current.CancellationToken);

        var waitEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var waiterTask = semaphore.WaitAsync(
            _ =>
            {
                waitEntered.TrySetResult();
                throw new InvalidOperationException("progress handler failed");
            },
            "待機中...",
            cancellationToken: TestContext.Current.CancellationToken);

        await waitEntered.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        semaphore.Release();

        await waiterTask.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Equal(0, semaphore.CurrentCount);
        semaphore.Release();
    }

    [Fact]
    public async Task Dispose_IsIdempotent_AndSubsequentOperationsThrowObjectDisposedException()
    {
        var semaphore = new ProgressSemaphore(1, 1);

        semaphore.Dispose();
        semaphore.Dispose(); // 二重呼び出しでも例外にならない

        await Assert.ThrowsAsync<ObjectDisposedException>(() =>
            semaphore.WaitAsync(null, "wait", cancellationToken: TestContext.Current.CancellationToken));
        Assert.Throws<ObjectDisposedException>(() => semaphore.Release());
    }
}
