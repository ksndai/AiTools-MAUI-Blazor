namespace AiTools.Services;

/// <summary>
/// オーディオ再生機能のインターフェース
/// </summary>
public interface IAudioPlaybackService
{
    /// <summary>
    /// プレイヤーの初期化
    /// </summary>
    Task InitializePlayerAsync();

    /// <summary>
    /// 現在の再生状態
    /// </summary>
    PlayerState CurrentState { get; }

    /// <summary>
    /// 現在の再生位置
    /// </summary>
    double CurrentPosition { get; }

    /// <summary>
    /// トラックの総再生時間
    /// </summary>
    double Duration { get; }

    /// <summary>
    /// 現在の再生速度
    /// </summary>
    double CurrentPlaybackRate { get; }

    /// <summary>
    /// 現在再生中の詳細なリクエスト情報
    /// </summary>
    AudioPlayRequest? CurrentRequest { get; }

    /// <summary>
    /// 現在再生中のオーディオ識別子
    /// </summary>
    Guid? CurrentAudioId { get; }

    /// <summary>
    /// 状態変更時のイベント
    /// </summary>
    event Func<Task>? OnStateChanged;

    /// <summary>
    /// 再生位置変更時のイベント
    /// </summary>
    event Func<Task>? OnPositionChanged;

    /// <summary>
    /// 指定ファイルの再生開始
    /// </summary>
    Task PlayAsync(AudioPlayRequest request);

    /// <summary>
    /// 再生の一時停止
    /// </summary>
    Task PauseAsync();

    /// <summary>
    /// 再生の再開
    /// </summary>
    Task ResumeAsync();

    /// <summary>
    /// 再生の停止とリソース解放
    /// </summary>
    Task StopAsync();

    /// <summary>
    /// 指定IDに関連する再生中音声の停止処理
    /// </summary>
    Task StopIfActiveAsync(Guid id);

    /// <summary>
    /// 再生位置の移動
    /// </summary>
    Task SeekAsync(double position);

    /// <summary>
    /// 再生速度の設定
    /// </summary>
    Task SetPlaybackRateAsync(double rate);

    /// <summary>
    /// 再生位置の先頭戻し
    /// </summary>
    Task PreviousAsync();
}

/// <summary>
/// プレーヤーの再生状態
/// </summary>
public enum PlayerState
{
    /// <summary>停止中または未初期化</summary>
    Idle,
    /// <summary>読み込み中</summary>
    Loading,
    /// <summary>再生中</summary>
    Playing,
    /// <summary>一時停止中</summary>
    Paused
}
