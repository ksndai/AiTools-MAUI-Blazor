namespace AiTools.Components;

public partial class RedirectToHome : AppComponentBase
{
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        // ホームパスにリダイレクト
        Logic.NavigateTo(AppPage.Main);
    }
}
