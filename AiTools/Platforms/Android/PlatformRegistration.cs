using Android.Views;
using Microsoft.AspNetCore.Components.WebView.Maui;

namespace AiTools.Platforms.Android;

public static class PlatformRegistration
{
    private static readonly CustomWebChromeClient _chromeClient = new();

    public static MauiAppBuilder ConfigurePlatformServices(this MauiAppBuilder builder)
    {
        // プラットフォーム固有のコントロール操作の定義
        BlazorWebViewHandler.BlazorWebViewMapper.AppendToMapping("CustomWebChromeClient", (handler, view) =>
        {
            handler.PlatformView.SetWebChromeClient(_chromeClient);
        });

        return builder;
    }
}
