using Microsoft.Data.SqlClient;
using StudentPro.Management.Database;
using StudentPro.Management.Models;

namespace StudentPro.Management.Utility;

internal static class GradeRepository
{
    internal static List<Grade> FetchAll(int? studentId = null, int? courseId = null)
    {
        var list = new List<Grade>();
        var sql = @"
            SELECT g.GradeId, g.StudentId, s.FullName AS StudentName,
                   g.CourseId, c.CourseName, c.CourseCode,
                   g.Grade AS GradeLetter, g.GradePoint, g.RecordedAt
            FROM   Grades g
            JOIN   Students s ON s.StudentId = g.StudentId
            JOIN   Courses  c ON c.CourseId  = g.CourseId
            WHERE  (@sid IS NULL OR g.StudentId = @sid)
              AND  (@cid IS NULL OR g.CourseId  = @cid)
            ORDER  BY g.RecordedAt DESC;";

        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@sid", (object?)studentId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@cid", (object?)courseId  ?? DBNull.Value);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(Map(r));
        return list;
    }

    internal static void Upsert(int studentId, int courseId, string grade, decimal point)
    {
        // Merge semantics — update the grade if the enrolment already exists.
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(@"
            MERGE Grades AS target
            USING (SELECT @sid AS StudentId, @cid AS CourseId) AS src
                ON target.StudentId = src.StudentId AND target.CourseId = src.CourseId
            WHEN MATCHED THEN
                UPDATE SET Grade=@gr, GradePoint=@gp, RecordedAt=SYSUTCDATETIME()
            WHEN NOT MATCHED THEN
                INSERT (StudentId,CourseId,Grade,GradePoint)
                VALUES (@sid,@cid,@gr,@gp);", conn);
        cmd.Parameters.AddWithValue("@sid", studentId);
        cmd.Parameters.AddWithValue("@cid", courseId);
        cmd.Parameters.AddWithValue("@gr",  grade);
        cmd.Parameters.AddWithValue("@gp",  point);
        cmd.ExecuteNonQuery();
        AuditEngine.Record("UPDATE", "Grade",
            $"Student={studentId} Course={courseId}",
            after: $"Grade={grade} GPA={point}");
    }

    internal static void Delete(int gradeId)
    {
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand("DELETE FROM Grades WHERE GradeId=@id;", conn);
        cmd.Parameters.AddWithValue("@id", gradeId);
        cmd.ExecuteNonQuery();
        AuditEngine.Record("DELETE", "Grade", $"GradeId={gradeId}");
    }

    private static Grade Map(SqlDataReader r) => new()
    {
        GradeId     = (int)r["GradeId"],
        StudentId   = (int)r["StudentId"],
        StudentName = (string)r["StudentName"],
        CourseId    = (int)r["CourseId"],
        CourseName  = (string)r["CourseName"],
        CourseCode  = (string)r["CourseCode"],
        GradeLetter = (string)r["GradeLetter"],
        GradePoint  = (decimal)r["GradePoint"],
        RecordedAt  = (DateTime)r["RecordedAt"],
    };
}
