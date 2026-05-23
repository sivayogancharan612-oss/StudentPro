namespace StudentPro.Management.Models;

public sealed class AttendanceRecord
{
    public int      AttendanceId { get; set; }
    public int      StudentId    { get; set; }
    public string   StudentName  { get; set; } = string.Empty;
    public int?     CourseId     { get; set; }
    public string   CourseName   { get; set; } = string.Empty;
    public DateTime AttendDate   { get; set; }
    public string   Status       { get; set; } = "Present";
    public string?  Notes        { get; set; }

    public bool IsPresent => Status.Equals("Present", StringComparison.OrdinalIgnoreCase);
}
