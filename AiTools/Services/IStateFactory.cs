namespace AiTools.Services;

/// <summary>
/// アプリケーション状態の生成を管理するインターフェース
/// </summary>
public interface IStateFactory
{
    /// <summary>
    /// 新規の状態オブジェクトの生成
    /// </summary>
    T CreateGenerationState<T>() where T : class, IGenerationState, new();

    /// <summary>
    /// 特定の履歴に基づく状態の生成
    /// </summary>
    Task<T> CreateStateFromHistoryAsync<T>(Guid id) where T : class, IGenerationState, new();

    /// <summary>
    /// 特定の履歴に基づく状態の生成
    /// </summary>
    Task<IGenerationState?> CreateStateFromHistoryAsync(Guid id);

    /// <summary>
    /// 既存の状態から引き継いだ新しい実行用状態の生成
    /// </summary>
    T ResetExecutionState<T>(T currentState, bool keepHistoryId = false) where T : class, IGenerationState, new();
}

/// <summary>
/// 各種ページ状態の初期化および復元を行うファクトリクラス
/// </summary>
public class StateFactory(
    IAiProviderFactory aiFactory,
    ISettingsService settingsService,
    IHistoryService historyService) : IStateFactory
{
    /// <summary>
    /// デフォルト設定を適用した新規状態の生成
    /// </summary>
    public T CreateGenerationState<T>() where T : class, IGenerationState, new()
    {
        // インスタンスの初期化
        var state = new T();

        // 共通設定およびAIモデル設定の反映
        var settings = settingsService.GetCurrentSettings();
        state.SetGenerationStateSettings(settings);
        aiFactory.ApplyDefaultSettings(state);

        return state;
    }

    /// <summary>
    /// 既存の状態から引き継いだ新しい実行用状態の生成
    /// </summary>
    public T ResetExecutionState<T>(T currentState, bool keepHistoryId = false) where T : class, IGenerationState, new()
    {
        var newState = CreateGenerationState<T>();
        newState.CopySettingsFrom(currentState);
        if (keepHistoryId)
        {
            newState.HistoryId = currentState.HistoryId;
        }
        return newState;
    }

    /// <summary>
    /// 指定IDの履歴データを反映した状態の生成
    /// </summary>
    public async Task<T> CreateStateFromHistoryAsync<T>(Guid id) where T : class, IGenerationState, new()
    {
        var state = await CreateStateFromHistoryAsync(id);

        if (state is null)
        {
            return CreateGenerationState<T>();
        }

        if (state is T typedState)
        {
            return typedState;
        }

        throw new InvalidOperationException($"履歴のページ型と要求された型が一致しません。");
    }

    /// <summary>
    /// 指定IDの履歴データを反映した状態の生成
    /// </summary>
    public async Task<IGenerationState?> CreateStateFromHistoryAsync(Guid id)
    {
        var history = await historyService.GetHistoryByIdAsync(id);
        if (history is null)
        {
            return null;
        }

        IGenerationState state = history.Page switch
        {
            AppPage.YouTube => CreateGenerationState<YouTubePageState>(),
            AppPage.Yahoo => CreateGenerationState<YahooPageState>(),
            _ => throw new InvalidOperationException($"未対応の生成ページ種別です: {history.Page}")
        };

        state.Apply(history);
        return state;
    }
}