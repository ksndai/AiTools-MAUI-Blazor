namespace AiTools.Services;

/// <summary>
/// フローティングアクションボタンの種類
/// </summary>
public enum FabType
{
    /// <summary>
    /// 戻る操作用ボタン
    /// </summary>
    Back,

    /// <summary>
    /// 画面更新操作用ボタン
    /// </summary>
    Refresh,

    /// <summary>
    /// 保存操作用ボタン
    /// </summary>
    Save,

    /// <summary>
    /// 実行操作用ボタン
    /// </summary>
    Execute,
}

/// <summary>
/// FABの表示定義
/// </summary>
public record FabDefinition(EventCallback OnClick, bool Enabled = true);

/// <summary>
/// フローティングUI要素の表示状態管理インターフェース
/// </summary>
public interface IFabManagerService
{
    /// <summary>
    /// 音声再生UIの表示状態
    /// </summary>
    bool IsPlayerVisible { get; }

    /// <summary>
    /// 音声再生UIの表示状態設定
    /// </summary>
    Task SetPlayerVisibleAsync(bool isVisible);

    /// <summary>
    /// ワークフロー通知の最小化状態
    /// </summary>
    bool IsWorkflowMessageMinimized { get; }

    /// <summary>
    /// ワークフロー通知の最小化状態設定
    /// </summary>
    Task SetWorkflowMessageMinimizedAsync(bool isMinimized);

    /// <summary>
    /// 音声再生UIの表示状態切り替え
    /// </summary>
    Task ChangePlayerVisibleAsync();

    /// <summary>
    /// ワークフロー通知の最小化状態切り替え
    /// </summary>
    Task ChangeWorkflowMessageMinimizedAsync();

    /// <summary>
    /// 画面下部余白の計算値
    /// </summary>
    int BottomContentSpacerHeight { get; }

    /// <summary>
    /// ボタンの垂直配置座標
    /// </summary>
    int BottomPosition { get; }

    /// <summary>
    /// 表示更新時の通知イベント
    /// </summary>
    event Func<Task>? OnChange;

    /// <summary>
    /// ボタンの表示有効化
    /// </summary>
    Task Show(FabType type, EventCallback onClick, bool enabled = true);

    /// <summary>
    /// ボタンの非表示設定
    /// </summary>
    Task Hide(FabType type);

    /// <summary>
    /// 全ボタンの非表示設定
    /// </summary>
    Task HideAll();

    /// <summary>
    /// 表示中のボタン情報取得
    /// </summary>
    IReadOnlyDictionary<FabType, FabDefinition> GetVisibleFabs();
}

/// <summary>
/// フローティングUI要素の表示制御の実装クラス
/// </summary>
public class FabManagerService : IFabManagerService
{
    /// <summary>
    /// システム設定サービス
    /// </summary>
    private readonly ISettingsService _settingsService;

    /// <summary>
    /// 現在のアプリケーション設定
    /// </summary>
    private AppSettings Settings => _settingsService.GetCurrentSettings();

    /// <summary>
    /// 音声再生UIの表示状態
    /// </summary>
    private bool _isPlayerVisible = false;

    /// <summary>
    /// ワークフロー通知の最小化状態
    /// </summary>
    private bool _isWorkflowMessageMinimized;

    /// <summary>
    /// 表示対象ボタンの管理用辞書
    /// </summary>
    private readonly Dictionary<FabType, FabDefinition> _visibleFabs = [];

    /// <summary>
    /// ボタン表示有無の判定
    /// </summary>
    private bool AnyFabVisible => _visibleFabs.Count > 0;

    /// <summary>
    /// インスタンスの初期化と初期設定の読み込み
    /// </summary>
    public FabManagerService(ISettingsService settingsService)
    {
        // 依存サービスの保持
        _settingsService = settingsService;

        // 設定値に基づく初期状態の同期
        _isWorkflowMessageMinimized = Settings.Ui.IsWorkflowMessageMinimized;
    }

