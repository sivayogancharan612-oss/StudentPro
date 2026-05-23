using Microsoft.Data.SqlClient;
using StudentPro.Management.Database;
using StudentPro.Management.Models;

namespace StudentPro.Management.Utility;

internal static class AttendanceRepository
{
    /// <summary>
    /// Returns attendance records for a given date window.
    /// Used by the calendar heatmap to colour-code each day cell.
    /// </summary>
    internal static List<AttendanceRecord> FetchByRange(DateTime from, DateTime to, int? studentId = null)
    {
        var list = new List<AttendanceRecord>();
        var sql = @"
            SELECT a.AttendanceId, a.StudentId, s.FullName AS StudentName,
                   a.CourseId, ISNULL(c.CourseName,'—') AS CourseName,
                   a.AttendDate, a.Status, a.Notes
            FROM   Attendance a
            JOIN   Students s ON s.StudentId = a.StudentId
            LEFT   JOIN Courses c ON c.CourseId = a.CourseId
            WHERE  a.AttendDate BETWEEN @from AND @to
              AND  (@sid IS NULL OR a.StudentId = @sid)
            ORDER  BY a.AttendDate DESC, s.FullName;";

        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@from", from);
        cmd.Parameters.AddWithValue("@to",   to);
        cmd.Parameters.AddWithValue("@sid",  (object?)studentId ?? DBNull.Value);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(Map(r));
        return list;
    }

    internal static void MarkAttendance(int studentId, int? courseId, DateTime date, string status)
    {
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(@"
            MERGE Attendance AS target
            USING (SELECT @sid AS StudentId, @cid AS CourseId, @dt AS AttendDate) AS src
                ON target.StudentId = src.StudentId
               AND (target.CourseId = src.CourseId OR (target.CourseId IS NULL AND src.CourseId IS NULL))
               AND target.AttendDate = src.AttendDate
            WHEN MATCHED THEN
                UPDATE SET Status = @status
            WHEN NOT MATCHED THEN
                INSERT (StudentId, CourseId, AttendDate, Status)
                VALUES (@sid, @cid, @dt, @status);", conn);
        cmd.Parameters.AddWithValue("@sid",    studentId);
        cmd.Parameters.AddWithValue("@cid",    (object?)courseId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@dt",     date);
        cmd.Parameters.AddWithValue("@status", status);
        cmd.ExecuteNonQuery();
        AuditEngine.Record("UPDATE", "Attendance",
            $"Student={studentId} Date={date:yyyy-MM-dd}", after: $"Status={status}");
    }

    /// <summary>
    /// Returns a daily present/absent count dictionary for the heatmap renderer.
    /// Key = date, Value = (PresentCount, AbsentCount).
    /// </summary>
    internal static Dictionary<DateTime, (int Present, int Absent)> FetchHeatmapData(
        DateTime from, DateTime to)
    {
        var map = new Dictionary<DateTime, (int, int)>();
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(@"
            SELECT AttendDate,
                   SUM(CASE WHEN Status='Present' THEN 1 ELSE 0 END) AS P,
                   SUM(CASE WHEN Status='Absent'  THEN 1 ELSE 0 END) AS A
            FROM   Attendance
            WHERE  AttendDate BETWEEN @from AND @to
            GROUP  BY AttendDate;", conn);
        cmd.Parameters.AddWithValue("@from", from);
        cmd.Parameters.AddWithValue("@to",   to);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            map[(DateTime)r["AttendDate"]] = ((int)r["P"], (int)r["A"]);
        return map;
    }

    private static AttendanceRecord Map(SqlDataReader r) => new()
    {
        AttendanceId = (int)r["AttendanceId"],
        StudentId    = (int)r["StudentId"],
        StudentName  = (string)r["StudentName"],
        CourseId     = r["CourseId"] as int?,
        CourseName   = (string)r["CourseName"],
        AttendDate   = (DateTime)r["AttendDate"],
        Status       = (string)r["Status"],
        Notes        = r["Notes"] as string,
    };
}
