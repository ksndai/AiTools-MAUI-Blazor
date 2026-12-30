using Android.Media;

namespace AiTools.Platforms.Android.Services;

public class AudioEncoderService : IAudioEncoderService
{
    // Windows側のMedia Foundation下限(96kbps)と音質を揃える
    private const int OutputBitrate = 96000;
    private const long DequeueTimeoutUs = 10000;

    public Task EncodeWavToM4aAsync(
        string inputWavPath,
        string outputM4aPath,
        int sampleRate,
        int channels,
        CancellationToken token = default) =>
        Task.Run(() => EncodeCore(inputWavPath, outputM4aPath, sampleRate, channels, token), token);

    private static void EncodeCore(
        string inputWavPath,
        string outputM4aPath,
        int sampleRate,
        int channels,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        int bytesPerFrame = checked(channels * AudioFormatConstants.BytesPerSample);
        int pcmBufferSize = (AudioFormatConstants.BaseIoBufferSize / bytesPerFrame) * bytesPerFrame;
        byte[] pcmBuffer = ArrayPool<byte>.Shared.Rent(pcmBufferSize);

        MediaCodec? codec = null;
        MediaMuxer? muxer = null;
        bool muxerStarted = false;
        bool hasWrittenSample = false;

        try
        {
            using var wavStream = File.OpenRead(inputWavPath);
            // ProcessPcmToWavAsyncが出力する標準44バイトWAVヘッダーをスキップして生PCMを読む
            if (wavStream.Length < AudioFormatConstants.RiffHeaderSize)
            {
                throw new InvalidDataException("エンコード元のWAVファイルが不正です。");
            }
            wavStream.Seek(AudioFormatConstants.RiffHeaderSize, SeekOrigin.Begin);

            using var format = MediaFormat.CreateAudioFormat(MediaFormat.MimetypeAudioAac, sampleRate, channels);
            format.SetInteger(MediaFormat.KeyAacProfile, (int)MediaCodecProfileType.Aacobjectlc);
            format.SetInteger(MediaFormat.KeyBitRate, OutputBitrate);

            codec = MediaCodec.CreateEncoderByType(MediaFormat.MimetypeAudioAac);
            codec.Configure(format, null, null, MediaCodecConfigFlags.Encode);
            codec.Start();

            muxer = new MediaMuxer(outputM4aPath, MuxerOutputType.Mpeg4);
            using var bufferInfo = new MediaCodec.BufferInfo();

            int trackIndex = -1;
            long totalFramesRead = 0;
            bool inputDone = false;
            bool outputDone = false;

            while (!outputDone)
            {
                token.ThrowIfCancellationRequested();

                bool inputQueued = false;
                if (!inputDone)
                {
                    // 出力バッファ満杯時に入力側で毎回タイムアウト待機しないよう即時判定
                    int inputIndex = codec.DequeueInputBuffer(0);
                    if (inputIndex >= 0)
                    {
                        using var inputBuffer = codec.GetInputBuffer(inputIndex)!;
                        inputBuffer.Clear();

                        int maxRead = (Math.Min(pcmBufferSize, inputBuffer.Remaining()) / bytesPerFrame) * bytesPerFrame;
                        int bytesRead = wavStream.Read(pcmBuffer, 0, maxRead);
                        long presentationTimeUs = totalFramesRead * 1_000_000L / sampleRate;

                        if (bytesRead > 0)
                        {
                            inputBuffer.Put(pcmBuffer, 0, bytesRead);
                            codec.QueueInputBuffer(inputIndex, 0, bytesRead, presentationTimeUs, MediaCodecBufferFlags.None);
                            totalFramesRead += bytesRead / bytesPerFrame;
                        }
                        else
                        {
                            codec.QueueInputBuffer(inputIndex, 0, 0, presentationTimeUs, MediaCodecBufferFlags.EndOfStream);
                            inputDone = true;
                        }

                        inputQueued = true;
                    }
                }

                long outputTimeoutUs = inputQueued ? 0 : DequeueTimeoutUs;
                while (true)
                {
                    int outputIndex = codec.DequeueOutputBuffer(bufferInfo, outputTimeoutUs);
                    outputTimeoutUs = 0;
                    if (outputIndex == (int)MediaCodecInfoState.TryAgainLater)
                    {
                        break;
                    }

                    if (outputIndex == (int)MediaCodecInfoState.OutputFormatChanged)
                    {
                        using var outputFormat = codec.OutputFormat!;
                        trackIndex = muxer.AddTrack(outputFormat);
                        muxer.Start();
                        muxerStarted = true;
                        continue;
                    }

                    if (outputIndex < 0)
                    {
                        continue;
                    }

                    // CodecConfig(AudioSpecificConfig)はOutputFormat側でMediaMuxerへ渡るためサンプル書込から除外
                    if ((bufferInfo.Flags & MediaCodecBufferFlags.CodecConfig) != 0)
                    {
                        bufferInfo.Size = 0;
                    }

                    if (bufferInfo.Size > 0)
                    {
                        using var outputBuffer = codec.GetOutputBuffer(outputIndex)!;
                        outputBuffer.Position(bufferInfo.Offset);
                        outputBuffer.Limit(bufferInfo.Offset + bufferInfo.Size);
                        muxer.WriteSampleData(trackIndex, outputBuffer, bufferInfo);
                        hasWrittenSample = true;
                    }

                    codec.ReleaseOutputBuffer(outputIndex, false);

                    if ((bufferInfo.Flags & MediaCodecBufferFlags.EndOfStream) != 0)
                    {
                        outputDone = true;
                        break;
                    }
                }
            }

            if (!muxerStarted || !hasWrittenSample)
            {
                throw new InvalidDataException("M4Aエンコードで有効な音声サンプルが出力されませんでした。");
            }

            muxer.Stop();
            codec.Stop();
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(pcmBuffer);

            // 異常終了・キャンセル時のStopによる例外上書きや解放漏れを防ぐためRelease/Disposeのみ実行
            if (codec is not null)
            {
                codec.Release();
                codec.Dispose();
            }

            if (muxer is not null)
            {
                muxer.Release();
                muxer.Dispose();
            }
        }
    }
}
