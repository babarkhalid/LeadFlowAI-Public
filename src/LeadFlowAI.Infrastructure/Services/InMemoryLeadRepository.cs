using LeadFlowAI.Shared.Dtos;
using LeadFlowAI.Shared.Models;
using LeadFlowAI.Shared.Services;

namespace LeadFlowAI.Infrastructure.Services;

public sealed class InMemoryLeadRepository : ILeadRepository
{
    private readonly List<Lead> _leads = [];
    private readonly List<WorkflowExecution> _workflowExecutions = [];
    private readonly List<Message> _messages = [];
    private readonly List<AiLog> _aiLogs = [];
    private readonly List<Notification> _notifications = [];
    private readonly object _lock = new();

    public InMemoryLeadRepository()
    {
        var lead = new Lead
        {
            FullName = "Ayesha Khan",
            Email = "ayesha@example.com",
            Phone = "+92 300 555 0101",
            Company = "Northstar Logistics",
            LeadSource = "Website",
            Inquiry = "Looking for automation around new customer onboarding.",
            Status = LeadStatus.Qualified,
            LeadScore = 87,
            AiSummary = "Strong fit. The lead has a clear automation need and business urgency.",
            RecommendedAction = "Send a tailored onboarding automation proposal.",
            CreatedOn = DateTimeOffset.UtcNow.AddDays(-2),
            LastUpdated = DateTimeOffset.UtcNow.AddHours(-6)
        };

        _leads.Add(lead);
        _aiLogs.Add(new AiLog
        {
            LeadId = lead.Id,
            Provider = "OpenAI",
            Model = "mock-lead-scorer",
            Prompt = "Score and summarize the lead inquiry.",
            Response = "Score: 87. Recommended action: Send proposal."
        });
        _workflowExecutions.Add(new WorkflowExecution
        {
            WorkflowName = "Lead Qualification",
            LeadId = lead.Id,
            StartedAt = DateTimeOffset.UtcNow.AddHours(-6),
            CompletedAt = DateTimeOffset.UtcNow.AddHours(-6).AddSeconds(4),
            Status = WorkflowStatus.Success,
            DurationSeconds = 4
        });
        _messages.Add(new Message
        {
            LeadId = lead.Id,
            MessageBody = "Hi Ayesha, thanks for reaching out. I can share a tailored onboarding automation proposal this week."
        });
    }

    public Task<IReadOnlyList<Lead>> GetLeadsAsync(CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<Lead>>(_leads.OrderByDescending(lead => lead.CreatedOn).ToList());
        }
    }

    public Task<Lead?> GetLeadAsync(string leadId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return Task.FromResult(_leads.FirstOrDefault(lead => lead.Id == leadId));
        }
    }

    public Task<Lead> CreateLeadAsync(CreateLeadRequest request, CancellationToken cancellationToken = default)
    {
        var lead = new Lead
        {
            FullName = request.FullName,
            Email = request.Email,
            Phone = request.Phone,
            Company = request.Company,
            Inquiry = request.Inquiry,
            LeadSource = string.IsNullOrWhiteSpace(request.LeadSource) ? "Manual" : request.LeadSource
        };

        lock (_lock)
        {
            _leads.Add(lead);
        }

        return Task.FromResult(lead);
    }

    public Task<Lead?> UpdateLeadStatusAsync(string leadId, LeadStatus status, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var lead = _leads.FirstOrDefault(item => item.Id == leadId);
            if (lead is null)
            {
                return Task.FromResult<Lead?>(null);
            }

            lead.Status = status;
            lead.LastUpdated = DateTimeOffset.UtcNow;
            return Task.FromResult<Lead?>(lead);
        }
    }

    public Task<Lead?> UpdateLeadQualificationAsync(
        string leadId,
        int leadScore,
        string aiSummary,
        string recommendedAction,
        LeadStatus status,
        CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var lead = _leads.FirstOrDefault(item => item.Id == leadId);
            if (lead is null)
            {
                return Task.FromResult<Lead?>(null);
            }

            lead.LeadScore = leadScore;
            lead.AiSummary = aiSummary;
            lead.RecommendedAction = recommendedAction;
            lead.Status = status;
            lead.LastUpdated = DateTimeOffset.UtcNow;

            return Task.FromResult<Lead?>(lead);
        }
    }

    public Task<IReadOnlyList<WorkflowExecution>> GetWorkflowExecutionsAsync(CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<WorkflowExecution>>(_workflowExecutions.OrderByDescending(item => item.StartedAt).ToList());
        }
    }

    public Task<IReadOnlyList<Message>> GetMessagesAsync(CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<Message>>(_messages.OrderByDescending(item => item.Id).ToList());
        }
    }

    public Task<IReadOnlyList<AiLog>> GetAiLogsAsync(CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<AiLog>>(_aiLogs.OrderByDescending(item => item.CreatedAt).ToList());
        }
    }

    public Task<IReadOnlyList<Notification>> GetNotificationsAsync(CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<Notification>>(_notifications.OrderByDescending(item => item.CreatedAt).ToList());
        }
    }

    public Task<DashboardMetrics> GetDashboardMetricsAsync(CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var totalLeads = _leads.Count;
            var convertedLeads = _leads.Count(lead => lead.Status == LeadStatus.Converted);

            var metrics = new DashboardMetrics(
                totalLeads,
                _leads.Count(lead => lead.Status == LeadStatus.Qualified),
                convertedLeads,
                _workflowExecutions.Count(execution => execution.Status == WorkflowStatus.Running),
                _workflowExecutions.Count(execution => execution.Status == WorkflowStatus.Failed),
                _aiLogs.Count(log => log.Provider == "OpenAI"),
                _aiLogs.Count(log => log.Provider == "Claude"),
                totalLeads == 0 ? 0 : decimal.Round((decimal)convertedLeads / totalLeads * 100, 1));

            return Task.FromResult(metrics);
        }
    }

    public Task<WorkflowExecution> AddWorkflowExecutionAsync(WorkflowExecution execution, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            _workflowExecutions.Add(execution);
        }

        return Task.FromResult(execution);
    }

    public Task AddAiLogAsync(AiLog log, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            _aiLogs.Add(log);
        }

        return Task.CompletedTask;
    }

    public Task AddMessageAsync(Message message, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            _messages.Add(message);
        }

        return Task.CompletedTask;
    }

    public Task AddNotificationAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            _notifications.Add(notification);
        }

        return Task.CompletedTask;
    }
}
