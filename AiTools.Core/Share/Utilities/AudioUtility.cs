namespace AiTools.Core.Share.Utilities;

/// <summary>
/// PCMおよびWAV音声ファイルの編集・変換処理の提供
/// </summary>
public static class AudioUtility
{
    /// <summary>
    /// WAVデータからのヘッダー除去および生PCMデータの抽出
    /// </summary>
    public static ReadOnlyMemory<byte> ExtractPcmData(ReadOnlyMemory<byte> audioData)
    {
        ReadOnlySpan<byte> span = audioData.Span;

        // RIFF/WAVEヘッダーの有無確認
        if (span.Length < 12 ||
            !span[0..4].SequenceEqual("RIFF"u8) ||
            !span[8..12].SequenceEqual("WAVE"u8))
        {
            return audioData;
        }

        // RIFFサブチャンク走査によるdataチャンク領域の探索
        int offset = 12;
        while (offset + 8 <= span.Length)
        {
            ReadOnlySpan<byte> chunkId = span.Slice(offset, 4);
            uint chunkSize = BinaryPrimitives.ReadUInt32LittleEndian(span.Slice(offset + 4, 4));
            offset += 8;

            if (chunkId.SequenceEqual("data"u8))
            {
                int dataLength = (int)Math.Min(chunkSize, (uint)(span.Length - offset));
                return audioData.Slice(offset, dataLength);
            }

            if (chunkSize > (uint)(span.Length - offset))
            {
                break;
            }

            offset += (int)chunkSize;

            // 奇数サイズチャンクに対するパディングのスキップ
            if ((chunkSize & 1) == 1 && offset < span.Length)
            {
                offset++;
            }
        }

        throw new InvalidDataException("WAVデータ内にdataチャンクが見つかりません。");
    }

    /// <summary>
    /// 複数生PCMファイルの等パワークロスフェードによる結合処理
    /// </summary>
    public static async Task ConcatPcmFilesWithCrossfadeAsync(
        IReadOnlyList<string> sourcePaths,
        string destPath,
        int sampleRate,
        int channels,
        int fadeMs,
        CancellationToken token = default)
    {
        // 引数の妥当性検証
        ArgumentException.ThrowIfNullOrWhiteSpace(destPath);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(channels);
        ArgumentOutOfRangeException.ThrowIfNegative(fadeMs);

        // 入力ソースの存在確認
        if (sourcePaths is not { Count: > 0 })
        {
            return;
        }

        // 音声パラメータに基づくサイズ算出
        int bytesPerFrame = checked(channels * AudioFormatConstants.BytesPerSample);
        int fadeFrames = checked((int)ConvertMsToFrames(sampleRate, fadeMs));
        int fadeBytes = checked(fadeFrames * bytesPerFrame);
        int ioBufferSize = CalculateAlignedBufferSize(bytesPerFrame);

        // 作業用バッファの確保
        byte[] lastBytesBuffer = fadeBytes > 0 ? ArrayPool<byte>.Shared.Rent(fadeBytes) : [];
        byte[] nextBytesBuffer = fadeBytes > 0 ? ArrayPool<byte>.Shared.Rent(fadeBytes) : [];
        byte[] copyBuffer = ArrayPool<byte>.Shared.Rent(ioBufferSize);

        try
        {
            // 出力先ストリームに対する順次結合処理
            await using var destStream = FileStreamFactory.CreateAsyncReadWriter(destPath);
            Memory<byte> copyMemory = copyBuffer.AsMemory(0, ioBufferSize);

            for (int i = 0; i < sourcePaths.Count; i++)
            {
                token.ThrowIfCancellationRequested();

                string srcPath = sourcePaths[i];
                await using var srcStream = FileStreamFactory.CreateAsyncReader(srcPath);

                if (i == 0)
                {
                    await CopyStreamInternalAsync(srcStream, destStream, copyMemory, token).ConfigureAwait(false);
                }
                else
                {
                    await AppendSourceWithCrossfadeAsync(
                        srcStream, destStream, fadeFrames, bytesPerFrame, channels,
                        lastBytesBuffer, nextBytesBuffer, copyMemory, token).ConfigureAwait(false);
                }
            }

            await destStream.FlushAsync(token).ConfigureAwait(false);
        }
        finally
        {
            // 共有バッファの返却
            if (lastBytesBuffer.Length > 0)
            {
                ArrayPool<byte>.Shared.Return(lastBytesBuffer);
            }

            if (nextBytesBuffer.Length > 0)
            {
                ArrayPool<byte>.Shared.Return(nextBytesBuffer);
            }

            ArrayPool<byte>.Shared.Return(copyBuffer);
        }
    }

