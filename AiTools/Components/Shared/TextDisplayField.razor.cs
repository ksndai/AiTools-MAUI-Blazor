namespace AiTools.Components.Shared;

/// <summary>
/// テキスト情報の表示を行うフィールドコンポーネント
/// </summary>
public partial class TextDisplayField
{
    /// <summary>
    /// 表示対象のテキスト内容
    /// </summary>
    [Parameter] public string? Value { get; set; }

    /// <summary>
    /// 表示オプション
    /// </summary>
    [Parameter] public TextDisplayOptions DisplayOptions { get; set; } = TextDisplayOptions.Default;

    private ElementReference _preElement;
    private string? _lastScrolledValue;

    private string PreClasses => DisplayOptions.IsWrap ? "tdf-pre tdf-wrap" : "tdf-pre tdf-nowrap";

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (Value == _lastScrolledValue)
        {
            return;
        }

        _lastScrolledValue = Value;

        if (DisplayOptions.AutoScrollToBottom && !string.IsNullOrEmpty(Value))
        {
            try
            {
                await JSRuntime.InvokeVoidAsync("scrollToBottom", _preElement);
            }
            catch (Exception ex)
            {
                AppLog.Debug(ex, "最下部へのスクロールに失敗しました。");
            }
        }
    }
}
