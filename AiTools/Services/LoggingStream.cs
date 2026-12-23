namespace AiTools.Services;

/// <summary>
/// ストリーミングデータの傍受とバッファリング処理
/// </summary>
public class LoggingStream(
    Stream innerStream,
    Action<string> onCompleted,
    IDisposable? ownerContent = null) : Stream
{
    /// <summary>
    /// キャプチャデータの最大バイト数
    /// </summary>
    public const long MaxCaptureBytes = 2 * 1024 * 1024;

    /// <summary>
    /// 受信データのバッファ領域
    /// </summary>
    private readonly MemoryStream _buffer = new();

    /// <summary>
    /// 完了状態の管理フラグ
    /// </summary>
    private int _completed;

    /// <summary>
    /// リソース破棄状態の管理フラグ（0: 有効, 1: 破棄済み）
    /// </summary>
    private int _isDisposed;

    /// <summary>
    /// 読み込み可能判定
    /// </summary>
    public override bool CanRead => innerStream.CanRead;

    /// <summary>
    /// シーク可能判定
    /// </summary>
    public override bool CanSeek => false;

    /// <summary>
    /// 書き込み可能判定
    /// </summary>
    public override bool CanWrite => false;

    /// <summary>
    /// ストリームの総長
    /// </summary>
    public override long Length => innerStream.Length;

    /// <summary>
    /// 現在の読み書き位置
    /// </summary>
    public override long Position
    {
        get => innerStream.Position;
        set => throw new NotSupportedException();
    }

    /// <summary>
    /// 非同期でのデータ読み込み処理
    /// </summary>
    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        // 内部ストリームからのデータ読み込み
        int bytesRead = await innerStream.ReadAsync(buffer, cancellationToken);

        // 読み込みデータに応じたバッファ追加または完了処理
        if (bytesRead > 0)
        {
            AppendToBuffer(buffer.Span[..bytesRead]);
        }
        else
        {
            TriggerCompleted();
        }

        return bytesRead;
    }

    /// <summary>
    /// 非同期での配列データ読み込み処理
    /// </summary>
    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    /// <summary>
    /// スパンを対象とした同期データ読み込み処理
    /// </summary>
    public override int Read(Span<byte> buffer)
    {
        // 内部ストリームからの同期データ読み込み
        int bytesRead = innerStream.Read(buffer);

        // 読み込みデータに応じたバッファ追加または完了処理の実行
        if (bytesRead > 0)
        {
            AppendToBuffer(buffer[..bytesRead]);
        }
        else
        {
            TriggerCompleted();
        }

        return bytesRead;
    }

    /// <summary>
    /// 配列を対象とした同期データ読み込み処理
    /// </summary>
    public override int Read(byte[] buffer, int offset, int count) =>
        Read(buffer.AsSpan(offset, count));

    /// <summary>
    /// バッファへのデータ追加処理
    /// </summary>
    private void AppendToBuffer(ReadOnlySpan<byte> span)
    {
        // キャプチャ上限未満の場合のバッファ書き込み
        if (_buffer.Length < MaxCaptureBytes)
        {
            int copyCount = (int)Math.Min(span.Length, MaxCaptureBytes - _buffer.Length);
            _buffer.Write(span[..copyCount]);
        }
    }

    /// <summary>
    /// バッファリングされたテキストの抽出処理
    /// </summary>
    private string ExtractBufferedText()
    {
        // バッファセグメントからの文字列変換
        if (_buffer.TryGetBuffer(out var segment))
        {
            return Encoding.UTF8.GetString(segment.AsSpan(0, (int)_buffer.Length));
        }

        // 配列変換による文字列取得
        return Encoding.UTF8.GetString(_buffer.ToArray());
    }

    /// <summary>
    /// 完了時コールバックの非同期実行処理
    /// </summary>
    private void TriggerCompleted()
    {
        // 完了状態の原子的な更新と重複実行の防止
        if (Interlocked.Exchange(ref _completed, 1) != 0)
        {
            return;
        }

        try
        {
            // バッファテキストの取得と完了通知の実行
            string text = ExtractBufferedText();
            onCompleted(text);
        }
        catch
        {
            // ロギング処理の例外抑制
        }
    }

    /// <summary>
    /// リソースの解放処理
    /// </summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing && Interlocked.Exchange(ref _isDisposed, 1) == 0)
        {
            TriggerCompleted();
            _buffer.Dispose();
            innerStream.Dispose();
            ownerContent?.Dispose();
        }
        base.Dispose(disposing);
    }

    /// <summary>
    /// 非同期リソースの解放処理
    /// </summary>
    public override async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _isDisposed, 1) == 0)
        {
            TriggerCompleted();
            await _buffer.DisposeAsync();
            await innerStream.DisposeAsync();
            ownerContent?.Dispose();
        }
        Dispose(disposing: false);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// バッファのフラッシュ処理
    /// </summary>
    public override void Flush() => innerStream.Flush();

    /// <summary>
    /// 非同期バッファフラッシュ処理
    /// </summary>
    public override Task FlushAsync(CancellationToken cancellationToken) => innerStream.FlushAsync(cancellationToken);

    /// <summary>
    /// シーク操作（未サポート）
    /// </summary>
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <summary>
    /// 長さ設定操作（未サポート）
    /// </summary>
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <summary>
    /// 書き込み操作（未サポート）
    /// </summary>
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}