namespace AiTools.Share.Utilities;

/// <summary>
/// 非同期の遅延処理の提供
/// </summary>
public static class DelayHelper
{
    /// <summary>
    /// 最小待機時間
    /// </summary>
    private const int MinMilliseconds = 1000;

    /// <summary>
    /// 最大待機時間
    /// </summary>
    private const int MaxMilliseconds = 1500;

    /// <summary>
    /// 共通計測用ストップウォッチ
    /// </summary>
    private static readonly Stopwatch _sw = Stopwatch.StartNew();

    /// <summary>
    /// キーごとの最終アクセス時刻管理
    /// </summary>
    private static readonly Dictionary<string, long> _lastAccessMs = [];

    /// <summary>
    /// 排他制御用ロック
    /// </summary>
    private static readonly Lock _lock = new();

    /// <summary>
    /// デフォルト待機範囲でのアクセス間隔保証
    /// </summary>
    public static Task EnsureIntervalAsync(string key, CancellationToken token = default)
    {
        // デフォルト範囲での間隔制御委譲
        return EnsureIntervalAsync(key, MinMilliseconds, MaxMilliseconds, token);
    }

    /// <summary>
    /// 指定範囲でのアクセス間隔保証
    /// </summary>
    private static async Task EnsureIntervalAsync(string key, int minMs, int maxMs, CancellationToken token = default)
    {
        long delayNeeded = 0;
        long currentMs = _sw.ElapsedMilliseconds;

        // アクセス履歴の更新と必要待機時間の算出
        lock (_lock)
        {
            // 前回アクセスとの経過時間判定
            if (_lastAccessMs.TryGetValue(key, out var lastMs))
            {
                long elapsed = currentMs - lastMs;
                long required = Random.Shared.Next(minMs, maxMs);

                // 必要間隔に満たない場合の待機時間設定
                if (elapsed < required)
                {
                    delayNeeded = required - elapsed;
                }
            }

            // 次回基準時刻の更新
            _lastAccessMs[key] = currentMs + delayNeeded;
        }

        // 待機処理の実行
        if (delayNeeded > 0)
        {
            await Task.Delay((int)delayNeeded, token);
        }
    }

    /// <summary>
    /// スクレイピング用の非同期待機
    /// </summary>
    public static async Task WaitScraperAsync(CancellationToken token = default)
    {
        // ランダム遅延によるアクセス分散
        await WaitRandomlyAsync(MinMilliseconds, MaxMilliseconds, token);
    }

    /// <summary>
    /// ミリ秒範囲指定によるランダム非同期待機
    /// </summary>
    private static async Task WaitRandomlyAsync(int minMilliseconds, int maxMilliseconds, CancellationToken token = default)
    {
        // 待機範囲パラメータの妥当性検証
        if (minMilliseconds < 0 || maxMilliseconds < 0 || minMilliseconds > maxMilliseconds)
        {
            throw new ArgumentException("遅延時間の指定が不正です。");
        }

        // 待機時間の算出
        int delayTime = Random.Shared.Next(minMilliseconds, maxMilliseconds);

        // 遅延タスクの実行
        await Task.Delay(delayTime, token);
    }
}