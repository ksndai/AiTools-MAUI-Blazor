namespace AiTools.Services;

/// <summary>
/// ディープリンク情報の状態管理および通知制御のインターフェース
/// </summary>
public interface IDeepLinkStateService
{
    /// <summary>
    /// 共有URL受信時の通知イベント
    /// </summary>
    event Func<Task>? OnSharedUrlReceivedAsync;

    /// <summary>
    /// 通知ペイロード受信時の通知イベント
    /// </summary>
    event Func<Task>? OnNavigationPayloadReceivedAsync;

    /// <summary>
    /// 未処理の共有URLの取得
    /// </summary>
    Task<string?> GetPendingSharedUrlAsync();

    /// <summary>
    /// 未処理の共有URLの更新
    /// </summary>
    Task SetPendingSharedUrlAsync(string? value);

    /// <summary>
    /// 未処理の通知ペイロードの取得
    /// </summary>
    Task<string?> GetPendingNavigationPayloadAsync();

    /// <summary>
    /// 未処理の通知ペイロードの更新
    /// </summary>
    Task SetPendingNavigationPayloadAsync(string? value);

    /// <summary>
    /// 共有URL受信イベントの発火
    /// </summary>
    Task NotifySharedUrlReceivedAsync();

    /// <summary>
    /// 通知ペイロード受信イベントの発火
    /// </summary>
    Task NotifyNavigationPayloadReceivedAsync();
}

/// <summary>
/// ディープリンクおよび通知情報の永続化と通知実行の実装クラス
/// </summary>
public class DeepLinkStateService(IStorageService storageService) : IDeepLinkStateService
{
    /// <summary>
    /// データの永続化を担うストレージサービス
    /// </summary>
    private readonly IStorageService _storageService = storageService;

    /// <summary>
    /// 共有URL受信時の外部通知用イベント
    /// </summary>
    public event Func<Task>? OnSharedUrlReceivedAsync;

    /// <summary>
    /// 通知ペイロード受信時の外部通知用イベント
    /// </summary>
    public event Func<Task>? OnNavigationPayloadReceivedAsync;

    /// <summary>
    /// 保持されている共有URLの読み込み
    /// </summary>
    public async Task<string?> GetPendingSharedUrlAsync()
    {
        // ストレージからのデータ取得試行
        return await _storageService.LoadAsync<string>(StorageKeys.AppState.PendingSharedUrl);
    }

    /// <summary>
    /// 共有URLの保存または削除
    /// </summary>
    public async Task SetPendingSharedUrlAsync(string? value)
    {
        // 入力値に応じた永続化情報の更新
        if (value is null)
        {
            await _storageService.ClearAsync(StorageKeys.AppState.PendingSharedUrl);
        }
        else
        {
            await _storageService.SaveAsync(StorageKeys.AppState.PendingSharedUrl, value);
        }
    }

    /// <summary>
    /// 保持されている通知ペイロードの読み込み
    /// </summary>
    public async Task<string?> GetPendingNavigationPayloadAsync()
    {
        // ストレージからのデータ取得試行
        return await _storageService.LoadAsync<string>(StorageKeys.AppState.PendingNavigationPayload);
    }

    /// <summary>
    /// 通知ペイロードの保存または削除
    /// </summary>
    public async Task SetPendingNavigationPayloadAsync(string? value)
    {
        // 入力値に応じた永続化情報の更新
        if (value is null)
        {
            await _storageService.ClearAsync(StorageKeys.AppState.PendingNavigationPayload);
        }
        else
        {
            await _storageService.SaveAsync(StorageKeys.AppState.PendingNavigationPayload, value);
        }
    }

    /// <summary>
    /// 共有URL受信通知の実行
    /// </summary>
    public async Task NotifySharedUrlReceivedAsync()
    {
        await OnSharedUrlReceivedAsync.InvokeEventSafelyAsync();
    }

    /// <summary>
    /// 通知ペイロード受信通知の実行
    /// </summary>
    public async Task NotifyNavigationPayloadReceivedAsync()
    {
        await OnNavigationPayloadReceivedAsync.InvokeEventSafelyAsync();
    }
}