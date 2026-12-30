namespace AiTools.Core.Share;

/// <summary>
/// 選択可能なオプションを表すインターフェース
/// </summary>
public interface ISelectableOption<T>
{
    /// <summary>
    /// オプションの種別
    /// </summary>
    T Type { get; }

    /// <summary>
    /// 画面表示用の名称
    /// </summary>
    string DisplayName { get; }
}

/// <summary>
/// 選択可能なオプションの共通データ構造
/// </summary>
public record SelectableOption<T>(T Type, string DisplayName) : ISelectableOption<T>;

/// <summary>
/// YouTube入力方法の管理と提供
/// </summary>
public static class YouTubeInputMethods
{
    /// <summary>
    /// サポート対象となるすべての入力方法情報のリスト
    /// </summary>
    public static readonly IReadOnlyList<SelectableOption<YouTubeInputMethod>> All = new List<SelectableOption<YouTubeInputMethod>>
    {
        new(YouTubeInputMethod.Subtitle, "字幕"),
        new(YouTubeInputMethod.AudioAndStt, "音声を文字起こし"),
        new(YouTubeInputMethod.GeminiApi, "動画全体")
    }.AsReadOnly();

    /// <summary>
    /// 指定された入力方法種別に対応する表示名の取得
    /// </summary>
    public static string GetDisplayName(YouTubeInputMethod type) =>
        All.First(x => x.Type == type).DisplayName;
}

/// <summary>
/// YouTube入力方法の種類
/// </summary>
public enum YouTubeInputMethod
{
    /// <summary>
    /// 動画全体の処理
    /// </summary>
    GeminiApi,

    /// <summary>
    /// 字幕データの処理
    /// </summary>
    Subtitle,

    /// <summary>
    /// 音声および文字起こしの処理
    /// </summary>
    AudioAndStt
}

/// <summary>
/// YouTube入力方法の拡張メソッド
/// </summary>
public static class YouTubeInputMethodExtensions
{
    /// <summary>
    /// 指定された入力方法が Gemini 限定かどうかを判定
    /// </summary>
    public static bool IsGeminiExclusive(this YouTubeInputMethod method) =>
        method == YouTubeInputMethod.GeminiApi;
}

/// <summary>
/// Yahooニュースのコメント並び順の管理と提供
/// </summary>
public static class YahooNewsSortOrders
{
    /// <summary>
    /// サポート対象となるすべての並び順情報のリスト
    /// </summary>
    public static readonly IReadOnlyList<SelectableOption<YahooCommentOrderType>> All = new List<SelectableOption<YahooCommentOrderType>>
    {
        new(YahooCommentOrderType.Recommended, "おすすめ順"),
        new(YahooCommentOrderType.Newer, "新着順"),
    }.AsReadOnly();
}

/// <summary>
/// Yahooニュースのコメント並び順の種類
/// </summary>
public enum YahooCommentOrderType
{
    /// <summary>
    /// おすすめ順の表示
    /// </summary>
    Recommended,

    /// <summary>
    /// 新着順の表示
    /// </summary>
    Newer,
}

/// <summary>
/// YouTubeのコメント並び順の管理と提供
/// </summary>
public static class YouTubeCommentSortOrders
{
    /// <summary>
    /// サポート対象となるすべての並び順情報のリスト
    /// </summary>
    public static readonly IReadOnlyList<SelectableOption<YouTubeCommentOrderType>> All = new List<SelectableOption<YouTubeCommentOrderType>>
    {
        new(YouTubeCommentOrderType.Relevance, "関連度順"),
        new(YouTubeCommentOrderType.Time, "新着順"),
    }.AsReadOnly();
}

/// <summary>
/// YouTubeのコメント並び順の種類
/// </summary>
public enum YouTubeCommentOrderType
{
    /// <summary>
    /// 関連度順の表示
    /// </summary>
    Relevance,

    /// <summary>
    /// 新着順の表示
    /// </summary>
    Time,
}

/// <summary>
/// コメント投稿者の属性種別
/// </summary>
public enum CommentUserType
{
    /// <summary>
    /// 一般ユーザー
    /// </summary>
    Normal = 0,

    /// <summary>
    /// 専門家
    /// </summary>
    Expert = 1,

    /// <summary>
    /// 動画投稿者（チャンネル主）
    /// </summary>
    Author = 2
}

/// <summary>
/// 履歴保持期間の管理と提供
/// </summary>
public static class HistoryRetentionPeriods
{
    /// <summary>
    /// サポート対象となるすべての履歴保持期間情報のリスト
    /// </summary>
    public static readonly IReadOnlyList<SelectableOption<HistoryRetentionPeriod>> All = new List<SelectableOption<HistoryRetentionPeriod>>
    {
        new(HistoryRetentionPeriod.None, "削除しない"),
        new(HistoryRetentionPeriod.Days7, "7日"),
        new(HistoryRetentionPeriod.Days14, "14日"),
        new(HistoryRetentionPeriod.Days30, "30日"),
    }.AsReadOnly();
}

/// <summary>
/// 履歴保持期間の種類
/// </summary>
public enum HistoryRetentionPeriod
{
    /// <summary>
    /// 自動削除しない
    /// </summary>
    None = 0,

    /// <summary>
    /// 7日経過後に削除
    /// </summary>
    Days7 = 7,

    /// <summary>
    /// 14日経過後に削除
    /// </summary>
    Days14 = 14,

    /// <summary>
    /// 30日経過後に削除
    /// </summary>
    Days30 = 30,
}
