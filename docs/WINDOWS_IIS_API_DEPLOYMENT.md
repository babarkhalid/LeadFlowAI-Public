# Publish LeadFlowAI API to Windows Server with IIS

This guide publishes `LeadFlowAI.Api` to a Windows Server and exposes it publicly for n8n Cloud.

## 1. Install Server Prerequisites

On the Windows Server, install:

- IIS
- ASP.NET Core Hosting Bundle for .NET 9

After installing the hosting bundle, restart IIS:

```powershell
iisreset
```

## 2. Publish the API

Run this from the project folder on your development machine:

```powershell
dotnet publish src\LeadFlowAI.Api\LeadFlowAI.Api.csproj -c Release -o .\publish\LeadFlowAI.Api
```

Copy everything inside:

```text
publish\LeadFlowAI.Api
```

to a folder on the server, for example:

```text
C:\inetpub\LeadFlowAI.Api
```

## 3. Create IIS Site

In IIS Manager:

1. Right-click `Sites`.
2. Select `Add Website`.
3. Site name:

```text
LeadFlowAI.Api
```

4. Physical path:

```text
C:\inetpub\LeadFlowAI.Api
```

5. Binding:

```text
Type: https
Host name: api.yourdomain.com
Port: 443
```

Use your SSL certificate for the HTTPS binding.

## 4. Set App Pool

In IIS:

1. Open `Application Pools`.
2. Select the pool for `LeadFlowAI.Api`.
3. Set `.NET CLR version` to:

```text
No Managed Code
```

4. Restart the app pool.

## 5. Configure Environment Variables

Set these environment variables on the server.

You can set them at the machine level:

```powershell
[Environment]::SetEnvironmentVariable("Storage__Provider", "Airtable", "Machine")
[Environment]::SetEnvironmentVariable("Airtable__ApiKey", "YOUR_AIRTABLE_ACCESS_TOKEN", "Machine")
[Environment]::SetEnvironmentVariable("Airtable__BaseId", "YOUR_AIRTABLE_BASE_ID", "Machine")

[Environment]::SetEnvironmentVariable("AI__Provider", "Claude", "Machine")
[Environment]::SetEnvironmentVariable("Claude__ApiKey", "YOUR_CLAUDE_API_KEY", "Machine")
[Environment]::SetEnvironmentVariable("Claude__Model", "claude-sonnet-4-6", "Machine")

[Environment]::SetEnvironmentVariable("ApiSecurity__ApiKey", "YOUR_PUBLIC_API_SECRET", "Machine")
```

Then restart IIS:

```powershell
iisreset
```

## 6. Test Public API

Open:

```text
https://api.yourdomain.com/health
```

Expected response:

```json
{
  "status": "Healthy"
}
```

Open Swagger:

```text
https://api.yourdomain.com/swagger
```

For protected API requests, include:

```text
X-LeadFlowAI-Key: YOUR_PUBLIC_API_SECRET
```

## 7. Test From PowerShell

```powershell
$headers = @{
  "X-LeadFlowAI-Key" = "YOUR_PUBLIC_API_SECRET"
}

Invoke-RestMethod `
  -Uri "https://api.yourdomain.com/api/v1/leads" `
  -Headers $headers
```

## 8. n8n Cloud Usage

In every n8n HTTP Request node:

Add header:

```text
X-LeadFlowAI-Key
```

Value:

```text
YOUR_PUBLIC_API_SECRET
```

Use your public API base URL:

```text
https://api.yourdomain.com
```

## 9. Publish the Public Intake Website

The public lead intake website is a separate project:

```text
src\LeadFlowAI.Website
```

Publish it with:

```powershell
dotnet publish src\LeadFlowAI.Website\LeadFlowAI.Website.csproj -c Release -o .\publish\LeadFlowAI.Website
```

Copy the output to the server, for example:

```text
C:\inetpub\LeadFlowAI.Website
```

Create a separate IIS site, for example:

```text
https://leadflow.example.com
```

Set this environment variable for the website:

```powershell
[Environment]::SetEnvironmentVariable(
  "N8n__LeadIntakeWebhookUrl",
  "https://YOUR_N8N_SUBDOMAIN.app.n8n.cloud/webhook/lead-intake",
  "Machine"
)
```

Restart IIS:

```powershell
iisreset
```

## 10. Publish the Internal Portal

The secured internal dashboard is a separate Blazor Server project:

```text
src\LeadFlowAI.Blazor
```

Publish it with:

```powershell
dotnet publish src\LeadFlowAI.Blazor\LeadFlowAI.Blazor.csproj -c Release -o .\publish\LeadFlowAI.Blazor
```

Set the same Airtable and Claude variables used by the API if the portal should read live production data.

For the portal's first-run login, set:

```powershell
[Environment]::SetEnvironmentVariable("PortalAuth__UserName", "Admin", "Machine")
[Environment]::SetEnvironmentVariable("PortalAuth__SeedPassword", "CHANGE_THIS_FIRST_RUN_PASSWORD", "Machine")
```

After the first login, change the password from the portal.
