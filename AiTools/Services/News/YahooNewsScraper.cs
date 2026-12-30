namespace AiTools.Services.News;

/// <summary>
/// Yahooニュース記事 1 ページ分の抽出結果
/// </summary>
public record YahooNewsContentPage(string Title, string Content, DateTime? PublishedAt);

/// <summary>
/// Yahooニュースコメント 1 ページ分の抽出結果
/// </summary>
public record YahooNewsCommentsPage(List<CommentData> Comments, int? ParentOnlyCommentTotalCount);

/// <summary>
/// ニュースサイトのスクレイピング機能のインターフェース
/// </summary>
public interface IYahooNewsScraper
{
    /// <summary>
    /// Yahooニュース記事のタイトル、本文、公開日時の取得（allowNotFound が true の場合、404 や空本文は null を返す）
    /// </summary>
    Task<YahooNewsContentPage?> GetYahooNewsContent(string url, bool allowNotFound = false, CancellationToken token = default);

    /// <summary>
    /// Yahooニュース一覧情報の取得
    /// </summary>
    Task<List<NewsArticle>> GetYahooNewsList(string url, CancellationToken token = default);

    /// <summary>
    /// Yahooニュース記事コメントの取得（allowNotFound が true の場合、404 は null を返す）
    /// </summary>
    Task<YahooNewsCommentsPage?> GetYahooNewsComments(string commentsUrl, bool allowNotFound = false, CancellationToken token = default);
}

/// <summary>
/// Yahooニュースのスクレイピングサービスの提供
/// </summary>
public partial class YahooNewsScraper(IHttpClientFactory httpClientFactory) : IYahooNewsScraper
{
    public const string HttpClientName = "YahooNews";

    private const string ProviderName = "YahooNews";

    /// <summary>
    /// 専門家コメントのデータ構造
    /// </summary>
    private class CommentatorComment
    {
        /// <summary>
        /// コメント本文
        /// </summary>
        [JsonPropertyName("text")]
        public string? Text { get; set; }

        /// <summary>
        /// 専門家名
        /// </summary>
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        /// <summary>
        /// 参考になった数
        /// </summary>
        [JsonPropertyName("thumbsUpCount")]
        public int ThumbsUpCount { get; set; }

        /// <summary>
        /// 専門家情報
        /// </summary>
        [JsonPropertyName("commentator")]
        public Commentator? CommentatorInfo { get; set; }

        /// <summary>
        /// 投稿日時文字列
        /// </summary>
        [JsonPropertyName("postDate")]
        public string? PostDate { get; set; }
    }

    /// <summary>
    /// 専門家情報のデータ構造
    /// </summary>
    private class Commentator
    {
        /// <summary>
        /// 肩書
        /// </summary>
        [JsonPropertyName("title")]
        public string? Title { get; set; }
    }

    /// <summary>
    /// プリロード状態のデータ構造
    /// </summary>
    private class YahooPreloadedState
    {
        /// <summary>
        /// コメント全体情報
        /// </summary>
        [JsonPropertyName("commentFull")]
        public CommentFull? CommentFull { get; set; }
    }

    /// <summary>
    /// コメント全体のデータ構造
    /// </summary>
    private class CommentFull
    {
        /// <summary>
        /// 一般ユーザーコメント一覧
        /// </summary>
        [JsonPropertyName("userCommentList")]
        public List<UserComment>? UserCommentList { get; set; }

        /// <summary>
        /// 専門家コメント一覧
        /// </summary>
        [JsonPropertyName("commentatorComment")]
        public List<CommentatorComment>? CommentatorCommentList { get; set; }

        /// <summary>
        /// 親コメントの総数
        /// </summary>
        [JsonPropertyName("parentOnlyCommentTotalCount")]
        public int ParentOnlyCommentTotalCount { get; set; }
    }

    /// <summary>
    /// 一般ユーザーコメントのデータ構造
    /// </summary>
    private class UserComment
    {
        /// <summary>
        /// コメント本文
        /// </summary>
        [JsonPropertyName("text")]
        public string? Text { get; set; }

        /// <summary>
        /// 共感数
        /// </summary>
        [JsonPropertyName("empathyCount")]
        public int EmpathyCount { get; set; }

        /// <summary>
        /// 投稿日時文字列
        /// </summary>
        [JsonPropertyName("postDate")]
        public string? PostDate { get; set; }
    }

    /// <summary>
    /// プリロードされた状態を抽出する正規表現
    /// </summary>
    [GeneratedRegex(@"window\.__PRELOADED_STATE__\s*=\s*(.*?);?</script>", RegexOptions.Singleline)]
    private static partial Regex PreloadedStateRegex();

