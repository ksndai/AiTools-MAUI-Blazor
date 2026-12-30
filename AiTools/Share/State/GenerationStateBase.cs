namespace AiTools.Share.State;

/// <summary>
/// 生成処理の共通状態および操作を提供する抽象基底クラス
/// </summary>
public abstract class GenerationStateBase : IAudioState, IAiSelectorState, IPromptContext
{
    public Guid HistoryId { get; set; } = Guid.NewGuid();
    public abstract AppPage Page { get; }
    public string Url { get; set; } = string.Empty;
    public abstract string? Title { get; }
    public abstract string Content { get; }
    public abstract bool HasContentFetched { get; }
    public virtual string? VideoUrl => null;
    public string? Transcript { get; set; }

    public AiProviderType ProviderType { get; set; }
    public string SelectedModel { get; set; } = string.Empty;
    public Dictionary<TaskType, Guid> AudioCacheIds { get; set; } = [];

    public string? Summary { get; set; }
    public string? CommentAnalysis { get; set; }
    public List<DialogueEntry> PodcastDialogues { get; set; } = [];

    public abstract List<CommentData>? Comments { get; }
    public abstract DateTime? ContentPublishedAt { get; }
    public virtual string? YouTubeChannelName => null;
    public abstract string? Source { get; }
    public abstract PromptContent? PromptContent { get; }

    public virtual void OnProviderChanged(AiProviderType newProvider) { }

    public bool HasResult() =>
        !string.IsNullOrEmpty(Summary) ||
        !string.IsNullOrEmpty(CommentAnalysis) ||
        PodcastDialogues.Count > 0 ||
        AudioCacheIds.Count > 0;

    public bool HasContent(TaskType taskType) => taskType switch
    {
        TaskType.Summary => !string.IsNullOrWhiteSpace(Summary),
        TaskType.CommentAnalysis => !string.IsNullOrWhiteSpace(CommentAnalysis),
        TaskType.Podcast => PodcastDialogues.Count > 0,
        _ => false
    };

    public Guid? GetAudioId(TaskType taskType) =>
        TaskTypeLink.TryGetAudioTaskType(taskType, out var audioTaskType) &&
        AudioCacheIds.TryGetValue(audioTaskType, out var id)
            ? id
            : null;

    // テキスト更新時は紐づく音声キャッシュIDを無効化
    public void SetSummary(string? summary)
    {
        Summary = summary;
        AudioCacheIds.Remove(TaskType.SummaryAudio);
    }

    public void SetCommentAnalysis(string? commentAnalysis)
    {
        CommentAnalysis = commentAnalysis;
        AudioCacheIds.Remove(TaskType.CommentAnalysisAudio);
    }

    public void SetPodcastDialogues(List<DialogueEntry> dialogues)
    {
        PodcastDialogues = dialogues;
        AudioCacheIds.Remove(TaskType.PodcastAudio);
    }

    public string? ValidateForExecution(TaskType taskType)
    {
        if (GenerateNormalizedUrl() is null)
        {
            return "無効なURLです。正しいURLを入力してください。";
        }

        if (taskType.RequiresAiModel() && string.IsNullOrWhiteSpace(SelectedModel))
        {
            return "AIモデルが選択されていません。使用するモデルを選択してください。";
        }

        if (HasContentFetched && taskType is TaskType.CommentAnalysis or TaskType.Podcast)
        {
            if (Comments is null || Comments.Count < CommentValidationExtensions.MinimumRequiredCommentCount)
            {
                return $"コメントが{CommentValidationExtensions.MinimumRequiredCommentCount}件未満のため、この機能は実行できません。";
            }
        }

        return ValidateCustomExecutionSettings();
    }

    public void NormalizeUrl()
    {
        var normalized = GenerateNormalizedUrl();
        if (normalized is not null)
        {
            Url = normalized;
        }
    }

    public virtual void ApplySettings(AppSettings settings) { }

    public void CopySettingsFrom(GenerationStateBase source)
    {
        Url = source.Url;
        ProviderType = source.ProviderType;
        SelectedModel = source.SelectedModel;

        CopyCustomSettingsFrom(source);
    }

