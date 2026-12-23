namespace AiTools.Components.Pages;

/// <summary>
/// アプリケーション設定画面の制御
/// </summary>
public partial class SettingsPage
{
    /// <summary>
    /// 設定データモデル
    /// </summary>
    private AppSettings settings = new();

    /// <summary>
    /// 再描画用キー
    /// </summary>
    private Guid _formKey = Guid.NewGuid();

    /// <summary>
    /// 処理実行中フラグ
    /// </summary>
    private bool _isProcessing = false;

    /// <summary>
    /// 現在のページ種別の定義
    /// </summary>
    protected override AppPage Page => AppPage.Settings;

    /// <summary>
    /// 初期化時の設定読み込み処理
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        // 現在の設定情報の取得
        settings = Logic.Settings;
    }

    /// <summary>
    /// フローティングアクションボタンの構成
    /// </summary>
    protected override void ConfigureFabs()
    {
        base.ConfigureFabs();

        // 保存ボタンの有効化
        ShowFab(FabType.Save, SaveSettings, enabled: !_isProcessing);
    }

    /// <summary>
    /// 入力された設定情報の保存処理
    /// </summary>
    private async Task SaveSettings()
    {
        try
        {
            _isProcessing = true;
            await InvokeAsync(StateHasChanged);

            try
            {
                // 設定値の永続化
                await SettingsService.UpdateAndSaveSettingsAsync(settings);
            }
            catch (Exception ex)
            {
                // 検証失敗時の通知
                Snackbar.Add(ex.Message, Severity.Warning, (options) =>
                {
                    // 表示期間の延長
                    options.VisibleStateDuration = 6000;
                });
                Logger.LogWarning(ex, "設定の保存検証に失敗しました。");
                return;
            }

            // 外部プレーヤー使用時のUI調整
            if (settings.Playback.SelectedAudioPlayer == AudioPlayerType.External)
            {
                // 再生コントロールの非表示化と停止処理
                await FabManagerService.SetPlayerVisibleAsync(false);
                await PlaybackCleanupService.StopAsync();
            }

            // 保存完了後の状態更新と画面遷移
            Snackbar.Add("保存しました。", Severity.Success);
            AppInitializationService.InitializationException = null;
            await Logic.GoBack();
        }
        catch (Exception ex)
        {
            // 予期せぬエラーのハンドリング
            Logic.HandleError(ex, "保存失敗");
        }
        finally
        {
            _isProcessing = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// 処理状態変更時のイベント通知
    /// </summary>
    private async Task OnIsProcessingChanged(bool isProcessing)
    {
        // 処理フラグの更新とUIの再描画
        _isProcessing = isProcessing;
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// 設定インポート完了時の反映処理
    /// </summary>
    private async Task HandleSettingsImported(AppSettings newSettings)
    {
        // インポートデータの反映とフォームの再生成
        settings = newSettings;
        _formKey = Guid.NewGuid();
        await InvokeAsync(StateHasChanged);
    }
}