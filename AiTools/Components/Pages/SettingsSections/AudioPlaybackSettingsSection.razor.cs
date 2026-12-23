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
    /// 連続再生順序定義の上位移動処理
    /// </summary>
    private async Task MoveOrderUp(int index)
    {
        // 先頭要素チェックおよび直前要素との位置入れ替え
        if (index <= 0)
        {
            return;
        }
        await SwapOrderItems(index, index - 1);
    }

    /// <summary>
    /// 連続再生順序定義の下位移動処理
    /// </summary>
    private async Task MoveOrderDown(int index)
    {
        // 末尾要素チェックおよび直後要素との位置入れ替え
        if (index >= Settings.ContentTasks.Count - 1)
        {
            return;
        }
        await SwapOrderItems(index, index + 1);
    }

    /// <summary>
    /// 連続再生順序定義における特定インデックス要素同士の入れ替え処理
    /// </summary>
    private async Task SwapOrderItems(int indexA, int indexB)
    {
        // 再生順序リスト内の要素入れ替えと画面表示更新
        var list = Settings.ContentTasks;
        (list[indexA], list[indexB]) = (list[indexB], list[indexA]);
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// 連続再生順序および再生速度設定を初期値にリセット
    /// </summary>
    private async Task ResetContentTasksAsync()
    {
        if (!await DialogService.ShowConfirmAsync(
            "再生設定のリセット",
            "再生設定を初期値に戻しますか？",
            submitText: "リセット"))
        {
            return;
        }

        Settings.ContentTasks = AppSettings.CreateDefaultContentTasks();
        await InvokeAsync(StateHasChanged);

        Snackbar.Add("再生設定をリセットしました。\n保存するまで変更は確定されません。", Severity.Info);
    }
}