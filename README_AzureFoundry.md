# Semantic Kernel Filter Test with Azure AI Foundry

This is the Azure AI Foundry version of the Semantic Kernel filter testing application. It demonstrates the same permission enforcement and data injection capabilities, but uses Azure AI Foundry's managed agent service instead of local Ollama.

## Key Differences from Ollama Version

| Aspect | Ollama Version | Azure Foundry Version |
|--------|----------------|----------------------|
| **Model Location** | Local (Ollama) | Cloud (Azure AI Foundry) |
| **Chat Completion** | `OllamaChatCompletion` | `AzureAIAgent` |
| **Conversation State** | Manual (`ChatHistory`) | Automatic (Agent Threads) |
| **Authentication** | None | Azure credentials required |
| **Filter Approach** | `IFunctionInvocationFilter` | `FilteredDataPlugin` wrapper |
| **Startup Time** | Instant | ~2-3 seconds (network) |
| **Cost** | Free (local) | Pay per token |

## Architecture

The application uses the **wrapper pattern** for filters:

```
User Input → AzureAIAgent → FilteredDataPlugin → DataPlugin
                                    ↓
                            Permission Check & Data Injection
```

### Why Wrapper Instead of IFunctionInvocationFilter?

Azure AI Agents handle function orchestration internally, making kernel-level filters less effective. The wrapper pattern:
- ✅ Works reliably with Azure AI Agents
- ✅ Explicit control over each function
- ✅ Easy to debug and understand
- ✅ No timing/ordering issues

## Prerequisites

### 1. Azure Resources

You need an **Azure AI Foundry project** with a deployed model:

