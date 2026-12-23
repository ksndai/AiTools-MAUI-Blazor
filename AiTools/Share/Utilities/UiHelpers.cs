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

/// <summary>
/// 画面表示用テキストの加工補助
/// </summary>
public static class DisplayTextHelper
{
    /// <summary>
    /// 指定文字数でのテキスト省略処理
    /// </summary>
    public static string GetDisplayShortText(string text, int displayLength = UiConstants.DisplayShortTextLength)
    {
        // マークダウン除去によるプレーンテキスト化
        var plainText = MarkdownHelper.ToPlainText(text);
        // 改行除去
        plainText = plainText.Replace("\r\n", "").Replace("\r", "").Replace("\n", "");

        // 文字数制限に基づいた切り出し処理
        return plainText.Length > displayLength
        ? $"{new string(plainText.AsSpan(0, displayLength))}..."
        : plainText;
    }

    /// <summary>
    /// ポッドキャスト対話形式のテキスト構築
    /// </summary>
    public static string GetCopyPodcastText(List<DialogueEntry> dialogues)
    {
        // 発話者名と内容の結合処理
        return string.Join(Environment.NewLine + Environment.NewLine,
        dialogues.Select(d =>
            $"{SpeakerName.GetDisplayName(d.Speaker)}: {d.Text}"));
    }

    /// <summary>
    /// 階層構造表現用のインデント文字列生成
    /// </summary>
    public static string GetTreeIndent(int level)
    {
        // 階層深さに応じた記号の生成
        int dashCount = Math.Max(0, level);
        return "└" + new string('─', dashCount) + " ";
    }
}

/// <summary>
/// AIプロバイダーの表示名称制御
/// </summary>
public static class DisplayProviderHelper
{
    /// <summary>
    /// プロバイダー識別子からの表示名変換
    /// </summary>
    public static string GetProviderDisplayName(AiProviderType? type)
    {
        // 未設定時のデフォルト名称返却
        if (!type.HasValue)
        {
            return "不明";
        }

        // 定義済み名称の取得
        return SupportedProviders.GetDisplayName(type.Value);
    }
}

/// <summary>
/// AIモデルの表示名称制御
/// </summary>
public static class DisplayModelHelper
{
    /// <summary>
    /// モデル名からプロバイダープレフィックスを除去した表示用名称を取得
    /// 例: "google/gemini-2.5-flash" -> "gemini-2.5-flash"
    /// </summary>
    public static string GetCleanModelName(string? modelName)
    {
        if (string.IsNullOrWhiteSpace(modelName))
        {
            return string.Empty;
        }

        int lastSlashIndex = modelName.LastIndexOf('/');
        if (lastSlashIndex >= 0 && lastSlashIndex < modelName.Length - 1)
        {
            return modelName[(lastSlashIndex + 1)..];
        }

        return modelName;
    }
}