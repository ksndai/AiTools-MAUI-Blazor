namespace AiTools.Services.Tts;

/// <summary>
/// TTS音声生成およびタスク管理のインターフェース
/// </summary>
public interface ITtsGenerationService
{
    /// <summary>
    /// 音声データの非同期生成処理
    /// </summary>
    Task<TimeSpan> GenerateAudioAsync(TtsGenerationRequest request, CancellationToken cancellationToken);
}

/// <summary>
/// TTS音声生成サービスの具象実装
/// </summary>
public sealed partial class TtsGenerationService(
    ITtsEngineFactory ttsEngineFactory,
    ISettingsService settingsService) : ITtsGenerationService
{
    /// <summary>
    /// 音声生成処理の同時実行制御用セマフォ
    /// </summary>
    private readonly ProgressSemaphore _audioSemaphore = new(
        ConcurrencyConstants.AudioGenerations,
        ConcurrencyConstants.AudioGenerations);

    /// <summary>
    /// 音声データの生成およびエンジン制御の実行
    /// </summary>
    public async Task<TimeSpan> GenerateAudioAsync(TtsGenerationRequest request, CancellationToken cancellationToken)
    {
        // 検証
        request.EnsureValid();

        // 他の音声生成処理が実行中の場合は完了を待つ
        await _audioSemaphore.WaitAsync(
            request.ReportProgressAction,
            "他の音声生成処理完了を待機中...",
            cancellationToken: cancellationToken);

        try
        {
            // 現在の設定情報の取得
            var settings = settingsService.GetCurrentSettings();

            // プロバイダーが明示指定されていない場合、話者構成から自動判定
            if (!request.ProviderType.HasValue)
            {
                bool isDialogue = request.TextItems.Any(item => item.Speaker is Speaker.Female or Speaker.Male) == true;
                request.ProviderType = isDialogue
                    ? settings.Tts.SelectedDialogueProvider
                    : settings.Tts.SelectedMainProvider;
            }

            var provider = request.ProviderType.Value;

            // モデル名が未指定の場合は設定から取得
            request.ModelName ??= ttsEngineFactory.GetModelName(provider);

            // 音声合成エンジンの生成
            var ttsEngine = ttsEngineFactory.CreateEngine(provider);

            var speakerMap = new Dictionary<Speaker, string>();

            // 話者と対応ボイスのマッピング作成
            var distinctSpeakers = request.TextItems.Select(item => item.Speaker).Distinct();
            foreach (var speaker in distinctSpeakers)
            {
                string voiceName = ttsEngineFactory.GetVoiceName(speaker, provider);

                if (string.IsNullOrWhiteSpace(voiceName))
                {
                    throw new InvalidOperationException($"話者 '{speaker}' のボイスが設定されていません。");
                }

                speakerMap[speaker] = voiceName;
            }

            if (speakerMap.Count == 0)
            {
                throw new InvalidOperationException("ボイスマッピングの作成に失敗しました。");
            }

            request.SpeakerVoiceMap = speakerMap;

            // 音声生成の実行（外部API通信部のリトライはエンジン基底クラスで適用）
            return await ttsEngine.GenerateAudioAsync(request, cancellationToken);
        }
        finally
        {
            // 音声生成処理の完了後にセマフォを解放
            _audioSemaphore.Release();
        }
    }
}