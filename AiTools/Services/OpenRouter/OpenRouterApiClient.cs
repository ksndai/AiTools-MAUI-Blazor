namespace AiTools.Services.OpenRouter;

/// <summary>
/// OpenRouter APIクライアントのインターフェース
/// </summary>
public interface IOpenRouterApiClient
{
    /// <summary>
    /// APIキーに関連付けられたアカウント情報の取得
    /// </summary>
    Task<OpenRouterKeyData> GetKeyInfoAsync(string apiKey, CancellationToken token = default);

    /// <summary>
    /// 利用可能な全てのモデル情報のリスト取得
    /// </summary>
    Task<List<OpenRouterModelDto>> GetModelsAsync(CancellationToken token = default);

    /// <summary>
    /// チャット完了APIのストリーミング実行
    /// </summary>
    IAsyncEnumerable<OpenRouterChatResponse> StreamChatCompletionAsync(
        string apiKey,
        OpenRouterChatRequest payload,
        CancellationToken token = default);
}

/// <summary>
/// OpenRouter APIへのHTTP通信を制御するクライアントクラス
/// </summary>
public class OpenRouterApiClient(IHttpClientFactory httpClientFactory) : IOpenRouterApiClient
{
    /// <summary>
    /// Named HttpClient 識別名
    /// </summary>
    public const string HttpClientName = "OpenRouter";

    /// <summary>
    /// サービスプロバイダーの識別名
    /// </summary>
    private const string ProviderName = "OpenRouter";

    /// <summary>
    /// 指定されたAPIキーの権限および利用状況の確認
    /// </summary>
    public async Task<OpenRouterKeyData> GetKeyInfoAsync(string apiKey, CancellationToken token = default)
    {
        var httpClient = httpClientFactory.CreateClient(HttpClientName);

        using var request = new HttpRequestMessage(HttpMethod.Get, "key")
            .AddOpenRouterHeaders(apiKey);

        using var response = await httpClient.SendAsync(request, token);
        await response.EnsureSuccessStatusCodeWithDetailAsync(ProviderName, token);

        var json = await response.Content.ReadFromJsonAsync<OpenRouterKeyResponse>(
            AppJsonSerializerOptions.ApiCamelCase,
            cancellationToken: token);

        AppLog.Debug("OpenRouter キー情報取得");
        return json?.Data ?? new OpenRouterKeyData();
    }

    /// <summary>
    /// 現在提供されているAIモデル一覧の取得
    /// </summary>
    public async Task<List<OpenRouterModelDto>> GetModelsAsync(CancellationToken token = default)
    {
        var httpClient = httpClientFactory.CreateClient(HttpClientName);

        using var request = new HttpRequestMessage(HttpMethod.Get, "models");
        using var response = await httpClient.SendAsync(request, token);
        await response.EnsureSuccessStatusCodeWithDetailAsync(ProviderName, token);

        var json = await response.Content.ReadFromJsonAsync<OpenRouterModelListResponse>(
            AppJsonSerializerOptions.ApiCamelCase,
            cancellationToken: token);
        var models = json?.Data.Select(OpenRouterModelDto.FromApi).ToList() ?? [];

        AppLog.Debug($"OpenRouter モデル一覧取得: {models.Count}件");
        return models;
    }

    /// <summary>
    /// チャット完了APIのストリーミング実行
    /// </summary>
    public async IAsyncEnumerable<OpenRouterChatResponse> StreamChatCompletionAsync(
        string apiKey,
        OpenRouterChatRequest payload,
        [EnumeratorCancellation] CancellationToken token = default)
    {
        var httpClient = httpClientFactory.CreateClient(HttpClientName);

        using var requestMessage = new HttpRequestMessage(HttpMethod.Post, "chat/completions")
            .WithJsonContent(payload)
            .AddOpenRouterHeaders(apiKey)
            .WithStreamingHeaders();

        using var response = await httpClient.SendAsync(requestMessage, HttpCompletionOption.ResponseHeadersRead, token);
        await response.EnsureSuccessStatusCodeWithDetailAsync(ProviderName, token);

        using var stream = await response.Content.ReadAsStreamAsync(token);

        await foreach (var data in SseStreamHelper.ReadJsonLinesAsync(stream, ProviderName, token))
        {
            OpenRouterChatResponse? chunk;
            try
            {
                chunk = JsonSerializer.Deserialize<OpenRouterChatResponse>(data, AppJsonSerializerOptions.ApiCamelCase);
            }
            catch (JsonException)
            {
                // ストリーム内の一時的な非JSON行などはスキップ
                continue;
            }

            if (chunk is not null)
            {
                yield return chunk;
            }
        }

        AppLog.Debug($"OpenRouter ストリーミング完了: {payload.Model}");
    }
}
