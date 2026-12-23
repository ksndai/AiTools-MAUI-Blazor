namespace AiTools.Share.Utilities;

/// <summary>
/// 音声ファイルの編集および変換処理の提供
/// </summary>
public static class AudioUtility
{
    /// <summary>
    /// 複数のPCM（またはWAV）ファイルの等パワークロスフェードによる結合処理
    /// </summary>
    public static async Task ConcatPcmFilesWithCrossfadeAsync(
        List<string> sourcePaths,
        string destPath,
        int sampleRate,
        int channels,
        int fadeMs)
    {
        // 入力ソースの存在確認
        if (sourcePaths is not { Count: > 0 })
        {
            return;
        }

        // 音声パラメータに基づく計算処理
        int bytesPerFrame = channels * sizeof(short);
        int fadeFrames = (int)((long)sampleRate * fadeMs / AudioFormatConstants.MillisecondsPerSecond);
        int fadeBytes = fadeFrames * bytesPerFrame;

        // 適切なバッファサイズの算出
        int ioBufferSize = (AudioFormatConstants.BaseIoBufferSize / bytesPerFrame) * bytesPerFrame;
        if (ioBufferSize == 0)
        {
            ioBufferSize = bytesPerFrame;
        }

        // 各種処理バッファの確保
        byte[] lastBytesBuffer = ArrayPool<byte>.Shared.Rent(fadeBytes);
        byte[] nextBytesBuffer = ArrayPool<byte>.Shared.Rent(fadeBytes);
        byte[] copyBuffer = ArrayPool<byte>.Shared.Rent(ioBufferSize);

        try
        {
            // 出力ストリームの生成
            await using var destStream = FileStreamFactory.CreateAsyncReadWriter(destPath);

            // 対象ファイルの順次結合処理
            for (int i = 0; i < sourcePaths.Count; i++)
            {
                var srcPath = sourcePaths[i];
                await using var srcStream = FileStreamFactory.CreateAsyncReader(srcPath);

                // WAVヘッダー検知と純粋なPCMデータ長の算出
                int headerSize = await DetectWavHeaderAsync(srcStream);
                long pcmDataLength = srcStream.Length - headerSize;

                // 読み込み順序に応じたストリームの追加
                if (i == 0)
                {
                    // 初回ファイルの内容コピー
                    await CopyStreamInternalAsync(srcStream, destStream, copyBuffer);
                    await destStream.FlushAsync();
                }
                else
                {
                    // クロスフェードを用いた追記処理
                    await AppendSourceWithCrossfadeAsync(
                        srcStream, pcmDataLength, destStream, fadeFrames, bytesPerFrame, channels,
                        lastBytesBuffer, nextBytesBuffer, copyBuffer);
                }
            }
        }
        finally
        {
            // 共有バッファの返却
            ArrayPool<byte>.Shared.Return(lastBytesBuffer);
            ArrayPool<byte>.Shared.Return(nextBytesBuffer);
            ArrayPool<byte>.Shared.Return(copyBuffer);
        }
    }

    /// <summary>
    /// クロスフェードを適用したソースファイルの追記処理
    /// </summary>
    private static async Task AppendSourceWithCrossfadeAsync(
        FileStream srcStream,
        long srcPcmLength,
        FileStream destStream,
        int fadeFrames,
        int bytesPerFrame,
        int channels,
        byte[] lastBytesBuffer,
        byte[] nextBytesBuffer,
        byte[] copyBuffer)
    {
        // 処理対象のフレーム数およびバイト数の算出
        long destFrames = destStream.Length / bytesPerFrame;
        long srcFrames = srcPcmLength / bytesPerFrame;
        int actualFadeFrames = (int)Math.Min(fadeFrames, Math.Min(destFrames, srcFrames));
        int actualFadeBytes = actualFadeFrames * bytesPerFrame;

        // クロスフェード合成処理の実行条件判定
        if (actualFadeBytes > 0 && destStream.Length >= actualFadeBytes)
        {
            // 合成対象データのシーク処理
            long overlapWritePos = destStream.Length - actualFadeBytes;
            destStream.Seek(overlapWritePos, SeekOrigin.Begin);

            // メモリ領域へのバッファ割り当て
            Memory<byte> lastMemory = lastBytesBuffer.AsMemory(0, actualFadeBytes);
            Memory<byte> nextMemory = nextBytesBuffer.AsMemory(0, actualFadeBytes);

            // 対象データの完全読み込み
            await destStream.ReadExactlyAsync(lastMemory);
            await srcStream.ReadExactlyAsync(nextMemory);

            // サンプルデータへのキャスト処理
            var lastSamples = MemoryMarshal.Cast<byte, short>(lastMemory.Span);
            var nextSamples = MemoryMarshal.Cast<byte, short>(nextMemory.Span);

            // 波形の等パワー合成処理
            ApplyCrossfade(lastSamples, nextSamples, actualFadeFrames, channels);

            // 合成データの書き戻し処理
            destStream.Seek(overlapWritePos, SeekOrigin.Begin);
            await destStream.WriteAsync(nextMemory);
        }

        // 残余データのコピーと出力
        await CopyStreamInternalAsync(srcStream, destStream, copyBuffer);
        await destStream.FlushAsync();
    }

