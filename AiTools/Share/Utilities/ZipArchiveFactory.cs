namespace AiTools.Share.Utilities;

public static class ZipArchiveFactory
{
    /// <summary>
    /// 非同期でZipArchiveを生成するファクトリメソッド
    /// </summary>
    public static Task<ZipArchive> CreateAsync(
        Stream stream,
        ZipArchiveMode mode,
        bool leaveOpen = false,
        CancellationToken ct = default)
    {
        // ZipArchiveの生成を非同期で実行
        return ZipArchive.CreateAsync(stream, mode, leaveOpen, Encoding.UTF8, ct);
    }
}