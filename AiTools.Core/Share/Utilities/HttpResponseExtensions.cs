namespace AiTools.Core.Share.Utilities;

/// <summary>
/// HTTPレスポンスの拡張機能
/// </summary>
public static class HttpResponseExtensions
{
    /// <summary>
    /// 成功ステータスコードの検証と詳細な例外送出
    /// </summary>
    public static async Task EnsureSuccessStatusCodeWithDetailAsync(
        this HttpResponseMessage response,
        string serviceName = "HTTP Request",
        CancellationToken token = default)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        string errorBody;
        try
        {
            errorBody = await response.Content.ReadAsStringAsync(token);
        }
        catch
        {
            errorBody = "(レスポンスボディの読み込みに失敗)";
        }

        throw new HttpRequestException(
            $"{serviceName} エラー {(int)response.StatusCode} ({response.StatusCode}) : {errorBody}",
            null,
            response.StatusCode);
    }
}
