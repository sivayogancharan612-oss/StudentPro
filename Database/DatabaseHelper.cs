using Microsoft.Data.SqlClient;
using System.Windows;

namespace StudentPro.Management.Database;

/// <summary>
/// Central data access infrastructure. Owns the connection string, bootstraps the full schema
/// (Users, Students, Courses, Attendance, Fees, AuditLogs) on first run, and exposes a factory
/// method for fresh SqlConnection instances. All SQL is 100% parameterized.
/// </summary>
internal static class DatabaseHelper
{
    private const string MasterConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=master;Integrated Security=True;TrustServerCertificate=True;";

    private const string AppConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=StudentProDB;Integrated Security=True;TrustServerCertificate=True;";

    private const string DatabaseName = "StudentProDB";

    internal static SqlConnection OpenConnection()
    {
        var conn = new SqlConnection(AppConnectionString);
        conn.Open();
        return conn;
    }

    internal static void EnsureDatabase()
    {
        try
        {
            if (!DatabaseExists()) CreateDatabase();
            EnsureSchema();
            if (!SeedDataExists()) SeedInitialData();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Fatal: Database initialisation failed.\n\n{ex.Message}",
                "StudentPro — Startup Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Application.Current.Shutdown();
        }
    }

    private static bool DatabaseExists()
    {
        using var conn = new SqlConnection(MasterConnectionString);
        conn.Open();
        using var cmd = new SqlCommand(
            "SELECT COUNT(1) FROM sys.databases WHERE name = @dbName;", conn);
        cmd.Parameters.AddWithValue("@dbName", DatabaseName);
        return (int)cmd.ExecuteScalar()! > 0;
    }

    private static void CreateDatabase()
    {
        using var conn = new SqlConnection(MasterConnectionString);
        conn.Open();
        using var cmd = new SqlCommand($"CREATE DATABASE [{DatabaseName}];", conn);
        cmd.ExecuteNonQuery();
    }

