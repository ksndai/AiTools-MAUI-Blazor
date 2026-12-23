namespace AiTools.Services.DB;

/// <summary>
/// 音声ファイルと履歴の紐付けを管理するサービス。
/// </summary>
public interface IAudioReferenceService
{
    /// <summary>
    /// 指定された音声参照レコードの有効/無効状態を切り替えます。
    /// 有効にする際は、同一コンテキストの他の参照を自動的に無効化します。
    /// </summary>
    Task ToggleAudioReferenceEnabledAsync(int referenceId);
}

/// <summary>
/// IAudioReferenceServiceの実装。
/// ページ種別に応じてDB参照またはローカル設定への保存を行います。
/// </summary>
public class AudioReferenceService(
    DbServiceDependencies db) : BaseDbService(db), IAudioReferenceService
{
    /// <inheritdoc/>
    public async Task ToggleAudioReferenceEnabledAsync(int referenceId)
    {
        await RunInLockAsync(async (dbContext) =>
        {
            var target = await dbContext.AudioReferences.FindAsync(referenceId);
            if (target is null) return;

            if (target.IsEnabled)
            {
                // 「有効」なら、単に「無効」にする
                target.IsEnabled = false;
            }
            else
            {
                // 現在「無効」なら、「有効」にする
                await DisableActiveReferencesAsync(dbContext, target);

                target.IsEnabled = true;
            }

            await dbContext.SaveChangesAsync();
            Logger.LogDebug("音声参照ID:{Id} の有効状態を {State} に変更しました。", referenceId, target.IsEnabled);
        });
    }

    /// <summary>
    /// 指定された条件に一致する、現在有効な参照を検索し、すべて無効化します。
    /// </summary>
    private static async Task DisableActiveReferencesAsync(
        AppDbContext dbContext,
        AudioReference context)
    {
        var query = dbContext.AudioReferences
            .Where(r => r.TaskType == context.TaskType && r.IsEnabled)
            .Where(r => r.HistoryId == context.HistoryId);

        var activeRefs = await query.ToListAsync();
        foreach (var refItem in activeRefs)
        {
            refItem.IsEnabled = false;
        }
    }
}