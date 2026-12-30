namespace AiTools.Services;

public interface IAudioEncoderService
{
    Task EncodeWavToM4aAsync(
        string inputWavPath,
        string outputM4aPath,
        int sampleRate,
        int channels,
        CancellationToken token = default);
}
