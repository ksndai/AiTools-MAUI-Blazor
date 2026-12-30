using Windows.Media.MediaProperties;
using Windows.Media.Transcoding;
using Windows.Storage;

namespace AiTools.Platforms.Windows.Services;

public class AudioEncoderService : IAudioEncoderService
{
    // Windows Media Foundation AACエンコーダーの対応仕様（24kHz入力の整数倍となる48kHz / 下限ビットレート96kbps）
    private const uint OutputSampleRate = 48000;
    private const uint OutputBitrate = 96000;

    public async Task EncodeWavToM4aAsync(
        string inputWavPath,
        string outputM4aPath,
        int sampleRate,
        int channels,
        CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();

        var profile = MediaEncodingProfile.CreateM4a(AudioEncodingQuality.Low);
        profile.Audio = AudioEncodingProperties.CreateAac(OutputSampleRate, (uint)channels, OutputBitrate);

        var transcoder = new MediaTranscoder();

        // StorageFile経由のストリームにしてContentType(audio/wav)をMedia Foundationへ伝達
        var inputFile = await StorageFile.GetFileFromPathAsync(inputWavPath).AsTask(token);
        using var inputStream = await inputFile.OpenReadAsync().AsTask(token);

        // MP4ボックスのヘッダー書き戻しに読み書きアクセスが必要
        await using var outputFileStream = FileStreamFactory.CreateAsyncReadWriter(outputM4aPath);
        using var outputStream = outputFileStream.AsRandomAccessStream();

        var prepareResult = await transcoder
            .PrepareStreamTranscodeAsync(inputStream, outputStream, profile)
            .AsTask(token);

        if (!prepareResult.CanTranscode)
        {
            throw new InvalidOperationException(
                $"M4Aエンコードの準備に失敗しました: {prepareResult.FailureReason}");
        }

        await prepareResult.TranscodeAsync().AsTask(token);
        await outputStream.FlushAsync().AsTask(token);
    }
}
