namespace AiTools.Services.Settings;

/// <summary>
/// 最大コメント文字数の範囲検証属性
/// </summary>
public class MaxCommentsLenAttribute : ValidationAttribute
{
    /// <summary>
    /// 入力数値の有効範囲確認
    /// </summary>
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        // 許容範囲の判定
        if (value is int val && (val == 0 || (val >= 50 && val <= int.MaxValue)))
        {
            return ValidationResult.Success;
        }
        var name = validationContext.DisplayName;
        return new ValidationResult($"{name}は50以上で指定してください。(0の場合は制限なし)");
    }
}

/// <summary>
/// 再生速度の有効範囲を検証する属性
/// </summary>
public class PlaybackRateRangeAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is double rate)
        {
            if (rate < AudioConstants.PlaybackLimit.MinRate || rate > AudioConstants.PlaybackLimit.MaxRate)
            {
                var name = validationContext.DisplayName;
                return new ValidationResult(
                    $"{name}は{AudioConstants.PlaybackLimit.MinRate:F2}～{AudioConstants.PlaybackLimit.MaxRate:F2}の間で指定してください。");
            }
        }
        return ValidationResult.Success;
    }
}

/// <summary>
/// AIプロバイダー用のスタティックバリデータ
/// </summary>
public static class AiProviderValidator
{
    public static string? GetGeminiApiKeyError(AppSettings s) =>
        s.Ai.SelectedProvider == AiProviderType.Gemini && string.IsNullOrWhiteSpace(s.Ai.GeminiApiKey)
            ? ValidationMessages.NotEntered(() => s.Ai.GeminiApiKey)
            : null;

    public static string? GetGeminiModelError(AppSettings s) =>
        s.Ai.SelectedProvider == AiProviderType.Gemini && string.IsNullOrWhiteSpace(s.Ai.SelectedGeminiModel)
            ? ValidationMessages.NotSelected(() => s.Ai.SelectedGeminiModel)
            : null;

    public static string? GetGeminiSttApiKeyError(AppSettings s) =>
        IsGeminiSttUsed(s) && string.IsNullOrWhiteSpace(s.Ai.GeminiApiKey)
            ? $"音声文字起こしを利用するには、{PropertyDisplayHelper.GetDisplayName(() => s.Ai.GeminiApiKey)}の設定が必要です。"
            : null;

    public static string? GetGeminiSttModelError(AppSettings s) =>
        IsGeminiSttUsed(s) && string.IsNullOrWhiteSpace(s.Ai.SelectedGeminiSttModel)
            ? ValidationMessages.NotSelected(() => s.Ai.SelectedGeminiSttModel)
            : null;

    public static bool IsGeminiSttUsed(AppSettings s) =>
        s.YouTube.InputMethod == YouTubeInputMethod.AudioAndStt;

    public static string? GetOpenRouterApiKeyError(AppSettings s) =>
        s.Ai.SelectedProvider == AiProviderType.OpenRouter && string.IsNullOrWhiteSpace(s.Ai.OpenRouterApiKey)
            ? ValidationMessages.NotEntered(() => s.Ai.OpenRouterApiKey)
            : null;

    public static string? GetOpenRouterModelError(AppSettings s) =>
        s.Ai.SelectedProvider == AiProviderType.OpenRouter && string.IsNullOrWhiteSpace(s.Ai.SelectedOpenRouterModel)
            ? ValidationMessages.NotSelected(() => s.Ai.SelectedOpenRouterModel)
            : null;

    /// <summary>
    /// プロバイダー別の未入力項目確認
    /// </summary>
    public static string? GetValidationError(AppSettings s)
    {
        var providerError = s.Ai.SelectedProvider switch
        {
            AiProviderType.Gemini => GetGeminiApiKeyError(s) ?? GetGeminiModelError(s),
            AiProviderType.OpenRouter => GetOpenRouterApiKeyError(s) ?? GetOpenRouterModelError(s),
            _ => null
        };

        return providerError ?? GetGeminiSttApiKeyError(s) ?? GetGeminiSttModelError(s);
    }
}

