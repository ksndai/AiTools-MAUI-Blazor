namespace AiTools.Services;

/// <summary>
/// 履歴および音声アーカイブの転送管理インターフェース
/// </summary>
public interface IHistoryTransferService
{
    /// <summary>
    /// 全履歴データのZIP形式エクスポート
    /// </summary>
    Task<string?> ExportHistoryToZipAsync(bool includeAudio, int maxCount);

    /// <summary>
    /// 履歴データの共有処理
    /// </summary>
    Task<bool> ShareHistoryAsync(bool includeAudio, int maxCount);

    /// <summary>
    /// ZIPファイルからの履歴データの復元
    /// </summary>
    Task<int> ImportHistoryFromZipAsync(Stream zipStream);
}

/// <summary>
/// 履歴と関連バイナリデータの入出力処理の実装クラス
/// </summary>
public class HistoryTransferService(
    IAudioFileManager audioFileManager,
    IHistoryService dbService,
    IFileShareService fileShareService,
    ILogger<HistoryTransferService> logger) : IHistoryTransferService
{
    /// <summary>
    /// アーカイブ内のJSONファイル名
    /// </summary>
    private const string ExportJsonFileName = "history.json";

    /// <summary>
    /// アーカイブ内の音声格納フォルダ名
    /// </summary>
    private const string ExportAudioFolderName = "audio";

    /// <summary>
    /// 履歴データと音声ファイルを含むアーカイブの作成
    /// </summary>
    public async Task<string?> ExportHistoryToZipAsync(bool includeAudio, int maxCount)
    {
        // エクスポート対象データの取得
        var histories = await dbService.GetHistoriesForExportAsync(maxCount);
        if (histories.Count == 0)
        {
            return null;
        }

        // 転送用オブジェクトへの変換およびパス生成
        var bundle = new HistoryBundleDto { Histories = [.. histories.Select(s => s.ToExportDto())] };
        var jsonString = JsonSerializer.Serialize(bundle, AppJsonSerializerOptions.Transfer);
        var tempZipPath = Path.Combine(FileSystem.CacheDirectory, $"AiTools_History_{Guid.NewGuid()}.zip");

        // ZIPアーカイブの生成処理
        await using var fileStream = FileStreamFactory.CreateAsyncWriter(tempZipPath);
        await using var archive = await ZipArchiveFactory.CreateAsync(fileStream, ZipArchiveMode.Create);
        {
            // アーカイブ内へのメタデータ出力
            var jsonEntry = archive.CreateEntry(ExportJsonFileName, CompressionLevel.Optimal);
            using (var entryStream = jsonEntry.Open())
            using (var writer = new StreamWriter(entryStream, Encoding.UTF8))
            {
                await writer.WriteAsync(jsonString);
            }

            // 音声バイナリデータの収集とアーカイブ追加
            if (includeAudio)
            {
                // 関連するすべての音声IDの抽出
                var audioIds = histories.SelectMany(s => s.AudioReferences.Select(a => a.AudioCacheId)).Distinct();

                foreach (var id in audioIds)
                {
                    var exportFilePath = $"{ExportAudioFolderName}/{id}{AudioConstants.Paths.CacheExtension}";
                    await audioFileManager.ExportAudioToZipAsync(id, archive, exportFilePath);
                }
            }
        }
        return tempZipPath;
    }

    /// <summary>
    /// 履歴データの共有処理
    /// </summary>
    public async Task<bool> ShareHistoryAsync(bool includeAudio, int maxCount)
    {
        var zipPath = await ExportHistoryToZipAsync(includeAudio, maxCount);
        if (string.IsNullOrEmpty(zipPath))
        {
            return false;
        }

        return await fileShareService.ShareFileAsync(zipPath, "履歴の共有", "application/zip");
    }

    /// <summary>
    /// アーカイブからのデータ復元および物理ファイルの配置
    /// </summary>
    public async Task<int> ImportHistoryFromZipAsync(Stream zipStream)
    {
        // アーカイブの展開とメタデータの存在確認
        await using var archive = await ZipArchiveFactory.CreateAsync(zipStream, ZipArchiveMode.Read);
        var jsonEntry = archive.GetEntry(ExportJsonFileName)
            ?? throw new InvalidOperationException("ZIPファイル内に履歴データが見つかりません。");

        // 履歴情報のデシリアライズ処理
        HistoryBundleDto? bundle;
        using (var entryStream = jsonEntry.Open())
        {
            bundle = await JsonSerializer.DeserializeAsync<HistoryBundleDto>(entryStream, AppJsonSerializerOptions.Transfer);
        }
        if (bundle?.Histories is null || bundle.Histories.Count == 0)
        {
            return 0;
        }

        // 重複チェック用の既存データID取得
        var (existingSIds, existingAIds) = await dbService.GetExistingIdsAsync();

        // 差分データ抽出およびエンティティ変換
        var newAudioEntries = new Dictionary<Guid, AudioCache>();
        var historiesToInsert = new List<History>();

        foreach (var dto in bundle.Histories)
        {
            // 既存データのスキップ判定
            if (existingSIds.Contains(dto.Id))
            {
                continue;
            }

            // 内部モデルへのマッピング
            var history = dto.ToEntity(existingAIds, newAudioEntries);
            historiesToInsert.Add(history);
        }

        if (historiesToInsert.Count == 0)
        {
            return 0;
        }

        // 物理音声ファイルのストレージ展開
        var cacheDir = AudioPathHelper.GetCacheDirectory();
        if (!Directory.Exists(cacheDir))
        {
            Directory.CreateDirectory(cacheDir);
        }

        var importedAudioIds = new List<Guid>();
        string audioFolderPrefix = $"{ExportAudioFolderName}/";

        try
        {
            foreach (var entry in archive.Entries.Where(e => e.FullName.StartsWith(audioFolderPrefix)))
            {
                var fileName = Path.GetFileNameWithoutExtension(entry.Name);
                if (Guid.TryParse(fileName, out var audioId) &&
                    newAudioEntries.ContainsKey(audioId) &&
                    AudioPathHelper.FindOpusPath(audioId) is null)
                {
                    await audioFileManager.ImportAudioFromZipAsync(entry, audioId);
                    importedAudioIds.Add(audioId);
                }
            }

            // データベースへの一括書き込み処理
            await dbService.BulkInsertAsync(historiesToInsert, newAudioEntries);
        }
        catch
        {
            foreach (var audioId in importedAudioIds)
            {
                try
                {
                    audioFileManager.DeletePhysicalFiles(audioId);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "ロールバック時の物理音声ファイル削除に失敗しました。ID: {AudioId}", audioId);
                }
            }
            throw;
        }

        return historiesToInsert.Count;
    }
}