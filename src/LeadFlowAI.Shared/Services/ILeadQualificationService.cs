using LeadFlowAI.Shared.Models;

namespace LeadFlowAI.Shared.Services;

public interface ILeadQualificationService
{
    Task<Lead?> QualifyLeadAsync(string leadId, CancellationToken cancellationToken = default);
}