    /// <summary>
    /// 等パワークロスフェードによる波形の合成処理
    /// </summary>
    private static void ApplyCrossfade(ReadOnlySpan<short> lastSamples, Span<short> nextSamples, int actualFadeFrames, int channels)
    {
        // 時間経過に応じたゲイン調整と合成
        for (int f = 0; f < actualFadeFrames; f++)
        {
            // 比率に基づく各ソースの適用ゲイン算出
            float ratio = (float)f / actualFadeFrames;
            float gainB = (float)Math.Sqrt(ratio);
            float gainA = (float)Math.Sqrt(1.0f - ratio);
            int frameOffset = f * channels;

            // 各チャンネルにおける音声信号の合成
            for (int c = 0; c < channels; c++)
            {
                int idx = frameOffset + c;
                float valA = lastSamples[idx];
                float valB = nextSamples[idx];
                float combined = (valA * gainA) + (valB * gainB);
                combined = combined >= 0f ? combined + AudioFormatConstants.RoundingOffset : combined - AudioFormatConstants.RoundingOffset;
                nextSamples[idx] = (short)Math.Clamp(combined, short.MinValue, short.MaxValue);
            }
        }
    }

    /// <summary>
    /// ストリーム間のデータコピー処理
    /// </summary>
    private static async Task CopyStreamInternalAsync(Stream source, Stream destination, byte[] buffer)
    {
        int bytesRead;
        // ストリームデータの順次転送
        while ((bytesRead = await source.ReadAsync(buffer.AsMemory(0, buffer.Length)).ConfigureAwait(false)) > 0)
        {
            await destination.WriteAsync(buffer.AsMemory(0, bytesRead));
        }
    }

