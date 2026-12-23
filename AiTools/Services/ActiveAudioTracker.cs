namespace AiTools.Services;

/// <summary>
/// 現在再生中の音声に関する状態追跡の提供
/// </summary>
public interface IActiveAudioTracker
{
    /// <summary>
    /// 現在再生中のオーディオ識別子
    /// </summary>
    Guid? CurrentAudioId { get; }

    /// <summary>
    /// 現在再生中の詳細なリクエスト情報
    /// </summary>
    AudioPlayRequest? CurrentRequest { get; }

    /// <summary>
    /// 再生中のオーディオ情報の更新
    /// </summary>
    void SetActiveAudio(AudioPlayRequest? request);

    /// <summary>
    /// 指定された識別子が現在再生中かどうかを判定
    /// </summary>
    bool IsPlaying(Guid audioId);
}

/// <summary>
/// 再生中の音声情報の追跡および変更通知を管理するクラス
/// </summary>
public class ActiveAudioTracker : IActiveAudioTracker
{
    /// <summary>
    /// 現在再生中のオーディオ識別子
    /// </summary>
    public Guid? CurrentAudioId => CurrentRequest?.AudioId;

    /// <summary>
    /// 現在再生中の詳細なリクエスト情報
    /// </summary>
    public AudioPlayRequest? CurrentRequest { get; private set; }


    /// <summary>
    /// 再生中のオーディオ情報の更新
    /// </summary>
    public void SetActiveAudio(AudioPlayRequest? request)
    {
        // 識別子の変更確認に伴う状態更新
        if (CurrentRequest?.AudioId != request?.AudioId)
        {
            CurrentRequest = request;
        }
    }

    /// <summary>
    /// 指定された識別子が現在再生中かどうかを判定
    /// </summary>
    public bool IsPlaying(Guid audioId)
    {
        // 識別子の一致確認による再生状態の判定
        return CurrentAudioId == audioId;
    }
}