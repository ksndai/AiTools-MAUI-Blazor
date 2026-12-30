namespace AiTools.Components.Shared;

public partial class CommentListView
{
    [Parameter, EditorRequired]
    public List<CommentData>? Comments { get; set; } = [];
}
