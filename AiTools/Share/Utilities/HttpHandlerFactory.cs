namespace AiTools.Share.Utilities;

/// <summary>
/// 通信パフォーマンスを最適化するハンドラの生成
/// </summary>
public static class HttpHandlerFactory
{
    /// <summary>
    /// RESTおよびgRPC通信に適した共通通信ハンドラの生成
    /// </summary>
    public static SocketsHttpHandler CreateCommonHandler()
    {
        return new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Brotli,
            ConnectTimeout = TimeSpan.FromSeconds(10),
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(1),
            PooledConnectionLifetime = TimeSpan.FromMinutes(3),
            EnableMultipleHttp2Connections = true,
            KeepAlivePingDelay = TimeSpan.FromSeconds(60),
            KeepAlivePingTimeout = TimeSpan.FromSeconds(60),
            KeepAlivePingPolicy = HttpKeepAlivePingPolicy.WithActiveRequests,
            MaxConnectionsPerServer = 40
        };
    }
}