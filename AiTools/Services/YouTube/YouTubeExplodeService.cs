using YoutubeExplode.Videos.Streams;

namespace AiTools.Services.YouTube;

/// <summary>
/// YouTube動画からの情報抽出を提供するサービスのインターフェース
/// </summary>
public interface IYouTubeExplodeService
{
    /// <summary>
    /// 指定された動画の字幕データの取得
    /// </summary>
    Task<string> GetVideoCaptionsAsync(string videoId, CancellationToken token = default);

    /// <summary>
    /// 指定された動画の音声ストリームおよびその情報の取得
    /// </summary>
    Task<(Stream Stream, IStreamInfo StreamInfo)> GetAudioStreamWithInfoAsync(string videoId, CancellationToken token = default);
}

/// <summary>
/// YouTubeExplodeを使用した情報抽出サービスの実装クラス
/// </summary>
public partial class YouTubeExplodeService(IHttpClientFactory httpClientFactory) : IYouTubeExplodeService
{
    public const string HttpClientName = "YouTubeExplode";

    /// <summary>
    /// 角括弧で囲まれた文字列を検出する正規表現
    /// </summary>
    [GeneratedRegex(@"\[[^\]]*\]|［[^］]*］")]
    private static partial Regex BracketTagRegex();

    /// <summary>
    /// 指定された動画の字幕データの取得
    /// </summary>
    public async Task<string> GetVideoCaptionsAsync(string videoId, CancellationToken token = default)
    {
        var youtubeClient = new YoutubeClient(httpClientFactory.CreateClient(HttpClientName));

        // 字幕マニフェストの取得
        var manifest = await youtubeClient.Videos.ClosedCaptions.GetManifestAsync(videoId, token);

        // 優先言語トラックの選択処理
        var trackInfo = (manifest.TryGetByLanguage("ja") ?? manifest.TryGetByLanguage("en") ?? (manifest.Tracks.Count != 0 ? manifest.Tracks[0] : null))
            ?? throw new InvalidOperationException($"動画ID '{videoId}' の字幕が見つかりませんでした。");

        // 字幕データの取得
        var track = await youtubeClient.Videos.ClosedCaptions.GetAsync(trackInfo, token);

        // 字幕テキストのクリーニングおよび抽出処理
        var captions = track.Captions
                    .Select(c => BracketTagRegex().Replace(c.Text, string.Empty))
                    .Where(s => !string.IsNullOrWhiteSpace(s) && s != "\n");

        var result = TextCleaner.NormalizeTranscript(string.Join(string.Empty, captions));
        AppLog.Debug($"YouTube字幕取得: {videoId} ({trackInfo.Language.Code}, {result.Length}文字)");
        return result;
    }

    /// <summary>
    /// 指定された動画の音声ストリームおよびその情報の取得
    /// </summary>
    public async Task<(Stream Stream, IStreamInfo StreamInfo)> GetAudioStreamWithInfoAsync(string videoId, CancellationToken token = default)
    {
        var youtubeClient = new YoutubeClient(httpClientFactory.CreateClient(HttpClientName));

        // 音声ストリームマニフェストの取得
        var streamManifest = await youtubeClient.Videos.Streams.GetManifestAsync(videoId, token);

        // 最適な音声ストリーム情報の選択
        var streamInfo = streamManifest
            .GetAudioOnlyStreams()
            .OrderBy(s => s.Size)
            .FirstOrDefault() ??
            throw new InvalidOperationException($"動画ID '{videoId}' の有効な音声ストリームが見つかりませんでした。");

        // 音声ストリームデータの取得
        var stream = await youtubeClient.Videos.Streams.GetAsync(streamInfo, token);

        // 音声ストリームとメタデータの返却
        return (stream, streamInfo);
    }
}