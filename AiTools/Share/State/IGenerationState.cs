namespace AiTools.Share.State;

/// <summary>
/// 生成処理の共通状態および操作の定義
/// </summary>
public interface IGenerationState : IAudioState, IAiSelectorState, IPromptContext, IPersistableState
{
    /// <summary>
    /// 履歴の一意識別子
    /// </summary>
    Guid HistoryId { get; set; }

    /// <summary>
    /// 対象画面のページ種別
    /// </summary>
    AppPage Page { get; }

    /// <summary>
    /// 対象コンテンツの元URL
    /// </summary>
    string Url { get; set; }

    /// <summary>
    /// タイトル
    /// </summary>
    new string? Title { get; }

    /// <summary>
    /// コンテンツ本文
    /// </summary>
    string Content { get; }

    /// <summary>
    /// コンテンツ情報が取得済みかどうか
    /// </summary>
    bool HasContentFetched { get; }

    /// <summary>
    /// アップロード対象コンテンツ（音声・動画・字幕等）
    /// </summary>
    UploadedContent? ContentToUpload => null;

    /// <summary>
    /// 字幕テキスト
    /// </summary>
    string? Transcript => null;

    /// <summary>
    /// AI要約テキスト
    /// </summary>
    string? Summary { get; set; }

    /// <summary>
    /// コメント分析・考察テキスト
    /// </summary>
    string? CommentAnalysis { get; set; }

    /// <summary>
    /// ポッドキャスト対話リスト
    /// </summary>
    List<DialogueEntry> PodcastDialogues { get; set; }

    /// <summary>
    /// ワークフロー実行前の妥当性検証
    /// </summary>
    string? ValidateForExecution(TaskType taskType)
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

    /// <summary>
    /// URLの正規化を適用
    /// </summary>
    void NormalizeUrl()
    {
        var normalized = GenerateNormalizedUrl();
        if (normalized is not null)
        {
            Url = normalized;
        }
    }

    /// <summary>
    /// 固有の実行前検証処理
    /// </summary>
    string? ValidateCustomExecutionSettings() => null;

    /// <summary>
    /// 正規化URLの生成
    /// </summary>
    string? GenerateNormalizedUrl();

    /// <summary>
    /// アプリ設定からの設定反映
    /// </summary>
    void SetGenerationStateSettings(AppSettings settings)
    {
        SetCustomGenerationSettings(settings);
    }

    /// <summary>
    /// 固有の設定反映
    /// </summary>
    void SetCustomGenerationSettings(AppSettings settings) { }

    /// <summary>
    /// 別の状態から設定をコピー
    /// </summary>
    void CopySettingsFrom(IGenerationState source)
    {
        Url = source.Url;
        ProviderType = source.ProviderType;
        SelectedModel = source.SelectedModel;

        CopyCustomSettingsFrom(source);
    }

    /// <summary>
    /// 固有設定のコピー処理
    /// </summary>
    void CopyCustomSettingsFrom(IGenerationState source) { }

    /// <summary>
    /// コメントデータの更新
    /// </summary>
    void SetComments(List<CommentData> comments);

    /// <summary>
    /// 履歴エンティティへの固有プロパティのマッピング
    /// </summary>
    History MapCustomPropertiesToEntity(History history) => history;

    /// <summary>
    /// 履歴データからの固有コンテンツ復元
    /// </summary>
    void RestoreArchivedContent(History history);

    /// <summary>
    /// データベースへの状態保存
    /// </summary>
    async Task IPersistableState.SaveAsync(IServiceProvider sp)
    {
        await sp.GetRequiredService<IHistoryService>().AddHistoryAsync(this);
    }

    /// <summary>
    /// 音声生成用引数の構築
    /// </summary>
    AudioArgs IAudioState.GetAudioArgs(TaskType taskType) => this.GenerateAudioArgs(taskType);
}