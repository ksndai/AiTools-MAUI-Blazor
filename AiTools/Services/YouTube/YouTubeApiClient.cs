namespace AiTools.Services.YouTube;

/// <summary>
/// YouTube Data APIとの通信インターフェース
/// </summary>
public interface IYouTubeApiClient
{
    /// <summary>
    /// 指定された動画のコメントおよびメタデータの取得
    /// </summary>
    Task<YouTubeVideoDetail> GetYoutubeCommentsAndMeta(string videoId, int commentFetchLimit, YouTubeCommentOrderType commentOrderType, CancellationToken token = default);
}

/// <summary>
/// YouTube Data APIクライアントの実装クラス
/// </summary>
public partial class YouTubeApiClient : IYouTubeApiClient, IDisposable
{
    /// <summary>
    /// アプリケーション名
    /// </summary>
    private const string ApplicationName = "AiTools";

    /// <summary>
    /// snippetリソース要求用のパラメータ名
    /// </summary>
    private const string SnippetPart = "snippet";

    /// <summary>
    /// snippetおよびrepliesリソース要求用のパラメータ名
    /// </summary>
    private const string SnippetRepliesPart = "snippet,replies";

    /// <summary>
    /// コメント無効エラーの理由名
    /// </summary>
    private const string CommentsDisabledReason = "commentsDisabled";

    /// <summary>
    /// 設定情報サービス
    /// </summary>
    private readonly ISettingsService _settingsService;

    /// <summary>
    /// HTTPメッセージハンドラ
    /// </summary>
    private readonly HttpMessageHandler _httpMessageHandler;

    /// <summary>
    /// 正規表現による不要文字列の除去
    /// </summary>
    [GeneratedRegex(@"^[\u200B-\u200D\uFEFF\s]+")]
    private static partial Regex CommentRegex();

    /// <summary>
    /// 破棄済み状態管理フラグ
    /// </summary>
    private bool _isDisposed;

    /// <summary>
    /// コンストラクタ
    /// </summary>
    public YouTubeApiClient(ISettingsService settingsService, IConnectivity connectivity)
    {
        _settingsService = settingsService;
        _httpMessageHandler = new ConnectivityHandler(connectivity)
        {
            InnerHandler = HttpHandlerFactory.CreateCommonHandler()
        };
    }

    /// <summary>
    /// 内部HTTPメッセージハンドラの破棄
    /// </summary>
    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _httpMessageHandler.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// カスタムHttpClient生成用のファクトリクラス
    /// </summary>
    private class CustomHttpClientFactory(HttpMessageHandler handler) : Google.Apis.Http.IHttpClientFactory
    {
        /// <summary>
        /// HttpClientの生成
        /// </summary>
        public ConfigurableHttpClient CreateHttpClient(CreateHttpClientArgs args)
        {
            var configurableHandler = new ConfigurableMessageHandler(handler);
            return new ConfigurableHttpClient(configurableHandler);
        }
    }

