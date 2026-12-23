namespace AiTools.Share.Utilities;

/// <summary>
/// YouTubeのURL解析および動画情報の抽出を行うユーティリティクラス
/// </summary>
public static partial class YouTubeUrlParser
{
    /// <summary>
    /// 各種URL形式からYouTube動画IDを抽出するための正規表現
    /// </summary>
    [GeneratedRegex(@"(?:v=|v\/|embed\/|youtu\.be\/|shorts\/|live\/)([a-zA-Z0-9_-]{11})", RegexOptions.IgnoreCase)]
    private static partial Regex YouTubeVideoIdRegex();

    /// <summary>
    /// 動画IDに基づいた正規化済みURLの生成
    /// </summary>
    public static string GenerateNormalizedUrl(string videoId)
    {
        return $"https://www.youtube.com/watch?v={videoId}";
    }

    /// <summary>
    /// 入力テキストからのYouTube動画情報の抽出および解析
    /// </summary>
    public static ParsedYouTubeUrl? GetVideoInfo(string? inputText)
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

        // URLからの動画IDの抽出
        var videoIdMatch = YouTubeVideoIdRegex().Match(extractedUrl);
        if (videoIdMatch.Success && videoIdMatch.Groups.Count > 1)
        {
            string videoId = videoIdMatch.Groups[1].Value;

            try
            {
                // 解析済み情報オブジェクトの生成
                return new ParsedYouTubeUrl(videoId);
            }
            catch (ArgumentException ex)
            {
                // 不正なID形式に対する例外処理
                Log.Warning(ex, "URLの解析に失敗しました。{inputText}", inputText);
                return null;
            }
        }

        return null;
    }
}