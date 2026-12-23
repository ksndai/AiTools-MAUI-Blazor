namespace AiTools.Share.Models;

/// <summary>
/// プロンプト生成用コンテキスト情報の提供用インターフェース
/// </summary>
public interface IPromptContext : ITitledState
{
    /// <summary>
    /// メインコンテンツ
    /// </summary>
    PromptContent? PromptContent { get; }

    /// <summary>
    /// コンテンツ公開日時
    /// </summary>
    DateTime? ContentPublishedAt => null;

    /// <summary>
    /// コメントリスト
    /// </summary>
    List<CommentData>? Comments { get; }

    /// <summary>
    /// ユーチューブチャンネル名
    /// </summary>
    string? YouTubeChannelName => null;

    /// <summary>
    /// ソース情報
    /// </summary>
    string? Source => null;
}

/// <summary>
/// 音声状態の管理および永続化用インターフェース
/// </summary>
public interface IAudioState : IPersistableState, ITitledState, IAudioCacheHolder
{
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
/// フィード項目の基本定義用インターフェース
/// </summary>
public interface IFeedItem
{
    /// <summary>
    /// URL情報
    /// </summary>
    string Url { get; }
}

/// <summary>
/// 仮想化アイテムの基本定義用インターフェース
/// </summary>
public interface IVirtualItem
{
    /// <summary>
    /// 識別子
    /// </summary>
    Guid Id { get; }
}

/// <summary>
/// AIモデル情報の管理・取得・フィルタリング用シングルトンサービスインターフェース
/// </summary>
public interface IAiModelService
{
    /// <summary>
    /// 設定中のモデルIDの取得
    /// </summary>
    string GetModelId();

    /// <summary>
    /// 指定モデルの利用可能性の確認
    /// </summary>
    bool IsModelAvailable(string? modelName);
}

/// <summary>
/// テキスト生成AIプロバイダーの共通処理用インターフェース
/// </summary>
public interface IAiProvider
{
    /// <summary>
    /// テキスト生成の非同期処理
    /// </summary>
    Task<TextGenerationResult> GenerateTextAsync(TextGenerationRequest request, CancellationToken token);
}

/// <summary>
/// ワークフロー引数用の基本インターフェース
/// </summary>
public interface IWorkflowArgs
{
    /// <summary>
    /// ワークフロー識別キー
    /// </summary>
    WorkflowKey Key { get; }

    /// <summary>
    /// 初期状態オブジェクトの取得
    /// </summary>
    object? GetInitialState() => null;
}

/// <summary>
/// 状態を保持するワークフロー引数用インターフェース
/// </summary>
public interface IStatefulArgs<out TState> : IWorkflowArgs
{
    /// <summary>
    /// 状態オブジェクト
    /// </summary>
    TState State { get; }

    /// <summary>
    /// 初期状態オブジェクトの取得
    /// </summary>
    object? IWorkflowArgs.GetInitialState() => State;
}