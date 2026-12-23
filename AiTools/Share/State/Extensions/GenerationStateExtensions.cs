namespace AiTools.Share.State.Extensions;

/// <summary>
/// 生成状態に関する拡張機能の提供
/// </summary>
public static class GenerationStateExtensions
{
    /// <summary>
    /// 生成結果が保持されているか判定
    /// </summary>
    public static bool HasResult(this IGenerationState state)
    {
        return !string.IsNullOrEmpty(state.Summary) ||
               !string.IsNullOrEmpty(state.CommentAnalysis) ||
               state.PodcastDialogues.Count > 0 ||
               state.AudioCacheIds.Count > 0;
    }

    /// <summary>
    /// 指定されたタスク種別の生成結果が保持されているか判定
    /// </summary>
    public static bool HasContent(this IGenerationState state, TaskType taskType) => taskType switch
    {
        TaskType.Summary => !string.IsNullOrWhiteSpace(state.Summary),
        TaskType.CommentAnalysis => !string.IsNullOrWhiteSpace(state.CommentAnalysis),
        TaskType.Podcast => state.PodcastDialogues.Count > 0,
        _ => false
    };

    /// <summary>
    /// 指定されたタスク種別に対応する音声キャッシュIDを取得
    /// </summary>
    public static Guid? GetAudioId(this IGenerationState state, TaskType taskType)
    {
        if (TaskTypeLink.TryGetAudioTaskType(taskType, out var audioTaskType) &&
            state.AudioCacheIds.TryGetValue(audioTaskType, out var id))
        {
            return id;
        }
        return null;
    }

    /// <summary>
    /// タスク種別に応じた音声生成用引数の構築
    /// </summary>
    public static AudioArgs GenerateAudioArgs(this IGenerationState state, TaskType taskType)
    {
        var textTaskType = TaskTypeLink.GetTextTaskType(taskType);

        return textTaskType switch
        {
            TaskType.Summary => state.CreateSimpleAudioArgs(TaskType.Summary, state.Summary),
            TaskType.CommentAnalysis => state.CreateSimpleAudioArgs(TaskType.CommentAnalysis, state.CommentAnalysis),
            TaskType.Podcast => state.CreateAudioArgs(TaskType.Podcast, [.. state.PodcastDialogues.Select(i => new TextItem(i.Speaker, i.Text))]),
            _ => throw new ArgumentException($"音声生成に対応していないTaskTypeです: {taskType}", nameof(taskType))
        };
    }

    /// <summary>
    /// 複数テキスト項目を対象とする音声生成用引数の作成
    /// </summary>
    private static AudioArgs CreateAudioArgs(this IGenerationState state, TaskType taskType, List<TextItem> items)
    {
        var audioTaskType = TaskTypeLink.GetAudioTaskType(taskType);
        var title = TaskTypeDisplayHelper.GetDisplayInfo(taskType).DisplayName;

        return new AudioArgs
        {
            TextItems = items,
            ProcessName = $"{title}音声生成",
            Id = state.HistoryId,
            Page = state.Page,
            TaskType = audioTaskType,
            State = state,
        };
    }

    /// <summary>
    /// 単一テキスト項目を対象とする音声生成用引数の作成
    /// </summary>
    private static AudioArgs CreateSimpleAudioArgs(this IGenerationState state, TaskType taskType, string? content)
    {
        return state.CreateAudioArgs(
            taskType,
            [new TextItem(Speaker.Main, content ?? "")]
        );
    }

    /// <summary>
    /// 状態から履歴エンティティを生成
    /// </summary>
    public static History MapStateToHistory(this IGenerationState state)
    {
        var newHistory = new History
        {
            Id = state.HistoryId,
            Title = state.Title ?? string.Empty,
            Summary = state.Summary ?? string.Empty,
            CommentAnalysis = state.CommentAnalysis ?? string.Empty,
            Content = state.Content,
            Page = state.Page,
            OriginalUrl = state.Url,
            ContentPublishedAt = state.ContentPublishedAt,
            Comments = [.. ConvertToEntities(state.Comments ?? [], state.HistoryId)],
            PodcastDialogues = [.. state.PodcastDialogues.Select(de => new PodcastDialogue { Speaker = de.Speaker, Text = de.Text, OrderIndex = de.OrderIndex, CreatedAt = de.CreatedAt })],
            ModelName = state.SelectedModel,
            ProviderType = state.ProviderType,
            Transcript = state.Transcript
        };

        return state.MapCustomPropertiesToEntity(newHistory);
    }

    /// <summary>
    /// 履歴エンティティから状態を復元
    /// </summary>
    public static void Apply(this IGenerationState state, History history)
    {
        state.HistoryId = history.Id;
        state.Summary = history.Summary;
        state.CommentAnalysis = history.CommentAnalysis;
        state.Url = history.OriginalUrl;

        state.AudioCacheIds = history.AudioReferences
            .Where(afr => afr.IsEnabled)
            .ToDictionary(
                afr => afr.TaskType,
                afr => afr.AudioCacheId
            );

        state.PodcastDialogues = [.. history.PodcastDialogues
            .OrderBy(p => p.OrderIndex)
            .Select(p => new DialogueEntry(p.Speaker, p.Text, p.OrderIndex, p.CreatedAt))];

        state.SelectedModel = history.ModelName ?? string.Empty;
        state.ProviderType = history.ProviderType.GetValueOrDefault();

        state.RestoreArchivedContent(history);
    }

    /// <summary>
    /// コメントリストをデータベースエンティティへ再帰的に変換
    /// </summary>
    private static List<Comment> ConvertToEntities(List<CommentData> sourceComments, Guid id)
    {
        var result = new List<Comment>();
        int orderIndex = 0;

        foreach (var data in sourceComments)
        {
            var entity = new Comment
            {
                Text = data.Text,
                UserType = data.UserType,
                AuthorName = data.AuthorName,
                AuthorTitle = data.AuthorTitle,
                PostedAt = data.PostedAt,
                OrderIndex = orderIndex++,
                HistoryId = id,
                Replies = data.Replies is not null
                    ? ConvertToEntities(data.Replies, id)
                    : [],
                LikeCount = data.LikeCount,
            };
            result.Add(entity);
        }
        return result;
    }

    /// <summary>
    /// コメントエンティティ群を表示用データへ再帰的に変換
    /// </summary>
    public static List<CommentData> ConvertEntitiesToCommentData(IEnumerable<Comment> comments)
    {
        var allComments = comments.ToList();

        CommentData ConvertEntityToData(Comment entity)
        {
            var children = allComments
                .Where(c => c.ParentId == entity.Id)
                .OrderBy(c => c.OrderIndex)
                .Select(ConvertEntityToData)
                .ToList();

            return new CommentData(
                entity.Text,
                entity.UserType,
                entity.AuthorName,
                entity.AuthorTitle,
                entity.PostedAt,
                children,
                entity.LikeCount
            );
        }

        return [.. allComments
             .Where(c => c.ParentId is null)
             .OrderBy(c => c.OrderIndex)
             .Select(ConvertEntityToData)];
    }
}