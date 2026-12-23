namespace AiTools.Core.Share.Utilities;

/// <summary>
/// アプリケーション全体で使用する JsonSerializerOptions の一元管理
/// </summary>
public static class AppJsonSerializerOptions
{
    /// <summary>
    /// 外部API通信用のオプション生成
    /// </summary>
    public static readonly JsonSerializerOptions ApiCamelCase = CreateApiCamelCase();

    /// <summary>
    /// 人間が読む・保存・UIコピー用のオプション生成
    /// </summary>
    public static readonly JsonSerializerOptions Pretty = CreatePretty();

    /// <summary>
    /// データ移行・バックアップ入出力用のオプション生成
    /// </summary>
    public static readonly JsonSerializerOptions Transfer = CreateTransfer();

    /// <summary>
    /// 外部API通信用オプションの生成処理
    /// </summary>
    private static JsonSerializerOptions CreateApiCamelCase()
    {
        return new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
    }

    /// <summary>
    /// 可読性重視用オプションの生成処理
    /// </summary>
    private static JsonSerializerOptions CreatePretty()
    {
        return new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters =
            {
                new JsonStringEnumConverter(),
            }
        };
    }

    /// <summary>
    /// データ移行用オプションの生成処理
    /// </summary>
    private static JsonSerializerOptions CreateTransfer()
    {
        return new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
    }
}

/// <summary>
/// JSON文字列を生のJSONオブジェクトとして親JSONに展開するコンバーター
/// </summary>
public class RawJsonConverter : JsonConverter<string>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var doc = JsonDocument.ParseValue(ref reader);
        return doc.RootElement.GetRawText();
    }

    public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            writer.WriteNullValue();
            return;
        }

        try
        {
            using var doc = JsonDocument.Parse(value);
            doc.RootElement.WriteTo(writer);
        }
        catch
        {
            writer.WriteStringValue(value);
        }
    }
}
