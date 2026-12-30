namespace AiTools.Share.State.Extensions;

/// <summary>
/// テキスト読み上げ画面の状態管理に関する拡張機能の提供
/// </summary>
public static class SpeechPageStateExtensions
{
    /// <summary>
    /// 音声キャッシュ用識別子の取得
    /// </summary>
    public static Guid? GetAudioId(this SpeechPageState state)
    {
        return state.AudioCacheIds.TryGetValue(TaskType.SpeechAudio, out var audioId) ? audioId : null;
    }

    /// <summary>
    /// 音声一覧表示用名称の取得
    /// </summary>
    public static string GetDisplayName(this SpeechPageState state)
    {
        return AudioPathHelper.GetDisplayName(TaskType.SpeechAudio, state.Title);
    }

    /// <summary>
    /// 読み上げ用テキスト項目一覧の構築
    /// </summary>
    public static List<TextItem> GetTextItems(this SpeechPageState state)
    {
        return state.IsMultiSpeaker ?
            MultiSpeakerTextParser.Parse(state.SpeechText) :
            [new(Speaker.Main, state.SpeechText)];
    }

    /// <summary>
    /// 音声生成用パラメータの構築
    /// </summary>
    public static AudioArgs GetSpeechPageTtsArgs(this SpeechPageState state)
    {
        return new()
        {
            TextItems = state.GetTextItems(),
            ProcessName = "テキスト読み上げ音声生成",
            Id = state.Id,
            Page = AppPage.Speech,
            TaskType = TaskType.SpeechAudio,
            State = state,
        };
    }

    /// <summary>
    /// SpeechPageStateから履歴エンティティへの変換
    /// </summary>
    public static History MapStateToHistory(this SpeechPageState state)
    {
        return new History
        {
            Id = state.Id,
            Title = state.Title,
            Content = state.SpeechText,
            Page = AppPage.Speech
        };
    }

    /// <summary>
    /// 履歴エンティティからSpeechPageStateへの復元
    /// </summary>
    public static SpeechPageState CreateFromHistory(History history)
    {
        return new SpeechPageState
        {
            Id = history.Id,
            SpeechText = history.Content,
            AudioCacheIds = history.AudioCaches
                .ToDictionary(a => a.TaskType, a => a.Id)
        };
    }
}