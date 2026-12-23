namespace AiTools.Services.Workflow.Manager;

public interface IWorkflowFactory
{
    TWorkflow Create<TWorkflow>(IWorkflowArgs args)
        where TWorkflow : class, IWorkflow;

    IWorkflow Create(Type workflowType, IWorkflowArgs args);
}

public class WorkflowFactory(IServiceProvider serviceProvider) : IWorkflowFactory
{
    public TWorkflow Create<TWorkflow>(IWorkflowArgs args)
        where TWorkflow : class, IWorkflow
    {
        var workflow = ActivatorUtilities.CreateInstance<TWorkflow>(serviceProvider, args.DeepClone());

        // DI から取得してプロパティ注入
        workflow.StateService = serviceProvider.GetRequiredService<IWorkflowStateService>();
        workflow.WorkflowManager = serviceProvider.GetRequiredService<IWorkflowManagerService>();

        return workflow;
    }

    public IWorkflow Create(Type workflowType, IWorkflowArgs args)
    {
        var workflow = (IWorkflow)ActivatorUtilities.CreateInstance(serviceProvider, workflowType, args.DeepClone());
        workflow.StateService = serviceProvider.GetRequiredService<IWorkflowStateService>();
        workflow.WorkflowManager = serviceProvider.GetRequiredService<IWorkflowManagerService>();
        return workflow;
    }
}