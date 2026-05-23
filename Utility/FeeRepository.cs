using Microsoft.Data.SqlClient;
using StudentPro.Management.Database;
using StudentPro.Management.Models;

namespace StudentPro.Management.Utility;

internal static class FeeRepository
{
    internal static List<FeeRecord> FetchAll(string? statusFilter = null)
    {
        var list = new List<FeeRecord>();
        var sql = @"
            SELECT f.FeeId, f.StudentId, s.FullName AS StudentName,
                   f.Description, f.AmountDue, f.AmountPaid,
                   f.DueDate, f.PaidDate, f.Status
            FROM   Fees f
            JOIN   Students s ON s.StudentId = f.StudentId
            WHERE  (@status IS NULL OR f.Status = @status)
            ORDER  BY f.DueDate DESC;";

        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@status", (object?)statusFilter ?? DBNull.Value);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(Map(r));
        return list;
    }

    internal static (decimal TotalDue, decimal TotalPaid, decimal TotalPending) FetchSummary()
    {
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(@"
            SELECT
                SUM(AmountDue)  AS TotalDue,
                SUM(AmountPaid) AS TotalPaid,
                SUM(AmountDue - AmountPaid) AS TotalPending
            FROM Fees;", conn);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return (0, 0, 0);
        return (
            r["TotalDue"]     == DBNull.Value ? 0m : (decimal)r["TotalDue"],
            r["TotalPaid"]    == DBNull.Value ? 0m : (decimal)r["TotalPaid"],
            r["TotalPending"] == DBNull.Value ? 0m : (decimal)r["TotalPending"]
        );
    }

    internal static void Insert(FeeRecord fee)
    {
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(@"
            INSERT INTO Fees (StudentId,Description,AmountDue,AmountPaid,DueDate,Status)
            VALUES (@sid,@desc,@due,@paid,@dd,@st);", conn);
        Bind(cmd, fee);
        cmd.ExecuteNonQuery();
        AuditEngine.Record("INSERT", "Fee", fee.Description,
            after: $"Student={fee.StudentId} Due={fee.AmountDue:N0}");
    }

    internal static void RecordPayment(int feeId, decimal paymentAmount)
    {
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(@"
            UPDATE Fees SET
                AmountPaid = AmountPaid + @payment,
                PaidDate   = CASE WHEN AmountPaid + @payment >= AmountDue THEN CAST(SYSUTCDATETIME() AS DATE) ELSE PaidDate END,
                Status     = CASE WHEN AmountPaid + @payment >= AmountDue THEN 'Paid'
                                  WHEN AmountPaid + @payment > 0           THEN 'Partial'
                                  ELSE 'Pending' END
            WHERE FeeId = @id;", conn);
        cmd.Parameters.AddWithValue("@payment", paymentAmount);
        cmd.Parameters.AddWithValue("@id",      feeId);
        cmd.ExecuteNonQuery();
        AuditEngine.Record("UPDATE", "Fee", $"FeeId={feeId}",
            after: $"PaymentApplied={paymentAmount:N0}");
    }

    internal static void Delete(int feeId, string desc)
    {
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand("DELETE FROM Fees WHERE FeeId=@id;", conn);
        cmd.Parameters.AddWithValue("@id", feeId);
        cmd.ExecuteNonQuery();
        AuditEngine.Record("DELETE", "Fee", desc);
    }

    private static void Bind(SqlCommand cmd, FeeRecord f)
    {
        cmd.Parameters.AddWithValue("@sid",  f.StudentId);
        cmd.Parameters.AddWithValue("@desc", f.Description);
        cmd.Parameters.AddWithValue("@due",  f.AmountDue);
        cmd.Parameters.AddWithValue("@paid", f.AmountPaid);
        cmd.Parameters.AddWithValue("@dd",   f.DueDate);
        cmd.Parameters.AddWithValue("@st",   f.Status);
    }

    private static FeeRecord Map(SqlDataReader r) => new()
    {
        FeeId       = (int)r["FeeId"],
        StudentId   = (int)r["StudentId"],
        StudentName = (string)r["StudentName"],
        Description = (string)r["Description"],
        AmountDue   = (decimal)r["AmountDue"],
        AmountPaid  = (decimal)r["AmountPaid"],
        DueDate     = (DateTime)r["DueDate"],
        PaidDate    = r["PaidDate"] as DateTime?,
        Status      = (string)r["Status"],
    };
}
