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
/// 音声生成引数の保持
/// </summary>
public class AudioArgs
{
    public List<TextItem> TextItems { get; set; } = [];

    public string ProcessName { get; set; } = string.Empty;

    public Guid Id { get; set; }

    public AppPage Page { get; set; }

    public TaskType TaskType { get; set; }

    public required IAudioState State { get; set; }
}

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
    string? Content) where TKey : notnull;

/// <summary>
/// テキスト表示エリアの制御オプション
/// </summary>
public record TextDisplayOptions
{
    public bool ShowCopyButton { get; init; } = true;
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