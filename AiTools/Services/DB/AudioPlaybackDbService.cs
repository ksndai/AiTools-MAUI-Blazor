namespace AiTools.Services.DB;

/// <summary>
/// 音声再生用データベース処理サービスのインターフェース
/// </summary>
public interface IAudioPlaybackDbService
{
    /// <summary>
    /// 次に再生すべき有効な音声トラック要求の取得
    /// </summary>
    Task<AudioPlayRequest?> GetNextPlaybackRequestAsync(Guid id, TaskType currentType, AppPage? page);
}

/// <summary>
/// 音声再生用データベース処理サービスの実装
/// </summary>
public class AudioPlaybackDbService(
    DbServiceDependencies db,
    ISettingsService settingsService) : BaseDbService(db), IAudioPlaybackDbService
{
    /// <summary>
    /// 次に再生すべき有効な音声トラック要求の取得
    /// </summary>
    public Task<AudioPlayRequest?> GetNextPlaybackRequestAsync(Guid id, TaskType currentType, AppPage? page) =>
        RunInLockAsync(async (dbContext) =>
        {
            // 連続再生設定の取得
            var settings = settingsService.GetCurrentSettings();

            var currentTextType = TaskTypeLink.GetTextTaskType(currentType);
            int currentIndex = settings.ContentTasks.FindIndex(item => item.TaskType == currentTextType);
            if (currentIndex == -1)
            {
                return null;
            }

            // 後続タスクの検証ループ
            for (int i = currentIndex + 1; i < settings.ContentTasks.Count; i++)
            {
                var nextTask = settings.ContentTasks[i];

                if (!nextTask.ContinuousPlayback)
                {
                    continue;
                }

                var nextAudioType = TaskTypeLink.GetAudioTaskType(nextTask.TaskType);

                // データベース上の音声参照情報の検索
                var nextRef = await dbContext.AudioReferences
                    .AsNoTracking()
                    .Include(a => a.AudioCache)
                    .FirstOrDefaultAsync(a =>
                        a.HistoryId == id &&
                        a.TaskType == nextAudioType &&
                        a.IsEnabled);

                if (nextRef is not null && nextRef.AudioCache is not null)
                {
                    // 音声ファイルの物理存在確認
                    var fullPath = AudioPathHelper.FindPlayablePath(nextRef.AudioCacheId);
                    if (fullPath is not null)
                    {
                        // 再生対象情報の構築と再生要求の作成
                        var history = await dbContext.Histories
                            .AsNoTracking()
                            .FirstOrDefaultAsync(s => s.Id == id);

                        string title = history?.Title ?? DefaultAudio.Title;
                        string displayName = AudioPathHelper.GetDisplayName(nextAudioType, title);

                        return new AudioPlayRequest(
                            nextRef.AudioCacheId,
                            displayName,
                            page,
                            id,
                            nextAudioType
                        );
                    }
                }
            }

            return null;
        });
}