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

    /// <summary>
    /// 利用可能な全てのモデル情報のリスト取得
    /// </summary>
    Task<List<OpenRouterModelDto>> GetModelsAsync(CancellationToken token = default);
}

/// <summary>
/// OpenRouter APIを介したテキスト生成およびモデル管理機能の提供
/// </summary>
public class OpenRouterService(
    ISettingsService settingsService,
    IOpenRouterModelService modelService,
    HttpClient httpClient) : IOpenRouterService
{
    /// <summary>
    /// サービスプロバイダーの識別名
    /// </summary>
    private const string ProviderName = "OpenRouter";

    /// <summary>
    /// 指定されたAPIキーの権限および利用状況の確認
    /// </summary>
    public async Task<OpenRouterKeyData> GetKeyInfoAsync(string apiKey, CancellationToken token = default)
    {
        // 認証ヘッダーの構成とリクエストの送出
        var request = new HttpRequestMessage(HttpMethod.Get, "key")
            .AddOpenRouterHeaders(apiKey);

        using var response = await httpClient.SendAsync(request, token);
        await response.EnsureSuccessStatusCodeWithDetailAsync(ProviderName, token);

        // レスポンスボディからのアカウント情報の抽出
        var json = await response.Content.ReadFromJsonAsync<OpenRouterKeyResponse>(
            AppJsonSerializerOptions.ApiCamelCase,
            cancellationToken: token);
        return json?.Data ?? new OpenRouterKeyData();
    }

    /// <summary>
    /// 現在提供されているAIモデル一覧の動的な取得
    /// </summary>
    public async Task<List<OpenRouterModelDto>> GetModelsAsync(CancellationToken token = default)
    {
        // 情報リクエスト
        var request = new HttpRequestMessage(HttpMethod.Get, "models");
        var response = await httpClient.SendAsync(request, token);
        await response.EnsureSuccessStatusCodeWithDetailAsync(ProviderName, token);

        // 取得したモデルリストの名称順でのソートおよび整形
        var json = await response.Content.ReadFromJsonAsync<OpenRouterModelListResponse>(
            AppJsonSerializerOptions.ApiCamelCase,
            cancellationToken: token);
        return json?.Data.Select(OpenRouterModelDto.FromApi).ToList() ?? [];
    }

    /// <summary>
    /// ストリーミング形式でのテキスト生成
    /// </summary>
    public async Task<TextGenerationResult> GenerateTextAsync(
        TextGenerationRequest request,
        CancellationToken token = default)
    {
        // モデルの課金属性に基づくアクセス制御の確認
        await EnsureModelIsAllowedAsync(request.ModelName, token);

        // リクエストペイロードの構築と送信
        var requestMessage = BuildRequest(request);

        // レスポンスの取得とステータスコードの確認
        using var response = await httpClient.SendAsync(requestMessage, HttpCompletionOption.ResponseHeadersRead, token);
        await response.EnsureSuccessStatusCodeWithDetailAsync(ProviderName, token);

        var textSb = new StringBuilder();
        var thoughtSb = new StringBuilder();

        using var stream = await response.Content.ReadAsStreamAsync(token);

        await foreach (var data in SseStreamHelper.ReadJsonLinesAsync(stream, ProviderName, token))
        {
            try
            {
                var chunk = JsonSerializer.Deserialize<OpenRouterChatResponse>(data, AppJsonSerializerOptions.ApiCamelCase);
                var choice = chunk?.Choices.FirstOrDefault();
                var contentData = choice?.ContentData;

                if (!string.IsNullOrEmpty(contentData?.Content))
                {
                    textSb.Append(contentData.Content);
                }

                if (!string.IsNullOrEmpty(contentData?.Reasoning))
                {
                    thoughtSb.Append(contentData.Reasoning);
                }
            }
            catch (JsonException)
            {
                // ストリーム内の一時的な非JSON行などはスキップ
            }
        }

        var outputText = textSb.ToString();
        var thought = thoughtSb.Length > 0 ? thoughtSb.ToString() : null;

        return new TextGenerationResult(outputText, thought);
    }

    /// <summary>
    /// API仕様に基づくリクエストペイロードおよび認証情報の構成
    /// </summary>
    private HttpRequestMessage BuildRequest(TextGenerationRequest request)
    {
        var settings = settingsService.GetCurrentSettings();
        var apiKey = settings.Ai.OpenRouterApiKey;
        string model = request.ModelName;

        // 認証情報の存在確認
        if (string.IsNullOrEmpty(apiKey))
        {
            throw new InvalidOperationException("APIキー未設定");
        }

        // システム指示および対話履歴のメッセージ構築
        var messages = new List<OpenRouterChatMessage>();
        if (!string.IsNullOrEmpty(request.SystemPrompt))
        {
            messages.Add(new OpenRouterChatMessage
            {
                Role = "system",
                Content = request.SystemPrompt
            });
        }

        foreach (var turn in request.ChatHistory)
        {
            messages.Add(new OpenRouterChatMessage
            {
                Role = turn.Role == ChatRole.User ? "user" : "assistant",
                Content = turn.Message
            });
        }

        // 構造化出力設定を含む送信データの集約
        OpenRouterResponseFormat? responseFormat = null;
        if (request.Schema is not null)
        {
            responseFormat = new OpenRouterResponseFormat
            {
                Type = "json_schema",
                JsonSchema = new OpenRouterJsonSchemaConfig
                {
                    Name = "schema",
                    Strict = true,
                    Schema = request.Schema
                }
            };
        }

        // リクエストペイロードの構築
        var effort = request.ThinkingLevel?.ToApiString();
        var payload = new OpenRouterChatRequest
        {
            Model = model,
            Messages = messages,
            Stream = true,
            IncludeReasoning = true,
            Reasoning = effort is not null
                ? new OpenRouterReasoningConfig { Effort = effort }
                : null,
            ResponseFormat = responseFormat
        };

        // HTTPリクエストおよびカスタムヘッダーの設定
        var requestMessage = new HttpRequestMessage(HttpMethod.Post, "chat/completions")
            .WithJsonContent(payload)
            .AddOpenRouterHeaders(apiKey)
            .WithStreamingHeaders();

        if (request.BodyCapture is not null)
        {
            requestMessage.Options.Set(HttpOptionsKeys.BodyCapture, request.BodyCapture);
        }

        return requestMessage;
    }

    /// <summary>
    /// モデルの課金属性に基づく実行可否の判定
    /// </summary>
    private async Task EnsureModelIsAllowedAsync(string requestModelName, CancellationToken token)
    {
        // 検証対象モデル
        var modelId = requestModelName;

        // ローカルのモデル情報を取得
        var cachedModel = modelService.GetAllDetailedModels()
           .FirstOrDefault(m => string.Equals(m.Id, modelId, StringComparison.OrdinalIgnoreCase));

        // 最新のモデル情報を取得
        var latestModels = await GetModelsAsync(token);

        // 最新のモデルリストに存在するかチェック
        var latestModel = latestModels
            .FirstOrDefault(m => string.Equals(m.Id, modelId, StringComparison.OrdinalIgnoreCase)) ?? throw new InvalidOperationException($"""
            【OpenRouter モデル利用不可】
            選択中のモデル「{modelId}」はOpenRouterで提供が終了したか、見つかりません。
            モデル選択画面で別のモデルを選択してください。
            """);

        if (cachedModel is not null)
        {
            // コスト変更チェック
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

        // 構造化出力のサポート有無チェック
        if (!latestModel.SupportsStructuredOutputs)
        {
            throw new InvalidOperationException($"""
                    【OpenRouter 仕様変更検知】
                    モデル「{modelId}」は構造化出力のサポートが終了したため、安全のため処理を停止しました。
                    別の対応モデルを選択してください。
                    """);
        }

        // ローカルのリストを更新
        await modelService.UpdateMasterModelsAsync(latestModels, token);
    }
}