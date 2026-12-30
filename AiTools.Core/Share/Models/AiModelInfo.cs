namespace AiTools.Core.Share.Models;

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
