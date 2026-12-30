namespace AiTools.Services.Workflow;

/// <summary>
/// ワークフローの進捗および完了結果の通知管理クラス
/// </summary>
public class WorkflowNotifier(
    ILocalNotificationService osNotificationService) : IWorkflowNotifier
{
    public IReadOnlyDictionary<WorkflowKey, WorkflowDisplayMessage> DisplayMessages { get; private set; } =
        new Dictionary<WorkflowKey, WorkflowDisplayMessage>();

    public event Func<Task>? OnProgressChanged;

    public event Func<WorkflowResultEventArgs, Task>? OnResultNotified;

    public void UpdateDisplayMessages(IReadOnlyDictionary<WorkflowKey, WorkflowDisplayMessage> messages)
    {
        var previous = DisplayMessages;
        DisplayMessages = messages;

#if ANDROID
        if (messages.Keys.Any(k => !previous.ContainsKey(k)))
        {
            StartAndroidService();
        }
#endif

        _ = OnProgressChanged.InvokeEventSafelyAsync();
    }

    public async Task NotifyResultAsync(WorkflowResultEventArgs args)
    {
        if (args.ResultType == WorkflowResultType.Success)
        {
            await osNotificationService.ShowNowAsync(
                "完了",
                args.Message,
                NotificationIds.WorkflowResultId,
                new NotificationOptions { IconType = NotificationIconType.Success, Payload = CreatePayload(args.Key) });
        }
        else if (args.ResultType == WorkflowResultType.Error)
        {
            await osNotificationService.ShowNowAsync(
                "失敗",
                args.Message,
                NotificationIds.WorkflowResultId,
                new NotificationOptions { IconType = NotificationIconType.Failure, Payload = CreatePayload(args.Key) });
        }

        await OnResultNotified.InvokeEventSafelyAsync(args);
    }

#if ANDROID
    private static void StartAndroidService()
    {
        try
        {
            var context = Android.App.Application.Context;
            var intent = new Android.Content.Intent(context, typeof(WorkflowForegroundService));
            context.StartForegroundService(intent);
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, "Android通知サービスの起動に失敗しました。");
        }
    }
#endif

    private static string CreatePayload(WorkflowKey key) =>
        JsonSerializer.Serialize(new NavigationPayload(key.Page, key.Id));
}
