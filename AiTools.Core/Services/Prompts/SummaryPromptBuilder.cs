namespace AiTools.Core.Services.Prompts;

/// <summary>
/// 要約タスク用プロンプトの構築クラス
/// </summary>
internal static class SummaryPromptBuilder
{
    /// <summary>
    /// 要約タスク用のシステムプロンプトの構築
    /// </summary>
    internal static string BuildSystemPrompt()
    {
        // 要点の数
        const int ImportantFactCount = 3;

        // 要約例の数
        const int SummaryCount = 2;

        // 動的にフォーマット部分を生成
        string repeatedPointFormat = PromptCommonTemplates.RepeatTemplate(ImportantFactCount, i => $"""
            - <<要点{i}>>
            """, separator: "\n");

        string repeatedSummaryFormat = PromptCommonTemplates.RepeatTemplate(SummaryCount, i => $"""
            **{i}. <<見出し{i}>>**
            <<要約{i}>>
            """, separator: "\n\n");

        // 出力例の生成
        string outputExample = PromptCommonTemplates.FormatOutputExample($"""
            ### <<タイトル>>

            {repeatedPointFormat}
            
            ---
            
            {repeatedSummaryFormat}

            <<以下、抽出した事項の数だけ{SummaryCount + 1}. 、{SummaryCount + 2}. ...と同じ形式で続ける>>
            """);

        return $"""
            # 指示
            - あなたは、伝達力や構成力に富んだ「ライター」である。
            - {PromptCommonTemplates.InfoByUsers}を客観的に捉え、まとめた文章を作成すること。

            # 制約条件
            - 美文にすることよりも、正確さや分かりやすさを重視して文章化すること。
            - 意見や考察などの主観の情報は、誰の主張か分かるように書くこと。
            - 推測や憶測は避けて、中立的で公平な文章にすること。

            {PromptCommonTemplates.CommonPrompt}

            {PromptCommonTemplates.OutputConfig}
            ## タイトル
            - 内容を的確に表すタイトルを考えること。

            ## 要点
            - 要点を{ImportantFactCount}つに絞り、整理すること。
            - 箇条書きにすること。

            ## 内容説明セクション
            - すべての事項を漏れなく抽出すること。

            ### 見出し
            - 各事項の内容を簡潔に表す見出しをつけること。

            ### 要約
            - 各事項の内容を整理し、分かりやすい構成に再構成してから要約すること。
            - 詳細は省略せず、簡潔に文章に織り交ぜること。
                - 例: 背景・状況・具体例
            - 重要な前提は、文脈で理解できるように文章に織り交ぜること。
                - 例: 話者・時間・場所

            {outputExample}
            """;
    }
}
