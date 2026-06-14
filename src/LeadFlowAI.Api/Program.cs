using LeadFlowAI.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddLeadFlowInfrastructure(builder.Configuration);
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exception = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";

        await context.Response.WriteAsJsonAsync(new
        {
            error = "The API failed while processing the request.",
            detail = exception?.Message
        });
    });
});

app.UseHttpsRedirection();
app.UseMiddleware<ApiKeyMiddleware>();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));
app.MapGet("/swagger/v1/swagger.json", () => Results.Json(OpenApiDocumentFactory.Create()));
app.MapGet("/swagger", () => Results.Redirect("/swagger/index.html"));
app.MapGet("/swagger/index.html", () => Results.Content(SwaggerUi.Html, "text/html"));

app.Run();

internal sealed class ApiKeyMiddleware(RequestDelegate next, IConfiguration configuration)
{
    public const string HeaderName = "X-LeadFlowAI-Key";

    public async Task InvokeAsync(HttpContext context)
    {
        if (IsPublicPath(context.Request.Path))
        {
            await next(context);
            return;
        }

        var configuredApiKey = configuration["ApiSecurity:ApiKey"];
        if (string.IsNullOrWhiteSpace(configuredApiKey))
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "API key authentication is enabled, but ApiSecurity:ApiKey is not configured."
            });
            return;
        }

        if (!context.Request.Headers.TryGetValue(HeaderName, out var providedApiKey)
            || !string.Equals(providedApiKey, configuredApiKey, StringComparison.Ordinal))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new
            {
                error = $"Missing or invalid {HeaderName} header."
            });
            return;
        }

        await next(context);
    }

    private static bool IsPublicPath(PathString path)
    {
        return path.StartsWithSegments("/swagger")
            || path.StartsWithSegments("/health");
    }
}

internal static class SwaggerUi
{
    public const string Html = """
        <!doctype html>
        <html lang="en">
        <head>
          <meta charset="utf-8">
          <title>LeadFlowAI API</title>
          <link rel="stylesheet" href="https://unpkg.com/swagger-ui-dist@5/swagger-ui.css">
        </head>
        <body>
          <div id="swagger-ui"></div>
          <script src="https://unpkg.com/swagger-ui-dist@5/swagger-ui-bundle.js"></script>
          <script>
            window.ui = SwaggerUIBundle({
              url: '/swagger/v1/swagger.json',
              dom_id: '#swagger-ui'
            });
          </script>
        </body>
        </html>
        """;
}

internal static class OpenApiDocumentFactory
{
    public static object Create()
    {
        return new Dictionary<string, object?>
        {
            ["openapi"] = "3.0.1",
            ["info"] = new Dictionary<string, object?>
            {
                ["title"] = "LeadFlowAI API",
                ["version"] = "v1",
                ["description"] = "Lead qualification, workflow monitoring, and AI log endpoints."
            },
            ["paths"] = new Dictionary<string, object?>
            {
                ["/api/v1/leads"] = new Dictionary<string, object?>
                {
                    ["get"] = Operation("List leads", "Returns all leads.", "Leads", SchemaArrayRef("Lead")),
                    ["post"] = Operation("Create lead", "Creates a new lead.", "Leads", SchemaRef("Lead"), SchemaRef("CreateLeadRequest"))
                },
                ["/api/v1/leads/{leadId}"] = new Dictionary<string, object?>
                {
                    ["get"] = Operation("Get lead", "Returns one lead by application Id.", "Leads", SchemaRef("Lead"), null, LeadIdParameter())
                },
                ["/api/v1/leads/{leadId}/status"] = new Dictionary<string, object?>
                {
                    ["patch"] = Operation("Update lead status", "Updates a lead status.", "Leads", SchemaRef("Lead"), SchemaRef("UpdateLeadStatusRequest"), LeadIdParameter())
                },
                ["/api/v1/leads/{leadId}/qualify"] = new Dictionary<string, object?>
                {
                    ["post"] = Operation("Qualify lead", "Runs the lead qualification workflow.", "Workflows", SchemaRef("Lead"), null, LeadIdParameter())
                },
                ["/api/v1/leads/{leadId}/follow-up"] = new Dictionary<string, object?>
                {
                    ["post"] = Operation("Generate follow-up", "Runs the follow-up generation workflow.", "Workflows", InlineObject(("message", "string")), null, LeadIdParameter())
                },
                ["/api/v1/operations/metrics"] = new Dictionary<string, object?>
                {
                    ["get"] = Operation("Dashboard metrics", "Returns dashboard metrics.", "Operations", SchemaRef("DashboardMetrics"))
                },
                ["/api/v1/operations/workflows"] = new Dictionary<string, object?>
                {
                    ["get"] = Operation("Workflow executions", "Returns workflow execution logs.", "Operations", SchemaArrayRef("WorkflowExecution"))
                },
                ["/api/v1/operations/messages"] = new Dictionary<string, object?>
                {
                    ["get"] = Operation("Messages", "Returns generated messages.", "Operations", SchemaArrayRef("Message"))
                },
                ["/api/v1/operations/ai-logs"] = new Dictionary<string, object?>
                {
                    ["get"] = Operation("AI logs", "Returns AI request/response logs.", "Operations", SchemaArrayRef("AiLog"))
                },
                ["/api/v1/operations/notifications"] = new Dictionary<string, object?>
                {
                    ["get"] = Operation("Notifications", "Returns system notifications.", "Operations", SchemaArrayRef("Notification"))
                }
            },
            ["components"] = new Dictionary<string, object?>
            {
                ["schemas"] = Schemas(),
                ["securitySchemes"] = new Dictionary<string, object?>
                {
                    ["ApiKey"] = new Dictionary<string, object?>
                    {
                        ["type"] = "apiKey",
                        ["in"] = "header",
                        ["name"] = ApiKeyMiddleware.HeaderName
                    }
                }
            },
            ["security"] = new[]
            {
                new Dictionary<string, string[]> { ["ApiKey"] = [] }
            }
        };
    }

