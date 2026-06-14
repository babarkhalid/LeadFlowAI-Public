namespace LeadFlowAI.Shared.Models;

public sealed class Message
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string LeadId { get; set; } = string.Empty;
    public string Channel { get; set; } = "Email";
    public string MessageBody { get; set; } = string.Empty;
    public string Status { get; set; } = "Draft";
    public DateTimeOffset? SentAt { get; set; }
}
