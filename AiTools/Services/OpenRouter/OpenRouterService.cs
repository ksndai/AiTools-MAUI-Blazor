namespace AiTools.Services.OpenRouter;

/// <summary>
/// OpenRouterプロバイダーの制御インターフェース
/// </summary>
public interface IOpenRouterService : IAiProvider
{
    /// <summary>
    /// APIキーに関連付けられたアカウント情報の取得
    /// </summary>
    Task<OpenRouterKeyData> GetKeyInfoAsync(string apiKey, CancellationToken token = default);
}

/// <summary>
/// OpenRouter APIを介したテキスト生成およびモデル検証機能の提供
/// </summary>
public class OpenRouterService(
    ISettingsService settingsService,
    IOpenRouterModelService modelService,
    IOpenRouterApiClient apiClient) : IOpenRouterService
{
    /// <summary>
    /// 指定されたAPIキーの権限および利用状況の確認
    /// </summary>
    public Task<OpenRouterKeyData> GetKeyInfoAsync(string apiKey, CancellationToken token = default)
    {
        return apiClient.GetKeyInfoAsync(apiKey, token);
    }

    /// <summary>
    /// モデルの課金属性・仕様変更の事前検証
    /// </summary>
    public Task PrepareAsync(TextGenerationRequest request, CancellationToken token = default)
    {
        return EnsureModelIsAllowedAsync(request.ModelName, token);
    }

    /// <summary>
    /// ストリーミング形式でのテキスト生成
    /// </summary>
    public async Task<TextGenerationResult> GenerateTextAsync(
        TextGenerationRequest request,
        CancellationToken token = default)
    {
        // 認証情報およびリクエストペイロードの構築
        var apiKey = GetApiKey();
        var payload = OpenRouterRequestBuilder.BuildChatRequest(request);

        var textSb = new StringBuilder();
        var thoughtSb = new StringBuilder();

        await foreach (var chunk in apiClient.StreamChatCompletionAsync(apiKey, payload, token))
        {
            var contentData = chunk.Choices.FirstOrDefault()?.ContentData;

            if (!string.IsNullOrEmpty(contentData?.Content))
            {
                textSb.Append(contentData.Content);
            }

            if (!string.IsNullOrEmpty(contentData?.Reasoning))
            {
                thoughtSb.Append(contentData.Reasoning);
            }
        }

        var outputText = textSb.ToString();
        var thought = thoughtSb.Length > 0 ? thoughtSb.ToString() : null;

        return new TextGenerationResult(outputText, thought);
    }

    /// <summary>
    /// APIキーの取得と未設定チェック
    /// </summary>
    private string GetApiKey()
    {
        var apiKey = settingsService.GetCurrentSettings().Ai.OpenRouterApiKey;
        if (string.IsNullOrEmpty(apiKey))
        {
            throw new InvalidOperationException("APIキー未設定");
        }
        return apiKey;
    }

    /// <summary>
    /// モデルの課金属性および仕様変更に基づく実行可否の判定
    /// </summary>
    private async Task EnsureModelIsAllowedAsync(string modelId, CancellationToken token)
    {
        var cachedModels = modelService.GetAllDetailedModels();
        var latestModels = await apiClient.GetModelsAsync(token);

        OpenRouterModelValidator.ValidateModel(modelId, cachedModels, latestModels);

        await modelService.UpdateMasterModelsAsync(latestModels, token);
    }
}
