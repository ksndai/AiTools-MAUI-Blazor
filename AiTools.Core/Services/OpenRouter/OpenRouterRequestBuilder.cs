namespace AiTools.Core.Services.OpenRouter;

/// <summary>
/// OpenRouter API のリクエストペイロード構築クラス
/// </summary>
public static class OpenRouterRequestBuilder
{
    /// <summary>
    /// API仕様に基づくチャット完了リクエストペイロードの構成
    /// </summary>
    public static OpenRouterChatRequest BuildChatRequest(TextGenerationRequest request)
    {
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

        var effort = request.ThinkingLevel?.ToApiString();
        return new OpenRouterChatRequest
        {
            Model = request.ModelName,
            Messages = messages,
            Stream = true,
            IncludeReasoning = true,
            Reasoning = effort is not null
                ? new OpenRouterReasoningConfig { Effort = effort }
                : null,
            ResponseFormat = responseFormat
        };
    }
}
