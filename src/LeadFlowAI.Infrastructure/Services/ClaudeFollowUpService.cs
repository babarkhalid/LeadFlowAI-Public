using LeadFlowAI.Shared.Models;
using LeadFlowAI.Shared.Services;

namespace LeadFlowAI.Infrastructure.Services;

public sealed class ClaudeFollowUpService(
    ILeadRepository repository,
    ClaudeApiClient claudeApiClient) : IFollowUpService
{
    public async Task<string?> GenerateFollowUpAsync(string leadId, CancellationToken cancellationToken = default)
    {
        var lead = await repository.GetLeadAsync(leadId, cancellationToken);
        if (lead is null)
        {
            return null;
        }

        var prompt = $$"""
            Write a concise, warm follow-up email for this qualified lead.
            Do not include a subject line. Keep it under 140 words.
            Do not include placeholders such as [Your Name], [Your Title], [Phone Number], or [Email].
            Do not invent personal contact details.
            End exactly with:
            Best regards,
            LeadFlowAI Team

            Lead:
            Name: {{lead.FullName}}
            Company: {{lead.Company}}
            Inquiry: {{lead.Inquiry}}
            AI Summary: {{lead.AiSummary}}
            Recommended Action: {{lead.RecommendedAction}}
            """;

        var messageBody = await claudeApiClient.SendMessageAsync(prompt, 500, cancellationToken);

        await repository.AddMessageAsync(new Message
        {
            LeadId = lead.Id,
            MessageBody = messageBody
        }, cancellationToken);

        await repository.AddAiLogAsync(new AiLog
        {
            LeadId = lead.Id,
            Provider = "Claude",
            Model = "follow-up-generation",
            Prompt = prompt,
            Response = messageBody
        }, cancellationToken);

        await repository.UpdateLeadStatusAsync(lead.Id, LeadStatus.FollowUpPending, cancellationToken);

        return messageBody;
    }
}
