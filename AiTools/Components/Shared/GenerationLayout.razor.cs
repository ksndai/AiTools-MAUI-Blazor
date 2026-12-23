namespace AiTools.Components.Shared;

public partial class GenerationLayout
{
    /// <summary>
    /// URL入力フィールドのラベル
    /// </summary>
    [Parameter] public string UrlInputLabel { get; set; } = "URL";

    /// <summary>
    /// URL入力フィールドのプレースホルダーテキスト
    /// </summary>
    [Parameter] public string UrlInputPlaceholder { get; set; } = "https://...";

    /// <summary>
    /// 機能情報のメタデータ
    /// </summary>
    [Parameter] public FeatureInfo? Feature { get; set; }

    /// <summary>
    /// 生成ページの状態管理オブジェクト
    /// </summary>
    [Parameter, EditorRequired] public IGenerationState State { get; set; } = default!;

    /// <summary>
    /// URL入力変更時のアクション
    /// </summary>
    [Parameter] public EventCallback<string> OnUrlChanged { get; set; }

    /// <summary>
    /// 新規ページ作成時のアクション
    /// </summary>
    [Parameter] public EventCallback OnCreateNewPage { get; set; }

    /// <summary>
    /// 履歴削除時のアクション
    /// </summary>
    [Parameter] public EventCallback OnDelete { get; set; }

    /// <summary>
    /// 個別の追加アクションUI
    /// </summary>
    [Parameter] public RenderFragment? CustomActions { get; set; }

    /// <summary>
    /// 汎用的な操作ボタンUI
    /// </summary>
    [Parameter] public RenderFragment? ActionButtons { get; set; }

    /// <summary>
    /// メインコンテンツ領域
    /// </summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// 実効処理中フラグ
    /// </summary>
    private bool IsProcessing => Logic.HasActiveWorkflow(State.HistoryId);

    /// <summary>
    /// AI設定変更時のUI再描画
    /// </summary>
    private async Task OnAiSettingsChanged()
    {
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// URL入力変更時の処理
    /// </summary>
    private async Task HandleUrlChanged(string url)
    {
        await OnUrlChanged.InvokeAsync(url);
    }

    /// <summary>
    /// クリップボードからの値取得と入力反映
    /// </summary>
    private async Task PasteFromClipboard()
    {
        await Logic.PasteFromClipboardAsync(HandleUrlChanged);
    }
}