    /// <summary>
    /// Yahooニュースコメントの取得処理
    /// </summary>
    public async Task<YahooNewsCommentsPage?> GetYahooNewsComments(
        string commentsUrl,
        bool allowNotFound = false,
        CancellationToken token = default)
    {
        var httpClient = httpClientFactory.CreateClient(HttpClientName);

        // リクエストの設定および送信
        using var request = new HttpRequestMessage(HttpMethod.Get, commentsUrl);

        using var response = await httpClient.SendAsync(request, token);
        if (allowNotFound && response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await response.EnsureSuccessStatusCodeWithDetailAsync(ProviderName, token);

        // レスポンスHTMLの取得
        var htmlString = await response.Content.ReadAsStringAsync(token);

        // 対象データ部分の抽出
        var match = PreloadedStateRegex().Match(htmlString);

        if (!match.Success || string.IsNullOrWhiteSpace(match.Groups[1].Value))
        {
            // 解析失敗時の警告出力および空データ返却
            AppLog.Warning($"Yahooニュースコメントの解析に失敗しました。__PRELOADED_STATE__ が見つかりません。URL: {commentsUrl}");
            return new YahooNewsCommentsPage([], null);
        }

        // 抽出データのデシリアライズ
        var jsonString = match.Groups[1].Value.Trim();
        var preloadedState = JsonSerializer.Deserialize<YahooPreloadedState>(jsonString);

        // 取得データの構造検証
        if (preloadedState?.CommentFull is null)
        {
            AppLog.Warning($"YahooニュースコメントのJSON構造が想定と異なります (CommentFullがnull)。URL: {commentsUrl}");
        }

        var resultComments = new List<CommentData>();

        // 専門家コメントの抽出および変換処理
        if (preloadedState?.CommentFull?.CommentatorCommentList is not null)
        {
            var experts = preloadedState.CommentFull.CommentatorCommentList
                .Select(c => new
                {
                    Original = c,
                    ProcessedText = TextCleaner.ProcessComment(c.Text)
                })
                .Where(x => x.ProcessedText is not null)
                .Select(x => new CommentData(
                    Text: x.ProcessedText!,
                    UserType: CommentUserType.Expert,
                    AuthorName: x.Original.Name?.Trim(),
                    AuthorTitle: x.Original.CommentatorInfo?.Title?.Trim(),
                    PostedAt: ParseDateString(x.Original.PostDate),
                    Replies: [],
                    LikeCount: x.Original.ThumbsUpCount
                ));
            resultComments.AddRange(experts);
        }

        // 一般ユーザーコメントの抽出および変換処理
        if (preloadedState?.CommentFull?.UserCommentList is not null)
        {
            var users = preloadedState.CommentFull.UserCommentList
                .Select(c => new
                {
                    c.PostDate,
                    c.EmpathyCount,
                    ProcessedText = TextCleaner.ProcessComment(c.Text)
                })
                .Where(x => x.ProcessedText is not null)
                .Select(x => new CommentData(
                    Text: x.ProcessedText!,
                    UserType: CommentUserType.Normal,
                    AuthorName: null,
                    AuthorTitle: null,
                    PostedAt: ParseDateString(x.PostDate),
                    Replies: [],
                    LikeCount: x.EmpathyCount
                ));
            resultComments.AddRange(users);
        }

        return new YahooNewsCommentsPage(resultComments, preloadedState?.CommentFull?.ParentOnlyCommentTotalCount);
    }

    /// <summary>
    /// 即時投稿の判定用正規表現
    /// </summary>
    [GeneratedRegex(@"たった今")]
    private static partial Regex JustNowRegex();

    /// <summary>
    /// 分単位の相対日時抽出用正規表現
    /// </summary>
    [GeneratedRegex(@"(\d+)分前")]
    private static partial Regex MinutesAgoRegex();

    /// <summary>
    /// 時間単位の相対日時抽出用正規表現
    /// </summary>
    [GeneratedRegex(@"(\d+)時間前")]
    private static partial Regex HoursAgoRegex();

    /// <summary>
    /// 日単位の相対日時抽出用正規表現
    /// </summary>
    [GeneratedRegex(@"(\d+)日前")]
    private static partial Regex DaysAgoRegex();

    /// <summary>
    /// UNIXタイムスタンプ判定用正規表現
    /// </summary>
    [GeneratedRegex(@"^\d+$")]
    private static partial Regex UnixTimeRegex();

    /// <summary>
    /// Yahooニュース特有の日時文字列の解析
    /// </summary>
    private static DateTime? ParseDateString(string? rawValue)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return null;
        }

        var now = DateTime.Now;
        rawValue = rawValue.Trim();

