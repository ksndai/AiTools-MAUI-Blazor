namespace AiTools.Components.Shared;

/// <summary>
/// 解析結果セクションの表示制御とアクション管理
/// </summary>
public partial class ResultSection
{
    /// <summary>
    /// セクションのタイトル
    /// </summary>
    [Parameter, EditorRequired] public string ContentTitle { get; set; } = string.Empty;

    /// <summary>
    /// 状態の保持
    /// </summary>
    [Parameter, EditorRequired] public GenerationStateBase State { get; set; } = default!;
}