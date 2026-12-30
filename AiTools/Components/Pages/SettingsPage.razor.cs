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

    protected override void OnInitialized()
    {
        settings = SettingsService.GetCurrentSettings();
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
                AppLog.Warning(ex, "設定の保存検証に失敗しました。");
                return;
            }

            Snackbar.Add("保存しました。", Severity.Success);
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
    private async Task HandleSettingsImported(ImportedSettingsResult importResult)
    {
        // インポートデータの反映とフォームの再生成
        settings = importResult.Settings;
        _formKey = Guid.NewGuid();
        await InvokeAsync(StateHasChanged);
    }
}