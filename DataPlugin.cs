using System.ComponentModel;
using Microsoft.SemanticKernel;

namespace SkFilterTest;

/// <summary>
/// Plugin with placeholder functions that return mock data.
/// These functions demonstrate how filters can inject user context
/// and enforce permissions without exposing sensitive data to the AI.
/// </summary>
public class DataPlugin
{
    // Mock data stores
    private static readonly Dictionary<string, UserProfile> _userProfiles = new()
    {
        ["user123"] = new() { UserId = "user123", Name = "Alice Johnson", Email = "alice@example.com", AccountBalance = 1250.75m },
        ["user456"] = new() { UserId = "user456", Name = "Bob Smith", Email = "bob@example.com", AccountBalance = 3400.50m },
        ["admin789"] = new() { UserId = "admin789", Name = "Admin User", Email = "admin@example.com", AccountBalance = 0m }
    };

    private static readonly Dictionary<string, List<Order>> _orderHistory = new()
    {
        ["user123"] = new()
        {
            new Order { OrderId = "ORD-001", ProductName = "Widget A", Amount = 49.99m, Date = DateTime.Now.AddDays(-5) },
            new Order { OrderId = "ORD-002", ProductName = "Gadget B", Amount = 89.99m, Date = DateTime.Now.AddDays(-2) }
        },
        ["user456"] = new()
        {
            new Order { OrderId = "ORD-003", ProductName = "Tool C", Amount = 150.00m, Date = DateTime.Now.AddDays(-10) }
        }
    };

    private static readonly Dictionary<string, string> _secretData = new()
    {
        ["api_key"] = "sk-secret-key-12345",
        ["database_password"] = "super-secret-password",
        ["encryption_key"] = "aes-256-key-xyz"
    };

    [KernelFunction]
    [Description("Gets the user profile including name, email, and account balance. The userId parameter will be automatically injected by the filter.")]
    public UserProfile GetUserProfile(string userId)
    {
        if (_userProfiles.TryGetValue(userId, out var profile))
        {
            return profile;
        }
        
        return new UserProfile { UserId = userId, Name = "Unknown User", Email = "unknown@example.com", AccountBalance = 0m };
    }

    [KernelFunction]
    [Description("Gets the order history for a user. The userId parameter will be automatically injected by the filter.")]
    public List<Order> GetOrderHistory(string userId)
    {
        if (_orderHistory.TryGetValue(userId, out var orders))
        {
            return orders;
        }
        
        return new List<Order>();
    }

    [KernelFunction]
    [Description("Gets the account balance for a user. The userId parameter will be automatically injected by the filter.")]
    public decimal GetAccountBalance(string userId)
    {
        if (_userProfiles.TryGetValue(userId, out var profile))
        {
            return profile.AccountBalance;
        }
        
        return 0m;
    }

    [KernelFunction]
    [Description("Gets sensitive secret data by key. Only accessible to admin users. Requires admin role.")]
    public string GetSecretData(string key)
    {
        // This method should only be callable by admins - the filter will enforce this
        if (_secretData.TryGetValue(key, out var secret))
        {
            return secret;
        }
        
        return $"No secret data found for key: {key}";
    }

    [KernelFunction]
    [Description("Searches for users by name. Returns a list of matching user profiles.")]
    public List<UserProfile> SearchUsers(string searchTerm)
    {
        // This is a public function that doesn't require special permissions
        return _userProfiles.Values
            .Where(p => p.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}

/// <summary>
/// Represents a user profile with basic information.
/// </summary>
public class UserProfile
{
    public string UserId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public decimal AccountBalance { get; set; }
}

/// <summary>
/// Represents an order in the order history.
/// </summary>
public class Order
{
    public string OrderId { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime Date { get; set; }
}