        try
        {
            // 即時投稿の解析
            if (JustNowRegex().IsMatch(rawValue))
            {
                return now;
            }

            // 分単位の相対時間の解析
            var minMatch = MinutesAgoRegex().Match(rawValue);
            if (minMatch.Success && int.TryParse(minMatch.Groups[1].Value, out int mins))
            {
                return now.AddMinutes(-mins);
            }

            // 時間単位の相対時間の解析
            var hourMatch = HoursAgoRegex().Match(rawValue);
            if (hourMatch.Success && int.TryParse(hourMatch.Groups[1].Value, out int hours))
            {
                return now.AddHours(-hours);
            }

            // 日単位の相対時間の解析
            var dayMatch = DaysAgoRegex().Match(rawValue);
            if (dayMatch.Success && int.TryParse(dayMatch.Groups[1].Value, out int days))
            {
                return now.AddDays(-days);
            }

            // 絶対日時の解析
            if (DateTime.TryParse(rawValue, out DateTime dt))
            {
                return dt;
            }

            // UNIXタイムスタンプの解析
            if (UnixTimeRegex().IsMatch(rawValue) && double.TryParse(rawValue, out double unixTime))
            {
                return DateTimeOffset.FromUnixTimeSeconds((long)unixTime).LocalDateTime;
            }
        }
        catch
        {
            // 解析失敗時の警告出力
            AppLog.Warning($"日時の解析に失敗しました。入力値: {rawValue}");
        }