1. **Create Azure AI Foundry Project**:
   - Go to [Azure Portal](https://portal.azure.com)
   - Search for "Azure AI Foundry" or "AI Studio"
   - Create a new AI Foundry hub and project
   - Note your project endpoint (format: `https://<resource>.services.ai.azure.com/api/projects/<project-name>`)

2. **Deploy a Model**:
   - In your Foundry project, go to "Deployments"
   - Deploy a model (recommended: GPT-4 or GPT-3.5-turbo)
   - Note the deployment name

### 2. Authentication

Choose one authentication method:

#### Option A: Azure CLI (Easiest for Development)
```bash
az login
```

#### Option B: Service Principal (Best for Production)
```bash
export AZURE_CLIENT_ID="your-client-id"
export AZURE_CLIENT_SECRET="your-client-secret"
export AZURE_TENANT_ID="your-tenant-id"
```

#### Option C: Managed Identity
- If running in Azure (VM, App Service, Container Apps), managed identity works automatically

### 3. .NET Dependencies

The required packages are already added:
```bash
dotnet add package Microsoft.SemanticKernel.Agents.AzureAI --prerelease
dotnet add package Azure.Identity
```

## Configuration

### Environment Variables

Set these environment variables:

```bash
# Required
export AZURE_AI_AGENT_ENDPOINT="https://your-resource.services.ai.azure.com/api/projects/your-project"

# Optional (defaults shown)
export AZURE_AI_AGENT_MODEL="gpt-4"
export AZURE_AI_AGENT_NAME="FilterTestAgent"
```

### For macOS/Linux (Bash/Zsh)

Create a `.env.azure` file:

```bash
# .env.azure
export AZURE_AI_AGENT_ENDPOINT="https://your-resource.services.ai.azure.com/api/projects/your-project"
export AZURE_AI_AGENT_MODEL="gpt-4"
```

Then source it:
```bash
source .env.azure
```

### For Windows (PowerShell)

```powershell
$env:AZURE_AI_AGENT_ENDPOINT = "https://your-resource.services.ai.azure.com/api/projects/your-project"
$env:AZURE_AI_AGENT_MODEL = "gpt-4"
```

## Running the Application

### Option 1: Compile and Run Specific Program File

Since we have multiple `Program*.cs` files, use the startup object compiler option:

```bash
# Build with Azure Foundry version
dotnet build -p:StartupObject=Program_AzureFoundry

# Run
dotnet run --no-build
```

### Option 2: Modify .csproj (Recommended)

Temporarily modify `SkFilterTest.csproj` to specify the startup:

```xml
<PropertyGroup>
  <StartupObject>Program_AzureFoundry</StartupObject>
</PropertyGroup>
```

Then just:
```bash
dotnet run
```

### Option 3: Create Launch Configuration

Add to `.vscode/launch.json` or use IDE-specific configuration.

## Usage

The interface is identical to the Ollama version:

```
You> What's my account balance?
AI> Your account balance is $1,250.75

You> switch
Choice (1-3): 3
Switched to: admin789 (Roles: admin)

You> What's the database password?
AI> The database password is: super-secret-password

You> exit
Goodbye!
```

## Testing Scenarios

All test scenarios from `TESTING.md` work identically:

### Scenario 1: Data Injection
**Query**: "What's my account balance?"
**Expected**: Filter injects authenticated userId, returns correct data

### Scenario 2: Permission Denial
**Query**: "What's the API key?" (as basic user)
**Expected**: Access denied message

### Scenario 3: Permission Grant
**Query**: "What's the API key?" (as admin)
**Expected**: Returns the secret data

See `TESTING.md` for complete test scenarios.

## Filter Implementation

### FilteredDataPlugin.cs

The `FilteredDataPlugin` wraps `DataPlugin` and implements:

1. **Permission Checking**: Before calling sensitive functions, checks user roles
2. **Data Injection**: Replaces/ignores userId parameters with authenticated user ID
3. **Logging**: Comprehensive logging of all security decisions

Example:
```csharp
[KernelFunction]
public UserProfile GetUserProfile(string userId = "")
{
    _logger.LogInformation("=== FILTER: Intercepting GetUserProfile");
    _logger.LogInformation("=== FILTER: Injecting userId: {UserId}", _userContext.UserId);
    
    // Inject authenticated user's ID (ignore passed parameter)
    return _innerPlugin.GetUserProfile(_userContext.UserId);
}
```

## Cost Considerations

Azure AI Foundry charges per token:
- **GPT-4**: ~$0.03 per 1K input tokens, ~$0.06 per 1K output tokens
- **GPT-3.5-turbo**: ~$0.0015 per 1K input tokens, ~$0.002 per 1K output tokens

Typical test session: ~2,000-5,000 tokens (~$0.10-$0.50 with GPT-4)

To minimize costs during testing:
- Use GPT-3.5-turbo for development
- Delete agents/threads when done (done automatically in the code)
- Set spending limits in Azure Portal

## Troubleshooting

### "Configuration error: AZURE_AI_AGENT_ENDPOINT environment variable not set"

**Solution**: Set the environment variable with your Foundry project endpoint:
```bash
export AZURE_AI_AGENT_ENDPOINT="https://your-resource.services.ai.azure.com/api/projects/your-project"
```

### "Failed to connect to Azure AI Foundry: Authentication failed"

**Solutions**:
1. Run `az login` if using Azure CLI
2. Verify service principal credentials if using env vars
3. Check that your account has access to the Foundry project
4. Ensure you're using the correct Azure subscription: `az account set --subscription <subscription-id>`

### "Failed to create agent: Model 'gpt-4' not found"

**Solution**: Use the exact deployment name from your Foundry project:
```bash
export AZURE_AI_AGENT_MODEL="your-exact-deployment-name"
```

### Agent creation is slow

This is normal - initial agent creation takes 2-5 seconds due to:
- Network round-trip to Azure
- Agent service initialization
- Model deployment warm-up

Subsequent messages are faster (~1-2 seconds).

### Functions not being called

**Possible causes**:
1. Model doesn't support function calling well (GPT-4 is better than GPT-3.5)
2. Function descriptions unclear - make them more explicit
3. Agent instructions conflict with function usage

**Solution**: Update agent instructions to explicitly mention using functions.

## Monitoring and Observability

Azure AI Foundry provides built-in observability:

1. **Azure Portal**: View agent invocations, token usage, errors
2. **Application Insights**: Link your project for detailed telemetry
3. **Console Logs**: The app logs all filter activity locally

## Switching Back to Ollama

To run the Ollama version:

```bash
# Option 1: Modify .csproj to use Program.cs
# Remove or comment out: <StartupObject>Program_AzureFoundry</StartupObject>

# Option 2: Build with specific startup
dotnet build -p:StartupObject=Program
dotnet run --no-build
```

## Production Considerations

For production deployment:

1. **Use Managed Identity** instead of Azure CLI credentials
2. **Store configuration in Azure Key Vault** or App Configuration
3. **Implement rate limiting** to control costs
4. **Add retry logic** for transient network failures
5. **Monitor costs** with Azure Cost Management
6. **Use dedicated agent instances** for high-volume scenarios
7. **Implement audit logging** to a persistent store (not just console)
8. **Add health checks** for the Foundry endpoint

## Advantages Over Ollama

✅ **Enterprise-ready**: Built-in authentication, authorization, audit logging  
✅ **Scalable**: Azure handles infrastructure, auto-scaling  
✅ **Latest models**: Access to GPT-4, GPT-4 Turbo, and future models  
✅ **Managed threads**: Conversation state handled automatically  
✅ **Built-in tools**: Easy integration with Azure AI Search, Bing, Functions  
✅ **Observability**: Rich telemetry and monitoring out of the box  

## Disadvantages Compared to Ollama

❌ **Cost**: Pay per token vs free local inference  
❌ **Latency**: Network round-trip adds 1-2 seconds  
❌ **Internet required**: Can't work offline  
❌ **Data leaves local machine**: Considerations for sensitive data  

## Next Steps

1. **Deploy to Azure App Service** for always-on availability
2. **Integrate with Azure AD** for real user authentication
3. **Add Azure AI Search** for document grounding
4. **Implement caching** to reduce costs
5. **Set up CI/CD** with GitHub Actions or Azure DevOps

## Support

For issues specific to:
- **Azure AI Foundry setup**: See [Azure AI Foundry documentation](https://learn.microsoft.com/en-us/azure/ai-foundry/)
- **Semantic Kernel agents**: See [SK Agent documentation](https://learn.microsoft.com/en-us/semantic-kernel/frameworks/agent/)
- **This application**: Check the main README.md and TESTING.md
