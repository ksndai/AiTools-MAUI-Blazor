namespace AiTools.Services.OpenRouter;

/// <summary>
/// OpenRouterモデル管理用のインターフェース
/// </summary>
public interface IOpenRouterModelService
{
    /// <summary>
    /// 初期化処理
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    /// 現在のフィルタリング設定の取得
    /// </summary>
    OpenRouterFilterSettings FilterSettings { get; }

    /// <summary>
    /// 外部APIからのモデル情報の取得
    /// </summary>
    Task FetchModelsAsync(CancellationToken token = default);

    /// <summary>
    /// 指定のモデルリストを永続化する
    /// </summary>
    Task UpdateMasterModelsAsync(List<OpenRouterModelDto> models, CancellationToken token = default);

    /// <summary>
    /// フィルタリング設定の永続化保存
    /// </summary>
    Task SaveFilterSettingsAsync(OpenRouterFilterSettings settings);

    /// <summary>
    /// 全モデル情報の詳細リスト取得
    /// </summary>
    List<OpenRouterModelDto> GetAllDetailedModels();

    /// <summary>
    /// フィルタリング条件に基づくモデル情報の取得
    /// </summary>
    List<OpenRouterModelDto> GetFilteredModels(OpenRouterFilterSettings? settings = null);

    /// <summary>
    /// モデルIDに対応する表示名の取得
    /// </summary>
    string GetName(string id);

    /// <summary>
    /// 指定モデルの利用可能性の確認
    /// </summary>
    bool IsModelAvailable(string? modelId);
}

/// <summary>
/// OpenRouterプラットフォームにおけるモデル情報の取得および管理
/// </summary>
public class OpenRouterModelService(
    IOpenRouterApiClient apiClient,
    IStorageService storageService) : IOpenRouterModelService
{
    private const string ModelCacheKey = StorageKeys.Cache.OpenRouterModels;
    private const string FilterSettingsKey = StorageKeys.Cache.OpenRouterFilter;

    /// <summary>
    /// 全モデル情報を保持するマスターデータ
    /// </summary>
    private List<OpenRouterModelDto> _masterModels = [];

    /// <summary>
    /// 現在のモデルフィルタリング構成
    /// </summary>
    public OpenRouterFilterSettings FilterSettings { get; private set; } = new();

    /// <summary>
    /// 初期化処理
    /// </summary>
    public async Task InitializeAsync()
    {
        _masterModels = await storageService.LoadAsync<List<OpenRouterModelDto>>(ModelCacheKey) ?? [];
        FilterSettings = await storageService.LoadAsync<OpenRouterFilterSettings>(FilterSettingsKey) ?? new();
    }

    /// <summary>
    /// 外部サービスからの最新モデル情報の取得および永続化
    /// </summary>
    public async Task FetchModelsAsync(CancellationToken token = default)
    {
        var models = await apiClient.GetModelsAsync(token);
        await UpdateMasterModelsAsync(models, token);
    }

    /// <summary>
    /// 指定のモデルリストを永続化する
    /// </summary>
    public async Task UpdateMasterModelsAsync(List<OpenRouterModelDto> models, CancellationToken token = default)
    {
        _masterModels = [.. models.OrderByNatural(m => m.Name)];

        if (_masterModels.Count > 0)
        {
            await storageService.SaveAsync(ModelCacheKey, _masterModels, token);
        }
    }

    /// <summary>
    /// フィルタ条件の更新および永続化
    /// </summary>
    public async Task SaveFilterSettingsAsync(OpenRouterFilterSettings settings)
    {
        FilterSettings = settings;
        await storageService.SaveAsync(FilterSettingsKey, FilterSettings);
    }

    /// <summary>
    /// 共通のフィルタリングロジック
    /// </summary>
    public List<OpenRouterModelDto> GetFilteredModels(OpenRouterFilterSettings? settings = null)
    {
        return OpenRouterModelValidator.FilterModels(_masterModels, settings ?? FilterSettings);
    }

    /// <summary>
    /// 詳細情報を含む全モデル情報の返却
    /// </summary>
    public List<OpenRouterModelDto> GetAllDetailedModels() => _masterModels;

    /// <summary>
    /// モデルIDに対応する表示名の取得
    /// </summary>
    public string GetName(string id) => _masterModels.Find(m => m.Id == id)?.Name ?? "";

    /// <summary>
    /// 指定されたモデルの有効性判定
    /// </summary>
    public bool IsModelAvailable(string? modelId) => _masterModels.Any(m => m.Id == modelId);
}
