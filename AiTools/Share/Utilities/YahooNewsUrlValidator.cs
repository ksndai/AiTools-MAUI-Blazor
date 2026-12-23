namespace AiTools.Share.Utilities;

/// <summary>
/// Yahoo!ニュースのURL検証および正規化を行うユーティリティクラス
/// </summary>
public static partial class YahooNewsUrlValidator
{
    /// <summary>
    /// Yahoo!ニュースの記事URLパターンを照合するための正規表現
    /// </summary>
    [GeneratedRegex(@"^https?:\/\/news\.yahoo\.co\.jp\/articles\/[a-z0-9]+", RegexOptions.IgnoreCase)]
    private static partial Regex YahooArticleUrlRegex();

    /// <summary>
    /// 入力テキストからの有効なYahoo!ニュース記事URLの取得
    /// </summary>
    public static string? GetValidUrl(string? inputText)
    {
        // 入力値の検証
        if (string.IsNullOrWhiteSpace(inputText))
        {
            return null;
        }

        // テキスト内からのURLの抽出
        var extractedUrl = TextCleaner.ExtractFirstUrl(inputText);
        if (extractedUrl is null)
        {
            return null;
        }

        // リダイレクトの解消と実URLの取得
        string actualUrl = ExtractActualNewsUrl(extractedUrl);

        // 記事URL形式の妥当性検証
        var match = YahooArticleUrlRegex().Match(actualUrl);
        if (match.Success)
        {
            return match.Value;
        }
        else
        {
            return null;
        }
    }

    /// <summary>
    /// リダイレクト用URLからの本来の記事URLの抽出
    /// </summary>
    private static string ExtractActualNewsUrl(string inputUrl)
    {
        try
        {
            // 対象ホストの判定
            if (!Uri.TryCreate(inputUrl, UriKind.Absolute, out Uri? uri) ||
                !uri.Host.Equals("approach.yahoo.co.jp", StringComparison.OrdinalIgnoreCase))
            {
                return inputUrl;
            }

            // クエリパラメータからの遷移先URLの取得
            var queryParams = HttpUtility.ParseQueryString(uri.Query);
            var srcUrl = queryParams["src"];

            if (!string.IsNullOrEmpty(srcUrl))
            {
                string decodedUrl = srcUrl;
                string prevUrl;

                // 多重エンコードの完全なデコード
                do
                {
                    prevUrl = decodedUrl;
                    decodedUrl = HttpUtility.UrlDecode(prevUrl);
                }
                while (decodedUrl != prevUrl);

                return decodedUrl;
            }
        }
        catch (Exception ex)
        {
            // 解析失敗時のフォールバック処理
            Log.Warning(ex, "URLの解析に失敗しました。{inputUrl}", inputUrl);
            return inputUrl;
        }

        return inputUrl;
    }
}
