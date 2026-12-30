namespace AiTools.Core.Share.Models;

public interface IRetryableRequest
{
    string? ProcessName { get; }
    Func<string, Task>? ReportProgressAction { get; }
}

/// <summary>
/// テキスト生成リクエスト情報の保持
/// </summary>
public record TextGenerationRequest : IRetryableRequest
{
    /// <summary>
    /// ワークフロー識別用の複合キー
    /// </summary>
    public WorkflowKey? Key { get; init; }

    /// <summary>
    /// 生成AI用会話履歴の取得または設定
    /// </summary>
    public List<ChatTurn> ChatHistory { get; init; } = [];

    /// <summary>
    /// システムプロンプトの取得または設定
    /// </summary>
    public string SystemPrompt { get; init; } = string.Empty;

    public string? VideoUrl { get; init; }

    /// <summary>
    /// 出力形式定義用スキーマの取得または設定
    /// </summary>
    public Schema? Schema { get; init; } = null;

    /// <summary>
    /// 進捗状況報告用アクションの取得または設定
    /// </summary>
    public Func<string, Task>? ReportProgressAction { get; set; }

    /// <summary>
    /// 実行中処理の名称の取得または設定
    /// </summary>
    public string ProcessName { get; init; } = "テキスト生成";

    /// <summary>
    /// 指定モデル名の取得または設定
    /// </summary>
    public string ModelName { get; init; } = string.Empty;

    /// <summary>
    /// 指定AIプロバイダー種別の取得または設定
    /// </summary>
    public AiProviderType ProviderType { get; init; }

    /// <summary>
    /// 思考レベル
    /// </summary>
    public AiThinkingLevel? ThinkingLevel { get; init; }
}

/// <summary>
/// 音声テキスト化リクエスト情報の保持
/// </summary>
public record SttGenerationRequest : IRetryableRequest
{
    /// <summary>
    /// 指定モデル名の取得または設定
    /// </summary>
    public string ModelName { get; init; } = string.Empty;

    /// <summary>
    /// 文字起こしモードの取得または設定
    /// </summary>
    public GeminiTranscriptionMode TranscriptionMode { get; init; } = GeminiTranscriptionMode.Smart;

    /// <summary>
    /// 音声ファイルパスの取得または設定
    /// </summary>
    public string FilePath { get; init; } = string.Empty;

    /// <summary>
    /// MIMEタイプの取得または設定
    /// </summary>
    public string MimeType { get; init; } = string.Empty;

    /// <summary>
    /// 進捗状況報告用非同期コールバックの取得または設定
    /// </summary>
    public Func<string, Task>? ReportProgressAction { get; set; }

    /// <summary>
    /// 実行中処理の名称の取得または設定
    /// </summary>
    public string ProcessName { get; init; } = "文字起こし";
}

/// <summary>
/// 音声生成リクエスト情報の保持
/// </summary>
public record TtsGenerationRequest : IRetryableRequest
{
    /// <summary>
    /// 生成対象テキスト要素リストの取得または設定
    /// </summary>
    public List<TextItem> TextItems { get; set; } = [];

    /// <summary>
    /// 話者ボイス対応マップの取得または設定
    /// </summary>
    public Dictionary<Speaker, string> SpeakerVoiceMap { get; set; } = [];

    /// <summary>
    /// 進捗状況報告用非同期コールバックの取得または設定
    /// </summary>
    public Func<string, Task>? ReportProgressAction { get; set; }

    /// <summary>
    /// 実行中処理の名称の取得または設定
    /// </summary>
    public string ProcessName { get; init; } = "音声生成";

    /// <summary>
    /// 最終的な出力先ファイルパス
    /// </summary>
    public string DestinationFilePath { get; init; } = string.Empty;

    /// <summary>
    /// 指定モデル名の取得または設定
    /// </summary>
    public string? ModelName { get; set; }

    /// <summary>
    /// 指定AIプロバイダー種別の取得または設定
    /// </summary>
    public TtsProviderType? ProviderType { get; set; }
}
