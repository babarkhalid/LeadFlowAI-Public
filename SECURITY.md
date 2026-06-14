# Security Notes

This repository is intended to be safe for public GitHub publishing.

## Secrets

Do not commit:

- Airtable access tokens
- Airtable base IDs if the base is private
- Claude or Anthropic API keys
- n8n webhook URLs
- API security keys
- Portal password storage files
- IIS publish profiles with credentials

Use environment variables, user secrets, or hosting-provider secret storage instead.

## Portal Authentication

The internal portal supports a configurable first-run username and password:

```powershell
$env:PortalAuth__UserName="Admin"
$env:PortalAuth__SeedPassword="CHANGE_THIS_FIRST_RUN_PASSWORD"
```

After first login, change the password from the portal. The local password hash file is ignored by Git:

```text
src/LeadFlowAI.Blazor/App_Data/internal-user.json
```

## API Authentication

Protected API endpoints require this header:

```text
X-LeadFlowAI-Key: YOUR_API_SECURITY_KEY
```

Set the key with:

```powershell
$env:ApiSecurity__ApiKey="YOUR_API_SECURITY_KEY"
```

## Reporting

If you find a security issue in this demo project, rotate any affected credentials immediately and remove the exposed value from Git history before publishing.
