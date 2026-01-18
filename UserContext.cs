namespace SkFilterTest;

/// <summary>
/// Represents the authenticated user's context including identity and permissions.
/// This simulates what would typically come from an authentication system.
/// </summary>
public class UserContext
{
    public string UserId { get; set; } = string.Empty;
    public string[] Roles { get; set; } = Array.Empty<string>();
    
    public bool HasRole(string role)
    {
        return Roles.Contains(role, StringComparer.OrdinalIgnoreCase);
    }
}
