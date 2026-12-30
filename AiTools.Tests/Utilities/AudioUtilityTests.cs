using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace AiTools.Tests.Utilities;

public class AudioUtilityTests : IDisposable
{
    private readonly string _tempDir;

    public AudioUtilityTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"AiTools_AudioUtilityTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
        GC.SuppressFinalize(this);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private string GetTempFilePath(string fileName) => Path.Combine(_tempDir, fileName);

    private static byte[] SamplesToBytes(params short[] samples)
    {
        var bytes = new byte[samples.Length * sizeof(short)];
        MemoryMarshal.AsBytes(samples.AsSpan()).CopyTo(bytes);
        return bytes;
    }

    private static short[] BytesToSamples(byte[] bytes)
    {
        return MemoryMarshal.Cast<byte, short>(bytes.AsSpan()).ToArray();
    }

    private static async Task<byte[]> CreateStandardWavAsync(byte[] pcmBytes, int sampleRate = 24000, int channels = 1)
    {
        using var ms = new MemoryStream();
        await AudioUtility.WriteWavHeaderAsync(ms, sampleRate, channels, pcmBytes.Length, Ct);
        await ms.WriteAsync(pcmBytes, Ct);
        return ms.ToArray();
    }

    [Fact]
    public async Task ExtractPcmData_StripsStandard44ByteWavHeader()
    {
        byte[] expectedPcm = SamplesToBytes(100, -200, 300, -400);
        byte[] wav = await CreateStandardWavAsync(expectedPcm);

        var actualPcm = AudioUtility.ExtractPcmData(wav);

        Assert.Equal(expectedPcm, actualPcm.ToArray());
    }

    [Fact]
    public void ExtractPcmData_SkipsExtraSubChunksIncludingOddPadding()
    {
        byte[] expectedPcm = SamplesToBytes(1000, 2000, -3000);
        using var ms = new MemoryStream();

        // RIFF header
        ms.Write("RIFF"u8);
        ms.Write(new byte[4]); // placeholder size
        ms.Write("WAVE"u8);

        // fmt chunk (16 bytes)
        ms.Write("fmt "u8);
        Span<byte> sizeBuf = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(sizeBuf, 16);
        ms.Write(sizeBuf);
        ms.Write(new byte[16]);

        // JUNK chunk with odd size (5 bytes + 1 padding byte per RIFF spec)
        ms.Write("JUNK"u8);
        BinaryPrimitives.WriteUInt32LittleEndian(sizeBuf, 5);
        ms.Write(sizeBuf);
        ms.Write([1, 2, 3, 4, 5, 0]);

        // LIST chunk with even size (4 bytes)
        ms.Write("LIST"u8);
        BinaryPrimitives.WriteUInt32LittleEndian(sizeBuf, 4);
        ms.Write(sizeBuf);
        ms.Write("INFO"u8);

        // data chunk
        ms.Write("data"u8);
        BinaryPrimitives.WriteUInt32LittleEndian(sizeBuf, (uint)expectedPcm.Length);
        ms.Write(sizeBuf);
        ms.Write(expectedPcm);

        // trailing LIST chunk after data chunk (must not be included in extracted PCM)
        ms.Write("LIST"u8);
        BinaryPrimitives.WriteUInt32LittleEndian(sizeBuf, 4);
        ms.Write(sizeBuf);
        ms.Write("TAIL"u8);

        var actualPcm = AudioUtility.ExtractPcmData(ms.ToArray());

        Assert.Equal(expectedPcm, actualPcm.ToArray());
    }

    [Fact]
    public async Task ExtractPcmData_ReturnsEmptyWhenWavHasNoPcmPayload()
    {
        byte[] emptyWav = await CreateStandardWavAsync([]);

        var actualPcm = AudioUtility.ExtractPcmData(emptyWav);

        Assert.True(actualPcm.IsEmpty);
    }

    [Fact]
    public void ExtractPcmData_ReturnsRawPcmUnchangedWhenNotWav()
    {
        byte[] rawPcmLong = SamplesToBytes(1, 2, 3, 4, 5, 6, 7, 8);
        byte[] rawPcmShort = SamplesToBytes(42, -42);

        Assert.Equal(rawPcmLong, AudioUtility.ExtractPcmData(rawPcmLong).ToArray());
        Assert.Equal(rawPcmShort, AudioUtility.ExtractPcmData(rawPcmShort).ToArray());
    }