    /// <summary>
    /// クロスフェードを適用したソースファイルの追記処理
    /// </summary>
    private static async Task AppendSourceWithCrossfadeAsync(
        FileStream srcStream,
        FileStream destStream,
        int fadeFrames,
        int bytesPerFrame,
        int channels,
        byte[] lastBytesBuffer,
        byte[] nextBytesBuffer,
        Memory<byte> copyMemory,
        CancellationToken token)
    {
        // 合成対象フレーム数およびバイト数の算出
        long destFrames = destStream.Length / bytesPerFrame;
        long srcFrames = srcStream.Length / bytesPerFrame;
        int actualFadeFrames = (int)Math.Min(fadeFrames, Math.Min(destFrames, srcFrames));
        int actualFadeBytes = actualFadeFrames * bytesPerFrame;

        // 重複区間のクロスフェード合成処理
        if (actualFadeBytes > 0 && destStream.Length >= actualFadeBytes)
        {
            long overlapWritePos = destStream.Length - actualFadeBytes;
            destStream.Seek(overlapWritePos, SeekOrigin.Begin);

            Memory<byte> lastMemory = lastBytesBuffer.AsMemory(0, actualFadeBytes);
            Memory<byte> nextMemory = nextBytesBuffer.AsMemory(0, actualFadeBytes);

            await destStream.ReadExactlyAsync(lastMemory, token).ConfigureAwait(false);
            await srcStream.ReadExactlyAsync(nextMemory, token).ConfigureAwait(false);

            ReadOnlySpan<short> lastSamples = MemoryMarshal.Cast<byte, short>(lastMemory.Span);
            Span<short> nextSamples = MemoryMarshal.Cast<byte, short>(nextMemory.Span);

            ApplyCrossfade(lastSamples, nextSamples, actualFadeFrames, channels);

            destStream.Seek(overlapWritePos, SeekOrigin.Begin);
            await destStream.WriteAsync(nextMemory, token).ConfigureAwait(false);
        }

        // 残余データのストリーム追記
        await CopyStreamInternalAsync(srcStream, destStream, copyMemory, token).ConfigureAwait(false);
    }

    /// <summary>
    /// 等パワークロスフェードによる波形の合成処理
    /// </summary>
    private static void ApplyCrossfade(
        ReadOnlySpan<short> lastSamples,
        Span<short> nextSamples,
        int actualFadeFrames,
        int channels)
    {
        float invFadeFrames = 1.0f / actualFadeFrames;

        // フレーム単位でのゲイン算出および信号合成
        for (int f = 0; f < actualFadeFrames; f++)
        {
            float ratio = f * invFadeFrames;
            float gainB = MathF.Sqrt(ratio);
            float gainA = MathF.Sqrt(Math.Max(0.0f, 1.0f - ratio));
            int frameOffset = f * channels;

            for (int c = 0; c < channels; c++)
            {
                int idx = frameOffset + c;
                float combined = (lastSamples[idx] * gainA) + (nextSamples[idx] * gainB);
                combined = combined >= 0f
                    ? combined + AudioFormatConstants.RoundingOffset
                    : combined - AudioFormatConstants.RoundingOffset;
                nextSamples[idx] = (short)Math.Clamp(combined, short.MinValue, short.MaxValue);
            }
        }
    }

