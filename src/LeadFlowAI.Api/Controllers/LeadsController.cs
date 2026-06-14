using LeadFlowAI.Shared.Dtos;
using LeadFlowAI.Shared.Models;
using LeadFlowAI.Shared.Services;
using Microsoft.AspNetCore.Mvc;

namespace LeadFlowAI.Api.Controllers;

[ApiController]
[Route("api/v1/leads")]
public sealed class LeadsController(
    ILeadRepository repository,
    ILeadWorkflowService workflowService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<Lead>>> GetLeads(CancellationToken cancellationToken)
    {
        return Ok(await repository.GetLeadsAsync(cancellationToken));
    }

    [HttpGet("{leadId}")]
    public async Task<ActionResult<Lead>> GetLead(string leadId, CancellationToken cancellationToken)
    {
        var lead = await repository.GetLeadAsync(leadId, cancellationToken);
        return lead is null ? NotFound() : Ok(lead);
    }

    [HttpPost]
    public async Task<ActionResult<Lead>> CreateLead(CreateLeadRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) || string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest("Full name and email are required.");
        }

        var lead = await repository.CreateLeadAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetLead), new { leadId = lead.Id }, lead);
    }

    [HttpPatch("{leadId}/status")]
    public async Task<ActionResult<Lead>> UpdateStatus(string leadId, UpdateLeadStatusRequest request, CancellationToken cancellationToken)
    {
        var lead = await repository.UpdateLeadStatusAsync(leadId, request.Status, cancellationToken);
        return lead is null ? NotFound() : Ok(lead);
    }

    [HttpPost("{leadId}/qualify")]
    public async Task<ActionResult<Lead>> QualifyLead(string leadId, CancellationToken cancellationToken)
    {
        var lead = await workflowService.RunLeadQualificationAsync(leadId, cancellationToken);
        return lead is null ? NotFound() : Ok(lead);
    }

    [HttpPost("{leadId}/follow-up")]
    public async Task<ActionResult<object>> GenerateFollowUp(string leadId, CancellationToken cancellationToken)
    {
        var message = await workflowService.RunFollowUpGenerationAsync(leadId, cancellationToken);
        return message is null ? NotFound() : Ok(new { message });
    }
}
