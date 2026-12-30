namespace AiTools.Core.Services;

/// <summary>
/// ディープリンク情報のインメモリ状態管理および通知制御のインターフェース
/// </summary>
public interface IDeepLinkStateService
{
    /// <summary>
    /// 共有URLまたは通知ペイロード受信時の通知イベント
    /// </summary>
    event Func<Task>? OnDeepLinkReceivedAsync;

    /// <summary>
    /// 共有URLを保留状態として登録し、購読者へ通知する
    /// </summary>
    Task PublishSharedUrlAsync(string url);

    /// <summary>
    /// 通知ペイロードを保留状態として登録し、購読者へ通知する
    /// </summary>
    Task PublishNavigationPayloadAsync(string payload);

    /// <summary>
    /// 保留中の共有URLを原子的に取得してクリアする
    /// </summary>
    bool TryConsumeSharedUrl([NotNullWhen(true)] out string? url);

    /// <summary>
    /// 保留中の通知ペイロードを原子的に取得してクリアする
    /// </summary>
    bool TryConsumeNavigationPayload([NotNullWhen(true)] out string? payload);
}

/// <summary>
/// ディープリンクおよび通知情報のインメモリ保持と通知実行の実装クラス
/// </summary>
public class DeepLinkStateService : IDeepLinkStateService
{
    private readonly Lock _stateLock = new();
    private string? _pendingSharedUrl;
    private string? _pendingNavigationPayload;

    /// <summary>
    /// 共有URLまたは通知ペイロード受信時の外部通知用イベント
    /// </summary>
    public event Func<Task>? OnDeepLinkReceivedAsync;

    /// <summary>
    /// 共有URLを保留状態として登録し、購読者へ通知する
    /// </summary>
    public Task PublishSharedUrlAsync(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return Task.CompletedTask;
        }

        lock (_stateLock)
        {
            _pendingSharedUrl = url;
        }

        return OnDeepLinkReceivedAsync.InvokeEventSafelyAsync();
    }

    /// <summary>
    /// 通知ペイロードを保留状態として登録し、購読者へ通知する
    /// </summary>
    public Task PublishNavigationPayloadAsync(string payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return Task.CompletedTask;
        }

        lock (_stateLock)
        {
            _pendingNavigationPayload = payload;
        }

        return OnDeepLinkReceivedAsync.InvokeEventSafelyAsync();
    }

    /// <summary>
    /// 保留中の共有URLを原子的に取得してクリアする
    /// </summary>
    public bool TryConsumeSharedUrl([NotNullWhen(true)] out string? url)
    {
        lock (_stateLock)
        {
            url = _pendingSharedUrl;
            _pendingSharedUrl = null;
        }

        return !string.IsNullOrEmpty(url);
    }

    /// <summary>
    /// 保留中の通知ペイロードを原子的に取得してクリアする
    /// </summary>
    public bool TryConsumeNavigationPayload([NotNullWhen(true)] out string? payload)
    {
        lock (_stateLock)
        {
            payload = _pendingNavigationPayload;
            _pendingNavigationPayload = null;
        }

        return !string.IsNullOrEmpty(payload);
    }
}
