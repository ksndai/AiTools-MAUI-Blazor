namespace AiTools.Core.Share.Utilities;

/// <summary>
/// 画面表示用テキストの加工補助
/// </summary>
public static class DisplayTextHelper
{
    /// <summary>
    /// 指定文字数でのテキスト省略処理
    /// </summary>
    public static string GetDisplayShortText(string text, int displayLength = UiConstants.DisplayShortTextLength)
        => MarkdownHelper.ToShortPlainText(text, displayLength);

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
    /// 機密文字列を末尾4文字のみ残してマスクする
    /// 例: "AIzaSyD-xxx...1234" -> "...1234"
    /// </summary>
    public static string MaskSecret(string? secret, int minLength = 8)
    {
        if (string.IsNullOrWhiteSpace(secret))
        {
            return "********";
        }

        var trimmed = secret.Trim();
        if (trimmed.Length < minLength || trimmed.Length <= 4)
        {
            return "********";
        }

        return $"...{trimmed[^4..]}";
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
