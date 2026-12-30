namespace AiTools.Components;

public partial class RedirectToHome
{
    protected override void OnInitialized()
    {
        Logic.NavigateTo(AppPage.Main);
    }
}
