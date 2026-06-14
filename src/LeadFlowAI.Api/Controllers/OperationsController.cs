using LeadFlowAI.Shared.Dtos;
using LeadFlowAI.Shared.Models;
using LeadFlowAI.Shared.Services;
using Microsoft.AspNetCore.Mvc;

namespace LeadFlowAI.Api.Controllers;

[ApiController]
[Route("api/v1/operations")]
public sealed class OperationsController(ILeadRepository repository) : ControllerBase
{
    [HttpGet("metrics")]
    public async Task<ActionResult<DashboardMetrics>> GetMetrics(CancellationToken cancellationToken)
    {
        return Ok(await repository.GetDashboardMetricsAsync(cancellationToken));
    }

    [HttpGet("workflows")]
    public async Task<ActionResult<IReadOnlyList<WorkflowExecution>>> GetWorkflows(CancellationToken cancellationToken)
    {
        return Ok(await repository.GetWorkflowExecutionsAsync(cancellationToken));
    }

    [HttpGet("messages")]
    public async Task<ActionResult<IReadOnlyList<Message>>> GetMessages(CancellationToken cancellationToken)
    {
        return Ok(await repository.GetMessagesAsync(cancellationToken));
    }

    [HttpGet("ai-logs")]
    public async Task<ActionResult<IReadOnlyList<AiLog>>> GetAiLogs(CancellationToken cancellationToken)
    {
        return Ok(await repository.GetAiLogsAsync(cancellationToken));
    }

    [HttpGet("notifications")]
    public async Task<ActionResult<IReadOnlyList<Notification>>> GetNotifications(CancellationToken cancellationToken)
    {
        return Ok(await repository.GetNotificationsAsync(cancellationToken));
    }
}
