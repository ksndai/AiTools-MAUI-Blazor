namespace AiTools.Components.Shared.Wrapper;

/// <summary>
/// タスク種別に応じた視覚的要素を表示するチップコンポーネント
/// </summary>
public partial class AppTaskChip
{
    /// <summary>
    /// 表示対象のタスク種別
    /// </summary>
    [Parameter, EditorRequired]
    public TaskType TaskType { get; set; }

    /// <summary>
    /// 表示色の指定
    /// </summary>
    [Parameter]
    public Color Color { get; set; } = Color.Inherit;

    /// <summary>
    /// アイコンの上書き指定
    /// </summary>
    [Parameter]
    public string? OverrideIcon { get; set; }

    /// <summary>
    /// 拡張スタイルのクラス指定
    /// </summary>
    [Parameter]
    public string? Class { get; set; } = "m-0";

    /// <summary>
    /// 押下時のイベント通知
    /// </summary>
    [Parameter]
    public EventCallback OnClick { get; set; }

    /// <summary>
    /// タスク種別に基づいた表示情報の取得
    /// </summary>
    private (string DisplayName, string Icon) DisplayInfo =>
        TaskTypeDisplayHelper.GetDisplayInfo(TaskType);

    /// <summary>
    /// 最終的に描画するアイコンの決定
    /// </summary>
    private string UseIcon
    {
        get
        {
            // カスタムアイコン指定の有無による分岐
            if (!string.IsNullOrEmpty(OverrideIcon))
            {
                return OverrideIcon;
            }

            return DisplayInfo.Icon;
        }
    }
}