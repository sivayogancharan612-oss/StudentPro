namespace StudentPro.Management.Models;

public sealed class Grade
{
    public int     GradeId    { get; set; }
    public int     StudentId  { get; set; }
    public string  StudentName { get; set; } = string.Empty;
    public int     CourseId   { get; set; }
    public string  CourseName { get; set; } = string.Empty;
    public string  CourseCode { get; set; } = string.Empty;
    public string  GradeLetter { get; set; } = string.Empty;
    public decimal GradePoint { get; set; }
    public DateTime RecordedAt { get; set; }

    public string GradeDisplay => $"{GradeLetter}  ({GradePoint:F1})";
}
