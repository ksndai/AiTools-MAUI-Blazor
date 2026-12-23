namespace AiTools.Services.Gemini;

/// <summary>
/// Google Generative Language API のファイルサービスと連携するインターフェース
/// </summary>
public interface IGoogleFileService
{
    /// <summary>
    /// ファイルデータのアップロード処理
    /// </summary>
    Task<FileResource> UploadFileAsync(string filePath, string mimeType, string apiKey, CancellationToken token);

    /// <summary>
    /// サーバーにアップロードされたファイルの削除処理
    /// </summary>
    Task DeleteFileAsync(string fileName, string apiKey, CancellationToken token);

    /// <summary>
    /// ファイルの状態がアクティブになるまでの待機処理
    /// </summary>
    Task WaitForFileToBeActiveAsync(string fileName, string apiKey, CancellationToken token);
}

/// <summary>
/// Google Generative Language API のファイルサービスの実装クラス
/// </summary>
public class GoogleFileService(HttpClient httpClient, ILogger<GoogleFileService> logger) : IGoogleFileService
{
    /// <summary>
    /// HTTPクライアント
    /// </summary>
    private readonly HttpClient _httpClient = httpClient;

    /// <summary>
    /// ロガー
    /// </summary>
    private readonly ILogger<GoogleFileService> _logger = logger;

    /// <summary>
    /// アップロードプロトコルヘッダー名
    /// </summary>
    private const string UploadProtocolHeader = "X-Goog-Upload-Protocol";

    /// <summary>
    /// アップロードコマンドヘッダー名
    /// </summary>
    private const string UploadCommandHeader = "X-Goog-Upload-Command";

    /// <summary>
    /// アップロードURLヘッダー名
    /// </summary>
    private const string UploadUrlHeader = "x-goog-upload-url";

    /// <summary>
    /// アップロードコンテンツ長ヘッダー名
    /// </summary>
    private const string UploadHeaderContentLengthHeader = "X-Goog-Upload-Header-Content-Length";

    /// <summary>
    /// アップロードコンテンツタイプヘッダー名
    /// </summary>
    private const string UploadHeaderContentTypeHeader = "X-Goog-Upload-Header-Content-Type";

    /// <summary>
    /// アップロードオフセットヘッダー名
    /// </summary>
    private const string UploadOffsetHeader = "X-Goog-Upload-Offset";

    /// <summary>
    /// 再開可能プロトコル名
    /// </summary>
    private const string ResumableProtocol = "resumable";

    /// <summary>
    /// プロバイダー名
    /// </summary>
    private const string ProviderName = "GoogleFile";

    /// <summary>
    /// ファイルデータのアップロード処理
    /// </summary>
    public async Task<FileResource> UploadFileAsync(string filePath, string mimeType, string apiKey, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            throw new FileNotFoundException("アップロード対象のファイルが見つかりません。", filePath);
        }

        var fileLength = new FileInfo(filePath).Length;

        // アップロードセッションの開始処理
        var uploadUrl = await StartUploadSessionAsync(fileLength, mimeType, apiKey, token);

        // ファイルデータの送信および確定処理
        var uploadedFile = await UploadAndFinalizeAsync(filePath, mimeType, uploadUrl, token);

