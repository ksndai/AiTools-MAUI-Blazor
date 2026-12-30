namespace AiTools.Services.Tts;

/// <summary>
/// 音声合成エンジンおよびボイス情報の生成管理を行うインターフェース
/// </summary>
public interface ITtsEngineFactory
{
    /// <summary>
    /// 現在のTTSプロバイダーとモデル/ボイス名を含んだ表示用サマリー文字列の取得
    /// </summary>
    string GetProviderDisplaySummary();

    /// <summary>
    /// 指定されたプロバイダーに対応するエンジンインスタンスの生成
    /// </summary>
    ITtsEngine CreateEngine(TtsProviderType ttsProvider);

    /// <summary>
    /// 指定された話者とプロバイダーに対応するボイス名の取得
    /// </summary>
    string GetVoiceName(Speaker speaker, TtsProviderType ttsProvider);

    /// <summary>
    /// 現在のTTSプロバイダーに対応するモデル名の取得
    /// </summary>
    string GetModelName(TtsProviderType ttsProvider);
}

/// <summary>
/// 音声合成エンジンおよび設定に基づいたボイス情報の提供
/// </summary>
public class TtsEngineFactory(IServiceProvider serviceProvider, ISettingsService settingsService) : ITtsEngineFactory
{
    /// <summary>
    /// サービス解決用プロバイダー
    /// </summary>
    private readonly IServiceProvider _serviceProvider = serviceProvider;

    /// <summary>
    /// アプリケーション設定管理サービス
    /// </summary>
    private readonly ISettingsService _settingsService = settingsService;

    /// <summary>
    /// 現在のTTSプロバイダーと選択されたモデル/ボイス名を含む表示用サマリー文字列の取得
    /// </summary>
    public string GetProviderDisplaySummary()
    {
        var settings = _settingsService.GetCurrentSettings();
        var mainProvider = SupportedTtsProviders.GetDisplayName(settings.Tts.SelectedMainProvider);
        var dialogueProvider = SupportedTtsProviders.GetDisplayName(settings.Tts.SelectedDialogueProvider);

        if (settings.Tts.SelectedMainProvider == settings.Tts.SelectedDialogueProvider)
        {
            return $"{mainProvider} (メイン & 対話)";
        }

        return $"メイン: {mainProvider} / 対話: {dialogueProvider}";
    }

    /// <summary>
    /// プロバイダー構成に基づくエンジンの生成
    /// </summary>
    public ITtsEngine CreateEngine(TtsProviderType ttsProvider)
    {
        // キーを指定してインターフェースを解決
        return _serviceProvider.GetRequiredKeyedService<ITtsEngine>(ttsProvider);
    }

    /// <summary>
    /// 話者およびプロバイダーの組み合わせに応じたボイス情報の取得
    /// </summary>
    public string GetVoiceName(Speaker speaker, TtsProviderType ttsProvider)
    {
        // 設定情報およびプロバイダーの取得
        var settings = _settingsService.GetCurrentSettings();

        // プロバイダーと話者の組み合わせによるボイス名の特定
        string? voiceName = (ttsProvider, speaker) switch
        {
            // Gemini
            (TtsProviderType.Gemini, Speaker.Main) => settings.Tts.SelectedGeminiMainVoice,
            (TtsProviderType.Gemini, Speaker.Female) => settings.Tts.SelectedGeminiFemaleVoice,
            (TtsProviderType.Gemini, Speaker.Male) => settings.Tts.SelectedGeminiMaleVoice,

            // Google Cloud
            (TtsProviderType.GoogleCloud, Speaker.Main) => settings.Tts.SelectedGoogleCloudMainVoice,
            (TtsProviderType.GoogleCloud, Speaker.Female) => settings.Tts.SelectedGoogleCloudFemaleVoice,
            (TtsProviderType.GoogleCloud, Speaker.Male) => settings.Tts.SelectedGoogleCloudMaleVoice,

            // 未サポートの組み合わせ
            _ => throw new NotSupportedException($"プロバイダー {ttsProvider} は話者 {speaker} に対応していません。")
        };

        // ボイス設定の存在検証
        if (string.IsNullOrWhiteSpace(voiceName))
        {
            throw new InvalidOperationException(
                $"プロバイダー '{ttsProvider}' の話者 '{speaker}' 用ボイスが設定されていません。設定画面を確認してください。");
        }

        return voiceName;
    }

    /// <summary>
    /// 現在のTTSプロバイダーに対応するモデル名の取得
    /// </summary>
    public string GetModelName(TtsProviderType ttsProvider)
    {
        var settings = _settingsService.GetCurrentSettings();
        return ttsProvider switch
        {
            TtsProviderType.Gemini => settings.Tts.SelectedGeminiModel,
            TtsProviderType.GoogleCloud => string.Empty,
            _ => throw new NotSupportedException($"{ttsProvider} のモデル情報を取得できません。")
        };
    }
}