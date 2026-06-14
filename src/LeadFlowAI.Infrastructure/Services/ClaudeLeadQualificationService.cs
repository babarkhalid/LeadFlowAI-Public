using System.Text.Json;
using LeadFlowAI.Shared.Models;
using LeadFlowAI.Shared.Services;

namespace LeadFlowAI.Infrastructure.Services;

public sealed class ClaudeLeadQualificationService(
    ILeadRepository repository,
    ClaudeApiClient claudeApiClient) : ILeadQualificationService
{
    public async Task<Lead?> QualifyLeadAsync(string leadId, CancellationToken cancellationToken = default)
    {
        var lead = await repository.GetLeadAsync(leadId, cancellationToken);
        if (lead is null)
        {
            return null;
        }

        var prompt = BuildPrompt(lead);
        var response = await claudeApiClient.SendMessageAsync(prompt, 700, cancellationToken);
        var result = ParseQualificationResult(response);
        var status = result.LeadScore >= 70 ? LeadStatus.Qualified : LeadStatus.Contacted;

        await repository.AddAiLogAsync(new AiLog
        {
            LeadId = lead.Id,
            Provider = "Claude",
            Model = "lead-qualification",
            Prompt = prompt,
            Response = response
        }, cancellationToken);

        return await repository.UpdateLeadQualificationAsync(
            lead.Id,
            result.LeadScore,
            result.AiSummary,
            result.RecommendedAction,
            status,
            cancellationToken);
    }

    private static string BuildPrompt(Lead lead)
    {
        return $$"""
            You are qualifying a sales lead for LeadFlowAI, an AI-powered workflow automation platform.

            Return only valid JSON with this exact shape:
            {
              "leadScore": 0,
              "aiSummary": "",
              "recommendedAction": ""
            }

            Scoring guidance:
            - 0-39: weak fit or unclear need
            - 40-69: possible fit, needs nurturing
            - 70-100: strong fit, prioritize follow-up

            Lead:
            Name: {{lead.FullName}}
            Email: {{lead.Email}}
            Phone: {{lead.Phone}}
            Company: {{lead.Company}}
            Source: {{lead.LeadSource}}
            Inquiry: {{lead.Inquiry}}
            """;
    }

    private static QualificationResult ParseQualificationResult(string response)
    {
        var json = ExtractJson(response);
        var result = JsonSerializer.Deserialize<QualificationResult>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        return result is null
            ? new QualificationResult(50, "Claude returned an empty qualification result.", "Review the lead manually.")
            : result with { LeadScore = Math.Clamp(result.LeadScore, 0, 100) };
    }

    private static string ExtractJson(string response)
    {
        var start = response.IndexOf('{');
        var end = response.LastIndexOf('}');

        return start >= 0 && end > start
            ? response[start..(end + 1)]
            : response;
    }

    private sealed record QualificationResult(
        int LeadScore,
        string AiSummary,
        string RecommendedAction);
}
