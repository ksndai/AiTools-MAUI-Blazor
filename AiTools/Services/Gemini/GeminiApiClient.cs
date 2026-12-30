namespace AiTools.Services.Gemini;

/// <summary>
/// Gemini APIクライアントのインターフェース
/// </summary>
public interface IGeminiApiClient
{
    /// <summary>
    /// 利用可能なモデル一覧の取得
    /// </summary>
    Task<List<AiModelInfo>> GetModelsAsync(string apiKey, CancellationToken token = default);

    /// <summary>
    /// 利用可能な音声一覧の取得
    /// </summary>
    Task<List<GeminiVoiceItem>> GetVoicesAsync(string apiKey, string? languageCode = null, CancellationToken token = default);

    /// <summary>
    /// Interactions APIによるストリーミング実行
    /// </summary>
    IAsyncEnumerable<InteractionStreamEvent> StreamCreateInteractionAsync(
        string apiKey,
        InteractionRequest request,
        CancellationToken token = default);
}

/// <summary>
/// Gemini APIへのリクエストを制御するクライアントクラス
/// </summary>
public class GeminiApiClient(IHttpClientFactory httpClientFactory) : IGeminiApiClient
{
    /// <summary>
    /// Named HttpClient 識別名
    /// </summary>
    public const string HttpClientName = "Gemini";

    /// <summary>
    /// プロバイダー名
    /// </summary>
    private const string ProviderName = "Gemini";

    /// <summary>
    /// 利用可能なモデル一覧の取得
    /// </summary>
    public async Task<List<AiModelInfo>> GetModelsAsync(string apiKey, CancellationToken token = default)
    {
        var httpClient = httpClientFactory.CreateClient(HttpClientName);

        // リクエストメッセージの構築と送信
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/v1beta/models?pageSize=300")
            .AddGoogleApiKey(apiKey);
        using var response = await httpClient.SendAsync(request, token);
        await response.EnsureSuccessStatusCodeWithDetailAsync(ProviderName, token);

        // レスポンスボディのデシリアライズ
        var listResponse = await response.Content.ReadFromJsonAsync<ListModelsResponse>(
            AppJsonSerializerOptions.ApiCamelCase,
            cancellationToken: token);

        // 内部モデルへの変換およびフィルタリング処理
        var models = listResponse?.Models?
            .Select(m => new AiModelInfo
            {
                Id = m.Name?.Replace("models/", "") ?? "",
                Name = $"{m.DisplayName} ({m.Version})",
                Description = m.Description ?? "",
                SupportedGenerationMethods = m.SupportedGenerationMethods,
            }).ToList() ?? [];

        AppLog.Debug($"Gemini モデル一覧取得: {models.Count}件");
        return models;
    }

    /// <summary>
    /// 利用可能な音声一覧の取得
    /// </summary>
    public async Task<List<GeminiVoiceItem>> GetVoicesAsync(string apiKey, string? languageCode = null, CancellationToken token = default)
    {
        var httpClient = httpClientFactory.CreateClient(HttpClientName);

        var url = string.IsNullOrEmpty(languageCode) ? "/v1beta/voices" : $"/v1beta/voices?language_code={languageCode}";
        using var request = new HttpRequestMessage(HttpMethod.Get, url)
            .AddGoogleApiKey(apiKey);

        using var response = await httpClient.SendAsync(request, token);
        await response.EnsureSuccessStatusCodeWithDetailAsync(ProviderName, token);

        var listResponse = await response.Content.ReadFromJsonAsync<ListGeminiVoicesResponse>(
            AppJsonSerializerOptions.ApiCamelCase,
            cancellationToken: token);
        var voices = listResponse?.Voices ?? [];

        AppLog.Debug($"Gemini ボイス一覧取得: {voices.Count}件");
        return voices;
    }

    /// <summary>
    /// Interactions APIによるストリーミング実行
    /// </summary>
    public async IAsyncEnumerable<InteractionStreamEvent> StreamCreateInteractionAsync(
        string apiKey,
        InteractionRequest request,
        [EnumeratorCancellation] CancellationToken token = default)
    {
        var httpClient = httpClientFactory.CreateClient(HttpClientName);

        // リクエストメッセージの構築と送信
        var url = "/v1beta/interactions?alt=sse";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, url)
            .WithJsonContent(request)
            .AddGoogleApiKey(apiKey)
            .WithStreamingHeaders();

        using var response = await httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, token);
        await response.EnsureSuccessStatusCodeWithDetailAsync(ProviderName, token);

        // ストリームの読み込み準備
        using var stream = await response.Content.ReadAsStreamAsync(token);

        // データストリームの解析処理
        await foreach (var jsonData in SseStreamHelper.ReadJsonLinesAsync(stream, ProviderName, token))
        {
            yield return JsonSerializer.Deserialize<InteractionStreamEvent>(jsonData, AppJsonSerializerOptions.ApiCamelCase)
                ?? throw new InvalidOperationException("Interactions APIから有効な応答が返されませんでした。");
        }

        AppLog.Debug($"Gemini ストリーミング完了: {request.Model}");
    }
}