        return null;
    }

    /// <summary>
    /// Yahooニュース記事詳細の取得およびMarkdown変換
    /// </summary>
    public async Task<YahooNewsContentPage?> GetYahooNewsContent(
        string url,
        bool allowNotFound = false,
        CancellationToken token = default)
    {
        var httpClient = httpClientFactory.CreateClient(HttpClientName);

        // リクエストの設定および送信
        using var request = new HttpRequestMessage(HttpMethod.Get, url);

        using var response = await httpClient.SendAsync(request, token);
        if (allowNotFound && response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await response.EnsureSuccessStatusCodeWithDetailAsync(ProviderName, token);

        // HTML文書の読み込み
        var htmlString = await response.Content.ReadAsStringAsync(token);
        var doc = new HtmlDocument();
        doc.LoadHtml(htmlString);

        // タイトルの抽出
        var titleNode = doc.DocumentNode.SelectSingleNode("//head/title");
        if (titleNode is null)
        {
            AppLog.Warning($"タイトルの取得に失敗しました (head/titleが見つかりません)。URL: {url}");
        }

        // 不要な文言の除去と正規化
        var titleText = WebUtility.HtmlDecode(titleNode?.InnerText.Trim() ?? "タイトルなし");
        var title = titleText.Contains(" - Yahoo!ニュース")
            ? titleText[..titleText.LastIndexOf(" - Yahoo!ニュース")]
            : titleText;

        // 公開日時の抽出とパース
        DateTime? publishedAt = null;
        var dateNode = doc.DocumentNode.SelectSingleNode("//meta[@name='pubdate']");
        if (dateNode is null)
        {
            AppLog.Warning($"公開日時の取得に失敗しました (meta[@name='pubdate']が見つかりません)。URL: {url}");
        }
        else
        {
            var dateStr = dateNode.GetAttributeValue("content", "");
            if (DateTimeOffset.TryParse(dateStr, out var dto))
            {
                publishedAt = dto.LocalDateTime;
            }
            else
            {
                AppLog.Warning($"公開日時のパースに失敗しました。値: {dateStr}, URL: {url}");
            }
        }

        // 動画プレイヤー要素の取得とキャプション削除
        var videoPlayers = doc.DocumentNode.SelectNodes(
            "//div[@data-contentid or @data-shannonid] | //iframe[contains(@src, 'player')]"
        );

        if (videoPlayers is not null)
        {
            foreach (var player in videoPlayers)
            {
                var captions = player.SelectNodes("./ancestor::div[position() <= 2]//p");
                if (captions is not null)
                {
                    foreach (var caption in captions)
                    {
                        caption.Remove();
                    }
                }
            }
        }

        // 本文構成要素の取得
        var contentNodes = doc.DocumentNode.SelectNodes(
            "//div[contains(@class, 'article_body') or contains(@class, 'article-body') or @data-module='ArticleBody']" +
            "//*[self::h2 or self::p]" +
            "[not(ancestor::a[contains(@data-cl-params, '_cl_link:thum') or contains(@href, '/images/')])]"
        );

        if (contentNodes is null || contentNodes.Count == 0)
        {
            AppLog.Warning($"本文の抽出に失敗しました (article_bodyノードが見つかりません)。URL: {url}");
        }

        // 要素ごとのテキスト整形と統合
        var content = new StringBuilder();
        if (contentNodes is not null)
        {
            foreach (var node in contentNodes)
            {
                // 不要なリンク要素の除外
                var unwantedLinks = node.SelectNodes(".//a[contains(@href, 'mode=assets') or contains(@data-cl-params, '_cl_link:photo')]");
                if (unwantedLinks is not null)
                {
                    foreach (var link in unwantedLinks)
                    {
                        link.Remove();
                    }
                }

                // <br>タグを改行に置換
                var brNodes = node.SelectNodes(".//br");
                if (brNodes is not null)
                {
                    foreach (var br in brNodes)
                    {
                        br.ParentNode?.ReplaceChild(HtmlNode.CreateNode("\n"), br);
                    }
                }

                // テキストのクリーニング
                var rawText = WebUtility.HtmlDecode(node.InnerText);
                var text = TextCleaner.Normalize(rawText);

                if (string.IsNullOrEmpty(text))
                {
                    continue;
                }

                // HTMLタグに応じたマークダウン装飾
                switch (node.Name)
                {
                    case "h2":
                        content.AppendLine($"##### {text}");
                        break;
                    case "p":
                        content.AppendLine(text);
                        break;
                    default:
                        content.AppendLine(text);
                        break;
                }
                content.AppendLine();
            }
        }

        // コンテンツの空チェック
        if (content.Length == 0)
        {
            if (allowNotFound)
            {
                return null;
            }
            throw new InvalidOperationException($"ニュースの内容が空です。URL: {url}");
        }

        var normalizeTitle = TextCleaner.Normalize(title);
        var normalizeContent = TextCleaner.Normalize(content.ToString());

        return new YahooNewsContentPage(normalizeTitle, normalizeContent, publishedAt);
    }

    /// <summary>
    /// ニュース一覧情報の取得
    /// </summary>
    public async Task<List<NewsArticle>> GetYahooNewsList(string url, CancellationToken token = default)
    {
        var articles = new List<NewsArticle>();

        var httpClient = httpClientFactory.CreateClient(HttpClientName);

        // リクエストの設定および送信
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        using var response = await httpClient.SendAsync(request, token);
        await response.EnsureSuccessStatusCodeWithDetailAsync(ProviderName, token);

        // HTML文書の読み込み
        var htmlString = await response.Content.ReadAsStringAsync(token);
        var doc = new HtmlDocument();
        doc.LoadHtml(htmlString);

        // 記事項目ノードの一覧取得
        var itemNodes = doc.DocumentNode.SelectNodes("//ol[@class='newsFeed_list']/li");
        if (itemNodes is null)
        {
            AppLog.Warning($"ニュース一覧の取得に失敗しました (newsFeed_listが見つかりません)。URL: {url}");
            return articles;
        }

        int rank = 1;
        // 各記事ノードの解析およびデータ抽出
        foreach (var itemNode in itemNodes)
        {
            // リンク情報の取得と存在確認
            var linkNode = itemNode.SelectSingleNode("./a[@href]");
            if (linkNode is null)
            {
                AppLog.Debug($"ニュース項目のリンクノードが見つかりません。Rank: {rank}");
                continue;
            }

            // 各種メタデータ用ノードの取得
            string articleUrl = linkNode.GetAttributeValue("href", string.Empty);
            var titleNode = itemNode.SelectSingleNode(".//time/ancestor::div[2]/preceding-sibling::div[1]");
            var dateNode = itemNode.SelectSingleNode(".//time");
            var cmntNode = itemNode.SelectSingleNode(".//p[svg and em]");

            // 取得成否のログ出力
            if (titleNode is null)
            {
                AppLog.Debug($"タイトルの取得に失敗しました。URL: {articleUrl}");
            }
            if (dateNode is null)
            {
                AppLog.Debug($"日付の取得に失敗しました。URL: {articleUrl}");
            }

            // テキストデータの復号と整形
            string title = titleNode is not null ? WebUtility.HtmlDecode(titleNode.InnerText.Trim()) : string.Empty;
            string date = dateNode is not null ? WebUtility.HtmlDecode(dateNode.InnerText.Trim()) : string.Empty;
            string commentsPerHour = cmntNode is not null ? WebUtility.HtmlDecode(cmntNode.InnerText.Trim()) : string.Empty;

            var normalizeTitle = TextCleaner.Normalize(title);

            // 必須情報の検証とデータの永続化
            if (!string.IsNullOrWhiteSpace(articleUrl) && !string.IsNullOrEmpty(normalizeTitle) && !string.IsNullOrEmpty(date))
            {
                var cleanUrl = YahooNewsUrlValidator.GetValidUrl(articleUrl.Trim());
                if (cleanUrl is not null)
                {
                    articles.Add(new NewsArticle(normalizeTitle, date, cleanUrl, rank++, commentsPerHour));
                }
            }
        }

        // 抽出結果の検証
        if (articles.Count == 0)
        {
            AppLog.Warning($"ニュース一覧は取得できましたが、有効な記事が0件です。構造が変更されている可能性があります。URL: {url}");
        }

        return articles;
    }
}