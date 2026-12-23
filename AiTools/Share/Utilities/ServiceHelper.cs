namespace AiTools.Share.Utilities;

public static class ServiceHelper
{
    /// <summary>
    /// アプリケーションのIServiceProviderを保持します。
    /// </summary>
    public static IServiceProvider? Services => _services ?? IPlatformApplication.Current?.Services;

    private static IServiceProvider? _services;

    /// <summary>
    /// アプリ起動時にIServiceProviderを初期化します。
    /// </summary>
    /// <param name="serviceProvider">MauiAppのサービスプロバイダー。</param>
    public static void Initialize(IServiceProvider serviceProvider)
    {
        _services = serviceProvider;
    }

    /// <summary>
    /// 指定された型のサービスを取得します。未初期化時はnullを返します。
    /// </summary>
    /// <typeparam name="T">取得するサービスの型。</typeparam>
    /// <returns>解決されたサービスインスタンス。見つからない場合はnull。</returns>
    public static T? GetService<T>() where T : class
    {
        return Services?.GetService<T>();
    }

    /// <summary>
    /// 指定された型の必須サービスを取得します。未初期化または未登録時は例外を送出します。
    /// </summary>
    /// <typeparam name="T">取得するサービスの型。</typeparam>
    /// <returns>解決されたサービスインスタンス。</returns>
    public static T GetRequiredService<T>() where T : notnull
    {
        var services = Services ?? throw new InvalidOperationException("ServiceHelper が初期化されていません。");
        return services.GetRequiredService<T>();
    }
}