    /// <summary>
    /// 音声データの加工処理および別ファイルへの非同期出力処理
    /// </summary>
    public static async Task ProcessPcmFileAsync(
        string sourcePcmPath,
        string destinationPcmPath,
        int sampleRate,
        int channels,
        int fadeInMs,
        int fadeOutMs,
        int trimStartMs,
        int trimEndMs,
        CancellationToken token)
    {
        // 出力先ディレクトリの存在確認と自動生成
        var dir = Path.GetDirectoryName(destinationPcmPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        // 入出力ストリームの初期化
        await using var srcStream = FileStreamFactory.CreateAsyncReader(sourcePcmPath);
        await using var destStream = FileStreamFactory.CreateAsyncWriter(destinationPcmPath);

        // 各種フレーム数およびパラメータの算出
        long totalSampleBytes = srcStream.Length;
        long totalSamples = totalSampleBytes / sizeof(short);
        long totalFrames = totalSamples / channels;

        int trimStartFrames = (int)((long)sampleRate * trimStartMs / AudioFormatConstants.MillisecondsPerSecond);
        int trimEndFrames = (int)((long)sampleRate * trimEndMs / AudioFormatConstants.MillisecondsPerSecond);
        int fadeInFrames = (int)((long)sampleRate * fadeInMs / AudioFormatConstants.MillisecondsPerSecond);
        int fadeOutFrames = (int)((long)sampleRate * fadeOutMs / AudioFormatConstants.MillisecondsPerSecond);

        long validStartFrame = trimStartFrames;
        long validEndFrame = Math.Max(validStartFrame, totalFrames - trimEndFrames);
        long validDurationFrames = validEndFrame - validStartFrame;

        // フェードフレーム数の妥当性検証と補正
        if (fadeInFrames + fadeOutFrames > validDurationFrames)
        {
            if (validDurationFrames <= 0)
            {
                fadeInFrames = 0;
                fadeOutFrames = 0;
            }
            else
            {
                float ratio = (float)fadeInFrames / (fadeInFrames + fadeOutFrames);
                fadeInFrames = (int)(validDurationFrames * ratio);
                fadeOutFrames = (int)(validDurationFrames * (1f - ratio));
            }
        }

        // 最適なバッファサイズとフレームあたりバイト数の算出
        int bytesPerFrame = channels * sizeof(short);
        int ioBufferSize = AudioFormatConstants.BaseIoBufferSize / bytesPerFrame * bytesPerFrame;
        if (ioBufferSize == 0)
        {
            ioBufferSize = bytesPerFrame;
        }

        // 各種処理用バッファの確保
        byte[] ioBuffer = ArrayPool<byte>.Shared.Rent(ioBufferSize);
        byte[] processBuffer = ArrayPool<byte>.Shared.Rent(ioBufferSize);

        try
        {
            // 開始部分への無音データの追加
            int silenceStartFrames = (int)((long)sampleRate * TtsConstants.AddSilenceStartMs / AudioFormatConstants.MillisecondsPerSecond);
            await WriteSilenceToStreamAsync(destStream, silenceStartFrames * channels, token);

            long currentFrame = 0;
            int bytesRead;
            int leftoverBytes = 0;

            // メイン音声データに対する加工および書き込みループ
            while (true)
            {
                bytesRead = await srcStream.ReadAsync(ioBuffer.AsMemory(leftoverBytes, ioBuffer.Length - leftoverBytes), token);
                int totalAvailableBytes = leftoverBytes + bytesRead;
                if (totalAvailableBytes == 0)
                {
                    break;
                }

                // 非同期処理の中断確認
                token.ThrowIfCancellationRequested();

                // 有効フレームデータの抽出とサンプルへのキャスト
                int completeFrameBytes = (totalAvailableBytes / bytesPerFrame) * bytesPerFrame;
                var inputSamples = MemoryMarshal.Cast<byte, short>(ioBuffer.AsSpan(0, completeFrameBytes));

                // 出力バッファ領域へのキャスト
                var outputSamples = MemoryMarshal.Cast<byte, short>(processBuffer.AsSpan());

                // ゲインおよびフェード調整の適用
                int processedSamples = ProcessSamples(
                    inputSamples, outputSamples, channels,
                    ref currentFrame, validStartFrame, validEndFrame, fadeInFrames, fadeOutFrames);

                // 加工済みデータのストリーム出力
                if (processedSamples > 0)
                {
                    int processedBytesCount = processedSamples * sizeof(short);
                    await destStream.WriteAsync(processBuffer.AsMemory(0, processedBytesCount), token);
                }

                // フレーム未満の残余データの次回処理への繰り越し
                leftoverBytes = totalAvailableBytes - completeFrameBytes;
                if (leftoverBytes > 0)
                {
                    ioBuffer.AsSpan(completeFrameBytes, leftoverBytes).CopyTo(ioBuffer.AsSpan());
                }

                // 読み込み完了判定
                if (bytesRead == 0)
                {
                    break;
                }
            }

            // 終了部分への無音データの追加
            int silenceEndFrames = (int)((long)sampleRate * TtsConstants.AddSilenceEndMs / AudioFormatConstants.MillisecondsPerSecond);
            await WriteSilenceToStreamAsync(destStream, silenceEndFrames * channels, token);
        }
        finally
        {
            // 使用済みバッファの返却
            ArrayPool<byte>.Shared.Return(ioBuffer);
            ArrayPool<byte>.Shared.Return(processBuffer);
        }
    }

    /// <summary>
    /// 指定サンプル数分の無音データのストリームへの非同期出力処理
    /// </summary>
    private static async Task WriteSilenceToStreamAsync(Stream destination, int silenceSamples, CancellationToken token)
    {
        // 処理要否の判定
        if (silenceSamples <= 0)
        {
            return;
        }

        // 無音データ生成バッファの初期化
        int bytesToWrite = silenceSamples * sizeof(short);
        int bufferSize = Math.Min(AudioFormatConstants.BaseIoBufferSize, bytesToWrite);
        byte[] tempBuffer = ArrayPool<byte>.Shared.Rent(bufferSize);
        Array.Clear(tempBuffer, 0, tempBuffer.Length);

        try
        {
            // 指定バイト数の無音データの順次書き込み
            int remaining = bytesToWrite;
            while (remaining > 0)
            {
                int chunk = Math.Min(remaining, tempBuffer.Length);
                await destination.WriteAsync(tempBuffer.AsMemory(0, chunk), token);
                remaining -= chunk;
            }
        }
        finally
        {
            // 処理バッファの返却
            ArrayPool<byte>.Shared.Return(tempBuffer);
        }
    }

    /// <summary>
    /// 音声データに対するフェードの適用処理
    /// </summary>
    private static int ProcessSamples(
        ReadOnlySpan<short> inputSamples,
        Span<short> outputBuffer,
        int channels,
        ref long currentFrame,
        long validStartFrame,
        long validEndFrame,
        int fadeInFrames,
        int fadeOutFrames)
    {
        int inputIdx = 0;
        int outputIdx = 0;

        // 全サンプルの順次スキャンと音量補正
        while (inputIdx < inputSamples.Length)
        {
            // 有効区間内データの加工と抽出
            if (currentFrame >= validStartFrame && currentFrame < validEndFrame)
            {
                // 現在フレームに適用するトータルゲインの算出
                float totalGain = ComputeTotalGain(currentFrame, validStartFrame, validEndFrame, fadeInFrames, fadeOutFrames);

                // 各チャンネルへの適用ゲインの反映
                for (int c = 0; c < channels; c++)
                {
                    float val = inputSamples[inputIdx + c] * totalGain;
                    outputBuffer[outputIdx + c] = (short)Math.Clamp(
                        val >= 0f ? val + AudioFormatConstants.RoundingOffset : val - AudioFormatConstants.RoundingOffset,
                        short.MinValue,
                        short.MaxValue);
                }
                outputIdx += channels;
            }

            inputIdx += channels;
            currentFrame++;
        }
        return outputIdx;
    }

    /// <summary>
    /// 加工済みPCMファイルからOpus形式への非同期エンコードおよび書き込み処理
    /// </summary>
    public static async Task EncodePcmFileToOpusAsync(
        string processedPcmPath,
        Stream destinationOpusStream,
        int sampleRate,
        int channels,
        int opusBitrate,
        int opusComplexity,
        CancellationToken token)
    {
        // 読み込みストリームおよび各種オブジェクトの初期化
        await using var srcStream = FileStreamFactory.CreateAsyncReader(processedPcmPath);

        IOpusEncoder encoder = CreateOpusEncoder(sampleRate, channels, opusBitrate, opusComplexity);
        var writer = new OpusOggWriteStream(encoder, destinationOpusStream);

        // フレーム計算に必要な各種パラメータの算出
        int frameSamplesPerChannel = sampleRate * AudioFormatConstants.OpusFrameMs / AudioFormatConstants.MillisecondsPerSecond;
        int frameSamplesTotal = frameSamplesPerChannel * channels;
        int frameBytesTotal = frameSamplesTotal * sizeof(short);

        // 読み込み頻度を下げるための拡大I/Oバッファサイズの算出
        const int FrameMultiplier = 32;
        int ioBufferSize = frameBytesTotal * FrameMultiplier;

        // エンコード処理およびI/Oバッファの確保
        byte[] ioBuffer = ArrayPool<byte>.Shared.Rent(ioBufferSize);
        short[] encoderBuffer = ArrayPool<short>.Shared.Rent(frameSamplesTotal);

        try
        {
            int bytesRead;
            int leftoverBytes = 0;

            // ソースデータの順次読み込みと符号化
            while (true)
            {
                // キャンセル要求の有無確認
                token.ThrowIfCancellationRequested();

                // 拡大バッファによる一括読み込み処理
                bytesRead = await srcStream.ReadAsync(ioBuffer.AsMemory(leftoverBytes, ioBuffer.Length - leftoverBytes), token);
                int totalAvailableBytes = leftoverBytes + bytesRead;
                if (totalAvailableBytes == 0)
                {
                    break;
                }

                // 処理可能な完全フレーム数の算出
                int completeFrames = totalAvailableBytes / frameBytesTotal;
                int completeBytes = completeFrames * frameBytesTotal;

                // 各フレームの順次エンコードとパケット出力
                for (int i = 0; i < completeFrames; i++)
                {
                    int offset = i * frameBytesTotal;
                    var frameSpan = ioBuffer.AsSpan(offset, frameBytesTotal);
                    var frameSamples = MemoryMarshal.Cast<byte, short>(frameSpan);

                    frameSamples.CopyTo(encoderBuffer);
                    writer.WriteSamples(encoderBuffer, 0, frameSamplesTotal);
                }

                // 未満データの次回処理への繰り越し
                leftoverBytes = totalAvailableBytes - completeBytes;
                if (leftoverBytes > 0)
                {
                    ioBuffer.AsSpan(completeBytes, leftoverBytes).CopyTo(ioBuffer.AsSpan());
                }

                // 読み込み完了の最終判定
                if (bytesRead == 0)
                {
                    break;
                }
            }

            // 最終残余データに対するパディングとエンコード処理
            if (leftoverBytes > 0)
            {
                int leftoverSamples = leftoverBytes / sizeof(short);
                var leftoverSpan = ioBuffer.AsSpan(0, leftoverBytes);
                var frameSamples = MemoryMarshal.Cast<byte, short>(leftoverSpan);

                frameSamples.CopyTo(encoderBuffer.AsSpan(0, leftoverSamples));
                encoderBuffer.AsSpan(leftoverSamples..frameSamplesTotal).Clear();
                writer.WriteSamples(encoderBuffer, 0, frameSamplesTotal);
            }
        }
        finally
        {
            // 処理用共有バッファの返却
            ArrayPool<byte>.Shared.Return(ioBuffer);
            ArrayPool<short>.Shared.Return(encoderBuffer);
        }

        // ストリームの終端処理
        writer.Finish();
    }

    /// <summary>
    /// Opusエンコーダーの生成および各種初期設定
    /// </summary>
    private static IOpusEncoder CreateOpusEncoder(int sampleRate, int channels, int bitrate, int complexity)
    {
        // 構成パラメータに基づくエンコーダーの初期化
        IOpusEncoder encoder = OpusCodecFactory.CreateEncoder(sampleRate, channels);
        encoder.Bitrate = bitrate;
        encoder.Complexity = complexity;
        encoder.UseVBR = true;
        return encoder;
    }

    /// <summary>
    /// 再生位置に応じた適用ゲインの算出処理
    /// </summary>
    private static float ComputeTotalGain(
        long currentFrame,
        long validStartFrame,
        long validEndFrame,
        int fadeInFrames,
        int fadeOutFrames)
    {
        // フェードイン区間の倍率算出
        float fadeInGain = 1.0f;
        if (fadeInFrames > 0 && currentFrame < validStartFrame + fadeInFrames)
        {
            fadeInGain = (float)(currentFrame - validStartFrame) / fadeInFrames;
        }

        // フェードアウト区間の倍率算出
        float fadeOutGain = 1.0f;
        if (fadeOutFrames > 0 && currentFrame >= validEndFrame - fadeOutFrames)
        {
            fadeOutGain = (float)(validEndFrame - currentFrame) / fadeOutFrames;
        }

        return fadeInGain * fadeOutGain;
    }

    /// <summary>
    /// 生PCMファイルからWAV形式への非同期変換処理
    /// </summary>
    public static async Task ConvertRawPcmToWavAsync(
        string rawPcmPath,
        string wavPath,
        int sampleRate,
        int channels)
    {
        // 出力先フォルダの存在検証と生成
        var dir = Path.GetDirectoryName(wavPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        // 入力データのサイズ検証とRIFF仕様制約のチェック
        await using var rawStream = FileStreamFactory.CreateAsyncUnbufferedReader(rawPcmPath);
        long totalSampleBytes = rawStream.Length;

        long fileSize = totalSampleBytes + AudioFormatConstants.RiffHeaderSize - AudioFormatConstants.RiffSizeOffset;
        if (fileSize is > uint.MaxValue)
        {
            throw new NotSupportedException("PCMファイルのサイズが大きすぎるため、標準のWAV形式（4GB制限）に変換できません。");
        }

        // 音声データ実体部分のシークとコピー
        await using var wavStream = FileStreamFactory.CreateAsyncWriter(wavPath);

        wavStream.Seek(AudioFormatConstants.RiffHeaderSize, SeekOrigin.Begin);
        await rawStream.CopyToAsync(wavStream);

        // 構築したWAVヘッダー情報の追記
        wavStream.Seek(0, SeekOrigin.Begin);
        WriteWavHeader(wavStream, sampleRate, channels, totalSampleBytes);

        await wavStream.FlushAsync();
    }

    /// <summary>
    /// WAVヘッダー情報の生成および書き込み処理
    /// </summary>
    public static void WriteWavHeader(Stream stream, int sampleRate, int channels, long totalSampleBytes)
    {
        // スタック上へのヘッダー領域確保
        Span<byte> span = stackalloc byte[AudioFormatConstants.RiffHeaderSize];

        // 各種ヘッダー構造用パラメータの算出
        long fileSize = totalSampleBytes + AudioFormatConstants.RiffHeaderSize - AudioFormatConstants.RiffSizeOffset;
        int byteRate = sampleRate * channels * AudioFormatConstants.BytesPerSample;
        ushort blockAlign = (ushort)(channels * AudioFormatConstants.BytesPerSample);

        // RIFFコンテナ情報の配置
        "RIFF"u8.CopyTo(span[0..4]);
        BinaryPrimitives.WriteUInt32LittleEndian(span[4..8], (uint)fileSize);
        "WAVE"u8.CopyTo(span[8..12]);

        // フォーマットチャンク情報の配置
        "fmt "u8.CopyTo(span[12..16]);
        BinaryPrimitives.WriteInt32LittleEndian(span[16..20], AudioFormatConstants.FmtChunkSize);
        BinaryPrimitives.WriteUInt16LittleEndian(span[20..22], AudioFormatConstants.WaveFormatPcm);
        BinaryPrimitives.WriteUInt16LittleEndian(span[22..24], (ushort)channels);
        BinaryPrimitives.WriteInt32LittleEndian(span[24..28], sampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(span[28..32], byteRate);
        BinaryPrimitives.WriteUInt16LittleEndian(span[32..34], blockAlign);
        BinaryPrimitives.WriteUInt16LittleEndian(span[34..36], AudioFormatConstants.BitsPerSample16);

        // データチャンク情報の配置
        "data"u8.CopyTo(span[36..40]);
        BinaryPrimitives.WriteUInt32LittleEndian(span[40..44], (uint)totalSampleBytes);

        // ストリームへの一括書き込み
        stream.Write(span);
    }

    /// <summary>
    /// ストリームの先頭からWAVヘッダーを検出し、PCMデータの先頭位置にシークします。
    /// </summary>
    private static async Task<int> DetectWavHeaderAsync(Stream stream)
    {
        // シーク可否判定と最小サイズチェック
        bool canSeek = stream.CanSeek;
        if (canSeek && stream.Length < 12)
        {
            return 0;
        }

        // シグネチャ確認用テンポラリバッファの確保
        byte[] rentedBuffer = ArrayPool<byte>.Shared.Rent(12);
        Memory<byte> memoryBuffer = rentedBuffer.AsMemory(0, 12);

        try
        {
            // シーク可能ストリームの初期位置復帰
            if (canSeek)
            {
                stream.Position = 0;
            }

            int totalRead = 0;
            // 識別用の先頭12バイトの読み込み
            while (totalRead < 12)
            {
                int read = await stream.ReadAsync(memoryBuffer[totalRead..]);
                if (read == 0)
                {
                    break;
                }
                totalRead += read;
            }

            // データ不足時のフォールバック処理
            if (totalRead < 12)
            {
                if (canSeek)
                {
                    stream.Position = 0;
                }
                return 0;
            }

            // バッファの評価領域確定
            ReadOnlySpan<byte> span = memoryBuffer.Span;

            // 各種識別マジックナンバーの比較判定
            bool isWav = span[0..4].SequenceEqual("RIFF"u8) &&
                         span[8..12].SequenceEqual("WAVE"u8);

            // 判別結果に応じたシーク位置の確定と残余データのスキップ
            if (isWav)
            {
                if (canSeek)
                {
                    stream.Position = AudioFormatConstants.RiffHeaderSize;
                }
                else
                {
                    // 未読ヘッダー部分の読み飛ばし
                    byte[] skipBuffer = ArrayPool<byte>.Shared.Rent(32);
                    try
                    {
                        int remainingSkip = 32;
                        while (remainingSkip > 0)
                        {
                            int read = await stream.ReadAsync(skipBuffer.AsMemory(0, remainingSkip));
                            if (read == 0)
                            {
                                throw new InvalidDataException("WAVヘッダーが不正、または途中で途切れています。");
                            }
                            remainingSkip -= read;
                        }
                    }
                    finally
                    {
                        ArrayPool<byte>.Shared.Return(skipBuffer);
                    }
                }
                return AudioFormatConstants.RiffHeaderSize;
            }
            else
            {
                // 生PCMデータ判断時の巻き戻し処理
                if (canSeek)
                {
                    stream.Position = 0;
                }
                else
                {
                    throw new NotSupportedException("シーク不可能なストリームでRAW PCMの巻き戻しはできません。");
                }
                return 0;
            }
        }
        finally
        {
            // レンタルバッファの回収
            ArrayPool<byte>.Shared.Return(rentedBuffer);
        }
    }
}
