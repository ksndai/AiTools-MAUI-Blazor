namespace AiTools.Components.Shared;

public partial class RegenerateButton
{
    /// <summary>処理中かどうか</summary>
    [Parameter] public bool IsProcessing { get; set; }

    /// <summary>ボタンが無効かどうか（親の状態などによる）</summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>処理開始（再生成）のコールバック</summary>
    [Parameter] public EventCallback OnRegenerate { get; set; }

    /// <summary>処理キャンセルのコールバック</summary>
    [Parameter] public EventCallback OnCancel { get; set; }

    private async Task HandleClick(MouseEventArgs e)
    {
        if (IsProcessing)
        {
            if (OnCancel.HasDelegate)
            {
                await OnCancel.InvokeAsync();
            }
        }
        else
        {
            if (OnRegenerate.HasDelegate)
            {
                var confirmed = await Logic.ConfirmRetryAsync();
                if (confirmed)
                {
                    await OnRegenerate.InvokeAsync();
                }
            }
        }
    }
}
