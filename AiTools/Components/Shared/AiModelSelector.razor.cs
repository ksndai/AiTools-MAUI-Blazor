namespace AiTools.Components.Shared;

public partial class AiModelSelector
{
    /// <summary>
    /// Geminiテキストモデル一覧の取得
    /// </summary>
    private IReadOnlyList<AiModelInfo> GeminiTextModels => GeminiModelService.GetTextGenerationModels();

    /// <summary>
    /// 表示するプロバイダーの種類
    /// </summary>
    [Parameter]
    public AiProviderType Provider { get; set; }

    /// <summary>
    /// 現在選択されているモデルID
    /// </summary>
    [Parameter]
    public string SelectedModel { get; set; } = string.Empty;

    /// <summary>
    /// 変更通知用コールバック
    /// </summary>
    [Parameter]
    public EventCallback<string> SelectedModelChanged { get; set; }

    /// <summary>
    /// UI上のラベル（ドロップダウン用）
    /// </summary>
    [Parameter]
    public string Label { get; set; } = "使用モデル";

    /// <summary>
    /// 無効化フラグ
    /// </summary>
    [Parameter]
    public bool Disabled { get; set; }

    // 値が変更されたときに親へ通知する
    private async Task OnModelChanged(string newValue)
    {
        SelectedModel = newValue;
        await SelectedModelChanged.InvokeAsync(newValue);
    }
}