/// <summary>
/// 音声合成 (TTS) プロバイダー用のスタティックバリデータ
/// </summary>
public static class TtsProviderValidator
{
    // --- Google Cloud ---

    public static string? GetGoogleCloudApiKeyError(AppSettings s) =>
        IsGoogleCloudUsed(s) && string.IsNullOrWhiteSpace(s.Tts.GoogleCloudApiKey)
            ? ValidationMessages.NotEntered(() => s.Tts.GoogleCloudApiKey)
            : null;

    public static string? GetGoogleCloudMainVoiceError(AppSettings s) =>
        s.Tts.SelectedMainProvider == TtsProviderType.GoogleCloud && string.IsNullOrWhiteSpace(s.Tts.SelectedGoogleCloudMainVoice)
            ? ValidationMessages.NotSelected(() => s.Tts.SelectedGoogleCloudMainVoice)
            : null;

    public static string? GetGoogleCloudFemaleVoiceError(AppSettings s) =>
        s.Tts.SelectedDialogueProvider == TtsProviderType.GoogleCloud && string.IsNullOrWhiteSpace(s.Tts.SelectedGoogleCloudFemaleVoice)
            ? ValidationMessages.NotSelected(() => s.Tts.SelectedGoogleCloudFemaleVoice)
            : null;

    public static string? GetGoogleCloudMaleVoiceError(AppSettings s) =>
        s.Tts.SelectedDialogueProvider == TtsProviderType.GoogleCloud && string.IsNullOrWhiteSpace(s.Tts.SelectedGoogleCloudMaleVoice)
            ? ValidationMessages.NotSelected(() => s.Tts.SelectedGoogleCloudMaleVoice)
            : null;

    // --- Gemini ---

    public static string? GetGeminiApiKeyError(AppSettings s) =>
        IsGeminiUsed(s) && string.IsNullOrWhiteSpace(s.Ai.GeminiApiKey)
            ? $"Gemini TTS を利用するには、{PropertyDisplayHelper.GetDisplayName(() => s.Ai.GeminiApiKey)}の設定が必要です。"
            : null;

    public static string? GetGeminiTtsModelError(AppSettings s) =>
        IsGeminiUsed(s) && string.IsNullOrWhiteSpace(s.Tts.SelectedGeminiModel)
            ? ValidationMessages.NotSelected(() => s.Tts.SelectedGeminiModel)
            : null;

    public static string? GetGeminiMainVoiceError(AppSettings s) =>
        s.Tts.SelectedMainProvider == TtsProviderType.Gemini && string.IsNullOrWhiteSpace(s.Tts.SelectedGeminiMainVoice)
            ? ValidationMessages.NotSelected(() => s.Tts.SelectedGeminiMainVoice)
            : null;

    public static string? GetGeminiFemaleVoiceError(AppSettings s) =>
        s.Tts.SelectedDialogueProvider == TtsProviderType.Gemini && string.IsNullOrWhiteSpace(s.Tts.SelectedGeminiFemaleVoice)
            ? ValidationMessages.NotSelected(() => s.Tts.SelectedGeminiFemaleVoice)
            : null;

    public static string? GetGeminiMaleVoiceError(AppSettings s) =>
        s.Tts.SelectedDialogueProvider == TtsProviderType.Gemini && string.IsNullOrWhiteSpace(s.Tts.SelectedGeminiMaleVoice)
            ? ValidationMessages.NotSelected(() => s.Tts.SelectedGeminiMaleVoice)
            : null;

    /// <summary>
    /// Google Cloud がメインまたは対話で使用されているか
    /// </summary>
    public static bool IsGoogleCloudUsed(AppSettings s) =>
        s.Tts.SelectedMainProvider == TtsProviderType.GoogleCloud ||
        s.Tts.SelectedDialogueProvider == TtsProviderType.GoogleCloud;

