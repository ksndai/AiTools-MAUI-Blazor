namespace AiTools.Share.Models;

/// <summary>
/// UI表示用の音声メタデータおよび関連情報
/// </summary>
public record DisplayAudioInfo : IVirtualItem
{
    Guid IVirtualItem.Id => AudioInfo.AudioId;
    public required AudioCacheInfo AudioInfo { get; init; }
    public required Guid HistoryId { get; init; }
    public required string Title { get; init; }
    public required AppPage Page { get; init; }
    public required TaskType TaskType { get; init; }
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
