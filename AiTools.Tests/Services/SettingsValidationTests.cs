using System.ComponentModel.DataAnnotations;

namespace AiTools.Tests.Services;

public class SettingsValidationTests
{
    private static AppSettings CreateValidSettings()
    {
        return new AppSettings
        {
            Ai = new AiSettings
            {
                SelectedProvider = AiProviderType.Gemini,
                GeminiApiKey = "gemini-key",
                SelectedGeminiModel = "gemini-2.5-flash",
                SelectedGeminiSttModel = "gemini-3.5-transcribe",
                OpenRouterApiKey = "openrouter-key",
                SelectedOpenRouterModel = "provider/model:free"
            },
            YouTube = new YouTubeSettings
            {
                ApiKey = "youtube-key",
                InputMethod = YouTubeInputMethod.GeminiApi
            },
            Tts = new TtsSettings
            {
                SelectedMainProvider = TtsProviderType.GoogleCloud,
                SelectedDialogueProvider = TtsProviderType.Gemini,
                GoogleCloudApiKey = "gcloud-key",
                SelectedGoogleCloudMainVoice = "ja-JP-Standard-A",
                SelectedGoogleCloudFemaleVoice = "ja-JP-Standard-B",
                SelectedGoogleCloudMaleVoice = "ja-JP-Standard-C",
                SelectedGeminiModel = "gemini-2.5-flash-tts",
                SelectedGeminiMainVoice = "Puck",
                SelectedGeminiFemaleVoice = "Kore",
                SelectedGeminiMaleVoice = "Charon"
            }
        };
    }

    [Fact]
    public void AiProviderValidator_ValidatesGeminiAndOpenRouterSettings()
    {
        var settings = CreateValidSettings();
        Assert.Null(AiProviderValidator.GetValidationError(settings));

        settings.Ai.GeminiApiKey = "";
        Assert.Contains("Gemini APIキー", AiProviderValidator.GetValidationError(settings));

        settings = CreateValidSettings();
        settings.Ai.SelectedGeminiModel = "";
        Assert.Contains("Gemini テキスト生成モデル", AiProviderValidator.GetValidationError(settings));

        settings = CreateValidSettings();
        settings.Ai.SelectedProvider = AiProviderType.OpenRouter;
        settings.YouTube.InputMethod = YouTubeInputMethod.Subtitle;
        settings.Ai.OpenRouterApiKey = "";
        Assert.Contains("OpenRouter APIキー", AiProviderValidator.GetValidationError(settings));

        settings.Ai.OpenRouterApiKey = "or-key";
        settings.Ai.SelectedOpenRouterModel = "";
        Assert.Contains("OpenRouter モデル", AiProviderValidator.GetValidationError(settings));
    }

    [Fact]
    public void AiProviderValidator_RequiresGeminiKeyAndSttModelWhenAudioAndSttSelected()
    {
        var settings = CreateValidSettings();
        settings.Ai.SelectedProvider = AiProviderType.OpenRouter;
        settings.YouTube.InputMethod = YouTubeInputMethod.AudioAndStt;
        settings.Ai.GeminiApiKey = "";

        Assert.Contains("音声文字起こし", AiProviderValidator.GetValidationError(settings));

        settings.Ai.GeminiApiKey = "gemini-key";
        settings.Ai.SelectedGeminiSttModel = "";

        Assert.Contains("Gemini 音声文字起こしモデル", AiProviderValidator.GetValidationError(settings));

        settings.Ai.SelectedGeminiSttModel = "gemini-3.5-transcribe";
        Assert.Null(AiProviderValidator.GetValidationError(settings));
    }

    [Fact]
    public void TtsProviderValidator_ValidatesRequiredKeysModelsAndVoicesByProvider()
    {
        var settings = CreateValidSettings();
        Assert.Null(TtsProviderValidator.GetValidationError(settings));

        settings.Tts.GoogleCloudApiKey = "";
        Assert.Contains("Google Cloud APIキー", TtsProviderValidator.GetValidationError(settings));

        settings = CreateValidSettings();
        settings.Tts.SelectedGoogleCloudMainVoice = "";
        Assert.Contains("Google Cloud メインボイス", TtsProviderValidator.GetValidationError(settings));

        settings = CreateValidSettings();
        settings.Ai.GeminiApiKey = "";
        Assert.Contains("Gemini TTS", TtsProviderValidator.GetValidationError(settings));

        settings = CreateValidSettings();
        settings.Tts.SelectedGeminiModel = "";
        Assert.Contains("Gemini TTS モデル", TtsProviderValidator.GetValidationError(settings));

        settings = CreateValidSettings();
        settings.Tts.SelectedGeminiFemaleVoice = "";
        Assert.Contains("Gemini 女性ボイス", TtsProviderValidator.GetValidationError(settings));
    }

    [Fact]
    public void YouTubeValidator_RejectsGeminiExclusiveMethodsWhenUsingOpenRouter()
    {
        Assert.NotNull(YouTubeValidator.GetValidationError(YouTubeInputMethod.GeminiApi, AiProviderType.OpenRouter));
        Assert.Null(YouTubeValidator.GetValidationError(YouTubeInputMethod.Subtitle, AiProviderType.OpenRouter));
        Assert.Null(YouTubeValidator.GetValidationError(YouTubeInputMethod.AudioAndStt, AiProviderType.OpenRouter));

        Assert.Equal(
            YouTubeInputMethod.AudioAndStt,
            YouTubeValidator.GetValidInputMethod(YouTubeInputMethod.GeminiApi, AiProviderType.OpenRouter));
        Assert.Equal(
            YouTubeInputMethod.GeminiApi,
            YouTubeValidator.GetValidInputMethod(YouTubeInputMethod.GeminiApi, AiProviderType.Gemini));

        Assert.Throws<InvalidOperationException>(() =>
            YouTubeValidator.ThrowIfInvalid(YouTubeInputMethod.GeminiApi, AiProviderType.OpenRouter));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(50, true)]
    [InlineData(500, true)]
    [InlineData(49, false)]
    [InlineData(-1, false)]
    public void MaxCommentsLenAttribute_ValidatesRange(int value, bool expectedValid)
    {
        var target = new GenerationSettings { MaxCommentLengthToAnalyze = value };
        var results = new List<ValidationResult>();
        bool isValid = Validator.TryValidateObject(target, new ValidationContext(target), results, validateAllProperties: true);

        Assert.Equal(expectedValid, isValid);
    }

    [Theory]
    [InlineData(0.5, true)]
    [InlineData(1.0, true)]
    [InlineData(2.0, true)]
    [InlineData(0.25, false)]
    [InlineData(2.25, false)]
    public void PlaybackRateRangeAttribute_ValidatesRange(double rate, bool expectedValid)
    {
        var target = new ContentTaskSetting { TaskType = TaskType.Summary, PlaybackRate = rate };
        var results = new List<ValidationResult>();
        bool isValid = Validator.TryValidateObject(target, new ValidationContext(target), results, validateAllProperties: true);

        Assert.Equal(expectedValid, isValid);
    }
}
