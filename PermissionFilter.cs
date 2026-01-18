using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;

namespace SkFilterTest;

/// <summary>
/// Function invocation filter that enforces permissions and injects user context data.
/// This demonstrates how to intercept function calls before they execute to:
/// 1. Check if the user has permission to call the function
/// 2. Inject authenticated user data into function parameters
/// 3. Block unauthorized function calls without exposing sensitive data to the AI
/// </summary>
public class PermissionFilter : IFunctionInvocationFilter
{
    private readonly UserContext _userContext;
    private readonly ILogger<PermissionFilter> _logger;

    // Define which functions require which roles
    private static readonly Dictionary<string, string[]> _functionPermissions = new()
    {
        ["GetSecretData"] = new[] { "admin" }
        // Add more function permissions here as needed
        // ["OtherRestrictedFunction"] = new[] { "admin", "moderator" }
    };

    // Define which function parameters should be auto-injected with user context
    private static readonly HashSet<string> _autoInjectUserIdFunctions = new()
    {
        "GetUserProfile",
        "GetOrderHistory",
        "GetAccountBalance"
    };

    public PermissionFilter(UserContext userContext, ILogger<PermissionFilter> logger)
    {
        _userContext = userContext;
        _logger = logger;
    }

    public async Task OnFunctionInvocationAsync(FunctionInvocationContext context, Func<FunctionInvocationContext, Task> next)
    {
        var functionName = context.Function.Name;
        
        _logger.LogInformation("=== FILTER: Intercepting function call: {FunctionName}", functionName);
        _logger.LogInformation("=== FILTER: User: {UserId}, Roles: {Roles}", _userContext.UserId, string.Join(", ", _userContext.Roles));

        // Step 1: Check if function requires special permissions
        if (_functionPermissions.TryGetValue(functionName, out var requiredRoles))
        {
            var hasPermission = requiredRoles.Any(role => _userContext.HasRole(role));
            
            if (!hasPermission)
            {
                _logger.LogWarning("=== FILTER: Access DENIED for {UserId} to function {FunctionName}. Required roles: {RequiredRoles}", 
                    _userContext.UserId, functionName, string.Join(", ", requiredRoles));
                
                // Block the function call and return an access denied message
                context.Result = new FunctionResult(context.Result, "Access Denied: You do not have permission to access this function.");
                return; // Don't call next(), which would execute the function
            }
            
            _logger.LogInformation("=== FILTER: Access GRANTED for {UserId} to function {FunctionName}", _userContext.UserId, functionName);
        }

        // Step 2: Inject user context data into function parameters
        if (_autoInjectUserIdFunctions.Contains(functionName))
        {
            // Check if the function has a userId parameter
            if (context.Arguments.ContainsName("userId"))
            {
                var originalUserId = context.Arguments["userId"];
                _logger.LogInformation("=== FILTER: Injecting userId. Original: '{OriginalUserId}' -> Injected: '{InjectedUserId}'", 
                    originalUserId, _userContext.UserId);
                
                // Override with the authenticated user's ID
                context.Arguments["userId"] = _userContext.UserId;
            }
        }

        // Step 3: Continue with function execution
        _logger.LogInformation("=== FILTER: Executing function {FunctionName}", functionName);
        await next(context);
        
        // Step 4: Log the result (optional, for debugging)
        _logger.LogInformation("=== FILTER: Function {FunctionName} completed successfully", functionName);
    }
}
