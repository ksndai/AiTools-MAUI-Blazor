namespace AiTools.Components.Shared;

/// <summary>
/// ドロップダウンで項目を切り替えてテキストを表示するコンポーネント
/// </summary>
public partial class SelectableTextDisplay<TKey> where TKey : notnull
{
    /// <summary>
    /// 現在選択中のキー
    /// </summary>
    [Parameter] public TKey? SelectedKey { get; set; }

    /// <summary>
    /// キー変更時のコールバック
    /// </summary>
    [Parameter] public EventCallback<TKey> SelectedKeyChanged { get; set; }

    /// <summary>
    /// 表示可能な選択肢一覧
    /// </summary>
    [Parameter] public IReadOnlyList<SelectableTextOption<TKey>> Options { get; set; } = [];

    /// <summary>
    /// 表示オプション
    /// </summary>
    [Parameter] public TextDisplayOptions DisplayOptions { get; set; } = TextDisplayOptions.Default;

    /// <summary>
    /// 現在選択されている項目（キーが存在しない場合は先頭に自動フォールバック）
    /// </summary>
    private SelectableTextOption<TKey>? CurrentOption
    {
        get
        {
            for (int i = 0; i < Options.Count; i++)
            {
                var opt = Options[i];
                if (EqualityComparer<TKey>.Default.Equals(opt.Key, SelectedKey))
                {
                    return opt;
                }
            }

            return Options.Count > 0 ? Options[0] : null;
        }
    }

    /// <summary>
    /// セレクターにバインドする実効キー
    /// </summary>
    private TKey EffectiveSelectedKey => CurrentOption is not null ? CurrentOption.Key : default!;

    /// <summary>
    /// キー変更ハンドラ
    /// </summary>
    private async Task OnSelectedKeyChanged(TKey newKey)
    {
        SelectedKey = newKey;
        await SelectedKeyChanged.InvokeAsync(newKey);
    }
}