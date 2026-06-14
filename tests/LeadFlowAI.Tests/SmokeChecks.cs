using LeadFlowAI.Shared.Dtos;

namespace LeadFlowAI.Tests;

public static class SmokeChecks
{
    public static CreateLeadRequest CreateSampleLead()
    {
        return new CreateLeadRequest(
            "Sample Lead",
            "sample@example.com",
            "+1 555 0100",
            "Sample Company",
            "We need automation for lead qualification.");
    }
}
