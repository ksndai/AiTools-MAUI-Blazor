namespace AiTools.Share.Models;

/// <summary>
/// 取得済み記事詳細情報の保持
/// </summary>
public class NewsContent
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public List<CommentData>? Comments { get; set; }
    public DateTime? PublishedAt { get; set; }
}

/// <summary>
/// ニュース記事一覧情報の保持
/// </summary>
public record NewsArticle(string Title, string Date, string Url, int Rank, string CommentsPerHour) : IFeedItem;

/// <summary>
/// YouTube APIから取得した詳細情報
/// </summary>
public class YouTubeVideoDetail
{
    /// <summary>
    /// コメントリスト
    /// </summary>
    public List<CommentData>? Comments { get; set; }

    /// <summary>
    /// タイトル
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// 説明文
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// 公開日時
    /// </summary>
    public DateTime? PublishedAt { get; set; }

    /// <summary>
    /// チャンネル名
    /// </summary>
    public string? ChannelName { get; set; }
}

/// <summary>
/// YouTube URLの解析済みデータ情報
/// </summary>
public class ParsedYouTubeUrl
{
    /// <summary>
    /// 動画ID
    /// </summary>
    public string VideoId { get; }

    /// <summary>
    /// 正規化されたURL
    /// </summary>
    public string NormalizedUrl { get; }

    /// <summary>
    /// インスタンスの初期化
    /// </summary>
    public ParsedYouTubeUrl(string videoId)
    {
        // 動画IDの有効性判定
        if (string.IsNullOrWhiteSpace(videoId) || videoId.Length != 11)
        {
            throw new ArgumentException("無効なYouTube動画IDです。", nameof(videoId));
        }
        VideoId = videoId;
        NormalizedUrl = YouTubeUrlParser.GenerateNormalizedUrl(VideoId);
    }
}