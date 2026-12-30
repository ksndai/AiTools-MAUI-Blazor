using Android.OS;
using AndroidContext = Android.Content.Context;

namespace AiTools.Platforms.Android.Services;

/// <summary>
/// システムロックの管理クラス
/// </summary>
public sealed class AndroidSystemLockManager(AndroidContext context) : IDisposable
{
    /// <summary>
    /// コンテキスト
    /// </summary>
    private readonly AndroidContext _context = context ?? throw new ArgumentNullException(nameof(context));

    /// <summary>
    /// CPUサスペンド防止ロック
    /// </summary>
    private PowerManager.WakeLock? _wakeLock;

    /// <summary>
    /// ガベージコレクション用の破棄フラグ
    /// </summary>
    private bool _isDisposed;

    /// <summary>
    /// システムロックの取得
    /// </summary>
    public void Acquire()
    {
        if (_isDisposed || _wakeLock is not null)
        {
            return;
        }

        try
        {
            // CPUスリープ防止制御
            var powerManager = (PowerManager?)_context.GetSystemService(AndroidContext.PowerService);
            _wakeLock = powerManager?.NewWakeLock(WakeLockFlags.Partial, "AiTools::WorkflowWakeLock");
            _wakeLock?.Acquire();
            AppLog.Debug("CPUサスペンド防止ロック（WakeLock）を取得しました。");
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, "システムロックの取得中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// システムロックの解放
    /// </summary>
    public void Release()
    {
        try
        {
            // CPUスリープ防止機能の無効化
            if (_wakeLock is not null)
            {
                if (_wakeLock.IsHeld)
                {
                    _wakeLock.Release();
                    AppLog.Debug("CPUサスペンド防止ロック（WakeLock）を解放しました。");
                }
                _wakeLock = null;
            }
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, "システムロックの解放処理中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// リソースの解放
    /// </summary>
    public void Dispose()
    {
        if (!_isDisposed)
        {
            Release();
            _isDisposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
