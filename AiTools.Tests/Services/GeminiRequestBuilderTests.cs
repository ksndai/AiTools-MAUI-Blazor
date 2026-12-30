using System.Text.Json;

namespace AiTools.Tests.Services;

public class GeminiRequestBuilderTests
{
    [Fact]
    public void BuildInteractionRequest_MapsChatHistorySystemPromptSchemaAndThinkingLevel()
    {
        var schema = new Schema { Type = "object" };
        var request = new TextGenerationRequest
        {
            ModelName = "gemini-2.5-pro",
            SystemPrompt = "You are helpful.",
            ThinkingLevel = AiThinkingLevel.High,
            Schema = schema,
            ChatHistory =
            [
                new ChatTurn(ChatRole.User, "Hello"),
                new ChatTurn(ChatRole.Model, "Hi there"),
                new ChatTurn(ChatRole.User, "Summarize")
            ]
        };

        var result = GeminiRequestBuilder.BuildInteractionRequest(request);

        Assert.Equal("gemini-2.5-pro", result.Model);
        Assert.Equal("You are helpful.", result.SystemInstruction);
        Assert.False(result.Store);
        Assert.True(result.Stream);
        Assert.Equal("high", result.GenerationConfig?.ThinkingLevel);
        Assert.Equal("auto", result.GenerationConfig?.ThinkingSummaries);
        Assert.NotNull(result.ResponseFormat);
        Assert.Equal("text", result.ResponseFormat!.Type);
        Assert.Equal("application/json", result.ResponseFormat.MimeType);
        Assert.Same(schema, result.ResponseFormat.Schema);

        Assert.Equal(3, result.Input.Count);
        Assert.Equal("user_input", result.Input[0].Type);
        Assert.Equal("Hello", Assert.Single(result.Input[0].Content!).Text);
        Assert.Equal("model_output", result.Input[1].Type);
        Assert.Equal("Hi there", Assert.Single(result.Input[1].Content!).Text);
        Assert.Equal("user_input", result.Input[2].Type);
        Assert.Equal("Summarize", Assert.Single(result.Input[2].Content!).Text);
    }

    [Fact]
    public void BuildInteractionRequest_UsesYouTubeUrlAndMediaOnlyFallback()
    {
        var request = new TextGenerationRequest
        {
            ModelName = "gemini-2.5-flash",
            VideoUrl = "https://www.youtube.com/watch?v=dQw4w9WgXcQ",
            ChatHistory = []
        };

        var result = GeminiRequestBuilder.BuildInteractionRequest(request);

        var turn = Assert.Single(result.Input);
        Assert.Equal("user_input", turn.Type);
        var block = Assert.Single(turn.Content!);
        Assert.Equal("video", block.Type);
        Assert.Equal("https://www.youtube.com/watch?v=dQw4w9WgXcQ", block.Uri);
    }

    [Fact]
    public void BuildSpeechConfig_ThrowsWhenModelMissing()
    {
        var request = new TtsGenerationRequest { ModelName = "" };
        Assert.Throws<InvalidOperationException>(() => GeminiRequestBuilder.BuildSpeechConfig(request));
    }

    [Fact]
    public void BuildSpeechConfig_SingleSpeakerAndMultiSpeaker_SerializeProperly()
    {
        var singleRequest = new TtsGenerationRequest
        {
            ModelName = "gemini-2.5-tts",
            TextItems =
            [
                new TextItem(Speaker.Main, "   "),
                new TextItem(Speaker.Main, "こんにちは")
            ],
            SpeakerVoiceMap = new Dictionary<Speaker, string> { [Speaker.Main] = "Puck" }
        };

        var singleResult = GeminiRequestBuilder.BuildSpeechConfig(singleRequest);
        Assert.Equal("audio", singleResult.ResponseFormat?.Type);
        var singleBlocks = Assert.Single(singleResult.Input).Content!;
        var singleBlock = Assert.Single(singleBlocks);
        Assert.Equal("こんにちは", singleBlock.Text);
        Assert.Equal("Main", Assert.Single(singleBlock.Annotations!).Speaker);

        var singleJson = JsonSerializer.Serialize(singleResult, AppJsonSerializerOptions.ApiCamelCase);
        Assert.Contains("\"speech_config\":[{\"voice\":\"Puck\"}]", singleJson);

        var multiRequest = new TtsGenerationRequest
        {
            ModelName = "gemini-2.5-tts",
            TextItems =
            [
                new TextItem(Speaker.Female, "A"),
                new TextItem(Speaker.Male, "B")
            ],
            SpeakerVoiceMap = new Dictionary<Speaker, string>
            {
                [Speaker.Female] = "Kore",
                [Speaker.Male] = "Puck"
            }
        };

        var multiResult = GeminiRequestBuilder.BuildSpeechConfig(multiRequest);
        var multiJson = JsonSerializer.Serialize(multiResult, AppJsonSerializerOptions.ApiCamelCase);
        Assert.Contains("\"speakers\":[", multiJson);
        Assert.Contains("\"speaker\":\"Female\",\"voice\":\"Kore\"", multiJson);
        Assert.Contains("\"speaker\":\"Male\",\"voice\":\"Puck\"", multiJson);
    }

    [Fact]
    public void BuildTranscriptionRequest_HandlesSmartAndVerbatimDiarizationModes()
    {
        var smartRequest = new SttGenerationRequest
        {
            ModelName = "gemini-stt",
            MimeType = "audio/mp4",
            TranscriptionMode = GeminiTranscriptionMode.Smart
        };

        var smartResult = GeminiRequestBuilder.BuildTranscriptionRequest(smartRequest, "https://files.example/audio");
        var smartInput = Assert.Single(smartResult.Input);
        Assert.Equal("audio", smartInput.Type);
        Assert.Equal("https://files.example/audio", smartInput.Uri);
        Assert.Equal("audio/mp4", smartInput.MimeType);
        var smartJson = JsonSerializer.Serialize(smartResult, AppJsonSerializerOptions.ApiCamelCase);
        Assert.Contains("\"mode\":\"smart\"", smartJson);

        var verbatimRequest = smartRequest with { TranscriptionMode = GeminiTranscriptionMode.Verbatim };
        var verbatimResult = GeminiRequestBuilder.BuildTranscriptionRequest(verbatimRequest, "https://files.example/audio");
        var verbatimJson = JsonSerializer.Serialize(verbatimResult, AppJsonSerializerOptions.ApiCamelCase);
        Assert.Contains("\"type\":\"verbatim\"", verbatimJson);
        Assert.Contains("\"diarization_mode\":\"speaker\"", verbatimJson);
        Assert.Contains("\"timestamp_granularities\":[\"word\"]", verbatimJson);
    }
}
