namespace AiTools.Components.Shared;

/// <summary>
/// CodeMirror 6 による仮想スクロール対応シンタックスハイライトコンポーネント
/// </summary>
public partial class CodeHighlightView
{
    /// <summary>
    /// 表示するコンテンツ
    /// </summary>
    [Parameter] public string? Content { get; set; }

    /// <summary>
    /// プログラミング言語
    /// </summary>
    [Parameter] public string Language { get; set; } = "none";

    /// <summary>
    /// 表示オプション
    /// </summary>
    [Parameter] public TextDisplayOptions DisplayOptions { get; set; } = TextDisplayOptions.Default;

    /// <summary>
    /// 追加のCSSクラス
    /// </summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>
    /// 追加のインラインスタイル
    /// </summary>
    [Parameter] public string? Style { get; set; }

    /// <summary>
    /// エディターのコンテナ要素参照
    /// </summary>
    private ElementReference _editorContainer;

    /// <summary>
    /// JavaScriptモジュールの参照
    /// </summary>
    private IJSObjectReference? _cmModule;

    /// <summary>
    /// エディタービューの参照
    /// </summary>
    private IJSObjectReference? _editorView;

    /// <summary>
    /// 最後に描画されたコンテンツ
    /// </summary>
    private string? _lastRenderedContent;

    /// <summary>
    /// 最後に描画された言語
    /// </summary>
    private string? _lastRenderedLanguage;

    /// <summary>
    /// ロード状態の管理
    /// </summary>
    private bool _isLoading = true;

    /// <summary>
    /// 破棄済みフラグ
    /// </summary>
    private bool _isDisposed;

    /// <summary>
    /// 初期化・更新処理の実行中タスク
    /// </summary>
    private Task? _syncTask;

    /// <summary>
    /// 実行中に再描画が発生した際の再同期予約フラグ
    /// </summary>
    private bool _hasPendingSync;

    /// <summary>
    /// 最後に描画された表示オプション
    /// </summary>
    private TextDisplayOptions _lastRenderedDisplayOptions = TextDisplayOptions.Default;

    /// <summary>
    /// コンテナのCSSクラス群
    /// </summary>
    private string ContainerClasses
    {
        get
        {
            var classes = new List<string> { "h-100", "w-100", "position-relative", "overflow-hidden" };
            if (!string.IsNullOrWhiteSpace(Class))
            {
                classes.Add(Class);
            }
            return string.Join(" ", classes);
        }
    }

    /// <summary>
    /// レンダリング完了後の非同期処理
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (_isDisposed)
        {
            return;
        }

        if (_syncTask is not null)
        {
            _hasPendingSync = true;
            return;
        }

        var syncTask = RunSyncLoopAsync();
        _syncTask = syncTask;
        try
        {
            await syncTask;
        }
        finally
        {
            _syncTask = null;
        }
    }

    /// <summary>
    /// 予約された同期処理がなくなるまで直列実行
    /// </summary>
    private async Task RunSyncLoopAsync()
    {
        while (true)
        {
            _hasPendingSync = false;
            await SyncEditorAsync();

            if (!_hasPendingSync || _isDisposed)
            {
                break;
            }
        }
    }

    /// <summary>
    /// JSモジュール読み込みおよびエディタの初期化・更新処理
    /// </summary>
    private async Task SyncEditorAsync()
    {
        try
        {
            // JSモジュールの遅延読み込み
            _cmModule ??= await JSRuntime.InvokeAsync<IJSObjectReference>("import", "./js/codeMirrorHelper.js");

            if (_isDisposed)
            {
                return;
            }

            var currentContent = Content ?? string.Empty;

            // エディタ未作成時は初期化
            if (_editorView is null)
            {
                _editorView = await _cmModule.InvokeAsync<IJSObjectReference>(
                    "createEditor",
                    _editorContainer,
                    currentContent,
                    Language,
                    DisplayOptions.ShowLineNumbers,
                    DisplayOptions.IsWrap);

                if (_isDisposed)
                {
                    return;
                }

                _lastRenderedContent = currentContent;
                _lastRenderedLanguage = Language;
                _lastRenderedDisplayOptions = DisplayOptions;

                if (DisplayOptions.AutoScrollToBottom)
                {
                    await ScrollToBottomAsync();
                }
            }
            else
            {
                // 初期化完了後、または初期化中にコンテンツ・設定が更新された場合の差分反映
                bool hasChanged = currentContent != (_lastRenderedContent ?? string.Empty) ||
                                  Language != _lastRenderedLanguage ||
                                  DisplayOptions != _lastRenderedDisplayOptions;

                if (hasChanged)
                {
                    _lastRenderedContent = currentContent;
                    _lastRenderedLanguage = Language;
                    _lastRenderedDisplayOptions = DisplayOptions;

                    _isLoading = true;
                    await InvokeAsync(StateHasChanged);

                    await _cmModule.InvokeVoidAsync(
                        "updateEditor",
                        _editorView,
                        currentContent,
                        Language,
                        DisplayOptions.ShowLineNumbers,
                        DisplayOptions.IsWrap);

                    if (DisplayOptions.AutoScrollToBottom)
                    {
                        await ScrollToBottomAsync();
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "CodeMirror の初期化または更新に失敗しました。");
        }
        finally
        {
            if (!_isDisposed && _isLoading)
            {
                _isLoading = false;
                await InvokeAsync(StateHasChanged);
            }
        }
    }

    /// <summary>
    /// 最下部へのスクロール処理
    /// </summary>
    public async Task ScrollToBottomAsync()
    {
        // エディター参照の存在確認
        if (_cmModule is not null && _editorView is not null)
        {
            try
            {
                await _cmModule.InvokeVoidAsync("scrollToBottom", _editorView);
            }
            catch (Exception ex)
            {
                Logger.LogDebug(ex, "CodeMirror の最下部スクロールに失敗しました。");
            }
        }
    }

    /// <summary>
    /// リソースの非同期解放処理
    /// </summary>
    public override async ValueTask DisposeAsync()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;

        if (_syncTask is { } syncTask)
        {
            await syncTask;
        }

        // モジュール参照の存在確認
        if (_cmModule is not null)
        {
            try
            {
                // エディタービューの存在確認
                if (_editorView is not null)
                {
                    await _cmModule.InvokeVoidAsync("destroyEditor", _editorView);
                    await _editorView.DisposeAsync();
                }
                await _cmModule.DisposeAsync();
            }
            catch (Exception ex)
            {
                Logger.LogDebug(ex, "CodeMirror の破棄中にエラーが発生しました。");
            }
        }

        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}