    [Fact]
    public void ExtractPcmData_ThrowsWhenWavHasNoDataChunk()
    {
        using var ms = new MemoryStream();
        ms.Write("RIFF"u8);
        ms.Write(new byte[4]);
        ms.Write("WAVE"u8);
        ms.Write("fmt "u8);
        Span<byte> sizeBuf = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(sizeBuf, 16);
        ms.Write(sizeBuf);
        ms.Write(new byte[16]);

        Assert.Throws<InvalidDataException>(() => AudioUtility.ExtractPcmData(ms.ToArray()));
    }

    [Fact]
    public async Task WriteWavHeaderAsync_WritesExpectedRiffFormatFields()
    {
        const int sampleRate = 48000;
        const int channels = 2;
        const long dataSize = 1024;

        using var ms = new MemoryStream();
        await AudioUtility.WriteWavHeaderAsync(ms, sampleRate, channels, dataSize, Ct);

        byte[] header = ms.ToArray();
        Assert.Equal(AudioFormatConstants.RiffHeaderSize, header.Length);
        Assert.Equal("RIFF", Encoding.ASCII.GetString(header, 0, 4));
        Assert.Equal((uint)(dataSize + 36), BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(4, 4)));
        Assert.Equal("WAVE", Encoding.ASCII.GetString(header, 8, 4));
        Assert.Equal("fmt ", Encoding.ASCII.GetString(header, 12, 4));
        Assert.Equal(16, BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(16, 4)));
        Assert.Equal((ushort)1, BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(20, 2)));
        Assert.Equal((ushort)channels, BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(22, 2)));
        Assert.Equal(sampleRate, BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(24, 4)));
        Assert.Equal(sampleRate * channels * 2, BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(28, 4)));
        Assert.Equal((ushort)(channels * 2), BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(32, 2)));
        Assert.Equal((ushort)16, BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(34, 2)));
        Assert.Equal("data", Encoding.ASCII.GetString(header, 36, 4));
        Assert.Equal((uint)dataSize, BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(40, 4)));
    }

    [Fact]
    public async Task ConcatPcmFilesWithCrossfadeAsync_DoesNothingWhenSourceListEmpty()
    {
        string destPath = GetTempFilePath("empty_dest.raw");

        await AudioUtility.ConcatPcmFilesWithCrossfadeAsync([], destPath, sampleRate: 1000, channels: 1, fadeMs: 10, Ct);

        Assert.False(File.Exists(destPath));
    }

    [Fact]
    public async Task ConcatPcmFilesWithCrossfadeAsync_CopiesSingleFileUnchanged()
    {
        byte[] pcm = SamplesToBytes(10, 20, 30, 40);
        string srcPath = GetTempFilePath("single.raw");
        string destPath = GetTempFilePath("single_out.raw");
        await File.WriteAllBytesAsync(srcPath, pcm, Ct);

        await AudioUtility.ConcatPcmFilesWithCrossfadeAsync([srcPath], destPath, sampleRate: 1000, channels: 1, fadeMs: 2, Ct);

        Assert.Equal(pcm, await File.ReadAllBytesAsync(destPath, Ct));
    }

    [Fact]
    public async Task ConcatPcmFilesWithCrossfadeAsync_AppliesEqualPowerCrossfadeAcrossOverlap()
    {
        // sampleRate = 1000, fadeMs = 4 => fadeFrames = 4
        short[] samplesA = [1000, 1000, 1000, 1000, 1000, 1000];
        short[] samplesB = [0, 0, 0, 0, 2000, 2000];

        string pathA = GetTempFilePath("a.raw");
        string pathB = GetTempFilePath("b.raw");
        string destPath = GetTempFilePath("merged.raw");
        await File.WriteAllBytesAsync(pathA, SamplesToBytes(samplesA), Ct);
        await File.WriteAllBytesAsync(pathB, SamplesToBytes(samplesB), Ct);

        await AudioUtility.ConcatPcmFilesWithCrossfadeAsync([pathA, pathB], destPath, sampleRate: 1000, channels: 1, fadeMs: 4, Ct);

        short[] result = BytesToSamples(await File.ReadAllBytesAsync(destPath, Ct));

        // 6 + 6 - 4 = 8 frames
        Assert.Equal(8, result.Length);
        // Non-overlapping head from A
        Assert.Equal(1000, result[0]);
        Assert.Equal(1000, result[1]);
        // Overlap region (f = 0..3): A * sqrt(1 - f/4) + 0
        Assert.Equal(1000, result[2]); // f=0: sqrt(1.0) = 1.0
        Assert.Equal((short)MathF.Round(1000f * MathF.Sqrt(0.75f)), result[3]);
        Assert.Equal((short)MathF.Round(1000f * MathF.Sqrt(0.50f)), result[4]);
        Assert.Equal((short)MathF.Round(1000f * MathF.Sqrt(0.25f)), result[5]);
        // Non-overlapping tail from B
        Assert.Equal(2000, result[6]);
        Assert.Equal(2000, result[7]);
    }

    [Fact]
    public async Task ConcatPcmFilesWithCrossfadeAsync_ConcatenatesDirectlyWhenFadeMsIsZero()
    {
        short[] samplesA = [100, 200];
        short[] samplesB = [300, 400];

        string pathA = GetTempFilePath("zero_a.raw");
        string pathB = GetTempFilePath("zero_b.raw");
        string destPath = GetTempFilePath("zero_out.raw");
        await File.WriteAllBytesAsync(pathA, SamplesToBytes(samplesA), Ct);
        await File.WriteAllBytesAsync(pathB, SamplesToBytes(samplesB), Ct);

        await AudioUtility.ConcatPcmFilesWithCrossfadeAsync([pathA, pathB], destPath, sampleRate: 1000, channels: 1, fadeMs: 0, Ct);

        short[] result = BytesToSamples(await File.ReadAllBytesAsync(destPath, Ct));
        Assert.Equal([100, 200, 300, 400], result);
    }

    [Fact]
    public async Task ConcatPcmFilesWithCrossfadeAsync_ClampsFadeWhenInputShorterThanFadeDuration()
    {
        // fadeMs = 100 => 100 frames requested, but inputs have only 2 frames each
        short[] samplesA = [1000, 1000];
        short[] samplesB = [1000, 1000];

        string pathA = GetTempFilePath("short_a.raw");
        string pathB = GetTempFilePath("short_b.raw");
        string destPath = GetTempFilePath("short_out.raw");
        await File.WriteAllBytesAsync(pathA, SamplesToBytes(samplesA), Ct);
        await File.WriteAllBytesAsync(pathB, SamplesToBytes(samplesB), Ct);

        await AudioUtility.ConcatPcmFilesWithCrossfadeAsync([pathA, pathB], destPath, sampleRate: 1000, channels: 1, fadeMs: 100, Ct);

        short[] result = BytesToSamples(await File.ReadAllBytesAsync(destPath, Ct));
        // actualFadeFrames = 2 => output length is 2 + 2 - 2 = 2 frames
        Assert.Equal(2, result.Length);
        Assert.Equal(1000, result[0]); // f=0: 1000*1 + 1000*0
        Assert.Equal((short)MathF.Round(1000f * (MathF.Sqrt(0.5f) + MathF.Sqrt(0.5f))), result[1]);
    }

    [Fact]
    public async Task ProcessPcmToWavAsync_TrimsAddsSilenceAndWritesValidWavHeader()
    {
        // sampleRate = 1000 => 1ms = 1 frame
        short[] input = [1, 2, 300, 400, 500, 6, 7];
        string srcPath = GetTempFilePath("proc_in.raw");
        string destPath = GetTempFilePath("proc_out.wav");
        await File.WriteAllBytesAsync(srcPath, SamplesToBytes(input), Ct);

        const int silenceStartMs = 100;
        const int silenceEndMs = 100;

        TimeSpan duration = await AudioUtility.ProcessPcmToWavAsync(
            srcPath, destPath,
            sampleRate: 1000, channels: 1,
            fadeInMs: 0, fadeOutMs: 0,
            trimStartMs: 2, trimEndMs: 2,
            silenceStartMs: silenceStartMs, silenceEndMs: silenceEndMs,
            token: Ct);

        byte[] wavBytes = await File.ReadAllBytesAsync(destPath, Ct);
        short[] result = BytesToSamples(AudioUtility.ExtractPcmData(wavBytes).ToArray());

        Assert.Equal(AudioFormatConstants.RiffHeaderSize + result.Length * sizeof(short), wavBytes.Length);
        Assert.Equal(silenceStartMs + 3 + silenceEndMs, result.Length);
        Assert.All(result[..silenceStartMs], s => Assert.Equal((short)0, s));
        Assert.Equal([300, 400, 500], result[silenceStartMs..(silenceStartMs + 3)]);
        Assert.All(result[(silenceStartMs + 3)..], s => Assert.Equal((short)0, s));
        Assert.Equal(TimeSpan.FromMilliseconds(silenceStartMs + 3 + silenceEndMs), duration);
    }

    [Fact]
    public async Task ProcessPcmToWavAsync_AppliesFadeInAndFadeOut()
    {
        // sampleRate = 1000, 10 frames of constant 1000; fadeIn = 4ms, fadeOut = 4ms
        short[] input = Enumerable.Repeat((short)1000, 10).ToArray();
        string srcPath = GetTempFilePath("fade_in.raw");
        string destPath = GetTempFilePath("fade_out.wav");
        await File.WriteAllBytesAsync(srcPath, SamplesToBytes(input), Ct);

        await AudioUtility.ProcessPcmToWavAsync(
            srcPath, destPath,
            sampleRate: 1000, channels: 1,
            fadeInMs: 4, fadeOutMs: 4,
            trimStartMs: 0, trimEndMs: 0,
            token: Ct);

        short[] body = BytesToSamples(AudioUtility.ExtractPcmData(await File.ReadAllBytesAsync(destPath, Ct)).ToArray());

        Assert.Equal(10, body.Length);
        // Fade in: 0/4, 1/4, 2/4, 3/4
        Assert.Equal([0, 250, 500, 750], body[0..4]);
        // Full volume middle
        Assert.Equal([1000, 1000], body[4..6]);
        // Fade out: 3/4, 2/4, 1/4, 0/4
        Assert.Equal([750, 500, 250, 0], body[6..10]);
    }

    [Fact]
    public async Task ProcessPcmToWavAsync_ScalesFadesWhenExceedingValidDuration()
    {
        short[] input = Enumerable.Repeat((short)1000, 4).ToArray();
        string srcPath = GetTempFilePath("scale_in.raw");
        string destPath = GetTempFilePath("scale_out.wav");
        await File.WriteAllBytesAsync(srcPath, SamplesToBytes(input), Ct);

        await AudioUtility.ProcessPcmToWavAsync(
            srcPath, destPath,
            sampleRate: 1000, channels: 1,
            fadeInMs: 10, fadeOutMs: 10,
            trimStartMs: 0, trimEndMs: 0,
            token: Ct);

        short[] body = BytesToSamples(AudioUtility.ExtractPcmData(await File.ReadAllBytesAsync(destPath, Ct)).ToArray());

        // Scaled to 2 frames fade-in (0, 500) and 2 frames fade-out (500, 0)
        Assert.Equal([0, 500, 500, 0], body);
    }

    [Fact]
    public async Task ProcessPcmToWavAsync_OutputsOnlySilenceWhenTrimExceedsDuration()
    {
        short[] input = [1000, 2000];
        string srcPath = GetTempFilePath("trim_all_in.raw");
        string destPath = GetTempFilePath("trim_all_out.wav");
        await File.WriteAllBytesAsync(srcPath, SamplesToBytes(input), Ct);

        const int silenceStartMs = 100;
        const int silenceEndMs = 100;

        await AudioUtility.ProcessPcmToWavAsync(
            srcPath, destPath,
            sampleRate: 1000, channels: 1,
            fadeInMs: 5, fadeOutMs: 5,
            trimStartMs: 5, trimEndMs: 5,
            silenceStartMs: silenceStartMs, silenceEndMs: silenceEndMs,
            token: Ct);

        short[] result = BytesToSamples(AudioUtility.ExtractPcmData(await File.ReadAllBytesAsync(destPath, Ct)).ToArray());
        Assert.Equal(silenceStartMs + silenceEndMs, result.Length);
        Assert.All(result, s => Assert.Equal((short)0, s));
    }

    [Fact]
    public async Task ProcessPcmToWavAsync_ThrowsWhenCancelled()
    {
        short[] input = [100, 200, 300, 400];
        string srcPath = GetTempFilePath("cancel_in.raw");
        string destPath = GetTempFilePath("cancel_out.wav");
        await File.WriteAllBytesAsync(srcPath, SamplesToBytes(input), Ct);

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            AudioUtility.ProcessPcmToWavAsync(
                srcPath, destPath,
                sampleRate: 1000, channels: 1,
                fadeInMs: 0, fadeOutMs: 0,
                trimStartMs: 0, trimEndMs: 0,
                token: cts.Token));
    }
}
