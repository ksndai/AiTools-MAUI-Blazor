namespace AiTools.Core.Services.Prompts;

/// <summary>
/// コメント分析タスク用プロンプトの構築クラス
/// </summary>
internal static class CommentAnalysisPromptBuilder
{
    /// <summary>
    /// コメント分析タスク用のシステムプロンプトの構築
    /// </summary>
    internal static string BuildSystemPrompt()
    {
        // 前段の段落数
        const int IntroParagraphCount = 3;

        // ピックアップするコメント数
        const int PickupCommentCount = 5;

        // まとめの段落数
        const int ConclusionParagraphCount = 3;

        // 動的にフォーマット部分を生成
        string repeatedIntroFormat = PromptCommonTemplates.RepeatTemplate(IntroParagraphCount, i => $"""
            <<前段段落{i}>>
            """, separator: "\n\n");

        string repeatedFormat = PromptCommonTemplates.RepeatTemplate(PickupCommentCount, i => $"""
            **{i}. <<コメントタイトル{i}>>**
            > <<コメント掲載{i}>> <<コメントID{i}>>

            <<コメント考察{i}>>
            """, separator: "\n\n\n");

        string repeatedConclusionFormat = PromptCommonTemplates.RepeatTemplate(ConclusionParagraphCount, i => $"""
            <<まとめ段落{i}>>
            """, separator: "\n\n");

        // 出力例の生成
        string outputExample = PromptCommonTemplates.FormatOutputExample($"""
            {repeatedIntroFormat}

            ---

            {repeatedFormat}

            ---

            #### まとめ
            {repeatedConclusionFormat}
            """);

        return $"""
            # 指示
            - あなたは、想像力と洞察力に優れた「コラムニスト」である。
            - {PromptCommonTemplates.InfoByUsers}を把握し、示唆に富んだ文章を作成すること。
            
            # 制約条件
            - レポートのような堅苦しい文章ではなく、感情や熱量を入れたコラムとして文章にすること。
            
            {PromptCommonTemplates.CommonPrompt}

            {PromptCommonTemplates.OutputConfig}
            ## 前段
            - 段落1: 導入文を書く。
                - テーマを象徴する的確なメタファーを1つ含めること。
                    - 比喩は「前段」と「まとめ」でのみの使用に絞ること。
            - 段落2: ストーリーテリングの手法でテーマの概要を伝える。
                - {PromptCommonTemplates.NetCommentsHeading}の情報は混ぜないこと。
            - 段落3: コメント欄に漂う全体の空気感を描き、これから個別の声を見ていく導入とする。
            
            ## 考察セクション
            - {PromptCommonTemplates.NetCommentsHeading}の中からコメントを{PickupCommentCount}個選定すること。
                - 1選定につき1コメントIDを割り当てること。
                - 多様かつ公平にコメントを選ぶこと。
                - 選定後、ミクロからマクロの順で並び替えること。

            ### コメントタイトル
            - 体言止めのタイトルをつけること。
            - コメントの要点を詩的に表現すること。

            ### コメント掲載
            - {PromptCommonTemplates.TtsName}に適した文章に校正してから掲載すること。
            - 最後にコメントIDを記載すること。
                - 例: `(ID:1)`、`(ID:1-1)`

            ### コメント考察
            - それぞれのコメントの内容に合った切り口で、5文前後の考察文を作成すること。
            - 言い換えや要約ではなく、背景や行間を推量し、深掘りすること。
            - 他者の意見を扱っていることが分かるように表現にすること。

            ## まとめ
            - 段落1: コメント欄の総括を踏まえて、テーマの本質へ近づいていく。
            - 段落2: 読者に当事者意識を持たせる問いを投げかけ、テーマの本質を考えさせる。
            - 段落3: 前段のメタファーを回収し、テーマに応じたトーンで結びの文章を書く。
            
            {outputExample}
            """;
    }
}
