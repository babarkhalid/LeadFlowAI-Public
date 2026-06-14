using LeadFlowAI.Shared.Models;
using LeadFlowAI.Shared.Services;

namespace LeadFlowAI.Infrastructure.Services;

public sealed class MockFollowUpService(ILeadRepository repository) : IFollowUpService
{
    public async Task<string?> GenerateFollowUpAsync(string leadId, CancellationToken cancellationToken = default)
    {
        var lead = await repository.GetLeadAsync(leadId, cancellationToken);
        if (lead is null)
        {
            return null;
        }

        var messageBody = $"""
            Hi {lead.FullName},

            Thanks for reaching out about {lead.Company}'s automation needs. Based on your inquiry, I think LeadFlowAI can help streamline qualification, follow-ups, and workflow visibility.

            Would you be open to a short discovery call this week?
            """;

        await repository.AddMessageAsync(new Message
        {
            LeadId = lead.Id,
            MessageBody = messageBody
        }, cancellationToken);

        await repository.AddAiLogAsync(new AiLog
        {
            LeadId = lead.Id,
            Provider = "Claude",
            Model = "mock-follow-up-writer",
            Prompt = lead.Inquiry,
            Response = messageBody
        }, cancellationToken);

        await repository.UpdateLeadStatusAsync(lead.Id, LeadStatus.FollowUpPending, cancellationToken);

        return messageBody;
    }
}
