namespace AiTools.Services.Gemini;

/// <summary>
/// Gemini APIを利用したテキストおよび音声生成機能の提供
/// </summary>
public interface IGeminiService : IAiProvider
{
    /// <summary>
    /// 音声生成の実行
    /// </summary>
    Task GenerateSpeechToStreamAsync(
        TtsGenerationRequest request,
        Stream rawOutputStream,
        CancellationToken token = default);

    /// <summary>
    /// 音声データの文字起こし処理
    /// </summary>
    Task<string> TranscribeAudioAsync(
        SttGenerationRequest request,
        CancellationToken token = default);
}

/// <summary>
/// Interactions API を使用した Gemini サービスの具象実装
/// </summary>
public class GeminiService(
    ISettingsService settingsService,
    IGoogleFileService googleFileService,
    IGeminiApiClient apiClient) : IGeminiService
{
    /// <summary>
    /// APIキーの取得処理
    /// </summary>
    private string GetApiKey()
    {
        // 設定からのAPIキー取得と未設定チェック
        var keyFromSettings = settingsService.GetCurrentSettings().Ai.GeminiApiKey;
        if (string.IsNullOrWhiteSpace(keyFromSettings))
        {
            throw new InvalidOperationException("APIキー未設定");
        }

        return keyFromSettings;
    }

    /// <summary>
    /// Interactions API によるストリーミングテキスト生成
    /// </summary>
    public async Task<TextGenerationResult> GenerateTextAsync(TextGenerationRequest request, CancellationToken token = default)
    {
        var apiKey = GetApiKey();
        FileResource? uploadedFile = null;

        try
        {
            // ファイルの事前アップロード処理
            uploadedFile = await UploadFileIfNeededAsync(apiKey, request, token);

            // リクエストオブジェクトの構築
            var interactionRequest = GeminiRequestBuilder.BuildInteractionRequest(request, uploadedFile);

            var textSb = new StringBuilder();
            var thoughtSb = new StringBuilder();

            // ストリーミングによる応答の受信とテキスト・思考プロセスの集約
            await foreach (var streamEvent in apiClient.StreamCreateInteractionAsync(apiKey, interactionRequest, request.BodyCapture, token))
            {
                // イベントによる増分テキストの集約
                var delta = streamEvent.Delta;
                if (delta is not null)
                {
                    bool isNormalText = string.Equals(delta.Type, "text", StringComparison.OrdinalIgnoreCase);

                    bool isThinking = string.Equals(delta.Type, "thought_summary", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(delta.Type, "thought", StringComparison.OrdinalIgnoreCase);

                    string? chunkText = delta.Content?.Text ?? delta.Text;

                    if (!string.IsNullOrEmpty(chunkText))
                    {
                        if (isNormalText)
                        {
                            textSb.Append(chunkText);
                        }
                        else if (isThinking)
                        {
                            thoughtSb.Append(chunkText);
                        }
                    }
                }
            }

            var text = textSb.ToString();
            var thought = thoughtSb.Length > 0 ? thoughtSb.ToString() : null;

            return new TextGenerationResult(text, thought);
        }
        finally
        {
            // 一時ファイルの削除処理
            if (uploadedFile?.Name is not null)
            {
                await googleFileService.DeleteFileAsync(uploadedFile.Name, apiKey, CancellationToken.None);
            }
        }
    }

    /// <summary>
    /// ストリーミング形式による音声合成 (TTS) 生成
    /// </summary>
    public async Task GenerateSpeechToStreamAsync(
        TtsGenerationRequest request,
        Stream rawOutputStream,
        CancellationToken token = default)
    {
        // リクエストの構築
        var apiKey = GetApiKey();
        var interactionRequest = GeminiRequestBuilder.BuildSpeechConfig(request);

        // ストリーミングチャンクの受信と書き込み処理
        await foreach (var streamEvent in apiClient.StreamCreateInteractionAsync(apiKey, interactionRequest, null, token))
        {
            if (!string.IsNullOrEmpty(streamEvent.Delta?.Data))
            {
                byte[] chunkBytes = Convert.FromBase64String(streamEvent.Delta.Data);
                await rawOutputStream.WriteAsync(chunkBytes, token);
            }
        }

        // ストリームのフラッシュ処理
        await rawOutputStream.FlushAsync(token);
    }

    /// <summary>
    /// 音声データの文字起こし処理
    /// </summary>
    public async Task<string> TranscribeAudioAsync(
        SttGenerationRequest request,
        CancellationToken token = default)
    {
        var apiKey = GetApiKey();

        var aiSettings = settingsService.GetCurrentSettings().Ai;
        var modelName = aiSettings.SelectedGeminiSttModel;

        if (string.IsNullOrWhiteSpace(modelName))
        {
            throw new InvalidOperationException($"{AiModelLabels.SttModel}未設定");
        }

        // モデル名の解決
        request = request with { ModelName = modelName };

        FileResource? uploadedFile = null;

        try
        {
            uploadedFile = await googleFileService.UploadFileAsync(request.FilePath, request.MimeType, apiKey, token);
            await googleFileService.WaitForFileToBeActiveAsync(uploadedFile.Name, apiKey, token);

            var interactionRequest = GeminiRequestBuilder.BuildTranscriptionRequest(request, uploadedFile.Uri);
            var allAnnotations = new List<InteractionAnnotation>();
            var textSb = new StringBuilder();

            await foreach (var streamEvent in apiClient.StreamCreateInteractionAsync(apiKey, interactionRequest, capture: null, token))
            {
                var delta = streamEvent.Delta;
                if (delta is not null)
                {
                    if (delta.Annotations is { Count: > 0 })
                    {
                        allAnnotations.AddRange(delta.Annotations);
                    }

                    if (string.Equals(delta.Type, "text", StringComparison.OrdinalIgnoreCase))
                    {
                        string? chunkText = delta.Content?.Text ?? delta.Text;
                        if (!string.IsNullOrEmpty(chunkText))
                        {
                            textSb.Append(chunkText);
                        }
                    }
                }
            }

            return allAnnotations.Count > 0
                ? allAnnotations.FormatTranscript()
                : textSb.ToString().Trim();
        }
        finally
        {
            if (uploadedFile?.Name is not null)
            {
                await googleFileService.DeleteFileAsync(uploadedFile.Name, apiKey, CancellationToken.None);
            }
        }
    }

    /// <summary>
    /// 必要に応じたファイルのアップロード処理
    /// </summary>
    private async Task<FileResource?> UploadFileIfNeededAsync(string apiKey, TextGenerationRequest args, CancellationToken token)
    {
        string? filePath = null;
        string? mimeType = null;

        // アップロード用データの抽出処理
        if (args.ContentToUpload is AudioContent audioContent)
        {
            filePath = audioContent.FilePath;
            mimeType = audioContent.MimeType;
        }

        // ファイルのアップロードと有効化処理
        if (!string.IsNullOrEmpty(filePath) && !string.IsNullOrEmpty(mimeType))
        {
            var uploadedFile = await googleFileService.UploadFileAsync(filePath, mimeType, apiKey, token);
            await googleFileService.WaitForFileToBeActiveAsync(uploadedFile.Name, apiKey, token);
            return uploadedFile;
        }

        return null;
    }
}