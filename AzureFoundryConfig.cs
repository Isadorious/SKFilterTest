namespace SkFilterTest;

/// <summary>
/// Configuration settings for Azure AI Foundry integration.
/// These can be loaded from environment variables, appsettings.json, or user secrets.
/// </summary>
public class AzureFoundryConfig
{
    /// <summary>
    /// Azure AI Foundry project endpoint URL.
    /// Format: https://{resource}.services.ai.azure.com/api/projects/{project-name}
    /// </summary>
    public string Endpoint { get; set; } = string.Empty;

    /// <summary>
    /// The name of the deployed model in Azure AI Foundry (e.g., "gpt-4", "gpt-35-turbo").
    /// </summary>
    public string ModelDeploymentName { get; set; } = "gpt-4";

    /// <summary>
    /// Name for the agent (optional).
    /// </summary>
    public string AgentName { get; set; } = "FilterTestAgent";

    /// <summary>
    /// Description for the agent (optional).
    /// </summary>
    public string AgentDescription { get; set; } = "Agent for testing permission filters and data injection";

    /// <summary>
    /// Load configuration from environment variables.
    /// </summary>
    public static AzureFoundryConfig FromEnvironment()
    {
        return new AzureFoundryConfig
        {
            Endpoint = Environment.GetEnvironmentVariable("AZURE_AI_AGENT_ENDPOINT") 
                ?? throw new InvalidOperationException("AZURE_AI_AGENT_ENDPOINT environment variable not set"),
            ModelDeploymentName = Environment.GetEnvironmentVariable("AZURE_AI_AGENT_MODEL") ?? "gpt-4",
            AgentName = Environment.GetEnvironmentVariable("AZURE_AI_AGENT_NAME") ?? "FilterTestAgent",
            AgentDescription = Environment.GetEnvironmentVariable("AZURE_AI_AGENT_DESCRIPTION") 
                ?? "Agent for testing permission filters and data injection"
        };
    }

    /// <summary>
    /// Validate that all required configuration is present.
    /// </summary>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Endpoint))
        {
            throw new InvalidOperationException("Azure AI Foundry endpoint is required");
        }

        if (string.IsNullOrWhiteSpace(ModelDeploymentName))
        {
            throw new InvalidOperationException("Model deployment name is required");
        }

        if (!Uri.TryCreate(Endpoint, UriKind.Absolute, out _))
        {
            throw new InvalidOperationException($"Invalid endpoint URL: {Endpoint}");
        }
    }
}
