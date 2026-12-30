namespace AiTools.Components.Shared;

/// <summary>
/// 視覚的なフィードバックを提供するローディング表示用コンポーネント
/// </summary>
public partial class WavyLoading
{
    /// <summary>
    /// 実行状況を説明するテキスト
    /// </summary>
    [Parameter] public string ProcessingMessage { get; set; } = "";

    /// <summary>
    /// コンポーネントへの個別スタイル適用
    /// </summary>
    [Parameter] public string Class { get; set; } = "";

    /// <summary>
    /// 文字要素間の空間定義
    /// </summary>
    [Parameter] public int Spacing { get; set; } = 1;

    /// <summary>
    /// 白ベースのカラーパレット適用判定
    /// </summary>
    [Parameter] public bool White { get; set; } = false;

    /// <summary>
    /// インジケーターの垂直方向の厚み
    /// </summary>
    [Parameter] public int? LinearHeight { get; set; }

    /// <summary>
    /// テキストの表示倍率
    /// </summary>
    [Parameter] public double FontSize { get; set; } = 1.1;

    /// <summary>
    /// 要素の垂直方向の整列基準
    /// </summary>
    [Parameter] public AlignItems AlignItems { get; set; } = AlignItems.Center;

    /// <summary>
    /// 親要素の全幅使用判定
    /// </summary>
    [Parameter] public bool FullWidth { get; set; } = false;

    /// <summary>
    /// 線形インジケーター用インラインスタイルの構成
    /// </summary>
    string GetLinearStyle()
    {
        // プロパティ値に基づくスタイル文字列の生成
        if (LinearHeight.HasValue)
        {
            return $"height: {LinearHeight.Value}px;";
        }
        else
        {
            return "";
        }
    }

    /// <summary>
    /// 波形テキスト用インラインスタイルの構成
    /// </summary>
    string GetWavyTextStyle()
    {
        // 視覚テーマおよびフォント設定の結合
        return $"{(White ? "" : "color: var(--mud-palette-primary);")} font-size: {FontSize}em;";
    }

    /// <summary>
    /// メッセージの書記素単位での分割および順序情報の付与
    /// </summary>
    IEnumerable<(string Text, int Index)> GetDisplayCharacters()
    {
        // 入力値の有効性確認
        if (string.IsNullOrEmpty(ProcessingMessage))
        {
            yield break;
        }

        // テキスト要素の反復処理
        var enumerator = StringInfo.GetTextElementEnumerator(ProcessingMessage);
        int i = 0;
        while (enumerator.MoveNext())
        {
            // インデックスの加算とデータの生成
            i++;
            yield return (enumerator.GetTextElement(), i);
        }
    }
}