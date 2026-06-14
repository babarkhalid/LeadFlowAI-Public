namespace LeadFlowAI.Shared.Models;

public sealed class WorkflowExecution
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string WorkflowName { get; set; } = string.Empty;
    public string LeadId { get; set; } = string.Empty;
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAt { get; set; }
    public WorkflowStatus Status { get; set; } = WorkflowStatus.Running;
    public double? DurationSeconds { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
}
