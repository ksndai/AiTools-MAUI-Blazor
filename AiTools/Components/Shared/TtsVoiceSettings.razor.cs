namespace AiTools.Components.Shared;

/// <summary>
/// TTS プロバイダーごとの音声一覧と選択設定を管理するコンポーネント
/// </summary>
public partial class TtsVoiceSettings
{
    /// <summary>
    /// 音声一覧を取得する TTS プロバイダー
    /// </summary>
    [Parameter, EditorRequired]
    public TtsProviderType Provider { get; set; }

    /// <summary>
    /// API キーや選択中の音声を含むアプリ設定
    /// </summary>
    [Parameter, EditorRequired]
    public AppSettings Settings { get; set; } = default!;

    private string ApiKey => Provider switch
    {
        TtsProviderType.Gemini => Settings.Ai.GeminiApiKey,
        TtsProviderType.GoogleCloud => Settings.Tts.GoogleCloudApiKey,
        _ => string.Empty
    };

    private bool IsAvailable => !string.IsNullOrEmpty(ApiKey);

    /// <summary>
    /// 利用可能な音声一覧を取得
    /// </summary>
    private IReadOnlyList<TtsVoiceOption> Voices => Provider switch
    {
        TtsProviderType.Gemini => (TtsVoiceOption[])[.. GeminiModelService.Voices.Select(voice =>
            new TtsVoiceOption(
                voice.Id,
                voice.Label,
                voice.Gender ?? string.Empty
            )
        )],
        TtsProviderType.GoogleCloud => [.. GoogleCloudTtsVoiceService.Voices.Select(voice =>
            new TtsVoiceOption(
                voice.Name,
                $"{voice.Name} ({FormatGoogleCloudGender(voice.SsmlGender)})",
                voice.SsmlGender.ToUpperInvariant() switch
                {
                    "FEMALE" => TtsVoiceGender.Female,
                    "MALE" => TtsVoiceGender.Male,
                    _ => string.Empty
                }
            )
        )],
        _ => []
    };

    private static string FormatGoogleCloudGender(string ssmlGender) => ssmlGender.ToUpperInvariant() switch
    {
        "FEMALE" => "Female",
        "MALE" => "Male",
        "NEUTRAL" => "Neutral",
        _ => ssmlGender
    };

    private bool IsLoading { get; set; }
    private CancellationTokenSource _voicesCts = new();

    /// <summary>
    /// 音声一覧を非同期で取得し、UIを更新する
    /// </summary>
    private async Task GetVoicesAsync()
    {
        if (!IsAvailable)
        {
            return;
        }

        var cancellationToken = _voicesCts.Token;

        try
        {
            IsLoading = true;
            await InvokeAsync(StateHasChanged);

            switch (Provider)
            {
                case TtsProviderType.Gemini:
                    await GeminiModelService.FetchVoicesAsync(ApiKey, cancellationToken);
                    break;
                case TtsProviderType.GoogleCloud:
                    await GoogleCloudTtsVoiceService.FetchVoicesAsync(ApiKey, cancellationToken);
                    break;
                default:
                    return;
            }

            var providerName = GetProviderName();
            Snackbar.Add($"{providerName} ボイスリストを更新しました。", Severity.Success);

            foreach (var label in ValidateAndClearVoices())
            {
                Snackbar.Add($"選択中の{providerName} {label} が無効になりました。", Severity.Warning);
            }
        }
        catch (OperationCanceledException)
        {
            Snackbar.Add("キャンセルされました。", Severity.Info);
        }
        catch (Exception ex)
        {
            Logic.HandleError(ex, $"{GetProviderName()} ボイス一覧取得エラー");
        }
        finally
        {
            IsLoading = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private void CancelGetVoices()
    {
        _voicesCts.Cancel();
        _voicesCts.Dispose();
        _voicesCts = new CancellationTokenSource();
    }

    private bool IsMainProvider => Settings.Tts.SelectedMainProvider == Provider;
    private bool IsDialogueProvider => Settings.Tts.SelectedDialogueProvider == Provider;

    private string CurrentMainVoice
    {
        get => Provider == TtsProviderType.Gemini ? Settings.Tts.SelectedGeminiMainVoice : Settings.Tts.SelectedGoogleCloudMainVoice;
        set
        {
            if (Provider == TtsProviderType.Gemini) Settings.Tts.SelectedGeminiMainVoice = value;
            else Settings.Tts.SelectedGoogleCloudMainVoice = value;
        }
    }

    private string CurrentFemaleVoice
    {
        get => Provider == TtsProviderType.Gemini ? Settings.Tts.SelectedGeminiFemaleVoice : Settings.Tts.SelectedGoogleCloudFemaleVoice;
        set
        {
            if (Provider == TtsProviderType.Gemini) Settings.Tts.SelectedGeminiFemaleVoice = value;
            else Settings.Tts.SelectedGoogleCloudFemaleVoice = value;
        }
    }

    private string CurrentMaleVoice
    {
        get => Provider == TtsProviderType.Gemini ? Settings.Tts.SelectedGeminiMaleVoice : Settings.Tts.SelectedGoogleCloudMaleVoice;
        set
        {
            if (Provider == TtsProviderType.Gemini) Settings.Tts.SelectedGeminiMaleVoice = value;
            else Settings.Tts.SelectedGoogleCloudMaleVoice = value;
        }
    }

    private List<string> ValidateAndClearVoices() => Provider switch
    {
        TtsProviderType.Gemini => SettingsIntegrityService.ValidateAndClearGeminiVoices(Settings),
        TtsProviderType.GoogleCloud => SettingsIntegrityService.ValidateAndClearGoogleCloudVoices(Settings),
        _ => []
    };

    private string GetProviderName() => SupportedTtsProviders.GetDisplayName(Provider);

    public void Dispose()
    {
        _voicesCts.Cancel();
        _voicesCts.Dispose();
        GC.SuppressFinalize(this);
    }
}
