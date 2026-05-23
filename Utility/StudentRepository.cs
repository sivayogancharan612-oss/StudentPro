using Microsoft.Data.SqlClient;
using StudentPro.Management.Database;
using StudentPro.Management.Models;

namespace StudentPro.Management.Utility;

/// <summary>
/// All student persistence operations in one place. Each method owns its own
/// connection lifetime to keep the data layer thread-safe and prevent connection
/// leaks even when callers forget to handle exceptions.
/// </summary>
internal static class StudentRepository
{
    internal static List<Student> FetchAll(string? statusFilter = null)
    {
        var results = new List<Student>();

        var sql = statusFilter is null
            ? "SELECT * FROM Students ORDER BY FullName;"
            : "SELECT * FROM Students WHERE EnrollmentStatus = @status ORDER BY FullName;";

        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(sql, conn);

        if (statusFilter is not null)
            cmd.Parameters.AddWithValue("@status", statusFilter);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            results.Add(MapRow(reader));

        return results;
    }

    internal static Student? FetchById(int studentId)
    {
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(
            "SELECT * FROM Students WHERE StudentId = @id;", conn);
        cmd.Parameters.AddWithValue("@id", studentId);

        using var reader = cmd.ExecuteReader();
        return reader.Read() ? MapRow(reader) : null;
    }

    internal static void Insert(Student s)
    {
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(@"
            INSERT INTO Students
                (FullName, DateOfBirth, Email, Phone, Department,
                 YearOfStudy, GPA, EnrollmentStatus, EnrolledOn)
            VALUES
                (@fn, @dob, @em, @ph, @dept, @yr, @gpa, @status, @enr);", conn);

        BindStudentParams(cmd, s);
        cmd.ExecuteNonQuery();

        AuditEngine.Record("INSERT", "Student", s.FullName);
    }

    internal static void Update(Student s, Student? before = null)
    {
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(@"
            UPDATE Students SET
                FullName         = @fn,
                DateOfBirth      = @dob,
                Email            = @em,
                Phone            = @ph,
                Department       = @dept,
                YearOfStudy      = @yr,
                GPA              = @gpa,
                EnrollmentStatus = @status,
                UpdatedAt        = SYSUTCDATETIME()
            WHERE StudentId = @id;", conn);

        BindStudentParams(cmd, s);
        cmd.Parameters.AddWithValue("@id", s.StudentId);
        cmd.ExecuteNonQuery();

        AuditEngine.Record("UPDATE", "Student", s.FullName,
            before: before is not null ? $"GPA={before.GPA} Status={before.EnrollmentStatus}" : null,
            after:  $"GPA={s.GPA} Status={s.EnrollmentStatus}");
    }

    internal static void Delete(int studentId, string studentName)
    {
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(
            "DELETE FROM Students WHERE StudentId = @id;", conn);
        cmd.Parameters.AddWithValue("@id", studentId);
        cmd.ExecuteNonQuery();

        AuditEngine.Record("DELETE", "Student", studentName);
    }

    /// <summary>
    /// Promotes all Active students who are below the maximum year.
    /// The operation wraps every UPDATE in a single SqlTransaction — if any row
    /// fails (e.g. a constraint violation), the entire promotion batch rolls back
    /// to prevent a partially-upgraded cohort from corrupting academic records.
    /// </summary>
    /// <returns>The count of student records that were advanced.</returns>
    internal static int BulkPromote()
    {
        using var conn = DatabaseHelper.OpenConnection();
        using var tx   = conn.BeginTransaction();

        try
        {
            // Collect only those eligible for promotion before mutating anything.
            var eligibleIds = new List<(int Id, string Name)>();
            using (var selectCmd = new SqlCommand(@"
                SELECT StudentId, FullName
                FROM   Students
                WHERE  EnrollmentStatus = 'Active'
                  AND  YearOfStudy < 6;", conn, tx))
            using (var reader = selectCmd.ExecuteReader())
            {
                while (reader.Read())
                    eligibleIds.Add(((int)reader["StudentId"], (string)reader["FullName"]));
            }

            // Execute the year increment for each eligible student individually
            // so we can write a precise audit entry per record rather than one
            // vague bulk-operation entry.
            foreach (var (id, name) in eligibleIds)
            {
                using var updateCmd = new SqlCommand(@"
                    UPDATE Students
                    SET    YearOfStudy = YearOfStudy + 1,
                           UpdatedAt   = SYSUTCDATETIME()
                    WHERE  StudentId   = @id;", conn, tx);
                updateCmd.Parameters.AddWithValue("@id", id);
                updateCmd.ExecuteNonQuery();

                AuditEngine.Record(conn, tx, "UPDATE", "Student", $"Promoted → Year+1: {name}");
            }

            tx.Commit();
            return eligibleIds.Count;
        }
        catch
        {
            // If anything goes wrong mid-loop, roll back so no partial promotions persist.
            tx.Rollback();
            throw;
        }
    }

    internal static (int Total, int Active, int Probation, int Departments) FetchDashboardStats()
    {
        using var conn = DatabaseHelper.OpenConnection();
        using var cmd  = new SqlCommand(@"
            SELECT
                COUNT(*)                                                     AS Total,
                SUM(CASE WHEN EnrollmentStatus = 'Active'    THEN 1 ELSE 0 END) AS Active,
                SUM(CASE WHEN EnrollmentStatus = 'Probation' THEN 1 ELSE 0 END) AS Probation,
                COUNT(DISTINCT Department)                                    AS Departments
            FROM Students;", conn);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return (0, 0, 0, 0);

        return (
            (int)reader["Total"],
            (int)reader["Active"],
            (int)reader["Probation"],
            (int)reader["Departments"]
        );
    }

    // ── Shared Helpers ─────────────────────────────────────────────────────────

    private static void BindStudentParams(SqlCommand cmd, Student s)
    {
        cmd.Parameters.AddWithValue("@fn",     s.FullName);
        cmd.Parameters.AddWithValue("@dob",    s.DateOfBirth);
        cmd.Parameters.AddWithValue("@em",     s.Email);
        cmd.Parameters.AddWithValue("@ph",     (object?)s.Phone ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@dept",   s.Department);
        cmd.Parameters.AddWithValue("@yr",     s.YearOfStudy);
        cmd.Parameters.AddWithValue("@gpa",    s.GPA);
        cmd.Parameters.AddWithValue("@status", s.EnrollmentStatus);
        cmd.Parameters.AddWithValue("@enr",    s.EnrolledOn);
    }

    private static Student MapRow(SqlDataReader r) => new()
    {
        StudentId        = (int)r["StudentId"],
        FullName         = (string)r["FullName"],
        DateOfBirth      = (DateTime)r["DateOfBirth"],
        Email            = (string)r["Email"],
        Phone            = r["Phone"] as string,
        Department       = (string)r["Department"],
        YearOfStudy      = (int)(byte)r["YearOfStudy"],
        GPA              = (decimal)r["GPA"],
        EnrollmentStatus = (string)r["EnrollmentStatus"],
        EnrolledOn       = (DateTime)r["EnrolledOn"],
        UpdatedAt        = (DateTime)r["UpdatedAt"],
        TuitionBalance   = (decimal)r["TuitionBalance"],
    };
}
