namespace AiTools.Core.Share.Consts;

/// <summary>
/// 処理タスクの種別定義
/// </summary>
public enum TaskType
{
    Summary,
    SummaryAudio,
    CommentAnalysis,
    CommentAnalysisAudio,
    Podcast,
    PodcastAudio,
    SpeechAudio,
    GetContent,
}

/// <summary>
/// タスク種別間の関連付け定義
/// </summary>
public static class TaskTypeLink
{
    /// <summary>
    /// テキストタスクから音声タスクへのマッピング辞書
    /// </summary>
    private static readonly Dictionary<TaskType, TaskType> TextToAudioMap = new()
    {
        { TaskType.Summary, TaskType.SummaryAudio },
        { TaskType.CommentAnalysis, TaskType.CommentAnalysisAudio },
        { TaskType.Podcast, TaskType.PodcastAudio },
    };

    /// <summary>
    /// 音声タスクからテキストタスクへの逆引き辞書
    /// </summary>
    private static readonly Dictionary<TaskType, TaskType> AudioToTextMap =
        TextToAudioMap.ToDictionary(x => x.Value, x => x.Key);

    /// <summary>
    /// 対応する音声タスク種別の試行取得
    /// </summary>
    public static bool TryGetAudioTaskType(TaskType textTask, out TaskType audioTask)
    {
        return TextToAudioMap.TryGetValue(textTask, out audioTask);
    }

    /// <summary>
    /// 音声タスク種別からのテキストタスク種別取得
    /// </summary>
    public static TaskType GetTextTaskType(TaskType taskType)
    {
        return AudioToTextMap.TryGetValue(taskType, out var textTask) ? textTask : taskType;
    }

    /// <summary>
    /// テキストタスク種別からの音声タスク種別取得
    /// </summary>
    public static TaskType GetAudioTaskType(TaskType taskType)
    {
        // 音声タスクの存在確認
        if (TryGetAudioTaskType(taskType, out var audioTaskType))
        {
            return audioTaskType;
        }
        throw new ArgumentException($"タスク種別 '{taskType}' に対応する音声タスク種別が存在しません。");
    }
}

/// <summary>
/// TaskType コレクションに対する拡張メソッド
/// </summary>
public static class TaskTypeExtensions
{
    /// <summary>
    /// タスク種別を規定順序（対応するテキストタスクの定義順）で並び替えます。
    /// 音声タスクも対応するテキストタスクと同じ順位として判定されます。
    /// </summary>
    public static IOrderedEnumerable<TaskType> OrderByTask(this IEnumerable<TaskType> source)
    {
        return source
            .OrderBy(t => (int)TaskTypeLink.GetTextTaskType(t))
            .ThenBy(t => (int)t);
    }

    /// <summary>
    /// タスク種別を規定順序で並び替えた List を返します。
    /// </summary>
    public static List<TaskType> ToOrderedTaskList(this IEnumerable<TaskType> source)
    {
        return [.. source.OrderByTask()];
    }

    /// <summary>
    /// AIモデル（LLM）の選択を必要とするテキスト生成タスクかどうかを判定します。
    /// </summary>
    public static bool RequiresAiModel(this TaskType taskType) =>
        taskType is TaskType.Summary or TaskType.CommentAnalysis or TaskType.Podcast;
}