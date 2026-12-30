namespace AiTools.Core.Share.Consts;

/// <summary>
/// アプリケーション全体の同時実行制御用定数の定義
/// </summary>
public static class ConcurrencyConstants
{
    /// <summary>
    /// テキスト生成（LLM）処理の最大同時実行数
    /// </summary>
    public const int TextGenerations = 1;

    /// <summary>
    /// 音声合成（TTS）処理の最大同時実行数
    /// </summary>
    public const int AudioGenerations = 3;

    /// <summary>
    /// 文字起こし（STT）処理の最大同時実行数
    /// </summary>
    public const int SttGenerations = 1;

    /// <summary>
    /// Yahoo!ニューススクレイピング記事詳細取得の最大同時実行数
    /// </summary>
    public const int ArticleScrapes = 1;

    /// <summary>
    /// Google Cloud TTS チャンク合成の最大並列数
    /// </summary>
    public const int GoogleCloudTtsChunks = 4;
}