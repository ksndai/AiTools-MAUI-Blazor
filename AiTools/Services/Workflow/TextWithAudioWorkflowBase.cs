namespace AiTools.Services.Workflow;

/// <summary>
/// テキスト生成または外部取り込み後の音声自動生成処理の共通基盤を提供する基底ワークフロー。
/// </summary>
public abstract class TextWithAudioWorkflowBase(
    ISettingsService settingsService,
    INetworkConditionService networkService,
    IWorkflowArgs args)
    : TypedWorkflowBase<IGenerationState>(args)
{
    /// <summary>
    /// 設定およびネットワーク条件を満たしている場合に音声生成ワークフローを実行します。
    /// </summary>
    protected async Task TryExecuteAutoAudioAsync(
        TaskType targetTaskType,
        CancellationToken cancellationToken)
    {
        var state = GetLatestState();

        // 設定確認
        var shouldGenerateAudio = settingsService.GetCurrentSettings().Generation.AutoGenerateAudio;
        if (shouldGenerateAudio)
        {
            // ネットワーク条件の確認
            if (!networkService.IsConditionMetForAutoAudioGeneration())
            {
                return;
            }

            // キャンセルチェック
            cancellationToken.ThrowIfCancellationRequested();

            // 音声生成用パラメータの取得
            var audioArgs = state.GetAudioArgs(targetTaskType);

            // 対象のテキストが空でない場合のみ実行
            if (audioArgs.TextItems.Count > 0)
            {
                // 音声生成ワークフローの実行
                await ExecuteChildWorkflowAsync<AudioWorkflow>(audioArgs);
            }
        }
    }
}