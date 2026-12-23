namespace AiTools.Services.Base;

/// <summary>
/// レイアウトコンポーネント用の基本機能を提供する基底クラス
/// </summary>
public abstract class AppLayoutComponentBase : LayoutComponentBase, IAsyncDisposable
{
    /// <summary>
    /// 共通ロジックの依存関係を注入するプロパティ
    /// </summary>
    [Inject] protected SharedComponentLogicDependencies Deps { get; set; } = default!;

    /// <summary>
    /// インスタンス用ロガー
    /// </summary>
    private ILogger? _logger;

    /// <summary>
    /// ロガーの取得
    /// </summary>
    protected ILogger Logger => _logger ??= Deps.LoggerFactory.CreateLogger(GetType());

    /// <summary>
    /// 共通ロジックの管理インスタンス
    /// </summary>
    private SharedComponentLogic? _logic;

    /// <summary>
    /// 共有ロジックインスタンスの取得
    /// </summary>
    public SharedComponentLogic Logic => _logic ??= CreateLogic();

    /// <summary>
    /// 共有ロジックの生成とコールバック設定
    /// </summary>
    private SharedComponentLogic CreateLogic()
    {
        var logic = new SharedComponentLogic(Logger, Deps);

        logic.Setup(
            onUIUpdateRequired: () => InvokeAsync(StateHasChanged),
            onWorkflowStateChanged: OnWorkflowStateChanged
        );
        return logic;
    }

    /// <summary>
    /// コンポーネント初期化および共通ロジックの開始
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        await Logic.InitializeAsync();
    }

    /// <summary>
    /// ワークフロー状態変更時のオーバーライド用メソッド
    /// </summary>
    protected virtual Task OnWorkflowStateChanged(IStateUpdateCommand command) => InvokeAsync(StateHasChanged);

    /// <summary>
    /// 共通ロジックリソースの破棄処理
    /// </summary>
    public virtual async ValueTask DisposeAsync()
    {
        if (_logic is not null)
        {
            await _logic.DisposeAsync();
        }
        GC.SuppressFinalize(this);
    }
}