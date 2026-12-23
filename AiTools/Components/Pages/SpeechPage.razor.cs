namespace AiTools.Components.Pages;

/// <summary>
/// 音声合成ページのUI制御および状態管理クラス
/// </summary>
public partial class SpeechPage
{
    private const string Placeholder = """
        ■ 対話モード使用方法
        [話者: テキスト]の形式で入力してください。話者が変わる際には改行を入れてください。
        2人まで対応しています。最初の話者に女性、2番目の話者に男性のボイスが使用されます。

        例:
        SpeakerA: こんにちは。
        SpeakerB: こんばんは。
        """;

    /// <summary>
    /// アプリケーション内でのページ定義の参照
    /// </summary>
    protected override AppPage Page => AppPage.Speech;

    /// <summary>
    /// 画面の表示状態管理
    /// </summary>
    private SpeechPageState state = new();

    /// <summary>
    /// 音声キャッシュID
    /// </summary>
    private Guid? AudioId => state.GetAudioId();

    /// <summary>
    /// 処理実行中フラグの判定
    /// </summary>
    private bool IsProcessing =>
        WorkflowManagerService.IsWorkflowRunning(new WorkflowKey(state.Id, TaskType.SpeechAudio, Page));

    /// <summary>
    /// パラメータ設定時の初期化処理
    /// </summary>
    protected override async Task OnPageParametersSetAsync()
    {
        await base.OnPageParametersSetAsync();

        if (Id.HasValue)
        {
            var runningState = WorkflowStateService.Get<SpeechPageState>(Id.Value);
            if (runningState is not null)
            {
                state = runningState;
            }
            else
            {
                var history = await HistoryService.GetHistoryByIdAsync(Id.Value);
                if (history is not null && history.Page == AppPage.Speech)
                {
                    state = SpeechPageStateExtensions.CreateFromHistory(history);
                }
            }
        }
        else
        {
            CreateNewSpeech();
            return;
        }

        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// 新規の音声入力・作成画面を開く
    /// </summary>
    private void CreateNewSpeech()
    {
        state = new SpeechPageState();
        Logic.NavigateTo(AppPage.Speech, new(state.Id, ReplaceHistory: true));
    }

    /// <summary>
    /// 現在の履歴削除完了時の画面遷移処理
    /// </summary>
    private void OnCurrentDeletedAsync()
    {
        CreateNewSpeech();
    }

    /// <summary>
    /// テキスト変更時の状態更新および音声キャッシュクリア処理
    /// </summary>
    private async Task OnSpeechTextChanged(string newText)
    {
        state.SpeechText = newText;
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// 音声認識結果の反映
    /// </summary>
    private async Task HandleRecognizedText(string text)
    {
        await OnSpeechTextChanged(text);
    }

    /// <summary>
    /// クリップボードからのデータ取得
    /// </summary>
    private async Task PasteFromClipboard()
    {
        await Logic.PasteFromClipboardAsync(OnSpeechTextChanged);
    }

    /// <summary>
    /// テキストクリア
    /// </summary>
    private async Task ClearTextAsync()
    {
        await OnSpeechTextChanged(string.Empty);
    }

    /// <summary>
    /// 音声ファイルのローカル保存
    /// </summary>
    private async Task DownloadAudioAsync()
    {
        var id = state.GetAudioId();
        if (id is null)
        {
            return;
        }
        await Logic.DownloadAudioAsync(id.Value, state.GetDisplayName());
    }

    /// <summary>
    /// 外部ワークフローからの状態更新通知の適用
    /// </summary>
    protected override async Task OnWorkflowStateChanged(IStateUpdateCommand c)
    {
        if (c.Key.Id == state.Id)
        {
            await c.TryApply(state);
            await InvokeAsync(StateHasChanged);
        }
    }
}