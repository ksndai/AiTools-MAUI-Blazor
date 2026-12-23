namespace AiTools.Core.Share;

/// <summary>
/// 各種ストレージ保存用キー文字列の管理構造
/// </summary>
public static class StorageKeys
{
    /// <summary>
    /// アプリケーション状態および画面遷移情報用キーの管理構造
    /// </summary>
    public static class AppState
    {
        /// <summary>
        /// 外部共有URL一時保持用キー
        /// </summary>
        public const string PendingSharedUrl = "PendingSharedUrl";

        /// <summary>
        /// 通知遷移用ペイロード保持用キー
        /// </summary>
        public const string PendingNavigationPayload = "PendingNavigationPayload";
    }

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

        /// <summary>
        /// プロンプト生成ダイアログ状態用キー
        /// </summary>
        public const string PromptGenerationDialog = "PromptGenerationDialogState";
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