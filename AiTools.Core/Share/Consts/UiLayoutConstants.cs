namespace AiTools.Core.Share.Consts;

/// <summary>
/// レイアウト寸法および重なり順の定義
/// </summary>
public static class LayoutConstants
{
    /// <summary>
    /// フローティングオーディオプレイヤーの高さ
    /// </summary>
    public const int FloatingAudioPlayerHeight = 80;

    /// <summary>
    /// フローティングアクションボタンの高さ
    /// </summary>
    public const int FloatingActionButtonHeight = 56;

    /// <summary>
    /// 画面下部のセーフエリアの高さ
    /// </summary>
    public const int BottomSafeAreaHeight = 8;

    /// <summary>
    /// フローティングアクションボタン表示時に追加する下部マージン
    /// </summary>
    public const int FloatingActionButtonMargin = 5;

    /// <summary>
    /// アプリバーの高さ
    /// </summary>
    public const int AppBarHeight = 48;

    /// <summary>
    /// 固定ヘッダーの重なり順
    /// </summary>
    public const int StickyHeaderZIndex = 100;

    /// <summary>
    /// ページ用ローディングオーバーレイの重なり順
    /// </summary>
    public const int PageLoadingOverlayZIndex = 500;

    /// <summary>
    /// フローティングアクションボタンの重なり順
    /// </summary>
    public const int FloatingActionButtonZIndex = 1000;

    /// <summary>
    /// ドロワーの重なり順
    /// </summary>
    public const int DrawerZIndex = 1100;

    /// <summary>
    /// フローティング進捗メッセージの重なり順
    /// </summary>
    public const int FloatingWorkflowMessageZIndex = 1100;

    /// <summary>
    /// ポップオーバー・メニュー・セレクト一覧の重なり順
    /// </summary>
    public const int PopoverZIndex = 1200;

    /// <summary>
    /// フローティングオーディオプレイヤーの重なり順
    /// </summary>
    public const int FloatingAudioPlayerZIndex = 1200;

    /// <summary>
    /// アプリバーの重なり順
    /// </summary>
    public const int AppBarZIndex = 1300;

    /// <summary>
    /// ダイアログ本体および背景幕の重なり順
    /// </summary>
    public const int DialogZIndex = 1400;

    /// <summary>
    /// ダイアログ用ローディングオーバーレイの重なり順
    /// </summary>
    public const int DialogLoadingOverlayZIndex = 1450;

    /// <summary>
    /// スナックバー通知の重なり順
    /// </summary>
    public const int SnackbarZIndex = 1500;

    /// <summary>
    /// ツールチップの重なり順
    /// </summary>
    public const int TooltipZIndex = 1600;
}

/// <summary>
/// UI表示に関する共通定数
/// </summary>
public static class UiConstants
{
    /// <summary>
    /// リストアイテムの事前描画要素数
    /// </summary>
    public const int DefaultOverscanCount = 10;

    /// <summary>
    /// 短縮テキストの文字数
    /// </summary>
    public const int DisplayShortTextLength = 30;
}

/// <summary>
/// チャットにおける発言者の役割定義
/// </summary>
public enum ChatRole
{
    User,
    Model
}

/// <summary>
/// システム通知IDの管理
/// </summary>
public static class NotificationIds
{
    /// <summary>
    /// ワークフロー実行結果の通知ID
    /// </summary>
    public const int WorkflowResultId = 1001;

    /// <summary>
    /// ワークフロー実行中の通知ID
    /// </summary>
    public const int WorkflowExecutionId = 1002;

    /// <summary>
    /// Androidメディア再生制御用の通知ID
    /// </summary>
    public const int AndroidMediaPlaybackId = 1003;

    /// <summary>
    /// 個別ワークフロー通知の動的IDの開始ベース値
    /// </summary>
    public const int WorkflowDynamicIdBase = 2000;
}

/// <summary>
/// 通知データペイロードのキー定義
/// </summary>
public static class NotificationPayload
{
    /// <summary>
    /// ペイロード格納用のキー
    /// </summary>
    public const string Payload = "payload";
}