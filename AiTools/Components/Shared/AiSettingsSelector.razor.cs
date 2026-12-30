namespace AiTools.Components.Shared;

public partial class AiSettingsSelector
{
    /// <summary>
    /// AI選択の状態管理オブジェクト
    /// </summary>
    [Parameter, EditorRequired] public IAiSelectorState State { get; set; } = default!;

    /// <summary>
    /// コンポーネントの無効化状態
    /// </summary>
    [Parameter] public bool Disabled { get; set; } = false;

    /// <summary>
    /// 状態変更時のコールバック
    /// </summary>
    [Parameter] public EventCallback StateChanged { get; set; }

    /// <summary>
    /// プロバイダー変更時の処理
    /// </summary>
    private async Task HandleProviderChanged(AiProviderType newProvider)
    {
        if (State is null) return;

        // プロバイダー変更の適用
        State.ChangeProvider(newProvider, SettingsService.GetCurrentSettings().Ai);

        await StateChanged.InvokeAsync();
    }

    /// <summary>
    /// モデル変更時の処理
    /// </summary>
    private async Task HandleModelChanged(string newModel)
    {
        State.SelectedModel = newModel;
        await StateChanged.InvokeAsync();
    }
}
