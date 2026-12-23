namespace AiTools.Tests.Services;

public class BaseDbServiceSyncAudioReferencesTests
{
    [Fact]
    public void SyncAudioReferences_AddsNewReferences_AndDisablesReplacedOrRemovedOnes()
    {
        var historyId = Guid.NewGuid();
        var oldSummaryAudioId = Guid.NewGuid();
        var newSummaryAudioId = Guid.NewGuid();
        var removedPodcastAudioId = Guid.NewGuid();
        var newCommentAudioId = Guid.NewGuid();

        var existingRefs = new List<AudioReference>
        {
            new()
            {
                HistoryId = historyId,
                TaskType = TaskType.SummaryAudio,
                AudioCacheId = oldSummaryAudioId,
                IsEnabled = true
            },
            new()
            {
                HistoryId = historyId,
                TaskType = TaskType.PodcastAudio,
                AudioCacheId = removedPodcastAudioId,
                IsEnabled = true
            }
        };

        var stateAudioIds = new Dictionary<TaskType, Guid>
        {
            [TaskType.SummaryAudio] = newSummaryAudioId,
            [TaskType.CommentAnalysisAudio] = newCommentAudioId
        };

        BaseDbService.SyncAudioReferences(existingRefs, stateAudioIds, historyId);

        Assert.Equal(4, existingRefs.Count);

        // 差し替えられた旧要約音声は無効化され、新しい要約音声が有効で追加される
        Assert.False(existingRefs.Single(r => r.AudioCacheId == oldSummaryAudioId).IsEnabled);
        var addedSummary = existingRefs.Single(r => r.AudioCacheId == newSummaryAudioId);
        Assert.True(addedSummary.IsEnabled);
        Assert.Equal(TaskType.SummaryAudio, addedSummary.TaskType);
        Assert.Equal(historyId, addedSummary.HistoryId);

        // State に存在しなくなったポッドキャスト音声は無効化される
        Assert.False(existingRefs.Single(r => r.AudioCacheId == removedPodcastAudioId).IsEnabled);

        // 新規タスクのコメント分析音声が有効で追加される
        var addedComment = existingRefs.Single(r => r.AudioCacheId == newCommentAudioId);
        Assert.True(addedComment.IsEnabled);
        Assert.Equal(TaskType.CommentAnalysisAudio, addedComment.TaskType);
    }

    [Fact]
    public void SyncAudioReferences_ReEnablesExistingDisabledReference_WithoutDuplicates()
    {
        var historyId = Guid.NewGuid();
        var audioId = Guid.NewGuid();

        var existingRefs = new List<AudioReference>
        {
            new()
            {
                HistoryId = historyId,
                TaskType = TaskType.SummaryAudio,
                AudioCacheId = audioId,
                IsEnabled = false
            }
        };

        var stateAudioIds = new Dictionary<TaskType, Guid>
        {
            [TaskType.SummaryAudio] = audioId
        };

        BaseDbService.SyncAudioReferences(existingRefs, stateAudioIds, historyId);

        var onlyRef = Assert.Single(existingRefs);
        Assert.True(onlyRef.IsEnabled);
        Assert.Equal(audioId, onlyRef.AudioCacheId);
    }
}
