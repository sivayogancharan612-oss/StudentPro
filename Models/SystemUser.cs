namespace StudentPro.Management.Models;

public sealed class SystemUser
{
    public int    UserId       { get; set; }
    public string Username     { get; set; } = string.Empty;
    public string Role         { get; set; } = string.Empty;
    public bool   IsActive     { get; set; }
    public DateTime CreatedAt  { get; set; }

    // Computed for direct DataGrid binding — keeps XAML converter-free.
    public string ActiveLabel  => IsActive ? "Active" : "Inactive";
}
