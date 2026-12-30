namespace AiTools.Services.Settings;

/// <summary>
/// アプリケーション設定の読み込み、保存、検証などの管理を行うサービスのインターフェース
/// </summary>
public interface ISettingsService : IAppSettingsProvider
{
    /// <summary>
    /// 一般設定の読み込み処理
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    /// 設定情報の整合性検証、通常設定の保存、セキュアなキー情報の更新処理
    /// </summary>
    Task UpdateAndSaveSettingsAsync(AppSettings newSettings);

    /// <summary>
    /// OS依存の保護領域からのAPIキー等の機密情報の復元処理
    /// </summary>
    Task LoadSecretsAsync();

    /// <summary>
    /// 現在の設定に対する検証エラーメッセージ（問題なければ null）
    /// </summary>
    string? ValidationError { get; }

    /// <summary>
    /// 設定情報変更時の通知イベント
    /// </summary>
    event Func<Task>? OnSettingsChanged;
}

/// <summary>
/// アプリケーション設定の永続化、セキュアな機密情報管理、整合性検証を提供するサービスの実装
/// </summary>
public class SettingsService(
     IStorageService storageService,
     ISecureStorage secureStorage) : ISettingsService
{
    /// <summary>
    /// 一般設定の永続化用ストレージキー
    /// </summary>
    private const string SettingsKey = StorageKeys.Settings.AppSettings;

    /// <summary>
    /// メモリ上に保持する一般設定情報のキャッシュ領域
    /// </summary>
    private AppSettings _cachedSettings = new();

    /// <summary>
    /// 設定情報変更通知用イベント
    /// </summary>
    public event Func<Task>? OnSettingsChanged;

    /// <summary>
    /// 現在の設定に対する検証エラーメッセージ
    /// </summary>
    public string? ValidationError { get; private set; }

    /// <summary>
    /// 一般設定の読み込み処理
    /// </summary>
    public async Task InitializeAsync()
    {
        var loaded = await storageService.LoadAsync<AppSettings>(SettingsKey) ?? new();
        _cachedSettings = loaded;
        ValidationError = Validate(loaded);

        LogSetup.SetLogLevel(loaded.Logging.MinimumLevel);
    }

    /// <summary>
    /// 変更防止を考慮した現在設定情報のクローン取得処理
    /// </summary>
    public AppSettings GetCurrentSettings() => _cachedSettings.DeepClone();

    /// <summary>
    /// セキュアストレージからの機密情報の復元とオブジェクトへの適用処理
    /// </summary>
    public async Task LoadSecretsAsync()
    {
        // キャッシュを直接書き換えず、クローンへ反映してから一括差し替えする
        var updated = _cachedSettings.DeepClone();
        try
        {
            foreach (var field in AppSettings.SecretFields)
            {
                var secretValue = await GetSecretAsync(field.Key);
                field.Setter(updated, secretValue);

                var historyJson = await secureStorage.GetAsync(SettingsConstants.GetHistoryStorageKey(field.Key));
                if (!string.IsNullOrEmpty(historyJson))
                {
                    try
                    {
                        var histories = JsonSerializer.Deserialize<List<string>>(historyJson);
                        if (histories is { Count: > 0 })
                        {
                            updated.SecretHistories[field.Key] = histories;
                        }
                    }
                    catch (Exception ex)
                    {
                        AppLog.Warning(ex, $"APIキー履歴の読み込みに失敗しました: {field.Key}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            AppLog.Warning(ex, "SecureStorageからの機密情報読み込みに失敗しました。");
        }
        finally
        {
            _cachedSettings = updated;
            ValidationError = Validate(updated);
        }
    }

    /// <summary>
    /// 設定値の妥当性検証の実施、機密情報の保護保存、一般設定の永続化を伴う更新処理
    /// </summary>
    public async Task UpdateAndSaveSettingsAsync(AppSettings newSettings)
    {
        // 設定オブジェクト全体の妥当性判定
        var validationError = Validate(newSettings);
        if (validationError is not null)
        {
            throw new InvalidOperationException(validationError);
        }

        // 呼び出し元の後続変更によるキャッシュ汚染を防ぐためスナップショットを作成
        var snapshot = newSettings.DeepClone();

        try
        {
            foreach (var field in AppSettings.SecretFields)
            {
                await SaveOrRemoveSecretAsync(field.Key, field.Getter(snapshot));

                var historyKey = SettingsConstants.GetHistoryStorageKey(field.Key);
                if (snapshot.SecretHistories.TryGetValue(field.Key, out var histories) && histories.Count > 0)
                {
                    await secureStorage.SetAsync(historyKey, JsonSerializer.Serialize(histories));
                }
                else
                {
                    snapshot.SecretHistories.Remove(field.Key);
                    secureStorage.Remove(historyKey);
                }
            }
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("SecureStorageへの保存に失敗しました。", ex);
        }

        // 一般ストレージへの保存後にメモリ上キャッシュを更新
        await storageService.SaveAsync(SettingsKey, snapshot);
        _cachedSettings = snapshot;
        ValidationError = null;

        LogSetup.SetLogLevel(snapshot.Logging.MinimumLevel);
        AppLog.Information($"設定を保存しました (ログレベル: {snapshot.Logging.MinimumLevel})");

        await OnSettingsChanged.InvokeEventSafelyAsync();
    }

    /// <summary>
    /// 設定値に含まれるデータアノテーション制約の再帰的検証処理
    /// </summary>
    private static string? Validate(AppSettings target)
    {
        var results = new List<ValidationResult>();
        ValidateObjectRecursive(target, results);
        return results.FirstOrDefault()?.ErrorMessage;
    }

    /// <summary>
    /// 検証属性に基づく指定オブジェクトの全プロパティに対する再帰的検証の実行処理
    /// </summary>
    private static void ValidateObjectRecursive(object obj, List<ValidationResult> results)
    {
        if (obj is null)
        {
            return;
        }

        // 対象インスタンスの検証アノテーションチェック
        var context = new ValidationContext(obj);
        Validator.TryValidateObject(obj, context, results, true);

        // リフレクションによる全パブリックプロパティの走査
        var properties = obj.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
        foreach (var prop in properties)
        {
            if (prop.GetIndexParameters().Length > 0)
            {
                continue;
            }

            // 基本データ型等の走査不要なプロパティ型のスキップ処理
            if (prop.PropertyType == typeof(string) ||
                prop.PropertyType.IsValueType ||
                prop.PropertyType.IsPrimitive)
            {
                continue;
            }

            // プロパティ値の検証対象データの抽出
            var value = prop.GetValue(obj);

            // コレクション型を含む参照型オブジェクトの再帰的検証処理の実行
            if (value is not null && value.GetType().IsClass)
            {
                if (value is System.Collections.IEnumerable enumerable)
                {
                    foreach (var item in enumerable)
                    {
                        if (item is not null && item.GetType().IsClass && item is not string)
                        {
                            ValidateObjectRecursive(item, results);
                        }
                    }
                }
                else
                {
                    ValidateObjectRecursive(value, results);
                }
            }
        }
    }

    /// <summary>
    /// セキュアストレージからの鍵に対応する機密情報の非同期取得処理
    /// </summary>
    private async Task<string> GetSecretAsync(string key)
    {
        return await secureStorage.GetAsync(key) ?? "";
    }

    /// <summary>
    /// 値の有効状態に応じた機密情報のセキュア永続化または項目削除処理
    /// </summary>
    private async Task SaveOrRemoveSecretAsync(string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            // セキュア領域への機密情報の保存処理
            await secureStorage.SetAsync(key, value);
        }
        else
        {
            // セキュア領域からの項目自体の一意削除処理
            secureStorage.Remove(key);
        }
    }
}
