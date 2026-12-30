namespace AiTools.Components.Dialogs;

/// <summary>
/// OpenRouterのモデル選択ダイアログの制御
/// </summary>
public partial class OpenRouterModelSelectDialog
{
    /// <summary>
    /// 現在使用中のモデルID
    /// </summary>
    [Parameter] public string? SelectedModel { get; set; }

    /// <summary>
    /// ベースダイアログコンポーネントへの参照
    /// </summary>
    private AppDialogBase? _base;

    /// <summary>
    /// 全モデル情報の保持用リスト
    /// </summary>
    private List<OpenRouterModelDto> _allModels = [];

    /// <summary>
    /// モデル抽出用のフィルタ設定
    /// </summary>
    private OpenRouterFilterSettings _filters = new();

    /// <summary>
    /// 非同期処理の実行状態
    /// </summary>
    private bool _isLoading = false;

    /// <summary>
    /// 条件に合致するモデル一覧
    /// </summary>
    private List<OpenRouterModelDto>? _filteredModels;

    /// <summary>
    /// コンポーネントの初期化
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        _allModels = OpenRouterModelService.GetAllDetailedModels();
        _filters = OpenRouterModelService.FilterSettings.DeepClone();

        ApplyFilter();

        // キャッシュ不在時のデータ自動取得
        if (_allModels.Count == 0)
        {
            _ = ReloadFromApiAsync();
        }
    }

    /// <summary>
    /// フィルター条件の適用
    /// </summary>
    private void ApplyFilter()
    {
        _filteredModels = OpenRouterModelService.GetFilteredModels(_filters);
    }

    /// <summary>
    /// 検索文字列変更時の処理
    /// </summary>
    private async Task OnSearchTextChanged(string newSearch)
    {
        _filters.SearchText = newSearch;
        ApplyFilter();
        await SaveFilterSettingsAsync();
    }

    /// <summary>
    /// 無料モデルトグル変更時の処理
    /// </summary>
    private async Task OnIsFreeOnlyChanged(bool newIsFreeOnly)
    {
        _filters.IsFreeOnly = newIsFreeOnly;
        ApplyFilter();
        await SaveFilterSettingsAsync();
    }

    /// <summary>
    /// フィルター設定の即時保存
    /// </summary>
    private async Task SaveFilterSettingsAsync()
    {
        await OpenRouterModelService.SaveFilterSettingsAsync(_filters);
    }

    /// <summary>
    /// API経由のモデル情報再取得
    /// </summary>
    private async Task ReloadFromApiAsync()
    {
        _isLoading = true;
        await InvokeAsync(StateHasChanged);

        try
        {
            await OpenRouterModelService.FetchModelsAsync();
            _allModels = OpenRouterModelService.GetAllDetailedModels();
            ApplyFilter();
            Snackbar.Add($"モデルリストを更新しました。({_allModels.Count}件)", Severity.Success);
        }
        catch (Exception ex)
        {
            Logic.HandleError(ex, "モデルリストの更新に失敗しました。");
        }
        finally
        {
            _isLoading = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// 表示中のモデル一覧のコピー
    /// </summary>
    private async Task CopyModelListToClipboard()
    {
        if (_filteredModels is null || _filteredModels.Count == 0)
        {
            return;
        }

        var lines = new List<string>
        {
            "| モデル名 | コンテキスト | 入力 ($/1M) | 出力 ($/1M) |",
            "| :--- | :--- | :---: | :---: |"
        };

        foreach (var m in _filteredModels)
        {
            var name = m.Name;
            var context = FormatContext(m.ContextLength);
            var promptPrice = FormatPrice(m.PromptPricePer1M);
            var completionPrice = FormatPrice(m.CompletionPricePer1M);

            lines.Add($"| {name} | {context} | {promptPrice} | {completionPrice} |");
        }

        var text = string.Join(Environment.NewLine, lines);
        await Logic.CopyToClipboardAsync(text);
    }

    /// <summary>
    /// 行選択時の確定処理
    /// </summary>
    private void OnRowClick(TableRowClickEventArgs<OpenRouterModelDto> args)
    {
        if (args?.Item is null)
        {
            return;
        }

        _base?.Success(args.Item);
    }

    /// <summary>
    /// コンテキスト長の表示形式変換
    /// </summary>
    private static string FormatContext(int? len)
    {
        if (len is null)
        {
            return "N/A";
        }
        if (len >= 1_000_000)
        {
            return $"{len / 1_000_000.0:F1}M";
        }
        if (len >= 1_000)
        {
            return $"{len / 1_000}k";
        }
        return len.Value.ToString();
    }

    /// <summary>
    /// 価格の表示形式変換
    /// </summary>
    private static string FormatPrice(decimal price)
    {
        return OpenRouterModelDto.FormatPrice(price);
    }

    /// <summary>
    /// 価格に応じた表示色の判定
    /// </summary>
    private static Color PriceColor(decimal price) => price == 0 ? Color.Warning : Color.Inherit;

    /// <summary>
    /// 指定されたモデルのOpenRouter公式詳細ページをブラウザで開く
    /// </summary>
    private async Task OpenModelWebPage(string modelId)
    {
        if (string.IsNullOrWhiteSpace(modelId))
        {
            return;
        }

        var url = $"https://openrouter.ai/models/{modelId}";
        await Logic.OpenAsync(url);
    }

    /// <summary>
    /// 指定されたモデルが現在使用中かどうかを判定
    /// </summary>
    private bool IsSelectedModel(OpenRouterModelDto? model)
    {
        return model is not null &&
               !string.IsNullOrWhiteSpace(SelectedModel) &&
               string.Equals(model.Id, SelectedModel, StringComparison.OrdinalIgnoreCase);
    }
}