using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using StudentPro.Management.Utility;

namespace StudentPro.Management.Views;

public partial class AttendanceView : UserControl
{
    private static readonly string[] attendanceStatuses = ["Present", "Absent", "Late"];

    public AttendanceView()
    {
        InitializeComponent();
        ViewHelper.SetComboStrings(MarkStatusCombo, attendanceStatuses, "Present");
        this.Loaded += (s, e) => RefreshAll();
    }

    public void RefreshAll()
    {
        LoadStudentDropdowns();
        RenderHeatmap();
        LoadDetailGrid(null);
    }

    private void LoadStudentDropdowns()
    {
        var students = StudentRepository.FetchAll();
        // "All" option represented by null-friendly approach using a wrapper
        AttStudentFilter.ItemsSource  = students;
        MarkStudentCombo.ItemsSource  = students;
        MarkCourseCombo.ItemsSource   = CourseRepository.FetchAll();
    }

    /// <summary>
    /// Renders 30 coloured day-cells into the WrapPanel heatmap.
    /// Green = majority present, Red = majority absent, Grey = no data.
    /// Cell size is fixed 32×32 with 4px gaps so 30 cells fit cleanly.
    /// </summary>
    private void RenderHeatmap()
    {
        HeatmapPanel.Children.Clear();

        var to   = DateTime.Today;
        var from = to.AddDays(-29);
        var map  = AttendanceRepository.FetchHeatmapData(from, to);

        for (var d = from; d <= to; d = d.AddDays(1))
        {
            var hasDayData = map.TryGetValue(d, out var counts);

            // Determine cell colour from presence ratio.
            Brush fill;
            Brush border;
            if (!hasDayData || (counts.Present == 0 && counts.Absent == 0))
            {
                fill   = new SolidColorBrush(Color.FromRgb(0x25, 0x25, 0x35));
                border = Brushes.Transparent;
            }
            else if (counts.Present >= counts.Absent)
            {
                fill   = new SolidColorBrush(Color.FromArgb(0x20, 0x10, 0xB9, 0x81));
                border = new SolidColorBrush(Color.FromRgb(0x10, 0xB9, 0x81));
            }
            else
            {
                fill   = new SolidColorBrush(Color.FromArgb(0x20, 0xEF, 0x44, 0x44));
                border = new SolidColorBrush(Color.FromRgb(0xEF, 0x44, 0x44));
            }

            var cell = new Border
            {
                Width           = 32,
                Height          = 32,
                CornerRadius    = new CornerRadius(4),
                Background      = fill,
                BorderBrush     = border,
                BorderThickness = new Thickness(1),
                Margin          = new Thickness(3),
                ToolTip         = hasDayData
                    ? $"{d:dd MMM}  ✓ {counts.Present}  ✗ {counts.Absent}"
                    : $"{d:dd MMM}  No data",
                Child = new TextBlock
                {
                    Text                = d.Day.ToString(),
                    FontFamily          = new FontFamily("Segoe UI"),
                    FontSize            = 10,
                    Foreground          = new SolidColorBrush(Color.FromRgb(0x7B, 0x7B, 0x9A)),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment   = VerticalAlignment.Center,
                }
            };
            HeatmapPanel.Children.Add(cell);
        }
    }

    private void LoadDetailGrid(int? studentId)
    {
        var from = DateTime.Today.AddDays(-29);
        attendanceGrid.ItemsSource =
            AttendanceRepository.FetchByRange(from, DateTime.Today, studentId);
    }

    // ── Events ─────────────────────────────────────────────────────────────────

    private void AttStudentFilter_SelectionChanged(object s, SelectionChangedEventArgs e)
    {
        var id = AttStudentFilter.SelectedValue as int?;
        LoadDetailGrid(id);
    }

    private void RefreshBtn_Click(object s, RoutedEventArgs e) => RefreshAll();

    // ── Mark Attendance ────────────────────────────────────────────────────────

    private void MarkTodayBtn_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("MarkTodayBtn Clicked!");
        MarkStatusCombo.SelectedIndex = 0;
        markOverlay.Visibility = Visibility.Visible;
    }

    private void MarkSaveBtn_Click(object sender, RoutedEventArgs e)
    {
        if (MarkStudentCombo.SelectedValue is not int sid)
        {
            MessageBox.Show("Please select a student.", "Validation",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        int? courseId = MarkCourseCombo.SelectedValue as int?;
        var  status   = MarkStatusCombo.SelectedItem as string ?? "Present";

        AttendanceRepository.MarkAttendance(sid, courseId, DateTime.Today, status);
        markOverlay.Visibility = Visibility.Collapsed;
        RefreshAll();
    }

    private void MarkCancelBtn_Click(object sender, RoutedEventArgs e) =>
        markOverlay.Visibility = Visibility.Collapsed;
}
