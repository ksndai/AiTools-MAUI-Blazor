namespace AiTools.Services.Tts;

/// <summary>
/// Google Cloud TTS APIによる音声合成および管理処理
/// </summary>
public sealed class GoogleCloudTtsEngine(
    IGoogleCloudTtsApiClient apiClient,
    IRetryService retryService,
    IAudioEncoderService audioEncoderService) : ApiTtsEngineBase(retryService, audioEncoderService)
{
    /// <summary>
    /// 合成対象の言語コード
    /// </summary>
    const string LanguageCode = "ja-JP";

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
                var partChunks = GoogleCloudTtsTextChunker.SplitIntoChunks(part.ContentText);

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

            AppLog.Debug($"Google Cloud TTS 音声合成完了: {chunkJobs.Count}チャンク");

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
                tempFilePaths.Add(partTempPath);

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
                        TtsConstants.ChunkJoinCrossfadeDurationMs,
                        token);

                    // 結合元チャンクファイルのクリーンアップ処理
                    foreach (var chunkPath in chunkPaths)
                    {
                        FileHelper.DeleteFileSafe(chunkPath);
                    }
                }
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
            foreach (var path in tempFilePaths)
            {
                FileHelper.DeleteFileSafe(path);
            }
            throw;
        }
    }
}