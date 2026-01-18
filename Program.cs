using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.Ollama;
using SkFilterTest;

Console.WriteLine("==========================================================");
Console.WriteLine("Semantic Kernel Filter Test with Ollama");
Console.WriteLine("==========================================================");
Console.WriteLine();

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

// Build the Semantic Kernel
var kernelBuilder = Kernel.CreateBuilder();

// Configure Ollama as the chat completion service
// Make sure Ollama is running locally with the gemma3 model
// You can start it with: ollama run gemma3
// Manually set to qwen3 but the AI set it to gemma2:2b originally after telling it to use gemma3
kernelBuilder.AddOllamaChatCompletion(
    modelId: "qwen3:latest",  // Using gemma2:2b which is commonly available
    endpoint: new Uri("http://localhost:11434"));

// Add logging
kernelBuilder.Services.AddSingleton(loggerFactory);
kernelBuilder.Services.AddSingleton(typeof(ILogger<>), typeof(Logger<>));

// Add the user context as a singleton so filters can access it
kernelBuilder.Services.AddSingleton(userContext);

// Add the permission filter
kernelBuilder.Services.AddSingleton<IFunctionInvocationFilter, PermissionFilter>();

// Add the data plugin
kernelBuilder.Plugins.AddFromType<DataPlugin>("Data");

var kernel = kernelBuilder.Build();

Console.WriteLine("✓ Kernel initialized with Ollama (gemma2:2b)");
Console.WriteLine("✓ Permission filter registered");
Console.WriteLine("✓ Data plugin loaded with functions:");
Console.WriteLine("  - GetUserProfile (auto-injects userId)");
Console.WriteLine("  - GetOrderHistory (auto-injects userId)");
Console.WriteLine("  - GetAccountBalance (auto-injects userId)");
Console.WriteLine("  - GetSecretData (requires admin role)");
Console.WriteLine("  - SearchUsers (public)");
Console.WriteLine();

// Get chat completion service
var chatService = kernel.GetRequiredService<IChatCompletionService>();

// Create chat history
var chatHistory = new ChatHistory();

// Add a system message to guide the AI
chatHistory.AddSystemMessage(@"You are a helpful assistant. You have access to functions that can retrieve user data, order history, and account information. 
When asked about user information, use the available functions. The userId will be automatically provided based on the authenticated user.
Be concise and friendly in your responses.");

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
    
    // Add user message to history
    chatHistory.AddUserMessage(userInput);
    
    try
    {
        // Set up execution settings for automatic function calling
        var executionSettings = new OllamaPromptExecutionSettings
        {
            FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
        };
        
        // Get response from AI with function calling enabled
        var response = await chatService.GetChatMessageContentAsync(
            chatHistory,
            executionSettings,
            kernel);
        
        // Add assistant response to history
        chatHistory.AddAssistantMessage(response.Content ?? string.Empty);
        
        // Display response
        Console.WriteLine($"AI> {response.Content}");
        Console.WriteLine();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
        Console.WriteLine();
        
        // Don't add error to chat history, let user try again
        chatHistory.RemoveAt(chatHistory.Count - 1); // Remove the failed user message
    }
}
