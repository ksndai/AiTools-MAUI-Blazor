namespace AiTools.Services.Tts;

/// <summary>
/// Google Cloud TTS APIによる音声合成および管理処理
/// </summary>
public sealed partial class GoogleCloudTtsEngine(
    IGoogleCloudTtsApiClient apiClient,
    IWavTempManager wavTempManager) : ApiTtsEngineBase(wavTempManager)
{
    /// <summary>
    /// 合成対象の言語コード
    /// </summary>
    const string LanguageCode = "ja-JP";

    /// <summary>
    /// API制限の最大バイト数
    /// </summary>
    const int MaxApiBytes = 4500;

    /// <summary>
    /// 音声生データの生成および保存処理
    /// </summary>
    protected override async Task<List<string>> GenerateRawAudioFilesInternalAsync(
        TtsGenerationRequest request,
        CancellationToken token)
    {
        // チャンク合成ジョブおよび一時ファイル管理用変数の初期化
        var chunkJobs = new List<(string Chunk, string VoiceName, string ChunkTempPath)>();
        var partWorkItems = new List<(string VoiceName, List<string> ChunkPaths)>();
        var allChunkTempPaths = new List<string>();
        var tempFilePaths = new List<string>();

        try
        {
            foreach (var part in request.TextItems)
            {
                token.ThrowIfCancellationRequested();

                var voiceName = request.SpeakerVoiceMap[part.Speaker];

                // モデル特性に応じたSSMLデータの生成処理
                bool isChirp = IsChirpModel(voiceName);
                var partChunks = GenerateSsmlChunks(part.ContentText, isChirp);

                var chunkPaths = new List<string>();

                foreach (var chunk in partChunks)
                {
                    // 出力用一時ファイルのパス生成
                    string chunkTempPath = AudioPathHelper.GetRawPcmPath(AudioConstants.Prefixes.GttsChunk, Guid.NewGuid());
                    chunkPaths.Add(chunkTempPath);
                    allChunkTempPaths.Add(chunkTempPath);
                    chunkJobs.Add((chunk, voiceName, chunkTempPath));
                }

                partWorkItems.Add((voiceName, chunkPaths));
            }

            // 同時実行数を制限しつつ全ての音声合成処理を並列実行
            await Parallel.ForEachAsync(
                chunkJobs,
                new ParallelOptions
                {
                    MaxDegreeOfParallelism = ConcurrencyConstants.GoogleCloudTtsChunks,
                    CancellationToken = token
                },
                async (job, ct) =>
                {
                    await using var fs = FileStreamFactory.CreateAsyncWriter(job.ChunkTempPath);
                    await apiClient.SynthesizeSpeechAsync(
                        fs,
                        job.Chunk,
                        job.VoiceName,
                        TtsConstants.SampleRate,
                        LanguageCode,
                        ct);
                });

            token.ThrowIfCancellationRequested();

            // 同一話者内の複数チャンクに対する事前結合処理
            for (int i = 0; i < partWorkItems.Count; i++)
            {
                var (voiceName, chunkPaths) = partWorkItems[i];
                if (chunkPaths.Count == 0)
                {
                    continue;
                }

                // 話者ごとの中間結合先一時ファイルのパス生成
                string partTempPath = AudioPathHelper.GetRawPcmPath(AudioConstants.Prefixes.GttsMerged, Guid.NewGuid());

                if (chunkPaths.Count == 1)
                {
                    // 単一チャンクファイルの一時退避処理
                    FileHelper.DeleteFileSafe(partTempPath);
                    File.Move(chunkPaths[0], partTempPath);
                }
                else
                {
                    // 複数チャンクに対するクロスフェード結合処理
                    await AudioUtility.ConcatPcmFilesWithCrossfadeAsync(
                        chunkPaths,
                        partTempPath,
                        TtsConstants.SampleRate,
                        TtsConstants.Channels,
                        TtsConstants.ChunkJoinCrossfadeDurationMs);

                    // 結合元チャンクファイルのクリーンアップ処理
                    foreach (var chunkPath in chunkPaths)
                    {
                        FileHelper.DeleteFileSafe(chunkPath);
                    }
                }

                tempFilePaths.Add(partTempPath);
            }

            return tempFilePaths;
        }
        catch (Exception)
        {
            // 例外発生時の一時ファイル一括クリーンアップ処理
            foreach (var path in allChunkTempPaths)
            {
                FileHelper.DeleteFileSafe(path);
            }
            throw;
        }
    }

    /// <summary>
    /// API容量制限に対応したSSMLデータの生成および分割処理
    /// </summary>
    private static List<string> GenerateSsmlChunks(string text, bool isChirp)
    {
        var chunks = new List<string>();
        if (string.IsNullOrWhiteSpace(text))
        {
            return chunks;
        }

        // 段落単位への分割処理
        var normalizedText = NormalizeForSsml(text);
        var paragraphs = normalizedText.Split(["\n\n"], StringSplitOptions.RemoveEmptyEntries);

        var sb = new StringBuilder();
        sb.Append("<speak>");

        bool isInsideParagraph = false;

        foreach (var paragraph in paragraphs)
        {
            // 段落開始前の容量判定とバッファ確定処理
            if (!CheckCapacity(sb, "<p>", isInsideParagraph: false))
            {
                FlushChunk(chunks, sb, ref isInsideParagraph);
            }

            sb.Append("<p>");
            isInsideParagraph = true;

            // 文章単位への分割処理
            var sentences = SplitToSentences(paragraph);
            foreach (var sentence in sentences)
            {
                string ssmlSentence = ProcessSentence(sentence, isChirp);

                // 文章追加前の容量判定とバッファ確定処理
                if (!CheckCapacity(sb, ssmlSentence, isInsideParagraph: true))
                {
                    FlushChunk(chunks, sb, ref isInsideParagraph);

                    // 単一文の容量制限超過判定
                    if (!CheckCapacity(sb, ssmlSentence, isInsideParagraph: true))
                    {
                        throw new InvalidOperationException("1文が長すぎてAPI制限を超えています。適度に句読点を入れてください。");
                    }
                }

                sb.Append(ssmlSentence);
            }

            sb.Append("</p>");
            isInsideParagraph = false;
        }

        // 残存バッファの確定処理
        if (sb.Length > "<speak>".Length)
        {
            sb.Append("</speak>");
            chunks.Add(sb.ToString());
        }

        return chunks;
    }

    /// <summary>
    /// 閉じタグを含めた予定データサイズと制限値の比較判定
    /// </summary>
    private static bool CheckCapacity(StringBuilder sb, string textToAdd, bool isInsideParagraph)
    {
        // 判定対象データのサイズ算出
        int currentBytes = Encoding.UTF8.GetByteCount(sb.ToString());
        int addBytes = Encoding.UTF8.GetByteCount(textToAdd);

        // 終端タグを含めた合計サイズの算出
        int closingTagsBytes = Encoding.UTF8.GetByteCount("</speak>");
        if (isInsideParagraph)
        {
            closingTagsBytes += Encoding.UTF8.GetByteCount("</p>");
        }

        return (currentBytes + addBytes + closingTagsBytes) <= MaxApiBytes;
    }

    /// <summary>
    /// 現在のバッファデータの確定と新規バッファの初期化処理
    /// </summary>
    private static void FlushChunk(List<string> chunks, StringBuilder sb, ref bool isInsideParagraph)
    {
        // 進行中タグの閉鎖とデータの追加
        if (isInsideParagraph)
        {
            sb.Append("</p>");
        }
        sb.Append("</speak>");
        chunks.Add(sb.ToString());

        // コンテキスト情報を維持した新規バッファの生成
        sb.Clear();
        sb.Append("<speak>");

        if (isInsideParagraph)
        {
            sb.Append("<p>");
        }
    }

    /// <summary>
    /// エスケープ処理およびモデル特性に応じた制御タグの付与処理
    /// </summary>
    private static string ProcessSentence(string rawSentence, bool isChirp)
    {
        if (string.IsNullOrWhiteSpace(rawSentence))
        {
            return "";
        }

        // XML特殊文字のエスケープ処理
        string safeText = SecurityElement.Escape(rawSentence);

        // 特定モデル向けのポーズ制御付与（API制限対策も兼ねる）
        if (isChirp)
        {
            safeText = safeText.Replace("、", "、<break time=\"5ms\" strength=\"weak\" />");
        }

        return $"<s>{safeText}</s>";
    }

    /// <summary>
    /// 改行コードの統一および記号置換によるテキストの平準化処理
    /// </summary>
    private static string NormalizeForSsml(string text)
    {
        // 改行コードの統一処理
        string t = text.Replace("\r\n", "\n").Replace("\r", "\n");

        // 句読点直後の不要な改行の除去処理
        t = NewlineAfterPunctuationRegex().Replace(t, "");

        // 独立した改行の句読点化処理
        t = SingleNewlineRegex().Replace(t, "。");

        return t;
    }

    /// <summary>
    /// 句読点を基準とした文構成要素への分解処理
    /// </summary>
    private static IEnumerable<string> SplitToSentences(string text)
    {
        // 句読点によるテキスト分割および不要な空白の除去処理
        return SentenceSplitRegex().Split(text)
                                   .Select(s => s.Trim())
                                   .Where(s => !string.IsNullOrEmpty(s));
    }

    /// <summary>
    /// 音声モデル名称に基づく特性判定
    /// </summary>
    private static bool IsChirpModel(string voiceName) => voiceName is not null && voiceName.Contains("Chirp", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// 文末記号に後続する単一改行の検出用正規表現
    /// </summary>
    [GeneratedRegex(@"(?<=[。！？!?])\n(?!\n)")]
    private static partial Regex NewlineAfterPunctuationRegex();

    /// <summary>
    /// 連続しない独立した改行文字の検出用正規表現
    /// </summary>
    [GeneratedRegex(@"(?<!\n)\n(?!\n)")]
    private static partial Regex SingleNewlineRegex();

    /// <summary>
    /// 句読点位置での分割を行うための後方参照正規表現
    /// </summary>
    [GeneratedRegex(@"(?<=[。！？!?])")]
    private static partial Regex SentenceSplitRegex();
}