    /// <summary>
    /// YouTube APIサービスの初期化および取得
    /// </summary>
    private YouTubeService GetYouTubeService()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        // APIキーの取得と検証
        var apiKey = _settingsService.GetCurrentSettings().YouTube.ApiKey;
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("YouTube APIキーが設定されていません。");
        }

        // APIサービスの初期化および生成
        return new YouTubeService(new BaseClientService.Initializer
        {
            ApiKey = apiKey,
            ApplicationName = ApplicationName,
            HttpClientFactory = new CustomHttpClientFactory(_httpMessageHandler)
        });
    }

    /// <summary>
    /// 指定された動画のコメントおよびメタデータの取得
    /// </summary>
    public async Task<YouTubeVideoDetail> GetYoutubeCommentsAndMeta(
        string videoId,
        int commentFetchLimit,
        YouTubeCommentOrderType commentOrderType,
        CancellationToken token = default)
    {
        // 動画のメタデータ情報の取得
        var (title, description, channelName, publishedAt, videoChannelId) = await GetVideoMetadataAsync(videoId, token);

        // コメント情報の取得と解析処理
        var comments = await GetCommentsAsync(videoId, commentFetchLimit, commentOrderType, videoChannelId, token);

        // 動画詳細情報の構築と返却
        return new YouTubeVideoDetail
        {
            Comments = comments,
            Title = TextCleaner.Normalize(title),
            Description = TextCleaner.Normalize(description),
            PublishedAt = publishedAt,
            ChannelName = TextCleaner.Normalize(channelName)
        };
    }

    /// <summary>
    /// 動画のメタデータ情報の非同期取得
    /// </summary>
    private async Task<(string Title, string Description, string ChannelName, DateTime? PublishedAt, string VideoChannelId)> GetVideoMetadataAsync(
        string videoId,
        CancellationToken token)
    {
        // 共有 _httpMessageHandler が YouTubeService.Dispose() で巻き添え破棄されるのを防ぐため using しない
        var youtubeService = GetYouTubeService();
        var videoRequest = youtubeService.Videos.List(SnippetPart);
        videoRequest.Id = videoId;

        // 動画メタデータ要求の実行
        var videoResponse = await videoRequest.ExecuteAsync(token);
        var videoItem = videoResponse.Items.FirstOrDefault();

        // 各メタデータ値の抽出
        var title = videoItem?.Snippet?.Title ?? string.Empty;
        var description = videoItem?.Snippet?.Description ?? string.Empty;
        var channelName = videoItem?.Snippet?.ChannelTitle ?? string.Empty;
        var publishedAt = videoItem?.Snippet?.PublishedAtDateTimeOffset?.LocalDateTime;
        var videoChannelId = videoItem?.Snippet?.ChannelId ?? string.Empty;

        return (title, description, channelName, publishedAt, videoChannelId);
    }

    /// <summary>
    /// 条件に合致するコメント一覧の取得および整形処理
    /// </summary>
    private async Task<List<CommentData>> GetCommentsAsync(
        string videoId,
        int commentFetchLimit,
        YouTubeCommentOrderType commentOrderType,
        string videoChannelId,
        CancellationToken token)
    {
        try
        {
            // 共有 _httpMessageHandler が YouTubeService.Dispose() で巻き添え破棄されるのを防ぐため using しない
            var youtubeService = GetYouTubeService();
            var apiOrder = commentOrderType switch
            {
                YouTubeCommentOrderType.Time => CommentThreadsResource.ListRequest.OrderEnum.Time,
                YouTubeCommentOrderType.Relevance => CommentThreadsResource.ListRequest.OrderEnum.Relevance,
                _ => CommentThreadsResource.ListRequest.OrderEnum.Relevance
            };

            // コメント要求の構築と設定
            var commentRequest = youtubeService.CommentThreads.List(SnippetRepliesPart);
            commentRequest.VideoId = videoId;
            commentRequest.MaxResults = commentFetchLimit;
            commentRequest.Order = apiOrder;
            commentRequest.TextFormat = CommentThreadsResource.ListRequest.TextFormatEnum.PlainText;

            // コメント要求の実行
            var commentResponse = await commentRequest.ExecuteAsync(token);

            // 取得結果の検証
            if (commentResponse?.Items is null)
            {
                return [];
            }

            // コメントスレッドの解析処理
            var comments = ParseCommentThreads(commentResponse.Items, videoChannelId);
            return [.. comments
                .OrderByDescending(c => c.UserType == CommentUserType.Author)
                .ThenByDescending(c => c.LikeCount)];
        }
        catch (Google.GoogleApiException e) when (e.Error?.Errors?.Any(err => err.Reason == CommentsDisabledReason) == true)
        {
            // コメント無効化時の例外ハンドリング
            return [];
        }
    }

    /// <summary>
    /// コメントスレッドリストからコメントデータリストへの変換処理
    /// </summary>
    private static List<CommentData> ParseCommentThreads(
        IList<Google.Apis.YouTube.v3.Data.CommentThread> items,
        string videoChannelId)
    {
        // コメント格納用リストの初期化
        var comments = new List<CommentData>();

        foreach (var item in items)
        {
            // 親コメントの存在確認
            var topLevel = item.Snippet?.TopLevelComment?.Snippet;
            if (topLevel is null)
            {
                continue;
            }

            // 投稿者種別の判定
            bool isParentAuthor = topLevel.AuthorChannelId?.Value == videoChannelId;
            var parentUserType = isParentAuthor ? CommentUserType.Author : CommentUserType.Normal;
            string authorChannelName = topLevel.AuthorDisplayName;

            // スレッド内の全投稿者名の収集（親コメント + 返信コメント）
            var threadAuthors = GetThreadAuthors(authorChannelName, item.Replies?.Comments);
            var sortedThreadAuthors = threadAuthors.OrderByDescending(name => name.Length).ToList();

            // 返信コメントデータの構築
            var repliesList = ParseReplies(item.Replies?.Comments, videoChannelId, sortedThreadAuthors);

            // コメント本文のクレンジング処理
            var rawParentText = TextCleaner.ProcessComment(topLevel.TextDisplay) ?? string.Empty;
            var (invalidMentions, cleanParentText) = CleanMentions(rawParentText, sortedThreadAuthors);

            if (invalidMentions)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(cleanParentText))
            {
                continue;
            }

            // 親コメントデータの構築
            var parentComment = new CommentData(
                Text: cleanParentText,
                UserType: parentUserType,
                AuthorName: null,
                AuthorTitle: null,
                PostedAt: topLevel.PublishedAtDateTimeOffset?.LocalDateTime,
                Replies: repliesList,
                LikeCount: (int)(topLevel.LikeCount ?? 0)
            );

            // 有効なコメントの追加処理
            comments.Add(parentComment);
        }

        return comments;
    }

    /// <summary>
    /// 親コメントおよび返信コメントの投稿者の一意な収集処理
    /// </summary>
    private static HashSet<string> GetThreadAuthors(
        string parentAuthorChannelName,
        IList<Google.Apis.YouTube.v3.Data.Comment>? replies)
    {
        // 投稿者保持用セットの初期化
        var threadAuthors = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(parentAuthorChannelName))
        {
            threadAuthors.Add(parentAuthorChannelName);
        }

        // 返信コメントからの投稿者抽出
        if (replies is not null)
        {
            foreach (var reply in replies)
            {
                string replyAuthorChannelName = reply.Snippet?.AuthorDisplayName ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(replyAuthorChannelName))
                {
                    threadAuthors.Add(replyAuthorChannelName);
                }
            }
        }

        return threadAuthors;
    }

    /// <summary>
    /// 返信コメント一覧の解析およびリスト化処理
    /// </summary>
    private static List<CommentData> ParseReplies(
        IList<Google.Apis.YouTube.v3.Data.Comment>? replies,
        string videoChannelId,
        List<string> sortedThreadAuthors)
    {
        // 返信リストの初期化と存在検証
        var repliesList = new List<CommentData>();
        if (replies is null)
        {
            return repliesList;
        }

        // 投稿日による並び替え
        var sortedReplies = replies
            .Where(r => r.Snippet is not null)
            .OrderBy(r => r.Snippet.PublishedAtDateTimeOffset);

        foreach (var reply in sortedReplies)
        {
            // 投稿者種別の判定
            bool isReplyAuthor = reply.Snippet.AuthorChannelId?.Value == videoChannelId;
            var replyUserType = isReplyAuthor ? CommentUserType.Author : CommentUserType.Normal;

            // 返信本文のクレンジング処理
            var rawReplyText = TextCleaner.ProcessComment(reply.Snippet.TextDisplay) ?? string.Empty;
            var (invalidMentions, cleanReplyText) = CleanMentions(rawReplyText, sortedThreadAuthors);

            if (invalidMentions)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(cleanReplyText))
            {
                continue;
            }

            // 返信データの構築
            var replyData = new CommentData(
                Text: cleanReplyText,
                UserType: replyUserType,
                AuthorName: null,
                AuthorTitle: null,
                PostedAt: reply.Snippet.PublishedAtDateTimeOffset?.LocalDateTime,
                Replies: [],
                LikeCount: (int)(reply.Snippet.LikeCount ?? 0)
            );

            repliesList.Add(replyData);
        }

        return repliesList;
    }

    /// <summary>
    /// コメント本文から、登録された投稿者名およびそれに紐付くメンションを除去
    /// </summary>
    private static (bool, string) CleanMentions(string text, List<string> authorNames)
    {
        // 入力値の有効性検証
        if (string.IsNullOrEmpty(text) || authorNames.Count == 0)
        {
            return (false, text);
        }

        text = CommentRegex().Replace(text, "");

        if (text.StartsWith('@'))
        {
            // 投稿者名およびメンションの置換除去処理
            foreach (var name in authorNames)
            {
                var cleanName = CommentRegex().Replace(name, "");
                var pattern = '^' + Regex.Escape(cleanName);
                var updatedText = Regex.Replace(text, pattern, "", RegexOptions.IgnoreCase);

                if (updatedText != text)
                {
                    return (false, updatedText);
                }
            }
            return (true, text);
        }

        return (false, text);
    }
}