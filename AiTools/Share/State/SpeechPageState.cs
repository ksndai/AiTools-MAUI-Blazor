namespace AiTools.Share.State;

/// <summary>
/// テキスト読み上げ画面における状態管理および保持データの格納クラス
/// </summary>
public class SpeechPageState : IAudioState, IPersistableState
{
    /// <summary>
    /// 識別子
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// 読み上げ対象テキストに応じた動的タイトルの取得
    /// </summary>
    public string Title => string.IsNullOrWhiteSpace(SpeechText) ?
        "テキスト読み上げ" : DisplayTextHelper.GetDisplayShortText(SpeechText, 60);

    /// <summary>
    /// 読み上げ対象のテキストデータ
    /// </summary>
    public string SpeechText { get; set; } = string.Empty;

    /// <summary>
    /// 生成済み音声データのキャッシュ識別情報
    /// </summary>
    public Dictionary<TaskType, Guid> AudioCacheIds { get; set; } = [];

    /// <summary>
    /// 複数話者割り当て機能の有効状態
    /// </summary>
    public bool IsMultiSpeaker { get; set; }

    /// <summary>
    /// テキスト読み上げ音声用パラメータの構築
    /// </summary>
    AudioArgs IAudioState.GetAudioArgs(TaskType taskType) => this.GetSpeechPageTtsArgs();

    /// <summary>
    /// 読み上げ状態の永続化処理
    /// </summary>
    async Task IPersistableState.SaveAsync(IServiceProvider sp) =>
        await sp.GetRequiredService<IHistoryService>().AddSpeechHistoryAsync(this);
}