using System.Text.Json.Serialization.Metadata;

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
    /// データ移行・バックアップ入出力用のオプション生成（機密情報除外）
    /// </summary>
    public static readonly JsonSerializerOptions Transfer = CreateTransfer(includeSecrets: false);

    /// <summary>
    /// 機密情報を含むデータ移行・バックアップ入出力用のオプション生成
    /// </summary>
    public static readonly JsonSerializerOptions TransferWithSecrets = CreateTransfer(includeSecrets: true);

    /// <summary>
    /// 外部API通信用オプションの生成処理
    /// </summary>
    private static JsonSerializerOptions CreateApiCamelCase()
    {
        return new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            TypeInfoResolver = CreateSecretExcludingResolver()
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
            TypeInfoResolver = CreateSecretExcludingResolver(),
            Converters =
            {
                new JsonStringEnumConverter(),
            }
        };
    }

    /// <summary>
    /// データ移行用オプションの生成処理
    /// </summary>
    private static JsonSerializerOptions CreateTransfer(bool includeSecrets)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        if (!includeSecrets)
        {
            options.TypeInfoResolver = CreateSecretExcludingResolver();
        }

        return options;
    }

    /// <summary>
    /// SecretPropertyAttribute が付与されたプロパティを除外するリゾルバの生成
    /// </summary>
    private static DefaultJsonTypeInfoResolver CreateSecretExcludingResolver()
    {
        return new DefaultJsonTypeInfoResolver
        {
            Modifiers = { ExcludeSecretProperties }
        };
    }

    /// <summary>
    /// 機密プロパティをシリアライズ・デシリアライズ対象から除外するモディファイア
    /// </summary>
    private static void ExcludeSecretProperties(JsonTypeInfo typeInfo)
    {
        if (typeInfo.Kind != JsonTypeInfoKind.Object)
        {
            return;
        }

        foreach (var property in typeInfo.Properties)
        {
            if (property.AttributeProvider?.IsDefined(typeof(SecretPropertyAttribute), inherit: true) == true)
            {
                property.ShouldSerialize = static (_, _) => false;
                property.Set = null;
            }
        }
    }
}
