namespace AiTools.Share.Models;

/// <summary>
/// 履歴一覧表示用のデータ転送オブジェクト
/// </summary>
public record DisplayHistoryInfo : IVirtualItem
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public AppPage Page { get; init; }
    public string? ModelName { get; init; }
    public AiProviderType? ProviderType { get; init; }
    public string OriginalUrl { get; init; } = string.Empty;
    public List<TaskType> LlmLogTypes { get; init; } = [];
    public List<TaskType> AudioTypes { get; init; } = [];
    public bool HasResult { get; init; } = false;
}

/// <summary>
/// UI表示用の音声メタデータおよび関連情報
/// </summary>
public record DisplayAudioInfo : IVirtualItem
{
    Guid IVirtualItem.Id => AudioInfo.AudioId;
    public required int ReferenceId { get; init; }
    public required AudioCacheInfo AudioInfo { get; init; }
    public required Guid HistoryId { get; init; }
    public required string Title { get; init; }
    public required AppPage Page { get; init; }
    public required TaskType TaskType { get; init; }
    public bool IsEnabled { get; init; }
    public long? WavSize { get; init; }
}

/// <summary>
/// アプリケーション機能の構成情報
/// </summary>
public record FeatureInfo(
    string Title,
    string Description,
    string Icon,
    Color Color,
    AppPage Page,
    bool ShowInMenus = true);


/// <summary>
/// 音声メタデータ保持用レコード
/// </summary>
public record AudioCacheInfo(
    Guid AudioId,
    DateTime CreatedAt,
    long? FileSize,
    TimeSpan Duration
);

/// <summary>
/// 対話エントリの表示モデル
/// </summary>
public record DialogueEntry(Speaker Speaker, string Text, int OrderIndex, DateTime CreatedAt)
{
    public string DisplayName => IsLeftSpeaker ? "男性" : "女性";
    public bool IsLeftSpeaker => Speaker == Speaker.Male;
}

/// <summary>
/// URLに対応する履歴の存在状態
/// </summary>
public record UrlHistoryStatus(Guid HistoryId, bool HasResult);