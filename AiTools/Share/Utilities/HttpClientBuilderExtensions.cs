namespace AiTools.Share.Utilities;

/// <summary>
/// 通信クライアントビルダーに対する共通設定の拡張
/// </summary>
public static class HttpClientBuilderExtensions
{
    /// <summary>
    /// 共通の通信ポリシーおよびハンドラの適用
    /// </summary>
    public static IHttpClientBuilder ConfigureCommonHttpClientSettings(this IHttpClientBuilder builder)
    {
        // タイムアウト時間の統一設定
        builder.ConfigureHttpClient(client => client.Timeout = TimeSpan.FromMinutes(30));

        // 共通メッセージハンドラの登録
        builder.AddHttpMessageHandler<ConnectivityHandler>();

        // 低レベル通信ハンドラの適用
        builder.ConfigurePrimaryHttpMessageHandler(() => HttpHandlerFactory.CreateCommonHandler());

        return builder;
    }

    /// <summary>
    /// スクレイピング用の共通ヘッダー構成
    /// </summary>
    public static IHttpClientBuilder ConfigureScraperHeaders(this IHttpClientBuilder builder)
    {
        return builder.ConfigureHttpClient(client =>
        {
            client.DefaultRequestHeaders.UserAgent.ParseAdd(SettingsConstants.DefaultUserAgent);
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/xhtml+xml"));
            client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("ja,en-US;q=0.9,en;q=0.8");
        });
    }
}
