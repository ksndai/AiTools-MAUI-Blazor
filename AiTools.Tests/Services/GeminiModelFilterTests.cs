namespace AiTools.Tests.Services;

public class GeminiModelFilterTests
{
    private static AiModelInfo CreateModel(
        string id,
        string? name = null,
        List<string>? supportedGenerationMethods = null)
    {
        return new AiModelInfo
        {
            Id = id,
            Name = name ?? id,
            SupportedGenerationMethods = supportedGenerationMethods
        };
    }

    [Fact]
    public void GetTextGenerationModels_ReturnsEligibleGeminiModelsAndExcludesNonChatAndSpecialModels()
    {
        var models = new[]
        {
            CreateModel("gemini-2.5-flash", "Gemini 2.5 Flash (001)", ["generateContent"]),
            CreateModel("gemini-2.5-pro", "Gemini 2.5 Pro (001)", null), // legacy cache compatibility
            CreateModel("imagen-3.0", "Imagen 3.0", ["generateContent"]),
            CreateModel("gemini-embed-only", "Gemini Embed Only", ["embedContent"]),
            CreateModel("gemini-2.5-flash-tts", "Gemini 2.5 Flash TTS", ["generateContent"]),
            CreateModel("gemini-2.5-flash-image", "Gemini 2.5 Flash Image", ["generateContent"]),
            CreateModel("gemini-nano-banana", "Nano Banana", ["generateContent"]),
            CreateModel("gemini-2.5-live", "Gemini Live", ["generateContent"]),
            CreateModel("gemini-2.5-omni", "Gemini Omni", ["generateContent"]),
            CreateModel("gemini-native-audio", "Gemini Native Audio", ["generateContent"]),
            CreateModel("gemini-3.5-transcribe", "Gemini Transcribe", ["generateContent"]),
            CreateModel("gemini-embedding-001", "Gemini Embedding", ["generateContent"]),
            CreateModel("gemini-computer-use", "Gemini Computer Use", ["generateContent"]),
            CreateModel("gemini-robotics", "Gemini Robotics", ["generateContent"]),
            CreateModel("gemini-customtools", "Gemini CustomTools", ["generateContent"]),
            CreateModel("gemini-2.5-pro-exp-03-25", "Gemini Exp", ["generateContent"])
        };

        var result = GeminiModelFilter.GetTextGenerationModels(models);

        Assert.Equal(["gemini-2.5-flash", "gemini-2.5-pro"], result.Select(m => m.Id));
    }

    [Fact]
    public void GetTtsModels_FiltersByDisplayNameAndGenerateContentSupport()
    {
        var models = new[]
        {
            CreateModel("gemini-2.5-flash-tts", "Gemini 2.5 Flash TTS", ["generateContent"]),
            CreateModel("gemini-2.5-pro-tts", "Gemini 2.5 Pro TTS", null),
            CreateModel("gemini-tts-unsupported", "Gemini TTS Unsupported", ["countTokens"]),
            CreateModel("gemini-2.5-flash", "Gemini 2.5 Flash", ["generateContent"])
        };

        var result = GeminiModelFilter.GetTtsModels(models);

        Assert.Equal(["gemini-2.5-flash-tts", "gemini-2.5-pro-tts"], result.Select(m => m.Id));
    }

    [Fact]
    public void GetSttModels_FiltersByDisplayNameAndGenerateContentSupport()
    {
        var models = new[]
        {
            CreateModel("gemini-3.5-transcribe", "Gemini 3.5 Transcribe", ["GENERATECONTENT"]),
            CreateModel("gemini-legacy-transcribe", "Gemini Legacy Transcribe", null),
            CreateModel("gemini-transcribe-unsupported", "Gemini Transcribe Unsupported", ["embedContent"]),
            CreateModel("gemini-2.5-flash", "Gemini 2.5 Flash", ["generateContent"])
        };

        var result = GeminiModelFilter.GetSttModels(models);

        Assert.Equal(["gemini-3.5-transcribe", "gemini-legacy-transcribe"], result.Select(m => m.Id));
    }

    [Fact]
    public void IsModelAvailable_MatchesIdOrNameCaseInsensitively()
    {
        var models = new[]
        {
            CreateModel("gemini-2.5-flash", "Gemini 2.5 Flash (001)")
        };

        Assert.True(GeminiModelFilter.IsModelAvailable(models, "gemini-2.5-flash"));
        Assert.True(GeminiModelFilter.IsModelAvailable(models, "GEMINI-2.5-FLASH"));
        Assert.True(GeminiModelFilter.IsModelAvailable(models, "gemini 2.5 flash (001)"));
        Assert.False(GeminiModelFilter.IsModelAvailable(models, "gemini-unknown"));
        Assert.False(GeminiModelFilter.IsModelAvailable(models, ""));
        Assert.False(GeminiModelFilter.IsModelAvailable(models, null));
        Assert.False(GeminiModelFilter.IsModelAvailable([], "gemini-2.5-flash"));
    }
}
