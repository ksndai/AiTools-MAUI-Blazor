namespace AiTools.Tests.Services;

public class OpenRouterModelValidatorTests
{
    private static OpenRouterModelDto CreateModel(
        string id = "provider/model:free",
        string name = "Test Model",
        decimal promptPricePer1M = 0m,
        decimal completionPricePer1M = 0m,
        bool supportsStructuredOutputs = true,
        bool isTextOutputOnly = true)
    {
        return new OpenRouterModelDto
        {
            Id = id,
            Name = name,
            PromptPricePer1M = promptPricePer1M,
            CompletionPricePer1M = completionPricePer1M,
            SupportsStructuredOutputs = supportsStructuredOutputs,
            IsTextOutputOnly = isTextOutputOnly
        };
    }

    [Fact]
    public void ValidateModel_SucceedsWhenModelMatchesAndIsValid()
    {
        var cached = new[] { CreateModel(id: "provider/model:free", promptPricePer1M: 0m, completionPricePer1M: 0m) };
        var latest = new[] { CreateModel(id: "PROVIDER/MODEL:FREE", promptPricePer1M: 0m, completionPricePer1M: 0m) };

        var ex = Record.Exception(() =>
            OpenRouterModelValidator.ValidateModel("provider/model:free", cached, latest));

        Assert.Null(ex);
    }

    [Fact]
    public void ValidateModel_SucceedsWhenCacheIsEmptyAndLatestModelIsValid()
    {
        var latest = new[] { CreateModel(id: "provider/model", promptPricePer1M: 0.5m, completionPricePer1M: 1.5m) };

        var ex = Record.Exception(() =>
            OpenRouterModelValidator.ValidateModel("provider/model", [], latest));

        Assert.Null(ex);
    }

    [Fact]
    public void ValidateModel_ThrowsWhenModelMissingFromLatestList()
    {
        var cached = new[] { CreateModel(id: "provider/removed") };
        var latest = new[] { CreateModel(id: "provider/other") };

        var ex = Assert.Throws<InvalidOperationException>(() =>
            OpenRouterModelValidator.ValidateModel("provider/removed", cached, latest));

        Assert.Contains("モデル利用不可", ex.Message);
        Assert.Contains("provider/removed", ex.Message);
    }

    [Fact]
    public void ValidateModel_ThrowsWhenPromptPriceChanged()
    {
        var cached = new[] { CreateModel(id: "provider/model", promptPricePer1M: 0m, completionPricePer1M: 0m) };
        var latest = new[] { CreateModel(id: "provider/model", promptPricePer1M: 0.25m, completionPricePer1M: 0m) };

        var ex = Assert.Throws<InvalidOperationException>(() =>
            OpenRouterModelValidator.ValidateModel("provider/model", cached, latest));

        Assert.Contains("コスト変更検知", ex.Message);
        Assert.Contains("Free → 0.25", ex.Message);
    }

    [Fact]
    public void ValidateModel_ThrowsWhenCompletionPriceChanged()
    {
        var cached = new[] { CreateModel(id: "provider/model", promptPricePer1M: 0.1m, completionPricePer1M: 0.2m) };
        var latest = new[] { CreateModel(id: "provider/model", promptPricePer1M: 0.1m, completionPricePer1M: 0.8m) };

        var ex = Assert.Throws<InvalidOperationException>(() =>
            OpenRouterModelValidator.ValidateModel("provider/model", cached, latest));

        Assert.Contains("コスト変更検知", ex.Message);
        Assert.Contains("0.2 → 0.8", ex.Message);
    }

    [Fact]
    public void ValidateModel_ThrowsWhenStructuredOutputsUnsupported()
    {
        var cached = new[] { CreateModel(id: "provider/model", supportsStructuredOutputs: true) };
        var latest = new[] { CreateModel(id: "provider/model", supportsStructuredOutputs: false) };

        var ex = Assert.Throws<InvalidOperationException>(() =>
            OpenRouterModelValidator.ValidateModel("provider/model", cached, latest));

        Assert.Contains("仕様変更検知", ex.Message);
    }

    [Fact]
    public void FilterModels_AppliesFreeBatchModalityStructuredOutputAndSearchFilters()
    {
        var models = new[]
        {
            CreateModel(id: "acme/free-chat", name: "Acme Free Chat", promptPricePer1M: 0m, completionPricePer1M: 0m),
            CreateModel(id: "acme/paid-chat", name: "Acme Paid Chat", promptPricePer1M: 1.0m, completionPricePer1M: 2.0m),
            CreateModel(id: "acme/free-chat:batch", name: "Acme Batch", promptPricePer1M: 0m, completionPricePer1M: 0m),
            CreateModel(id: "acme/image-gen", name: "Acme Image", isTextOutputOnly: false),
            CreateModel(id: "acme/no-schema", name: "Acme No Schema", supportsStructuredOutputs: false),
            CreateModel(id: "other/free-chat", name: "Other Model", promptPricePer1M: 0m, completionPricePer1M: 0m)
        };

        var freeOnlyResult = OpenRouterModelValidator.FilterModels(
            models,
            new OpenRouterFilterSettings { IsFreeOnly = true, SearchText = "  acme  " });

        Assert.Single(freeOnlyResult);
        Assert.Equal("acme/free-chat", freeOnlyResult[0].Id);

        var includePaidResult = OpenRouterModelValidator.FilterModels(
            models,
            new OpenRouterFilterSettings { IsFreeOnly = false, SearchText = "acme" });

        Assert.Equal(["acme/free-chat", "acme/paid-chat"], includePaidResult.Select(m => m.Id));
    }

    [Fact]
    public void OpenRouterModelDto_FromApi_ParsesPricesFlagsAndModalities()
    {
        var info = new OpenRouterModelInfo
        {
            Id = "openai/gpt-4o-mini",
            Name = "GPT-4o mini",
            ContextLength = 128000,
            Pricing = new OpenRouterPricing { Prompt = "0.00000015", Completion = "6e-7" },
            SupportedParameters = ["temperature", "structured_outputs"],
            Architecture = new OpenRouterArchitecture { OutputModalities = ["text"] }
        };

        var dto = OpenRouterModelDto.FromApi(info);

        Assert.Equal("openai/gpt-4o-mini", dto.Id);
        Assert.Equal("GPT-4o mini", dto.Name);
        Assert.Equal(128000, dto.ContextLength);
        Assert.Equal(0.15m, dto.PromptPricePer1M);
        Assert.Equal(0.6m, dto.CompletionPricePer1M);
        Assert.False(dto.IsFree);
        Assert.False(dto.IsBatch);
        Assert.True(dto.SupportsStructuredOutputs);
        Assert.True(dto.IsTextOutputOnly);
        Assert.Equal("Free", OpenRouterModelDto.FormatPrice(0m));
        Assert.Equal("0.15", OpenRouterModelDto.FormatPrice(dto.PromptPricePer1M));
    }

    [Fact]
    public void OpenRouterModelDto_FromApi_MarksMultiModalOutputAsNotTextOnly()
    {
        var info = new OpenRouterModelInfo
        {
            Id = "provider/multimodal:batch",
            Name = "Multi",
            Pricing = new OpenRouterPricing { Prompt = "0", Completion = "0" },
            Architecture = new OpenRouterArchitecture { OutputModalities = ["text", "image"] }
        };

        var dto = OpenRouterModelDto.FromApi(info);

        Assert.True(dto.IsFree);
        Assert.True(dto.IsBatch);
        Assert.False(dto.SupportsStructuredOutputs);
        Assert.False(dto.IsTextOutputOnly);
    }
}
