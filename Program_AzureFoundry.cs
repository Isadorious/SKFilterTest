using Azure.AI.Agents.Persistent;
using Azure.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Agents.AzureAI;
using Microsoft.SemanticKernel.ChatCompletion;
using SkFilterTest;

#pragma warning disable SKEXP0110 // AzureAIAgent is experimental

namespace SkFilterTest;

/// <summary>
/// Azure AI Foundry version of the Semantic Kernel filter test application.
/// To run this version, build with: dotnet build -p:StartupObject=SkFilterTest.ProgramAzureFoundry
/// </summary>
public class ProgramAzureFoundry
{
    public static async Task Main(string[] args)
    {
        Console.WriteLine("==========================================================");
        Console.WriteLine("Semantic Kernel Filter Test with Azure AI Foundry");
        Console.WriteLine("==========================================================");
        Console.WriteLine();

        // Load configuration from environment variables
        AzureFoundryConfig config;
        try
        {
            config = AzureFoundryConfig.FromEnvironment();
            config.Validate();
            Console.WriteLine($"✓ Configuration loaded");
            Console.WriteLine($"  Endpoint: {config.Endpoint}");
            Console.WriteLine($"  Model: {config.ModelDeploymentName}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Configuration error: {ex.Message}");
            Console.WriteLine();
            Console.WriteLine("Please set the following environment variables:");
            Console.WriteLine("  AZURE_AI_AGENT_ENDPOINT - Your Azure AI Foundry project endpoint");
            Console.WriteLine("  AZURE_AI_AGENT_MODEL - Your deployed model name (optional, defaults to 'gpt-4')");
            Console.WriteLine();
            Console.WriteLine("Example:");
            Console.WriteLine("  export AZURE_AI_AGENT_ENDPOINT='https://your-resource.services.ai.azure.com/api/projects/your-project'");
            Console.WriteLine("  export AZURE_AI_AGENT_MODEL='gpt-4'");
            Console.WriteLine();
            Console.WriteLine("See README_AzureFoundry.md for detailed setup instructions.");
            return;
        }

        // Simulate an authenticated user (you can change this to test different scenarios)
        var userContext = new UserContext
        {
            UserId = "user123",
            Roles = new[] { "user" } // Try changing to ["admin"] to test admin access
        };

        Console.WriteLine($"Authenticated as: {userContext.UserId}");
        Console.WriteLine($"Roles: {string.Join(", ", userContext.Roles)}");
        Console.WriteLine();
        Console.WriteLine("Type 'switch' to switch users, 'exit' to quit");
        Console.WriteLine("==========================================================");
        Console.WriteLine();

        // Set up logging
        var loggerFactory = LoggerFactory.Create(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Information);
        });

        var logger = loggerFactory.CreateLogger<ProgramAzureFoundry>();

        // Create Azure credential (tries multiple auth methods)
        // Priority: Environment variables -> Managed Identity -> Azure CLI -> Interactive
        var credential = new DefaultAzureCredential(new DefaultAzureCredentialOptions
        {
            // Exclude certain auth types if needed for your environment
            ExcludeVisualStudioCredential = true,
            ExcludeVisualStudioCodeCredential = true,
            ExcludeInteractiveBrowserCredential = true // Set to false to allow browser auth
        });

        Console.WriteLine("Connecting to Azure AI Foundry...");

        // Create the Azure AI Agents client
        PersistentAgentsClient agentsClient;
        try
        {
            agentsClient = AzureAIAgent.CreateAgentsClient(config.Endpoint, credential);
            Console.WriteLine("✓ Connected to Azure AI Foundry");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Failed to connect to Azure AI Foundry: {ex.Message}");
            Console.WriteLine();
            Console.WriteLine("Authentication failed. Please ensure you are authenticated using one of:");
            Console.WriteLine("  1. Azure CLI: az login");
            Console.WriteLine("  2. Environment variables: AZURE_CLIENT_ID, AZURE_CLIENT_SECRET, AZURE_TENANT_ID");
            Console.WriteLine("  3. Managed Identity (if running in Azure)");
            return;
        }

        // Create the filtered plugin (wraps DataPlugin with permission checks and data injection)
        var dataPlugin = new DataPlugin();
        var filteredPlugin = new FilteredDataPlugin(
            dataPlugin,
            userContext,
            loggerFactory.CreateLogger<FilteredDataPlugin>()
        );

        // Define the agent on Azure AI Agent Service
        Console.WriteLine("Creating agent...");
        PersistentAgent agentDefinition;
        try
        {
            agentDefinition = await agentsClient.Administration.CreateAgentAsync(
                model: config.ModelDeploymentName,
                name: config.AgentName,
                description: config.AgentDescription,
                instructions: @"You are a helpful assistant. You have access to functions that can retrieve user data, 
                                order history, and account information. When asked about user information, use the available 
                                functions. The userId will be automatically provided based on the authenticated user.
                                Be concise and friendly in your responses.");
            
            Console.WriteLine($"✓ Agent created with ID: {agentDefinition.Id}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Failed to create agent: {ex.Message}");
            return;
        }

        // Create the Semantic Kernel Azure AI Agent with plugins
        var kernelPlugin = KernelPluginFactory.CreateFromObject(filteredPlugin, "Data");
        var agent = new AzureAIAgent(agentDefinition, agentsClient, plugins: new[] { kernelPlugin });

        Console.WriteLine("✓ Agent initialized with plugins:");
        Console.WriteLine("  - GetUserProfile (auto-injects userId)");
        Console.WriteLine("  - GetOrderHistory (auto-injects userId)");
        Console.WriteLine("  - GetAccountBalance (auto-injects userId)");
        Console.WriteLine("  - GetSecretData (requires admin role)");
        Console.WriteLine("  - SearchUsers (public)");
        Console.WriteLine();
        Console.WriteLine("✓ Permission filter active (via FilteredDataPlugin wrapper)");
        Console.WriteLine();

        // Create agent thread for conversation
        AzureAIAgentThread? thread = null;

        try
        {
            thread = new AzureAIAgentThread(agentsClient);
            Console.WriteLine("✓ Conversation thread created");
            Console.WriteLine();

            // Chat loop
            while (true)
            {
                Console.Write("You> ");
                var userInput = Console.ReadLine();
                
                if (string.IsNullOrWhiteSpace(userInput))
                {
                    continue;
                }
                
                if (userInput.Equals("exit", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Goodbye!");
                    break;
                }

                if (userInput.Equals("switch", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine();
                    Console.WriteLine("Select user:");
                    Console.WriteLine("1. user123 (basic user)");
                    Console.WriteLine("2. user456 (basic user)");
                    Console.WriteLine("3. admin789 (admin user)");
                    Console.Write("Choice (1-3): ");
                    var choice = Console.ReadLine();
                    
                    switch (choice)
                    {
                        case "1":
                            userContext.UserId = "user123";
                            userContext.Roles = new[] { "user" };
                            break;
                        case "2":
                            userContext.UserId = "user456";
                            userContext.Roles = new[] { "user" };
                            break;
                        case "3":
                            userContext.UserId = "admin789";
                            userContext.Roles = new[] { "admin" };
                            break;
                        default:
                            Console.WriteLine("Invalid choice, keeping current user.");
                            break;
                    }
                    
                    Console.WriteLine($"Switched to: {userContext.UserId} (Roles: {string.Join(", ", userContext.Roles)})");
                    Console.WriteLine();
                    continue;
                }
                
                try
                {
                    // Create message
                    var message = new ChatMessageContent(AuthorRole.User, userInput);
                    
                    // Invoke agent (handles function calling automatically)
                    Console.WriteLine();
                    await foreach (var response in agent.InvokeAsync(message, thread))
                    {
                        // response is AgentResponseItem<ChatMessageContent>
                        var content = response.Message?.Content;
                        if (!string.IsNullOrWhiteSpace(content))
                        {
                            Console.WriteLine($"AI> {content}");
                        }
                    }
                    Console.WriteLine();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error: {ex.Message}");
                    Console.WriteLine();
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Fatal error: {ex.Message}");
            Console.WriteLine(ex.StackTrace);
        }
        finally
        {
            // Cleanup
            Console.WriteLine();
            Console.WriteLine("Cleaning up resources...");
            
            if (thread != null)
            {
                try
                {
                    await thread.DeleteAsync();
                    Console.WriteLine("✓ Thread deleted");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Warning: Failed to delete thread: {ex.Message}");
                }
            }
            
            try
            {
                await agentsClient.Administration.DeleteAgentAsync(agentDefinition.Id);
                Console.WriteLine("✓ Agent deleted");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Failed to delete agent: {ex.Message}");
            }
        }
    }
}
