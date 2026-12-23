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
    Task<(AppSettings Settings, List<string> ClearedItems)> ImportSettingsAsync(Stream jsonStream);
}

/// <summary>
/// 設定データのシリアライズおよびファイル入出力を担当するサービス
/// </summary>
public class SettingsTransferService(
    ISettingsService settingsService,
    IFileSaver fileSaver,
    ISecureStorage secureStorage,
    ISettingsIntegrityService integrityService,
    IFileShareService fileShareService) : ISettingsTransferService
{
    /// <summary>
    /// 設定内容を一時JSONファイルに出力する共通処理
    /// </summary>
    private async Task<string?> CreateSettingsExportFileAsync(bool includeSecrets)
    {
        var settings = settingsService.GetCurrentSettings();
        var secretMaps = settingsService.SecretMaps;

        // 基礎データのノード変換
        var jsonNode = JsonSerializer.SerializeToNode(settings, AppJsonSerializerOptions.Transfer) as JsonObject;

        // 機密情報の付与処理
        if (jsonNode is not null && includeSecrets)
        {
            var historyNode = new JsonObject();
            foreach (var (key, _, getter, jsonPath) in secretMaps)
            {
                // 現在値の注入
                InjectValueToJson(jsonNode, jsonPath, getter(settings));

                // 履歴情報の取得と格納
                var hJson = await secureStorage.GetAsync(SettingsConstants.GetHistoryStorageKey(key));
                if (!string.IsNullOrEmpty(hJson))
                {
                    historyNode[key] = JsonNode.Parse(hJson);
                }
            }

            // 履歴情報の追加
            if (historyNode.Count > 0)
            {
                jsonNode[SettingsConstants.SecretHistoriesJsonKey] = historyNode;
            }
        }

        // 文字列変換および妥当性確認
        var jsonString = jsonNode?.ToJsonString(AppJsonSerializerOptions.Transfer);
        if (string.IsNullOrEmpty(jsonString))
        {
            return null;
        }

        var fileName = $"AiTools_Settings_{DateTime.Now.ToFileNameString()}.json";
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

        return await fileShareService.ShareFileAsync(tempFilePath, "設定の共有", "application/json");
    }

    /// <summary>
    /// 外部ファイルからの設定オブジェクト生成処理
    /// </summary>
    public async Task<(AppSettings Settings, List<string> ClearedItems)> ImportSettingsAsync(Stream jsonStream)
    {
        var secretMaps = settingsService.SecretMaps;
        // 入力データの読み取り
        using var reader = new StreamReader(jsonStream);
        var jsonString = await reader.ReadToEndAsync();

        // データの解析と構造検証
        var jsonNode = JsonNode.Parse(jsonString);
        if (jsonNode is not JsonObject jsonObj)
        {
            throw new InvalidOperationException("JSONフォーマットが無効です。");
        }

        // 基本プロパティのデシリアライズ
        var newSettings = JsonSerializer.Deserialize<AppSettings>(jsonString, AppJsonSerializerOptions.Transfer) ??
            throw new InvalidOperationException("設定の読み込みに失敗しました。");

        // 履歴情報ノードの参照
        jsonObj.TryGetPropertyValue(SettingsConstants.SecretHistoriesJsonKey, out var historyNode);

        // 機密情報の反映処理
        foreach (var (key, setter, _, jsonPath) in secretMaps)
        {
            // 現在値の抽出と反映
            var val = ExtractValueFromJson(jsonObj, jsonPath);
            if (val is not null)
            {
                setter(newSettings, val);
            }

            // 履歴情報のセキュアストレージ保存
            if (historyNode is JsonObject historyObj && historyObj.TryGetPropertyValue(key, out var hNode) && hNode is JsonArray hArray)
            {
                var histories = hArray.Deserialize<List<string>>();
                if (histories is not null)
                {
                    var historyKey = SettingsConstants.GetHistoryStorageKey(key);
                    await secureStorage.SetAsync(historyKey, JsonSerializer.Serialize(histories));
                }
            }
        }

        // 実行環境におけるモデル有効性の検証
        var clearedItems = integrityService.ValidateAndClearImportedModels(newSettings);

        return (newSettings, clearedItems);
    }

    /// <summary>
    /// JSON構造の階層パスに基づいた値の書き込み処理
    /// </summary>
    private static void InjectValueToJson(JsonObject root, string path, string value)
    {
        // パスの分解と走査
        var segments = path.Split('.');
        JsonObject current = root;

        for (int i = 0; i < segments.Length - 1; i++)
        {
            var segment = segments[i];

            // キーの名称不一致を許容した階層の検索
            var existingKey = current.Select(x => x.Key)
                                     .FirstOrDefault(k => string.Equals(k, segment, StringComparison.OrdinalIgnoreCase));

            if (existingKey is not null && current[existingKey] is JsonObject existingObj)
            {
                current = existingObj;
            }
            else
            {
                // 不足している中間階層の構築
                var newObj = new JsonObject();
                current[segment] = newObj;
                current = newObj;
            }
        }

        // 値の最終的な格納
        current[segments.Last()] = value;
    }

    /// <summary>
    /// JSON構造の階層パスからの値の抽出処理
    /// </summary>
    private static string? ExtractValueFromJson(JsonObject root, string path)
    {
        // パスの分解と走査
        var segments = path.Split('.');
        JsonNode? current = root;

        foreach (var segment in segments)
        {
            if (current is JsonObject obj)
            {
                // キーの名称不一致を許容した検索
                var key = obj.Select(x => x.Key)
                             .FirstOrDefault(k => string.Equals(k, segment, StringComparison.OrdinalIgnoreCase));

                if (key is not null)
                {
                    current = obj[key];
                }
                else
                {
                    return null;
                }
            }
            else
            {
                return null;
            }
        }

        return current?.GetValue<string>();
    }
}
