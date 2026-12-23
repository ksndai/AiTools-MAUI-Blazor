namespace AiTools.Components.Shared;

/// <summary>
/// ワークフローの実行状態を表示するフローティングメッセージビュー
/// </summary>
public partial class FloatingWorkflowMessageView
{
    /// <summary>
    /// 重なり順の制御値
    /// </summary>
    private static int ZIndex => LayoutConstants.FloatingWorkflowMessageZIndex;

    /// <summary>
    /// デバッグモードの設定
    /// </summary>
    private static bool IsDebug => false;

    /// <summary>
    /// 実行中のワークフロー一覧
    /// </summary>
    private IReadOnlyDictionary<WorkflowKey, WorkflowDisplayMessage> RunningWorkflows
    {
        get
        {
            if (IsDebug)
            {
#if DEBUG
                return CreateTestData();
#endif
            }
            return WorkflowNotifier.DisplayMessages;
        }
    }

#if DEBUG
    /// <summary>
    /// デバッグ用データの生成
    /// </summary>
    private static Dictionary<WorkflowKey, WorkflowDisplayMessage> CreateTestData()
    {
        const int TestItemCount = 10;

        // 戻り値用コンテナの初期化
        var data = new Dictionary<WorkflowKey, WorkflowDisplayMessage>();

        // 指定件数分のダミーデータ生成
        for (int i = 0; i < TestItemCount; i++)
        {
            data.Add(
                new WorkflowKey(Guid.NewGuid(), TaskType.Summary, AppPage.YouTube),
                new WorkflowDisplayMessage(
                    $"「テスト動画タイトル{i + 1}」要約処理中...",
                    (WorkflowStatusItem[])[
                        new("動画情報を取得中...", 0),
                        new("字幕の解析中", 1),
                        new("AI要約を生成中...", 0),
                        new("音声合成を実行中(A)", 1),
                        new("APIリクエスト待機...", 2)
                    ]
                )
            );
        }

        return data;
    }
#endif

    /// <summary>
    /// 実行中の処理存在判定
    /// </summary>
    private bool IsProcessing => RunningWorkflows.Any();

    /// <summary>
    /// コンポーネントの初期化
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        // 基本クラスの初期化
        await base.OnInitializedAsync();

        // 状態変更通知の購読設定
        WorkflowNotifier.OnProgressChanged += OnWorkflowMsgChanged;
        FabManagerService.OnChange += OnFabManagerServiceChanged;
    }

    /// <summary>
    /// 関連ページへの遷移
    /// </summary>
    private void NavigateToPage(WorkflowKey key)
    {
        // 識別情報に基づく画面遷移の実行
        Logic.NavigateTo(key.Page, new(key.Id));
    }

    /// <summary>
    /// 進捗更新時の再描画
    /// </summary>
    private async Task OnWorkflowMsgChanged()
    {
        // UIスレッドでの更新要求
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// 管理サービス更新時の再描画
    /// </summary>
    private async Task OnFabManagerServiceChanged()
    {
        // UIスレッドでの更新要求
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// リソースの解放
    /// </summary>
    public override async ValueTask DisposeAsync()
    {
        // イベント購読の解除
        WorkflowNotifier.OnProgressChanged -= OnWorkflowMsgChanged;
        FabManagerService.OnChange -= OnFabManagerServiceChanged;

        // 基底クラスの破棄処理
        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}