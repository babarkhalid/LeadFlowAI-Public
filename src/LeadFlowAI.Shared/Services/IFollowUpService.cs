namespace LeadFlowAI.Shared.Services;

public interface IFollowUpService
{
    Task<string?> GenerateFollowUpAsync(string leadId, CancellationToken cancellationToken = default);
}
