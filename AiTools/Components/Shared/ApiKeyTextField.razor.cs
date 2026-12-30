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
    [Parameter] public string? Label { get; set; }

    /// <summary>
    /// 入力フィールドのヘルプテキスト
    /// </summary>
    [Parameter] public string? HelperText { get; set; }

    /// <summary>
    /// 編集対象のAPIキー履歴リスト（設定保存時に一括永続化）
    /// </summary>
    [Parameter] public List<string>? History { get; set; }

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
    /// 履歴追加を許可する最小文字数
    /// </summary>
    private const int MinKeyLength = 20;

    /// <summary>
    /// キーの表示・非表示状態フラグ
    /// </summary>
    private bool _isShow;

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
    /// 現在の入力値を履歴へ追加する処理
    /// </summary>
    private void HandleSave()
    {
        if (History is null || string.IsNullOrWhiteSpace(Value))
        {
            return;
        }

        var keyToSave = Value.Trim();
        if (History.Contains(keyToSave))
        {
            Snackbar.Add("このキーは既に追加済みです", Severity.Info);
            return;
        }

        // 履歴の先頭に追加し、最大件数超過分を切り捨て
        History.Insert(0, keyToSave);
        if (History.Count > MaxHistory)
        {
            History.RemoveRange(MaxHistory, History.Count - MaxHistory);
        }

        Snackbar.Add("キーを履歴に追加しました", Severity.Success);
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
        if (History is null)
        {
            return;
        }

        if (await DialogService.ShowConfirmAsync(
            "削除の確認",
            "保存されているすべての履歴を削除しますか？",
            submitText: "削除",
            submitColor: Color.Error,
            detailText: "保存ボタンを押すと変更が確定されます。"))
        {
            History.Clear();
            Snackbar.Add("履歴を削除しました", Severity.Info);
        }
    }

    /// <summary>
    /// 1件の履歴削除の確認ダイアログ表示
    /// </summary>
    private async Task ConfirmAndDeleteSingleHistory(string key)
    {
        if (History is null)
        {
            return;
        }

        if (await DialogService.ShowConfirmAsync(
            "履歴の削除",
            "このAPIキー履歴を削除しますか？",
            submitText: "削除",
            submitColor: Color.Error,
            detailText: $"対象: {MaskKey(key)}"))
        {
            if (History.Remove(key))
            {
                Snackbar.Add("履歴を1件削除しました", Severity.Info);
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
    private static string MaskKey(string key) => DisplayTextHelper.MaskSecret(key);
}