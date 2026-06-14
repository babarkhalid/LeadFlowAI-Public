namespace LeadFlowAI.Shared.Models;

public sealed class Lead
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Company { get; set; } = string.Empty;
    public string LeadSource { get; set; } = "Manual";
    public string Inquiry { get; set; } = string.Empty;
    public LeadStatus Status { get; set; } = LeadStatus.New;
    public int? LeadScore { get; set; }
    public string AiSummary { get; set; } = string.Empty;
    public string RecommendedAction { get; set; } = string.Empty;
    public string AssignedUser { get; set; } = string.Empty;
    public DateTimeOffset CreatedOn { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset LastUpdated { get; set; } = DateTimeOffset.UtcNow;
}
