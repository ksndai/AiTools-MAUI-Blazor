namespace AiTools.Services.News;

/// <summary>
/// ニュース情報の取得に関する業務ロジックの定義
/// </summary>
public interface IYahooNewsService
{
    /// <summary>
    /// 記事内容および付随情報の統合的な取得
    /// </summary>
    Task<NewsContent> FetchNewsContentAsync(
        string url,
        YahooCommentOrderType commentOrder,
        Func<string, Task>? onProgress,
        Func<NewsContent, Task>? onUpdate = null,
        CancellationToken token = default);

    /// <summary>
    /// ニュース一覧情報の抽出
    /// </summary>
    Task<List<NewsArticle>> FetchNewsListAsync(string listPageUrl, CancellationToken token = default);
}

/// <summary>
/// スクレイピング処理を用いたニュース取得機能の実装
/// </summary>
public class YahooNewsService(
    IYahooNewsScraper yahooNewsScraper,
    ISettingsService settingsService) : IYahooNewsService
{
    /// <summary>
    /// 記事詳細取得の同時実行制御用セマフォ
    /// </summary>
    private static readonly ProgressSemaphore _articleContentSemaphore = new(
        ConcurrencyConstants.ArticleScrapes,
        ConcurrencyConstants.ArticleScrapes);

    /// <summary>
    /// ニュース抽出エンジン
    /// </summary>
    private readonly IYahooNewsScraper _yahooNewsScraper = yahooNewsScraper;

    /// <summary>
    /// アプリケーション設定管理
    /// </summary>
    private readonly ISettingsService _settingsService = settingsService;

    /// <summary>
    /// 最新のユーザー設定
    /// </summary>
    private AppSettings Settings => _settingsService.GetCurrentSettings();

    /// <summary>
    /// 本文取得の最大走査数
    /// </summary>
    private const int MaxPageLimit = 10;

/// <summary>
/// ニュース記事およびコメントの取得処理
/// </summary>
public async Task<NewsContent> FetchNewsContentAsync(
    string url,
    YahooCommentOrderType commentOrder,
    Func<string, Task>? onProgress,
    Func<NewsContent, Task>? onUpdate = null,
    CancellationToken token = default)
    {
        // 進捗状態の初期化
        var articleStatus = "記事準備中...";
        var commentStatus = "コメント準備中...";

        // 排他制御の待機
        await _articleContentSemaphore.WaitAsync(
            onProgress,
            "他のニュース取得完了を待機中...",
            $"{articleStatus} | {commentStatus}",
            token);

        try
        {
            // 進捗およびデータ更新の通知処理
            async Task NotifyAsync(NewsContent? updatedContent = null)
            {
                if (updatedContent is not null)
                {
                    await onUpdate.InvokeEventSafelyAsync(updatedContent);
                }

                await onProgress.InvokeEventSafelyAsync($"{articleStatus} | {commentStatus}");
            }

            // 記事情報の取得および反映
            var (title, contents, publishedAt) = await FetchNewsTitleAndContentAsync(
                url,
                async msg =>
                {
                    articleStatus = msg;
                    await NotifyAsync();
                },
                token);

            await NotifyAsync(new NewsContent
            {
                Title = title,
                Content = contents,
                PublishedAt = publishedAt
            });

            // コメントの取得および反映
            var comments = await FetchNewsCommentsAsync(
                url,
                commentOrder,
                async msg =>
                {
                    commentStatus = msg;
                    await NotifyAsync();
                },
                token);

            var finalContent = new NewsContent
            {
                Title = title,
                Content = contents,
                PublishedAt = publishedAt,
                Comments = comments
            };

            AppLog.Debug($"Yahooニュース記事取得: {url} (コメント{comments.Count}件)");
            return finalContent;
        }
        finally
        {
            _articleContentSemaphore.Release();
        }
    }

    /// <summary>
    /// 指定された記事のタイトル、複数ページの本文、公開日時の取得
    /// </summary>
    private async Task<(string title, string contents, DateTime? publishedAt)> FetchNewsTitleAndContentAsync(
        string url,
        Func<string, Task>? onProgress,
        CancellationToken token = default)
    {
        // 基準URLの構築
        var uri = new Uri(url);
        string baseUrl = uri.GetLeftPart(UriPartial.Path);

        var retContents = new List<string>();
        string retTitle = string.Empty;
        DateTime? retPublishedAt = null;

        // 複数ページに跨る記事本文の巡回取得
        for (int page = 1; page <= MaxPageLimit; page++)
        {
            await onProgress.InvokeEventSafelyAsync($"記事({page}頁)");

            // 単一ページのスクレイピング実行（2ページ目以降の404・空本文のみ終端として終了）
            var urlPage = $"{baseUrl}?page={page}";
            var pageData = await _yahooNewsScraper.GetYahooNewsContent(urlPage, allowNotFound: page > 1, token);
            if (pageData is null)
            {
                break;
            }

            // 取得データの蓄積
            retContents.Add(pageData.Content);
            if (page == 1)
            {
                retTitle = pageData.Title;
                retPublishedAt = pageData.PublishedAt;
            }

            // 次ページがある場合のアクセス間隔調整
            if (page < MaxPageLimit)
            {
                await DelayHelper.WaitScraperAsync(token);
            }
        }
        await onProgress.InvokeEventSafelyAsync($"記事完了");

        // 本文データの結合と返却
        return (retTitle, string.Join("\n\n", retContents), retPublishedAt);
    }

    /// <summary>
    /// 設定上限に基づいたコメントデータの順次取得
    /// </summary>
    private async Task<List<CommentData>> FetchNewsCommentsAsync(
        string articleUrl,
        YahooCommentOrderType commentOrder,
        Func<string, Task>? onProgress,
        CancellationToken token = default)
    {
        // コメント用URLの構築
        var uri = new Uri(articleUrl);
        string basePath = uri.GetLeftPart(UriPartial.Path);
        var commentsUrl = basePath.EndsWith('/') ? $"{basePath}comments" : $"{basePath}/comments";

        // 並び替えパラメータの特定
        var order = commentOrder switch
        {
            YahooCommentOrderType.Recommended => "recommended",
            YahooCommentOrderType.Newer => "newer",
            _ => "recommended"
        };

        var comments = new List<CommentData>();
        int limit = Settings.Generation.MaxCommentCount;

        // 最大取得ページ数の算出（1ページあたり10件）
        const int commentsPerPage = 10;
        int maxPages = Math.Max(1, (int)Math.Ceiling(limit / (double)commentsPerPage));

        // コメント全ページの巡回取得
        for (int page = 1; page <= maxPages; page++)
        {
            await onProgress.InvokeEventSafelyAsync($"コメント({page}頁)");

            // 単一ページのコメント取得実行（2ページ目以降の404のみ終端として終了）
            var commentsUrlPage = $"{commentsUrl}?order={order}&page={page}";
            var pageData = await _yahooNewsScraper.GetYahooNewsComments(commentsUrlPage, allowNotFound: page > 1, token);

            // 終端到達データの判定
            if (pageData is null || pageData.Comments.Count == 0)
            {
                break;
            }

            // 取得データの追加
            comments.AddRange(pageData.Comments);

            // 1ページ目から親コメント総数が取得できた場合、不要な次ページリクエストを抑制
            if (page == 1 && pageData.ParentOnlyCommentTotalCount is > 0)
            {
                int totalPages = (int)Math.Ceiling(pageData.ParentOnlyCommentTotalCount.Value / (double)commentsPerPage);
                maxPages = Math.Min(maxPages, totalPages);
            }

            // 次ページがある場合のアクセス間隔調整
            if (page < maxPages)
            {
                await DelayHelper.WaitScraperAsync(token);
            }
        }
        await onProgress.InvokeEventSafelyAsync($"コメント完了");

        return [.. comments
            .OrderByDescending(c => c.UserType == CommentUserType.Expert)
            .ThenByDescending(c => c.LikeCount)
            .Take(limit)];
    }

    /// <summary>
    /// 一覧ページからのサマリー情報一括取得
    /// </summary>
    public async Task<List<NewsArticle>> FetchNewsListAsync(string listPageUrl, CancellationToken token = default)
    {
        await DelayHelper.EnsureIntervalAsync(nameof(YahooNewsService), token);

        // ニュース一覧データの抽出
        var articles = await _yahooNewsScraper.GetYahooNewsList(listPageUrl, token);

        AppLog.Debug($"Yahooニュース一覧取得: {listPageUrl} ({articles.Count}件)");
        return articles;
    }
}