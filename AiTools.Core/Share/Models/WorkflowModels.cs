namespace AiTools.Core.Share.Models;

/// <summary>
/// ワークフロー識別のための複合キー
/// </summary>
public record WorkflowKey(Guid Id, TaskType TaskType, AppPage Page);

/// <summary>
/// タイトル情報を提供する状態の最小インターフェース
/// </summary>
public interface ITitledState
{
    string? Title { get; }
}

/// <summary>
/// 実行中ワークフローの表示用進捗メッセージ
/// </summary>
public readonly record struct WorkflowDisplayMessage(TaskType StepTaskType, string Message);

/// <summary>
/// ワークフロー処理結果通知用イベント引数
/// </summary>
public class WorkflowResultEventArgs(WorkflowResultType resultType, string message, WorkflowKey key) : EventArgs
{
    /// <summary>
    /// 処理結果種別の取得
    /// </summary>
    public WorkflowResultType ResultType { get; } = resultType;

    /// <summary>
    /// 結果メッセージの取得
    /// </summary>
    public string Message { get; } = message;

    /// <summary>
    /// 対象ワークフローキーの取得
    /// </summary>
    public WorkflowKey Key { get; } = key;
}

/// <summary>
/// ワークフロー終了状態の区分定義
/// </summary>
public enum WorkflowResultType
{
    /// <summary>
    /// 正常終了
    /// </summary>
    Success,

    /// <summary>
    /// 異常終了
    /// </summary>
    Error,

    /// <summary>
    /// 警告付き終了
    /// </summary>
    Warning,

    /// <summary>
    /// 情報通知
    /// </summary>
    Info
}
