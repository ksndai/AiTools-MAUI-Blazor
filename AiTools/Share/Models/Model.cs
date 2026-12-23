namespace AiTools.Share.Models;

/// <summary>
/// 音声再生リクエスト引数
/// </summary>
public record AudioPlayRequest(
    Guid AudioId,
    string Title,
    AppPage? Page = null,
    Guid? HistoryId = null,
    TaskType? TaskType = null
);

/// <summary>
/// 汎用的な履歴選択用アイテムのデータ構造
/// </summary>
public record HistoryItem(string Value, string DisplayName);

/// <summary>
/// 音声合成の音声オプションを表すレコード
/// </summary>
public sealed record TtsVoiceOption(string Value, string Label, string Gender);

/// <summary>
/// 選択式テキスト表示コンポーネントの選択肢データ
/// </summary>
public record SelectableTextOption<TKey>(
    TKey Key,
    string Label,
    string? Content,
    string? Language) where TKey : notnull;

/// <summary>
/// テキスト・コード表示エリアの制御オプション
/// </summary>
public record TextDisplayOptions
{
    public bool ShowCopyButton { get; init; } = true;
    public bool ShowLineNumbers { get; init; } = false;
    public bool IsWrap { get; init; } = true;
    public bool AutoScrollToBottom { get; init; } = false;

    /// <summary>
    /// 標準設定
    /// </summary>
    public static readonly TextDisplayOptions Default = new();

    /// <summary>
    /// ログ表示用プリセット
    /// </summary>
    public static readonly TextDisplayOptions Log = new()
    {
        ShowCopyButton = false,
        IsWrap = false,
        AutoScrollToBottom = true
    };
}