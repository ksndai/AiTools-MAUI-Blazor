namespace AiTools.Core.Services;

/// <summary>
/// Geminiモデルの用途別フィルタリングおよび利用可否判定ロジック
/// </summary>
public static class GeminiModelFilter
{
    /// <summary>
    /// テキスト生成用途から除外する特殊モデルのキーワード
    /// </summary>
    private static readonly string[] ExcludedModelKeywords =
    [
        "omni",         // 双方向対話用モデル (gemini-omni-...)
        "live",         // Live API (双方向ストリーミング用)
        "native-audio", // 音声対話専用モデル
        "tts",          // 音声合成モデル (gemini-3.8-flash-tts など)
        "image",        // 画像生成モデル (gemini-2.5-flash-image 等)
        "banana",       // 画像生成モデルのコードネーム (nano-banana-...)
        "transcribe",   // 文字起こし専用モデル (gemini-3.5-transcribe)
        "embedding",    // ベクトル埋め込みモデル
        "computer-use", // PC自動操作用
        "robotics",     // ロボティクス用
        "customtools",  // ツール特化型
        "exp"           // 実験的モデル
    ];

    /// <summary>
    /// テキスト生成用途に適合するモデルの抽出
    /// </summary>
    public static List<AiModelInfo> GetTextGenerationModels(IEnumerable<AiModelInfo> models)
    {
        return [.. models.Where(model =>
        {
            var id = model.Id;

            bool isGemini = id.Contains("gemini", StringComparison.OrdinalIgnoreCase);
            bool supportsGenerateContent = SupportsGenerateContentMethod(model);
            bool isExcluded = ExcludedModelKeywords.Any(k => id.Contains(k, StringComparison.OrdinalIgnoreCase));

            return isGemini && supportsGenerateContent && !isExcluded;
        })];
    }

    /// <summary>
    /// 音声合成機能に対応したモデルの抽出
    /// </summary>
    public static List<AiModelInfo> GetTtsModels(IEnumerable<AiModelInfo> models)
    {
        return [.. models.Where(model =>
            model.DisplayName.Contains("tts", StringComparison.OrdinalIgnoreCase) &&
            SupportsGenerateContentMethod(model)
        )];
    }

    /// <summary>
    /// 音声文字起こし機能に対応したモデルの抽出
    /// </summary>
    public static List<AiModelInfo> GetSttModels(IEnumerable<AiModelInfo> models)
    {
        return [.. models.Where(model =>
            model.DisplayName.Contains("transcribe", StringComparison.OrdinalIgnoreCase) &&
            SupportsGenerateContentMethod(model)
        )];
    }

    /// <summary>
    /// 識別子または表示名に基づくモデルの存在確認
    /// </summary>
    public static bool IsModelAvailable(IReadOnlyCollection<AiModelInfo> models, string? modelName)
    {
        if (string.IsNullOrWhiteSpace(modelName) || models.Count == 0)
        {
            return false;
        }

        return models.Any(m =>
            string.Equals(m.Id, modelName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(m.Name, modelName, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// モデルがgenerateContentメソッドをサポートしているかどうかの判定
    /// </summary>
    private static bool SupportsGenerateContentMethod(AiModelInfo model)
    {
        return model.SupportedGenerationMethods is null ||
            model.SupportedGenerationMethods.Any(m => string.Equals(m, "generateContent", StringComparison.OrdinalIgnoreCase));
    }
}
