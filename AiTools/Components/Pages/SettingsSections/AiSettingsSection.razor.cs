namespace AiTools.Components.Pages.SettingsSections;

/// <summary>
/// AI関連設定セクションの制御
/// </summary>
public partial class AiSettingsSection
{
    /// <summary>
    /// アプリケーション設定データ
    /// </summary>
    [Parameter, EditorRequired]
    public AppSettings Settings { get; set; } = default!;

    /// <summary>
    /// Geminiテキストモデル一覧の取得
    /// </summary>
    private IReadOnlyList<AiModelInfo> GeminiTextModels => GeminiModelService.GetTextGenerationModels();

    /// <summary>
    /// Gemini音声文字起こしモデル一覧の取得
    /// </summary>
    private IReadOnlyList<AiModelInfo> GeminiSttModels => GeminiModelService.GetSttModels();

    /// <summary>
    /// モデル取得処理の実行状態
    /// </summary>
    private bool _isLoadingTextModels = false;

    /// <summary>
    /// 非同期処理のキャンセル管理
    /// </summary>
    private CancellationTokenSource _modelsCts = new();

    /// <summary>
    /// 非同期処理のキャンセル実行
    /// </summary>
    private void CancelGetModels()
    {
        // 現在の処理の中断とトークンの再生成
        _modelsCts.Cancel();
        _modelsCts.Dispose();
        _modelsCts = new CancellationTokenSource();
    }

    /// <summary>
    /// Geminiモデル一覧の非同期取得
    /// </summary>
    private async Task GetGeminiModelsAsync()
    {
        // 必須入力項目の確認
        string currentApiKey = Settings.Ai.GeminiApiKey;
        if (string.IsNullOrEmpty(currentApiKey))
        {
            return;
        }

        try
        {
            // 処理開始状態への遷移
            _isLoadingTextModels = true;
            await InvokeAsync(StateHasChanged);

            // 外部サービスからのモデル情報取得
            await GeminiModelService.FetchModelsAsync(currentApiKey, _modelsCts.Token);
            Snackbar.Add("モデルリストを更新しました。", Severity.Success);

            // モデルの有効性チェックと整合性確保
            var clearedModels = SettingsIntegrityService.ValidateAndClearGeminiModels(Settings);
            foreach (var label in clearedModels)
            {
                Snackbar.Add($"選択中の{label}が使用できなくなりました。", Severity.Warning);
            }
        }
        catch (OperationCanceledException)
        {
            // キャンセル操作時の通知
            Snackbar.Add("キャンセルされました。", Severity.Info);
        }
        catch (Exception ex)
        {
            // 例外発生時のハンドリング
            Logic.HandleError(ex, "モデル一覧取得エラー");
        }
        finally
        {
            // 処理終了状態への復帰
            _isLoadingTextModels = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// OpenRouterアカウント情報の確認
    /// </summary>
    private async Task CheckOpenRouterInfo()
    {
        // 必須入力項目の確認
        if (string.IsNullOrEmpty(Settings.Ai.OpenRouterApiKey))
        {
            return;
        }

        try
        {
            // アカウント情報の取得とダイアログ表示
            var info = await OpenRouterService.GetKeyInfoAsync(Settings.Ai.OpenRouterApiKey);
            var parameters = new DialogParameters<OpenRouterInfoDialog> { { x => x.Data, info } };
            await DialogService.ShowAsync<OpenRouterInfoDialog>("OpenRouter アカウント情報", parameters);
        }
        catch (Exception ex)
        {
            // 取得失敗時のエラー処理
            Logic.HandleError(ex, "情報取得失敗。APIキーを確認してください。");
        }
    }

    /// <summary>
    /// AIプロバイダー変更時の処理
    /// </summary>
    private void OnProviderChanged(AiProviderType newProvider)
    {
        Settings.Ai.SelectedProvider = newProvider;

        // プロバイダーに適した方法に調整
        Settings.YouTube.InputMethod = YouTubeValidator.GetValidInputMethod(
                    Settings.YouTube.InputMethod,
                    newProvider);
    }

    public override async ValueTask DisposeAsync()
    {
        _modelsCts.Cancel();
        _modelsCts.Dispose();
        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}