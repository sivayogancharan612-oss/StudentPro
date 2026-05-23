using Microsoft.Data.SqlClient;
using StudentPro.Management.Database;
using StudentPro.Management.Models;

namespace StudentPro.Management.Utility;

internal static class CourseRepository
{
    internal static List<Course> FetchAll()
    {
        var list = new List<Course>();
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(
            "SELECT * FROM Courses ORDER BY CourseCode;", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(Map(r));
        return list;
    }

    internal static void Insert(Course c)
    {
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(@"
            INSERT INTO Courses (CourseCode,CourseName,Department,Credits,Semester,IsActive)
            VALUES (@cd,@nm,@dept,@cr,@sem,@active);", conn);
        Bind(cmd, c);
        cmd.ExecuteNonQuery();
        AuditEngine.Record("INSERT", "Course", c.CourseCode,
            after: $"Code={c.CourseCode} Name={c.CourseName}");
    }

    internal static void Update(Course c)
    {
        var old = FetchById(c.CourseId);
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(@"
            UPDATE Courses SET
                CourseCode=@cd, CourseName=@nm, Department=@dept,
                Credits=@cr, Semester=@sem, IsActive=@active
            WHERE CourseId=@id;", conn);
        Bind(cmd, c);
        cmd.Parameters.AddWithValue("@id", c.CourseId);
        cmd.ExecuteNonQuery();
        AuditEngine.Record("UPDATE", "Course", c.CourseCode,
            before: $"Name={old?.CourseName}",
            after:  $"Name={c.CourseName}");
    }

    internal static void Delete(int id, string code)
    {
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(
            "DELETE FROM Courses WHERE CourseId=@id;", conn);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
        AuditEngine.Record("DELETE", "Course", code);
    }

    internal static Course? FetchById(int id)
    {
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(
            "SELECT * FROM Courses WHERE CourseId=@id;", conn);
        cmd.Parameters.AddWithValue("@id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? Map(r) : null;
    }

    private static void Bind(SqlCommand cmd, Course c)
    {
        cmd.Parameters.AddWithValue("@cd",     c.CourseCode);
        cmd.Parameters.AddWithValue("@nm",     c.CourseName);
        cmd.Parameters.AddWithValue("@dept",   c.Department);
        cmd.Parameters.AddWithValue("@cr",     c.Credits);
        cmd.Parameters.AddWithValue("@sem",    c.Semester);
        cmd.Parameters.AddWithValue("@active", c.IsActive);
    }

    private static Course Map(SqlDataReader r) => new()
    {
        CourseId   = (int)r["CourseId"],
        CourseCode = (string)r["CourseCode"],
        CourseName = (string)r["CourseName"],
        Department = (string)r["Department"],
        Credits    = (int)(byte)r["Credits"],
        Semester   = (string)r["Semester"],
        IsActive   = (bool)r["IsActive"],
    };
}
