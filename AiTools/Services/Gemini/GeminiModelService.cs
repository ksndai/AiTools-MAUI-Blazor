namespace AiTools.Services.Gemini;

/// <summary>
/// Geminiモデルの管理用インターフェース
/// </summary>
public interface IGeminiModelService
{
    /// <summary>
    /// 初期化処理
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    /// APIを経由したモデル一覧の取得および同期
    /// </summary>
    Task FetchModelsAsync(string apiKey, CancellationToken token = default);

    /// <summary>
    /// 利用可能な音声一覧の取得
    /// </summary>
    IReadOnlyList<GeminiVoiceItem> Voices { get; }

    /// <summary>
    /// テキスト生成用モデルリストの取得
    /// </summary>
    List<AiModelInfo> GetTextGenerationModels();

    /// <summary>
    /// 音声合成用モデルリストの取得
    /// </summary>
    List<AiModelInfo> GetTtsModels();

    /// <summary>
    /// 音声文字起こし用モデルリストの取得
    /// </summary>
    List<AiModelInfo> GetSttModels();

    /// <summary>
    /// APIを経由した音声一覧の取得および同期
    /// </summary>
    Task FetchVoicesAsync(string apiKey, CancellationToken token = default);

    /// <summary>
    /// 指定モデルの利用可能性の確認
    /// </summary>
    bool IsModelAvailable(string? modelName);
}

/// <summary>
/// Geminiモデル情報の取得・キャッシュ・フィルタリング機能の提供
/// </summary>
public class GeminiModelService(
    IGeminiApiClient apiClient,
    IStorageService storageService) : IGeminiModelService
{
    /// <summary>
    /// キャッシュ保存用の識別キー
    /// </summary>
    private const string ModelListCacheKey = StorageKeys.Cache.GeminiModels;

    /// <summary>
    /// キャッシュ保存用の識別キー（音声一覧）
    /// </summary>
    private const string VoiceListCacheKey = StorageKeys.Cache.GeminiVoices;

    /// <summary>
    /// 対象言語コード定数
    /// </summary>
    private const string TargetLanguageCode = "ja-JP";

    /// <summary>
    /// APIから取得・キャッシュされた拡張ボイス
    /// </summary>
    private List<GeminiVoiceItem> _extendedVoices = [];

    /// <summary>
    /// メモリ上に保持されるモデル情報のキャッシュ
    /// </summary>
    private List<AiModelInfo> AiModelInfos = [];

    /// <summary>
    /// 利用可能な音声一覧のキャッシュ
    /// </summary>
    public IReadOnlyList<GeminiVoiceItem> Voices { get; private set; } = [];

    /// <summary>
    /// 初期化処理
    /// </summary>
    public async Task InitializeAsync()
    {
        AiModelInfos = await storageService.LoadAsync<List<AiModelInfo>>(ModelListCacheKey) ?? [];
        _extendedVoices = await storageService.LoadAsync<List<GeminiVoiceItem>>(VoiceListCacheKey) ?? [];
        RebuildVoices();
    }

    /// <summary>
    /// 外部APIを用いた最新モデル情報の取得および永続化
    /// </summary>
    public async Task FetchModelsAsync(string apiKey, CancellationToken token = default)
    {
        // 認証情報の有効性確認
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return;
        }

        var models = await apiClient.GetModelsAsync(apiKey, token);
        AiModelInfos = [.. models.OrderByNatural(m => m.Name)];

        // 取得データのローカル保存
        if (AiModelInfos.Count > 0)
        {
            await storageService.SaveAsync(ModelListCacheKey, AiModelInfos, token);
        }
    }

    /// <summary>
    /// 外部APIを用いた最新音声情報の取得および永続化
    /// </summary>
    public async Task FetchVoicesAsync(string apiKey, CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey)) return;

        var rawVoices = await apiClient.GetVoicesAsync(apiKey, TargetLanguageCode, token);
        _extendedVoices = rawVoices;

        if (_extendedVoices.Count > 0)
        {
            await storageService.SaveAsync(VoiceListCacheKey, _extendedVoices, token);
        }
        RebuildVoices();
    }

    /// <summary>
    /// スタジオボイスと拡張ボイスを合体
    /// </summary>
    private void RebuildVoices()
    {
        var sortedStudio = GeminiVoices.StudioVoices
                .OrderByNatural(v => v.DisplayName);

        var sortedExtended = _extendedVoices
            .OrderByNatural(v => v.DisplayName);

        Voices = (GeminiVoiceItem[])[.. sortedStudio
            .Concat(sortedExtended)
            .DistinctBy(v => v.Id, StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>
    /// テキスト生成用途に適合するモデルの抽出
    /// </summary>
    public List<AiModelInfo> GetTextGenerationModels() => GeminiModelFilter.GetTextGenerationModels(AiModelInfos);

    /// <summary>
    /// 音声合成機能に対応したモデルの抽出
    /// </summary>
    public List<AiModelInfo> GetTtsModels() => GeminiModelFilter.GetTtsModels(AiModelInfos);

    /// <summary>
    /// 音声文字起こし機能に対応したモデルの抽出
    /// </summary>
    public List<AiModelInfo> GetSttModels() => GeminiModelFilter.GetSttModels(AiModelInfos);

    /// <summary>
    /// 識別子または表示名に基づくモデルの存在確認
    /// </summary>
    public bool IsModelAvailable(string? modelName) => GeminiModelFilter.IsModelAvailable(AiModelInfos, modelName);
}
