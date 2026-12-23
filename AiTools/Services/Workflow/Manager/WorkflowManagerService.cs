namespace AiTools.Services.Workflow.Manager;

/// <summary>
/// アプリケーション全体のワークフロー実行管理サービス
/// </summary>
public interface IWorkflowManagerService
{
    /// <summary>
    /// 指定キーに対応するワークフローの実行状況判定
    /// </summary>
    bool IsWorkflowRunning(WorkflowKey key);

    /// <summary>
    /// 指定論理キーに対応するワークフローのアクティブ判定
    /// </summary>
    bool HasActiveWorkflow(Guid id);

    /// <summary>
    /// アプリケーション全体の実行中ワークフロー存在判定
    /// </summary>
    bool HasAnyActiveWorkflows();

    /// <summary>
    /// 現在実行中のURLと履歴状態のマッピング取得
    /// </summary>
    IReadOnlyDictionary<string, UrlHistoryStatus> GetActiveUrls();

    /// <summary>
    /// 型引数指定によるワークフローの非同期実行
    /// </summary>
    Task ExecuteWorkflowAsync<TWorkflow>(
        IWorkflowArgs args,
        Guid? parentExecutionId = null,
        bool isSilent = false)
        where TWorkflow : class, IWorkflow;

    /// <summary>
    /// 指定キーに対応するワークフローのキャンセル要求
    /// </summary>
    void CancelWorkflow(WorkflowKey key);

    /// <summary>
    /// 指定識別子に関連する全ワークフローのキャンセル要求
    /// </summary>
    void CancelAllWorkflows(Guid id);
}

