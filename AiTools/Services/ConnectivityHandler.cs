namespace AiTools.Services;

public partial class ConnectivityHandler(IConnectivity connectivity) : DelegatingHandler
{
    private readonly IConnectivity _connectivity = connectivity;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (_connectivity.NetworkAccess != NetworkAccess.Internet)
        {
            throw new InvalidOperationException("インターネットに接続されていません。");
        }

        // 問題なければ本来の通信処理へ進む
        return base.SendAsync(request, cancellationToken);
    }
}