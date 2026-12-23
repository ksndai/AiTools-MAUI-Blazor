namespace AiTools.Share.Models;

/// <summary>
/// 履歴エンティティと転送用DTOの相互変換拡張メソッド
/// </summary>
public static class HistoryMappingExtensions
{
    /// <summary>
    /// エンティティからエクスポート用DTOへ変換
    /// </summary>
    public static HistoryExportDto ToExportDto(this History s)
    {
        var dto = new HistoryExportDto();
        CopyScalarProperties(s, dto);

        dto.Comments = s.Comments.ToExportDtoList(null);
        dto.AudioFiles = [.. s.AudioReferences.Select(a => a.ToExportDto())];

        dto.PodcastDialogues = [.. s.PodcastDialogues
            .OrderBy(p => p.OrderIndex)
            .Select(p => new PodcastDialogueExportDto
            {
                Speaker = p.Speaker,
                Text = p.Text,
                OrderIndex = p.OrderIndex,
                CreatedAt = p.CreatedAt
            })];

        dto.LlmExecutionLogs = [.. s.LlmExecutionLogs.Select(l => new LlmExecutionLogExportDto
        {
            TaskType = l.TaskType,
            ProviderType = l.ProviderType,
            ModelName = l.ModelName,
            SystemPrompt = l.SystemPrompt,
            UserPrompt = l.UserPrompt,
            OutputText = l.OutputText,
            Thought = l.Thought,
            AttemptNumber = l.AttemptNumber,
            MaxAttempts = l.MaxAttempts,
            ElapsedMilliseconds = l.ElapsedMilliseconds,
            ExecutedAt = l.ExecutedAt,
            IsSuccess = l.IsSuccess,
            ErrorMessage = l.ErrorMessage,
            RawRequestJson = l.RawRequestJson,
            RawResponseJson = l.RawResponseJson
        })];

        return dto;
    }

    /// <summary>
    /// コメントリストの階層構造を保持したDTO変換
    /// </summary>
    private static List<CommentExportDto> ToExportDtoList(this IEnumerable<Comment> allComments, int? parentId)
    {
        return [.. allComments
            .Where(c => c.ParentId == parentId)
            .OrderBy(c => c.OrderIndex)
            .Select(c => new CommentExportDto
            {
                Text = c.Text,
                UserType = c.UserType,
                AuthorName = c.AuthorName,
                AuthorTitle = c.AuthorTitle,
                PostedAt = c.PostedAt,
                LikeCount = c.LikeCount,
                Replies = allComments.ToExportDtoList(c.Id)
            })];
    }

    /// <summary>
    /// 音声参照情報のDTO変換
    /// </summary>
    private static AudioFileExportDto ToExportDto(this AudioReference a)
    {
        long fileSize = 0;
        var filePath = AudioPathHelper.FindOpusPath(a.AudioCacheId);
        if (filePath is not null && File.Exists(filePath))
        {
            fileSize = new FileInfo(filePath).Length;
        }

        return new()
        {
            TaskType = a.TaskType,
            IsEnabled = a.IsEnabled,
            AudioCacheId = a.AudioCacheId,
            CreatedAt = a.AudioCache?.CreatedAt ?? DateTime.Now,
            Duration = a.AudioCache?.Duration ?? TimeSpan.Zero,
            FileSize = fileSize
        };
    }

    /// <summary>
    /// エクスポート用DTOからデータベースエンティティへ復元
    /// </summary>
    public static History ToEntity(this HistoryExportDto dto, HashSet<Guid> existingAudioIds, Dictionary<Guid, AudioCache> newAudioEntries)
    {
        var s = new History();
        CopyScalarProperties(dto, s);

        int orderIndex = 0;
        List<Comment> MapComments(List<CommentExportDto> dtos, Comment? parent = null)
        {
            var list = new List<Comment>();
            foreach (var cDto in dtos)
            {
                var comment = new Comment
                {
                    Text = cDto.Text,
                    UserType = cDto.UserType,
                    AuthorName = cDto.AuthorName,
                    AuthorTitle = cDto.AuthorTitle,
                    PostedAt = cDto.PostedAt,
                    LikeCount = cDto.LikeCount,
                    OrderIndex = orderIndex++,
                    HistoryId = dto.Id,
                    Parent = parent
                };
                comment.Replies = MapComments(cDto.Replies, comment);
                list.Add(comment);
            }
            return list;
        }

        s.Comments = MapComments(dto.Comments);
        s.AudioReferences = [.. dto.AudioFiles.Select(a => a.ToEntity(dto.Id, existingAudioIds, newAudioEntries))];

        s.PodcastDialogues = [.. dto.PodcastDialogues
            .OrderBy(p => p.OrderIndex)
            .Select((p, index) => new PodcastDialogue
            {
                Speaker = p.Speaker,
                Text = p.Text,
                OrderIndex = p.OrderIndex != 0 ? p.OrderIndex : index,
                CreatedAt = p.CreatedAt,
                HistoryId = dto.Id
            })];

        s.LlmExecutionLogs = [.. dto.LlmExecutionLogs.Select(l => new LlmExecutionLog
        {
            HistoryId = dto.Id,
            TaskType = l.TaskType,
            ProviderType = l.ProviderType,
            ModelName = l.ModelName,
            SystemPrompt = l.SystemPrompt,
            UserPrompt = l.UserPrompt,
            OutputText = l.OutputText,
            Thought = l.Thought,
            AttemptNumber = l.AttemptNumber,
            MaxAttempts = l.MaxAttempts,
            ElapsedMilliseconds = l.ElapsedMilliseconds,
            ExecutedAt = l.ExecutedAt,
            IsSuccess = l.IsSuccess,
            ErrorMessage = l.ErrorMessage,
            RawRequestJson = l.RawRequestJson,
            RawResponseJson = l.RawResponseJson
        })];

        return s;
    }

