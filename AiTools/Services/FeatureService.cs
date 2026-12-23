namespace AiTools.Services;

/// <summary>
/// アプリケーション機能定義の管理インターフェース
/// </summary>
public interface IFeatureService
{
    /// <summary>
    /// デバッグビルド状態の判定フラグ
    /// </summary>
    bool IsDebugBuild { get; }

    /// <summary>
    /// システム内の全機能定義リスト
    /// </summary>
    List<FeatureInfo> Features { get; }

    /// <summary>
    /// メニュー表示対象の機能リスト
    /// </summary>
    List<FeatureInfo> DisplayedFeatures { get; }

    /// <summary>
    /// ページ種別に応じた機能情報の取得
    /// </summary>
    FeatureInfo? GetFeatureInfo(AppPage page);
}

/// <summary>
/// アプリケーション機能およびページ定義の提供サービス
/// </summary>
public class FeatureService : IFeatureService
{
    /// <summary>
    /// 実行環境のデバッグビルド判定
    /// </summary>
    public bool IsDebugBuild => DebugConstants.IsDebugBuild;

    /// <summary>
    /// 定義済み全機能のマスターリスト
    /// </summary>
    public List<FeatureInfo> Features { get; } =
    [
        new ("メインメニュー", "機能一覧から機能を選択します。", Icons.Material.Filled.Star, Color.Inherit, AppPage.Main, false),
        new ("Yahooニュース", "記事URLから生成します。", Icons.Material.Filled.Article, Color.Primary, AppPage.Yahoo),
        new ("Yahooニュースランキング", "ランキングから記事選択して生成します。", Icons.Material.Filled.Newspaper, Color.Primary, AppPage.YahooList),
        new ("YouTube", "動画のURLから生成します。", Icons.Material.Filled.OndemandVideo, Color.Primary, AppPage.YouTube),
        new ("生成履歴", "履歴の表示・管理を行います。", Icons.Material.Filled.History, Color.Warning, AppPage.History),
        new ("音声履歴", "生成した音声の再生・管理をします。", Icons.Material.Filled.Save, Color.Tertiary, AppPage.AudioCache),
        new ("テキスト音声化", "テキストを音声を生成します。", Icons.Material.Filled.VolumeUp, Color.Info, AppPage.Speech),
        new ("外部AI連携", "プロンプトのコピーと外部生成結果の取り込みを行います。", Icons.Material.Filled.SyncAlt, Color.Secondary, AppPage.ExternalAi),
        new ("ツール", "ツール群を表示します。", Icons.Material.Filled.Build, Color.Secondary, AppPage.Tools),
        new ("アプリケーション設定", "各種設定を行います。", Icons.Material.Filled.Settings, Color.Inherit, AppPage.Settings),
    ];

    /// <summary>
    /// メニュー表示が許可されている機能の抽出リスト
    /// </summary>
    public List<FeatureInfo> DisplayedFeatures => [.. Features.Where(f => f.ShowInMenus)];

    /// <summary>
    /// ページ種別に基づいた機能情報の検索と取得
    /// </summary>
    public FeatureInfo? GetFeatureInfo(AppPage page)
    {
        // リスト内からの該当要素の抽出
        return Features.FirstOrDefault(f => f.Page == page)
               ?? throw new KeyNotFoundException($"ページ '{page}' に対応する機能情報が見つかりません。");
    }
}