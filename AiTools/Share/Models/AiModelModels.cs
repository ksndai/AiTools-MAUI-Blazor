namespace AiTools.Share.Models;

/// <summary>
/// AIモデルの基本情報を表す基底レコード。
/// </summary>
public record AiModelInfo : ISelectableOption<string>
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public List<string>? SupportedGenerationMethods { get; init; }

    public virtual string Type => Id;
    public virtual string DisplayName => Name;
}

/// <summary>
/// APIで使用するJSONスキーマ定義クラス。
/// Structured Outputs等で利用されます。
/// </summary>
public class Schema
{
    /// <summary>
    /// データ型（string, number, integer, boolean, object, array, null）。
    /// </summary>
    [JsonPropertyName("type")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Type { get; set; }

    /// <summary>
    /// プロパティの簡単な説明（タイトル）。
    /// </summary>
    [JsonPropertyName("title")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Title { get; set; }

    /// <summary>
    /// プロパティの詳細な説明。モデルのガイドに役立ちます。
    /// </summary>
    [JsonPropertyName("description")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; set; }

    /// <summary>
    /// 文字列の構文（date-time, date, time など）。
    /// <c>type: string</c> の場合に使用します。
    /// </summary>
    [JsonPropertyName("format")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Format { get; set; }

    /// <summary>
    /// 列挙可能な値のリスト（文字列）。
    /// </summary>
    [JsonPropertyName("enum")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Enum { get; set; }

    // --- 数値型 (number, integer) 用 ---

    /// <summary>
    /// 最小値（包括的）。
    /// <c>type: number</c> または <c>integer</c> の場合に使用します。
    /// </summary>
    [JsonPropertyName("minimum")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Minimum { get; set; }

    /// <summary>
    /// 最大値（包括的）。
    /// <c>type: number</c> または <c>integer</c> の場合に使用します。
    /// </summary>
    [JsonPropertyName("maximum")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Maximum { get; set; }

    // --- オブジェクト型 (object) 用 ---

    /// <summary>
    /// プロパティの定義。キーはプロパティ名、値はそのプロパティのスキーマです。
    /// <c>type: object</c> の場合に使用します。
    /// </summary>
    [JsonPropertyName("properties")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, Schema>? Properties { get; set; }

    /// <summary>
    /// 必須プロパティのリスト。
    /// <c>type: object</c> の場合に使用します。
    /// </summary>
    [JsonPropertyName("required")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Required { get; set; }

    /// <summary>
    /// 定義されていないプロパティを許可するかどうか。
    /// <c>type: object</c> の場合に使用します。
    /// <para>※GeminiやOpenAIのStructured Outputs(Strict Mode)を利用する場合、通常は <c>false</c> を指定します。</para>
    /// </summary>
    [JsonPropertyName("additionalProperties")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? AdditionalProperties { get; set; }

    // --- 配列型 (array) 用 ---

    /// <summary>
    /// 配列内の項目のスキーマ定義。
    /// <c>type: array</c> の場合に使用します。
    /// </summary>
    [JsonPropertyName("items")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Schema? Items { get; set; }

    /// <summary>
    /// 配列の最小要素数。
    /// <c>type: array</c> の場合に使用します。
    /// </summary>
    [JsonPropertyName("minItems")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? MinItems { get; set; }

    /// <summary>
    /// 配列の最大要素数。
    /// <c>type: array</c> の場合に使用します。
    /// </summary>
    [JsonPropertyName("maxItems")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? MaxItems { get; set; }
}