namespace AiTools.Core.Share.Models;

/// <summary>
/// ワークフロー識別のための複合キー
/// </summary>
public record WorkflowKey(Guid Id, TaskType TaskType, AppPage Page);

/// <summary>
/// 状態の永続化処理用インターフェース
/// </summary>
public interface IPersistableState
{
    /// <summary>
    /// 状態の非同期保存処理
    /// </summary>
    Task SaveAsync(IServiceProvider sp);
}

/// <summary>
/// タイトル情報を提供する状態の最小インターフェース
/// </summary>
public interface ITitledState
{
    /// <summary>
    /// タイトル
    /// </summary>
    string? Title { get; }
}

/// <summary>
/// タスク種別ごとの音声キャッシュID辞書を保持する状態の最小インターフェース
/// </summary>
public interface IAudioCacheHolder
{
    /// <summary>
    /// タスク種別ごとの音声キャッシュIDの辞書
    /// </summary>
    Dictionary<TaskType, Guid> AudioCacheIds { get; set; }
}
