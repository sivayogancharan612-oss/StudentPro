namespace StudentPro.Management.Database;

/// <summary>
/// Process-wide authentication context. Populated once at login and consulted
/// throughout the session for permission checks. This is intentionally static
/// because a WPF desktop application runs in a single-user context — there is
/// no concurrent multi-tenant state to guard against.
/// </summary>
internal static class Session
{
    internal static int    CurrentUserId   { get; private set; }
    internal static string CurrentUser     { get; private set; } = string.Empty;
    internal static string CurrentRole     { get; private set; } = string.Empty;

    internal static bool IsAuthenticated => !string.IsNullOrEmpty(CurrentUser);
    internal static bool IsAdmin         => CurrentRole.Equals("Admin", StringComparison.OrdinalIgnoreCase);

    internal static void Establish(int userId, string username, string role)
    {
        CurrentUserId = userId;
        CurrentUser   = username;
        CurrentRole   = role;
    }

    internal static void Invalidate()
    {
        CurrentUserId = 0;
        CurrentUser   = string.Empty;
        CurrentRole   = string.Empty;
    }
}
