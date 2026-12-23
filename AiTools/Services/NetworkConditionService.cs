namespace AiTools.Services;

/// <summary>
/// ネットワーク状態に基づく機能実行の可否判定を行うサービス。
/// </summary>
public interface INetworkConditionService
{
    /// <summary>
    /// 自動音声生成を実行するためのネットワーク条件を満たしているか確認します。
    /// 条件を満たさない場合、ログ出力と進捗通知（指定された場合）を行います。
    /// </summary>
    bool IsConditionMetForAutoAudioGeneration();
}

public class NetworkConditionService(
    IConnectivity connectivity,
    ISettingsService settingsService,
    ILogger<NetworkConditionService> logger) : INetworkConditionService
{
    public bool IsConditionMetForAutoAudioGeneration()
    {
        var settings = settingsService.GetCurrentSettings();

        // スキップしない設定の場合は回線種別に関わらず常に許可
        if (!settings.Generation.SkipAutoAudioOnMobile)
        {
            return true;
        }

        // Wi-Fi または Ethernet接続があるか確認
        bool isWifiOrEthernet = connectivity.ConnectionProfiles.Contains(ConnectionProfile.WiFi) ||
                                connectivity.ConnectionProfiles.Contains(ConnectionProfile.Ethernet);

        if (isWifiOrEthernet)
        {
            return true;
        }

        // 条件を満たさない場合の処理
        logger.LogInformation("{Message}", "モバイル回線のため音声生成をスキップします。");

        return false;
    }
}