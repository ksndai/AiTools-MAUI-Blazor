namespace AiTools.Share.Models;

/// <summary>
/// 音声状態の管理用インターフェース
/// </summary>
public interface IAudioState : ITitledState
{
    /// <summary>
    /// タスク種別ごとの音声キャッシュIDの辞書
    /// </summary>
    Dictionary<TaskType, Guid> AudioCacheIds { get; set; }

    /// <summary>
    /// 音声生成用引数データの取得
    /// </summary>
    AudioArgs GetAudioArgs(TaskType taskType);
}

/// <summary>
/// AIモデルおよびプロバイダー選択状態の管理用インターフェース
/// </summary>
public interface IAiSelectorState
{
    /// <summary>
    /// プロバイダー種別
    /// </summary>
    AiProviderType ProviderType { get; set; }

    /// <summary>
    /// 選択中のモデル名
    /// </summary>
    string SelectedModel { get; set; }

    /// <summary>
    /// プロバイダー種別変更時のコールバック
    /// </summary>
    void OnProviderChanged(AiProviderType newProvider) { }
}

/// <summary>
/// テキスト生成AIプロバイダーの共通処理用インターフェース
/// </summary>
public interface IAiProvider
{
    /// <summary>
    /// 生成実行前の事前検証・準備処理（不要なプロバイダーは何もしない）
    /// </summary>
    Task PrepareAsync(TextGenerationRequest request, CancellationToken token) => Task.CompletedTask;

    /// <summary>
    /// テキスト生成の非同期処理
    /// </summary>
    Task<TextGenerationResult> GenerateTextAsync(TextGenerationRequest request, CancellationToken token);
}
