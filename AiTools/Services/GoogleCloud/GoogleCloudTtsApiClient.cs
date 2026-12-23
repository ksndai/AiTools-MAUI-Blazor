using GrpcChannelOptions = Grpc.Net.Client.GrpcChannelOptions;

namespace AiTools.Services.GoogleCloud;

/// <summary>
/// Google Cloud Text-to-Speech APIとの通信クライアントの定義
/// </summary>
public interface IGoogleCloudTtsApiClient
{
    /// <summary>
    /// 利用可能なボイス情報の非同期取得
    /// </summary>
    Task<List<Voice>> GetVoicesAsync(
        string? languageCode = null,
        string? apiKey = null,
        CancellationToken token = default);

    /// <summary>
    /// テキストの音声合成とデータ取得の非同期実行
    /// </summary>
    Task SynthesizeSpeechAsync(
        Stream destination,
        string text,
        string voiceName,
        int sampleRate,
        string languageCode,
        CancellationToken token = default);
}

/// <summary>
/// Google Cloud Text-to-Speech APIクライアントの実装および生成管理
/// </summary>
public class GoogleCloudTtsApiClient(
    ISettingsService settingsService,
    IConnectivity connectivity) : IGoogleCloudTtsApiClient, IDisposable
{
    /// <summary>
    /// 共有HTTPメッセージハンドラ
    /// </summary>
    private readonly HttpMessageHandler _httpMessageHandler = new ConnectivityHandler(connectivity)
    {
        InnerHandler = HttpHandlerFactory.CreateCommonHandler()
    };

    /// <summary>
    /// APIキーをキーとしたチャネルおよびクライアントのキャッシュ
    /// </summary>
    private readonly Dictionary<string, (GrpcChannel Channel, TextToSpeechClient Client)> _clientCache = [];

    /// <summary>
    /// キャッシュ操作および破棄処理の排他制御用ロック
    /// </summary>
    private readonly Lock _cacheLock = new();

    /// <summary>
    /// 破棄済み状態管理フラグ
    /// </summary>
    private bool _isDisposed;

    /// <summary>
    /// APIクライアントの生成または取得
    /// </summary>
    private TextToSpeechClient CreateClient(string? apiKey = null)
    {
        // 認証情報の確定
        var finalApiKey = apiKey ?? settingsService.GetCurrentSettings().Tts.GoogleCloudApiKey;

        // 認証情報の有効性確認
        if (string.IsNullOrEmpty(finalApiKey))
        {
            throw new InvalidOperationException("Google Cloud TTSのAPIキーが未設定のため、クライアントを初期化できません。");
        }

        // キャッシュを利用したクライアントの返却（生成と破棄を相互排他）
        lock (_cacheLock)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            if (_clientCache.TryGetValue(finalApiKey, out var cached))
            {
                return cached.Client;
            }

            GrpcChannel? channel = null;
            try
            {
                var channelOptions = new GrpcChannelOptions
                {
                    HttpHandler = _httpMessageHandler,
                    DisposeHttpClient = false,
                    MaxReceiveMessageSize = 32 * 1024 * 1024,
                    MaxSendMessageSize = 32 * 1024 * 1024
                };
                channel = GrpcChannel.ForAddress("https://texttospeech.googleapis.com", channelOptions);

                // ビルダーによるクライアントインスタンスの生成
                var client = new TextToSpeechClientBuilder
                {
                    CallInvoker = channel.CreateCallInvoker(),
                    ApiKey = finalApiKey
                }.Build();

                _clientCache[finalApiKey] = (channel, client);
                return client;
            }
            catch
            {
                channel?.Dispose();
                throw;
            }
        }
    }

    /// <summary>
    /// ボイスリストの非同期取得
    /// </summary>
    public async Task<List<Voice>> GetVoicesAsync(string? languageCode = null, string? apiKey = null, CancellationToken token = default)
    {
        try
        {
            // クライアントおよびリクエストの準備
            var client = CreateClient(apiKey);
            var request = new ListVoicesRequest { LanguageCode = languageCode ?? string.Empty };
            var callSettings = CallSettings.FromCancellationToken(token);

            // APIへの問い合わせ実行
            var response = await client.ListVoicesAsync(request, callSettings);
            return [.. response.Voices];
        }
        catch (RpcException ex)
        {
            throw TranslateException(ex);
        }
    }

    /// <summary>
    /// テキストの音声合成とデータ取得の非同期実行
    /// </summary>
    public async Task SynthesizeSpeechAsync(
        Stream destination,
        string text,
        string voiceName,
        int sampleRate,
        string languageCode,
        CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(text, nameof(text));
        ArgumentException.ThrowIfNullOrEmpty(voiceName, nameof(voiceName));
        ArgumentException.ThrowIfNullOrEmpty(languageCode, nameof(languageCode));

        try
        {
            // 音声合成用パラメータの構築
            var client = CreateClient();
            var input = new SynthesisInput { Ssml = text };
            var voiceSelection = new VoiceSelectionParams { Name = voiceName, LanguageCode = languageCode };
            var audioConfig = new AudioConfig { AudioEncoding = AudioEncoding.Linear16, SampleRateHertz = sampleRate };
            var callSettings = CallSettings.FromCancellationToken(token);

            // 音声合成処理の実行
            var response = await client.SynthesizeSpeechAsync(input, voiceSelection, audioConfig, callSettings);

            // 応答データの有効性確認
            if (response.AudioContent is null || response.AudioContent.IsEmpty)
            {
                throw new InvalidOperationException("APIから空の音声データが返されました。入力テキストやボイス名を確認してください。");
            }

            // 音声データの書き込み
            await destination.WriteAsync(response.AudioContent.Memory, token);
        }
        catch (RpcException ex)
        {
            throw TranslateException(ex);
        }
    }

    /// <summary>
    /// Rpc例外を適切なアプリケーション例外に変換する
    /// </summary>
    private static Exception TranslateException(RpcException rpcEx)
    {
        return rpcEx.StatusCode switch
        {
            StatusCode.Unauthenticated or StatusCode.PermissionDenied =>
                new InvalidOperationException("Google Cloud TTSの認証に失敗しました。APIキーを確認してください。", rpcEx),

            StatusCode.Unavailable =>
                new TransientExternalApiException(
                    "Google Cloud TTSサービスに一時的に接続できません。",
                    rpcEx,
                    errorReason: "gRPC Unavailable"),

            StatusCode.DeadlineExceeded =>
                new TransientExternalApiException(
                    "Google Cloud TTSサービスの応答がタイムアウトしました。",
                    rpcEx,
                    errorReason: "gRPC DeadlineExceeded"),

            StatusCode.ResourceExhausted =>
                new TransientExternalApiException(
                    "Google Cloud TTSのリクエスト上限に達しました。",
                    rpcEx,
                    errorReason: "gRPC ResourceExhausted"),

            StatusCode.Internal =>
                new TransientExternalApiException(
                    $"Google Cloud TTSサービスで内部エラーが発生しました: {rpcEx.Status.Detail}",
                    rpcEx,
                    errorReason: "gRPC Internal"),

            StatusCode.Cancelled =>
                new OperationCanceledException("gRPC呼び出しがキャンセルされました。", rpcEx),

            _ =>
                new InvalidOperationException($"Google Cloud TTS APIでエラーが発生しました: {rpcEx.Status.Detail}", rpcEx)
        };
    }

    /// <summary>
    /// キャッシュ済みgRPCチャネルの解放処理
    /// </summary>
    public void Dispose()
    {
        List<GrpcChannel> channelsToDispose;
        lock (_cacheLock)
        {
            if (_isDisposed)
            {
                return;
            }
            _isDisposed = true;
            channelsToDispose = [.. _clientCache.Values.Select(entry => entry.Channel)];
            _clientCache.Clear();
        }

        foreach (var channel in channelsToDispose)
        {
            channel.Dispose();
        }

        _httpMessageHandler.Dispose();
        GC.SuppressFinalize(this);
    }
}