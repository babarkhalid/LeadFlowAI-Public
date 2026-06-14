# LeadFlowAI

LeadFlowAI is a production-style AI automation platform for capturing, qualifying, and following up with inbound sales leads.

The project demonstrates a complete lead operations workflow:

```text
Public intake website -> n8n workflow -> ASP.NET Core API -> Airtable -> Claude AI -> internal Blazor portal
```

## What It Does

- Captures inbound leads from a public Blazor Server website.
- Sends lead data into an n8n workflow through a webhook.
- Stores leads, workflow logs, AI logs, messages, and notifications in Airtable.
- Uses Claude to qualify leads, calculate a lead score, summarize the inquiry, and recommend next actions.
- Generates a follow-up message for qualified leads.
- Provides a secured internal Blazor portal for dashboard metrics, leads, AI logs, messages, workflows, and failures.
- Exposes key business actions through a stdio MCP server for AI-agent integrations.
- Protects API endpoints with an API key header.

## Projects

| Project | Purpose |
| --- | --- |
| `LeadFlowAI.Website` | Public lead intake website |
| `LeadFlowAI.Api` | Protected REST API for leads, workflow operations, and health checks |
| `LeadFlowAI.Blazor` | Internal secured admin portal |
| `LeadFlowAI.Infrastructure` | Airtable, Claude, mock, and workflow service implementations |
| `LeadFlowAI.Shared` | Shared models, DTOs, and service contracts |
| `LeadFlowAI.McpServer` | MCP stdio server exposing LeadFlowAI tools |
| `LeadFlowAI.Tests` | Smoke tests |

## Tech Stack

- .NET 9
- ASP.NET Core Web API
- Blazor Server
- Airtable
- Claude API
- n8n Cloud
- MCP stdio server
- IIS / Windows Server deployment

## Configuration

No secrets are stored in this repository. Runtime values should be supplied through environment variables, user secrets, or hosting configuration.

Common environment variables:

```powershell
$env:Storage__Provider="Airtable"
$env:Airtable__ApiKey="YOUR_AIRTABLE_ACCESS_TOKEN"
$env:Airtable__BaseId="YOUR_AIRTABLE_BASE_ID"

$env:AI__Provider="Claude"
$env:Claude__ApiKey="YOUR_CLAUDE_API_KEY"
$env:Claude__Model="claude-sonnet-4-6"

$env:ApiSecurity__ApiKey="YOUR_API_SECURITY_KEY"
$env:N8n__LeadIntakeWebhookUrl="YOUR_N8N_PRODUCTION_WEBHOOK_URL"

$env:PortalAuth__UserName="Admin"
$env:PortalAuth__SeedPassword="CHANGE_THIS_FIRST_RUN_PASSWORD"
```

The portal stores its changed password in `src/LeadFlowAI.Blazor/App_Data/internal-user.json`. That file is intentionally ignored by Git.

## Run Locally

Build the solution:

```powershell
dotnet build
```

Run the API:

```powershell
dotnet run --project src\LeadFlowAI.Api
```

Run the internal portal:

```powershell
dotnet run --project src\LeadFlowAI.Blazor
```

Run the public intake website:

```powershell
dotnet run --project src\LeadFlowAI.Website
```

Run the MCP server:

```powershell
dotnet run --project src\LeadFlowAI.McpServer
```

## Documentation

- [Implementation Specification](docs/IMPLEMENTATION_SPEC.md)
- [Windows IIS Deployment Guide](docs/WINDOWS_IIS_API_DEPLOYMENT.md)
- [MCP Server Guide](docs/MCP_SERVER.md)
- [Security Notes](SECURITY.md)

## Public Repository Safety

Before publishing, confirm:

- No real Airtable, Claude, n8n, or API keys are committed.
- No live webhook URLs are committed.
- No local password store file is committed.
- Production credentials are set only through secure environment variables or hosting configuration.
