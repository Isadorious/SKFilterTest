using System.ComponentModel;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;

namespace SkFilterTest;

/// <summary>
/// Wrapper around DataPlugin that enforces permissions and injects user context.
/// This approach works well with Azure AI Foundry agents where we wrap the plugin
/// methods directly rather than using kernel-level filters.
/// </summary>
public class FilteredDataPlugin
{
    private readonly DataPlugin _innerPlugin;
    private readonly UserContext _userContext;
    private readonly ILogger<FilteredDataPlugin> _logger;

    // Define which functions require which roles
    private static readonly Dictionary<string, string[]> _functionPermissions = new()
    {
        ["GetSecretData"] = new[] { "admin" }
    };

    public FilteredDataPlugin(DataPlugin innerPlugin, UserContext userContext, ILogger<FilteredDataPlugin> logger)
    {
        _innerPlugin = innerPlugin;
        _userContext = userContext;
        _logger = logger;
    }

    [KernelFunction]
    [Description("Gets the user profile including name, email, and account balance. The userId parameter will be automatically injected.")]
    public UserProfile GetUserProfile(string userId = "")
    {
        _logger.LogInformation("=== FILTER: Intercepting GetUserProfile");
        _logger.LogInformation("=== FILTER: User: {UserId}, Roles: {Roles}", _userContext.UserId, string.Join(", ", _userContext.Roles));
        _logger.LogInformation("=== FILTER: Injecting userId. Original: '{OriginalUserId}' -> Injected: '{InjectedUserId}'", 
            userId, _userContext.UserId);
        
        // Inject authenticated user's ID
        return _innerPlugin.GetUserProfile(_userContext.UserId);
    }

    [KernelFunction]
    [Description("Gets the order history for a user. The userId parameter will be automatically injected.")]
    public List<Order> GetOrderHistory(string userId = "")
    {
        _logger.LogInformation("=== FILTER: Intercepting GetOrderHistory");
        _logger.LogInformation("=== FILTER: User: {UserId}, Roles: {Roles}", _userContext.UserId, string.Join(", ", _userContext.Roles));
        _logger.LogInformation("=== FILTER: Injecting userId. Original: '{OriginalUserId}' -> Injected: '{InjectedUserId}'", 
            userId, _userContext.UserId);
        
        // Inject authenticated user's ID
        return _innerPlugin.GetOrderHistory(_userContext.UserId);
    }

    [KernelFunction]
    [Description("Gets the account balance for a user. The userId parameter will be automatically injected.")]
    public decimal GetAccountBalance(string userId = "")
    {
        _logger.LogInformation("=== FILTER: Intercepting GetAccountBalance");
        _logger.LogInformation("=== FILTER: User: {UserId}, Roles: {Roles}", _userContext.UserId, string.Join(", ", _userContext.Roles));
        _logger.LogInformation("=== FILTER: Injecting userId. Original: '{OriginalUserId}' -> Injected: '{InjectedUserId}'", 
            userId, _userContext.UserId);
        
        // Inject authenticated user's ID
        return _innerPlugin.GetAccountBalance(_userContext.UserId);
    }

    [KernelFunction]
    [Description("Gets sensitive secret data by key. Only accessible to admin users. Requires admin role.")]
    public string GetSecretData(string key)
    {
        _logger.LogInformation("=== FILTER: Intercepting GetSecretData");
        _logger.LogInformation("=== FILTER: User: {UserId}, Roles: {Roles}", _userContext.UserId, string.Join(", ", _userContext.Roles));
        
        // Check permissions
        if (_functionPermissions.TryGetValue("GetSecretData", out var requiredRoles))
        {
            var hasPermission = requiredRoles.Any(role => _userContext.HasRole(role));
            
            if (!hasPermission)
            {
                _logger.LogWarning("=== FILTER: Access DENIED for {UserId} to function GetSecretData. Required roles: {RequiredRoles}", 
                    _userContext.UserId, string.Join(", ", requiredRoles));
                
                return "Access Denied: You do not have permission to access this function.";
            }
            
            _logger.LogInformation("=== FILTER: Access GRANTED for {UserId} to function GetSecretData", _userContext.UserId);
        }

        _logger.LogInformation("=== FILTER: Executing GetSecretData");
        return _innerPlugin.GetSecretData(key);
    }

    [KernelFunction]
    [Description("Searches for users by name. Returns a list of matching user profiles.")]
    public List<UserProfile> SearchUsers(string searchTerm)
    {
        _logger.LogInformation("=== FILTER: Intercepting SearchUsers (public function, no restrictions)");
        _logger.LogInformation("=== FILTER: Executing SearchUsers with term: {SearchTerm}", searchTerm);
        
        // This is a public function, no permission check needed
        return _innerPlugin.SearchUsers(searchTerm);
    }
}
