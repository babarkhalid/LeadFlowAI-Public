# LeadFlowAI MCP Server

The MCP server exposes LeadFlowAI business actions to MCP-compatible AI clients.

## Tools

- `create_lead`
- `get_lead`
- `update_lead_status`
- `trigger_follow_up`
- `dashboard_metrics`

## Publish Output

```text
publish\LeadFlowAI.McpServer
```

## Run

Set the same environment variables used by the portal/API if you want the MCP server to use Airtable and Claude:

```powershell
$env:Storage__Provider="Airtable"
$env:Airtable__ApiKey="YOUR_AIRTABLE_ACCESS_TOKEN"
$env:Airtable__BaseId="YOUR_AIRTABLE_BASE_ID"

$env:AI__Provider="Claude"
$env:Claude__ApiKey="YOUR_CLAUDE_API_KEY"
$env:Claude__Model="claude-sonnet-4-6"

dotnet .\publish\LeadFlowAI.McpServer\LeadFlowAI.McpServer.dll
```

If these variables are missing, the server falls back to local in-memory/mock behavior.

## MCP Client Command

Use this command in an MCP client that supports stdio servers:

```text
dotnet
```

Arguments:

```text
.\publish\LeadFlowAI.McpServer\LeadFlowAI.McpServer.dll
```

