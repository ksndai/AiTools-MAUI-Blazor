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
            ParseToMultiSpeakerItems(state.SpeechText) :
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
    /// 入力テキストから複数話者データへの解析
    /// </summary>
    public static List<TextItem> ParseToMultiSpeakerItems(string input)
    {
        var result = new List<TextItem>();

        // 行単位の分割処理
        var lines = input.Split(['\n', '\r'], StringSplitOptions.RemoveEmptyEntries);

        // 話者識別のための基準値定義
        string? firstSpeakerName = null;

        foreach (var line in lines)
        {
            // 区切り文字による名前と本文の分離
            var separatorIndex = line.IndexOfAny([':', '：']);
            if (separatorIndex == -1)
            {
                continue;
            }

            var rawName = line[..separatorIndex].Trim();
            var content = line[(separatorIndex + 1)..].Trim();

            if (string.IsNullOrWhiteSpace(rawName))
            {
                continue;
            }

            // 基準となる最初の話者名の設定
            firstSpeakerName ??= rawName;

            // 話者名の一致確認による話者区分の割り当て
            var speaker = (rawName == firstSpeakerName)
                          ? Speaker.Female
                          : Speaker.Male;

            result.Add(new TextItem(speaker, content));
        }

        return result;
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
            AudioCacheIds = history.AudioReferences
                .Where(a => a.IsEnabled)
                .ToDictionary(a => a.TaskType, a => a.AudioCacheId)
        };
    }
}