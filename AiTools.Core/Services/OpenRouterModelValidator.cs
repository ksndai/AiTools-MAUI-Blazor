namespace AiTools.Core.Services;

/// <summary>
/// OpenRouterモデルの実行前検証およびフィルタリングロジック
/// </summary>
public static class OpenRouterModelValidator
{
    /// <summary>
    /// モデルの存在・コスト変動・構造化出力対応を検証し、利用不可の場合は例外を送出する
    /// </summary>
    public static void ValidateModel(
        string modelId,
        IReadOnlyList<OpenRouterModelDto> cachedModels,
        IReadOnlyList<OpenRouterModelDto> latestModels)
    {
        var cachedModel = cachedModels
            .FirstOrDefault(m => string.Equals(m.Id, modelId, StringComparison.OrdinalIgnoreCase));

        var latestModel = latestModels
            .FirstOrDefault(m => string.Equals(m.Id, modelId, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"""
            【OpenRouter モデル利用不可】
            選択中のモデル「{modelId}」はOpenRouterで提供が終了したか、見つかりません。
            モデル選択画面で別のモデルを選択してください。
            """);

        if (cachedModel is not null)
        {
            bool isPriceChanged = cachedModel.PromptPricePer1M != latestModel.PromptPricePer1M ||
                                  cachedModel.CompletionPricePer1M != latestModel.CompletionPricePer1M;

            if (isPriceChanged)
            {
                string oldPrompt = OpenRouterModelDto.FormatPrice(cachedModel.PromptPricePer1M);
                string newPrompt = OpenRouterModelDto.FormatPrice(latestModel.PromptPricePer1M);
                string oldCompletion = OpenRouterModelDto.FormatPrice(cachedModel.CompletionPricePer1M);
                string newCompletion = OpenRouterModelDto.FormatPrice(latestModel.CompletionPricePer1M);

                throw new InvalidOperationException($"""
                    【OpenRouter コスト変更検知】
                    モデル「{modelId}」の利用コストに変更が検知されたため、安全のため処理を停止しました。

                    ・入力価格: {oldPrompt} → {newPrompt} ($/1M)
                    ・出力価格: {oldCompletion} → {newCompletion} ($/1M)

                    設定画面またはモデル選択画面でモデルリストを更新し、新しいコストを確認した上でモデルを再選択してください。
                    """);
            }
        }

        if (!latestModel.SupportsStructuredOutputs)
        {
            throw new InvalidOperationException($"""
                    【OpenRouter 仕様変更検知】
                    モデル「{modelId}」は構造化出力のサポートが終了したため、安全のため処理を停止しました。
                    別の対応モデルを選択してください。
                    """);
        }
    }

    /// <summary>
    /// フィルタ条件に基づくOpenRouterモデルの抽出
    /// </summary>
    public static List<OpenRouterModelDto> FilterModels(
        IEnumerable<OpenRouterModelDto> models,
        OpenRouterFilterSettings settings)
    {
        var search = settings.SearchText?.Trim();
        IEnumerable<OpenRouterModelDto> query = models;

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
}
