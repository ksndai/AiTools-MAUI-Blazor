namespace AiTools.Components.Shared;

public partial class CommentItem
{
    [Parameter, EditorRequired] public CommentData Comment { get; set; } = default!;

    [Parameter] public string? DisplayId { get; set; }
}
