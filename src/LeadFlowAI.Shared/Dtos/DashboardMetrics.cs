namespace LeadFlowAI.Shared.Dtos;

public sealed record DashboardMetrics(
    int TotalLeads,
    int QualifiedLeads,
    int ConvertedLeads,
    int RunningWorkflows,
    int FailedWorkflows,
    int OpenAiRequests,
    int ClaudeRequests,
    decimal ConversionRate);