    /// <summary>
    /// 音声再生UIの表示状態取得
    /// </summary>
    public bool IsPlayerVisible => _isPlayerVisible;

    /// <summary>
    /// 音声再生UIの表示状態変更
    /// </summary>
    public async Task SetPlayerVisibleAsync(bool isVisible)
    {
        // 状態変更時の通知処理
        if (_isPlayerVisible != isVisible)
        {
            _isPlayerVisible = isVisible;
            await OnChange.InvokeEventSafelyAsync();
        }
    }

    /// <summary>
    /// 音声再生UIの表示状態反転
    /// </summary>
    public async Task ChangePlayerVisibleAsync()
    {
        await SetPlayerVisibleAsync(!IsPlayerVisible);
    }

    /// <summary>
    /// ワークフロー通知の最小化状態取得
    /// </summary>
    public bool IsWorkflowMessageMinimized => _isWorkflowMessageMinimized;

    /// <summary>
    /// ワークフロー通知の最小化状態変更
    /// </summary>
    public async Task SetWorkflowMessageMinimizedAsync(bool isMinimized)
    {
        // 状態変更時の通知処理
        if (_isWorkflowMessageMinimized != isMinimized)
        {
            _isWorkflowMessageMinimized = isMinimized;
            await OnChange.InvokeEventSafelyAsync();
        }
    }

    /// <summary>
    /// ワークフロー通知の最小化状態反転
    /// </summary>
    public async Task ChangeWorkflowMessageMinimizedAsync()
    {
        await SetWorkflowMessageMinimizedAsync(!IsWorkflowMessageMinimized);
    }

    /// <summary>
    /// コンテンツ配置用スペーサーの高さ計算
    /// </summary>
    public int BottomContentSpacerHeight
    {
        get
        {
            // 表示要素不在時の空き領域なし
            if (!IsPlayerVisible && !AnyFabVisible)
            {
                return 0;
            }

            // 安全領域を基準とした高さ算出
            int height = LayoutConstants.BottomSafeAreaHeight;

            // プレイヤー表示領域の加算
            if (IsPlayerVisible)
            {
                height += LayoutConstants.FloatingAudioPlayerHeight;
            }

            // 操作ボタン表示領域の加算
            if (AnyFabVisible)
            {
                height += LayoutConstants.FloatingActionButtonHeight + LayoutConstants.FloatingActionButtonMargin;
            }

            return height;
        }
    }

    /// <summary>
    /// ボタンの垂直表示位置の計算
    /// </summary>
    public int BottomPosition => IsPlayerVisible
        ? LayoutConstants.FloatingAudioPlayerHeight + LayoutConstants.BottomSafeAreaHeight
        : LayoutConstants.BottomSafeAreaHeight;

    /// <summary>
    /// 状態変更通知イベント
    /// </summary>
    public event Func<Task>? OnChange;

    /// <summary>
    /// 特定種類のボタンの表示登録
    /// </summary>
    public async Task Show(FabType type, EventCallback onClick, bool enabled = true)
    {
        // 管理対象への追加と変更通知
        _visibleFabs[type] = new FabDefinition(onClick, enabled);
        await OnChange.InvokeEventSafelyAsync();
    }

    /// <summary>
    /// 特定種類のボタンの非表示化
    /// </summary>
    public async Task Hide(FabType type)
    {
        // 管理対象からの削除と変更通知
        if (_visibleFabs.Remove(type))
        {
            await OnChange.InvokeEventSafelyAsync();
        }
    }

    /// <summary>
    /// 全てのボタンの非表示化
    /// </summary>
    public async Task HideAll()
    {
        // 一括削除と変更通知
        if (_visibleFabs.Count > 0)
        {
            _visibleFabs.Clear();
            await OnChange.InvokeEventSafelyAsync();
        }
    }

    /// <summary>
    /// 現在表示中のボタン一覧の取得
    /// </summary>
    public IReadOnlyDictionary<FabType, FabDefinition> GetVisibleFabs() => _visibleFabs;
}