namespace AiTools.Core.Share;
/// <summary>
/// 音声合成プロバイダー情報の管理クラス
/// </summary>
public static class SupportedTtsProviders
{
    /// <summary>
    /// 利用可能なすべての音声合成プロバイダーのコレクション
    /// </summary>
    public static readonly IReadOnlyList<ProviderInfo> All = new List<ProviderInfo>
    {
        new(TtsProviderType.Gemini, "Gemini TTS"),
        new(TtsProviderType.GoogleCloud, "Google Cloud TTS"),
    }.AsReadOnly();

    /// <summary>
    /// プロバイダー種別に応じた表示名の取得
    /// </summary>
    public static string GetDisplayName(TtsProviderType type)
    {
        // 該当プロバイダー要素の抽出
        return All.First(x => x.Type == type).DisplayName;
    }

    /// <summary>
    /// プロバイダーの識別情報および表示名の定義情報
    /// </summary>
    public record ProviderInfo(TtsProviderType Type, string DisplayName);
}

/// <summary>
/// 音声合成プロバイダーの種別定義
/// </summary>
public enum TtsProviderType
{
    /// <summary>
    /// Geminiによる音声合成
    /// </summary>
    Gemini,

    /// <summary>
    /// Google Cloudによる音声合成
    /// </summary>
    GoogleCloud,
}

/// <summary>
/// 音声再生プレイヤー選択肢の管理クラス
/// </summary>
public static class SupportedAudioPlayers
{
    /// <summary>
    /// 利用可能なすべてのプレイヤー設定のコレクション
    /// </summary>
    public static readonly IReadOnlyList<ProviderInfo> All = new List<ProviderInfo>
    {
        new(AudioPlayerType.Internal, "内部プレイヤー"),
        new(AudioPlayerType.External, "外部プレイヤー"),
    }.AsReadOnly();

    /// <summary>
    /// プレイヤーの識別情報および表示名の定義情報
    /// </summary>
    public record ProviderInfo(AudioPlayerType Type, string DisplayName);
}

/// <summary>
/// 音声再生プレイヤーの種別定義
/// </summary>
public enum AudioPlayerType
{
    /// <summary>
    /// アプリケーション内蔵のプレイヤー環境
    /// </summary>
    Internal,

    /// <summary>
    /// 外部アプリケーションの連携環境
    /// </summary>
    External
}