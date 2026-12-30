namespace AiTools.Core.Share.Utilities;

/// <summary>
/// 進捗報告と並行数制御のライフサイクルを一体化させたラッパークラス
/// </summary>
public sealed partial class ProgressSemaphore(int initialCount, int maxCount) : IDisposable
{
    /// <summary>
    /// 並行数制御用のセマフォ
    /// </summary>
    private readonly SemaphoreSlim _semaphore = new(initialCount, maxCount);

    /// <summary>
    /// 破棄処理済みのフラグ
    /// </summary>
    private bool _isDisposed;

    /// <summary>
    /// 現在の空き枠数
    /// </summary>
    public int CurrentCount => _semaphore.CurrentCount;

    /// <summary>
    /// 待機処理および進捗メッセージの自動更新
    /// </summary>
    public async Task WaitAsync(
        Func<string, Task>? reportProgress,
        string waitMessage,
        string? activeMessage = null,
        CancellationToken cancellationToken = default)
    {
        // インスタンスの破棄状態確認
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        // 待機解除に伴う進捗メッセージの更新
        bool isWaiting = _semaphore.CurrentCount == 0;

        // 待機開始に伴う進捗メッセージの更新
        if (isWaiting && reportProgress is not null)
        {
            await reportProgress.InvokeEventSafelyAsync(waitMessage);
        }

        // セマフォの空き待機
        await _semaphore.WaitAsync(cancellationToken);

        // 待機が発生していた場合のみ、解除メッセージまたは空文字クリアを通知
        if (isWaiting && reportProgress is not null)
        {
            await reportProgress.InvokeEventSafelyAsync(activeMessage ?? string.Empty);
        }
    }

    /// <summary>
    /// セマフォの解放処理
    /// </summary>
    public void Release()
    {
        // インスタンスの破棄状態確認
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        // セマフォの解放
        _semaphore.Release();
    }

    /// <summary>
    /// リソースの破棄処理
    /// </summary>
    public void Dispose()
    {
        // リソースの破棄と状態更新
        if (!_isDisposed)
        {
            _semaphore.Dispose();
            _isDisposed = true;
        }
    }
}