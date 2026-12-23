namespace AiTools.Services.Gemini;

/// <summary>
/// Geminiモデルの管理用インターフェース
/// </summary>
public interface IGeminiModelService : IAiModelService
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
}

/// <summary>
/// Geminiモデル情報の取得・キャッシュ・フィルタリング機能の提供
/// </summary>
public class GeminiModelService(
    Func<IGeminiApiClient> apiClientFactory,
    ISettingsService settingsService,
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
    /// テキスト生成用途から除外する特殊モデルのキーワード
    /// </summary>
    private static readonly string[] ExcludedModelKeywords =
    [
        "omni",         // 双方向対話用モデル (gemini-omni-...)」
        "live",         // Live API (双方向ストリーミング用)
        "native-audio", // 音声対話専用モデル
        "tts",          // 音声合成モデル (gemini-3.8-flash-tts など)
        "image",        // 画像生成モデル (gemini-2.5-flash-image 等)
        "banana",       // 画像生成モデルのコードネーム (nano-banana-...)
        "transcribe",   // 文字起こし専用モデル (gemini-3.5-transcribe)
        "embedding",    // ベクトル埋め込みモデル
        "computer-use", // PC自動操作用
        "robotics",     // ロボティクス用
        "customtools",  // ツール特化型
        "exp"           // 実験的モデル
    ];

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

        // TransientなAPIクライアントをファクトリ経由で都度解決してCaptive Dependencyを回避
        var apiClient = apiClientFactory();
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

        var apiClient = apiClientFactory();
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
    public List<AiModelInfo> GetTextGenerationModels()
    {
        return [.. AiModelInfos.Where(model =>
        {
            var id = model.Id;

            bool isGemini = id.Contains("gemini", StringComparison.OrdinalIgnoreCase);
            bool supportsGenerateContent = SupportsGenerateContentMethod(model);
            bool isExcluded = ExcludedModelKeywords.Any(k => id.Contains(k, StringComparison.OrdinalIgnoreCase));

            return isGemini && supportsGenerateContent && !isExcluded;
        })];
    }

    /// <summary>
    /// 音声合成機能に対応したモデルの抽出
    /// </summary>
    public List<AiModelInfo> GetTtsModels()
    {
        // TTS識別子に基づく選別
        return [.. AiModelInfos.Where(model =>
            model.DisplayName.Contains("tts", StringComparison.OrdinalIgnoreCase) &&
            SupportsGenerateContentMethod(model)
        )];
    }

    /// <summary>
    /// 音声文字起こし機能に対応したモデルの抽出
    /// </summary>
    public List<AiModelInfo> GetSttModels()
    {
        return [.. AiModelInfos.Where(model =>
            model.DisplayName.Contains("transcribe", StringComparison.OrdinalIgnoreCase) &&
            SupportsGenerateContentMethod(model)
        )];
    }

    /// <summary>
    /// モデルがgenerateContentメソッドをサポートしているかどうかの判定
    /// </summary>
    private static bool SupportsGenerateContentMethod(AiModelInfo model)
    {
        return model.SupportedGenerationMethods is null ||
            model.SupportedGenerationMethods.Any(m => string.Equals(m, "generateContent", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// 識別子または表示名に基づくモデルの存在確認
    /// </summary>
    public bool IsModelAvailable(string? modelName)
    {
        // 入力値およびキャッシュ状態の検証
        if (string.IsNullOrWhiteSpace(modelName) || AiModelInfos.Count == 0)
        {
            return false;
        }

        // 大文字小文字を区別しない一致確認
        return AiModelInfos.Any(m =>
            string.Equals(m.Id, modelName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(m.Name, modelName, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// 構成設定に保存されている現在のモデルIDの取得
    /// </summary>
    public string GetModelId()
    {
        return settingsService.GetCurrentSettings().Ai.SelectedGeminiModel;
    }
}