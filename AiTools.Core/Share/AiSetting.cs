namespace AiTools.Core.Share;

/// <summary>
/// AIプロバイダーの種類
/// </summary>
public enum AiProviderType
{
    Gemini,
    OpenRouter
}

/// <summary>
/// AIの思考レベル
/// </summary>
public enum AiThinkingLevel
{
    None,
    Minimal,
    Low,
    Medium,
    High
}

/// <summary>
/// Gemini音声文字起こしのモード
/// </summary>
public enum GeminiTranscriptionMode
{
    Smart,
    Verbatim
}

/// <summary>
/// 思考レベル選択肢の管理クラス
/// </summary>
public static class SupportedThinkingLevels
{
    /// <summary>
    /// 利用可能なすべての思考レベルのコレクション
    /// </summary>
    public static readonly IReadOnlyList<ThinkingLevelInfo> All = new List<ThinkingLevelInfo>
    {
        new(AiThinkingLevel.None, "デフォルト", null),
        new(AiThinkingLevel.Minimal, "Minimal (最小限)", "minimal"),
        new(AiThinkingLevel.Low, "Low (低)", "low"),
        new(AiThinkingLevel.Medium, "Medium (中)", "medium"),
        new(AiThinkingLevel.High, "High (高)", "high")
    }.AsReadOnly();

    /// <summary>
    /// 思考レベル種別に応じた表示名の取得
    /// </summary>
    public static string GetDisplayName(AiThinkingLevel level)
    {
        return All.First(x => x.Type == level).DisplayName;
    }

    /// <summary>
    /// APIに送信する文字列値の取得
    /// </summary>
    public static string? ToApiString(this AiThinkingLevel level)
    {
        return All.First(x => x.Type == level).ApiValue;
    }

    /// <summary>
    /// 思考レベルの識別情報、表示名、API用文字列値の定義
    /// </summary>
    public record ThinkingLevelInfo(AiThinkingLevel Type, string DisplayName, string? ApiValue) : ISelectableOption<AiThinkingLevel>;
}

/// <summary>
/// Gemini音声文字起こしモード選択肢の管理クラス
/// </summary>
public static class SupportedGeminiTranscriptionModes
{
    /// <summary>
    /// 利用可能なすべての文字起こしモードのコレクション
    /// </summary>
    public static readonly IReadOnlyList<TranscriptionModeInfo> All = new List<TranscriptionModeInfo>
    {
        new(GeminiTranscriptionMode.Smart, "Smart (整形・フィラー除去)"),
        new(GeminiTranscriptionMode.Verbatim, "Verbatim (逐語・話者分離)")
    }.AsReadOnly();

    /// <summary>
    /// 文字起こしモードの識別情報と表示名の定義
    /// </summary>
    public record TranscriptionModeInfo(GeminiTranscriptionMode Type, string DisplayName) : ISelectableOption<GeminiTranscriptionMode>;
}

/// <summary>
/// AIプロバイダーに関する情報の管理と提供
/// </summary>
public static class SupportedProviders
{
    /// <summary>
    /// 外部AI連携時の表示名
    /// </summary>
    public const string ExternalDisplayName = "外部AI";

    /// <summary>
    /// サポート対象となるすべてのAIプロバイダー情報のリスト
    /// </summary>
    public static readonly IReadOnlyList<AiProviderInfo> All = new List<AiProviderInfo>
    {
        new(AiProviderType.Gemini, nameof(AiProviderType.Gemini)),
        new(AiProviderType.OpenRouter, nameof(AiProviderType.OpenRouter))
    }.AsReadOnly();

    /// <summary>
    /// 指定されたプロバイダー種別に対応する表示名の取得
    /// </summary>
    public static string GetDisplayName(AiProviderType type)
    {
        // 該当するプロバイダー情報の特定と表示名の返却
        return All.First(x => x.Type == type).DisplayName;
    }

    /// <summary>
    /// 指定されたプロバイダー種別に対応する表示名の取得
    /// </summary>
    public static string GetDisplayName(AiProviderType? type)
    {
        return type.HasValue ? GetDisplayName(type.Value) : ExternalDisplayName;
    }

    /// <summary>
    /// AIプロバイダーの識別子と表示名を保持するデータ構造
    /// </summary>
    public record AiProviderInfo(AiProviderType Type, string DisplayName);
}

/// <summary>
/// AIモデルの表示ラベルの管理
/// </summary>
public static class AiModelLabels
{
    /// <summary>
    /// テキスト生成モデルの表示ラベル
    /// </summary>
    public const string TextModel = "テキスト生成モデル";

    /// <summary>
    /// 音声合成(TTS)モデルの表示ラベル
    /// </summary>
    public const string TtsModel = "音声合成モデル";

    /// <summary>
    /// 音声文字起こし(STT)モデルの表示ラベル
    /// </summary>
    public const string SttModel = "音声文字起こしモデル";
}