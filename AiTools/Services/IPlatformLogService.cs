namespace AiTools.Services;

public interface IPlatformLogService
{
    /// <summary>
    /// OS固有のログを取得する
    /// </summary>
    Task<string> GetDeviceSystemLogAsync(int lineCount);
}
