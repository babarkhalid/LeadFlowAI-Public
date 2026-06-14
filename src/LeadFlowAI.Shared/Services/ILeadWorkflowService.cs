using LeadFlowAI.Shared.Models;

namespace LeadFlowAI.Shared.Services;

public interface ILeadWorkflowService
{
    Task<Lead?> RunLeadQualificationAsync(string leadId, CancellationToken cancellationToken = default);
    Task<string?> RunFollowUpGenerationAsync(string leadId, CancellationToken cancellationToken = default);
}
