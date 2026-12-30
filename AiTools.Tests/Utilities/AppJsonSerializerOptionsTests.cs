using System.Text.Json;

namespace AiTools.Tests.Utilities;

public class AppJsonSerializerOptionsTests
{
    private sealed class SampleSettings
    {
        public string NormalValue { get; set; } = "default";

        [SecretProperty]
        public string TopLevelSecret { get; set; } = "";

        public NestedSettings Nested { get; set; } = new();
    }

    private sealed class NestedSettings
    {
        public string Model { get; set; } = "gemini-2.5-flash";

        [SecretProperty]
        public string ApiKey { get; set; } = "";
    }

    [Fact]
    public void TransferPrettyAndApiCamelCase_ExcludeSecretPropertiesOnSerialize()
    {
        var data = new SampleSettings
        {
            NormalValue = "public-value",
            TopLevelSecret = "top-secret-123",
            Nested = new NestedSettings
            {
                Model = "model-a",
                ApiKey = "nested-secret-456"
            }
        };

        foreach (var options in new[]
        {
            AppJsonSerializerOptions.Transfer,
            AppJsonSerializerOptions.Pretty,
            AppJsonSerializerOptions.ApiCamelCase
        })
        {
            string json = JsonSerializer.Serialize(data, options);

            Assert.Contains("public-value", json);
            Assert.Contains("model-a", json);
            Assert.DoesNotContain("top-secret-123", json);
            Assert.DoesNotContain("nested-secret-456", json);
        }
    }

    [Fact]
    public void Transfer_IgnoresSecretPropertiesOnDeserialize()
    {
        const string json = """
        {
          "NormalValue": "loaded",
          "TopLevelSecret": "should-be-ignored",
          "Nested": {
            "Model": "model-b",
            "ApiKey": "also-ignored"
          }
        }
        """;

        var deserialized = JsonSerializer.Deserialize<SampleSettings>(json, AppJsonSerializerOptions.Transfer);

        Assert.NotNull(deserialized);
        Assert.Equal("loaded", deserialized.NormalValue);
        Assert.Equal("model-b", deserialized.Nested.Model);
        Assert.Equal("", deserialized.TopLevelSecret);
        Assert.Equal("", deserialized.Nested.ApiKey);
    }

    [Fact]
    public void TransferWithSecrets_RoundTripsNestedSecretProperties()
    {
        var data = new SampleSettings
        {
            NormalValue = "public-value",
            TopLevelSecret = "top-secret-123",
            Nested = new NestedSettings
            {
                Model = "model-a",
                ApiKey = "nested-secret-456"
            }
        };

        string json = JsonSerializer.Serialize(data, AppJsonSerializerOptions.TransferWithSecrets);

        Assert.Contains("top-secret-123", json);
        Assert.Contains("nested-secret-456", json);

        var restored = JsonSerializer.Deserialize<SampleSettings>(json, AppJsonSerializerOptions.TransferWithSecrets);

        Assert.NotNull(restored);
        Assert.Equal("public-value", restored.NormalValue);
        Assert.Equal("top-secret-123", restored.TopLevelSecret);
        Assert.Equal("model-a", restored.Nested.Model);
        Assert.Equal("nested-secret-456", restored.Nested.ApiKey);
    }

    [Fact]
    public void TransferWithSecrets_DeserializesCaseInsensitivelyAndKeepsDefaultsWhenAbsent()
    {
        const string json = """
        {
          "normalvalue": "v1",
          "nested": {
            "model": "m1",
            "apikey": "secret-lowercase"
          }
        }
        """;

        var restored = JsonSerializer.Deserialize<SampleSettings>(json, AppJsonSerializerOptions.TransferWithSecrets);

        Assert.NotNull(restored);
        Assert.Equal("v1", restored.NormalValue);
        Assert.Equal("", restored.TopLevelSecret);
        Assert.Equal("m1", restored.Nested.Model);
        Assert.Equal("secret-lowercase", restored.Nested.ApiKey);
    }

    [Fact]
    public void AppSettings_AllSecretFieldsAreExcludedFromNormalSerializationAndRoundTripWithSecrets()
    {
        var settings = new AppSettings();
        var sentinels = new Dictionary<string, string>();

        foreach (var field in AppSettings.SecretFields)
        {
            var sentinel = $"__SECRET_SENTINEL_{field.Key}__";
            sentinels[field.Key] = sentinel;
            field.Setter(settings, sentinel);
            settings.SecretHistories[field.Key] = [$"__HISTORY_SENTINEL_{field.Key}__"];
        }

        // 通常のシリアライズオプションでは全 SecretFields と SecretHistories が一切出力されないこと（[SecretProperty] 付け忘れ検知）
        foreach (var options in new[]
        {
            AppJsonSerializerOptions.Transfer,
            AppJsonSerializerOptions.Pretty,
            AppJsonSerializerOptions.ApiCamelCase
        })
        {
            string json = JsonSerializer.Serialize(settings, options);
            foreach (var (key, sentinel) in sentinels)
            {
                Assert.DoesNotContain(sentinel, json);
                Assert.DoesNotContain($"__HISTORY_SENTINEL_{key}__", json);
            }
        }

        // TransferWithSecrets では全 SecretFields と SecretHistories が欠損なく往復できること
        string exportedWithSecrets = JsonSerializer.Serialize(settings, AppJsonSerializerOptions.TransferWithSecrets);
        var restored = JsonSerializer.Deserialize<AppSettings>(exportedWithSecrets, AppJsonSerializerOptions.TransferWithSecrets);

        Assert.NotNull(restored);
        foreach (var field in AppSettings.SecretFields)
        {
            Assert.Equal(sentinels[field.Key], field.Getter(restored));
            Assert.Equal([$"__HISTORY_SENTINEL_{field.Key}__"], restored.SecretHistories[field.Key]);
        }
    }

    [Fact]
    public void AppSettings_SecretFieldsCountMatchesAllSecretPropertyAttributes()
    {
        int secretPropertyCount = CountSecretProperties(typeof(AppSettings));
        // SecretFields に列挙された個別キー群 + 履歴辞書 (SecretHistories)
        Assert.Equal(AppSettings.SecretFields.Count + 1, secretPropertyCount);
    }

    private static int CountSecretProperties(Type type)
    {
        int count = 0;
        foreach (var prop in type.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
        {
            if (prop.IsDefined(typeof(SecretPropertyAttribute), inherit: true))
            {
                count++;
                continue;
            }

            if (prop.PropertyType.IsClass &&
                prop.PropertyType != typeof(string) &&
                !typeof(System.Collections.IEnumerable).IsAssignableFrom(prop.PropertyType))
            {
                count += CountSecretProperties(prop.PropertyType);
            }
        }
        return count;
    }
}
