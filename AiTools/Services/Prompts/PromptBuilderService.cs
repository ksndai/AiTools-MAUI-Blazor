namespace AiTools.Services.Prompts;

/// <summary>
/// プロンプト構築に関するインターフェース
/// </summary>
public interface IPromptBuilderService
{
    /// <summary>
    /// プロンプト文字列の取得
    /// </summary>
    (string System, string User) GetPrompts(TaskType taskType, IPromptContext? context);

    /// <summary>
    /// コメント一覧のプロンプト用フォーマットへの変換
    /// </summary>
    string FormatCommentsForPrompt(IEnumerable<CommentData>? comments, bool applyLimits);

    /// <summary>
    /// ポッドキャスト生成用JSONスキーマの構築
    /// </summary>
    Schema GetPodcastSchema();
}

/// <summary>
/// プロンプトのメインコンテンツ
/// </summary>
public record PromptContent(
    string? Content,
    string? ContentName);

/// <summary>
/// プロンプト構築の具体実装
/// </summary>
public class PromptBuilderService(ISettingsService settingsService) : IPromptBuilderService
{
    /// <summary>
    /// 現在のアプリケーション設定の取得
    /// </summary>
    private AppSettings Settings => settingsService.GetCurrentSettings();

    /// <summary>
    /// タスク種別に基づいたプロンプトの取得
    /// </summary>
    public (string System, string User) GetPrompts(TaskType taskType, IPromptContext? context) => taskType switch
    {
        TaskType.Summary => (
            SummaryPromptBuilder.BuildSystemPrompt(),
            ContentPromptBuilder.Build(context)),

        TaskType.CommentAnalysis => (
            CommentAnalysisPromptBuilder.BuildSystemPrompt(),
            ContentPromptBuilder.Build(context, c => FormatCommentsForPrompt(c, applyLimits: true))),

        TaskType.Podcast => (
            PodcastPromptBuilder.BuildSystemPrompt(),
            ContentPromptBuilder.Build(context, c => FormatCommentsForPrompt(c, applyLimits: true))),

        _ => throw new ArgumentException($"未対応のTaskTypeです: {taskType}")
    };

    /// <summary>
    /// コメント一覧のプロンプト用フォーマットへの変換
    /// </summary>
    public string FormatCommentsForPrompt(IEnumerable<CommentData>? comments, bool applyLimits) =>
        CommentPromptFormatter.Format(comments, applyLimits ? Settings.Generation : null);

    /// <summary>
    /// ポッドキャスト用JSONスキーマの定義
    /// </summary>
    public Schema GetPodcastSchema() => PodcastPromptBuilder.BuildSchema();
}
