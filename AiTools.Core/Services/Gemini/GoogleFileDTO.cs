namespace AiTools.Core.Services.Gemini;

/// <summary>
/// GoogleFileServiceファイルリソースデータ
/// </summary>
public class FileResource
{
    /// <summary>
    /// リソース名
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// リソースURL
    /// </summary>
    [JsonPropertyName("uri")]
    public string Uri { get; set; } = string.Empty;

    /// <summary>
    /// マイムタイプ
    /// </summary>
    [JsonPropertyName("mimeType")]
    public string MimeType { get; set; } = string.Empty;

    /// <summary>
    /// 処理状態
    /// </summary>
    [JsonPropertyName("state")]
    public string? State { get; set; }
}
