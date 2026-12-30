namespace AiTools.Share.Utilities;

/// <summary>
/// タスク種別に応じた表示情報の管理
/// </summary>
public static class TaskTypeDisplayHelper
{
    /// <summary>
    /// 表示名とアイコン識別子の取得
    /// </summary>
    public static (string DisplayName, string Icon) GetDisplayInfo(TaskType type)
    {
        return type switch
        {
            TaskType.Summary or TaskType.SummaryAudio => ("要約", Icons.Material.Filled.Description),
            TaskType.CommentAnalysis or TaskType.CommentAnalysisAudio => ("コメント考察", Icons.Material.Filled.Forum),
            TaskType.Podcast or TaskType.PodcastAudio => ("ポッドキャスト", Icons.Material.Filled.Podcasts),
            TaskType.SpeechAudio => ("読み上げ", Icons.Material.Filled.RecordVoiceOver),
            TaskType.GetContent => ("データ取得", Icons.Material.Filled.Download),
            _ => ("その他", Icons.Material.Filled.Description)
        };
    }
}
