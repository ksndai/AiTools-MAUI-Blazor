namespace AiTools.Core.Services.OpenRouter;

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
