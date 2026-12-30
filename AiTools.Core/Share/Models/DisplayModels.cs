namespace AiTools.Core.Share.Models;

/// <summary>
/// 仮想化アイテムの基本定義用インターフェース
/// </summary>
public interface IVirtualItem
{
    /// <summary>
    /// 識別子
    /// </summary>
    Guid Id { get; }
}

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
