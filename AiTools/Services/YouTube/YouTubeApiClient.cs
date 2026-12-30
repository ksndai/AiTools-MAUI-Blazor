namespace AiTools.Services.YouTube;

/// <summary>
/// YouTube Data APIとの通信インターフェース
/// </summary>
public interface IYouTubeApiClient
{
    /// <summary>
    /// 指定された動画のコメントおよびメタデータの取得
    /// </summary>
    Task<YouTubeVideoDetail> GetYouTubeVideoInfoAsync(
        string videoId,
        YouTubeCommentOrderType commentOrderType,
        CancellationToken token = default);
}

/// <summary>
/// YouTube Data API v3 RESTクライアントの実装クラス
/// </summary>
public partial class YouTubeApiClient(
    IHttpClientFactory httpClientFactory,
    ISettingsService settingsService) : IYouTubeApiClient
{
    /// <summary>
    /// Named HttpClient 識別名
    /// </summary>
    public const string HttpClientName = "YouTube";

    /// <summary>
    /// プロバイダー名
    /// </summary>
    private const string ProviderName = "YouTube Data API";

    /// <summary>
    /// コメント先頭の不可視文字・空白および連続する @メンション を除去する正規表現
    /// </summary>
    [GeneratedRegex(@"^[\u200B-\u200D\uFEFF\s]*(?:@\S+\s*)+")]
    private static partial Regex LeadingMentionRegex();

    /// <summary>
    /// 指定された動画のコメントおよびメタデータの取得
    /// </summary>
    public async Task<YouTubeVideoDetail> GetYouTubeVideoInfoAsync(
        string videoId,
        YouTubeCommentOrderType commentOrderType,
        CancellationToken token = default)
    {
        var settings = settingsService.GetCurrentSettings();
        var apiKey = settings.YouTube.ApiKey;
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("YouTube APIキーが設定されていません。");
        }

        var httpClient = httpClientFactory.CreateClient(HttpClientName);

        // 動画のメタデータ情報の取得
        var (title, description, channelName, publishedAt, videoChannelId) =
            await GetVideoMetadataAsync(httpClient, apiKey, videoId, token);

        // コメント情報の取得と解析処理
        var comments = await GetCommentsAsync(
            httpClient, apiKey, videoId, settings.Generation.MaxCommentCount, commentOrderType, videoChannelId, token);

        AppLog.Debug($"YouTube動画情報取得: {videoId} (コメント{comments.Count}件)");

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
    private static async Task<(string Title, string Description, string ChannelName, DateTime? PublishedAt, string VideoChannelId)> GetVideoMetadataAsync(
        HttpClient httpClient,
        string apiKey,
        string videoId,
        CancellationToken token)
    {
        var url = $"videos?part=snippet&id={Uri.EscapeDataString(videoId)}";
        using var request = new HttpRequestMessage(HttpMethod.Get, url)
            .AddGoogleApiKey(apiKey);
        using var response = await httpClient.SendAsync(request, token);
        await response.EnsureSuccessStatusCodeWithDetailAsync(ProviderName, token);

        var videoResponse = await response.Content.ReadFromJsonAsync<VideoListResponse>(
            AppJsonSerializerOptions.ApiCamelCase,
            cancellationToken: token);

        var snippet = videoResponse?.Items?.FirstOrDefault()?.Snippet;
        return (
            snippet?.Title ?? string.Empty,
            snippet?.Description ?? string.Empty,
            snippet?.ChannelTitle ?? string.Empty,
            snippet?.PublishedAt?.LocalDateTime,
            snippet?.ChannelId ?? string.Empty);
    }

    /// <summary>
    /// 条件に合致するコメント一覧の取得および整形処理
    /// </summary>
    private static async Task<List<CommentData>> GetCommentsAsync(
        HttpClient httpClient,
        string apiKey,
        string videoId,
        int commentFetchLimit,
        YouTubeCommentOrderType commentOrderType,
        string videoChannelId,
        CancellationToken token)
    {
        var apiOrder = commentOrderType == YouTubeCommentOrderType.Time ? "time" : "relevance";
        var url = $"commentThreads?part=snippet,replies&videoId={Uri.EscapeDataString(videoId)}&maxResults={commentFetchLimit}&order={apiOrder}&textFormat=plainText";

        using var request = new HttpRequestMessage(HttpMethod.Get, url)
            .AddGoogleApiKey(apiKey);
        using var response = await httpClient.SendAsync(request, token);

        // コメント無効動画は 403 (reason: commentsDisabled) が返るため空リストとして扱う
        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            var errorBody = await response.Content.ReadAsStringAsync(token);
            if (errorBody.Contains("\"commentsDisabled\"", StringComparison.Ordinal))
            {
                return [];
            }

            throw new HttpRequestException(
                $"{ProviderName} エラー {(int)response.StatusCode} ({response.StatusCode}) : {errorBody}",
                null,
                response.StatusCode);
        }

        await response.EnsureSuccessStatusCodeWithDetailAsync(ProviderName, token);

        var commentResponse = await response.Content.ReadFromJsonAsync<CommentThreadListResponse>(
            AppJsonSerializerOptions.ApiCamelCase,
            cancellationToken: token);

        if (commentResponse?.Items is null)
        {
            return [];
        }

        return [.. ParseCommentThreads(commentResponse.Items, videoChannelId)
            .OrderByDescending(c => c.UserType == CommentUserType.Author)
            .ThenByDescending(c => c.LikeCount)];
    }

    /// <summary>
    /// コメントスレッドリストからコメントデータリストへの変換処理
    /// </summary>
    private static List<CommentData> ParseCommentThreads(
        List<CommentThreadDto> items,
        string videoChannelId)
    {
        var comments = new List<CommentData>();

        foreach (var item in items)
        {
            var topLevel = item.Snippet?.TopLevelComment?.Snippet;
            if (topLevel is null)
            {
                continue;
            }

            var cleanParentText = CleanCommentText(topLevel.TextDisplay);
            if (string.IsNullOrWhiteSpace(cleanParentText))
            {
                continue;
            }

            var parentUserType = topLevel.AuthorChannelId?.Value == videoChannelId
                ? CommentUserType.Author
                : CommentUserType.Normal;

            var repliesList = ParseReplies(item.Replies?.Comments, videoChannelId);

            comments.Add(new CommentData(
                Text: cleanParentText,
                UserType: parentUserType,
                AuthorName: null,
                AuthorTitle: null,
                PostedAt: topLevel.PublishedAt?.LocalDateTime,
                Replies: repliesList,
                LikeCount: (int)(topLevel.LikeCount ?? 0)));
        }

        return comments;
    }

    /// <summary>
    /// 返信コメント一覧の解析およびリスト化処理
    /// </summary>
    private static List<CommentData> ParseReplies(
        List<CommentDto>? replies,
        string videoChannelId)
    {
        if (replies is null)
        {
            return [];
        }

        var repliesList = new List<CommentData>();
        foreach (var reply in replies.Where(r => r.Snippet is not null).OrderBy(r => r.Snippet!.PublishedAt))
        {
            var snippet = reply.Snippet!;
            var cleanReplyText = CleanCommentText(snippet.TextDisplay);
            if (string.IsNullOrWhiteSpace(cleanReplyText))
            {
                continue;
            }

            var replyUserType = snippet.AuthorChannelId?.Value == videoChannelId
                ? CommentUserType.Author
                : CommentUserType.Normal;

            repliesList.Add(new CommentData(
                Text: cleanReplyText,
                UserType: replyUserType,
                AuthorName: null,
                AuthorTitle: null,
                PostedAt: snippet.PublishedAt?.LocalDateTime,
                Replies: [],
                LikeCount: (int)(snippet.LikeCount ?? 0)));
        }

        return repliesList;
    }

    /// <summary>
    /// コメント本文の正規化および先頭 @メンション の単純除去
    /// </summary>
    private static string CleanCommentText(string? rawText)
    {
        var processed = TextCleaner.ProcessComment(rawText) ?? string.Empty;
        if (string.IsNullOrEmpty(processed))
        {
            return string.Empty;
        }

        return LeadingMentionRegex().Replace(processed, "").Trim();
    }

    private sealed record VideoListResponse(List<VideoItemDto>? Items);
    private sealed record VideoItemDto(VideoSnippetDto? Snippet);
    private sealed record VideoSnippetDto(
        string? Title,
        string? Description,
        string? ChannelTitle,
        DateTimeOffset? PublishedAt,
        string? ChannelId);

    private sealed record CommentThreadListResponse(List<CommentThreadDto>? Items);
    private sealed record CommentThreadDto(CommentThreadSnippetDto? Snippet, CommentThreadRepliesDto? Replies);
    private sealed record CommentThreadSnippetDto(CommentDto? TopLevelComment);
    private sealed record CommentThreadRepliesDto(List<CommentDto>? Comments);
    private sealed record CommentDto(CommentSnippetDto? Snippet);
    private sealed record CommentSnippetDto(
        AuthorChannelIdDto? AuthorChannelId,
        string? TextDisplay,
        DateTimeOffset? PublishedAt,
        long? LikeCount);
    private sealed record AuthorChannelIdDto(string? Value);
}
