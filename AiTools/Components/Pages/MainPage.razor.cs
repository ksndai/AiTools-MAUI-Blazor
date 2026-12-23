namespace AiTools.Components.Pages;

public partial  class MainPage
{
    private int GridSpacing => UiStateService.CurrentBreakpoint == Breakpoint.Xs ? 1 : 4;
    protected override AppPage Page => AppPage.Main;

    /// <summary>
    /// このページのFABの表示ルールを定義します。
    /// </summary>
    protected override void ConfigureFabs()
    {
        FabManagerService.HideAll();
    }

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        if (!UiStateService.IsCheckedNotificationsPermission)
        {
            await PermissionService.RequestPermissionAsync<Permissions.PostNotifications>(DialogService);
            UiStateService.IsCheckedNotificationsPermission = true;
        }
    }
}
