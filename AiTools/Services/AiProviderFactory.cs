namespace AiTools.Services;

/// <summary>
/// AIプロバイダーの解決用ファクトリ
/// </summary>
public interface IAiProviderFactory
{
    /// <summary>
    /// 指定されたプロバイダー種別に対応するAIプロバイダーの取得
    /// </summary>
    IAiProvider CreateProvider(AiProviderType type);
}

/// <summary>
/// AIプロバイダーファクトリの実装クラス
/// </summary>
public class AiProviderFactory(IServiceProvider serviceProvider) : IAiProviderFactory
{
    /// <summary>
    /// 指定されたプロバイダー種別に対応するAIプロバイダーの取得
    /// </summary>
    public IAiProvider CreateProvider(AiProviderType type)
    {
        return serviceProvider.GetRequiredKeyedService<IAiProvider>(type);
    }
}