/// <summary>
/// ワークフローの実行状態および階層構造の保持クラス
/// </summary>
internal class WorkflowNode(
    WorkflowKey logicalKey,
    string? processName,
    CancellationTokenSource cts,
    WorkflowNode? parent,
    bool isSilent = false)
{
    /// <summary>
    /// 論理キー
    /// </summary>
    public WorkflowKey LogicalKey { get; } = logicalKey;

    /// <summary>
    /// プロセス名
    /// </summary>
    public string? ProcessName { get; } = processName;

    /// <summary>
    /// ツリー全体で共有されるキャンセルトークンソース
    /// </summary>
    public CancellationTokenSource Cts { get; } = cts;

    /// <summary>
    /// 親ノード参照
    /// </summary>
    public WorkflowNode? Parent { get; } = parent;

    /// <summary>
    /// 進捗ツリー表示をスキップするフラグ
    /// </summary>
    public bool IsSilent { get; } = isSilent;

    /// <summary>
    /// 子ノード一覧
    /// </summary>
    public List<WorkflowNode> Children { get; } = [];

    /// <summary>
    /// 進捗メッセージ
    /// </summary>
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// ワークフローの実行状態およびライフサイクル管理サービス
/// </summary>
public class WorkflowManagerService(
    IWorkflowFactory workflowFactory,
    IWorkflowStateService workflowStateService,
    IWorkflowNotifier notifier,
    ILogger<WorkflowManagerService> logger)
    : IWorkflowManagerService, IAsyncDisposable
{
    /// <summary>
    /// 全体的な同時実行制限を管理するセマフォ
    /// </summary>
    private readonly ProgressSemaphore _concurrencySemaphore = new(
        ConcurrencyConstants.Workflows,
        ConcurrencyConstants.Workflows);

    /// <summary>
    /// 実行IDとノード情報のマッピング管理
    /// </summary>
    private readonly ConcurrentDictionary<Guid, WorkflowNode> _nodes = new();

    /// <summary>
    /// トップレベルワークフローの履歴IDと実行情報の対応管理
    /// </summary>
    private readonly ConcurrentDictionary<Guid, (WorkflowKey Key, Guid ExecutionId)> _topLevels = new();

    /// <summary>
    /// 破棄済み状態管理フラグ（0: 有効, 1: 破棄済み）
    /// </summary>
    private int _isDisposed;

    /// <summary>
    /// ワークフロー実行状況の判定
    /// </summary>
    public bool IsWorkflowRunning(WorkflowKey key)
    {
        return _nodes.Values.Any(n => n.LogicalKey == key);
    }

    /// <summary>
    /// 指定論理キーに対応するアクティブ状態の判定
    /// </summary>
    public bool HasActiveWorkflow(Guid id)
    {
        return _topLevels.ContainsKey(id) || _nodes.Values.Any(n => n.LogicalKey.Id == id);
    }

    /// <summary>
    /// アプリケーション全体の実行中ワークフロー存在判定
    /// </summary>
    public bool HasAnyActiveWorkflows() => !_nodes.IsEmpty;

    /// <summary>
    /// 現在実行中のURLと履歴状態のマッピング取得
    /// </summary>
    public IReadOnlyDictionary<string, UrlHistoryStatus> GetActiveUrls()
    {
        return workflowStateService.GetAllStates<IGenerationState>()
            .Where(s => !string.IsNullOrEmpty(s.Url))
            .GroupBy(s => s.Url)
            .ToDictionary(g => g.Key, g =>
            {
                var state = g.First();
                return new UrlHistoryStatus(state.HistoryId, state.HasResult());
            });
    }

    /// <summary>
    /// ジェネリック型指定によるワークフローの非同期実行
    /// </summary>
    public async Task ExecuteWorkflowAsync<TWorkflow>(IWorkflowArgs args, Guid? parentExecutionId = null, bool isSilent = false)
        where TWorkflow : class, IWorkflow
    {
        await ExecuteWorkflowAsync(typeof(TWorkflow), args, parentExecutionId, isSilent);
    }

    /// <summary>
    /// ワークフローの非同期実行およびライフサイクル制御
    /// </summary>
    private async Task ExecuteWorkflowAsync(Type workflowType, IWorkflowArgs args, Guid? parentExecutionId = null, bool isSilent = false)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _isDisposed) != 0, this);

        bool isTopLevel = parentExecutionId is null;
        var logicalKey = args.Key;

        IWorkflow? workflow = null;
        WorkflowNode? node = null;
        CancellationTokenSource? cts = null;
        bool topLevelRegistered = false;
        bool semaphoreAcquired = false;
        WorkflowResultEventArgs? completionEvent = null;

        try
        {
            // 実行インスタンスおよび制御メタデータの生成
            workflow = workflowFactory.Create(workflowType, args);
            logicalKey = workflow.Key;

            // ワークフロー自身の自己宣言または明示指定に基づきサイレントフラグを決定
            bool effectiveSilent = isSilent || workflow.IsSilent;

            // 同一履歴IDに対するタスクの重複実行防止
            if (isTopLevel)
            {
                if (!_topLevels.TryAdd(logicalKey.Id, (logicalKey, workflow.ExecutionId)))
                {
                    logger.LogWarning("同一履歴で実行中タスクがあるため重複を拒否しました: {WorkflowKey}", logicalKey);
                    return;
                }
                topLevelRegistered = true;
            }

            // 親ノードが存在する場合は取得
            WorkflowNode? parentNode = null;
            if (!isTopLevel && parentExecutionId.HasValue)
            {
                _nodes.TryGetValue(parentExecutionId.Value, out parentNode);
            }

            // CTSを新規生成または共有
            cts = parentNode?.Cts ?? new CancellationTokenSource();

            // 実行ノードオブジェクトの初期化および管理コレクションへの登録
            node = new WorkflowNode(logicalKey, workflow.ProcessName, cts, parentNode, effectiveSilent);
            _nodes[workflow.ExecutionId] = node;

            if (parentNode is not null)
            {
                // 親ノードへの子要素追加
                lock (parentNode.Children)
                {
                    parentNode.Children.Add(node);
                }
            }

            await workflowStateService.Register(logicalKey, workflow.GetInitialState()!);

            // 初期進捗状況の配信
            PublishProgressUpdate();

            // 同時実行制限に基づく待機制御
            if (isTopLevel)
            {
                await _concurrencySemaphore.WaitAsync(
                    async msg =>
                    {
                        node.Message = msg;
                        PublishProgressUpdate();
                    },
                    "他の処理完了を待機中...",
                    cancellationToken: cts.Token);

                semaphoreAcquired = true;
            }

            workflow.OnProgressMsg += UpdateWorkflowMsg;

#if ANDROID
            // プラットフォーム個別サービスの起動制御
            if (isTopLevel)
            {
                StartAndroidService();
            }
#endif

            // ワークフロー本体の実行
            logger.LogInformation("{ProcessName}開始 {Key}", workflow.ProcessName, logicalKey);
            await Task.Run(() => workflow.ExecuteAsync(cts.Token), cts.Token);

            // 正常終了イベント情報の生成
            if (isTopLevel)
            {
                completionEvent = new WorkflowResultEventArgs(WorkflowResultType.Success, $"{workflow.ProcessName}完了", logicalKey);
            }
        }
        catch (OperationCanceledException ex)
        {
            // キャンセル例外発生時のログ出力および結果設定
            if (!isTopLevel)
            {
                throw;
            }

            string processName = workflow?.ProcessName ?? workflowType.Name;
            if (cts?.IsCancellationRequested == true)
            {
                logger.LogInformation("{ProcessName}キャンセル {Key}", processName, logicalKey);
                completionEvent = new WorkflowResultEventArgs(WorkflowResultType.Info, $"{processName}キャンセル", logicalKey);
            }
            else
            {
                logger.LogError(ex, "{ProcessName}失敗（タイムアウト） {Key}", processName, logicalKey);
                completionEvent = new WorkflowResultEventArgs(WorkflowResultType.Error, $"{processName}失敗: 応答がありません（タイムアウト）", logicalKey);
            }
        }
        catch (Exception ex)
        {
            if (!isTopLevel)
            {
                throw;
            }

            // 例外発生時のログ出力およびエラー結果設定
            string processName = workflow?.ProcessName ?? workflowType.Name;
            logger.LogError(ex, "{ProcessName}失敗 {Key}", processName, logicalKey);
            completionEvent = new WorkflowResultEventArgs(WorkflowResultType.Error, $"{processName}失敗: {ex.Message}", logicalKey);
        }
        finally
        {
            // 通知可否の判定とタイトル取得
            bool isDisposed = Volatile.Read(ref _isDisposed) != 0;
            bool shouldNotify = !isDisposed && isTopLevel && completionEvent is not null &&
                    (completionEvent.ResultType == WorkflowResultType.Error || !isSilent);
            string titlePrefix = shouldNotify ? GetTitlePrefix(logicalKey.Id) : string.Empty;

            // セマフォリソースの解放
            if (semaphoreAcquired)
            {
                try
                {
                    _concurrencySemaphore.Release();
                }
                catch (ObjectDisposedException)
                {
                    // サービス破棄と競合した場合は無視
                }
            }

            // 親ノードからの参照解除
            if (node?.Parent is not null)
            {
                lock (node.Parent.Children)
                {
                    node.Parent.Children.Remove(node);
                }
            }

            // ノードの登録解除
            if (node is not null && workflow is not null)
            {
                _nodes.TryRemove(workflow.ExecutionId, out _);
            }

            if (topLevelRegistered)
            {
                _topLevels.TryRemove(logicalKey.Id, out _);
            }

            // CTS所有者の場合（親ノードなし）、CTSを破棄
            if (node is not null && node.Parent is null)
            {
                cts?.Dispose();
            }

            workflow?.OnProgressMsg -= UpdateWorkflowMsg;

            // 実行状態の更新処理
            if (node is not null)
            {
                try
                {
                    bool isAnyTaskActive = HasActiveWorkflow(logicalKey.Id);
                    if (!isAnyTaskActive)
                    {
                        await workflowStateService.Remove(logicalKey);
                    }
                    else
                    {
                        await workflowStateService.NotifyStateChanged(logicalKey);
                    }
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "ワークフロー終了時の状態クリーンアップに失敗しました。{Key}", logicalKey);
                }

                // 最終進捗の配信
                PublishProgressUpdate();
            }

            if (shouldNotify)
            {
                try
                {
                    await notifier.NotifyResultSerializedAsync(completionEvent!, titlePrefix);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "ワークフロー完了通知の送信に失敗しました。{Key}", logicalKey);
                }
            }

            // 終了ログの出力（重複拒否時以外）
            if (topLevelRegistered || !isTopLevel || completionEvent is not null)
            {
                logger.LogInformation("{ProcessName}終了 {Key}", workflow?.ProcessName ?? workflowType.Name, logicalKey);
            }
        }
    }

    /// <summary>
    /// イベント経由での進捗メッセージ更新処理
    /// </summary>
    private Task UpdateWorkflowMsg(WorkflowProgressMsgEventArgs args)
    {
        // 該当ノードのメッセージ更新および配信
        if (_nodes.TryGetValue(args.ExecutionId, out var node))
        {
            node.Message = args.Message ?? string.Empty;
            PublishProgressUpdate();
        }
        return Task.CompletedTask;
    }

    /// <summary>
    /// 表示用進捗メッセージの全体配信
    /// </summary>
    private void PublishProgressUpdate()
    {
        // メッセージツリー構築および通知サービス呼び出し
        var messages = BuildDisplayMessages();
        notifier.UpdateDisplayMessages(messages);
    }

    /// <summary>
    /// 全トップレベルノードの表示用メッセージ構造構築
    /// </summary>
    private Dictionary<WorkflowKey, WorkflowDisplayMessage> BuildDisplayMessages()
    {
        // 表示メッセージ辞書の生成
        var result = new Dictionary<WorkflowKey, WorkflowDisplayMessage>();

        foreach (var (_, (key, rootId)) in _topLevels.ToArray())
        {
            if (_nodes.TryGetValue(rootId, out var rootNode))
            {
                string prefix = GetTitlePrefix(key.Id);

                var displayNode = rootNode.IsSilent
                    ? FindFirstActiveVisibleNode(rootNode) ?? rootNode
                    : rootNode;

                string formattedMessage = string.IsNullOrEmpty(displayNode.Message)
                    ? $"{displayNode.ProcessName}中..."
                    : $"{displayNode.ProcessName}: {displayNode.Message}";

                string latestMessage = !string.IsNullOrWhiteSpace(prefix)
                    ? $"{prefix}{formattedMessage}"
                    : formattedMessage;

                result[key] = new WorkflowDisplayMessage(latestMessage, GetDescendants(displayNode, 0));
            }
        }
        return result;
    }

    /// <summary>
    /// 指定ノード配下から、実行中でサイレントでない最初のノードを再帰探索
    /// </summary>
    private static WorkflowNode? FindFirstActiveVisibleNode(WorkflowNode node)
    {
        if (!node.IsSilent)
        {
            return node;
        }

        WorkflowNode[] childrenCopy;
        lock (node.Children)
        {
            if (node.Children.Count == 0)
            {
                return null;
            }
            childrenCopy = [.. node.Children];
        }

        foreach (var child in childrenCopy)
        {
            var visible = FindFirstActiveVisibleNode(child);
            if (visible is not null)
            {
                return visible;
            }
        }

        return null;
    }

    /// <summary>
    /// 指定ノード配下の子孫表示項目の再帰的抽出
    /// </summary>
    private static List<WorkflowStatusItem> GetDescendants(WorkflowNode parent, int level)
    {
        var result = new List<WorkflowStatusItem>();
        WorkflowNode[] childrenCopy;

        // 子要素一覧の安全な取得
        lock (parent.Children)
        {
            if (parent.Children.Count == 0)
            {
                return result;
            }
            childrenCopy = [.. parent.Children];
        }

        // 子孫ノード情報の再帰的取得
        foreach (var child in childrenCopy)
        {
            // サイレント指定のノードはツリー表示をスキップし、子ノードを同一階層に展開
            if (child.IsSilent)
            {
                result.AddRange(GetDescendants(child, level));
            }
            else
            {
                if (!string.IsNullOrEmpty(child.ProcessName) || !string.IsNullOrEmpty(child.Message))
                {
                    string childText = string.IsNullOrEmpty(child.Message)
                        ? $"{child.ProcessName}中..."
                        : string.IsNullOrEmpty(child.ProcessName)
                            ? child.Message
                            : $"{child.ProcessName}: {child.Message}";

                    result.Add(new WorkflowStatusItem(childText, level));
                }
                result.AddRange(GetDescendants(child, level + 1));
            }
        }
        return result;
    }

    /// <summary>
    /// 識別子に対応する表示用タイトルプレフィックスの生成
    /// </summary>
    private string GetTitlePrefix(Guid id)
    {
        // タイトル情報の取得とフォーマット
        string? title = workflowStateService.GetTitle(id);

        if (!string.IsNullOrWhiteSpace(title))
        {
            return $"「{DisplayTextHelper.GetDisplayShortText(title, 10)}」";
        }

        return string.Empty;
    }

    /// <summary>
    /// 論理キーに対応するワークフローツリーのキャンセル要求
    /// </summary>
    public void CancelWorkflow(WorkflowKey key)
    {
        // 該当ノードのCTSをキャンセル
        var targetNode = _nodes.Values.FirstOrDefault(n => n.LogicalKey == key);
        SafeCancel(targetNode?.Cts);
    }

    /// <summary>
    /// 指定識別子に関連する全ワークフローのキャンセル要求
    /// </summary>
    public void CancelAllWorkflows(Guid id)
    {
        // 対象IDに関連するすべてのCTSを重複なく抽出してキャンセル
        var targetCtss = _nodes.Values
            .Where(n => n.LogicalKey.Id == id)
            .Select(n => n.Cts)
            .Distinct();

        foreach (var cts in targetCtss)
        {
            SafeCancel(cts);
        }
    }

    /// <summary>
    /// キャンセルトークンに対する安全なキャンセル発行
    /// </summary>
    private static void SafeCancel(CancellationTokenSource? cts)
    {
        if (cts is null)
        {
            return;
        }

        try
        {
            if (!cts.IsCancellationRequested)
            {
                cts.Cancel();
            }
        }
        catch
        {
            // 破棄済みや競合時の例外抑制
        }
    }

#if ANDROID
    /// <summary>
    /// Android用フォアグラウンドサービスの開始処理
    /// </summary>
    private void StartAndroidService()
    {
        try
        {
            // バックグラウンド通知サービスの開始
            var context = Android.App.Application.Context;
            var intent = new Android.Content.Intent(context, typeof(WorkflowForegroundService));
            context.StartForegroundService(intent);
        }
        catch (Exception ex)
        {
            // サービス起動失敗ログの記録
            logger.LogError(ex, "Android通知サービスの起動に失敗しました。");
        }
    }
#endif

    /// <summary>
    /// サービス破棄時の管理リソース一括解放
    /// </summary>
    public ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _isDisposed, 1) != 0)
        {
            return ValueTask.CompletedTask;
        }

        // 実行中の全ワークフローノードのキャンセルトークンをキャンセル
        var activeCtss = _nodes.Values
            .Select(n => n.Cts)
            .Distinct()
            .ToList();

        foreach (var cts in activeCtss)
        {
            SafeCancel(cts);
        }

        _nodes.Clear();
        _topLevels.Clear();
        _concurrencySemaphore.Dispose();
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }
}