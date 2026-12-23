namespace AiTools.Services;

/// <summary>
/// アプリケーションのデータディレクトリにファイルを保存する機能を提供します。
/// </summary>
public interface IAppDataFileSaver
{
    /// <summary>
    /// 指定されたファイル名とデータで、アプリのデータディレクトリにファイルを保存します。
    /// </summary>
    /// <param name="filePath">ファイルパス。</param>
    /// <param name="fileData">ファイルデータ。</param>
    Task SaveFileAsync(string filePath, byte[] fileData);
}
public class AppDataFileSaver : IAppDataFileSaver
{
    public async Task SaveFileAsync(string filePath, byte[] fileData)
    {
        // サブフォルダパスを取得
        string? targetDir = Path.GetDirectoryName(filePath);

        if (string.IsNullOrEmpty(targetDir))
        {
            throw new ArgumentException("ファイル名にはサブフォルダを含める必要があります。", nameof(filePath));
        }

        // サブフォルダが存在しない場合は作成
        if (!Directory.Exists(targetDir))
        {
            Directory.CreateDirectory(targetDir);
        }

        // ファイルにデータを書き込む
        await File.WriteAllBytesAsync(filePath, fileData);
    }
}