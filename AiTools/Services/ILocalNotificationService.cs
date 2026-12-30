namespace AiTools.Services;

public interface ILocalNotificationService
{
    /// <summary>
    /// 即時に通知を表示します。
    /// </summary>
    Task ShowNowAsync(string title, string message, int id, NotificationOptions? options = null);

    /// <summary>
    /// 指定の通知をキャンセルします。
    /// </summary>
    Task CancelAsync(int id);

    /// <summary>
    /// 通知を全てクリアします。
    /// </summary>
    Task ClearAllAsync();
}

/// <summary>
/// 通知に関する追加オプションを定義します。
/// </summary>
public class NotificationOptions
{
    /// <summary>
    /// 通知アイコンの種類。
    /// </summary>
    public NotificationIconType IconType { get; set; } = NotificationIconType.Default;

    /// <summary>
    /// 通知に埋め込むペイロード。
    /// 通知クリック時に特定のページに遷移させるための情報（JSON文字列など）を格納します。
    /// </summary>
    public string? Payload { get; set; }
}

/// <summary>
/// 通知に使用するアイコンの種類を定義します。
/// </summary>
public enum NotificationIconType
{
    /// <summary>
    /// デフォルトの通知アイコン
    /// </summary>
    Default,

    /// <summary>
    /// 成功を示すアイコン
    /// </summary>
    Success,

    /// <summary>
    /// 失敗やエラーを示すアイコン
    /// </summary>
    Failure,
}
