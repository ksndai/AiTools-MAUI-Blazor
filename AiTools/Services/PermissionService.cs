#if ANDROID
using AiTools.Components.Shared;
#endif

namespace AiTools.Services;

public interface IPermissionService
{
    /// <summary>
    /// 指定された権限の許可を非同期にリクエストします。
    /// 必要に応じて、ユーザーに理由説明や設定画面への誘導を行います。
    /// </summary>
    /// <typeparam name="T">Permissions.BasePermissionを継承した権限の種類。</typeparam>
    /// <returns>権限が許可された場合は true、それ以外は false。</returns>
    Task<bool> RequestPermissionAsync<T>(IDialogService dialogService) where T : Permissions.BasePermission, new();
}


public class PermissionService : IPermissionService
{
#if ANDROID
    // 権限と表示情報のマッピングを定義
    private static readonly Dictionary<Type, string> _permissionMap = new()
    {
        { typeof(Permissions.Microphone), "マイク" },
        { typeof(Permissions.PostNotifications), "通知" },
    };
#endif

    public async Task<bool> RequestPermissionAsync<T>(IDialogService dialogService) where T : Permissions.BasePermission, new()
    {
#if WINDOWS
        return true;
#else
        var status = await Permissions.CheckStatusAsync<T>();

        if (status == PermissionStatus.Granted)
        {
            return true;
        }

        // 辞書から情報を取得
        var friendlyName = GetPermissionInfo<T>();

        //説明
        if (Permissions.ShouldShowRationale<T>())
        {
            var parameters = new DialogParameters<PermissionConfirmDialog>
            {
                { x => x.Message, $"機能を利用するために「{friendlyName}」へのアクセス許可が必要です。" },
                { x => x.SubmitText, "OK" },
            };

            var dialog = await dialogService.ShowAsync<PermissionConfirmDialog>("権限の確認", parameters);
            var result = await dialog.Result;

            if (result?.Canceled ?? true) return false;
        }

        // リクエスト実行
        status = await Permissions.RequestAsync<T>();

        // 拒否時の誘導
        if (status == PermissionStatus.Denied)
        {
            var parameters = new DialogParameters<PermissionConfirmDialog>
            {
                { x => x.Message, $"「{friendlyName}」が許可されていないため、機能を利用できません。\n設定画面から手動で許可してください。" },
                { x => x.SubmitText, "設定を開く" },
            };

            var dialog = await dialogService.ShowAsync<PermissionConfirmDialog>("権限が拒否されました", parameters);
            var result = await dialog.Result;

            if (!(result?.Canceled ?? true))
            {
                AppInfo.Current.ShowSettingsUI();
            }
        }

        return status == PermissionStatus.Granted;
#endif
    }

#if ANDROID
    /// <summary>
    /// 辞書から情報を引く
    /// </summary>
    private static string GetPermissionInfo<T>()
    {
        // 辞書に定義があればそれを返し、なければデフォルトを返す
        return _permissionMap.TryGetValue(typeof(T), out var info) ? info : "権限";
    }
#endif
}