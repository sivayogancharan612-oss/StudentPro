namespace StudentPro.Management.Models;

public sealed class Student
{
    // Primary key mapped directly from the DB identity.
    public int StudentId { get; set; }
    
    public string FullName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Department { get; set; } = string.Empty;
    public int YearOfStudy { get; set; }
    public decimal GPA { get; set; }
    
    // Defaulting to active so we don't accidentally orphan new enrollments.
    public string EnrollmentStatus { get; set; } = "Active";
    public DateTime EnrolledOn { get; set; }
    public DateTime UpdatedAt { get; set; }
    public decimal TuitionBalance { get; set; }

    // Using expression body for simple UI conversions to keep the View lean.
    public string GpaDisplay => GPA.ToString("F2");
    public string StatusDisplay => EnrollmentStatus;

    // Generates a 1-2 letter avatar string (e.g. 'John Doe' -> 'JD').
    // We do this here rather than in a XAML converter for better performance in the DataGrid.
    public string Initials
    {
        get
        {
            var nameParts = FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (nameParts.Length >= 2)
                return $"{nameParts[0][0]}{nameParts[^1][0]}".ToUpper();
                
            return FullName.Length > 0 ? FullName[0].ToString().ToUpper() : "?";
        }
    }
}
