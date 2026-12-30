namespace AiTools.Components.Pages;

public partial class MainPage
{
    protected override async Task OnInitializedAsync()
    {
        if (!UiStateService.IsCheckedNotificationsPermission)
        {
            await PermissionService.RequestPermissionAsync<Permissions.PostNotifications>(DialogService);
            UiStateService.IsCheckedNotificationsPermission = true;
        }
    }
}
