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
    IReadOnlyList<Voice> Voices { get; }

    /// <summary>
    /// API経由の最新ボイスリスト取得およびキャッシュ更新
    /// </summary>
    Task<IReadOnlyList<Voice>> FetchVoicesAsync(string apiKey, CancellationToken token = default);
}

/// <summary>
/// Google Cloud TTS関連のボイスビジネスロジック実装クラス
/// </summary>
public class GoogleCloudTtsVoiceService(IGoogleCloudTtsApiClient apiClient, IStorageService storageService) : IGoogleCloudTtsVoiceService
{
    /// <summary>
    /// ボイスリストの実体
    /// </summary>
    public IReadOnlyList<Voice> Voices { get; private set; } = [];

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
        Voices = await storageService.LoadAsync<List<Voice>>(CacheKey) ?? [];
    }

    /// <summary>
    /// 外部APIを利用したボイスリストの同期
    /// </summary>
    public async Task<IReadOnlyList<Voice>> FetchVoicesAsync(string apiKey, CancellationToken token = default)
    {
        // パラメータの有効性確認
        if (string.IsNullOrEmpty(apiKey))
        {
            return [];
        }

        try
        {
            // 外部サービスからの最新データ取得
            var voices = await apiClient.GetVoicesAsync(TargetLanguageCode, apiKey, token);
            Voices = (Voice[])[.. voices.OrderByNatural(v => v.Name)];

            // 取得データの永続化
            if (Voices.Count > 0)
            {
                await storageService.SaveAsync(CacheKey, Voices, token);
            }

            return Voices;
        }
        catch (Exception)
        {
            // 上位層への例外通知
            throw;
        }
    }
}