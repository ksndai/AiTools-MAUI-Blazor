namespace AiTools.Share.Models;

/// <summary>
/// 階層化された進捗メッセージの構成要素
/// </summary>
public record WorkflowStatusItem(string Message, int Level);

/// <summary>
/// 画面表示用ワークフローメッセージの集約モデル
/// </summary>
public record WorkflowDisplayMessage(string ParentMessage, IReadOnlyList<WorkflowStatusItem> Descendants);

/// <summary>
/// ワークフロー進行通知用イベント引数
/// </summary>
public class WorkflowProgressMsgEventArgs(Guid Id, string? msg) : EventArgs
{
    /// <summary>
    /// 実行識別子の取得
    /// </summary>
    public Guid ExecutionId { get; } = Id;

    /// <summary>
    /// 通知メッセージの取得
    /// </summary>
    public string? Message { get; } = msg;
}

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