namespace AiTools.Services.Settings;

/// <summary>
/// 設定情報の整合性チェックおよびクリーンアップを行うインターフェース
/// </summary>
public interface ISettingsIntegrityService
{
    /// <summary>
    /// インポートされた各種モデル・ボイス設定の妥当性検証および無効値の初期化
    /// </summary>
    /// <returns>クリアされた設定項目名の一覧</returns>
    List<string> ValidateAndClearImportedModels(AppSettings s);

    /// <summary>
    /// Google Cloud TTSボイスの妥当性検証および無効値の初期化
    /// </summary>
    /// <returns>クリアされたボイスラベルの一覧</returns>
    List<string> ValidateAndClearGoogleCloudVoices(AppSettings s);

    /// <summary>
    /// Gemini TTSボイスの妥当性検証および無効値の初期化
    /// </summary>
    /// <returns>クリアされたボイスラベルの一覧</returns>
    List<string> ValidateAndClearGeminiVoices(AppSettings s);

    /// <summary>
    /// Geminiモデル（テキスト生成およびTTS）の妥当性検証および無効値の初期化
    /// </summary>
    /// <returns>クリアされたモデル項目名の一覧</returns>
    List<string> ValidateAndClearGeminiModels(AppSettings s);
}

/// <summary>
/// AIモデルや音声合成エンジンの設定値に対する整合性検証サービスの実装
/// </summary>
public class SettingsIntegrityService(
    IAiProviderFactory aiFactory,
    IGoogleCloudTtsVoiceService googleTtsVoice,
    IGeminiModelService geminiModelService,
    ILogger<SettingsIntegrityService> logger) : ISettingsIntegrityService
{
    /// <summary>
    /// 各種プロバイダーのモデル識別子および音声名称の存在確認と不正値の除去
    /// </summary>
    public List<string> ValidateAndClearImportedModels(AppSettings s)
    {
        var allCleared = new List<string>();

        // Gemini モデル
        allCleared.AddRange(ValidateAndClearGeminiModels(s).Select(label => $"Gemini {label}"));

        // OpenRouter モデル
        if (!string.IsNullOrEmpty(s.Ai.SelectedOpenRouterModel))
        {
            var openRouterModelService = aiFactory.GetCurrentModelService(AiProviderType.OpenRouter);
            if (!openRouterModelService.IsModelAvailable(s.Ai.SelectedOpenRouterModel))
            {
                s.Ai.SelectedOpenRouterModel = string.Empty;
                allCleared.Add($"OpenRouter {AiModelLabels.TextModel}");
                logger.LogDebug("インポートされた無効なOpenRouterモデルをクリアしました。");
            }
        }

        // Google Cloud ボイス
        allCleared.AddRange(ValidateAndClearGoogleCloudVoices(s).Select(label => $"Google Cloud {label}"));

        // Gemini ボイス
        allCleared.AddRange(ValidateAndClearGeminiVoices(s).Select(label => $"Gemini {label}"));

        return allCleared;
    }

    /// <summary>
    /// Google Cloud TTSボイスの妥当性検証および無効値の初期化
    /// </summary>
    public List<string> ValidateAndClearGoogleCloudVoices(AppSettings s)
    {
        var clearedLabels = new List<string>();
        var googleVoiceAccessors = new (string Label, Func<string> Getter, Action<string> Setter)[]
        {
            (TtsVoiceLabels.MainVoice,   () => s.Tts.SelectedGoogleCloudMainVoice,   v => s.Tts.SelectedGoogleCloudMainVoice = v),
            (TtsVoiceLabels.FemaleVoice, () => s.Tts.SelectedGoogleCloudFemaleVoice, v => s.Tts.SelectedGoogleCloudFemaleVoice = v),
            (TtsVoiceLabels.MaleVoice,   () => s.Tts.SelectedGoogleCloudMaleVoice,   v => s.Tts.SelectedGoogleCloudMaleVoice = v),
        };

        foreach (var (label, getter, setter) in googleVoiceAccessors)
        {
            var voiceName = getter();
            if (string.IsNullOrEmpty(voiceName))
            {
                continue;
            }

            // 定義済みボイスリストとの照合
            if (!googleTtsVoice.Voices.Any(v => v.Name == voiceName))
            {
                setter(string.Empty);
                clearedLabels.Add(label);
                logger.LogDebug("無効なGoogle Cloudボイスをクリアしました: {VoiceName} ({Label})", voiceName, label);
            }
        }

        return clearedLabels;
    }

    /// <summary>
    /// Gemini TTSボイスの妥当性検証および無効値の初期化
    /// </summary>
    public List<string> ValidateAndClearGeminiVoices(AppSettings s)
    {
        var clearedLabels = new List<string>();
        var geminiVoiceAccessors = new (string Label, Func<string> Getter, Action<string> Setter)[]
        {
            (TtsVoiceLabels.MainVoice,   () => s.Tts.SelectedGeminiMainVoice,   v => s.Tts.SelectedGeminiMainVoice = v),
            (TtsVoiceLabels.FemaleVoice, () => s.Tts.SelectedGeminiFemaleVoice, v => s.Tts.SelectedGeminiFemaleVoice = v),
            (TtsVoiceLabels.MaleVoice,   () => s.Tts.SelectedGeminiMaleVoice,   v => s.Tts.SelectedGeminiMaleVoice = v),
        };

        foreach (var (label, getter, setter) in geminiVoiceAccessors)
        {
            var voiceName = getter();
            if (string.IsNullOrEmpty(voiceName))
            {
                continue;
            }

            // 利用可能ボイスリストとの照合
            if (!geminiModelService.Voices.Any(v => v.Id == voiceName))
            {
                setter(string.Empty);
                clearedLabels.Add(label);
                logger.LogDebug("無効なGeminiボイスをクリアしました: {VoiceName} ({Label})", voiceName, label);
            }
        }

        return clearedLabels;
    }

    /// <summary>
    /// Geminiモデル（テキスト生成およびTTS）の妥当性検証および無効値の初期化
    /// </summary>
    public List<string> ValidateAndClearGeminiModels(AppSettings s)
    {
        var clearedLabels = new List<string>();
        var geminiModelService = aiFactory.GetCurrentModelService(AiProviderType.Gemini);

        if (!string.IsNullOrEmpty(s.Ai.SelectedGeminiModel) &&
            !geminiModelService.IsModelAvailable(s.Ai.SelectedGeminiModel))
        {
            s.Ai.SelectedGeminiModel = string.Empty;
            clearedLabels.Add(AiModelLabels.TextModel);
            logger.LogDebug("無効なGemini {ModelLabel}をクリアしました。", AiModelLabels.TextModel);
        }

        if (!string.IsNullOrEmpty(s.Ai.SelectedGeminiSttModel) &&
            !geminiModelService.IsModelAvailable(s.Ai.SelectedGeminiSttModel))
        {
            s.Ai.SelectedGeminiSttModel = string.Empty;
            clearedLabels.Add(AiModelLabels.SttModel);
            logger.LogDebug("無効なGemini {ModelLabel}をクリアしました。", AiModelLabels.SttModel);
        }

        if (!string.IsNullOrEmpty(s.Tts.SelectedGeminiModel) &&
            !geminiModelService.IsModelAvailable(s.Tts.SelectedGeminiModel))
        {
            s.Tts.SelectedGeminiModel = string.Empty;
            clearedLabels.Add(AiModelLabels.TtsModel);
            logger.LogDebug("無効なGemini {ModelLabel}をクリアしました。", AiModelLabels.TtsModel);
        }

        return clearedLabels;
    }
}