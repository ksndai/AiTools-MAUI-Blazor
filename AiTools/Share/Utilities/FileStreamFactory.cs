namespace AiTools.Share.Utilities;

/// <summary>
/// ファイル操作用ストリーム生成の一元管理を行うファクトリクラス
/// </summary>
public static class FileStreamFactory
{
    /// <summary>
    /// 既定のバッファサイズ
    /// </summary>
    private const int DefaultIoBufferSize = 65536;

    /// <summary>
    /// 非同期シーケンシャル読み込みストリームの生成
    /// </summary>
    public static FileStream CreateAsyncReader(string path)
    {
        // 読み込み処理の準備
        return new FileStream(path, new FileStreamOptions
        {
            Mode = FileMode.Open,
            Access = FileAccess.Read,
            Share = FileShare.Read,
            Options = FileOptions.Asynchronous | FileOptions.SequentialScan,
            BufferSize = DefaultIoBufferSize
        });
    }

    /// <summary>
    /// バッファリング無効化の非同期シーケンシャル読み込みストリームの生成
    /// </summary>
    public static FileStream CreateAsyncUnbufferedReader(string path)
    {
        // メモリ効率を重視した読み込み処理の準備
        return new FileStream(path, new FileStreamOptions
        {
            Mode = FileMode.Open,
            Access = FileAccess.Read,
            Share = FileShare.Read,
            Options = FileOptions.Asynchronous | FileOptions.SequentialScan,
            BufferSize = 0
        });
    }

    /// <summary>
    /// 新規作成および非同期書き込み用排他ストリームの生成
    /// </summary>
    public static FileStream CreateAsyncWriter(string path)
    {
        // 排他書き込み処理の準備
        return new FileStream(path, new FileStreamOptions
        {
            Mode = FileMode.Create,
            Access = FileAccess.Write,
            Share = FileShare.None,
            Options = FileOptions.Asynchronous,
            BufferSize = DefaultIoBufferSize
        });
    }

    /// <summary>
    /// 新規作成および非同期書き込み用読み取り共有ストリームの生成
    /// </summary>
    public static FileStream CreateAsyncWriterWithReadShare(string path)
    {
        // 共有可能な書き込み処理の準備
        return new FileStream(path, new FileStreamOptions
        {
            Mode = FileMode.Create,
            Access = FileAccess.Write,
            Share = FileShare.Read,
            Options = FileOptions.Asynchronous,
            BufferSize = DefaultIoBufferSize
        });
    }

    /// <summary>
    /// 非同期読み書き用排他ストリームの生成
    /// </summary>
    public static FileStream CreateAsyncReadWriter(string path)
    {
        // 排他読み書き処理の準備
        return new FileStream(path, new FileStreamOptions
        {
            Mode = FileMode.Create,
            Access = FileAccess.ReadWrite,
            Share = FileShare.None,
            Options = FileOptions.Asynchronous,
            BufferSize = DefaultIoBufferSize
        });
    }

    /// <summary>
    /// 共有モードでの非同期読み込みストリームの生成
    /// </summary>
    public static FileStream CreateSharedAsyncReader(string path)
    {
        // 競合を回避した読み込み処理の準備
        return new FileStream(path, new FileStreamOptions
        {
            Mode = FileMode.Open,
            Access = FileAccess.Read,
            Share = FileShare.ReadWrite,
            Options = FileOptions.Asynchronous,
            BufferSize = DefaultIoBufferSize
        });
    }

    /// <summary>
    /// 同期シーケンシャル読み込みストリームの生成
    /// </summary>
    public static FileStream CreateSyncReader(string path)
    {
        // 同期読み込み処理の準備
        return new FileStream(path, new FileStreamOptions
        {
            Mode = FileMode.Open,
            Access = FileAccess.Read,
            Share = FileShare.Read,
            Options = FileOptions.SequentialScan,
            BufferSize = DefaultIoBufferSize
        });
    }

    /// <summary>
    /// 新規作成および同期書き込み用排他ストリームの生成
    /// </summary>
    public static FileStream CreateSyncWriter(string path)
    {
        // 同期排他書き込み処理の準備
        return new FileStream(path, new FileStreamOptions
        {
            Mode = FileMode.Create,
            Access = FileAccess.Write,
            Share = FileShare.None,
            Options = FileOptions.None,
            BufferSize = DefaultIoBufferSize
        });
    }
}