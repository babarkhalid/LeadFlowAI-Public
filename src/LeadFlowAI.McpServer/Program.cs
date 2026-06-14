using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using LeadFlowAI.Infrastructure.Services;
using LeadFlowAI.Shared.Dtos;
using LeadFlowAI.Shared.Models;
using LeadFlowAI.Shared.Services;

var server = new LeadFlowMcpServer();
await server.RunAsync();

internal sealed class LeadFlowMcpServer
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    private readonly ILeadRepository _repository;
    private readonly ILeadWorkflowService _workflowService;

    public LeadFlowMcpServer()
    {
        _repository = CreateRepository();
        var qualificationService = CreateQualificationService(_repository);
        var followUpService = CreateFollowUpService(_repository);
        _workflowService = new LeadWorkflowService(_repository, qualificationService, followUpService);
    }

    public async Task RunAsync()
    {
        while (true)
        {
            var message = await ReadMessageAsync(Console.OpenStandardInput());
            if (message is null)
            {
                return;
            }

            var response = await HandleMessageAsync(message.Value);
            if (response is not null)
            {
                await WriteMessageAsync(Console.OpenStandardOutput(), response);
            }
        }
    }

    private async Task<JsonObject?> HandleMessageAsync(JsonElement message)
    {
        var id = message.TryGetProperty("id", out var idElement) ? idElement.Clone() : default;
        var method = message.TryGetProperty("method", out var methodElement) ? methodElement.GetString() : string.Empty;

        try
        {
            return method switch
            {
                "initialize" => Response(id, new
                {
                    protocolVersion = "2024-11-05",
                    capabilities = new { tools = new { } },
                    serverInfo = new { name = "LeadFlowAI.McpServer", version = "1.0.0" }
                }),
                "tools/list" => Response(id, new { tools = Tools() }),
                "tools/call" => Response(id, await CallToolAsync(message.GetProperty("params"))),
                "ping" => Response(id, new { }),
                "notifications/initialized" => null,
                _ => Error(id, -32601, $"Unknown MCP method: {method}")
            };
        }
        catch (Exception ex)
        {
            return Error(id, -32000, ex.Message);
        }
    }

    private async Task<object> CallToolAsync(JsonElement parameters)
    {
        var name = parameters.GetProperty("name").GetString() ?? string.Empty;
        var arguments = parameters.TryGetProperty("arguments", out var args) ? args : default;

        var result = name switch
        {
            "create_lead" => await CreateLeadAsync(arguments),
            "get_lead" => await GetLeadAsync(arguments),
            "update_lead_status" => await UpdateLeadStatusAsync(arguments),
            "trigger_follow_up" => await TriggerFollowUpAsync(arguments),
            "dashboard_metrics" => await DashboardMetricsAsync(),
            _ => throw new InvalidOperationException($"Unknown tool: {name}")
        };

        return new
        {
            content = new[]
            {
                new
                {
                    type = "text",
                    text = JsonSerializer.Serialize(result, JsonOptions)
                }
            },
            isError = false
        };
    }

    private async Task<object> CreateLeadAsync(JsonElement arguments)
    {
        var request = new CreateLeadRequest(
            RequiredString(arguments, "fullName"),
            RequiredString(arguments, "email"),
            OptionalString(arguments, "phone"),
            OptionalString(arguments, "company"),
            RequiredString(arguments, "inquiry"),
            OptionalString(arguments, "leadSource", "MCP"));

        return await _repository.CreateLeadAsync(request);
    }

    private async Task<object> GetLeadAsync(JsonElement arguments)
    {
        var lead = await _repository.GetLeadAsync(RequiredString(arguments, "leadId"));
        return lead is null ? new { error = "Lead not found." } : lead;
    }

    private async Task<object> UpdateLeadStatusAsync(JsonElement arguments)
    {
        var leadId = RequiredString(arguments, "leadId");
        var statusText = RequiredString(arguments, "status");

        if (!Enum.TryParse<LeadStatus>(statusText, ignoreCase: true, out var status))
        {
            throw new InvalidOperationException($"Invalid lead status: {statusText}");
        }

        var lead = await _repository.UpdateLeadStatusAsync(leadId, status);
        return lead is null ? new { error = "Lead not found." } : lead;
    }

    private async Task<object> TriggerFollowUpAsync(JsonElement arguments)
    {
        var leadId = RequiredString(arguments, "leadId");
        var message = await _workflowService.RunFollowUpGenerationAsync(leadId);

        return message is null
            ? new { error = "Lead not found." }
            : new { leadId, message };
    }

    private async Task<object> DashboardMetricsAsync()
    {
        return await _repository.GetDashboardMetricsAsync();
    }

    private static ILeadRepository CreateRepository()
    {
        var storageProvider = Environment.GetEnvironmentVariable("Storage__Provider");
        if (!string.Equals(storageProvider, "Airtable", StringComparison.OrdinalIgnoreCase))
        {
            return new InMemoryLeadRepository();
        }

        return new AirtableLeadRepository(new AirtableOptions
        {
            ApiKey = Environment.GetEnvironmentVariable("Airtable__ApiKey") ?? string.Empty,
            BaseId = Environment.GetEnvironmentVariable("Airtable__BaseId") ?? string.Empty
        }, new HttpClient());
    }

    private static ILeadQualificationService CreateQualificationService(ILeadRepository repository)
    {
        var aiProvider = Environment.GetEnvironmentVariable("AI__Provider");
        if (!string.Equals(aiProvider, "Claude", StringComparison.OrdinalIgnoreCase))
        {
            return new MockLeadQualificationService(repository);
        }

        return new ClaudeLeadQualificationService(repository, CreateClaudeClient());
    }

    private static IFollowUpService CreateFollowUpService(ILeadRepository repository)
    {
        var aiProvider = Environment.GetEnvironmentVariable("AI__Provider");
        if (!string.Equals(aiProvider, "Claude", StringComparison.OrdinalIgnoreCase))
        {
            return new MockFollowUpService(repository);
        }

        return new ClaudeFollowUpService(repository, CreateClaudeClient());
    }

    private static ClaudeApiClient CreateClaudeClient()
    {
        return new ClaudeApiClient(new ClaudeOptions
        {
            ApiKey = Environment.GetEnvironmentVariable("Claude__ApiKey") ?? string.Empty,
            Model = Environment.GetEnvironmentVariable("Claude__Model") ?? "claude-sonnet-4-6"
        }, new HttpClient());
    }

    private static IReadOnlyList<object> Tools()
    {
        return
        [
            Tool("create_lead", "Create a lead in LeadFlowAI.", new Dictionary<string, object?>
            {
                ["fullName"] = StringSchema("Lead full name"),
                ["email"] = StringSchema("Lead email"),
                ["phone"] = StringSchema("Lead phone"),
                ["company"] = StringSchema("Company name"),
                ["inquiry"] = StringSchema("Lead inquiry"),
                ["leadSource"] = StringSchema("Lead source")
            }, ["fullName", "email", "inquiry"]),
            Tool("get_lead", "Get a lead by Id.", new Dictionary<string, object?>
            {
                ["leadId"] = StringSchema("Lead Id")
            }, ["leadId"]),
            Tool("update_lead_status", "Update a lead status.", new Dictionary<string, object?>
            {
                ["leadId"] = StringSchema("Lead Id"),
                ["status"] = new Dictionary<string, object?>
                {
                    ["type"] = "string",
                    ["enum"] = Enum.GetNames<LeadStatus>()
                }
            }, ["leadId", "status"]),
            Tool("trigger_follow_up", "Generate and store a follow-up message for a lead.", new Dictionary<string, object?>
            {
                ["leadId"] = StringSchema("Lead Id")
            }, ["leadId"]),
            Tool("dashboard_metrics", "Get LeadFlowAI dashboard metrics.", new Dictionary<string, object?>(), [])
        ];
    }

    private static object Tool(
        string name,
        string description,
        Dictionary<string, object?> properties,
        string[] required)
    {
        return new
        {
            name,
            description,
            inputSchema = new Dictionary<string, object?>
            {
                ["type"] = "object",
                ["properties"] = properties,
                ["required"] = required
            }
        };
    }

    private static Dictionary<string, object?> StringSchema(string description)
    {
        return new Dictionary<string, object?>
        {
            ["type"] = "string",
            ["description"] = description
        };
    }

    private static string RequiredString(JsonElement arguments, string name)
    {
        var value = OptionalString(arguments, name);
        return string.IsNullOrWhiteSpace(value)
            ? throw new InvalidOperationException($"{name} is required.")
            : value;
    }

    private static string OptionalString(JsonElement arguments, string name, string fallback = "")
    {
        return arguments.ValueKind == JsonValueKind.Object
            && arguments.TryGetProperty(name, out var value)
            && value.ValueKind != JsonValueKind.Null
            ? value.ToString()
            : fallback;
    }

    private static JsonObject Response(JsonElement id, object result)
    {
        return new JsonObject
        {
            ["jsonrpc"] = "2.0",
            ["id"] = JsonNodeFromElement(id),
            ["result"] = JsonSerializer.SerializeToNode(result, JsonOptions)
        };
    }

    private static JsonObject Error(JsonElement id, int code, string message)
    {
        return new JsonObject
        {
            ["jsonrpc"] = "2.0",
            ["id"] = JsonNodeFromElement(id),
            ["error"] = new JsonObject
            {
                ["code"] = code,
                ["message"] = message
            }
        };
    }

    private static JsonNode? JsonNodeFromElement(JsonElement element)
    {
        return element.ValueKind == JsonValueKind.Undefined
            ? null
            : JsonNode.Parse(element.GetRawText());
    }

    private static async Task<JsonElement?> ReadMessageAsync(Stream input)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        while (true)
        {
            var line = await ReadAsciiLineAsync(input);
            if (line is null)
            {
                return null;
            }

            if (line.Length == 0)
            {
                break;
            }

            var separatorIndex = line.IndexOf(':');
            if (separatorIndex > 0)
            {
                headers[line[..separatorIndex].Trim()] = line[(separatorIndex + 1)..].Trim();
            }
        }

        if (!headers.TryGetValue("Content-Length", out var contentLengthText)
            || !int.TryParse(contentLengthText, out var contentLength))
        {
            return null;
        }

        var buffer = new byte[contentLength];
        var totalRead = 0;
        while (totalRead < contentLength)
        {
            var read = await input.ReadAsync(buffer.AsMemory(totalRead, contentLength - totalRead));
            if (read == 0)
            {
                return null;
            }

            totalRead += read;
        }

        return JsonSerializer.Deserialize<JsonElement>(buffer);
    }

    private static async Task<string?> ReadAsciiLineAsync(Stream stream)
    {
        var bytes = new List<byte>();
        while (true)
        {
            var value = stream.ReadByte();
            if (value == -1)
            {
                return bytes.Count == 0 ? null : Encoding.ASCII.GetString(bytes.ToArray());
            }

            if (value == '\n')
            {
                if (bytes.Count > 0 && bytes[^1] == '\r')
                {
                    bytes.RemoveAt(bytes.Count - 1);
                }

                return Encoding.ASCII.GetString(bytes.ToArray());
            }

            bytes.Add((byte)value);
            await Task.Yield();
        }
    }

    private static async Task WriteMessageAsync(Stream output, JsonObject message)
    {
        var json = JsonSerializer.Serialize(message, JsonOptions);
        var bytes = Encoding.UTF8.GetBytes(json);
        var header = Encoding.ASCII.GetBytes($"Content-Length: {bytes.Length}\r\n\r\n");

        await output.WriteAsync(header);
        await output.WriteAsync(bytes);
        await output.FlushAsync();
    }
}
