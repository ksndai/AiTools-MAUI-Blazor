namespace AiTools.Core.Share;

/// <summary>
/// 各種ストレージ保存用キー文字列の管理構造
/// </summary>
public static class StorageKeys
{
    /// <summary>
    /// アプリケーション全体設定用キーの管理構造
    /// </summary>
    public static class Settings
    {
        /// <summary>
        /// 共通環境設定情報用キー
        /// </summary>
        public const string AppSettings = "AppSettings";
    }

    /// <summary>
    /// 各画面UI状態保持用キーの管理構造
    /// </summary>
    public static class PageState
    {
        /// <summary>
        /// Yahoo一覧画面状態用キー
        /// </summary>
        public const string YahooList = "YahooListPageState";
    }

    /// <summary>
    /// 外部データキャッシュ用キーの管理構造
    /// </summary>
    public static class Cache
    {
        /// <summary>
        /// Geminiモデル一覧用キー
        /// </summary>
        public const string GeminiModels = "GeminiModelList";

        /// <summary>
        /// Gemini音声一覧用キー
        /// </summary>
        public const string GeminiVoices = "GeminiVoiceList";

        /// <summary>
        /// OpenRouterマスターモデル一覧用キー
        /// </summary>
        public const string OpenRouterModels = "OpenRouter_MasterModels";

        /// <summary>
        /// OpenRouterフィルター設定用キー
        /// </summary>
        public const string OpenRouterFilter = "OpenRouter_FilterSettings";

        /// <summary>
        /// Google Cloud音声一覧用キー
        /// </summary>
        public const string GoogleCloudVoices = "GoogleCloudVoiceList";
    }
}