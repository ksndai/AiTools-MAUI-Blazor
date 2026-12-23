namespace AiTools.Core.Share.Models;

/// <summary>
/// リトライ可能な外部APIの一時的な障害を表す例外
/// </summary>
public class TransientExternalApiException(
    string message,
    Exception? innerException = null,
    string? errorReason = null) : Exception(message, innerException)
{
    /// <summary>
    /// 進捗表示・ログ用の短いエラー理由ラベル
    /// </summary>
    public string? ErrorReason { get; } = errorReason;
}

/// <summary>
/// リトライ処理に必要な共通プロパティを定義するインターフェース
/// </summary>
public interface IRetryableRequest
{
    string? ProcessName { get; }
    Func<string, Task>? ReportProgressAction { get; }
}

/// <summary>
/// リトライポリシーに必要な設定値を提供するインターフェース
/// </summary>
public interface IRetrySettingsProvider
{
    /// <summary>
    /// 最大リトライ回数
    /// </summary>
    int RetryCount { get; }

    /// <summary>
    /// 初回ベース待機時間（秒）
    /// </summary>
    double RetryDelaySeconds { get; }
}
