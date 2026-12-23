namespace AiTools.Components.Shared;

/// <summary>
/// 履歴選択メニュー付きのテキスト入力コンポーネント
/// </summary>
public partial class HistoryTextField
{
    /// <summary>
    /// 現在入力中の値
    /// </summary>
    [Parameter] public string Value { get; set; } = "";

    /// <summary>
    /// 値変更時のイベントコールバック
    /// </summary>
    [Parameter] public EventCallback<string> ValueChanged { get; set; }

    /// <summary>
    /// 表示ラベル
    /// </summary>
    [Parameter] public string Label { get; set; } = "";

    /// <summary>
    /// プレースホルダー
    /// </summary>
    [Parameter] public string? Placeholder { get; set; }

    /// <summary>
    /// ヘルプテキスト
    /// </summary>
    [Parameter] public string? HelperText { get; set; }

    /// <summary>
    /// 履歴保存用のストレージキー
    /// </summary>
    [Parameter, EditorRequired] public string HistoryKey { get; set; } = "";

    /// <summary>
    /// 非活性状態
    /// </summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>
    /// クリアボタン表示
    /// </summary>
    [Parameter] public bool Clearable { get; set; } = true;

    /// <summary>
    /// エンターキー押下時のイベント
    /// </summary>
    [Parameter] public EventCallback OnEnter { get; set; }

    /// <summary>
    /// 装飾アイコンの識別子
    /// </summary>
    [Parameter] public string? AdornmentIcon { get; set; } = null;

    /// <summary>
    /// 履歴アイテム選択時の追加処理用イベント
    /// </summary>
    [Parameter] public EventCallback<HistoryItem> OnSelected { get; set; }

    /// <summary>
    /// アプリ追加ボタンのレンダリングフラグメント
    /// </summary>
    [Parameter] public RenderFragment? AddAppIconButton { get; set; }

    /// <summary>
    /// 履歴アイテムのリスト
    /// </summary>
    private List<HistoryItem> _historyList = [];

    /// <summary>
    /// コンポーネントの初期化処理
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        // 履歴データの読み込み
        await LoadHistoryAsync();
    }

    /// <summary>
    /// ストレージからの履歴読み込み処理
    /// </summary>
    private async Task LoadHistoryAsync()
    {
        // ストレージキーの存在確認
        if (string.IsNullOrEmpty(HistoryKey))
        {
            return;
        }

        try
        {
            // 履歴リストの取得
            _historyList = await StorageService.LoadAsync<List<HistoryItem>>(HistoryKey) ?? [];
        }
        catch (Exception ex)
        {
            // エラー時の初期化とログ出力
            _historyList = [];
            Logger.LogWarning(ex, "入力履歴の読み込みに失敗しました。Key: {Key}", HistoryKey);
        }
    }

    /// <summary>
    /// 履歴への新規アイテム追加または最前面への更新処理
    /// </summary>
    public async Task AddHistoryAsync(string value, string displayName)
    {
        try
        {
            // 履歴データの保存と状態更新
            await StorageService.AddHistoryItemAsync(HistoryKey, value, displayName);
            await InvokeAsync(StateHasChanged);
        }
        catch (Exception ex)
        {
            // エラー時のログ出力
            Logger.LogWarning(ex, "入力履歴の保存に失敗しました。Key: {Key}", HistoryKey);
        }
    }

    /// <summary>
    /// 値変更時の更新処理
    /// </summary>
    private async Task OnValueChanged(string newValue)
    {
        // 内部状態の更新と変更イベントの通知
        Value = newValue;
        await ValueChanged.InvokeAsync(newValue);
    }

    /// <summary>
    /// 履歴からのアイテム選択処理
    /// </summary>
    private async Task SelectFromHistory(HistoryItem item)
    {
        // 選択された値の反映とイベント通知
        Value = item.Value;
        await ValueChanged.InvokeAsync(item.Value);

        // 選択時追加イベントの実行
        if (OnSelected.HasDelegate)
        {
            await OnSelected.InvokeAsync(item);
        }
    }

    /// <summary>
    /// 履歴削除の確認ダイアログ表示処理
    /// </summary>
    private async Task ConfirmAndClearHistory()
    {
        // ダイアログ結果に応じた履歴削除処理の実行
        if (await DialogService.ShowConfirmAsync(
            "削除の確認",
            "保存されているすべての履歴を削除しますか？",
            submitText: "削除",
            submitColor: Color.Error,
            detailText: "この操作は元に戻せません。"))
        {
            await ClearHistoryAsync();
        }
    }

    /// <summary>
    /// 履歴の一括削除処理
    /// </summary>
    private async Task ClearHistoryAsync()
    {
        // メモリおよびストレージからの履歴削除
        _historyList.Clear();
        await StorageService.ClearAsync(HistoryKey);
        await InvokeAsync(StateHasChanged);

        // 削除完了の通知
        Snackbar.Add("履歴を削除しました。", Severity.Info);
    }

    /// <summary>
    /// クリップボードからの貼り付け処理
    /// </summary>
    private async Task PasteFromClipboard()
    {
        // クリップボードデータの取得と反映
        await Logic.PasteFromClipboardAsync(async text => await OnValueChanged(text.Trim()));
    }

    /// <summary>
    /// 履歴アイテムの表示用文字列整形処理
    /// </summary>
    private static string FormatDisplay(HistoryItem item)
    {
        // 表示名の存在確認
        if (string.IsNullOrWhiteSpace(item.DisplayName))
        {
            return item.Value;
        }

        // 整形された文字列の返却
        return $"{item.Value} - {item.DisplayName}";
    }

    /// <summary>
    /// 履歴の再読み込み処理
    /// </summary>
    public async Task ReloadHistoryAsync()
    {
        await LoadHistoryAsync();
        await InvokeAsync(StateHasChanged);
    }
}
