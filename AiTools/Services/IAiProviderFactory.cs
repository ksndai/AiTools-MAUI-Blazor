namespace AiTools.Services;

/// <summary>
/// AIプロバイダーや関連サービスの生成および取得用ファクトリ
/// </summary>
public interface IAiProviderFactory
{
    /// <summary>
    /// AIプロバイダーの生成または取得
    /// </summary>
    IAiProvider CreateProvider(AiProviderType? type = null);

    /// <summary>
    /// モデル操作サービスの取得
    /// </summary>
    IAiModelService GetCurrentModelService(AiProviderType? type = null);

    /// <summary>
    /// デフォルト設定の適用
    /// </summary>
    void ApplyDefaultSettings(IAiSelectorState state);

    /// <summary>
    /// デフォルトモデルの適用
    /// </summary>
    void ApplyDefaultModel(IAiSelectorState state);

    /// <summary>
    /// プロバイダーの変更と関連設定の更新
    /// </summary>
    void ChangeProvider(IAiSelectorState state, AiProviderType newProvider);
}

/// <summary>
/// AIプロバイダーファクトリの実装クラス
/// </summary>
public class AiProviderFactory(IServiceProvider serviceProvider, ISettingsService settingsService) : IAiProviderFactory
{
    /// <summary>
    /// 設定情報へのアクセスプロパティ
    /// </summary>
    AppSettings Settings => settingsService.GetCurrentSettings();

    /// <summary>
    /// AIプロバイダーの生成または取得
    /// </summary>
    public IAiProvider CreateProvider(AiProviderType? type = null)
    {
        // 対象プロバイダータイプの決定
        var targetType = type ?? Settings.Ai.SelectedProvider;

        // 該当プロバイダーインスタンスの解決
        return serviceProvider.GetRequiredKeyedService<IAiProvider>(targetType);
    }

    /// <summary>
    /// モデル操作サービスの取得
    /// </summary>
    public IAiModelService GetCurrentModelService(AiProviderType? type = null)
    {
        // 対象プロバイダータイプの決定
        type ??= Settings.Ai.SelectedProvider;

        // 該当モデルサービスインスタンスの解決
        return serviceProvider.GetRequiredKeyedService<IAiModelService>(type.Value);
    }

    /// <summary>
    /// デフォルト設定の適用
    /// </summary>
    public void ApplyDefaultSettings(IAiSelectorState state)
    {
        ChangeProvider(state, Settings.Ai.SelectedProvider);
    }

    /// <summary>
    /// デフォルトモデルの適用
    /// </summary>
    public void ApplyDefaultModel(IAiSelectorState state)
    {
        // モデルサービスの取得
        var modelService = GetCurrentModelService(state.ProviderType);

        // モデル識別子の割り当て
        state.SelectedModel = modelService.GetModelId();
    }

    /// <summary>
    /// プロバイダーの変更と関連設定の更新
    /// </summary>
    public void ChangeProvider(IAiSelectorState state, AiProviderType newProvider)
    {
        // プロバイダーの更新
        state.ProviderType = newProvider;

        // プロバイダー変更時のコールバックの呼び出し
        state.OnProviderChanged(newProvider);

        // プロバイダーに応じたデフォルトモデルの適用
        ApplyDefaultModel(state);
    }
}