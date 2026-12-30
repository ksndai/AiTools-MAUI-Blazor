namespace AiTools.Services.Settings;

/// <summary>
/// 設定データの外部出力および取り込みを定義するインターフェース
/// </summary>
public interface ISettingsTransferService
{
    /// <summary>
    /// 設定情報の外部ファイル出力
    /// </summary>
    Task<bool> ExportSettingsAsync(bool includeSecrets);

    /// <summary>
    /// 設定情報の外部共有処理
    /// </summary>
    Task<bool> ShareSettingsAsync(bool includeSecrets);

    /// <summary>
    /// 外部ファイルからの設定情報読み込み
    /// </summary>
    Task<ImportedSettingsResult> ImportSettingsAsync(Stream jsonStream);
}

/// <summary>
/// 設定データのシリアライズおよびファイル入出力を担当するサービス
/// </summary>
public class SettingsTransferService(
    ISettingsService settingsService,
    IFileSaver fileSaver,
    ISettingsIntegrityService integrityService,
    IFileShareService fileShareService) : ISettingsTransferService
{
    /// <summary>
    /// 設定内容を一時JSONファイルに出力する共通処理
    /// </summary>
    private async Task<string?> CreateSettingsExportFileAsync(bool includeSecrets)
    {
        var settings = settingsService.GetCurrentSettings();
        var options = includeSecrets ? AppJsonSerializerOptions.TransferWithSecrets : AppJsonSerializerOptions.Transfer;
        var jsonString = JsonSerializer.Serialize(settings, options);

        if (string.IsNullOrEmpty(jsonString))
        {
            return null;
        }

        var fileName = TransferFileConstants.GetSettingsExportFileName(DateTime.Now.ToFileNameString());
        var tempFilePath = Path.Combine(FileSystem.CacheDirectory, fileName);

        await using (var fileStream = FileStreamFactory.CreateAsyncWriter(tempFilePath))
        await using (var writer = new StreamWriter(fileStream, Encoding.UTF8))
        {
            await writer.WriteAsync(jsonString);
        }

        return tempFilePath;
    }

    /// <summary>
    /// 設定内容のJSONファイル出力処理
    /// </summary>
    public async Task<bool> ExportSettingsAsync(bool includeSecrets)
    {
        var tempFilePath = await CreateSettingsExportFileAsync(includeSecrets);
        if (string.IsNullOrEmpty(tempFilePath))
        {
            return false;
        }

        try
        {
            await using var stream = FileStreamFactory.CreateAsyncReader(tempFilePath);
            var fileName = Path.GetFileName(tempFilePath);

            // デバイスへの書き出し実行
            var result = await fileSaver.SaveToDownloadsAsync(fileName, stream);

            if (result.IsSuccessful)
            {
                AppLog.Information($"設定をエクスポートしました (機密情報含む: {includeSecrets})");
            }

            return result.IsSuccessful;
        }
        finally
        {
            FileHelper.DeleteFileSafe(tempFilePath);
        }
    }

    /// <summary>
    /// 設定内容の外部共有処理
    /// </summary>
    public async Task<bool> ShareSettingsAsync(bool includeSecrets)
    {
        var tempFilePath = await CreateSettingsExportFileAsync(includeSecrets);
        if (string.IsNullOrEmpty(tempFilePath))
        {
            return false;
        }

        var shared = await fileShareService.ShareFileAsync(tempFilePath, "設定の共有", "application/json");
        if (shared)
        {
            AppLog.Information($"設定を共有しました (機密情報含む: {includeSecrets})");
        }
        return shared;
    }

    /// <summary>
    /// 外部ファイルからの設定オブジェクト生成処理
    /// </summary>
    public async Task<ImportedSettingsResult> ImportSettingsAsync(Stream jsonStream)
    {
        var newSettings = await JsonSerializer.DeserializeAsync<AppSettings>(
            jsonStream, AppJsonSerializerOptions.TransferWithSecrets)
            ?? throw new InvalidOperationException("設定の読み込みに失敗しました。");

        // null が明示記述された場合の安全化
        foreach (var field in AppSettings.SecretFields)
        {
            if (field.Getter(newSettings) is null)
            {
                field.Setter(newSettings, "");
            }
        }

        // インポートJSONに履歴が含まれない場合（機密除外エクスポート等）は現行履歴を維持
        newSettings.SecretHistories ??= [];
        if (newSettings.SecretHistories.Count == 0)
        {
            newSettings.SecretHistories = settingsService.GetCurrentSettings().SecretHistories;
        }

        // 実行環境におけるモデル有効性の検証
        var clearedItems = integrityService.ValidateAndClearImportedModels(newSettings);

        AppLog.Information("設定をインポートしました。");
        return new ImportedSettingsResult(newSettings, clearedItems);
    }
}

/// <summary>
/// 設定ファイルのインポート結果
/// </summary>
public record ImportedSettingsResult(
    AppSettings Settings,
    List<string> ClearedItems);
