namespace AiTools.Services.OpenRouter;

/// <summary>
/// OpenRouterモデル管理用のインターフェース
/// </summary>
public interface IOpenRouterModelService : IAiModelService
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
}

/// <summary>
/// OpenRouterモデルの抽出条件を保持する構成クラス
/// </summary>
public class OpenRouterFilterSettings
{
    /// <summary>
    /// 検索文字列
    /// </summary>
    public string SearchText { get; set; } = string.Empty;

    /// <summary>
    /// 無料モデルのみを対象とするかの判定フラグ
    /// </summary>
    public bool IsFreeOnly { get; set; } = true;
}

/// <summary>
/// OpenRouterプラットフォームにおけるモデル情報の取得および管理
/// </summary>
public class OpenRouterModelService(
    Func<IOpenRouterService> openRouterServiceFactory,
    ISettingsService settingsService,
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
        // TransientなAPIサービスをファクトリ経由で都度解決してCaptive Dependencyと循環参照を回避
        var openRouterService = openRouterServiceFactory();
        var models = await openRouterService.GetModelsAsync(token);
        _masterModels = [.. models.OrderByNatural(m => m.Name)];

        if (_masterModels.Count > 0)
        {
            await storageService.SaveAsync(ModelCacheKey, _masterModels, token);
        }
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
        settings ??= FilterSettings;
        var search = settings.SearchText?.Trim();

        IEnumerable<OpenRouterModelDto> query = _masterModels;

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(x =>
                x.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                x.Id.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        query = query.Where(m => !m.IsBatch);

        query = query.Where(m => m.IsTextOutputOnly);

        if (settings.IsFreeOnly)
        {
            query = query.Where(m => m.IsFree);
        }

        query = query.Where(m => m.SupportsStructuredOutputs);

        return [.. query];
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

    /// <summary>
    /// 設定に基づいた現在の使用モデルIDの取得
    /// </summary>
    public string GetModelId() => settingsService.GetCurrentSettings().Ai.SelectedOpenRouterModel;
}