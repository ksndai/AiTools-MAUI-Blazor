namespace AiTools.Services.Settings;

/// <summary>
/// アプリケーション設定の読み込み、保存、検証などの管理を行うサービスのインターフェース
/// </summary>
public interface ISettingsService : IRetrySettingsProvider
{
    /// <summary>
    /// 一般設定の読み込みと機密情報マッピング定義の構築処理
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    /// 現在設定されているアプリケーション設定情報の取得処理
    /// </summary>
    AppSettings GetCurrentSettings();

    /// <summary>
    /// 設定情報の整合性検証、通常設定の保存、セキュアなキー情報の更新処理
    /// </summary>
    Task UpdateAndSaveSettingsAsync(AppSettings newSettings);

    /// <summary>
    /// OS依存の保護領域からのAPIキー等の機密情報の復元処理
    /// </summary>
    Task LoadSecretsAsync();

    /// <summary>
    /// アノテーションに基づく設定情報の妥当性検証処理
    /// </summary>
    string? Validate(AppSettings? settings = null);

    /// <summary>
    /// 内蔵音声プレイヤー使用状態の判定
    /// </summary>
    bool IsInternalPlayer { get; }

    /// <summary>
    /// 機密情報マッピング定義の取得
    /// </summary>
    IReadOnlyList<SecretBinding> SecretMaps { get; }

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
     ISecureStorage secureStorage,
     ILogger<SettingsService> logger) : ISettingsService
{
    /// <summary>
    /// 一般設定の永続化用ストレージキー
    /// </summary>
    private const string SettingsKey = StorageKeys.Settings.AppSettings;

    /// <summary>
    /// 機密情報マッピング定義の静的キャッシュ
    /// </summary>
    private static readonly IReadOnlyList<SecretBinding> _secretMaps = GenerateSecretMaps();

    /// <summary>
    /// 機密情報マッピング定義の取得
    /// </summary>
    public IReadOnlyList<SecretBinding> SecretMaps => _secretMaps;

    /// <summary>
    /// メモリ上に保持する一般設定情報のキャッシュ領域
    /// </summary>
    private volatile AppSettings _cachedSettings = new();

    /// <summary>
    /// 設定情報変更通知用イベント
    /// </summary>
    public event Func<Task>? OnSettingsChanged;

    /// <summary>
    /// 内蔵音声プレイヤー使用状態の判定
    /// </summary>
    public bool IsInternalPlayer => _cachedSettings.Playback.SelectedAudioPlayer == AudioPlayerType.Internal;

    /// <inheritdoc />
    public int RetryCount => _cachedSettings.Generation.RetryCount;

    /// <inheritdoc />
    public double RetryDelaySeconds => _cachedSettings.Generation.RetryDelaySeconds;

    /// <summary>
    /// 一般設定の読み込み処理
    /// </summary>
    public async Task InitializeAsync()
    {
        _cachedSettings = await storageService.LoadAsync<AppSettings>(SettingsKey) ?? new();

        // ログレベルの初期反映
        LogSetup.SetLogLevel(_cachedSettings.Logging.MinimumLevel);
    }

    /// <summary>
    /// 変更防止を考慮した現在設定情報のクローン取得処理
    /// </summary>
    public AppSettings GetCurrentSettings() => _cachedSettings.DeepClone();

    /// <summary>
    /// リフレクションによる機密属性プロパティの自動検出とバインディング情報の構築処理
    /// </summary>
    private static List<SecretBinding> GenerateSecretMaps()
    {
        var list = new List<SecretBinding>();

        // 階層解析を伴うプロパティ全走査処理の開始
        ScanPropertiesRecursive(typeof(AppSettings), settings => settings, "", list);

        return list;
    }

    /// <summary>
    /// クラスメタデータの階層構造に対する再帰的解析と機密属性プロパティへの動的アクセサ生成処理
    /// </summary>
    private static void ScanPropertiesRecursive(
        Type type,
        Func<AppSettings, object?> objAccessor,
        string jsonPathPrefix,
        List<SecretBinding> resultList)
    {
        foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            // 機密情報格納の対象を示す属性の判定
            var secretAttr = prop.GetCustomAttribute<SecretPropertyAttribute>();
            if (secretAttr is not null)
            {
                var keyName = secretAttr.KeyName;
                var jsonPath = $"{jsonPathPrefix}{prop.Name}";

                // リフレクションによる読み込み機能の構築
                string getter(AppSettings settings)
                {
                    var parentObj = objAccessor(settings);
                    return parentObj is null ? "" : (string?)prop.GetValue(parentObj) ?? "";
                }

                // リフレクションによる書き込み機能の構築
                void setter(AppSettings settings, string value)
                {
                    var parentObj = objAccessor(settings);
                    if (parentObj is not null)
                    {
                        prop.SetValue(parentObj, value);
                    }
                }

                // 構築したアクセサを含むマッピング定義の追加
                resultList.Add(new(keyName, setter, getter, jsonPath));
                continue;
            }

            // ネストされたクラスメンバへの再帰検証の実施
            if (prop.PropertyType.IsClass &&
                prop.PropertyType != typeof(string) &&
                !typeof(System.Collections.IEnumerable).IsAssignableFrom(prop.PropertyType))
            {
                object? nextAccessor(AppSettings settings)
                {
                    var parentObj = objAccessor(settings);
                    return parentObj is null ? null : prop.GetValue(parentObj);
                }

                ScanPropertiesRecursive(prop.PropertyType, nextAccessor, $"{jsonPathPrefix}{prop.Name}.", resultList);
            }
        }
    }

    /// <summary>
    /// セキュアストレージからの機密情報の復元とオブジェクトへの適用処理
    /// </summary>
    public async Task LoadSecretsAsync()
    {
        try
        {
            // 定義マッピングに基づく全機密情報の復元と格納
            foreach (var (key, setter, _, _) in SecretMaps)
            {
                var secretValue = await GetSecretAsync(key);
                setter(_cachedSettings, secretValue);
            }
        }
        catch
        {
            // セキュアストレージアクセス失敗時の警告ログ送出
            logger.LogWarning("SecureStorageからの機密情報読み込みに失敗しました。");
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

        try
        {
            // 定義マッピングに基づく対象プロパティ値のセキュア領域への保存
            foreach (var (key, _, getter, _) in SecretMaps)
            {
                await SaveOrRemoveSecretAsync(key, getter(newSettings));
            }
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("SecureStorageへの保存に失敗しました。", ex);
        }

        // メモリ上キャッシュの更新および一般ストレージへの保存
        _cachedSettings = newSettings;
        await storageService.SaveAsync(SettingsKey, newSettings);

        // ログレベルの即時反映
        LogSetup.SetLogLevel(newSettings.Logging.MinimumLevel);

        // 変更通知イベントの送出
        await OnSettingsChanged.InvokeEventSafelyAsync();
    }

    /// <summary>
    /// 設定値に含まれるデータアノテーション制約の再帰的検証処理
    /// </summary>
    public string? Validate(AppSettings? settings = null)
    {
        // 設定値判定対象の確定および検証結果リストの初期化
        var target = settings ?? GetCurrentSettings();
        var results = new List<ValidationResult>();

        // 全プロパティに対する再帰的検証処理の実行
        ValidateObjectRecursive(target, results);

        // 検出エラー情報のうち最初のメッセージの返却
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

/// <summary>
/// 設定情報のプロパティパスと対応するセキュアストレージのキーを結び付けるマッピング情報定義
/// </summary>
public record SecretBinding(
    string Key,
    Action<AppSettings, string> Setter,
    Func<AppSettings, string> Getter,
    string JsonPath);