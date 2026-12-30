namespace AiTools.Core.Share.Models;

/// <summary>
/// OpenRouterモデルの抽出条件を保持する構成クラス
/// </summary>
public class OpenRouterFilterSettings
{
    /// <summary>
    /// 検索文字列
    /// </summary>
    public string SearchText { get; set; } = string.Empty;

    /// <summary>
    /// 無料モデルのみを対象とするかの判定フラグ
    /// </summary>
    public bool IsFreeOnly { get; set; } = true;
}

/// <summary>
/// OpenRouterモデル一覧レスポンスデータ
/// </summary>
public class OpenRouterModelListResponse
{
    /// <summary>
    /// モデル情報リスト
    /// </summary>
    [JsonPropertyName("data")]
    public List<OpenRouterModelInfo> Data { get; set; } = [];
}

/// <summary>
/// OpenRouterモデル一覧APIのJSONパース専用モデル
/// </summary>
public class OpenRouterModelInfo
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("context_length")]
    public int? ContextLength { get; set; }

    [JsonPropertyName("pricing")]
    public OpenRouterPricing? Pricing { get; set; }

    [JsonPropertyName("supported_parameters")]
    public List<string>? SupportedParameters { get; set; }

    [JsonPropertyName("architecture")]
    public OpenRouterArchitecture? Architecture { get; set; }
}

/// <summary>
/// アプリケーション内で使用する純粋なOpenRouterモデルDTO
/// </summary>
public record OpenRouterModelDto
{
    /// <summary>
    /// モデルID
    /// </summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>
    /// モデル表示名
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// コンテキスト長
    /// </summary>
    public int? ContextLength { get; init; }

    /// <summary>
    /// 100万トークンあたりのプロンプト価格 ($)
    /// </summary>
    public decimal PromptPricePer1M { get; init; }

    /// <summary>
    /// 100万トークンあたりのコンプリーション価格 ($)
    /// </summary>
    public decimal CompletionPricePer1M { get; init; }

    /// <summary>
    /// 無料モデル判定
    /// </summary>
    public bool IsFree => PromptPricePer1M == 0 && CompletionPricePer1M == 0;

    /// <summary>
    /// 構造化出力サポート判定
    /// </summary>
    public bool SupportsStructuredOutputs { get; init; }

    /// <summary>
    /// バッチ処理専用モデル判定
    /// </summary>
    public bool IsBatch => Id.EndsWith(":batch", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// テキスト生成のみ可能なモデルか判定
    /// </summary>
    public bool IsTextOutputOnly { get; init; }

    /// <summary>
    /// 価格の表示形式変換
    /// </summary>
    public static string FormatPrice(decimal price)
    {
        if (price == 0)
        {
            return "Free";
        }
        return $"{price:0.######}";
    }

    /// <summary>
    /// APIのJSONパースモデルからDTOを生成
    /// </summary>
    public static OpenRouterModelDto FromApi(OpenRouterModelInfo info)
    {
        var promptPrice = ParsePrice(info.Pricing?.Prompt);
        var completionPrice = ParsePrice(info.Pricing?.Completion);
        var supportsStructuredOutputs = info.SupportedParameters?.Contains("structured_outputs") ?? false;
        var isTextOutputOnly = info.Architecture?.OutputModalities is not null &&
                               info.Architecture.OutputModalities.Count == 1 &&
                               info.Architecture.OutputModalities[0] == "text";

        return new OpenRouterModelDto
        {
            Id = info.Id,
            Name = info.Name,
            ContextLength = info.ContextLength,
            PromptPricePer1M = promptPrice,
            CompletionPricePer1M = completionPrice,
            SupportsStructuredOutputs = supportsStructuredOutputs,
            IsTextOutputOnly = isTextOutputOnly
        };
    }

    /// <summary>
    /// 価格文字列の解析変換
    /// </summary>
    private static decimal ParsePrice(string? priceStr)
    {
        if (decimal.TryParse(priceStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var val))
        {
            return val * 1_000_000m;
        }
        return 0;
    }
}

/// <summary>
/// モデルアーキテクチャ定義データ
/// </summary>
public class OpenRouterArchitecture
{
    /// <summary>
    /// 入力モダリティリスト
    /// </summary>
    [JsonPropertyName("input_modalities")]
    public List<string>? InputModalities { get; set; }

    /// <summary>
    /// 出力モダリティ
    /// </summary>
    [JsonPropertyName("output_modalities")]
    public List<string>? OutputModalities { get; init; }
}

/// <summary>
/// 価格定義データ
/// </summary>
public class OpenRouterPricing
{
    /// <summary>
    /// プロンプト単価
    /// </summary>
    [JsonPropertyName("prompt")]
    public string Prompt { get; set; } = "0";

    /// <summary>
    /// コンプリーション単価
    /// </summary>
    [JsonPropertyName("completion")]
    public string Completion { get; set; } = "0";
}
