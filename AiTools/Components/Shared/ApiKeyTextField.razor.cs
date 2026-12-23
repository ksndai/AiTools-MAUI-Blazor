namespace AiTools.Components.Shared;

/// <summary>
/// APIキー入力用テキストフィールドおよび履歴管理コンポーネント
/// </summary>
public partial class ApiKeyTextField
{
    /// <summary>
    /// 入力中のAPIキー文字列
    /// </summary>
    [Parameter] public string? Value { get; set; }

    /// <summary>
    /// 値変更時のイベントコールバック
    /// </summary>
    [Parameter] public EventCallback<string?> ValueChanged { get; set; }

    /// <summary>
    /// 入力フィールドのラベル
    /// </summary>
    [Parameter] public string Label { get; set; } = "APIキー";

    /// <summary>
    /// 入力フィールドのヘルプテキスト
    /// </summary>
    [Parameter] public string? HelperText { get; set; }

    /// <summary>
    /// 履歴保存用の識別キー
    /// </summary>
    [Parameter] public string? HistoryKey { get; set; }

    /// <summary>
    /// 履歴の最大保持件数
    /// </summary>
    [Parameter] public int MaxHistory { get; set; } = 10;

    /// <summary>
    /// バリデーション用のモデルプロパティを指定するための式木
    /// </summary>
    [Parameter] public Expression<Func<string>>? For { get; set; }

    /// <summary>
    /// 表示ラベルの決定処理
    /// </summary>
    private string? EffectiveLabel => !string.IsNullOrEmpty(Label)
        ? Label
        : (!string.IsNullOrEmpty(PropertyDisplayHelper.GetDisplayName(For))
            ? PropertyDisplayHelper.GetDisplayName(For)
            : "APIキー");

    [Parameter] public string? ErrorText { get; set; }

    /// <summary>
    /// マスク処理の基準となる最小文字数
    /// </summary>
    private const int MinKeyLength = 20;

    /// <summary>
    /// キーの表示・非表示状態フラグ
    /// </summary>
    private bool _isShow;

    /// <summary>
    /// 読み込まれた履歴文字列のリスト
    /// </summary>
    private List<string> _historyList = [];

    /// <summary>
    /// ストレージ保存用の完全なキー名
    /// </summary>
    private string FullStorageKey => SettingsConstants.GetHistoryStorageKey(HistoryKey);

    /// <summary>
    /// コンポーネント初期化時の履歴読み込み
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        // セキュアストレージからのデータ復元
        await LoadHistoryAsync();
    }

    /// <summary>
    /// セキュアストレージからの履歴取得処理
    /// </summary>
    private async Task LoadHistoryAsync()
    {
        // 識別キー未設定時は処理をスキップ
        if (string.IsNullOrEmpty(HistoryKey))
        {
            return;
        }

        try
        {
            var json = await SecureStorage.GetAsync(FullStorageKey);
            if (!string.IsNullOrEmpty(json))
            {
                // デシリアライズによるリスト復元
                _historyList = JsonSerializer.Deserialize<List<string>>(json) ?? [];
            }
        }
        catch (Exception ex)
        {
            _historyList = [];
            Logger.LogWarning(ex, "APIキー履歴の読み込みに失敗しました。");
        }
    }

    /// <summary>
    /// 入力値変更時の通知処理
    /// </summary>
    private async Task OnValueChanged(string? newValue)
    {
        var trimmedValue = newValue?.Trim();

        Value = trimmedValue;
        await ValueChanged.InvokeAsync(Value);
    }

    /// <summary>
    /// 現在の入力値を履歴へ保存する処理
    /// </summary>
    private async Task HandleSave()
    {
        // 空文字チェック
        if (string.IsNullOrWhiteSpace(Value))
        {
            return;
        }

        var keyToSave = Value.Trim();

        // 重複チェック
        if (_historyList.Contains(keyToSave))
        {
            Snackbar.Add("このキーは既に追加済みです", Severity.Info);
            return;
        }

        // 履歴の先頭に追加し、最大件数で切り出し
        _historyList.Insert(0, keyToSave);

        if (_historyList.Count > MaxHistory)
        {
            _historyList = [.. _historyList.Take(MaxHistory)];
        }

        try
        {
            // ストレージへの永続化
            var json = JsonSerializer.Serialize(_historyList);
            await SecureStorage.SetAsync(FullStorageKey, json);
            await InvokeAsync(StateHasChanged);
            Snackbar.Add("キーを履歴に保存しました", Severity.Success);
        }
        catch (Exception ex)
        {
            Logic.HandleError(ex, "履歴の保存に失敗しました");
        }
    }

    /// <summary>
    /// 履歴一覧から指定されたキーを反映する処理
    /// </summary>
    private async Task SelectFromHistory(string key)
    {
        Value = key;
        await ValueChanged.InvokeAsync(key);
        Snackbar.Add("履歴から選択しました", Severity.Info);
    }

    /// <summary>
    /// 履歴削除の最終確認ダイアログ表示
    /// </summary>
    private async Task ConfirmAndClearHistory()
    {
        // キャンセルされなかった場合に削除実行
        if (await DialogService.ShowConfirmAsync(
            "削除の確認",
            $"保存されているすべての履歴を削除しますか？",
            submitText: "削除",
            submitColor: Color.Error,
            detailText: "この操作は元に戻せません。"))
        {
            await ClearHistory();
        }
    }

    /// <summary>
    /// 履歴データの完全削除処理
    /// </summary>
    private async Task ClearHistory()
    {
        _historyList.Clear();
        // ストレージ内の該当エントリを削除
        SecureStorage.Remove(FullStorageKey);
        await InvokeAsync(StateHasChanged);
        Snackbar.Add("履歴を削除しました", Severity.Info);
    }

    /// <summary>
    /// 1件の履歴削除の確認ダイアログ表示
    /// </summary>
    private async Task ConfirmAndDeleteSingleHistory(string key)
    {
        if (await DialogService.ShowConfirmAsync(
            "履歴の削除",
            $"このAPIキー履歴を削除しますか？",
            submitText: "削除",
            submitColor: Color.Error,
            detailText: $"対象: {MaskKey(key)}"))
        {
            await DeleteSingleHistoryAsync(key);
        }
    }

    /// <summary>
    /// 指定されたキーを履歴から削除してストレージを更新
    /// </summary>
    private async Task DeleteSingleHistoryAsync(string key)
    {
        if (_historyList.Remove(key))
        {
            try
            {
                var json = JsonSerializer.Serialize(_historyList);
                await SecureStorage.SetAsync(FullStorageKey, json);
                await InvokeAsync(StateHasChanged);
                Snackbar.Add("履歴を1件削除しました", Severity.Info);
            }
            catch (Exception ex)
            {
                Logic.HandleError(ex, "履歴の更新に失敗しました");
            }
        }
    }

    /// <summary>
    /// クリップボードからの値取得と入力反映
    /// </summary>
    private async Task PasteFromClipboard()
    {
        await Logic.PasteFromClipboardAsync(async text => await OnValueChanged(text.Trim()));
    }

    /// <summary>
    /// 履歴表示用のキー難読化処理
    /// </summary>
    private static string MaskKey(string key) => NetworkLogHelper.MaskSecret(key);
}