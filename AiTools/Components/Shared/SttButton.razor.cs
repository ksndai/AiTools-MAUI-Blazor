namespace AiTools.Components.Shared;

/// <summary>
/// 音声認識機能を提供するボタンコンポーネント
/// </summary>
public partial class SttButton
{
    /// <summary>
    /// 認識テキスト通知用のコールバック
    /// </summary>
    [Parameter]
    public EventCallback<string> OnRecognized { get; set; }

    /// <summary>
    /// 音声認識用の言語設定
    /// </summary>
    [Parameter]
    public string Language { get; set; } = "ja-JP";

    /// <summary>
    /// ボタンの無効化状態
    /// </summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// 音声認識JavaScriptモジュールの参照
    /// </summary>
    private IJSObjectReference? module;

    /// <summary>
    /// 音声認識管理オブジェクトの参照
    /// </summary>
    private IJSObjectReference? manager;

    /// <summary>
    /// JSコールバック用のインスタンス参照
    /// </summary>
    private DotNetObjectReference<SttButton>? dotNetHelper;

    /// <summary>
    /// 音声認識の実行状態フラグ
    /// </summary>
    private bool isRecognizing = false;

    /// <summary>
    /// 初期化処理の実行状態フラグ
    /// </summary>
    private bool isInitializing = true;

    /// <summary>
    /// レンダリング後の初期化処理
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        // 初回レンダリング時の初期化
        if (firstRender)
        {
            try
            {
                // 外部スクリプトの読み込みとインスタンス生成
                module = await JSRuntime.InvokeAsync<IJSObjectReference>("import", "./js/speechRecognition.js");
                manager = await module.InvokeAsync<IJSObjectReference>("init");
                dotNetHelper = DotNetObjectReference.Create(this);
            }
            catch (Exception ex)
            {
                // 初期化失敗時のエラーハンドリング
                Logic.HandleError(ex, "音声認識機能の初期化に失敗。");
            }
            finally
            {
                // 初期化状態の更新と再描画
                isInitializing = false;
                await InvokeAsync(StateHasChanged);
            }
        }
    }

    /// <summary>
    /// リソースの解放処理
    /// </summary>
    public override async ValueTask DisposeAsync()
    {
        try
        {
            // 動作中の認識処理の停止
            if (isRecognizing && manager is not null)
            {
                await manager.InvokeVoidAsync("stopRecognition");
            }
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "音声認識の停止中にエラーが発生しました。");
        }

        // JS参照およびヘルパーの破棄
        dotNetHelper?.Dispose();

        try
        {
            if (manager is not null)
            {
                await manager.DisposeAsync();
            }
            if (module is not null)
            {
                await module.DisposeAsync();
            }
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "JSオブジェクトの破棄中にエラーが発生しました。");
        }

        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// ボタンクリック時の動作制御
    /// </summary>
    private async Task OnButtonClick()
    {
        // 管理オブジェクトの存在確認
        if (manager is null)
        {
            return;
        }

        try
        {
            if (isRecognizing)
            {
                // 実行中の認識停止処理
                await manager.InvokeVoidAsync("stopRecognition");
            }
            else
            {
                // マイク権限の確認と認識開始処理
                var hasPermission = await PermissionService.RequestPermissionAsync<Permissions.Microphone>(DialogService);
                if (!hasPermission)
                {
                    return;
                }

                await manager.InvokeVoidAsync("startRecognition", Language, dotNetHelper);
            }
        }
        catch (Exception ex)
        {
            Logic.HandleError(ex, "音声認識の操作中にエラーが発生しました。");
            isRecognizing = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// 音声認識状態の変更通知受領処理
    /// </summary>
    [JSInvokable]
    public async Task OnRecognitionStateChanged(bool isRecognizingNow)
    {
        // 内部状態の同期とUI更新
        isRecognizing = isRecognizingNow;
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// 音声認識結果の受領処理
    /// </summary>
    [JSInvokable]
    public async Task OnRecognitionResult(string finalTranscript, string interimTranscript)
    {
        // 確定結果または中間結果の通知
        if (!string.IsNullOrWhiteSpace(finalTranscript))
        {
            await OnRecognized.InvokeAsync(finalTranscript);
        }
        else if (!string.IsNullOrWhiteSpace(interimTranscript))
        {
            await OnRecognized.InvokeAsync(interimTranscript);
        }
    }

    /// <summary>
    /// 音声認識エラーの受領処理
    /// </summary>
    [JSInvokable]
    public async Task OnRecognitionError(string error)
    {
        // エラーコードに応じた表示メッセージの判定
        string message = error switch
        {
            "no-speech" => "音声が検出されませんでした。もう一度お試しください。",
            "aborted" => "音声認識がキャンセルされました。",
            "not-allowed" => "マイクへのアクセスが許可されていません。ブラウザの設定を確認してください。",
            "network" => "ネットワークエラーが発生しました。",
            "service-not-allowed" => "セキュリティ上の理由で音声認識サービスが利用できません。HTTPS接続か確認してください。",
            _ => $"不明なエラーが発生しました: {error}"
        };

        // ログ記録とユーザーへの通知
        Logic.HandleError(new Exception(message), "音声認識エラー");

        // 異常終了時の状態リセット
        isRecognizing = false;
        await InvokeAsync(StateHasChanged);
    }
}