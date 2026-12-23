namespace AiTools.Services.YouTube;

/// <summary>
/// YouTube関連のビジネスロジックを提供するサービスのインターフェース
/// </summary>
public interface IYouTubeAppService
{
    /// <summary>
    /// 指定された動画のコメントおよびメタデータの取得
    /// </summary>
    Task<YouTubeVideoDetail> GetYouTubeVideoInfoAsync(string videoId, YouTubeCommentOrderType commentOrderType, CancellationToken token = default);
}

/// <summary>
/// YouTube関連のビジネスロジックを提供するサービスの実装クラス
/// </summary>
public class YouTubeAppService(IYouTubeApiClient apiClient, ISettingsService settingsService) : IYouTubeAppService
{
    /// <summary>
    /// YouTube APIクライアント
    /// </summary>
    private readonly IYouTubeApiClient _apiClient = apiClient;

    /// <summary>
    /// 設定情報サービス
    /// </summary>
    private readonly ISettingsService _settingsService = settingsService;

    /// <summary>
    /// アプリケーション設定情報
    /// </summary>
    private AppSettings Settings => _settingsService.GetCurrentSettings();

    /// <summary>
    /// 指定された動画のコメントおよびメタデータの取得
    /// </summary>
    public async Task<YouTubeVideoDetail> GetYouTubeVideoInfoAsync(string videoId, YouTubeCommentOrderType commentOrderType, CancellationToken token = default)
    {
        // 設定からのコメント取得上限数の取得
        var commentFetchLimit = Settings.Generation.MaxCommentCount;

        // 動画詳細情報およびコメント一覧の取得処理
        return await _apiClient.GetYoutubeCommentsAndMeta(videoId, commentFetchLimit, commentOrderType, token);
    }
}