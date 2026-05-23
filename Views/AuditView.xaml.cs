using System.Windows;
using System.Windows.Controls;
using StudentPro.Management.Models;
using StudentPro.Management.Utility;

namespace StudentPro.Management.Views;

public partial class AuditView : UserControl
{
    private List<AuditEntry> auditCache = [];

    private static readonly string[] entityTypes = ["All", "Student", "Course", "Grade", "Fee", "Attendance", "SystemUser", "Session"];
    private static readonly string[] actionTypes = ["All", "INSERT", "UPDATE", "DELETE"];

    public AuditView()
    {
        InitializeComponent();
        ViewHelper.SetComboStrings(EntityTypeFilter, entityTypes, "All");
        ViewHelper.SetComboStrings(ActionTypeFilter, actionTypes, "All");
        this.Loaded += (s, e) => RefreshAll();
    }

    public void RefreshAll()
    {
        auditCache = AuditRepository.FetchRecent(200);
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        var entityFilter = EntityTypeFilter.SelectedItem as string ?? "All";
        var actionFilter = ActionTypeFilter.SelectedItem as string ?? "All";
        var actorSearch  = ActorSearchInput.Text.Trim();

        var filtered = auditCache.AsEnumerable();

        if (entityFilter != "All")
            filtered = filtered.Where(e => e.EntityType.Equals(entityFilter, StringComparison.OrdinalIgnoreCase));
        if (actionFilter != "All")
            filtered = filtered.Where(e => e.Action.Equals(actionFilter, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrEmpty(actorSearch))
            filtered = filtered.Where(e => e.Actor.Contains(actorSearch, StringComparison.OrdinalIgnoreCase));

        auditGrid.ItemsSource = filtered.ToList();
        DiffPanel.Visibility  = Visibility.Collapsed;
    }

    // ── Events ─────────────────────────────────────────────────────────────────

    private void FilterChanged(object s, SelectionChangedEventArgs e) => ApplyFilters();

    private void ActorSearch_TextChanged(object s, TextChangedEventArgs e) => ApplyFilters();

    private void RefreshBtn_Click(object s, RoutedEventArgs e) => RefreshAll();

    /// <summary>
    /// When a row with Before/After diff data is selected, slide up the diff detail panel
    /// showing exactly what changed. Rows without diff data collapse the panel.
    /// </summary>
    private void AuditGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (auditGrid.SelectedItem is not AuditEntry entry)
        {
            DiffPanel.Visibility = Visibility.Collapsed;
            return;
        }

        if (entry.HasDiff)
        {
            BeforeText.Text      = entry.Before ?? "(none)";
            AfterText.Text       = entry.After  ?? "(none)";
            DiffPanel.Visibility = Visibility.Visible;
        }
        else
        {
            DiffPanel.Visibility = Visibility.Collapsed;
        }
    }
}
