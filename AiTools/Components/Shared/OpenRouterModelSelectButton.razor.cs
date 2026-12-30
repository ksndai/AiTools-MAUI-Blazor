namespace AiTools.Components.Shared;

public partial class OpenRouterModelSelectButton
{
    /// <summary>
    /// 現在選択されているモデルID
    /// </summary>
    [Parameter]
    public string SelectedModel { get; set; } = string.Empty;

    /// <summary>
    /// モデルが変更されたことを親に通知するコールバック
    /// </summary>
    [Parameter]
    public EventCallback<string> SelectedModelChanged { get; set; }

    /// <summary>
    /// ボタンを無効化するかどうか
    /// </summary>
    [Parameter]
    public bool Disabled { get; set; }

    // 表示用のモデル名を取得
    private string DisplayModelName
    {
        get
        {
            if (string.IsNullOrEmpty(SelectedModel)) return "未選択";
            var name = OpenRouterModelService.GetName(SelectedModel);
            return !string.IsNullOrEmpty(name)
                ? name
                : DisplayModelHelper.GetCleanModelName(SelectedModel);
        }
    }

    private async Task OpenModelSelectionDialog()
    {
        var options = new DialogOptions { FullScreen = true };
        var parameters = new DialogParameters<OpenRouterModelSelectDialog>
        {
            { x => x.SelectedModel, SelectedModel }
        };
        var dialog = await DialogService.ShowAsync<OpenRouterModelSelectDialog>(
            $"{SupportedProviders.GetDisplayName(AiProviderType.OpenRouter)} モデル選択",
            parameters,
            options);
        var result = await dialog.Result;

        if (result is not null && !result.Canceled && result.Data is OpenRouterModelDto modelInfo)
        {
            // 親コンポーネントに変更を通知する
            await SelectedModelChanged.InvokeAsync(modelInfo.Id);
        }
    }
}