    private static Dictionary<string, object?> Operation(
        string summary,
        string description,
        string tag,
        object responseSchema,
        object? requestSchema = null,
        params object[] parameters)
    {
        var operation = new Dictionary<string, object?>
        {
            ["tags"] = new[] { tag },
            ["summary"] = summary,
            ["description"] = description,
            ["parameters"] = parameters,
            ["responses"] = new Dictionary<string, object?>
            {
                ["200"] = JsonResponse("Success", responseSchema),
                ["400"] = new Dictionary<string, object?> { ["description"] = "Bad request" },
                ["404"] = new Dictionary<string, object?> { ["description"] = "Not found" }
            }
        };

        if (requestSchema is not null)
        {
            operation["requestBody"] = new Dictionary<string, object?>
            {
                ["required"] = true,
                ["content"] = new Dictionary<string, object?>
                {
                    ["application/json"] = new Dictionary<string, object?>
                    {
                        ["schema"] = requestSchema
                    }
                }
            };
        }

        return operation;
    }

    private static Dictionary<string, object?> JsonResponse(string description, object schema)
    {
        return new Dictionary<string, object?>
        {
            ["description"] = description,
            ["content"] = new Dictionary<string, object?>
            {
                ["application/json"] = new Dictionary<string, object?>
                {
                    ["schema"] = schema
                }
            }
        };
    }

    private static Dictionary<string, object?> LeadIdParameter()
    {
        return new Dictionary<string, object?>
        {
            ["name"] = "leadId",
            ["in"] = "path",
            ["required"] = true,
            ["schema"] = new Dictionary<string, object?> { ["type"] = "string" }
        };
    }

    private static Dictionary<string, object?> SchemaRef(string name)
    {
        return new Dictionary<string, object?> { ["$ref"] = $"#/components/schemas/{name}" };
    }

    private static Dictionary<string, object?> SchemaArrayRef(string name)
    {
        return new Dictionary<string, object?>
        {
            ["type"] = "array",
            ["items"] = SchemaRef(name)
        };
    }

    private static Dictionary<string, object?> InlineObject(params (string Name, string Type)[] properties)
    {
        return new Dictionary<string, object?>
        {
            ["type"] = "object",
            ["properties"] = properties.ToDictionary(
                property => property.Name,
                property => (object?)new Dictionary<string, object?> { ["type"] = property.Type })
        };
    }

    private static Dictionary<string, object?> Schemas()
    {
        return new Dictionary<string, object?>
        {
            ["CreateLeadRequest"] = InlineObject(
                ("fullName", "string"),
                ("email", "string"),
                ("phone", "string"),
                ("company", "string"),
                ("inquiry", "string"),
                ("leadSource", "string")),
            ["UpdateLeadStatusRequest"] = InlineObject(("status", "string")),
            ["Lead"] = InlineObject(
                ("id", "string"),
                ("fullName", "string"),
                ("email", "string"),
                ("phone", "string"),
                ("company", "string"),
                ("leadSource", "string"),
                ("inquiry", "string"),
                ("status", "string"),
                ("aiSummary", "string"),
                ("recommendedAction", "string"),
                ("assignedUser", "string")),
            ["WorkflowExecution"] = InlineObject(
                ("id", "string"),
                ("workflowName", "string"),
                ("leadId", "string"),
                ("status", "string"),
                ("errorMessage", "string")),
            ["Message"] = InlineObject(
                ("id", "string"),
                ("leadId", "string"),
                ("channel", "string"),
                ("messageBody", "string"),
                ("status", "string")),
            ["AiLog"] = InlineObject(
                ("id", "string"),
                ("leadId", "string"),
                ("provider", "string"),
                ("model", "string"),
                ("prompt", "string"),
                ("response", "string")),
            ["Notification"] = InlineObject(
                ("id", "string"),
                ("type", "string"),
                ("message", "string"),
                ("status", "string")),
            ["DashboardMetrics"] = InlineObject(
                ("totalLeads", "integer"),
                ("qualifiedLeads", "integer"),
                ("convertedLeads", "integer"),
                ("runningWorkflows", "integer"),
                ("failedWorkflows", "integer"),
                ("openAiRequests", "integer"),
                ("claudeRequests", "integer"),
                ("conversionRate", "number"))
        };
    }
}
