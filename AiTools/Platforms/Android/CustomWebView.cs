using Android.Webkit;

namespace AiTools.Platforms.Android;

/// <summary>
/// WebView の制御を拡張するためのカスタム WebChromeClient の実装
/// </summary>
public class CustomWebChromeClient : WebChromeClient
{
    /// <summary>
    /// WebView 内での権限要求に対する許可処理
    /// </summary>
    public override void OnPermissionRequest(PermissionRequest? request)
    {
        if (request is null)
        {
            return;
        }

        if (request.Origin?.Host != "0.0.0.1")
        {
            request.Deny();
            return;
        }

        var resources = request.GetResources();
        if (resources is not null && resources.Contains(PermissionRequest.ResourceAudioCapture))
        {
            request.Grant([PermissionRequest.ResourceAudioCapture]);
        }
        else
        {
            request.Deny();
        }
    }
}
