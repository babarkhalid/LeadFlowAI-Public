namespace LeadFlowAI.Shared.Models;

public sealed class AiLog
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string LeadId { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string Prompt { get; set; } = string.Empty;
    public string Response { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
