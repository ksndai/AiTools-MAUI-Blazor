namespace AiTools.Services.OpenRouter;

/// <summary>
/// OpenRouter チャット完了リクエスト DTO
/// </summary>
public class OpenRouterChatRequest
{
    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;

    [JsonPropertyName("messages")]
    public List<OpenRouterChatMessage> Messages { get; set; } = [];

    [JsonPropertyName("stream")]
    public bool Stream { get; set; } = false;

    [JsonPropertyName("response_format")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public OpenRouterResponseFormat? ResponseFormat { get; set; }

    /// <summary>
    /// 思考モデル（CoT）向けの設定（必要に応じて出力を含めるフラグ）
    /// </summary>
    [JsonPropertyName("include_reasoning")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? IncludeReasoning { get; set; }

    /// <summary>
    /// 思考モデルのトークン数・エフォート制御設定
    /// </summary>
    [JsonPropertyName("reasoning")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public OpenRouterReasoningConfig? Reasoning { get; set; }
}

/// <summary>
/// OpenRouter 推論・思考トークン設定 DTO
/// </summary>
public class OpenRouterReasoningConfig
{
    /// <summary>
    /// 思考エフォート
    /// </summary>
    [JsonPropertyName("effort")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Effort { get; set; }
}

/// <summary>
/// チャットメッセージ DTO
/// </summary>
public record OpenRouterChatMessage
{
    [JsonPropertyName("role")]
    public string Role { get; init; } = string.Empty;

    [JsonPropertyName("content")]
    public string Content { get; init; } = string.Empty;
}

/// <summary>
/// レスポンスフォーマット（Structured Outputs 等）設定 DTO
/// </summary>
public class OpenRouterResponseFormat
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "json_schema";

    [JsonPropertyName("json_schema")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public OpenRouterJsonSchemaConfig? JsonSchema { get; set; }
}

/// <summary>
/// JSON スキーマ設定 DTO
/// </summary>
public class OpenRouterJsonSchemaConfig
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "schema";

    [JsonPropertyName("strict")]
    public bool Strict { get; set; } = true;

    [JsonPropertyName("schema")]
    public Schema Schema { get; set; } = default!;
}

/// <summary>
/// OpenRouterチャットレスポンスのルートデータ
/// </summary>
public class OpenRouterChatResponse
{
    /// <summary>
    /// 識別子
    /// </summary>
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// 選択肢リスト
    /// </summary>
    [JsonPropertyName("choices")]
    public List<OpenRouterChoice> Choices { get; set; } = [];
}

/// <summary>
/// チャット選択肢データ
/// </summary>
public class OpenRouterChoice
{
    /// <summary>
    /// 非ストリーミング用メッセージ
    /// </summary>
    [JsonPropertyName("message")]
    public OpenRouterMessage? Message { get; set; }

    /// <summary>
    /// ストリーミング用メッセージ
    /// </summary>
    [JsonPropertyName("delta")]
    public OpenRouterMessage? Delta { get; set; }

    /// <summary>
    /// 有効なメッセージデータの取得
    /// </summary>
    public OpenRouterMessage? ContentData => Message ?? Delta;
}

/// <summary>
/// メッセージ内容データ
/// </summary>
public class OpenRouterMessage
{
    /// <summary>
    /// 返答本文
    /// </summary>
    [JsonPropertyName("content")]
    public string? Content { get; set; }

    /// <summary>
    /// 思考プロセス
    /// </summary>
    [JsonPropertyName("reasoning")]
    public string? Reasoning { get; set; }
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

    // 出力モダリティ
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

/// <summary>
/// OpenRouterAPIキー情報レスポンスデータ
/// </summary>
public class OpenRouterKeyResponse
{
    /// <summary>
    /// キー詳細データ
    /// </summary>
    [JsonPropertyName("data")]
    public OpenRouterKeyData Data { get; set; } = new();
}

/// <summary>
/// APIキー詳細データ
/// </summary>
public class OpenRouterKeyData
{
    /// <summary>
    /// ラベル名
    /// </summary>
    [JsonPropertyName("label")]
    public string Label { get; set; } = string.Empty;

    /// <summary>
    /// 利用上限額
    /// </summary>
    [JsonPropertyName("limit")]
    public decimal? Limit { get; set; }

    /// <summary>
    /// 利用可能残高
    /// </summary>
    [JsonPropertyName("limit_remaining")]
    public decimal? LimitRemaining { get; set; }

    /// <summary>
    /// リセット予定日時
    /// </summary>
    [JsonPropertyName("limit_reset")]
    public string? LimitReset { get; set; }

    /// <summary>
    /// 累計利用額
    /// </summary>
    [JsonPropertyName("usage")]
    public decimal Usage { get; set; }

    /// <summary>
    /// 月間利用額
    /// </summary>
    [JsonPropertyName("usage_monthly")]
    public decimal UsageMonthly { get; set; }

    /// <summary>
    /// 週間利用額
    /// </summary>
    [JsonPropertyName("usage_weekly")]
    public decimal UsageWeekly { get; set; }

    /// <summary>
    /// 日次利用額
    /// </summary>
    [JsonPropertyName("usage_daily")]
    public decimal UsageDaily { get; set; }

    /// <summary>
    /// 無料ティア判定
    /// </summary>
    [JsonPropertyName("is_free_tier")]
    public bool IsFreeTier { get; set; }

    /// <summary>
    /// プロビジョニングキー判定
    /// </summary>
    [JsonPropertyName("is_provisioning_key")]
    public bool IsProvisioningKey { get; set; }
}