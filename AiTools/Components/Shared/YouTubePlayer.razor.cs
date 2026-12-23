namespace AiTools.Components.Shared;

/// <summary>
/// YouTube動画の再生制御および表示用コンポーネント
/// </summary>
public partial class YouTubePlayer
{
    /// <summary>
    /// 再生対象のYouTube動画識別子
    /// </summary>
    [Parameter]
    public string VideoId { get; set; } = "";

    /// <summary>
    /// 表示用インラインスタイル
    /// </summary>
    [Parameter]
    public string Style { get; set; } = "";
}