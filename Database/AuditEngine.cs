using Microsoft.Data.SqlClient;
using StudentPro.Management.Database;

namespace StudentPro.Management.Database;

/// <summary>
/// Updated AuditEngine supporting Before/After state capture for the Black Box analytics page.
/// Every mutating operation passes a snapshot of pre-change and post-change state so the
/// Audit & Analytics view can reconstruct exactly what changed and who changed it.
/// </summary>
internal static class AuditEngine
{
    internal static void Record(string action, string entityType, string entityRef,
        string? before = null, string? after = null)
    {
        try
        {
            using var conn = DatabaseHelper.OpenConnection();
            using var cmd  = new SqlCommand(@"
                INSERT INTO AuditLogs (Actor,Action,EntityType,EntityRef,Before,After)
                VALUES (@actor,@action,@entityType,@entityRef,@before,@after);", conn);

            BindParams(cmd, action, entityType, entityRef, before, after);
            cmd.ExecuteNonQuery();
        }
        catch { /* Audit failures must never crash the application. */ }
    }

    internal static void Record(
        SqlConnection conn, SqlTransaction tx,
        string action, string entityType, string entityRef,
        string? before = null, string? after = null)
    {
        using var cmd = new SqlCommand(@"
            INSERT INTO AuditLogs (Actor,Action,EntityType,EntityRef,Before,After)
            VALUES (@actor,@action,@entityType,@entityRef,@before,@after);", conn, tx);

        BindParams(cmd, action, entityType, entityRef, before, after);
        cmd.ExecuteNonQuery();
    }

    private static void BindParams(SqlCommand cmd,
        string action, string entityType, string entityRef,
        string? before, string? after)
    {
        cmd.Parameters.AddWithValue("@actor",      Session.CurrentUser);
        cmd.Parameters.AddWithValue("@action",     action);
        cmd.Parameters.AddWithValue("@entityType", entityType);
        cmd.Parameters.AddWithValue("@entityRef",  entityRef);
        cmd.Parameters.AddWithValue("@before",     (object?)before ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@after",      (object?)after  ?? DBNull.Value);
    }
}