    public abstract string? GenerateNormalizedUrl();
    public abstract void SetComments(List<CommentData> comments);

    public AudioArgs GetAudioArgs(TaskType taskType)
    {
        var textTaskType = TaskTypeLink.GetTextTaskType(taskType);

        return textTaskType switch
        {
            TaskType.Summary => CreateAudioArgs(TaskType.Summary, [new TextItem(Speaker.Main, Summary ?? "")]),
            TaskType.CommentAnalysis => CreateAudioArgs(TaskType.CommentAnalysis, [new TextItem(Speaker.Main, CommentAnalysis ?? "")]),
            TaskType.Podcast => CreateAudioArgs(TaskType.Podcast, [.. PodcastDialogues.Select(i => new TextItem(i.Speaker, i.Text))]),
            _ => throw new ArgumentException($"音声生成に対応していないTaskTypeです: {taskType}", nameof(taskType))
        };
    }

    public History MapStateToHistory()
    {
        var history = new History
        {
            Id = HistoryId,
            Title = Title ?? string.Empty,
            Summary = Summary ?? string.Empty,
            CommentAnalysis = CommentAnalysis ?? string.Empty,
            Content = Content,
            Page = Page,
            OriginalUrl = Url,
            ContentPublishedAt = ContentPublishedAt,
            Comments = [.. ConvertToEntities(Comments ?? [], HistoryId)],
            PodcastDialogues = [.. PodcastDialogues.Select(de => new PodcastDialogue { Speaker = de.Speaker, Text = de.Text, OrderIndex = de.OrderIndex, CreatedAt = de.CreatedAt })],
            ModelName = SelectedModel,
            ProviderType = ProviderType,
            Transcript = Transcript
        };

        MapCustomPropertiesToEntity(history);
        return history;
    }

    public void Apply(History history)
    {
        HistoryId = history.Id;
        Summary = history.Summary;
        CommentAnalysis = history.CommentAnalysis;
        Url = history.OriginalUrl;
        AudioCacheIds = history.AudioCaches.ToDictionary(a => a.TaskType, a => a.Id);
        PodcastDialogues = [.. history.PodcastDialogues
            .OrderBy(p => p.OrderIndex)
            .Select(p => new DialogueEntry(p.Speaker, p.Text, p.OrderIndex, p.CreatedAt))];
        SelectedModel = history.ModelName ?? string.Empty;
        ProviderType = history.ProviderType.GetValueOrDefault();
        Transcript = history.Transcript;

        RestoreArchivedContent(history);
    }

    protected virtual string? ValidateCustomExecutionSettings() => null;
    protected virtual void CopyCustomSettingsFrom(GenerationStateBase source) { }
    protected virtual void MapCustomPropertiesToEntity(History history) { }
    protected abstract void RestoreArchivedContent(History history);

    private AudioArgs CreateAudioArgs(TaskType taskType, List<TextItem> items)
    {
        var audioTaskType = TaskTypeLink.GetAudioTaskType(taskType);
        var title = TaskTypeDisplayHelper.GetDisplayInfo(taskType).DisplayName;

        return new AudioArgs
        {
            TextItems = items,
            ProcessName = $"{title}音声生成",
            Id = HistoryId,
            Page = Page,
            TaskType = audioTaskType,
            State = this,
        };
    }

    private static List<Comment> ConvertToEntities(List<CommentData> sourceComments, Guid id)
    {
        var result = new List<Comment>();
        int orderIndex = 0;

        foreach (var data in sourceComments)
        {
            result.Add(new Comment
            {
                Text = data.Text,
                UserType = data.UserType,
                AuthorName = data.AuthorName,
                AuthorTitle = data.AuthorTitle,
                PostedAt = data.PostedAt,
                OrderIndex = orderIndex++,
                HistoryId = id,
                Replies = data.Replies is not null ? ConvertToEntities(data.Replies, id) : [],
                LikeCount = data.LikeCount,
            });
        }

        return result;
    }

    protected static List<CommentData> ConvertEntitiesToCommentData(IEnumerable<Comment> comments)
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