    /// <summary>
    /// 音声ファイルDTOからエンティティへ復元
    /// </summary>
    private static AudioReference ToEntity(this AudioFileExportDto dto, Guid id, HashSet<Guid> existingAudioIds, Dictionary<Guid, AudioCache> newAudioEntries)
    {
        var afr = new AudioReference
        {
            HistoryId = id,
            TaskType = dto.TaskType,
            IsEnabled = dto.IsEnabled,
            AudioCacheId = dto.AudioCacheId
        };

        if (existingAudioIds.Contains(dto.AudioCacheId))
        {
            return afr;
        }

        if (newAudioEntries.TryGetValue(dto.AudioCacheId, out var existingNewEntry))
        {
            afr.AudioCache = existingNewEntry;
        }
        else
        {
            var newEntry = new AudioCache
            {
                Id = dto.AudioCacheId,
                CreatedAt = dto.CreatedAt,
                Duration = dto.Duration
            };
            afr.AudioCache = newEntry;
            newAudioEntries[dto.AudioCacheId] = newEntry;
        }
        return afr;
    }

    /// <summary>
    /// スカラー型（値型・文字列）プロパティを名前一致で一括コピー
    /// </summary>
    private static void CopyScalarProperties<TSource, TTarget>(TSource source, TTarget target)
    {
        var targetProps = typeof(TTarget).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanWrite && (p.PropertyType.IsValueType || p.PropertyType == typeof(string)));

        foreach (var targetProp in targetProps)
        {
            var sourceProp = typeof(TSource).GetProperty(targetProp.Name);
            if (sourceProp is not null && sourceProp.CanRead && targetProp.PropertyType.IsAssignableFrom(sourceProp.PropertyType))
            {
                targetProp.SetValue(target, sourceProp.GetValue(source));
            }
        }
    }
}

/// <summary>
/// 履歴データ全体を包含する転送用DTO
/// </summary>
public class HistoryBundleDto
{
    public List<HistoryExportDto> Histories { get; set; } = [];
}

/// <summary>
/// 履歴エクスポート用DTO
/// </summary>
public class HistoryExportDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string CommentAnalysis { get; set; } = string.Empty;
    public AppPage Page { get; set; }
    public string OriginalUrl { get; set; } = string.Empty;
    public DateTime? ContentPublishedAt { get; set; }
    public string? YouTubeChannelName { get; set; }
    public YouTubeInputMethod? YouTubeInputMethod { get; set; }
    public YouTubeCommentOrderType? YouTubeCommentOrder { get; set; }
    public YahooCommentOrderType? YahooCommentOrder { get; set; }
    public GeminiTranscriptionMode? GeminiTranscriptionMode { get; set; }
    public string? Transcript { get; set; }
    public string? ModelName { get; set; }
    public AiProviderType? ProviderType { get; set; }
    public DateTime CreatedAt { get; set; }

    public List<CommentExportDto> Comments { get; set; } = [];
    public List<PodcastDialogueExportDto> PodcastDialogues { get; set; } = [];
    public List<LlmExecutionLogExportDto> LlmExecutionLogs { get; set; } = [];
    public List<AudioFileExportDto> AudioFiles { get; set; } = [];
}

/// <summary>
/// コメント転送用DTO
/// </summary>
public class CommentExportDto
{
    public string Text { get; set; } = "";
    public CommentUserType UserType { get; set; }
    public string? AuthorName { get; set; }
    public string? AuthorTitle { get; set; }
    public DateTime? PostedAt { get; set; }
    public int LikeCount { get; set; }
    public List<CommentExportDto> Replies { get; set; } = [];
}

/// <summary>
/// ポッドキャスト対話転送用DTO
/// </summary>
public class PodcastDialogueExportDto
{
    public Speaker Speaker { get; set; }
    public string Text { get; set; } = string.Empty;
    public int OrderIndex { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// LLM実行ログ転送用DTO
/// </summary>
public class LlmExecutionLogExportDto
{
    public TaskType TaskType { get; set; }
    public AiProviderType? ProviderType { get; set; }
    public string? ModelName { get; set; }
    public string? SystemPrompt { get; set; }
    public string UserPrompt { get; set; } = string.Empty;
    public string OutputText { get; set; } = string.Empty;
    public string? Thought { get; set; }
    public int? AttemptNumber { get; set; }
    public int? MaxAttempts { get; set; }
    public long? ElapsedMilliseconds { get; set; }
    public DateTime ExecutedAt { get; set; }
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public string? RawRequestJson { get; set; }
    public string? RawResponseJson { get; set; }
}

/// <summary>
/// 音声メタデータ転送用DTO
/// </summary>
public class AudioFileExportDto
{
    public TaskType TaskType { get; set; }
    public bool IsEnabled { get; set; }
    public Guid AudioCacheId { get; set; }
    public DateTime CreatedAt { get; set; }
    public long FileSize { get; set; }
    public TimeSpan Duration { get; set; }
}