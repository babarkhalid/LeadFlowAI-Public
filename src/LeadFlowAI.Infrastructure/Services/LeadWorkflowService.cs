using LeadFlowAI.Shared.Models;
using LeadFlowAI.Shared.Services;

namespace LeadFlowAI.Infrastructure.Services;

public sealed class LeadWorkflowService(
    ILeadRepository repository,
    ILeadQualificationService qualificationService,
    IFollowUpService followUpService) : ILeadWorkflowService
{
    public async Task<Lead?> RunLeadQualificationAsync(string leadId, CancellationToken cancellationToken = default)
    {
        return await RunWorkflowAsync(
            "Lead Qualification",
            leadId,
            async () => await qualificationService.QualifyLeadAsync(leadId, cancellationToken),
            cancellationToken);
    }

    public async Task<string?> RunFollowUpGenerationAsync(string leadId, CancellationToken cancellationToken = default)
    {
        return await RunWorkflowAsync(
            "Follow-Up Generator",
            leadId,
            async () => await followUpService.GenerateFollowUpAsync(leadId, cancellationToken),
            cancellationToken);
    }

    private async Task<T?> RunWorkflowAsync<T>(
        string workflowName,
        string leadId,
        Func<Task<T?>> action,
        CancellationToken cancellationToken)
    {
        var lead = await repository.GetLeadAsync(leadId, cancellationToken);
        if (lead is null)
        {
            return default;
        }

        var execution = new WorkflowExecution
        {
            WorkflowName = workflowName,
            LeadId = leadId,
            StartedAt = DateTimeOffset.UtcNow,
            Status = WorkflowStatus.Running
        };

        try
        {
            var result = await action();

            execution.CompletedAt = DateTimeOffset.UtcNow;
            execution.Status = WorkflowStatus.Success;
            execution.DurationSeconds = (execution.CompletedAt.Value - execution.StartedAt).TotalSeconds;

            await repository.AddWorkflowExecutionAsync(execution, cancellationToken);
            return result;
        }
        catch (Exception ex)
        {
            execution.CompletedAt = DateTimeOffset.UtcNow;
            execution.Status = WorkflowStatus.Failed;
            execution.DurationSeconds = (execution.CompletedAt.Value - execution.StartedAt).TotalSeconds;
            execution.ErrorMessage = ex.Message;

            await repository.AddWorkflowExecutionAsync(execution, cancellationToken);
            await repository.UpdateLeadStatusAsync(leadId, LeadStatus.Failed, cancellationToken);
            await repository.AddNotificationAsync(new Notification
            {
                Type = "WorkflowFailure",
                Message = $"{workflowName} failed for {lead.FullName}: {ex.Message}"
            }, cancellationToken);

            throw;
        }
    }
}
