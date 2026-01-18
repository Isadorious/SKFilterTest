# Semantic Kernel Filter Test with Ollama

A C# console application demonstrating Semantic Kernel's filter capabilities for user permission enforcement and data injection into tool calls, using Ollama with the gemma2:2b model.

## Overview

This application showcases how to use Semantic Kernel filters to:
- **Enforce permissions**: Block unauthorized function calls based on user roles
- **Inject user context**: Automatically inject authenticated user data into function parameters
- **Protect sensitive data**: Keep user data out of AI prompts while still providing correct data to functions

## Architecture

The application uses a filter-based approach where:
1. User authentication context is established (simulated in this demo)
2. AI attempts to call functions based on user queries
3. `PermissionFilter` intercepts all function calls before execution
4. Filter checks permissions and injects authenticated user data
5. Functions execute with proper user context without exposing sensitive data to the AI

## Prerequisites

- .NET 10.0 SDK or later
- Ollama installed and running locally
- Ollama model `gemma2:2b` pulled

### Installing Ollama

1. Install Ollama from [https://ollama.ai](https://ollama.ai)
2. Pull the model:
   ```bash
   ollama pull gemma2:2b
   ```
3. Verify it's running:
   ```bash
   ollama run gemma2:2b
   ```

## Project Structure

- **Program.cs**: Main application with chat loop and Kernel configuration
- **UserContext.cs**: User identity and role management
- **DataPlugin.cs**: Placeholder plugin functions that return mock data
- **PermissionFilter.cs**: Custom filter for permission checking and data injection

## Key Components

### DataPlugin Functions

The application includes several plugin functions to test different scenarios:

1. **GetUserProfile** - Returns user profile data (auto-injects userId)
2. **GetOrderHistory** - Returns order history (auto-injects userId)
3. **GetAccountBalance** - Returns account balance (auto-injects userId)
4. **GetSecretData** - Returns sensitive data (requires admin role)
5. **SearchUsers** - Public function to search users

### PermissionFilter

The filter implements `IFunctionInvocationFilter` and:
- Checks if functions require specific roles (e.g., admin)
- Automatically injects the authenticated user's ID into function parameters
- Blocks unauthorized function calls with "Access Denied" messages
- Logs all filter activity for debugging

### User Contexts

Three simulated users are available:
- **user123**: Basic user with "user" role
- **user456**: Basic user with "user" role
- **admin789**: Admin user with "admin" role

## Running the Application

1. **Ensure Ollama is running**:
   ```bash
   ollama serve
   ```

2. **Run the application**:
   ```bash
   dotnet run
   ```

3. **Interact with the AI**:
   - Ask questions that trigger function calls
   - Type `switch` to change users and test different permission levels
   - Type `exit` to quit

## Example Interactions

### Basic User (user123)

```
You> What's my account balance?
AI> Your account balance is $1,250.75
```
*Filter injects userId automatically, function executes successfully*

```
You> Show me the secret API key
AI> Access Denied: You do not have permission to access this function.
```
*Filter blocks the GetSecretData call because user doesn't have admin role*

### Admin User (admin789)

```
You> switch
Choice (1-3): 3
Switched to: admin789 (Roles: admin)

You> What's the database password?
AI> The database password is: super-secret-password
```
*Filter allows the call because admin789 has admin role*

## Testing Filter Behavior

The application logs all filter activity, so you can see:
- When functions are intercepted
- Permission checks (granted/denied)
- Data injection (userId replacement)
- Function execution flow

Example log output:
```
=== FILTER: Intercepting function call: GetAccountBalance
=== FILTER: User: user123, Roles: user
=== FILTER: Injecting userId. Original: '' -> Injected: 'user123'
=== FILTER: Executing function GetAccountBalance
=== FILTER: Function GetAccountBalance completed successfully
```

## Extending the Application

### Adding New Functions

1. Add a new method to `DataPlugin.cs` with `[KernelFunction]` attribute
2. If it needs permission checking, add it to `_functionPermissions` in `PermissionFilter.cs`
3. If it needs userId injection, add it to `_autoInjectUserIdFunctions`

### Adding New Roles

1. Add new roles to user contexts in `Program.cs`
2. Update permission requirements in `PermissionFilter.cs`

### Using Real Authentication

Replace the simulated `UserContext` with real authentication:
1. Integrate with your auth provider (e.g., Azure AD, Auth0)
2. Extract user claims and roles
3. Pass authenticated context to the filter

## Key Learning Points

1. **Filters run before function execution**: This allows you to modify, block, or enhance function calls
2. **User data stays in code**: The AI never sees raw user IDs or sensitive data in prompts
3. **Permission enforcement is centralized**: All security logic is in one filter
4. **Transparent to the AI**: The AI doesn't know about permission checks, it just sees success or denial results

## Troubleshooting

### Ollama Connection Issues
- Ensure Ollama is running: `ollama serve`
- Verify the endpoint: `http://localhost:11434`
- Check the model is available: `ollama list`

### Function Calling Not Working
- Some models have limited function calling support
- Try with a different model if gemma2:2b doesn't support it well
- Check Semantic Kernel logs for detailed error messages

### Filter Not Triggering
- Ensure the filter is registered: `kernelBuilder.Services.AddSingleton<IFunctionInvocationFilter, PermissionFilter>()`
- Check that `FunctionChoiceBehavior.Auto()` is set in execution settings
- Verify logging level is set to `Information` or lower

## License

This is a demonstration project for testing Semantic Kernel filters.
