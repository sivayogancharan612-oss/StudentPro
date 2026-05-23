namespace StudentPro.Management.Models;

public sealed class Course
{
    public int    CourseId   { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public int    Credits    { get; set; }
    public string Semester   { get; set; } = string.Empty;
    public bool   IsActive   { get; set; } = true;

    public string DisplayName => $"{CourseCode} — {CourseName}";
}