    private static void EnsureSchema()
    {
        using var conn = OpenConnection();

        // ── Users ──────────────────────────────────────────────────────────────
        Exec(conn, @"
            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name='Users')
            CREATE TABLE Users (
                UserId       INT IDENTITY(1,1) PRIMARY KEY,
                Username     NVARCHAR(60)  NOT NULL,
                PasswordHash NVARCHAR(256) NOT NULL,
                Role         NVARCHAR(20)  NOT NULL DEFAULT 'Staff',
                IsActive     BIT           NOT NULL DEFAULT 1,
                CreatedAt    DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
            );");
        Exec(conn, @"
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Users_Username')
            CREATE UNIQUE INDEX IX_Users_Username ON Users(Username);");

        // ── Students ───────────────────────────────────────────────────────────
        Exec(conn, @"
            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name='Students')
            CREATE TABLE Students (
                StudentId        INT IDENTITY(1,1) PRIMARY KEY,
                FullName         NVARCHAR(120) NOT NULL,
                DateOfBirth      DATE          NOT NULL,
                Email            NVARCHAR(180) NOT NULL,
                Phone            NVARCHAR(20)  NULL,
                Department       NVARCHAR(80)  NOT NULL,
                YearOfStudy      TINYINT       NOT NULL CHECK (YearOfStudy BETWEEN 1 AND 6),
                GPA              DECIMAL(3,2)  NOT NULL CHECK (GPA BETWEEN 0.00 AND 4.00),
                EnrollmentStatus NVARCHAR(20)  NOT NULL DEFAULT 'Active',
                EnrolledOn       DATE          NOT NULL DEFAULT CAST(SYSUTCDATETIME() AS DATE),
                TuitionBalance   DECIMAL(10,2) NOT NULL DEFAULT 0,
                UpdatedAt        DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
            );");
        Exec(conn, @"
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Students_Department')
            CREATE INDEX IX_Students_Department ON Students(Department);");
        Exec(conn, @"
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Students_Status')
            CREATE INDEX IX_Students_Status ON Students(EnrollmentStatus);");

        // ── Courses ────────────────────────────────────────────────────────────
        Exec(conn, @"
            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name='Courses')
            CREATE TABLE Courses (
                CourseId    INT IDENTITY(1,1) PRIMARY KEY,
                CourseCode  NVARCHAR(20)  NOT NULL UNIQUE,
                CourseName  NVARCHAR(120) NOT NULL,
                Department  NVARCHAR(80)  NOT NULL,
                Credits     TINYINT       NOT NULL DEFAULT 3,
                Semester    NVARCHAR(20)  NOT NULL,
                IsActive    BIT           NOT NULL DEFAULT 1
            );");

        // ── Grades (StudentId + CourseId → one grade per enrolment) ───────────
        Exec(conn, @"
            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name='Grades')
            CREATE TABLE Grades (
                GradeId    INT IDENTITY(1,1) PRIMARY KEY,
                StudentId  INT            NOT NULL REFERENCES Students(StudentId) ON DELETE CASCADE,
                CourseId   INT            NOT NULL REFERENCES Courses(CourseId)   ON DELETE CASCADE,
                Grade      NVARCHAR(5)    NOT NULL,
                GradePoint DECIMAL(3,2)   NOT NULL,
                RecordedAt DATETIME2      NOT NULL DEFAULT SYSUTCDATETIME(),
                CONSTRAINT UQ_Grades_Student_Course UNIQUE (StudentId, CourseId)
            );");
        Exec(conn, @"
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Grades_Student')
            CREATE INDEX IX_Grades_Student ON Grades(StudentId);");

        // ── Attendance ─────────────────────────────────────────────────────────
        Exec(conn, @"
            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name='Attendance')
            CREATE TABLE Attendance (
                AttendanceId INT IDENTITY(1,1) PRIMARY KEY,
                StudentId    INT           NOT NULL REFERENCES Students(StudentId) ON DELETE CASCADE,
                CourseId     INT           NULL     REFERENCES Courses(CourseId),
                AttendDate   DATE          NOT NULL,
                Status       NVARCHAR(10)  NOT NULL DEFAULT 'Present',
                Notes        NVARCHAR(200) NULL,
                CONSTRAINT UQ_Attendance_Student_Date_Course UNIQUE (StudentId, AttendDate, CourseId)
            );");
        Exec(conn, @"
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Attendance_Date')
            CREATE INDEX IX_Attendance_Date ON Attendance(AttendDate DESC);");

        // ── Fees ───────────────────────────────────────────────────────────────
        Exec(conn, @"
            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name='Fees')
            CREATE TABLE Fees (
                FeeId       INT IDENTITY(1,1) PRIMARY KEY,
                StudentId   INT            NOT NULL REFERENCES Students(StudentId) ON DELETE CASCADE,
                Description NVARCHAR(120)  NOT NULL,
                AmountDue   DECIMAL(10,2)  NOT NULL,
                AmountPaid  DECIMAL(10,2)  NOT NULL DEFAULT 0,
                DueDate     DATE           NOT NULL,
                PaidDate    DATE           NULL,
                Status      NVARCHAR(20)   NOT NULL DEFAULT 'Pending',
                CreatedAt   DATETIME2      NOT NULL DEFAULT SYSUTCDATETIME()
            );");
        Exec(conn, @"
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Fees_Student')
            CREATE INDEX IX_Fees_Student ON Fees(StudentId);");
        Exec(conn, @"
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Fees_Status')
            CREATE INDEX IX_Fees_Status ON Fees(Status);");

        // ── AuditLogs ──────────────────────────────────────────────────────────
        Exec(conn, @"
            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name='AuditLogs')
            CREATE TABLE AuditLogs (
                LogId      INT IDENTITY(1,1) PRIMARY KEY,
                Actor      NVARCHAR(60)  NOT NULL,
                Action     NVARCHAR(20)  NOT NULL,
                EntityType NVARCHAR(40)  NOT NULL,
                EntityRef  NVARCHAR(200) NOT NULL,
                Before     NVARCHAR(MAX) NULL,
                After      NVARCHAR(MAX) NULL,
                OccurredAt DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
            );");
        Exec(conn, @"
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_AuditLogs_OccurredAt')
            CREATE INDEX IX_AuditLogs_OccurredAt ON AuditLogs(OccurredAt DESC);");
    }

    private static bool SeedDataExists()
    {
        using var conn = OpenConnection();
        using var cmd = new SqlCommand("SELECT COUNT(1) FROM Users;", conn);
        return (int)cmd.ExecuteScalar()! > 0;
    }

    private static void SeedInitialData()
    {
        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();
        try
        {
            // ── Users ──────────────────────────────────────────────────────────
            InsertUser(conn, tx, "admin", "admin123", "Admin");
            InsertUser(conn, tx, "staff", "staff123", "Staff");

            // ── Students ───────────────────────────────────────────────────────
            int s1 = InsertStudent(conn, tx, "Arjun Mehta",       "2002-03-15", "arjun.mehta@studentpro.edu",      "9876543210", "Computer Science",   3, 3.82m, "Active",    "2022-08-01", 45000m);
            int s2 = InsertStudent(conn, tx, "Priya Nair",        "2003-07-22", "priya.nair@studentpro.edu",       "9123456789", "Electrical Eng.",    2, 3.55m, "Active",    "2023-08-01", 0m);
            int s3 = InsertStudent(conn, tx, "Daniel Osei",       "2001-11-05", "daniel.osei@studentpro.edu",      "9988776655", "Business Analytics", 4, 2.40m, "Probation", "2021-08-01", 120000m);
            int s4 = InsertStudent(conn, tx, "Fatima Al-Rashidi", "2004-01-30", "fatima.alrashidi@studentpro.edu", "9012345678", "Mechanical Eng.",    1, 3.90m, "Active",    "2024-08-01", 0m);
            int s5 = InsertStudent(conn, tx, "Liam Kowalski",     "2000-09-18", "liam.kowalski@studentpro.edu",    "9871234560", "Data Science",       4, 1.95m, "Probation", "2021-08-01", 85000m);

            // ── Courses ────────────────────────────────────────────────────────
            int c1 = InsertCourse(conn, tx, "CS301", "Data Structures & Algorithms", "Computer Science",   4, "Semester 5");
            int c2 = InsertCourse(conn, tx, "EE201", "Circuit Theory",               "Electrical Eng.",   3, "Semester 3");
            int c3 = InsertCourse(conn, tx, "BA401", "Strategic Management",         "Business Analytics",3, "Semester 7");

            // ── Grades ─────────────────────────────────────────────────────────
            InsertGrade(conn, tx, s1, c1, "A",  4.00m);
            InsertGrade(conn, tx, s2, c2, "B+", 3.50m);
            InsertGrade(conn, tx, s3, c3, "C",  2.00m);

            // ── Attendance (last 7 days for student 1) ─────────────────────────
            for (int i = 1; i <= 7; i++)
            {
                var date   = DateTime.Today.AddDays(-i);
                var status = i % 5 == 0 ? "Absent" : "Present";
                InsertAttendance(conn, tx, s1, c1, date, status);
                InsertAttendance(conn, tx, s2, c2, date, status);
            }

            // ── Fees ───────────────────────────────────────────────────────────
            InsertFee(conn, tx, s1, "Annual Tuition Fee 2024",    150000m,  105000m, "2024-09-01", "Partial");
            InsertFee(conn, tx, s3, "Annual Tuition Fee 2024",    150000m,  30000m,  "2024-09-01", "Pending");
            InsertFee(conn, tx, s5, "Annual Tuition Fee 2024",    150000m,  65000m,  "2024-09-01", "Partial");
            InsertFee(conn, tx, s2, "Annual Tuition Fee 2024",    150000m,  150000m, "2024-09-01", "Paid");
            InsertFee(conn, tx, s4, "Annual Tuition Fee 2024",    150000m,  150000m, "2024-09-01", "Paid");

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    // ── Seed Helpers ───────────────────────────────────────────────────────────

    private static void InsertUser(SqlConnection c, SqlTransaction tx, string u, string pwd, string role)
    {
        var hash = BCrypt.Net.BCrypt.HashPassword(pwd);
        using var cmd = new SqlCommand(
            "INSERT INTO Users (Username,PasswordHash,Role) VALUES (@u,@ph,@r);", c, tx);
        cmd.Parameters.AddWithValue("@u",  u);
        cmd.Parameters.AddWithValue("@ph", hash);
        cmd.Parameters.AddWithValue("@r",  role);
        cmd.ExecuteNonQuery();
    }

    private static int InsertStudent(SqlConnection c, SqlTransaction tx,
        string name, string dob, string email, string phone, string dept,
        int year, decimal gpa, string status, string enrolled, decimal balance)
    {
        using var cmd = new SqlCommand(@"
            INSERT INTO Students
                (FullName,DateOfBirth,Email,Phone,Department,YearOfStudy,GPA,EnrollmentStatus,EnrolledOn,TuitionBalance)
            VALUES(@fn,@dob,@em,@ph,@dept,@yr,@gpa,@st,@enr,@bal);
            SELECT CAST(SCOPE_IDENTITY() AS INT);", c, tx);
        cmd.Parameters.AddWithValue("@fn",   name);
        cmd.Parameters.AddWithValue("@dob",  DateTime.Parse(dob));
        cmd.Parameters.AddWithValue("@em",   email);
        cmd.Parameters.AddWithValue("@ph",   phone);
        cmd.Parameters.AddWithValue("@dept", dept);
        cmd.Parameters.AddWithValue("@yr",   year);
        cmd.Parameters.AddWithValue("@gpa",  gpa);
        cmd.Parameters.AddWithValue("@st",   status);
        cmd.Parameters.AddWithValue("@enr",  DateTime.Parse(enrolled));
        cmd.Parameters.AddWithValue("@bal",  balance);
        return (int)cmd.ExecuteScalar()!;
    }

    private static int InsertCourse(SqlConnection c, SqlTransaction tx,
        string code, string name, string dept, int credits, string semester)
    {
        using var cmd = new SqlCommand(@"
            INSERT INTO Courses (CourseCode,CourseName,Department,Credits,Semester)
            VALUES (@cd,@nm,@dept,@cr,@sem);
            SELECT CAST(SCOPE_IDENTITY() AS INT);", c, tx);
        cmd.Parameters.AddWithValue("@cd",   code);
        cmd.Parameters.AddWithValue("@nm",   name);
        cmd.Parameters.AddWithValue("@dept", dept);
        cmd.Parameters.AddWithValue("@cr",   credits);
        cmd.Parameters.AddWithValue("@sem",  semester);
        return (int)cmd.ExecuteScalar()!;
    }

    private static void InsertGrade(SqlConnection c, SqlTransaction tx,
        int studentId, int courseId, string grade, decimal point)
    {
        using var cmd = new SqlCommand(@"
            INSERT INTO Grades (StudentId,CourseId,Grade,GradePoint)
            VALUES (@sid,@cid,@gr,@gp);", c, tx);
        cmd.Parameters.AddWithValue("@sid", studentId);
        cmd.Parameters.AddWithValue("@cid", courseId);
        cmd.Parameters.AddWithValue("@gr",  grade);
        cmd.Parameters.AddWithValue("@gp",  point);
        cmd.ExecuteNonQuery();
    }

    private static void InsertAttendance(SqlConnection c, SqlTransaction tx,
        int studentId, int courseId, DateTime date, string status)
    {
        using var cmd = new SqlCommand(@"
            INSERT INTO Attendance (StudentId,CourseId,AttendDate,Status)
            VALUES (@sid,@cid,@dt,@st);", c, tx);
        cmd.Parameters.AddWithValue("@sid", studentId);
        cmd.Parameters.AddWithValue("@cid", courseId);
        cmd.Parameters.AddWithValue("@dt",  date);
        cmd.Parameters.AddWithValue("@st",  status);
        cmd.ExecuteNonQuery();
    }

    private static void InsertFee(SqlConnection c, SqlTransaction tx,
        int studentId, string desc, decimal due, decimal paid, string dueDate, string status)
    {
        using var cmd = new SqlCommand(@"
            INSERT INTO Fees (StudentId,Description,AmountDue,AmountPaid,DueDate,Status)
            VALUES (@sid,@desc,@due,@paid,@dd,@st);", c, tx);
        cmd.Parameters.AddWithValue("@sid",  studentId);
        cmd.Parameters.AddWithValue("@desc", desc);
        cmd.Parameters.AddWithValue("@due",  due);
        cmd.Parameters.AddWithValue("@paid", paid);
        cmd.Parameters.AddWithValue("@dd",   DateTime.Parse(dueDate));
        cmd.Parameters.AddWithValue("@st",   status);
        cmd.ExecuteNonQuery();
    }

    private static void Exec(SqlConnection conn, string sql)
    {
        using var cmd = new SqlCommand(sql, conn);
        cmd.ExecuteNonQuery();
    }
}
