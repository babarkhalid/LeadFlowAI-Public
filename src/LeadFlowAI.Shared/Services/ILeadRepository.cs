using LeadFlowAI.Shared.Dtos;
using LeadFlowAI.Shared.Models;

namespace LeadFlowAI.Shared.Services;

public interface ILeadRepository
{
    Task<IReadOnlyList<Lead>> GetLeadsAsync(CancellationToken cancellationToken = default);
    Task<Lead?> GetLeadAsync(string leadId, CancellationToken cancellationToken = default);
    Task<Lead> CreateLeadAsync(CreateLeadRequest request, CancellationToken cancellationToken = default);
    Task<Lead?> UpdateLeadStatusAsync(string leadId, LeadStatus status, CancellationToken cancellationToken = default);
    Task<Lead?> UpdateLeadQualificationAsync(
        string leadId,
        int leadScore,
        string aiSummary,
        string recommendedAction,
        LeadStatus status,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WorkflowExecution>> GetWorkflowExecutionsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Message>> GetMessagesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AiLog>> GetAiLogsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Notification>> GetNotificationsAsync(CancellationToken cancellationToken = default);
    Task<DashboardMetrics> GetDashboardMetricsAsync(CancellationToken cancellationToken = default);
    Task<WorkflowExecution> AddWorkflowExecutionAsync(WorkflowExecution execution, CancellationToken cancellationToken = default);
    Task AddAiLogAsync(AiLog log, CancellationToken cancellationToken = default);
    Task AddMessageAsync(Message message, CancellationToken cancellationToken = default);
    Task AddNotificationAsync(Notification notification, CancellationToken cancellationToken = default);
}
