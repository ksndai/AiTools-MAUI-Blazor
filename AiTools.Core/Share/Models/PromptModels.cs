namespace AiTools.Core.Share.Models;

/// <summary>
/// プロンプトのメインコンテンツ
/// </summary>
public record PromptContent(
    string? Content,
    string? ContentName);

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
