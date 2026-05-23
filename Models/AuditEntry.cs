namespace StudentPro.Management.Models;

public sealed class AuditEntry
{
    public int      LogId      { get; set; }
    public string   Actor      { get; set; } = string.Empty;
    public string   Action     { get; set; } = string.Empty;
    public string   EntityType { get; set; } = string.Empty;
    public string   EntityRef  { get; set; } = string.Empty;
    public string?  Before     { get; set; }
    public string?  After      { get; set; }
    public DateTime OccurredAt { get; set; }

    // Formatted for the dashboard mini-feed.
    public string FeedLine =>
        $"[{OccurredAt:HH:mm}]  {Actor}  →  {Action} {EntityType}  ({EntityRef})";

    // Whether this entry carries diff data for the Black Box view.
    public bool HasDiff => Before is not null || After is not null;

    // String label for the DIFF grid column — avoids needing a XAML converter.
    public string HasDiffLabel => HasDiff ? "●" : "";
}
