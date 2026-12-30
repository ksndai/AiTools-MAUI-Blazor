namespace AiTools.Services.GoogleCloud;

/// <summary>
/// Google Cloud Text-to-Speech APIのボイス情報
/// </summary>
public record GoogleCloudVoice
{
    public string Name { get; init; } = string.Empty;
    public string SsmlGender { get; init; } = string.Empty;
}

/// <summary>
/// Google Cloud Text-to-Speech APIとの通信クライアントの定義
/// </summary>
public interface IGoogleCloudTtsApiClient
{
    /// <summary>
    /// 利用可能なボイス情報の非同期取得
    /// </summary>
    Task<List<GoogleCloudVoice>> GetVoicesAsync(
        string? languageCode = null,
        string? apiKey = null,
        CancellationToken token = default);

    /// <summary>
    /// テキストの音声合成とデータ取得の非同期実行
    /// </summary>
    Task SynthesizeSpeechAsync(
        Stream destination,
        string text,
        string voiceName,
        int sampleRate,
        string languageCode,
        CancellationToken token = default);
}

/// <summary>
/// Google Cloud Text-to-Speech REST APIクライアントの実装
/// </summary>
public class GoogleCloudTtsApiClient(
    IHttpClientFactory httpClientFactory,
    ISettingsService settingsService) : IGoogleCloudTtsApiClient
{
    /// <summary>
    /// Named HttpClient 識別名
    /// </summary>
    public const string HttpClientName = "GoogleCloudTts";

    /// <summary>
    /// プロバイダー名
    /// </summary>
    private const string ProviderName = "Google Cloud TTS";

    /// <summary>
    /// APIキーの解決（明示指定がなければ設定値を使用）
    /// </summary>
    private string ResolveApiKey(string? apiKey = null)
    {
        var resolved = apiKey ?? settingsService.GetCurrentSettings().Tts.GoogleCloudApiKey;
        if (string.IsNullOrWhiteSpace(resolved))
        {
            throw new InvalidOperationException("Google Cloud TTSのAPIキーが未設定のため、リクエストを実行できません。");
        }
        return resolved;
    }

    /// <summary>
    /// ボイスリストの非同期取得
    /// </summary>
    public async Task<List<GoogleCloudVoice>> GetVoicesAsync(
        string? languageCode = null,
        string? apiKey = null,
        CancellationToken token = default)
    {
        var resolvedKey = ResolveApiKey(apiKey);
        var httpClient = httpClientFactory.CreateClient(HttpClientName);

        var url = string.IsNullOrEmpty(languageCode)
            ? "/v1/voices"
            : $"/v1/voices?languageCode={Uri.EscapeDataString(languageCode)}";

        using var request = new HttpRequestMessage(HttpMethod.Get, url)
            .AddGoogleApiKey(resolvedKey);
        using var response = await httpClient.SendAsync(request, token);
        await response.EnsureSuccessStatusCodeWithDetailAsync(ProviderName, token);

        var listResponse = await response.Content.ReadFromJsonAsync<ListVoicesResponse>(
            AppJsonSerializerOptions.ApiCamelCase,
            cancellationToken: token);

        var voices = listResponse?.Voices ?? [];
        AppLog.Debug($"Google Cloud TTS ボイス一覧取得: {voices.Count}件");
        return voices;
    }

    /// <summary>
    /// テキストの音声合成とデータ取得の非同期実行
    /// </summary>
    public async Task SynthesizeSpeechAsync(
        Stream destination,
        string text,
        string voiceName,
        int sampleRate,
        string languageCode,
        CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(text, nameof(text));
        ArgumentException.ThrowIfNullOrEmpty(voiceName, nameof(voiceName));
        ArgumentException.ThrowIfNullOrEmpty(languageCode, nameof(languageCode));

        var apiKey = ResolveApiKey();
        var httpClient = httpClientFactory.CreateClient(HttpClientName);

        var body = new SynthesizeSpeechRequest(
            new SynthesisInputDto(text),
            new VoiceSelectionDto(languageCode, voiceName),
            new AudioConfigDto("LINEAR16", sampleRate));

        using var request = new HttpRequestMessage(HttpMethod.Post, "/v1/text:synthesize")
            .WithJsonContent(body)
            .AddGoogleApiKey(apiKey);
        using var response = await httpClient.SendAsync(request, token);
        await response.EnsureSuccessStatusCodeWithDetailAsync(ProviderName, token);

        var result = await response.Content.ReadFromJsonAsync<SynthesizeSpeechResponse>(
            AppJsonSerializerOptions.ApiCamelCase,
            cancellationToken: token);

        if (string.IsNullOrEmpty(result?.AudioContent))
        {
            throw new InvalidOperationException("APIから空の音声データが返されました。入力テキストやボイス名を確認してください。");
        }

        // LINEAR16のレスポンスに含まれるWAVヘッダーを除去して生PCMを抽出
        var audioBytes = Convert.FromBase64String(result.AudioContent);
        var pcmData = AudioUtility.ExtractPcmData(audioBytes);
        if (pcmData.IsEmpty)
        {
            throw new InvalidOperationException("APIから空の音声データが返されました。入力テキストやボイス名を確認してください。");
        }

        await destination.WriteAsync(pcmData, token);
    }

    private sealed record ListVoicesResponse(List<GoogleCloudVoice>? Voices);
    private sealed record SynthesizeSpeechRequest(SynthesisInputDto Input, VoiceSelectionDto Voice, AudioConfigDto AudioConfig);
    private sealed record SynthesisInputDto(string Text);
    private sealed record VoiceSelectionDto(string LanguageCode, string Name);
    private sealed record AudioConfigDto(string AudioEncoding, int SampleRateHertz);
    private sealed record SynthesizeSpeechResponse(string? AudioContent);
}
