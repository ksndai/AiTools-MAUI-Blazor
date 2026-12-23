namespace AiTools.Services.Gemini;

/// <summary>
/// 音声からのテキスト変換機能を提供するインターフェース
/// </summary>
public interface ISttEngine
{
    /// <summary>
    /// 音声データの文字起こし処理
    /// </summary>
    Task<string> TranscribeAsync(SttGenerationRequest request, CancellationToken token);
}

/// <summary>
/// Gemini APIを利用した音声文字起こし機能の実装クラス
/// </summary>
public class GeminiSttEngine(IGeminiService geminiService) : ISttEngine
{
    /// <summary>
    /// 音声データの文字起こし処理
    /// </summary>
    public Task<string> TranscribeAsync(SttGenerationRequest request, CancellationToken token)
    {
        return geminiService.TranscribeAudioAsync(request, token);
    }
}