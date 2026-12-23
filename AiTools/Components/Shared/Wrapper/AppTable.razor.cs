namespace AiTools.Components.Shared.Wrapper;

/// <summary>
/// アプリケーション内で統一されたデザインを適用する汎用テーブルコンポーネント
/// </summary>
public partial class AppTable<T>
{
    /// <summary>
    /// 表示対象のアイテム一覧
    /// </summary>
    [Parameter] public IEnumerable<T>? Items { get; set; }

    /// <summary>
    /// 複数選択の有効化フラグ
    /// </summary>
    [Parameter] public bool MultiSelection { get; set; } = false;

    /// <summary>
    /// 選択アイテムの集合管理
    /// </summary>
    [Parameter] public HashSet<T> SelectedItems { get; set; } = [];

    /// <summary>
    /// 選択状態変更時の通知処理
    /// </summary>
    [Parameter] public EventCallback<HashSet<T>> SelectedItemsChanged { get; set; }

    /// <summary>
    /// 行パディングの圧縮指定
    /// </summary>
    [Parameter] public bool Dense { get; set; } = true;

    /// <summary>
    /// ホバー効果の有効化フラグ
    /// </summary>
    [Parameter] public bool Hover { get; set; } = true;

    /// <summary>
    /// テーブル境界線の表示指定
    /// </summary>
    [Parameter] public bool Bordered { get; set; } = true;

    /// <summary>
    /// しま模様の表示指定
    /// </summary>
    [Parameter] public bool Striped { get; set; } = false;

    /// <summary>
    /// ヘッダー固定の有効化フラグ
    /// </summary>
    [Parameter] public bool FixedHeader { get; set; } = true;

    /// <summary>
    /// テーブル表示領域の高さ指定
    /// </summary>
    [Parameter] public string? Height { get; set; }

    /// <summary>
    /// 行クリック時のイベント処理
    /// </summary>
    [Parameter] public EventCallback<TableRowClickEventArgs<T>> OnRowClick { get; set; }

    /// <summary>
    /// 行要素へのCSS適用
    /// </summary>
    [Parameter] public string RowClass { get; set; } = "cursor-pointer overflow-auto";

    /// <summary>
    /// 各セルへのCSS適用
    /// </summary>
    [Parameter] public string CellClass { get; set; } = "px-2 py-1 text-nowrap";

    /// <summary>
    /// 読み込み中状態の制御
    /// </summary>
    [Parameter] public bool Loading { get; set; } = false;

    /// <summary>
    /// 読み込み中インジケータの色設定
    /// </summary>
    [Parameter] public Color LoadingProgressColor { get; set; } = Color.Primary;

    /// <summary>
    /// テーブルヘッダーの構造定義
    /// </summary>
    [Parameter] public RenderFragment? HeaderContent { get; set; }

    /// <summary>
    /// 各行の描画テンプレート
    /// </summary>
    [Parameter, EditorRequired] public RenderFragment<T> RowTemplate { get; set; } = default!;

    /// <summary>
    /// データが存在しない場合の表示内容
    /// </summary>
    [Parameter] public RenderFragment? NoRecordsContent { get; set; }

    /// <summary>
    /// ページネーション領域の構造定義
    /// </summary>
    [Parameter] public RenderFragment? PagerContent { get; set; }

    /// <summary>
    /// 標準ページャーの表示制御
    /// </summary>
    [Parameter] public bool ShowPager { get; set; } = true;

    /// <summary>
    /// ページ表示件数の選択肢
    /// </summary>
    [Parameter] public int[] PageSizeOptions { get; set; } = [50, 100, 200, int.MaxValue];

    /// <summary>
    /// 外装コンテナのCSSクラス
    /// </summary>
    [Parameter] public string? ContainerClass { get; set; }

    /// <summary>
    /// 外装コンテナのスタイル設定
    /// </summary>
    [Parameter] public string? Style { get; set; }
}