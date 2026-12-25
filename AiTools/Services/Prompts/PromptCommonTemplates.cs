namespace AiTools.Services.Prompts;

/// <summary>
/// プロンプト間で共有される共通文言・テンプレート整形ヘルパー
/// </summary>
internal static class PromptCommonTemplates
{
    /// <summary>
    /// ユーザー提供情報の呼称定義
    /// </summary>
    internal const string InfoByUsers = "ユーザーが提供した情報";

    /// <summary>
    /// 出力詳細見出しの定義
    /// </summary>
    internal const string OutputConfig = "# 出力内容詳細";

    /// <summary>
    /// 出力形式見出しの定義
    /// </summary>
    internal const string OutputFormat = "出力テンプレート";

    /// <summary>
    /// ネットのコメント見出しの定義
    /// </summary>
    internal const string NetCommentsHeading = "ネットのコメント";

    /// <summary>
    /// 音声合成(TTS)の呼称定義
    /// </summary>
    private const string TtsName = "音声合成(TTS)";

    /// <summary>
    /// システム共通プロンプト
    /// </summary>
    internal static string CommonPrompt => $"""
        {PremisePrompt}

        {DatePrompt}

        {ReadabilityPrompt}

        {TtsPrompt}

        {MarkdownPrompt}
        """;

    /// <summary>
    /// 日付情報のプロンプト断片
    /// </summary>
    internal static string DatePrompt => $"""
        ## 日付の扱い
        - 現在日付は{DateTime.Now.ToPromptString()}とし、日付を特定する際の基準とすること。
        """;

    /// <summary>
    /// 情報の優先順位に関するプロンプト断片
    /// </summary>
    internal static string PremisePrompt => $"""
        ## {InfoByUsers}の扱い
        - 前提とするが、文脈から明らかなミス(誤字・言い間違いなど)は直して使うこと。
        """;

    /// <summary>
    /// マークダウン形式等の出力ルール定義
    /// </summary>
    internal static string MarkdownPrompt => $"""
        # 出力形式
        - マークダウン形式で「{OutputFormat}」通りの文字列のみ出力すること。
        - 出力全体を`markdown`指定のコードブロックで囲んで出力すること。
        - 「{OutputFormat}」内の二重山括弧`<< >>`によるプレースホルダは、適切に置き換えて出力すること。
        """;

    /// <summary>
    /// 可読性に関するプロンプト断片
    /// </summary>
    internal static string ReadabilityPrompt => $"""
        ## 全体の文体と読みやすさ
        - 読み物として自然な文章にすること。
        - 難しい語彙や専門用語は避け、平易な文言を使用すること。
        - 基本的に敬体(です・ます調)を使用すること。
        """;

    /// <summary>
    /// 音声合成利用時の配慮事項に関するプロンプト断片
    /// </summary>
    internal static string TtsPrompt => $"""
        ## {TtsName}への配慮
        - 丸括弧`（ ）`や隅付き括弧`【 】`による補足・注釈・ルビの表記は行わず、文脈で理解できるようにすること。
        - 熟語や慣用表現を除いて、数値は半角の算用数字で表記すること。
            - NG例: 三人、１００円、1人ひとり、1瞬、1期1会
            - OK例: 3人、100円、一人ひとり、一瞬、一期一会
        - 句読点を適切に使用し省略しないこと。
        - 読み間違えやすい語は、ひらがなで表記すること。
        """;

    /// <summary>
    /// テンプレートの繰り返し生成と結合処理
    /// </summary>
    internal static string RepeatTemplate(int count, Func<int, string> templateProvider, string? separator = null)
    {
        if (count <= 0)
        {
            return string.Empty;
        }

        // テンプレートを繰り返し生成
        var blocks = Enumerable.Range(1, count)
                             .Select(templateProvider);

        // セパレーターの選択
        separator = separator is null ? "\n\n---\n\n" : separator;

        // 生成したブロックをセパレーターで結合して返す
        return string.Join(separator, blocks);
    }

    /// <summary>
    /// テンプレートをコードブロックで囲み、統一された出力例セクションを生成
    /// </summary>
    internal static string FormatOutputExample(string templateContent) => $"""
        # {OutputFormat}
        ```markdown
        {templateContent.Trim()}
        ```
        """;
}
