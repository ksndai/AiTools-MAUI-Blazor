namespace AiTools.Core.Share.Consts;

/// <summary>
/// 音声処理システム用定数の定義
/// </summary>
public static class AudioConstants
{
    /// <summary>
    /// 物理ファイルおよびフォルダー構造用定数の定義
    /// </summary>
    public static class Paths
    {
        /// <summary>
        /// キャッシュフォルダー名
        /// </summary>
        public const string CacheFolderName = "tts_cache";

        /// <summary>
        /// キャッシュファイル拡張子
        /// </summary>
        public const string CacheExtension = ".opus";

        /// <summary>
        /// 一時WAVファイル保存フォルダー名
        /// </summary>
        public const string WavTempFolderName = "wav_temp";

        /// <summary>
        /// 一時WAVファイル拡張子
        /// </summary>
        public const string WavExtension = ".wav";

        /// <summary>
        /// 一時RAW PCMファイル保存フォルダー名
        /// </summary>
        public const string RawTempFolderName = "raw_temp";

        /// <summary>
        /// 一時RAW PCMファイル拡張子
        /// </summary>
        public const string RawExtension = ".raw";

        /// <summary>
        /// 一時YouTube音声ファイル保存フォルダー名
        /// </summary>
        public const string YouTubeAudioTempFolderName = "youtube_audio_temp";

        /// <summary>
        /// 書き込み中の一時ファイル拡張子
        /// </summary>
        public const string TempExtension = ".tmp";
    }

    /// <summary>
    /// 一時ファイル識別用接頭辞の定義
    /// </summary>
    public static class Prefixes
    {
        /// <summary>
        /// Google Cloud TTS 一時分割ファイル用接頭辞
        /// </summary>
        public const string GttsChunk = "gtts_chunk_";

        /// <summary>
        /// Google Cloud TTS 結合済み一時ファイル用接頭辞
        /// </summary>
        public const string GttsMerged = "gtts_merged_";

        /// <summary>
        /// Gemini 一時RAWファイル用接頭辞
        /// </summary>
        public const string GeminiRaw = "gemini_raw_";

        /// <summary>
        /// 汎用結合済み一時ファイル用接頭辞
        /// </summary>
        public const string MergedTemp = "merged_";

        /// <summary>
        /// 処理・加工済み一時ファイル用接頭辞
        /// </summary>
        public const string ProcessedTemp = "processed_";
    }

    /// <summary>
    /// 音声再生速度制御用制限値の定義
    /// </summary>
    public static class PlaybackLimit
    {
        /// <summary>
        /// 最小再生速度
        /// </summary>
        public const double MinRate = 0.5;

        /// <summary>
        /// 最大再生速度
        /// </summary>
        public const double MaxRate = 2.0;

        /// <summary>
        /// 再生速度調整ステップ幅
        /// </summary>
        public const double RateStep = 0.25;
    }
}

public static class AudioFormatConstants
{
    /// <summary>
    /// 入出力バッファの基本サイズ
    /// </summary>
    public const int BaseIoBufferSize = 65536;

    /// <summary>
    /// 1秒あたりのミリ秒数
    /// </summary>
    public const int MillisecondsPerSecond = 1000;

    /// <summary>
    /// Opusフレームの時間幅
    /// </summary>
    public const int OpusFrameMs = 60;

    /// <summary>
    /// 四捨五入用の補正値
    /// </summary>
    public const float RoundingOffset = 0.5f;

    /// <summary>
    /// RIFFヘッダーのサイズ
    /// </summary>
    public const int RiffHeaderSize = 44;

    /// <summary>
    /// PCM形式のフォーマットコード
    /// </summary>
    public const ushort WaveFormatPcm = 1;

    /// <summary>
    /// 1サンプルあたりのビット数
    /// </summary>
    public const ushort BitsPerSample16 = 16;

    /// <summary>
    /// 1サンプルあたりのバイト数
    /// </summary>
    public const int BytesPerSample = 2;

    /// <summary>
    /// fmtチャンクのサイズ
    /// </summary>
    public const int FmtChunkSize = 16;

    /// <summary>
    /// RIFFサイズ算出用のオフセット値
    /// </summary>
    public const int RiffSizeOffset = 8;
}

/// <summary>
/// 音声合成処理用定数の定義
/// </summary>
public static class TtsConstants
{
    /// <summary>
    /// サンプリングレート
    /// </summary>
    public const int SampleRate = 24000;

    /// <summary>
    /// チャンネル数
    /// </summary>
    public const int Channels = 1;

    /// <summary>
    /// フェードイン時間
    /// </summary>
    public const int FadeInDurationMs = 10;

    /// <summary>
    /// フェードアウト時間
    /// </summary>
    public const int FadeOutDurationMs = 10;

    /// <summary>
    /// 開始部分のトリミング時間
    /// </summary>
    public const int TrimStartDurationMs = 20;

    /// <summary>
    /// 末尾部分のトリミング時間
    /// </summary>
    public const int TrimEndDurationMs = 20;

    /// <summary>
    /// クロスフェード時間
    /// </summary>
    public const int CrossfadeDurationMs = 30;

    /// <summary>
    /// チャンク結合用クロスフェード時間
    /// </summary>
    public const int ChunkJoinCrossfadeDurationMs = 10;

    /// <summary>
    /// 開始時の無音挿入時間
    /// </summary>
    public const int AddSilenceStartMs = 100;

    /// <summary>
    /// 末尾の無音挿入時間
    /// </summary>
    public const int AddSilenceEndMs = 100;

    /// <summary>
    /// ビットレート
    /// </summary>
    public const int OpusBitrate = 128000;

    /// <summary>
    /// 複雑度
    /// </summary>
    public const int OpusComplexity = 10;
}

/// <summary>
/// 音声ファイルの既定メタデータ
/// </summary>
public static class DefaultAudio
{
    /// <summary>
    /// 既定のタイトル
    /// </summary>
    public const string Title = "AiTools Audio";

    /// <summary>
    /// 既定のアーティスト名
    /// </summary>
    public const string Artist = "AiTools";
}

/// <summary>
/// 話者の識別
/// </summary>
public enum Speaker
{
    Main,
    Female,
    Male
}

/// <summary>
/// 話者表示名の管理
/// </summary>
public static class SpeakerName
{
    /// <summary>
    /// 話者1の識別名
    /// </summary>
    const string Speaker1 = "Speaker 1";

    /// <summary>
    /// 話者2の識別名
    /// </summary>
    const string Speaker2 = "Speaker 2";

    /// <summary>
    /// 話者に応じた表示名の取得
    /// </summary>
    public static string GetDisplayName(Speaker speaker)
    {
        return speaker switch
        {
            Speaker.Female => Speaker1,
            Speaker.Male => Speaker2,
            _ => speaker.ToString(),
        };
    }
}

/// <summary>
/// 音声合成における話者ラベルの管理
/// </summary>
public static class TtsVoiceLabels
{
    public const string MainVoice = "メインボイス";
    public const string Dialogue = "対話";
    public const string FemaleVoice = $"女性ボイス ({Dialogue})";
    public const string MaleVoice = $"男性ボイス ({Dialogue})";
}

/// <summary>
/// 音声合成における話者性別の管理
/// </summary>
public static class TtsVoiceGender
{
    public const string Male = "male";
    public const string Female = "female";
}