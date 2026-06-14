using LeadFlowAI.Infrastructure.Services;
using LeadFlowAI.Shared.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LeadFlowAI.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddLeadFlowInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var storageProvider = configuration["Storage:Provider"];
        if (string.Equals(storageProvider, "Airtable", StringComparison.OrdinalIgnoreCase))
        {
            var options = new AirtableOptions
            {
                ApiKey = configuration["Airtable:ApiKey"] ?? string.Empty,
                BaseId = configuration["Airtable:BaseId"] ?? string.Empty
            };

            services.AddSingleton<ILeadRepository>(new AirtableLeadRepository(options, new HttpClient()));
        }
        else
        {
            services.AddSingleton<ILeadRepository, InMemoryLeadRepository>();
        }

        var aiProvider = configuration["AI:Provider"];
        if (string.Equals(aiProvider, "Claude", StringComparison.OrdinalIgnoreCase))
        {
            var claudeOptions = new ClaudeOptions
            {
                ApiKey = configuration["Claude:ApiKey"] ?? string.Empty,
                Model = configuration["Claude:Model"] ?? "claude-sonnet-4-6"
            };

            services.AddSingleton(new ClaudeApiClient(claudeOptions, new HttpClient()));
            services.AddScoped<ILeadQualificationService, ClaudeLeadQualificationService>();
            services.AddScoped<IFollowUpService, ClaudeFollowUpService>();
        }
        else
        {
            services.AddScoped<ILeadQualificationService, MockLeadQualificationService>();
            services.AddScoped<IFollowUpService, MockFollowUpService>();
        }

        services.AddScoped<ILeadWorkflowService, LeadWorkflowService>();

        return services;
    }
}