        _logger.LogDebug("ファイルのアップロードに成功しました。名前: {FileName}, URI: {FileUri}", uploadedFile.Name, uploadedFile.Uri);
        return uploadedFile;
    }

    /// <summary>
    /// サーバーにアップロードされたファイルの削除処理
    /// </summary>
    public async Task DeleteFileAsync(string fileName, string apiKey, CancellationToken token)
    {
        _logger.LogDebug("アップロード済みファイルを削除します: {FileName}", fileName);
        try
        {
            // 削除APIの呼び出し処理
            var request = new HttpRequestMessage(HttpMethod.Delete, $"/v1beta/{fileName}")
                .AddGoogleApiKey(apiKey);

            var response = await _httpClient.SendAsync(request, token);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("ファイル {FileName} の削除に失敗しました。ステータス: {StatusCode}, 理由: {Reason}",
                    fileName, response.StatusCode, await response.Content.ReadAsStringAsync(token));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ファイル {FileName} の削除中に例外が発生しました。", fileName);
        }
    }

    /// <summary>
    /// ファイルの状態がアクティブになるまでの待機処理
    /// </summary>
    public async Task WaitForFileToBeActiveAsync(string fileName, string apiKey, CancellationToken token)
    {
        const int initialDelayMs = 1500;
        const int maxRetries = 20;

        for (int i = 0; i < maxRetries; i++)
        {
            token.ThrowIfCancellationRequested();

            // ファイル情報の取得処理
            var request = new HttpRequestMessage(HttpMethod.Get, $"/v1beta/{fileName}")
                .AddGoogleApiKey(apiKey);

            var response = await _httpClient.SendAsync(request, token);
            await response.EnsureSuccessStatusCodeWithDetailAsync(ProviderName, token);
            var fileResource = await response.Content.ReadFromJsonAsync<FileResource>(AppJsonSerializerOptions.ApiCamelCase, token);

            // ファイル状態の判定処理
            if (fileResource?.State == FileState.Active)
            {
                _logger.LogDebug("ファイル {FileName} がアクティブになりました。", fileName);
                return;
            }
            if (fileResource?.State == FileState.Failed)
            {
                throw new InvalidOperationException($"ファイルの処理に失敗しました: {fileName}");
            }

            _logger.LogDebug("ファイル {FileName} の処理を待機しています... 現在の状態: {State} (試行回数 {Attempt})",
                fileName, fileResource?.State ?? "UNKNOWN", i + 1);

            // 再試行前の待機処理
            await Task.Delay(initialDelayMs, token);
        }

        throw new TimeoutException($"ファイル {fileName} が制限時間内にアクティブになりませんでした。");
    }

    /// <summary>
    /// アップロードセッションの開始処理
    /// </summary>
    private async Task<string> StartUploadSessionAsync(long fileSize, string mimeType, string apiKey, CancellationToken token)
    {
        // リクエストコンテンツの生成処理
        var requestContent = new StringContent(
            $$"""{ "file": { "display_name": "{{Guid.NewGuid()}}" } }""",
            Encoding.UTF8,
            "application/json");

        // リクエストメッセージの構築処理
        var request = new HttpRequestMessage(HttpMethod.Post, "/upload/v1beta/files")
           .AddGoogleApiKey(apiKey);
        request.Headers.Add(UploadProtocolHeader, ResumableProtocol);
        request.Headers.Add(UploadCommandHeader, "start");
        request.Headers.Add(UploadHeaderContentLengthHeader, fileSize.ToString());
        request.Headers.Add(UploadHeaderContentTypeHeader, mimeType);
        request.Content = requestContent;

        // セッション開始リクエストの送信処理
        var response = await _httpClient.SendAsync(request, token);
        await response.EnsureSuccessStatusCodeWithDetailAsync(ProviderName, token);

        // アップロード先URLの抽出および検証処理
        var uploadUrl = response.Headers.GetValues(UploadUrlHeader).FirstOrDefault();
        if (string.IsNullOrEmpty(uploadUrl))
        {
            throw new InvalidOperationException("GoogleからアップロードURLを取得できませんでした。レスポンスに必要なヘッダーが含まれていません。");
        }

        return uploadUrl;
    }

    /// <summary>
    /// ファイルデータの送信および確定処理
    /// </summary>
    private async Task<FileResource> UploadAndFinalizeAsync(string filePath, string mimeType, string uploadUrl, CancellationToken token)
    {
        // ストリームおよびコンテンツの生成処理
        await using var fileStream = FileStreamFactory.CreateAsyncReader(filePath);
        var uploadContent = new StreamContent(fileStream);
        uploadContent.Headers.ContentType = new MediaTypeHeaderValue(mimeType);

        // リクエストメッセージの構築処理
        var request = new HttpRequestMessage(HttpMethod.Post, uploadUrl);
        request.Options.Set(HttpOptionsKeys.SkipBodyLogging, true);
        request.Headers.Add(UploadCommandHeader, "upload, finalize");
        request.Headers.Add(UploadOffsetHeader, "0");
        request.Content = uploadContent;

        // データ送信リクエストの実行処理
        var response = await _httpClient.SendAsync(request, token);
        await response.EnsureSuccessStatusCodeWithDetailAsync(ProviderName, token);

        // レスポンスデータの解析および結果の返却処理
        var uploadFileResponse = await response.Content.ReadFromJsonAsync<UploadFileResponse>(AppJsonSerializerOptions.ApiCamelCase, token);
        if (uploadFileResponse?.File is null)
        {
            throw new InvalidOperationException("ファイルのアップロードは完了しましたが、API応答が無効かファイル情報が含まれていません。");
        }

        return uploadFileResponse.File;
    }

    /// <summary>
    /// アップロードレスポンスのデータ転送オブジェクト
    /// </summary>
    private class UploadFileResponse
    {
        /// <summary>
        /// ファイルリソース情報
        /// </summary>
        [JsonPropertyName("file")]
        public FileResource File { get; set; } = new();
    }

    /// <summary>
    /// ファイルの状態定義
    /// </summary>
    private static class FileState
    {
        /// <summary>
        /// 利用可能状態
        /// </summary>
        public const string Active = "ACTIVE";

        /// <summary>
        /// 処理失敗状態
        /// </summary>
        public const string Failed = "FAILED";
    }
}