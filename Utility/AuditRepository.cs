using Microsoft.Data.SqlClient;
using StudentPro.Management.Database;
using StudentPro.Management.Models;

namespace StudentPro.Management.Utility;

internal static class AuditRepository
{
    internal static List<AuditEntry> FetchRecent(int maxRows = 60)
    {
        var list = new List<AuditEntry>();
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(@"
            SELECT TOP (@max)
                LogId, Actor, Action, EntityType, EntityRef,
                Before, After, OccurredAt
            FROM   AuditLogs
            ORDER  BY OccurredAt DESC;", conn);
        cmd.Parameters.AddWithValue("@max", maxRows);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new AuditEntry
            {
                LogId      = (int)r["LogId"],
                Actor      = (string)r["Actor"],
                Action     = (string)r["Action"],
                EntityType = (string)r["EntityType"],
                EntityRef  = (string)r["EntityRef"],
                Before     = r["Before"] as string,
                After      = r["After"]  as string,
                OccurredAt = (DateTime)r["OccurredAt"],
            });
        }
        return list;
    }

    internal static List<AuditEntry> FetchByActor(string actor) =>
        FetchRecent(500).Where(e => e.Actor.Equals(actor, StringComparison.OrdinalIgnoreCase)).ToList();

    internal static List<AuditEntry> FetchByEntity(string entityType) =>
        FetchRecent(500).Where(e => e.EntityType.Equals(entityType, StringComparison.OrdinalIgnoreCase)).ToList();
}
