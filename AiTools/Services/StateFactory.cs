namespace AiTools.Services;

/// <summary>
/// アプリケーション状態の生成を管理するインターフェース
/// </summary>
public interface IStateFactory
{
    /// <summary>
    /// 新規の状態オブジェクトの生成
    /// </summary>
    T CreateGenerationState<T>() where T : GenerationStateBase, new();

    /// <summary>
    /// 特定の履歴に基づく状態の生成
    /// </summary>
    Task<T> CreateStateFromHistoryAsync<T>(Guid id) where T : GenerationStateBase, new();

    /// <summary>
    /// 特定の履歴に基づく状態の生成
    /// </summary>
    Task<GenerationStateBase?> CreateStateFromHistoryAsync(Guid id);

    /// <summary>
    /// 既存の状態から引き継いだ新しい実行用状態の生成
    /// </summary>
    T ResetExecutionState<T>(T currentState, bool keepHistoryId = false) where T : GenerationStateBase, new();
}

/// <summary>
/// 各種ページ状態の初期化および復元を行うファクトリクラス
/// </summary>
public class StateFactory(
    ISettingsService settingsService,
    IHistoryService historyService) : IStateFactory
{
    /// <summary>
    /// デフォルト設定を適用した新規状態の生成
    /// </summary>
    public T CreateGenerationState<T>() where T : GenerationStateBase, new()
    {
        // インスタンスの初期化
        var state = new T();

        // 共通設定およびAIモデル設定の反映
        var settings = settingsService.GetCurrentSettings();
        state.ApplySettings(settings);
        state.ApplyDefaultSettings(settings.Ai);

        return state;
    }

    /// <summary>
    /// 既存の状態から引き継いだ新しい実行用状態の生成
    /// </summary>
    public T ResetExecutionState<T>(T currentState, bool keepHistoryId = false) where T : GenerationStateBase, new()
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
    public async Task<T> CreateStateFromHistoryAsync<T>(Guid id) where T : GenerationStateBase, new()
    {
        var state = await CreateStateFromHistoryAsync(id);

        if (state is null)
        {
            // 遷移直後に初期保存前のワークフローからの更新通知を受け取れるよう、要求IDを維持
            var newState = CreateGenerationState<T>();
            newState.HistoryId = id;
            return newState;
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
    public async Task<GenerationStateBase?> CreateStateFromHistoryAsync(Guid id)
    {
        var history = await historyService.GetHistoryByIdAsync(id);
        if (history is null)
        {
            return null;
        }

        GenerationStateBase state = history.Page switch
        {
            AppPage.YouTube => CreateGenerationState<YouTubePageState>(),
            AppPage.Yahoo => CreateGenerationState<YahooPageState>(),
            _ => throw new InvalidOperationException($"未対応の生成ページ種別です: {history.Page}")
        };

        state.Apply(history);
        return state;
    }
}