namespace LeadFlowAI.Shared.Dtos;

public sealed record CreateLeadRequest(
    string FullName,
    string Email,
    string Phone,
    string Company,
    string Inquiry,
    string LeadSource = "Manual");
