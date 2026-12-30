namespace AiTools.Services.GoogleCloud;

/// <summary>
/// Google Cloud TTS関連のボイスビジネスロジック提供用インターフェース
/// </summary>
public interface IGoogleCloudTtsVoiceService
{
    /// <summary>
    /// 初期化処理
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    /// 保持中のボイスリスト
    /// </summary>
    IReadOnlyList<GoogleCloudVoice> Voices { get; }

    /// <summary>
    /// API経由の最新ボイスリスト取得およびキャッシュ更新
    /// </summary>
    Task<IReadOnlyList<GoogleCloudVoice>> FetchVoicesAsync(string apiKey, CancellationToken token = default);
}

/// <summary>
/// Google Cloud TTS関連のボイスビジネスロジック実装クラス
/// </summary>
public class GoogleCloudTtsVoiceService(IGoogleCloudTtsApiClient apiClient, IStorageService storageService) : IGoogleCloudTtsVoiceService
{
    /// <summary>
    /// ボイスリストの実体
    /// </summary>
    public IReadOnlyList<GoogleCloudVoice> Voices { get; private set; } = [];

    /// <summary>
    /// ボイスリスト用キー定数
    /// </summary>
    private const string VoiceListKey = StorageKeys.Cache.GoogleCloudVoices;

    /// <summary>
    /// 対象言語コード定数
    /// </summary>
    private const string TargetLanguageCode = "ja-JP";

    /// <summary>
    /// キャッシュキーの取得
    /// </summary>
    private static string CacheKey => $"{VoiceListKey}_{TargetLanguageCode}";

    /// <summary>
    /// 初期化
    /// </summary>
    public async Task InitializeAsync()
    {
        var cachedVoices = await storageService.LoadAsync<List<GoogleCloudVoice>>(CacheKey) ?? [];
        Voices = FilterVoices(cachedVoices);
    }

    /// <summary>
    /// 外部APIを利用したボイスリストの同期
    /// </summary>
    public async Task<IReadOnlyList<GoogleCloudVoice>> FetchVoicesAsync(string apiKey, CancellationToken token = default)
    {
        if (string.IsNullOrEmpty(apiKey))
        {
            return [];
        }

        var voices = await apiClient.GetVoicesAsync(TargetLanguageCode, apiKey, token);
        Voices = FilterVoices(voices);

        if (Voices.Count > 0)
        {
            await storageService.SaveAsync(CacheKey, Voices, token);
        }

        return Voices;
    }

    private static GoogleCloudVoice[] FilterVoices(IEnumerable<GoogleCloudVoice> voices) =>
    [
        .. voices
            // Chirp 系は 1 文長制限が厳しく他モデルで問題ない文章でもエラーになりやすいため除外
            .Where(v => !v.Name.Contains("Chirp", StringComparison.OrdinalIgnoreCase))
            .OrderByNatural(v => v.Name)
    ];
}