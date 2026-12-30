namespace AiTools.Core.Services.Prompts;

/// <summary>
/// コンテンツ情報からユーザープロンプトを構築するクラス
/// </summary>
internal static class ContentPromptBuilder
{
    /// <summary>
    /// 各種コンテンツ情報のプロンプト統合処理
    /// </summary>
    internal static string Build(
        IPromptContext? context,
        Func<IEnumerable<CommentData>?, string>? formatComments = null)
    {
        if (context is null)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        sb.AppendLine("""
            # コンテンツ情報

            """);

        // メタ情報の追加
        sb.AppendLine($"## メタ情報");
        if (!string.IsNullOrWhiteSpace(context.Source))
        {
            sb.AppendLine($"- 情報源: {context.Source}");
        }
        if (!string.IsNullOrWhiteSpace(context.YouTubeChannelName))
        {
            sb.AppendLine($"- チャンネル名: {context.YouTubeChannelName}");
        }
        if (context.ContentPublishedAt is not null)
        {
            sb.AppendLine($"- 公開日: {context.ContentPublishedAt.Value.ToPromptString()}");
        }

        sb.AppendLine();

        // テキスト情報の追加
        if (!string.IsNullOrWhiteSpace(context.Title))
        {
            sb.AppendLine($"""
                ## タイトル
                {context.Title}
                
                """);
        }

        if (context.PromptContent is not null)
        {
            sb.AppendLine($"""
                ## {context.PromptContent.ContentName}
                ```text
                {context.PromptContent.Content?.Trim()}
                ```

                """);
        }

        // コメント情報の追加
        if (formatComments is not null)
        {
            sb.AppendLine($"## {PromptCommonTemplates.NetCommentsHeading}");
            sb.AppendLine(formatComments(context.Comments));
        }

        return sb.ToString().Trim();
    }
}
