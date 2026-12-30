namespace AiTools.Core.Services.Gemini;

/// <summary>
/// Gemini Interactions API のリクエストデータ
/// </summary>
public class InteractionRequest
{
    /// <summary>
    /// モデルID (例: "gemini-2.5-flash", "gemini-3.5-transcribe")
    /// </summary>
    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;

    /// <summary>
    /// 入力データリスト (テキスト、メディアURI、ファイル等)
    /// </summary>
    [JsonPropertyName("input")]
    public List<InteractionInputItem> Input { get; set; } = [];

    /// <summary>
    /// システムプロンプト・指示
    /// </summary>
    [JsonPropertyName("system_instruction")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? SystemInstruction { get; set; }

    /// <summary>
    /// レスポンス形式・構造化出力 (JSON Schema 等) の設定
    /// </summary>
    [JsonPropertyName("response_format")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public InteractionResponseFormat? ResponseFormat { get; set; }

    /// <summary>
    /// 直前のInteraction ID (マルチターン会話の履歴引き継ぎ用)
    /// </summary>
    [JsonPropertyName("previous_interaction_id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? PreviousInteractionId { get; set; }

    /// <summary>
    /// 生成パラメータ設定
    /// </summary>
    [JsonPropertyName("generation_config")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public InteractionGenerationConfig? GenerationConfig { get; set; }

    /// <summary>
    /// 利用するツールリスト (Google検索など)
    /// </summary>
    [JsonPropertyName("tools")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<Tool>? Tools { get; set; }

    /// <summary>
    /// サーバー側での履歴保存フラグ (APIデフォルトは true。ステートレス運用の場合は false を指定)
    /// </summary>
    [JsonPropertyName("store")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Store { get; set; } = false;

    /// <summary>
    /// ストリーミングの有効化フラグ
    /// </summary>
    [JsonPropertyName("stream")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Stream { get; set; }
}

/// <summary>
/// Interactions API の SSE ストリーミングイベント
/// </summary>
public class InteractionStreamEvent
{
    /// <summary>
    /// イベント種別
    /// </summary>
    [JsonPropertyName("event_type")]
    public string? EventType { get; set; }

    /// <summary>
    /// イベントのインデックス
    /// </summary>
    [JsonPropertyName("index")]
    public int? Index { get; set; }

    /// <summary>
    /// ストリーミング増分データ
    /// </summary>
    [JsonPropertyName("delta")]
    public InteractionStreamDelta? Delta { get; set; }

    /// <summary>
    /// ステップ情報
    /// </summary>
    [JsonPropertyName("step")]
    public InteractionStep? Step { get; set; }

    /// <summary>
    /// インタラクション情報
    /// </summary>
    [JsonPropertyName("interaction")]
    public InteractionResponse? Interaction { get; set; }

    /// <summary>
    /// エラー詳細情報
    /// </summary>
    [JsonPropertyName("error")]
    public InteractionError? Error { get; set; }
}

/// <summary>
/// ストリーミング増分データ
/// </summary>
public class InteractionStreamDelta
{
    /// <summary>
    /// コンテンツ種別
    /// </summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    /// <summary>
    /// テキストデータ
    /// </summary>
    [JsonPropertyName("text")]
    public string? Text { get; set; }

    /// <summary>
    /// 単語・話者等のアノテーション情報
    /// </summary>
    [JsonPropertyName("annotations")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<InteractionAnnotation>? Annotations { get; set; }

    /// <summary>
    /// ネストされたコンテンツ詳細
    /// </summary>
    [JsonPropertyName("content")]
    public InteractionStepContent? Content { get; set; }

    /// <summary>
    /// 音声バイナリデータ (Base64文字列)
    /// </summary>
    [JsonPropertyName("data")]
    public string? Data { get; set; }

    /// <summary>
    /// MIMEタイプ
    /// </summary>
    [JsonPropertyName("mime_type")]
    public string? MimeType { get; set; }
}

/// <summary>
/// Interactions API の入力コンテンツ項目
/// </summary>
public class InteractionInputItem
{
    /// <summary>
    /// 入力タイプ ("text", "audio", "video", "image" など)
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = "text";

    /// <summary>
    /// テキスト内容 (Type が "text" の場合)
    /// </summary>
    [JsonPropertyName("text")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Text { get; set; }

    /// <summary>
    /// 複数コンテンツブロック
    /// </summary>
    [JsonPropertyName("content")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<InteractionContentBlock>? Content { get; set; }

    /// <summary>
    /// Files API 等でアップロードされたファイルのURI (Type がメディア系の場合)
    /// </summary>
    [JsonPropertyName("uri")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Uri { get; set; }

    /// <summary>
    /// MIMEタイプ (例: "audio/mp3", "image/png")
    /// </summary>
    [JsonPropertyName("mime_type")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? MimeType { get; set; }
}

/// <summary>
/// Interactions API の入力コンテンツブロック
/// </summary>
public class InteractionContentBlock
{
    /// <summary>
    /// コンテンツ種別 ("text" 等)
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = "text";

    /// <summary>
    /// テキスト内容
    /// </summary>
    [JsonPropertyName("text")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Text { get; set; }

    /// <summary>
    /// 音声・画像・動画等のURI (Type がメディア系の場合)
    /// </summary>
    [JsonPropertyName("uri")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Uri { get; set; }

    /// <summary>
    /// MIMEタイプ (例: "audio/mp3", "image/png")
    /// </summary>
    [JsonPropertyName("mime_type")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? MimeType { get; set; }

    /// <summary>
    /// 単語・話者等のアノテーション情報
    /// </summary>
    [JsonPropertyName("annotations")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<InteractionAnnotation>? Annotations { get; set; }
}

/// <summary>
/// Interactions API の生成パラメータ設定
/// </summary>
public class InteractionGenerationConfig
{
    /// <summary>
    /// 思考プロセスの強度設定 ("minimal", "low", "medium", "high")
    /// </summary>
    [JsonPropertyName("thinking_level")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ThinkingLevel { get; set; }

    /// <summary>
    /// 思考プロセス（サマリー）をレスポンスに含める設定 ("auto", "none")
    /// </summary>
    [JsonPropertyName("thinking_summaries")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ThinkingSummaries { get; set; }

    /// <summary>
    /// 音声合成設定 (TTS用)
    /// </summary>
    [JsonPropertyName("speech_config")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SpeechConfigValue? SpeechConfig { get; set; }

    /// <summary>
    /// 文字起こし設定 (STT用)
    /// </summary>
    [JsonPropertyName("transcription_config")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public InteractionTranscriptionConfig? TranscriptionConfig { get; set; }
}

/// <summary>
/// 複数話者対話用の speech_config オブジェクト
/// </summary>
public class MultiSpeakerSpeechConfig
{
    /// <summary>
    /// 話者一覧
    /// </summary>
    [JsonPropertyName("speakers")]
    public List<SpeechConfigItem> Speakers { get; set; } = [];
}

/// <summary>
/// 構造化出力 (JSON Schema) のフォーマット設定
/// </summary>
public class InteractionResponseFormat
{
    /// <summary>
    /// レスポンスタイプ ("text" または "json")
    /// </summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    /// <summary>
    /// 出力MIMEタイプ ("application/json" 等)
    /// </summary>
    [JsonPropertyName("mime_type")]
    public string? MimeType { get; set; }

    /// <summary>
    /// JSONスキーマ定義
    /// </summary>
    [JsonPropertyName("schema")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Schema? Schema { get; set; }
}

public readonly union SpeechConfigValue(MultiSpeakerSpeechConfig, List<SpeechConfigItem>);
public readonly union TranscriptionMode(string, VerbatimDiarizationMode);

/// <summary>
/// 文字起こし詳細設定
/// </summary>
public class InteractionTranscriptionConfig
{
    /// <summary>
    /// 言語コード (例: ["ja-JP"])
    /// </summary>
    [JsonPropertyName("language_codes")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? LanguageCodes { get; set; }

    /// <summary>
    /// 認識精度を向上させたい専門用語やカスタム語彙のリスト
    /// </summary>
    [JsonPropertyName("custom_vocabulary")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? CustomVocabulary { get; set; }

    /// <summary>
    /// 文字起こしのモード
    /// "smart"（言い直しや相槌を自動整形するモードの文字列）、または VerbatimDiarizationMode オブジェクト
    /// </summary>
    [JsonPropertyName("mode")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TranscriptionMode? Mode { get; set; }
}

/// <summary>
/// 逐語記録・話者分離・タイムスタンプ取得を行う場合用の詳細設定モード
/// </summary>
public class VerbatimDiarizationMode
{
    /// <summary>
    /// モードのタイプ
    /// 逐語記録
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = "verbatim";

    /// <summary>
    /// 話者分離の設定
    /// 話者を識別して分離記録する場合は "speaker" 
    /// </summary>
    [JsonPropertyName("diarization_mode")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? DiarizationMode { get; set; } = "speaker";

    /// <summary>
    /// タイムスタンプを取得する粒度
    /// 話者分離(diarization_mode)を有効にする場合は、単語レベルのタイムスタンプである ["word"] の指定が推奨
    /// </summary>
    [JsonPropertyName("timestamp_granularities")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? TimestampGranularities { get; set; } = ["word"];
}

/// <summary>
/// Interactions API のレスポンスデータ
/// </summary>
public class InteractionResponse
{
    /// <summary>
    /// インタラクション固有のID
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>
    /// 処理ステータス ("completed", "in_progress", "failed" 等)
    /// </summary>
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    /// <summary>
    /// 生成された最終テキスト出力
    /// </summary>
    [JsonPropertyName("output_text")]
    public string? OutputText { get; set; }

    /// <summary>
    /// 実行ステップ履歴 (思考プロセス、ツール呼び出し、モデル出力など)
    /// </summary>
    [JsonPropertyName("steps")]
    public List<InteractionStep>? Steps { get; set; }

    /// <summary>
    /// エラー詳細情報
    /// </summary>
    [JsonPropertyName("error")]
    public InteractionError? Error { get; set; }

    /// <summary>
    /// 複数エラー情報
    /// </summary>
    [JsonPropertyName("errors")]
    public List<InteractionError>? Errors { get; set; }
}

/// <summary>
/// Interactions API の実行ステップ
/// </summary>
public class InteractionStep
{
    /// <summary>
    /// ステップ種別 ("user_input", "thought", "function_call", "model_output" 等)
    /// </summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    /// <summary>
    /// ステップの署名
    /// </summary>
    [JsonPropertyName("signature")]
    public string? Signature { get; set; }

    /// <summary>
    /// 思考ステップのテキスト情報
    /// </summary>
    [JsonPropertyName("summary")]
    public List<InteractionStepContent>? Summary { get; set; }

    /// <summary>
    /// モデル出力ステップのテキスト情報
    /// </summary>
    [JsonPropertyName("content")]
    public List<InteractionStepContent>? Content { get; set; }
}

/// <summary>
/// ステップ内のコンテンツ詳細
/// </summary>
public class InteractionStepContent
{
    /// <summary>
    /// コンテンツ種別 ("text" 等)
    /// </summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    /// <summary>
    /// 出力テキスト
    /// </summary>
    [JsonPropertyName("text")]
    public string? Text { get; set; }

    /// <summary>
    /// 音声バイナリデータ (Base64文字列、type が "audio" の場合)
    /// </summary>
    [JsonPropertyName("data")]
    public string? Data { get; set; }

    /// <summary>
    /// MIMEタイプ
    /// </summary>
    [JsonPropertyName("mime_type")]
    public string? MimeType { get; set; }

    /// <summary>
    /// サンプリングレート
    /// </summary>
    [JsonPropertyName("sample_rate")]
    public int? SampleRate { get; set; }

    /// <summary>
    /// チャンネル数
    /// </summary>
    [JsonPropertyName("channels")]
    public int? Channels { get; set; }

    /// <summary>
    /// 単語・話者等のアノテーション情報
    /// </summary>
    [JsonPropertyName("annotations")]
    public List<InteractionAnnotation>? Annotations { get; set; }
}

/// <summary>
/// インラインバイナリデータ (Base64)
/// </summary>
public class InlineData
{
    /// <summary>
    /// Base64エンコードデータ
    /// </summary>
    [JsonPropertyName("data")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Data { get; set; }

    /// <summary>
    /// MIMEタイプ
    /// </summary>
    [JsonPropertyName("mime_type")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? MimeType { get; set; }
}

/// <summary>
/// 単語・話者等のアノテーション情報
/// </summary>
public class InteractionAnnotation
{
    /// <summary>
    /// アノテーション種別 ("word_info" 等)
    /// </summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    /// <summary>
    /// 対象テキスト/単語
    /// </summary>
    [JsonPropertyName("text")]
    public string? Text { get; set; }

    /// <summary>
    /// 話者識別子 (例: "spk:0", "speaker_0")
    /// </summary>
    [JsonPropertyName("speaker")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Speaker { get; set; }

    /// <summary>
    /// 開始インデックス (バイトオフセット)
    /// </summary>
    [JsonPropertyName("start_index")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? StartIndex { get; set; }

    /// <summary>
    /// 終了インデックス (バイトオフセット)
    /// </summary>
    [JsonPropertyName("end_index")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? EndIndex { get; set; }

    /// <summary>
    /// 開始時刻オフセット (例: "0s")
    /// </summary>
    [JsonPropertyName("start_offset")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? StartOffset { get; set; }

    /// <summary>
    /// 終了時刻オフセット (例: "0.400s")
    /// </summary>
    [JsonPropertyName("end_offset")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? EndOffset { get; set; }

    /// <summary>
    /// 演技・トーン・スタイル指示用
    /// </summary>
    [JsonPropertyName("style")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Style { get; set; }
}

/// <summary>
/// Gemini Voices API のレスポンスデータ
/// </summary>
public class ListGeminiVoicesResponse
{
    [JsonPropertyName("voices")]
    public List<GeminiVoiceItem>? Voices { get; set; }
}

/// <summary>
/// Gemini ボイス情報
/// </summary>
public class GeminiVoiceItem
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("display_name")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("language_code")]
    public string? LanguageCode { get; set; }

    [JsonPropertyName("region_code")]
    public string? RegionCode { get; set; }

    [JsonPropertyName("accent")]
    public string? Accent { get; set; }

    [JsonPropertyName("gender")]
    public string? Gender { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    /// <summary>
    /// UI（セレクトボックス）表示用のラベル
    /// </summary>
    [JsonIgnore]
    public string Label => $"{DisplayName} ({Description} / {Gender})";
}

/// <summary>
/// Interactions API のエラー情報
/// </summary>
public class InteractionError
{
    /// <summary>
    /// エラーコード
    /// </summary>
    [JsonPropertyName("code")]
    public string? Code { get; set; }

    /// <summary>
    /// エラーメッセージ
    /// </summary>
    [JsonPropertyName("message")]
    public string? Message { get; set; }

    /// <summary>
    /// エラーのステータス
    /// </summary>
    [JsonPropertyName("status")]
    public string? Status { get; set; }
}

/// <summary>
/// Interactions API のツール宣言
/// </summary>
public class Tool
{
    /// <summary>
    /// ツール種別
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;
}

/// <summary>
/// 音声合成 (TTS) 話者・ボイス設定
/// </summary>
public class SpeechConfigItem
{
    /// <summary>
    /// 話者識別名 (マルチスピーカー時のみ)
    /// </summary>
    [JsonPropertyName("speaker")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Speaker { get; set; }

    /// <summary>
    /// ボイス名 (例: "Despina", "Puck", "Zephyr")
    /// </summary>
    [JsonPropertyName("voice")]
    public string Voice { get; set; } = string.Empty;

    /// <summary>
    /// 言語コード (省略可能)
    /// </summary>
    [JsonPropertyName("language")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Language { get; set; }
}

/// <summary>
/// モデル一覧取得 API レスポンス
/// </summary>
public class ListModelsResponse
{
    /// <summary>
    /// モデル情報リスト
    /// </summary>
    [JsonPropertyName("models")]
    public List<ModelInfo>? Models { get; set; }
}

/// <summary>
/// モデルメタ情報
/// </summary>
public class ModelInfo
{
    /// <summary>
    /// モデルリソース名
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>
    /// 表示名
    /// </summary>
    [JsonPropertyName("displayName")]
    public string? DisplayName { get; set; }

    /// <summary>
    /// モデルの説明
    /// </summary>
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    /// <summary>
    /// モデルバージョン
    /// </summary>
    [JsonPropertyName("version")]
    public string? Version { get; set; }

    /// <summary>
    /// 入力トークン上限
    /// </summary>
    [JsonPropertyName("inputTokenLimit")]
    public int? InputTokenLimit { get; set; }

    /// <summary>
    /// 出力トークン上限
    /// </summary>
    [JsonPropertyName("outputTokenLimit")]
    public int? OutputTokenLimit { get; set; }

    /// <summary>
    /// サポートする生成メソッドのリスト
    /// </summary>
    [JsonPropertyName("supportedGenerationMethods")]
    public List<string>? SupportedGenerationMethods { get; set; }
}