    /// <summary>
    /// ストリーム間のデータ転送処理
    /// </summary>
    private static async Task CopyStreamInternalAsync(
        Stream source,
        Stream destination,
        Memory<byte> buffer,
        CancellationToken token)
    {
        int bytesRead;

        // バッファ単位での順次コピー
        while ((bytesRead = await source.ReadAsync(buffer, token).ConfigureAwait(false)) > 0)
        {
            await destination.WriteAsync(buffer[..bytesRead], token).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// 生PCMファイルの加工処理（トリミング・フェード・前後無音挿入）およびWAV出力の1パス実行
    /// </summary>
    public static async Task<TimeSpan> ProcessPcmToWavAsync(
        string sourcePcmPath,
        string destinationWavPath,
        int sampleRate,
        int channels,
        int fadeInMs,
        int fadeOutMs,
        int trimStartMs,
        int trimEndMs,
        int silenceStartMs = 0,
        int silenceEndMs = 0,
        CancellationToken token = default)
    {
        // 引数の妥当性検証
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePcmPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationWavPath);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(channels);
        ArgumentOutOfRangeException.ThrowIfNegative(fadeInMs);
        ArgumentOutOfRangeException.ThrowIfNegative(fadeOutMs);
        ArgumentOutOfRangeException.ThrowIfNegative(trimStartMs);
        ArgumentOutOfRangeException.ThrowIfNegative(trimEndMs);
        ArgumentOutOfRangeException.ThrowIfNegative(silenceStartMs);
        ArgumentOutOfRangeException.ThrowIfNegative(silenceEndMs);

        // 入力サイズおよび処理区間の算出
        await using var srcStream = FileStreamFactory.CreateAsyncReader(sourcePcmPath);

        int bytesPerFrame = checked(channels * AudioFormatConstants.BytesPerSample);
        long totalFrames = srcStream.Length / bytesPerFrame;

        long trimStartFrames = ConvertMsToFrames(sampleRate, trimStartMs);
        long trimEndFrames = ConvertMsToFrames(sampleRate, trimEndMs);
        long fadeInFrames = ConvertMsToFrames(sampleRate, fadeInMs);
        long fadeOutFrames = ConvertMsToFrames(sampleRate, fadeOutMs);
        long silenceStartFrames = ConvertMsToFrames(sampleRate, silenceStartMs);
        long silenceEndFrames = ConvertMsToFrames(sampleRate, silenceEndMs);

        long validStartFrame = Math.Min(trimStartFrames, totalFrames);
        long validEndFrame = Math.Max(validStartFrame, totalFrames - trimEndFrames);
        long validDurationFrames = validEndFrame - validStartFrame;

        // RIFF仕様（4GB制限）の事前検証
        long expectedPcmBytes = checked((silenceStartFrames + validDurationFrames + silenceEndFrames) * bytesPerFrame);
        long maxSampleBytes = (long)uint.MaxValue - AudioFormatConstants.RiffHeaderSize + AudioFormatConstants.RiffSizeOffset;
        if (expectedPcmBytes > maxSampleBytes)
        {
            throw new NotSupportedException("PCMファイルのサイズが大きすぎるため、標準のWAV形式（4GB制限）に変換できません。");
        }

        // フェード区間の重複補正
        if (fadeInFrames + fadeOutFrames > validDurationFrames)
        {
            if (validDurationFrames <= 0)
            {
                fadeInFrames = 0;
                fadeOutFrames = 0;
            }
            else
            {
                double ratio = (double)fadeInFrames / (fadeInFrames + fadeOutFrames);
                fadeInFrames = (long)(validDurationFrames * ratio);
                fadeOutFrames = validDurationFrames - fadeInFrames;
            }
        }

        // 作業用バッファの確保
        int ioBufferSize = CalculateAlignedBufferSize(bytesPerFrame);
        byte[] ioBuffer = ArrayPool<byte>.Shared.Rent(ioBufferSize);

        try
        {
            // 出力WAVストリームへの加工および書き出し
            await using var wavStream = FileStreamFactory.CreateAsyncWriter(destinationWavPath);
            wavStream.Seek(AudioFormatConstants.RiffHeaderSize, SeekOrigin.Begin);

            // 先頭無音区間の出力
            await WriteSilenceToStreamAsync(wavStream, silenceStartFrames * channels, token).ConfigureAwait(false);

            // 有効音声区間のシーク読み込み・インプレース加工・出力
            if (validDurationFrames > 0)
            {
                srcStream.Seek(validStartFrame * bytesPerFrame, SeekOrigin.Begin);

                long currentFrame = validStartFrame;
                long remainingBytesToRead = validDurationFrames * bytesPerFrame;
                int leftoverBytes = 0;

                while (remainingBytesToRead > 0)
                {
                    token.ThrowIfCancellationRequested();

                    int maxRead = (int)Math.Min(ioBufferSize - leftoverBytes, remainingBytesToRead);
                    int bytesRead = await srcStream
                        .ReadAsync(ioBuffer.AsMemory(leftoverBytes, maxRead), token)
                        .ConfigureAwait(false);

                    if (bytesRead == 0)
                    {
                        break;
                    }

                    remainingBytesToRead -= bytesRead;
                    int totalAvailableBytes = leftoverBytes + bytesRead;
                    int completeFrameBytes = (totalAvailableBytes / bytesPerFrame) * bytesPerFrame;

                    if (completeFrameBytes > 0)
                    {
                        int processedFrames = completeFrameBytes / bytesPerFrame;
                        Span<short> samples = MemoryMarshal.Cast<byte, short>(ioBuffer.AsSpan(0, completeFrameBytes));

                        ApplyFadesInPlace(
                            samples, channels, currentFrame,
                            validStartFrame, validEndFrame, fadeInFrames, fadeOutFrames);

                        await wavStream
                            .WriteAsync(ioBuffer.AsMemory(0, completeFrameBytes), token)
                            .ConfigureAwait(false);

                        currentFrame += processedFrames;
                    }

                    leftoverBytes = totalAvailableBytes - completeFrameBytes;
                    if (leftoverBytes > 0 && completeFrameBytes > 0)
                    {
                        ioBuffer.AsSpan(completeFrameBytes, leftoverBytes).CopyTo(ioBuffer.AsSpan());
                    }
                }
            }

            // 末尾無音区間の出力
            await WriteSilenceToStreamAsync(wavStream, silenceEndFrames * channels, token).ConfigureAwait(false);

            // 実データ長に基づくWAVヘッダーの先頭記録
            long writtenPcmBytes = Math.Max(0L, wavStream.Length - AudioFormatConstants.RiffHeaderSize);
            wavStream.Seek(0, SeekOrigin.Begin);
            await WriteWavHeaderAsync(wavStream, sampleRate, channels, writtenPcmBytes, token).ConfigureAwait(false);
            await wavStream.FlushAsync(token).ConfigureAwait(false);

            long writtenFrames = writtenPcmBytes / bytesPerFrame;
            return TimeSpan.FromSeconds((double)writtenFrames / sampleRate);
        }
        finally
        {
            // 共有バッファの返却
            ArrayPool<byte>.Shared.Return(ioBuffer);
        }
    }

    /// <summary>
    /// 指定サンプル数分の無音データの非同期出力処理
    /// </summary>
    private static async Task WriteSilenceToStreamAsync(Stream destination, long silenceSamples, CancellationToken token)
    {
        if (silenceSamples <= 0)
        {
            return;
        }

        // 無音書き込み用バッファの確保と初期化
        long bytesToWrite = checked(silenceSamples * AudioFormatConstants.BytesPerSample);
        int bufferSize = (int)Math.Min(AudioFormatConstants.BaseIoBufferSize, bytesToWrite);
        byte[] tempBuffer = ArrayPool<byte>.Shared.Rent(bufferSize);
        Array.Clear(tempBuffer, 0, bufferSize);

        try
        {
            // 無音チャンクの順次出力
            long remaining = bytesToWrite;
            while (remaining > 0)
            {
                int chunk = (int)Math.Min(remaining, bufferSize);
                await destination.WriteAsync(tempBuffer.AsMemory(0, chunk), token).ConfigureAwait(false);
                remaining -= chunk;
            }
        }
        finally
        {
            // 共有バッファの返却
            ArrayPool<byte>.Shared.Return(tempBuffer);
        }
    }

    /// <summary>
    /// フェード区間のみを対象としたインプレース音量加工処理
    /// </summary>
    private static void ApplyFadesInPlace(
        Span<short> samples,
        int channels,
        long batchStartFrame,
        long validStartFrame,
        long validEndFrame,
        long fadeInFrames,
        long fadeOutFrames)
    {
        long batchFrameCount = samples.Length / channels;
        long batchEndFrame = batchStartFrame + batchFrameCount;

        // フェードイン対象区間のゲイン適用
        if (fadeInFrames > 0)
        {
            long fadeInEnd = validStartFrame + fadeInFrames;
            long start = Math.Max(batchStartFrame, validStartFrame);
            long end = Math.Min(batchEndFrame, fadeInEnd);
            float invFadeIn = 1.0f / fadeInFrames;

            for (long f = start; f < end; f++)
            {
                float gain = (f - validStartFrame) * invFadeIn;
                int offset = (int)(f - batchStartFrame) * channels;
                ScaleFrame(samples, offset, channels, gain);
            }
        }

        // フェードアウト対象区間のゲイン適用
        if (fadeOutFrames > 0)
        {
            long fadeOutStart = validEndFrame - fadeOutFrames;
            long start = Math.Max(batchStartFrame, fadeOutStart);
            long end = Math.Min(batchEndFrame, validEndFrame);
            float invFadeOut = 1.0f / fadeOutFrames;

            for (long f = start; f < end; f++)
            {
                float gain = (validEndFrame - 1 - f) * invFadeOut;
                int offset = (int)(f - batchStartFrame) * channels;
                ScaleFrame(samples, offset, channels, gain);
            }
        }
    }

    /// <summary>
    /// 単一フレーム内全チャンネルへのゲイン乗算および丸め処理
    /// </summary>
    private static void ScaleFrame(Span<short> samples, int offset, int channels, float gain)
    {
        for (int c = 0; c < channels; c++)
        {
            float val = samples[offset + c] * gain;
            float rounded = val >= 0f
                ? val + AudioFormatConstants.RoundingOffset
                : val - AudioFormatConstants.RoundingOffset;
            samples[offset + c] = (short)Math.Clamp(rounded, short.MinValue, short.MaxValue);
        }
    }

    /// <summary>
    /// WAVヘッダー情報の非同期生成および書き込み処理
    /// </summary>
    public static async Task WriteWavHeaderAsync(
        Stream stream,
        int sampleRate,
        int channels,
        long totalSampleBytes,
        CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(stream);

        byte[] buffer = ArrayPool<byte>.Shared.Rent(AudioFormatConstants.RiffHeaderSize);

        try
        {
            PopulateWavHeader(buffer.AsSpan(0, AudioFormatConstants.RiffHeaderSize), sampleRate, channels, totalSampleBytes);
            await stream.WriteAsync(buffer.AsMemory(0, AudioFormatConstants.RiffHeaderSize), token).ConfigureAwait(false);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    /// <summary>
    /// WAVヘッダーバイト列の構築処理
    /// </summary>
    private static void PopulateWavHeader(Span<byte> destination, int sampleRate, int channels, long totalSampleBytes)
    {
        // パラメータの妥当性および4GB制限の検証
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(channels);
        ArgumentOutOfRangeException.ThrowIfNegative(totalSampleBytes);

        long maxSampleBytes = (long)uint.MaxValue - AudioFormatConstants.RiffHeaderSize + AudioFormatConstants.RiffSizeOffset;
        if (totalSampleBytes > maxSampleBytes)
        {
            throw new NotSupportedException("PCMファイルのサイズが大きすぎるため、標準のWAV形式（4GB制限）のヘッダーを作成できません。");
        }

        long fileSize = totalSampleBytes + AudioFormatConstants.RiffHeaderSize - AudioFormatConstants.RiffSizeOffset;
        long byteRate = (long)sampleRate * channels * AudioFormatConstants.BytesPerSample;
        if (byteRate > uint.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(sampleRate), "バイトレートがWAV仕様の上限を超えています。");
        }

        ushort blockAlign = checked((ushort)(channels * AudioFormatConstants.BytesPerSample));

        // RIFFコンテナ情報の配置
        "RIFF"u8.CopyTo(destination[0..4]);
        BinaryPrimitives.WriteUInt32LittleEndian(destination[4..8], (uint)fileSize);
        "WAVE"u8.CopyTo(destination[8..12]);

        // フォーマットチャンク情報の配置
        "fmt "u8.CopyTo(destination[12..16]);
        BinaryPrimitives.WriteInt32LittleEndian(destination[16..20], AudioFormatConstants.FmtChunkSize);
        BinaryPrimitives.WriteUInt16LittleEndian(destination[20..22], AudioFormatConstants.WaveFormatPcm);
        BinaryPrimitives.WriteUInt16LittleEndian(destination[22..24], checked((ushort)channels));
        BinaryPrimitives.WriteInt32LittleEndian(destination[24..28], sampleRate);
        BinaryPrimitives.WriteUInt32LittleEndian(destination[28..32], (uint)byteRate);
        BinaryPrimitives.WriteUInt16LittleEndian(destination[32..34], blockAlign);
        BinaryPrimitives.WriteUInt16LittleEndian(destination[34..36], AudioFormatConstants.BitsPerSample16);

        // データチャンク情報の配置
        "data"u8.CopyTo(destination[36..40]);
        BinaryPrimitives.WriteUInt32LittleEndian(destination[40..44], (uint)totalSampleBytes);
    }

    /// <summary>
    /// ミリ秒からフレーム数への変換処理
    /// </summary>
    private static long ConvertMsToFrames(int sampleRate, int milliseconds)
    {
        return (long)sampleRate * milliseconds / AudioFormatConstants.MillisecondsPerSecond;
    }

    /// <summary>
    /// フレーム境界に揃えたI/Oバッファサイズの算出
    /// </summary>
    private static int CalculateAlignedBufferSize(int bytesPerFrame)
    {
        int bufferSize = (AudioFormatConstants.BaseIoBufferSize / bytesPerFrame) * bytesPerFrame;
        return bufferSize == 0 ? bytesPerFrame : bufferSize;
    }
}