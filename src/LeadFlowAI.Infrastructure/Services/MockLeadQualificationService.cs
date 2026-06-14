using LeadFlowAI.Shared.Models;
using LeadFlowAI.Shared.Services;

namespace LeadFlowAI.Infrastructure.Services;

public sealed class MockLeadQualificationService(ILeadRepository repository) : ILeadQualificationService
{
    public async Task<Lead?> QualifyLeadAsync(string leadId, CancellationToken cancellationToken = default)
    {
        var lead = await repository.GetLeadAsync(leadId, cancellationToken);
        if (lead is null)
        {
            return null;
        }

        lead.LeadScore = CalculateScore(lead);
        lead.AiSummary = $"Potential fit from {lead.Company}. Inquiry focus: {lead.Inquiry}";
        lead.RecommendedAction = lead.LeadScore >= 70
            ? "Prioritize follow-up and prepare a tailored automation recommendation."
            : "Nurture the lead and request more qualification details.";

        var newStatus = lead.LeadScore >= 70 ? LeadStatus.Qualified : LeadStatus.Contacted;
        await repository.UpdateLeadStatusAsync(lead.Id, newStatus, cancellationToken);
        await repository.AddAiLogAsync(new AiLog
        {
            LeadId = lead.Id,
            Provider = "OpenAI",
            Model = "mock-lead-scorer",
            Prompt = lead.Inquiry,
            Response = $"Score: {lead.LeadScore}. {lead.RecommendedAction}"
        }, cancellationToken);

        return lead;
    }

    private static int CalculateScore(Lead lead)
    {
        var score = 45;

        if (!string.IsNullOrWhiteSpace(lead.Company))
        {
            score += 15;
        }

        if (lead.Inquiry.Contains("automation", StringComparison.OrdinalIgnoreCase))
        {
            score += 25;
        }

        if (lead.Inquiry.Length > 80)
        {
            score += 10;
        }

        return Math.Min(score, 100);
    }
}
