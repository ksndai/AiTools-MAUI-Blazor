namespace AiTools.Share.Utilities;

/// <summary>
/// 音声データのデコード機能の提供
/// </summary>
public static class OpusToWavDecoder
{
    /// <summary>
    /// 最大ファイルサイズ制限
    /// </summary>
    private const long MaxWavFileSize = uint.MaxValue;

    /// <summary>
    /// 音声ストリームのデコードおよび出力
    /// </summary>
    public static void DecodeOpusToWav(Stream opusInputStream, Stream wavOutputStream, int sampleRate, int channels)
    {
        // 引数の妥当性確認
        ArgumentNullException.ThrowIfNull(opusInputStream);
        ArgumentNullException.ThrowIfNull(wavOutputStream);

        // ストリームの操作権限確認
        if (!wavOutputStream.CanSeek || !wavOutputStream.CanWrite)
        {
            throw new ArgumentException("書き込みおよびシークが可能なストリームを渡してください。", nameof(wavOutputStream));
        }

        // デコーダーおよび入力ストリームの初期化
        using IOpusDecoder decoder = OpusCodecFactory.CreateDecoder(sampleRate, channels);
        var oggStream = new OpusOggReadStream(decoder, opusInputStream);

        // ヘッダー領域の確保
        wavOutputStream.Seek(AudioFormatConstants.RiffHeaderSize, SeekOrigin.Begin);

        // 出力データサイズの初期化
        long totalSampleBytes = 0;

        // 音声データのデコードと書き込み処理
        while (oggStream.HasNextPacket)
        {
            short[] packet = oggStream.DecodeNextPacket();
            if (packet is { Length: > 0 })
            {
                ReadOnlySpan<byte> byteBuffer = MemoryMarshal.AsBytes(packet.AsSpan());
                wavOutputStream.Write(byteBuffer);
                totalSampleBytes += byteBuffer.Length;
            }
        }

        // 出力データサイズの制限確認
        if (totalSampleBytes + AudioFormatConstants.RiffHeaderSize > MaxWavFileSize)
        {
            throw new InvalidDataException("デコード後のデータサイズがWAV形式の最大容量（4GB）を超えました。");
        }

        // ヘッダー情報の書き込み処理
        wavOutputStream.Seek(0, SeekOrigin.Begin);
        AudioUtility.WriteWavHeader(wavOutputStream, sampleRate, channels, totalSampleBytes);
    }
}