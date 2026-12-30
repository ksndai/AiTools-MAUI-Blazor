namespace AiTools.Tests.Services;

public class OpenRouterRequestBuilderTests
{
    [Fact]
    public void BuildChatRequest_MapsSystemPromptHistorySchemaAndReasoning()
    {
        var schema = new Schema { Type = "object" };
        var request = new TextGenerationRequest
        {
            ModelName = "openai/gpt-5",
            SystemPrompt = "Be concise.",
            ThinkingLevel = AiThinkingLevel.Medium,
            Schema = schema,
            ChatHistory =
            [
                new ChatTurn(ChatRole.User, "Q1"),
                new ChatTurn(ChatRole.Model, "A1"),
                new ChatTurn(ChatRole.User, "Q2")
            ]
        };

        var payload = OpenRouterRequestBuilder.BuildChatRequest(request);

        Assert.Equal("openai/gpt-5", payload.Model);
        Assert.True(payload.Stream);
        Assert.True(payload.IncludeReasoning);
        Assert.Equal("medium", payload.Reasoning?.Effort);
        Assert.NotNull(payload.ResponseFormat);
        Assert.Equal("json_schema", payload.ResponseFormat!.Type);
        Assert.True(payload.ResponseFormat.JsonSchema!.Strict);
        Assert.Same(schema, payload.ResponseFormat.JsonSchema.Schema);

        Assert.Equal(4, payload.Messages.Count);
        Assert.Equal("system", payload.Messages[0].Role);
        Assert.Equal("Be concise.", payload.Messages[0].Content);
        Assert.Equal("user", payload.Messages[1].Role);
        Assert.Equal("Q1", payload.Messages[1].Content);
        Assert.Equal("assistant", payload.Messages[2].Role);
        Assert.Equal("A1", payload.Messages[2].Content);
        Assert.Equal("user", payload.Messages[3].Role);
        Assert.Equal("Q2", payload.Messages[3].Content);
    }

    [Fact]
    public void BuildChatRequest_OmitsOptionalSections_WhenUnset()
    {
        var request = new TextGenerationRequest
        {
            ModelName = "google/gemini-2.5-flash",
            SystemPrompt = "",
            ThinkingLevel = AiThinkingLevel.None,
            Schema = null,
            ChatHistory = [new ChatTurn(ChatRole.User, "Hello")]
        };

        var payload = OpenRouterRequestBuilder.BuildChatRequest(request);

        var msg = Assert.Single(payload.Messages);
        Assert.Equal("user", msg.Role);
        Assert.Equal("Hello", msg.Content);
        Assert.Null(payload.Reasoning);
        Assert.Null(payload.ResponseFormat);
    }
}
