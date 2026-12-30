namespace AiTools.Core.Services.Prompts;

/// <summary>
/// コメント一覧のプロンプト用フォーマットを行うクラス
/// </summary>
internal static class CommentPromptFormatter
{
    /// <summary>
    /// コメント一覧のプロンプト用フォーマットへの変換
    /// </summary>
    internal static string Format(
        IEnumerable<CommentData>? comments,
        GenerationSettings? limits = null)
    {
        if (comments is null)
        {
            return "(コメントがありません。)";
        }

        int maxCommentLen = limits?.MaxCommentLengthToAnalyze ?? 0;
        int effectiveMaxCount = limits?.MaxCommentCount ?? int.MaxValue;

        var targetRoots = comments
            .Where(c => !string.IsNullOrWhiteSpace(c.Text))
            .Take(effectiveMaxCount)
            .ToList();

        if (targetRoots.Count == 0)
        {
            return "(コメントがありません。)";
        }

        var sb = new StringBuilder();

        void AppendCommentRecursive(CommentData comment, string singleLineText, int depth, string path)
        {
            var text = singleLineText;
            if (maxCommentLen > 0 && text.Length > maxCommentLen)
            {
                text = text[..maxCommentLen] + "……";
            }

            // メタデータの構築
            var meta = new List<string>();
            if (depth > 0)
            {
                meta.Add("[返信]");
            }
            if (comment.PostedAt.HasValue)
            {
                meta.Add($"[{comment.PostedAt.Value.ToPromptShortString()}]");
            }
            if (comment.UserType != CommentUserType.Normal)
            {
                meta.Add($"[{comment.GetAuthorPrompt()}]");
            }

            var indent = new string(' ', depth * 2);
            var metaStr = meta.Count > 0 ? $" {string.Join(" ", meta)}" : "";

            sb.AppendLine($"{indent}- [ID:{path}]{metaStr} {text}");

            // 子コメントへの再帰呼び出し
            if (comment.Replies is null)
            {
                return;
            }

            int childIdx = 1;
            foreach (var reply in comment.Replies)
            {
                var replyText = TextCleaner.ToSingleLine(reply.Text);
                if (string.IsNullOrWhiteSpace(replyText))
                {
                    continue;
                }

                AppendCommentRecursive(reply, replyText, depth + 1, $"{path}-{childIdx}");
                childIdx++;
            }
        }

        int rootIdx = 1;
        foreach (var root in targetRoots)
        {
            var rootText = TextCleaner.ToSingleLine(root.Text);
            if (string.IsNullOrWhiteSpace(rootText))
            {
                continue;
            }

            AppendCommentRecursive(root, rootText, 0, rootIdx.ToString());
            rootIdx++;
        }

        return sb.ToString();
    }
}
