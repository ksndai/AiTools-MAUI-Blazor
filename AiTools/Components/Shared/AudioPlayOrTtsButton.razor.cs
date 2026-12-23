namespace AiTools.Components.Shared;

/// <summary>
/// 音声再生と音声合成のボタン制御コンポーネント
/// </summary>
public partial class AudioPlayOrTtsButton
{
    /// <summary>
    /// 音声ファイルのキャッシュ識別子
    /// </summary>
    [Parameter] public Guid? AudioId { get; set; }

    /// <summary>
    /// 音声合成処理の引数情報
    /// </summary>
    [Parameter] public AudioArgs? TtsArgs { get; set; }

    /// <summary>
    /// 所属先のアプリケーション画面
    /// </summary>
    [Parameter] public AppPage? Page { get; set; }

    /// <summary>
    /// 履歴データの識別子
    /// </summary>
    [Parameter] public Guid? Id { get; set; }

    /// <summary>
    /// 処理対象のタスク種別
    /// </summary>
    [Parameter] public TaskType? TaskType { get; set; }

    /// <summary>
    /// ボタンの活性状態
    /// </summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>
    /// カスタムスタイル定義
    /// </summary>
    [Parameter] public string Style { get; set; } = "";

    /// <summary>
    /// カスタムスタイルクラス
    /// </summary>
    [Parameter] public string Class { get; set; } = "";

    /// <summary>
    /// 音声再生要求オブジェクトの生成
    /// </summary>
    private AudioPlayRequest? GetAudioPlayRequest()
    {
        // 識別子の有無確認
        if (AudioId is null)
        {
            return null;
        }

        // 表示名の決定処理
        string displayName = string.IsNullOrWhiteSpace(TtsArgs?.State?.Title)
            ? DefaultAudio.Title
            : AudioPathHelper.GetDisplayName(TtsArgs.TaskType, TtsArgs.State.Title);

        // 再生要求オブジェクトの返却
        return new AudioPlayRequest(
            AudioId.Value,
            displayName,
            Page,
            Id,
            TaskType);
    }
}