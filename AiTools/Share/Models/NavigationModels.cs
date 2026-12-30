namespace AiTools.Share.Models;

/// <summary>
/// ナビゲーション時の追加オプション
/// </summary>
public record NavigationParameters(
    Guid? Id = null,
    string? Url = null,
    bool ReplaceHistory = false);

/// <summary>
/// システム通知経由の画面遷移用ペイロード
/// </summary>
public record NavigationPayload(AppPage Page, Guid? Id = null);