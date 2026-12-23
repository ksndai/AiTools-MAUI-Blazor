namespace AiTools.Components.Shared;

/// <summary>
/// アプリケーションエラーおよび例外表示コンポーネント
/// </summary>
public partial class ErrorSection
{
    /// <summary>
    /// 捕捉された例外情報
    /// </summary>
    [Parameter, EditorRequired]
    public Exception? Exception { get; set; }

    /// <summary>
    /// エラータイトル
    /// </summary>
    [Parameter]
    public string Title { get; set; } = "エラーが発生しました。";

    /// <summary>
    /// エラー境界のコンテキスト（任意）
    /// </summary>
    [Parameter]
    public ErrorBoundary? ErrorBoundary { get; set; }

    /// <summary>
    /// 追加のアクションボタン領域
    /// </summary>
    [Parameter]
    public RenderFragment? Actions { get; set; }

    /// <summary>
    /// 設定画面への遷移ボタンを表示するかどうか
    /// </summary>
    [Parameter]
    public bool ShowSettingsButton { get; set; } = true;

    /// <summary>
    /// データベース再作成ボタンを表示するかどうか
    /// </summary>
    [Parameter]
    public bool ShowRecreateDatabaseButton { get; set; } = true;

    /// <summary>
    /// コピーボタンを表示するかどうか
    /// </summary>
    [Parameter]
    public bool ShowCopyButton { get; set; } = true;

    /// <summary>
    /// 設定機能の情報
    /// </summary>
    private FeatureInfo? SettingFeatureInfo => Deps.FeatureService.GetFeatureInfo(AppPage.Settings);

    /// <summary>
    /// 現在設定画面に滞在中かどうか
    /// </summary>
    private bool IsOnSettingsPage => Deps.NavigationService.IsOnPage(AppPage.Settings);

    /// <summary>
    /// デバッグ詳細表示用オプション
    /// </summary>
    private static readonly TextDisplayOptions _detailDisplayOptions = new()
    {
        ShowCopyButton = true,
        ShowLineNumbers = false,
        IsWrap = true,
        AutoScrollToBottom = false
    };

    /// <summary>
    /// 表示対象の実効メッセージ
    /// </summary>
    private string EffectiveMessage => Exception?.Message ?? "予期せぬエラーが発生しました。";

    /// <summary>
    /// 表示対象の実効詳細情報
    /// </summary>
    private string? EffectiveDetail => Exception?.ToString();

    /// <summary>
    /// クリップボードコピー用の全エラー文字列
    /// </summary>
    private string FullErrorText
    {
        get
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(Title))
            {
                sb.AppendLine($"[{Title}]");
            }
            if (!string.IsNullOrWhiteSpace(EffectiveMessage))
            {
                sb.AppendLine(EffectiveMessage);
            }
            if (!string.IsNullOrWhiteSpace(EffectiveDetail))
            {
                sb.AppendLine();
                sb.AppendLine("--- 詳細 ---");
                sb.AppendLine(EffectiveDetail);
            }
            return sb.ToString().Trim();
        }
    }

    /// <summary>
    /// 初期化時にFABをリセットする
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        // エラー発生時はすべてのFABを非表示にしてUIをクリーンな状態にする
        await FabManagerService.HideAll();
    }

    /// <summary>
    /// 設定画面へ遷移する
    /// </summary>
    private void GoToSettings()
    {
        Logic.NavigateTo(AppPage.Settings);
    }

    /// <summary>
    /// エラー境界のリセットと再試行の実行
    /// </summary>
    private async Task ResetErrorBoundary()
    {
        // メインページに遷移してアプリの状態を初期化する
        AppNavigationService.NavigateTo(AppPage.Main);

        // エラー境界をリセットして再試行可能な状態にする
        ErrorBoundary?.Recover();
    }

    /// <summary>
    /// 例外およびエラー情報のクリップボード転送
    /// </summary>
    private async Task CopyErrorToClipboard()
    {
        if (!string.IsNullOrWhiteSpace(FullErrorText))
        {
            await Logic.CopyToClipboardAsync(FullErrorText);
        }
    }
}