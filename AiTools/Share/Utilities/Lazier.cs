namespace AiTools.Share.Utilities;

/// <summary>
/// Microsoft.Extensions.DependencyInjection で Lazy{T} を自動解決するためのヘルパークラス
/// </summary>
public class Lazier<T>(IServiceProvider provider) : Lazy<T>(provider.GetRequiredService<T>) where T : notnull;