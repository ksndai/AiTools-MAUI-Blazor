namespace AiTools.Components.Dialogs;

/// <summary>
/// ログ情報の表示および管理用ダイアログ
/// </summary>
public partial class LogDisplayDialog
{
    /// <summary>
    /// 表示対象とするログの種類
    /// </summary>
    [Parameter] public LogType Type { get; set; } = LogType.App;

    /// <summary>
    /// 取得行数の選択肢一覧
    /// </summary>
    private static readonly int[] _lineCountOptions = [LogConstants.DefaultShowLineCount, 1000, 5000, 10000];

    /// <summary>
    /// 読み込み状態の管理
    /// </summary>
    private bool _isLoading = true;

    /// <summary>
    /// 取得・表示するログ行数の選択値
    /// </summary>
    private int _selectedLineCount = LogConstants.DefaultShowLineCount;

    /// <summary>
    /// ログ生テキストの取得
    /// </summary>
    private string? _rawLogText;

    /// <summary>
    /// エディタの強制再描画・再生成用キー
    /// </summary>
    private Guid _refreshKey = Guid.NewGuid();

    /// <summary>
    /// コンポーネント初期化時のデータ読み込み処理
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        // データの取得実行
        await Load();
    }

    /// <summary>
    /// ログ種別変更時の処理
    /// </summary>
    private async Task OnLogTypeChanged(LogType newType)
    {
        if (Type != newType)
        {
            Type = newType;
            await Load();
        }
    }

    /// <summary>
    /// 取得行数変更時の処理
    /// </summary>
    private async Task OnLineCountChanged(int newLineCount)
    {
        if (_selectedLineCount != newLineCount)
        {
            _selectedLineCount = newLineCount;
            await Load();
        }
    }

    /// <summary>
    /// ログデータの取得および画面反映処理
    /// </summary>
    private async Task Load()
    {
        // 処理状態の初期化
        _rawLogText = null;
        _isLoading = true;
        await InvokeAsync(StateHasChanged);

        try
        {
            int linesToFetch = _selectedLineCount;

            // ログ種別に応じた取得元の分岐
            switch (Type)
            {
                case LogType.App:
                    _rawLogText = await LogExportService.GetLatestLogAsync(linesToFetch);
                    break;
                case LogType.Os:
                    _rawLogText = await PlatformLogService.GetDeviceSystemLogAsync(linesToFetch);
                    break;
                case LogType.Llm:
                    _rawLogText = await LogExportService.GetLlmLogAsync(linesToFetch);
                    break;
            }
        }
        catch (Exception ex)
        {
            _rawLogText = string.Empty;
            // 取得失敗時のエラーハンドリング
            Logic.HandleError(ex, "ログの読み込み中にエラーが発生しました。");
        }
        finally
        {
            // 処理完了に伴う表示更新
            _refreshKey = Guid.NewGuid();
            _isLoading = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// ログ種別ごとの表示オプションリストを生成
    /// </summary>
    private List<SelectableTextOption<LogType>> GetContentOptions() =>
    [
        new(LogType.App, "アプリログ", _rawLogText, Language: "log"),
        new(LogType.Os, "OSログ",_rawLogText, Language: "log"),
        new(LogType.Llm, "LLM実行ログ", _rawLogText, Language: "json")
    ];

    /// <summary>
    /// 表示中のログテキストをクリップボードへ複製
    /// </summary>
    private async Task CopyToClipboard()
    {
        // クリップボードへの書き込み実行
        await Logic.CopyToClipboardAsync(_rawLogText);
    }
}