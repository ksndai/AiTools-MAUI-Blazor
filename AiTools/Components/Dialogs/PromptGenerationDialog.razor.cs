namespace AiTools.Components.Dialogs;

/// <summary>
/// 表示対象プロンプトの種別
/// </summary>
public enum PromptTargetType
{
    User,
    System
}

/// <summary>
/// プロンプト生成および確認用ダイアログ
/// </summary>
public partial class PromptGenerationDialog
{
    /// <summary>
    /// 対象とする履歴の識別子
    /// </summary>
    [Parameter, EditorRequired] public Guid Id { get; set; }

    /// <summary>
    /// 選択中のタスク種別
    /// </summary>
    private TaskType _selectedTaskType = TaskType.Summary;

    /// <summary>
    /// 選択中のプロンプト対象種別
    /// </summary>
    private PromptTargetType _selectedPromptTarget = PromptTargetType.System;

    /// <summary>
    /// 対象履歴のページ状態
    /// </summary>
    private IGenerationState? _generationState;

    /// <summary>
    /// プロンプト生成可能なタスク一覧
    /// </summary>
    private readonly List<TaskType> _availableTaskTypes =
    [
        TaskType.Summary,
        TaskType.CommentAnalysis,
        TaskType.Podcast,
    ];

    /// <summary>
    /// 状態保存用のデータモデル
    /// </summary>
    private record PromptGenerationDialogPersistence(TaskType TaskType, PromptTargetType PromptTarget);

    /// <summary>
    /// 生成されたシステムプロンプト
    /// </summary>
    private string _generatedSystemPrompt = "";

    /// <summary>
    /// 生成されたユーザープロンプト
    /// </summary>
    private string _generatedUserPrompt = "";

    /// <summary>
    /// 表示可能なプロンプト選択肢リスト
    /// </summary>
    private List<SelectableTextOption<PromptTargetType>> GetPromptOptions() =>
    [
        new(PromptTargetType.System, "システムプロンプト", _generatedSystemPrompt, Language: "markdown"),
        new(PromptTargetType.User, "ユーザープロンプト", _generatedUserPrompt, Language: "markdown")
    ];

    /// <summary>
    /// 初期化処理
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        await LoadStateAsync();
        await GeneratePromptsAsync();
    }

    /// <summary>
    /// 保存済み状態の復元
    /// </summary>
    private async Task LoadStateAsync()
    {
        var saved = await StorageService.LoadAsync<PromptGenerationDialogPersistence>(StorageKeys.PageState.PromptGenerationDialog);
        if (saved is null)
        {
            return;
        }

        if (_availableTaskTypes.Contains(saved.TaskType))
        {
            _selectedTaskType = saved.TaskType;
        }

        _selectedPromptTarget = saved.PromptTarget;
    }

    /// <summary>
    /// 現在の状態の保存
    /// </summary>
    private async Task SaveStateAsync()
    {
        var stateToSave = new PromptGenerationDialogPersistence(_selectedTaskType, _selectedPromptTarget);
        await StorageService.SaveAsync(StorageKeys.PageState.PromptGenerationDialog, stateToSave);
    }

    /// <summary>
    /// プロンプト種別変更時の処理
    /// </summary>
    private async Task OnPromptTargetChanged(PromptTargetType target)
    {
        if (_selectedPromptTarget != target)
        {
            _selectedPromptTarget = target;
            await SaveStateAsync();
            await InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// タスク種別選択時の処理
    /// </summary>
    private async Task OnTaskTypeSelected(TaskType taskType)
    {
        _selectedTaskType = taskType;
        await SaveStateAsync();
        await GeneratePromptsAsync();
    }

    /// <summary>
    /// コンテキストに応じたプロンプトの自動生成
    /// </summary>
    private async Task GeneratePromptsAsync()
    {
        _generationState = await StateFactory.CreateStateFromHistoryAsync(Id);

        var (systemPrompt, userPrompt) = PromptBuilderService.GetPrompts(_selectedTaskType, _generationState);
        _generatedSystemPrompt = systemPrompt;
        _generatedUserPrompt = userPrompt;
    }

    /// <summary>
    /// ワークフローの状態更新時
    /// </summary>
    protected override async Task OnWorkflowStateChanged(IStateUpdateCommand command)
    {
        // 自身が表示しているIDの更新時のみ再生成
        if (command.Key.Id == Id)
        {
            await GeneratePromptsAsync();
            await InvokeAsync(StateHasChanged);
        }
    }
}