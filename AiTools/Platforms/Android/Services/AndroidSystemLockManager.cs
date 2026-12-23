using Android.OS;
using Android.Net.Wifi;
using AndroidContext = Android.Content.Context;
using Android.Net;

namespace AiTools.Platforms.Android.Services;

/// <summary>
/// システムロックの管理クラス
/// </summary>
public sealed class AndroidSystemLockManager(AndroidContext context, ILogger? logger = null) : IDisposable
{
    /// <summary>
    /// コンテキスト
    /// </summary>
    private readonly AndroidContext _context = context ?? throw new ArgumentNullException(nameof(context));

    /// <summary>
    /// 排他制御用オブジェクト
    /// </summary>
    private readonly Lock _lockObj = new();

    /// <summary>
    /// CPUサスペンド防止ロック
    /// </summary>
    private PowerManager.WakeLock? _wakeLock;

    /// <summary>
    /// Wi-Fi接続維持ロック
    /// </summary>
    private WifiManager.WifiLock? _wifiLock;

    /// <summary>
    /// ガベージコレクション用の破棄フラグ
    /// </summary>
    private bool _isDisposed;

    /// <summary>
    /// システムロックの取得
    /// </summary>
    public void Acquire()
    {
        lock (_lockObj)
        {
            // インスタンスの状態確認
            if (_isDisposed)
            {
                return;
            }

            try
            {
                // CPUスリープ防止制御
                if (_wakeLock is null)
                {
                    var powerManager = (PowerManager?)_context.GetSystemService(AndroidContext.PowerService);
                    _wakeLock = powerManager?.NewWakeLock(WakeLockFlags.Partial, "AiTools::WorkflowWakeLock");
                    _wakeLock?.Acquire();
                    logger?.LogDebug("CPUサスペンド防止ロック（WakeLock）を取得しました。");
                }

                // Wi-Fi接続切断防止制御
                if (_wifiLock is null)
                {
                    var wifiManager = (WifiManager?)_context.GetSystemService(AndroidContext.WifiService);
                    _wifiLock = wifiManager?.CreateWifiLock(WifiMode.FullHighPerf, "AiTools::WorkflowWifiLock");
                    _wifiLock?.Acquire();
                    logger?.LogDebug("Wi-Fi切断防止ロック（WifiLock）を取得しました。");
                }
            }
            catch (Exception ex)
            {
                // エラーのハンドリング
                logger?.LogError(ex, "システムロックの取得中にエラーが発生しました。");
            }
        }
    }

    /// <summary>
    /// システムロックの解放
    /// </summary>
    public void Release()
    {
        lock (_lockObj)
        {
            try
            {
                // CPUスリープ防止機能の無効化
                if (_wakeLock is not null)
                {
                    if (_wakeLock.IsHeld)
                    {
                        _wakeLock.Release();
                        logger?.LogDebug("CPUサスペンド防止ロック（WakeLock）を解放しました。");
                    }
                    _wakeLock = null;
                }

                // Wi-Fi接続切断防止機能の無効化
                if (_wifiLock is not null)
                {
                    if (_wifiLock.IsHeld)
                    {
                        _wifiLock.Release();
                        logger?.LogDebug("Wi-Fi切断防止ロック（WifiLock）を解放しました。");
                    }
                    _wifiLock = null;
                }
            }
            catch (Exception ex)
            {
                // エラーのハンドリング
                logger?.LogError(ex, "システムロックの解放処理中にエラーが発生しました。");
            }
        }
    }

    /// <summary>
    /// リソースの解放
    /// </summary>
    public void Dispose()
    {
        // 破棄状態に応じたリソース解放処理
        if (!_isDisposed)
        {
            Release();
            _isDisposed = true;
        }
        GC.SuppressFinalize(this);
    }
}