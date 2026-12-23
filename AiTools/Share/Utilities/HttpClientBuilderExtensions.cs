namespace AiTools.Share.Utilities;

/// <summary>
/// HTTP通信のカスタムロギングを無効化することを示すマーカーインターフェース
/// </summary>
public interface INoHttpLogging
{
}

/// <summary>
/// Webスクレイピング用のブラウザヘッダーを自動付与することを示すマーカーインターフェース
/// </summary>
public interface IScraperClient
{
}

/// <summary>
/// 通信クライアントビルダーに対する共通設定の拡張
/// </summary>
public static class HttpClientBuilderExtensions
{
    /// <summary>
    /// クライアント実装の型情報に基づいてポリシーを自動判定し、共通設定を適用
    /// </summary>
    public static IHttpClientBuilder ConfigureCommonHttpClientSettings<TClient>(this IHttpClientBuilder builder)
    {
        // スクレイピング用クライアントの場合はブラウザ互換ヘッダーを付与
        if (typeof(IScraperClient).IsAssignableFrom(typeof(TClient)))
        {
            builder.ConfigureScraperHeaders();
        }

        // ロギング無効化インターフェースが実装されていない場合のみロギングを有効化
        bool enableLogging = !typeof(INoHttpLogging).IsAssignableFrom(typeof(TClient));
        return builder.ConfigureCommonHttpClientSettings(enableLogging);
    }

    /// <summary>
    /// 共通の通信ポリシーおよびハンドラの適用
    /// </summary>
    private static IHttpClientBuilder ConfigureCommonHttpClientSettings(this IHttpClientBuilder builder, bool enableLogging = true)
    {
        // タイムアウト時間の統一設定
        builder.ConfigureHttpClient(client => client.Timeout = TimeSpan.FromMinutes(30));

        // 共通メッセージハンドラの登録
        builder.AddHttpMessageHandler<ConnectivityHandler>();

        if (enableLogging)
        {
            builder.AddHttpMessageHandler<LoggingHandler>();
        }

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