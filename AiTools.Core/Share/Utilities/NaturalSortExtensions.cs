namespace AiTools.Core.Share.Utilities;

/// <summary>
/// 自然順（数値の大きさを考慮した並び替え）ソートを提供する拡張メソッド
/// </summary>
public static partial class NaturalSortExtensions
{
    [GeneratedRegex(@"\d+")]
    private static partial Regex NumberRegex();

    /// <summary>
    /// 文字列内の数値を10桁のゼロパディングに置換したキーを生成
    /// </summary>
    public static string GetNaturalSortKey(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        return NumberRegex().Replace(text, m => m.Value.PadLeft(10, '0'));
    }

    /// <summary>
    /// 自然順ソートで昇順に並び替え
    /// </summary>
    public static IOrderedEnumerable<T> OrderByNatural<T>(
        this IEnumerable<T> source,
        Func<T, string?> keySelector)
    {
        return source.OrderBy(item => GetNaturalSortKey(keySelector(item)), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 自然順ソートで後続の並び替え
    /// </summary>
    public static IOrderedEnumerable<T> ThenByNatural<T>(
        this IOrderedEnumerable<T> source,
        Func<T, string?> keySelector)
    {
        return source.ThenBy(item => GetNaturalSortKey(keySelector(item)), StringComparer.OrdinalIgnoreCase);
    }
}