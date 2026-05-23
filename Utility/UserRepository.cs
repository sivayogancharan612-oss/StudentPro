using Microsoft.Data.SqlClient;
using StudentPro.Management.Database;
using StudentPro.Management.Models;

namespace StudentPro.Management.Utility;

/// <summary>
/// Data access for system user records — deliberately separated from the student
/// repository to keep the admin-only management surface isolated from general
/// application code. Staff-role callers should never reach these methods.
/// </summary>
internal static class UserRepository
{
    /// <summary>
    /// Validates credentials and returns a populated SystemUser on success.
    /// BCrypt's constant-time comparison prevents timing attacks that a simple
    /// string equality check would be vulnerable to.
    /// </summary>
    internal static SystemUser? Authenticate(string username, string plainPassword)
    {
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(@"
            SELECT UserId, Username, PasswordHash, Role, IsActive
            FROM   Users
            WHERE  Username  = @u
              AND  IsActive  = 1;", conn);
        cmd.Parameters.AddWithValue("@u", username);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;

        var storedHash = (string)reader["PasswordHash"];
        if (!BCrypt.Net.BCrypt.Verify(plainPassword, storedHash)) return null;

        return new SystemUser
        {
            UserId   = (int)reader["UserId"],
            Username = (string)reader["Username"],
            Role     = (string)reader["Role"],
            IsActive = (bool)reader["IsActive"],
        };
    }

    internal static List<SystemUser> FetchAll()
    {
        var list = new List<SystemUser>();

        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(
            "SELECT UserId, Username, Role, IsActive, CreatedAt FROM Users ORDER BY Username;",
            conn);
        using var reader = cmd.ExecuteReader();

        while (reader.Read())
            list.Add(MapRow(reader));

        return list;
    }

    internal static void Insert(string username, string plainPassword, string role)
    {
        string hash = BCrypt.Net.BCrypt.HashPassword(plainPassword);

        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(@"
            INSERT INTO Users (Username, PasswordHash, Role)
            VALUES (@u, @ph, @r);", conn);

        cmd.Parameters.AddWithValue("@u",  username);
        cmd.Parameters.AddWithValue("@ph", hash);
        cmd.Parameters.AddWithValue("@r",  role);
        cmd.ExecuteNonQuery();

        AuditEngine.Record("INSERT", "SystemUser", username);
    }

    internal static void ResetPassword(int userId, string newPlainPassword)
    {
        string hash = BCrypt.Net.BCrypt.HashPassword(newPlainPassword);

        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(@"
            UPDATE Users
            SET    PasswordHash = @ph
            WHERE  UserId       = @id;", conn);

        cmd.Parameters.AddWithValue("@ph", hash);
        cmd.Parameters.AddWithValue("@id", userId);
        cmd.ExecuteNonQuery();

        AuditEngine.Record("UPDATE", "SystemUser", $"PasswordReset:UserId={userId}");
    }

    internal static void SetActiveState(int userId, bool isActive, string username)
    {
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(@"
            UPDATE Users SET IsActive = @active WHERE UserId = @id;", conn);

        cmd.Parameters.AddWithValue("@active", isActive);
        cmd.Parameters.AddWithValue("@id",     userId);
        cmd.ExecuteNonQuery();

        var verb = isActive ? "Activated" : "Deactivated";
        AuditEngine.Record("UPDATE", "SystemUser", $"{verb}: {username}");
    }

    internal static void Delete(int userId, string username)
    {
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(
            "DELETE FROM Users WHERE UserId = @id;", conn);
        cmd.Parameters.AddWithValue("@id", userId);
        cmd.ExecuteNonQuery();

        AuditEngine.Record("DELETE", "SystemUser", username);
    }

    private static SystemUser MapRow(SqlDataReader r) => new()
    {
        UserId    = (int)r["UserId"],
        Username  = (string)r["Username"],
        Role      = (string)r["Role"],
        IsActive  = (bool)r["IsActive"],
        CreatedAt = (DateTime)r["CreatedAt"],
    };
}