    /// <summary>
    /// Gemini がメインまたは対話で使用されているか
    /// </summary>
    public static bool IsGeminiUsed(AppSettings s) =>
        s.Tts.SelectedMainProvider == TtsProviderType.Gemini ||
        s.Tts.SelectedDialogueProvider == TtsProviderType.Gemini;

    /// <summary>
    /// 音声合成プロバイダー全体の検証
    /// </summary>
    public static string? GetValidationError(AppSettings s)
    {
        return GetGoogleCloudApiKeyError(s)
            ?? GetGoogleCloudMainVoiceError(s)
            ?? GetGoogleCloudFemaleVoiceError(s)
            ?? GetGoogleCloudMaleVoiceError(s)
            ?? GetGeminiApiKeyError(s)
            ?? GetGeminiTtsModelError(s)
            ?? GetGeminiMainVoiceError(s)
            ?? GetGeminiFemaleVoiceError(s)
            ?? GetGeminiMaleVoiceError(s);
    }
}

/// <summary>
/// YouTube用のスタティックバリデータ
/// </summary>
public static class YouTubeValidator
{
    public static string? GetMethodError(AppSettings s)
    {
        return GetValidationError(s.YouTube.InputMethod, s.Ai.SelectedProvider);
    }

    /// <summary>
    /// プロバイダーに応じて利用可能な入力方法を返す
    /// </summary>
    public static YouTubeInputMethod GetValidInputMethod(
        YouTubeInputMethod currentMethod,
        AiProviderType provider)
    {
        if (currentMethod.IsGeminiExclusive() && provider != AiProviderType.Gemini)
        {
            return YouTubeInputMethod.AudioAndStt;
        }

        return currentMethod;
    }

    /// <summary>
    /// 不正な設定時の例外スロー処理
    /// </summary>
    public static void ThrowIfInvalid(
        YouTubeInputMethod method,
        AiProviderType provider)
    {
        // 検証結果の評価
        var error = GetValidationError(method, provider);
        if (error is not null)
        {
            throw new InvalidOperationException(error);
        }
    }

    /// <summary>
    /// 入力手法の依存関係確認
    /// </summary>
    public static string? GetValidationError(
        YouTubeInputMethod method,
        AiProviderType provider)
    {
        var methodName = YouTubeInputMethods.GetDisplayName(method);

        // 特定プロバイダー限定機能の確認
        if (method.IsGeminiExclusive() && provider != AiProviderType.Gemini)
        {
            var providerName = SupportedProviders.GetDisplayName(AiProviderType.Gemini);
            var propertyName = PropertyDisplayHelper.GetDisplayName<YouTubeSettings, YouTubeInputMethod>(s => s.InputMethod);
            return $"{propertyName}「{methodName}」は{providerName}でのみ利用可能です。";
        }

        return null;
    }
}

/// <summary>
/// [Display] 属性と連動した共通検証メッセージ生成ヘルパー
/// </summary>
public static class ValidationMessages
{
    public const string NotEnteredFormat = "{0}が入力されていません。";
    public const string NotSelectedFormat = "{0}が選択されていません。";
    public const string RangeFormat = "{0}は{1}～{2}の間で指定してください。";
    public const string RangeSecondsFormat = "{0}は{1}～{2}秒の間で指定してください。";
    public const string RangeMinutesFormat = "{0}は{1}～{2}分の間で指定してください。";

    public static string NotEntered<T>(Expression<Func<T>> expr) =>
        string.Format(NotEnteredFormat, PropertyDisplayHelper.GetDisplayName(expr));

    public static string NotSelected<T>(Expression<Func<T>> expr) =>
        string.Format(NotSelectedFormat, PropertyDisplayHelper.GetDisplayName(expr));
}