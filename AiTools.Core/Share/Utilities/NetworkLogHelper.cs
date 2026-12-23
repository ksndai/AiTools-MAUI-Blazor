namespace AiTools.Core.Share.Utilities;

/// <summary>
/// 通信ログの共通整形およびサニタイズ処理
/// </summary>
public static partial class NetworkLogHelper
{
    /// <summary>
    /// マスク対象の機密ヘッダー名一覧
    /// </summary>
    public static readonly HashSet<string> SensitiveHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Authorization",
        HttpHeaderKeys.XGoogApiKey,
        "api-key",
        "Cookie",
        "Set-Cookie"
    };

    /// <summary>
    /// ストリーミング受信開始時の固定文言
    /// </summary>
    public const string StreamingResponseStarted = "[ストリーミング受信開始]";

    /// <summary>
    /// ボディ不在時の固定文言
    /// </summary>
    public const string NoBody = "[なし]";

    /// <summary>
    /// スキップされたレスポンスボディの表示文字列生成
    /// </summary>
    public static string FormatSkippedResponseBody(long? byteLength = null)
    {
        return byteLength.HasValue && byteLength.Value >= 0
            ? $"[スキップ設定により省略: {byteLength.Value:N0} バイト]"
            : "[スキップ設定により省略]";
    }

    /// <summary>
    /// 機密文字列を末尾4文字のみ残して安全にマスクします。
    /// 例: "AIzaSyD-xxx...1234" -> "...1234"
    /// </summary>
    public static string MaskSecret(string? secret, int minLength = 8)
    {
        if (string.IsNullOrWhiteSpace(secret))
        {
            return "********";
        }

        var trimmed = secret.Trim();
        if (trimmed.Length < minLength || trimmed.Length <= 4)
        {
            return "********";
        }

        return $"...{trimmed[^4..]}";
    }

    /// <summary>
    /// APIキー抽出用の正規表現生成
    /// </summary>
    [GeneratedRegex(@"([\?&]key=)[^&]+", RegexOptions.IgnoreCase)]
    private static partial Regex ApiKeyUrlRegex();

    /// <summary>
    /// URL内の機密クエリパラメータのマスク処理
    /// </summary>
    public static string SanitizeUrl(string? url)
    {
        if (string.IsNullOrEmpty(url))
        {
            return string.Empty;
        }

        return ApiKeyUrlRegex().Replace(url, match =>
        {
            var prefix = match.Groups[1].Value;
            var key = match.Value[prefix.Length..];
            return $"{prefix}{MaskSecret(key)}";
        });
    }

    /// <summary>
    /// 通信ヘッダーのフィルタリングとマスク処理
    /// </summary>
    public static string FormatHeaders(HttpHeaders? headers, HttpHeaders? contentHeaders = null)
    {
        if (headers is null && contentHeaders is null)
        {
            return NoBody;
        }

        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        void AppendHeaders(HttpHeaders? source)
        {
            if (source is null)
            {
                return;
            }

            foreach (var h in source)
            {
                var val = string.Join(", ", h.Value);
                dict[h.Key] = SensitiveHeaders.Contains(h.Key) ? MaskSecret(val) : val;
            }
        }

        AppendHeaders(headers);
        AppendHeaders(contentHeaders);

        if (dict.Count == 0)
        {
            return NoBody;
        }

        return JsonSerializer.Serialize(dict, AppJsonSerializerOptions.Pretty);
    }
}
