/**
 * Web Speech API による音声認識
 */
export class SpeechRecognitionManager {
    constructor() {
        this.recognition = null;
        this.dotNetHelper = null;

        // WebKit プレフィックスにも対応
        this.SpeechRecognition = window.SpeechRecognition || window.webkitSpeechRecognition;
    }

    /**
     * 音声認識を開始する。
     * @param {string} lang - 認識言語 (例: 'ja-JP')
     * @param {object} dotNetHelper - .NET のヘルパーオブジェクト
     */
    startRecognition(lang, dotNetHelper) {
        if (!this.SpeechRecognition) {
            const errorMsg = "このブラウザは音声認識をサポートしていません。";
            console.error(errorMsg);
            this._safeInvoke(dotNetHelper, 'OnRecognitionError', errorMsg);
            return;
        }

        // 二重起動を防止
        if (this.recognition) return;

        try {
            this.dotNetHelper = dotNetHelper;
            this.recognition = new this.SpeechRecognition();

            this.recognition.lang = lang || 'ja-JP';
            this.recognition.interimResults = true; // 途中結果も取得
            this.recognition.continuous = false;    // 沈黙で終了

            this._setupEventListeners();
            this.recognition.start();
        } catch (error) {
            console.error('Speech recognition の初期化に失敗しました:', error);
            this._safeInvoke(this.dotNetHelper, 'OnRecognitionError', 'initialization-failed');
            this._cleanup();
        }
    }

    /**
     * 音声認識を停止する。
     */
    stopRecognition() {
        if (this.recognition) {
            this.recognition.stop();
        }
    }

    /**
     * 認識を強制終了して解放する。
     */
    dispose() {
        if (this.recognition) {
            try {
                this.recognition.abort();
            } catch (_) { }
            this._cleanup();
        }
        this.dotNetHelper = null;
    }

    /**
     * イベントリスナーを設定する。
     * @private
     */
    _setupEventListeners() {
        if (!this.recognition) return;

        this.recognition.onstart = () => {
            this._safeInvoke(this.dotNetHelper, 'OnRecognitionStateChanged', true);
        };

        // 正常終了・エラー・手動停止のすべてで発火
        this.recognition.onend = () => {
            const helper = this.dotNetHelper;
            this._cleanup();
            this._safeInvoke(helper, 'OnRecognitionStateChanged', false);
        };

        this.recognition.onerror = (event) => {
            console.error('Speech recognition error:', event.error);
            this._safeInvoke(this.dotNetHelper, 'OnRecognitionError', event.error);
        };

        this.recognition.onresult = (event) => {
            let interimTranscript = '';
            let finalTranscript = '';

            for (let i = event.resultIndex; i < event.results.length; ++i) {
                const result = event.results[i];
                if (result.isFinal) {
                    finalTranscript += result[0].transcript;
                } else {
                    interimTranscript += result[0].transcript;
                }
            }

            // 確定テキストと未確定テキストを送信
            this._safeInvoke(this.dotNetHelper, 'OnRecognitionResult', finalTranscript, interimTranscript);
        };
    }

    /**
     * ハンドラと認識インスタンスを解放する。
     * @private
     */
    _cleanup() {
        if (this.recognition) {
            this.recognition.onstart = null;
            this.recognition.onend = null;
            this.recognition.onerror = null;
            this.recognition.onresult = null;
            this.recognition = null;
        }
    }

    /**
     * .NET メソッドを呼び出す（破棄済みでも例外を出さない）。
     * @private
     */
    _safeInvoke(helper, methodName, ...args) {
        if (helper) {
            helper.invokeMethodAsync(methodName, ...args).catch(() => { });
        }
    }
}

/**
 * SpeechRecognitionManager を生成する。
 * @returns {SpeechRecognitionManager}
 */
export function init() {
    return new SpeechRecognitionManager();
}