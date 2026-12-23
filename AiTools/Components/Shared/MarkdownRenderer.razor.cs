namespace AiTools.Components.Shared;

/// <summary>
/// Markdownテキストの描画制御
/// </summary>
public partial class MarkdownRenderer
{
    /// <summary>
    /// 表示対象のコンテンツ
    /// </summary>
    [Parameter]
    public string? Content { get; set; }

    /// <summary>
    /// CSSクラス名
    /// </summary>
    [Parameter]
    public string Class { get; set; } = "";

    /// <summary>
    /// インラインスタイル
    /// </summary>
    [Parameter]
    public string Style { get; set; } = "";

    /// <summary>
    /// リンク実行コマンドのバッキングフィールド
    /// </summary>
    private ICommand? _linkCommand;

    /// <summary>
    /// リンククリック時の実行コマンド
    /// </summary>
    private ICommand LinkCommand => _linkCommand ??= new Command<string>(async (url) => await Logic.OpenAsync(url));

    /// <summary>
    /// 描画設定のバッキングフィールド
    /// </summary>
    private MudMarkdownProps? _markdownProps;

    /// <summary>
    /// 描画コンポーネントの動作設定
    /// </summary>
    private MudMarkdownProps MarkdownProps => _markdownProps ??= new()
    {
        Link =
        {
            Command = LinkCommand
        },
        Heading =
        {
            OverrideTypo = OverrideTypo
        },
    };

    /// <summary>
    /// 描画コンポーネントの視覚スタイル設定
    /// </summary>
    private static readonly MudMarkdownStyling MarkdownStyling = new()
    {
        Link =
        {
            Underline = Underline.Always
        }
    };

    /// <summary>
    /// 見出しレベルの変換定義
    /// </summary>
    private static Typo OverrideTypo(Typo x)
    {
        // レベルに応じたフォントスタイルのマッピング
        return x switch
        {
            Typo.h1 => Typo.h6,
            Typo.h2 => Typo.h6,
            Typo.h3 => Typo.h6,
            Typo.h4 => Typo.h6,
            Typo.h5 => Typo.h6,
            Typo.h6 => Typo.h6,
            _ => x,
        };
    }
}