using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using LeadFlowAI.Shared.Dtos;
using LeadFlowAI.Shared.Models;
using LeadFlowAI.Shared.Services;

namespace LeadFlowAI.Infrastructure.Services;

public sealed class AirtableLeadRepository : ILeadRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly AirtableOptions _options;
    private readonly HttpClient _httpClient;

    public AirtableLeadRepository(AirtableOptions options, HttpClient httpClient)
    {
        _options = options;
        _httpClient = httpClient;

        if (string.IsNullOrWhiteSpace(_options.ApiKey) || string.IsNullOrWhiteSpace(_options.BaseId))
        {
            throw new InvalidOperationException("Airtable ApiKey and BaseId are required when Storage:Provider is Airtable.");
        }

        _httpClient.BaseAddress = new Uri($"https://api.airtable.com/v0/{_options.BaseId}/");
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
    }

    public async Task<IReadOnlyList<Lead>> GetLeadsAsync(CancellationToken cancellationToken = default)
    {
        return await GetRecordsAsync("Leads", MapLead, cancellationToken);
    }

    public async Task<Lead?> GetLeadAsync(string leadId, CancellationToken cancellationToken = default)
    {
        var leads = await GetLeadsAsync(cancellationToken);
        return leads.FirstOrDefault(lead => lead.Id == leadId);
    }

    public async Task<Lead> CreateLeadAsync(CreateLeadRequest request, CancellationToken cancellationToken = default)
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

        await CreateRecordAsync("Leads", LeadFields(lead), cancellationToken);
        return lead;
    }

    public async Task<Lead?> UpdateLeadStatusAsync(string leadId, LeadStatus status, CancellationToken cancellationToken = default)
    {
        var record = await FindRecordByAppIdAsync("Leads", leadId, cancellationToken);
        if (record is null)
        {
            return null;
        }

        var fields = new Dictionary<string, object?>
        {
            ["Status"] = status.ToString(),
            ["LastUpdated"] = FormatDate(DateTimeOffset.UtcNow)
        };

        await PatchRecordAsync("Leads", record.Id, fields, cancellationToken);
        return await GetLeadAsync(leadId, cancellationToken);
    }

    public async Task<Lead?> UpdateLeadQualificationAsync(
        string leadId,
        int leadScore,
        string aiSummary,
        string recommendedAction,
        LeadStatus status,
        CancellationToken cancellationToken = default)
    {
        var record = await FindRecordByAppIdAsync("Leads", leadId, cancellationToken);
        if (record is null)
        {
            return null;
        }

        var fields = new Dictionary<string, object?>
        {
            ["LeadScore"] = leadScore,
            ["AiSummary"] = aiSummary,
            ["RecommendedAction"] = recommendedAction,
            ["Status"] = status.ToString(),
            ["LastUpdated"] = FormatDate(DateTimeOffset.UtcNow)
        };

        await PatchRecordAsync("Leads", record.Id, fields, cancellationToken);
        return await GetLeadAsync(leadId, cancellationToken);
    }

    public async Task<IReadOnlyList<WorkflowExecution>> GetWorkflowExecutionsAsync(CancellationToken cancellationToken = default)
    {
        return await GetRecordsAsync("WorkflowExecutions", MapWorkflowExecution, cancellationToken);
    }

    public async Task<IReadOnlyList<Message>> GetMessagesAsync(CancellationToken cancellationToken = default)
    {
        return await GetRecordsAsync("Messages", MapMessage, cancellationToken);
    }

    public async Task<IReadOnlyList<AiLog>> GetAiLogsAsync(CancellationToken cancellationToken = default)
    {
        return await GetRecordsAsync("AiLogs", MapAiLog, cancellationToken);
    }

    public async Task<IReadOnlyList<Notification>> GetNotificationsAsync(CancellationToken cancellationToken = default)
    {
        return await GetRecordsAsync("Notifications", MapNotification, cancellationToken);
    }

    public async Task<DashboardMetrics> GetDashboardMetricsAsync(CancellationToken cancellationToken = default)
    {
        var leads = await GetLeadsAsync(cancellationToken);
        var workflows = await GetWorkflowExecutionsAsync(cancellationToken);
        var aiLogs = await GetAiLogsAsync(cancellationToken);

        var totalLeads = leads.Count;
        var convertedLeads = leads.Count(lead => lead.Status == LeadStatus.Converted);

        return new DashboardMetrics(
            totalLeads,
            leads.Count(lead => lead.Status == LeadStatus.Qualified),
            convertedLeads,
            workflows.Count(workflow => workflow.Status == WorkflowStatus.Running),
            workflows.Count(workflow => workflow.Status == WorkflowStatus.Failed),
            aiLogs.Count(log => log.Provider == "OpenAI"),
            aiLogs.Count(log => log.Provider == "Claude"),
            totalLeads == 0 ? 0 : decimal.Round((decimal)convertedLeads / totalLeads * 100, 1));
    }

    public async Task<WorkflowExecution> AddWorkflowExecutionAsync(WorkflowExecution execution, CancellationToken cancellationToken = default)
    {
        await CreateRecordAsync("WorkflowExecutions", WorkflowExecutionFields(execution), cancellationToken);
        return execution;
    }

    public async Task AddAiLogAsync(AiLog log, CancellationToken cancellationToken = default)
    {
        await CreateRecordAsync("AiLogs", AiLogFields(log), cancellationToken);
    }

    public async Task AddMessageAsync(Message message, CancellationToken cancellationToken = default)
    {
        await CreateRecordAsync("Messages", MessageFields(message), cancellationToken);
    }

    public async Task AddNotificationAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        await CreateRecordAsync("Notifications", NotificationFields(notification), cancellationToken);
    }

    private async Task<IReadOnlyList<T>> GetRecordsAsync<T>(string tableName, Func<AirtableRecord, T> map, CancellationToken cancellationToken)
    {
        var results = new List<T>();
        string? offset = null;

        do
        {
            var url = string.IsNullOrWhiteSpace(offset)
                ? Uri.EscapeDataString(tableName)
                : $"{Uri.EscapeDataString(tableName)}?offset={Uri.EscapeDataString(offset)}";

            var page = await SendAirtableRequestAsync<AirtableListResponse>(
                () => _httpClient.GetAsync(url, cancellationToken),
                $"read records from {tableName}",
                cancellationToken) ?? new AirtableListResponse();

            results.AddRange(page.Records.Select(map));
            offset = page.Offset;
        }
        while (!string.IsNullOrWhiteSpace(offset));

        return results;
    }

    private async Task<AirtableRecord?> FindRecordByAppIdAsync(string tableName, string appId, CancellationToken cancellationToken)
    {
        var url = $"{Uri.EscapeDataString(tableName)}?filterByFormula={Uri.EscapeDataString($"{{Id}}='{appId}'")}";
        var response = await SendAirtableRequestAsync<AirtableListResponse>(
            () => _httpClient.GetAsync(url, cancellationToken),
            $"find record in {tableName}",
            cancellationToken);

        return response?.Records.FirstOrDefault();
    }

    private async Task CreateRecordAsync(string tableName, Dictionary<string, object?> fields, CancellationToken cancellationToken)
    {
        await SendAirtableRequestAsync<AirtableRecord>(
            () => _httpClient.PostAsJsonAsync(Uri.EscapeDataString(tableName), new AirtableCreateRequest(fields), JsonOptions, cancellationToken),
            $"create record in {tableName}",
            cancellationToken);
    }

    private async Task PatchRecordAsync(string tableName, string recordId, Dictionary<string, object?> fields, CancellationToken cancellationToken)
    {
        await SendAirtableRequestAsync<AirtableRecord>(
            () => _httpClient.PatchAsJsonAsync($"{Uri.EscapeDataString(tableName)}/{recordId}", new AirtableCreateRequest(fields), JsonOptions, cancellationToken),
            $"update record in {tableName}",
            cancellationToken);
    }

    private static async Task<T?> SendAirtableRequestAsync<T>(
        Func<Task<HttpResponseMessage>> sendRequest,
        string action,
        CancellationToken cancellationToken)
    {
        using var response = await sendRequest();
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Airtable refused the request to {action}. Status: {(int)response.StatusCode} {response.ReasonPhrase}. Response: {responseBody}");
        }

        return JsonSerializer.Deserialize<T>(responseBody, JsonOptions);
    }

    private static Dictionary<string, object?> LeadFields(Lead lead)
    {
        return new Dictionary<string, object?>
        {
            ["Id"] = lead.Id,
            ["FullName"] = lead.FullName,
            ["Email"] = lead.Email,
            ["Phone"] = lead.Phone,
            ["Company"] = lead.Company,
            ["LeadSource"] = lead.LeadSource,
            ["Inquiry"] = lead.Inquiry,
            ["Status"] = lead.Status.ToString(),
            ["LeadScore"] = lead.LeadScore,
            ["AiSummary"] = lead.AiSummary,
            ["RecommendedAction"] = lead.RecommendedAction,
            ["AssignedUser"] = lead.AssignedUser,
            ["CreatedOn"] = FormatDate(lead.CreatedOn),
            ["LastUpdated"] = FormatDate(lead.LastUpdated)
        };
    }

    private static Dictionary<string, object?> WorkflowExecutionFields(WorkflowExecution execution)
    {
        return new Dictionary<string, object?>
        {
            ["Id"] = execution.Id,
            ["WorkflowName"] = execution.WorkflowName,
            ["LeadId"] = execution.LeadId,
            ["StartedAt"] = FormatDate(execution.StartedAt),
            ["CompletedAt"] = execution.CompletedAt is null ? null : FormatDate(execution.CompletedAt.Value),
            ["Status"] = execution.Status.ToString(),
            ["DurationSeconds"] = execution.DurationSeconds,
            ["ErrorMessage"] = execution.ErrorMessage
        };
    }

    private static Dictionary<string, object?> MessageFields(Message message)
    {
        return new Dictionary<string, object?>
        {
            ["Id"] = message.Id,
            ["LeadId"] = message.LeadId,
            ["Channel"] = message.Channel,
            ["MessageBody"] = message.MessageBody,
            ["Status"] = message.Status,
            ["SentAt"] = message.SentAt is null ? null : FormatDate(message.SentAt.Value)
        };
    }

    private static Dictionary<string, object?> AiLogFields(AiLog log)
    {
        return new Dictionary<string, object?>
        {
            ["Id"] = log.Id,
            ["LeadId"] = log.LeadId,
            ["Provider"] = log.Provider,
            ["Model"] = log.Model,
            ["Prompt"] = log.Prompt,
            ["Response"] = log.Response,
            ["CreatedAt"] = FormatDate(log.CreatedAt)
        };
    }

    private static Dictionary<string, object?> NotificationFields(Notification notification)
    {
        return new Dictionary<string, object?>
        {
            ["Id"] = notification.Id,
            ["Type"] = notification.Type,
            ["Message"] = notification.Message,
            ["Status"] = notification.Status,
            ["CreatedAt"] = FormatDate(notification.CreatedAt)
        };
    }

    private static string FormatDate(DateTimeOffset value)
    {
        return value.UtcDateTime.ToString("yyyy-MM-dd");
    }

    private static Lead MapLead(AirtableRecord record)
    {
        return new Lead
        {
            Id = record.GetString("Id"),
            FullName = record.GetString("FullName"),
            Email = record.GetString("Email"),
            Phone = record.GetString("Phone"),
            Company = record.GetString("Company"),
            LeadSource = record.GetString("LeadSource"),
            Inquiry = record.GetString("Inquiry"),
            Status = record.GetEnum("Status", LeadStatus.New),
            LeadScore = record.GetInt("LeadScore"),
            AiSummary = record.GetString("AiSummary"),
            RecommendedAction = record.GetString("RecommendedAction"),
            AssignedUser = record.GetString("AssignedUser"),
            CreatedOn = record.GetDateTimeOffset("CreatedOn") ?? DateTimeOffset.UtcNow,
            LastUpdated = record.GetDateTimeOffset("LastUpdated") ?? DateTimeOffset.UtcNow
        };
    }

    private static WorkflowExecution MapWorkflowExecution(AirtableRecord record)
    {
        return new WorkflowExecution
        {
            Id = record.GetString("Id"),
            WorkflowName = record.GetString("WorkflowName"),
            LeadId = record.GetString("LeadId"),
            StartedAt = record.GetDateTimeOffset("StartedAt") ?? DateTimeOffset.UtcNow,
            CompletedAt = record.GetDateTimeOffset("CompletedAt"),
            Status = record.GetEnum("Status", WorkflowStatus.Running),
            DurationSeconds = record.GetDouble("DurationSeconds"),
            ErrorMessage = record.GetString("ErrorMessage")
        };
    }

    private static Message MapMessage(AirtableRecord record)
    {
        return new Message
        {
            Id = record.GetString("Id"),
            LeadId = record.GetString("LeadId"),
            Channel = record.GetString("Channel"),
            MessageBody = record.GetString("MessageBody"),
            Status = record.GetString("Status"),
            SentAt = record.GetDateTimeOffset("SentAt")
        };
    }

    private static AiLog MapAiLog(AirtableRecord record)
    {
        return new AiLog
        {
            Id = record.GetString("Id"),
            LeadId = record.GetString("LeadId"),
            Provider = record.GetString("Provider"),
            Model = record.GetString("Model"),
            Prompt = record.GetString("Prompt"),
            Response = record.GetString("Response"),
            CreatedAt = record.GetDateTimeOffset("CreatedAt") ?? DateTimeOffset.UtcNow
        };
    }

    private static Notification MapNotification(AirtableRecord record)
    {
        return new Notification
        {
            Id = record.GetString("Id"),
            Type = record.GetString("Type"),
            Message = record.GetString("Message"),
            Status = record.GetString("Status"),
            CreatedAt = record.GetDateTimeOffset("CreatedAt") ?? DateTimeOffset.UtcNow
        };
    }

    private sealed record AirtableCreateRequest(Dictionary<string, object?> Fields);

    private sealed class AirtableListResponse
    {
        public List<AirtableRecord> Records { get; set; } = [];
        public string? Offset { get; set; }
    }

    private sealed class AirtableRecord
    {
        public string Id { get; set; } = string.Empty;
        public Dictionary<string, JsonElement> Fields { get; set; } = [];

        public string GetString(string fieldName)
        {
            return Fields.TryGetValue(fieldName, out var value) && value.ValueKind != JsonValueKind.Null
                ? value.ToString()
                : string.Empty;
        }

        public int? GetInt(string fieldName)
        {
            return Fields.TryGetValue(fieldName, out var value) && value.TryGetInt32(out var number)
                ? number
                : null;
        }

        public double? GetDouble(string fieldName)
        {
            return Fields.TryGetValue(fieldName, out var value) && value.TryGetDouble(out var number)
                ? number
                : null;
        }

        public DateTimeOffset? GetDateTimeOffset(string fieldName)
        {
            return DateTimeOffset.TryParse(GetString(fieldName), out var dateTime)
                ? dateTime
                : null;
        }

        public TEnum GetEnum<TEnum>(string fieldName, TEnum fallback)
            where TEnum : struct
        {
            return Enum.TryParse<TEnum>(GetString(fieldName), out var value)
                ? value
                : fallback;
        }
    }
}
