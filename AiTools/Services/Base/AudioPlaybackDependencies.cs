namespace AiTools.Services.Base;

/// <summary>
/// 音声再生サービスで必要となる依存関係を保持するコンテナクラス
/// </summary>
public class AudioPlaybackDependencies(
    ISettingsService settingsService,
    ILocalNotificationService localNotificationService)
{
    public ISettingsService SettingsService { get; } = settingsService;
    public ILocalNotificationService LocalNotificationService { get; } = localNotificationService;
}
