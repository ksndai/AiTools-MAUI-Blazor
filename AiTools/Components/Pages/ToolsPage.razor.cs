namespace AiTools.Components.Pages;

/// <summary>
/// ツール画面の制御
/// </summary>
public partial class ToolsPage
{
    /// <summary>
    /// 現在のページ種別の定義
    /// </summary>
    protected override AppPage Page => AppPage.Tools;

    /// <summary>
    /// 入力されたJSON文字列
    /// </summary>
    private string _inputJson = string.Empty;

    /// <summary>
    /// クリップボードからのデータ取得
    /// </summary>
    private async Task PasteFromClipboard()
    {
        await Logic.PasteFromClipboardAsync(async text => _inputJson = text);
    }

    /// <summary>
    /// クリップボードからのデータ取得とJSON構造の解析と整形テキストのコピー
    /// </summary>
    private async Task PasteAndParseAndCopyAsync()
    {
        // クリップボードからのデータ取得
        await PasteFromClipboard();

        // 未入力チェック
        if (string.IsNullOrWhiteSpace(_inputJson))
        {
            return;
        }

        try
        {
            var podcastText = AiContentResponseParse.ConvertPodcastJsonToText(_inputJson);
            await Logic.CopyToClipboardAsync(podcastText);
        }
        catch (JsonException ex)
        {
            Logic.HandleError(ex, "JSONの形式が正しくありません。");
        }
        catch (Exception ex)
        {
            Logic.HandleError(ex, "変換処理中にエラーが発生しました。");
        }
    }

}