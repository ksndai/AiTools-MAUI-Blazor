namespace AiTools.Components.Pages.SettingsSections;

/// <summary>
/// 音声再生および音声合成機能における設定画面セクションの制御処理
/// </summary>
public partial class AudioPlaybackSettingsSection
{
    /// <summary>
    /// アプリケーション設定情報
    /// </summary>
    [Parameter, EditorRequired]
    public AppSettings Settings { get; set; } = default!;

    /// <summary>
    /// 音声合成対応のGeminiモデル一覧
    /// </summary>
    private IReadOnlyList<AiModelInfo> GeminiTtsModels => GeminiModelService.GetTtsModels();

    /// <summary>
    /// 再生速度設定を初期値にリセット
    /// </summary>
    private async Task ResetContentTasksAsync()
    {
        if (!await DialogService.ShowConfirmAsync(
            "再生速度設定のリセット",
            "再生速度設定を初期値に戻しますか？",
            submitText: "リセット"))
        {
            return;
        }

        Settings.ContentTasks = AppSettings.CreateDefaultContentTasks();
        await InvokeAsync(StateHasChanged);

        Snackbar.Add("再生速度設定をリセットしました。\n保存するまで変更は確定されません。", Severity.Info);
    }
}