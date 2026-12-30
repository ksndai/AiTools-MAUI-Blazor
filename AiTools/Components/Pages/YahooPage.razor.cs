namespace AiTools.Components.Pages;

public partial class YahooPage
{
    /// <summary>
    /// Yahoo!ニュース記事のコメントページをブラウザで開きます。
    /// </summary>
    /// <param name="baseUrl">記事のベースURL。</param>
    private async Task OpenCommentPageAsync(string? baseUrl)
    {
        if (!string.IsNullOrEmpty(baseUrl))
        {
            // 基底クラスのOpenAsyncを再利用してコメントページのURLを開く
            await Logic.OpenAsync(baseUrl.TrimEnd('/') + "/comments");
        }
    }
}
