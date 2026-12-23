namespace AiTools.Services.Gemini;

/// <summary>
/// Interactions APIのリクエストデータ構築クラス
/// </summary>
public static class GeminiRequestBuilder
{
    /// <summary>
    /// テキスト生成リクエストの構築処理
    /// </summary>
    public static InteractionRequest BuildInteractionRequest(
        TextGenerationRequest request,
        FileResource? uploadedFileResource)
    {
        var inputItems = new List<InteractionInputItem>();
        var initialTurnContent = new List<InteractionContentBlock>();

        // マルチモーダル入力データの追加処理
        if (uploadedFileResource is not null)
        {
            var mime = uploadedFileResource.MimeType;
            var slashIndex = mime.IndexOf('/');
            string type = slashIndex > 0 ? mime[..slashIndex] : throw new InvalidOperationException("無効なMIMEタイプです。");

            initialTurnContent.Add(new InteractionContentBlock
            {
                Type = type,
                Uri = uploadedFileResource.Uri,
                MimeType = uploadedFileResource.MimeType
            });
        }
        else if (request.ContentToUpload is YouTubeUrlContent urlContent)
        {
            initialTurnContent.Add(new InteractionContentBlock
            {
                Type = "video",
                Uri = urlContent.Url
            });
        }

        // 対話履歴およびプロンプトの追加処理
        for (int i = 0; i < request.ChatHistory.Count; i++)
        {
            var turn = request.ChatHistory[i];
            var stepType = turn.Role == ChatRole.Model ? "model_output" : "user_input";

            var contentBlocks = new List<InteractionContentBlock>();

            // 最初のユーザーターンの場合、メディアコンテンツを先頭に含める
            if (i == 0 && initialTurnContent.Count > 0 && turn.Role == ChatRole.User)
            {
                contentBlocks.AddRange(initialTurnContent);
                initialTurnContent.Clear();
            }

            contentBlocks.Add(new InteractionContentBlock
            {
                Type = "text",
                Text = turn.Message
            });

            inputItems.Add(new InteractionInputItem
            {
                Type = stepType,
                Content = contentBlocks
            });
        }

        // メディアのみがある場合のフォールバック
        if (initialTurnContent.Count > 0)
        {
            inputItems.Add(new InteractionInputItem
            {
                Type = "user_input",
                Content = initialTurnContent
            });
        }

        // 生成オプションおよび出力形式の設定処理
        var config = new InteractionGenerationConfig
        {
            ThinkingLevel = request.ThinkingLevel?.ToApiString(),
            ThinkingSummaries = "auto"
        };

        InteractionResponseFormat? responseFormat = null;
        if (request.Schema is not null)
        {
            responseFormat = new InteractionResponseFormat
            {
                Type = "text",
                MimeType = "application/json",
                Schema = request.Schema
            };
        }

        // リクエストオブジェクトの構築処理
        return new()
        {
            Model = request.ModelName,
            Input = inputItems,
            SystemInstruction = string.IsNullOrEmpty(request.SystemPrompt) ? null : request.SystemPrompt,
            ResponseFormat = responseFormat,
            GenerationConfig = config,
            Store = false,
            Stream = true
        };
    }

    /// <summary>
    /// 音声生成リクエストの構築処理
    /// </summary>
    public static InteractionRequest BuildSpeechConfig(TtsGenerationRequest request)
    {
        // パラメータ検証処理
        if (string.IsNullOrEmpty(request.ModelName))
        {
            throw new InvalidOperationException("モデルが指定されていません。");
        }

        bool isMultiSpeaker = request.SpeakerVoiceMap.Count > 1;
        var contentBlocks = new List<InteractionContentBlock>();

        foreach (var item in request.TextItems)
        {
            if (string.IsNullOrWhiteSpace(item.ContentText))
            {
                continue;
            }

            var block = new InteractionContentBlock
            {
                Type = "text",
                Text = item.ContentText,
                Annotations =
                [
                    new InteractionAnnotation
                    {
                        Type = "speech_metadata",
                        Speaker = item.Speaker.ToString()
                    }
                ]
            };

            contentBlocks.Add(block);
        }

        var inputItems = new List<InteractionInputItem>
        {
            new()
            {
                Type = "user_input",
                Content = contentBlocks
            }
        };

        SpeechConfigValue speechConfig = isMultiSpeaker
            ? new MultiSpeakerSpeechConfig
            {
                Speakers = request.SpeakerVoiceMap.Select(kvp => new SpeechConfigItem
                {
                    Speaker = kvp.Key.ToString(),
                    Voice = kvp.Value
                }).ToList()
            }
            : new List<SpeechConfigItem>
            {
                new() { Voice = request.SpeakerVoiceMap.Values.First() }
            };

        // リクエストオブジェクトの構築処理
        return new InteractionRequest
        {
            Model = request.ModelName,
            Input = inputItems,
            ResponseFormat = new InteractionResponseFormat
            {
                Type = "audio"
            },
            GenerationConfig = new InteractionGenerationConfig
            {
                SpeechConfig = speechConfig
            },
            Store = false,
            Stream = true
        };
    }

    /// <summary>
    /// 文字起こしリクエストの構築処理
    /// </summary>
    public static InteractionRequest BuildTranscriptionRequest(SttGenerationRequest request, string fileUri)
    {
        TranscriptionMode mode = request.TranscriptionMode == GeminiTranscriptionMode.Smart
            ? "smart"
            : new VerbatimDiarizationMode();

        return new InteractionRequest
        {
            Model = request.ModelName,
            Input =
            [
                new InteractionInputItem
                {
                    Type = "audio",
                    Uri = fileUri,
                    MimeType = request.MimeType
                }
            ],
            GenerationConfig = new InteractionGenerationConfig
            {
                TranscriptionConfig = new InteractionTranscriptionConfig
                {
                    Mode = mode
                }
            },
            Store = false,
            Stream = true
        };
    }
}