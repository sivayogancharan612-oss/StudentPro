using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using StudentPro.Management.Utility;

namespace StudentPro.Management.Views;

public partial class DashboardView : UserControl
{
    public DashboardView() => InitializeComponent();

    public void RefreshAll()
    {
        LoadStats();
        LoadActivity();
        DrawGpaChart();
        SubtitleLabel.Text =
            $"Welcome back, {Database.Session.CurrentUser}  ·  {DateTime.Now:dddd, dd MMMM yyyy}";
    }

    private void LoadStats()
    {
        var (total, active, probation, _) = StudentRepository.FetchDashboardStats();
        var all = StudentRepository.FetchAll();
        var avgGpa = all.Count > 0 ? all.Average(s => s.GPA) : 0m;

        StatTotal.Text    = total.ToString();
        StatActive.Text   = active.ToString();
        StatAlerts.Text   = probation.ToString();
        StatGpa.Text      = avgGpa.ToString("F2");
    }

    private void LoadActivity() =>
        ActivityFeed.ItemsSource = AuditRepository.FetchRecent(25);

    /// <summary>
    /// Renders a Polyline GPA trend on the Canvas using the enrolled student list.
    /// Points are distributed horizontally by index and vertically by GPA (0-4 scale).
    /// A gradient fill path is drawn below the line for depth.
    /// </summary>
    private void DrawGpaChart()
    {
        GpaChartCanvas.Children.Clear();

        var students = StudentRepository.FetchAll()
            .OrderBy(s => s.EnrolledOn)
            .ToList();

        if (students.Count < 2)
        {
            ChartSubtitle.Text = "Not enough data";
            return;
        }

        // Wait for layout pass so ActualWidth/Height are populated.
        GpaChartCanvas.UpdateLayout();
        double w  = Math.Max(GpaChartCanvas.ActualWidth,  400);
        double h  = Math.Max(GpaChartCanvas.ActualHeight, 160);
        double padX = 24, padY = 16;
        double chartW = w - padX * 2;
        double chartH = h - padY * 2;

        // Draw Y-axis grid lines
        for (int g = 0; g <= 4; g++)
        {
            double y = padY + chartH * (1 - g / 4.0);
            var gridLine = new Line
            {
                X1 = padX, X2 = w - padX, Y1 = y, Y2 = y,
                Stroke = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)),
                StrokeThickness = 1
            };
            GpaChartCanvas.Children.Add(gridLine);

            var label = new TextBlock
            {
                Text       = g.ToString("F1"),
                FontFamily = new FontFamily("Segoe UI"),
                FontSize   = 9,
                Foreground = new SolidColorBrush(Color.FromRgb(0x7B, 0x7B, 0x9A)),
            };
            Canvas.SetLeft(label, 0);
            Canvas.SetTop(label, y - 7);
            GpaChartCanvas.Children.Add(label);
        }

        // Build main polyline points
        var pointCollection = new PointCollection();
        for (int i = 0; i < students.Count; i++)
        {
            double x = padX + i * (chartW / (students.Count - 1));
            double y = padY + chartH * (1 - (double)students[i].GPA / 4.0);
            pointCollection.Add(new Point(x, y));
        }

        // Gradient fill area below the line
        var fillPoints = new PointCollection(pointCollection);
        fillPoints.Add(new Point(pointCollection[^1].X, padY + chartH));
        fillPoints.Add(new Point(pointCollection[0].X,  padY + chartH));
        var fillPolygon = new Polygon
        {
            Points          = fillPoints,
            StrokeThickness = 0,
            Opacity         = 0.15,
            Fill            = new SolidColorBrush(Color.FromRgb(0x63, 0x66, 0xF1)),
        };
        GpaChartCanvas.Children.Add(fillPolygon);

        // Main trend line
        var trendLine = new Polyline
        {
            Points          = pointCollection,
            Stroke          = new SolidColorBrush(Color.FromRgb(0x63, 0x66, 0xF1)),
            StrokeThickness = 2.5,
            StrokeLineJoin  = PenLineJoin.Round,
        };
        GpaChartCanvas.Children.Add(trendLine);

        // Data-point dots
        foreach (var pt in pointCollection)
        {
            var dot = new Ellipse
            {
                Width  = 7, Height = 7,
                Fill   = new SolidColorBrush(Color.FromRgb(0x63, 0x66, 0xF1)),
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color       = Color.FromRgb(0x63, 0x66, 0xF1),
                    BlurRadius  = 8,
                    ShadowDepth = 0,
                    Opacity     = 0.8
                }
            };
            Canvas.SetLeft(dot, pt.X - 3.5);
            Canvas.SetTop(dot,  pt.Y - 3.5);
            GpaChartCanvas.Children.Add(dot);
        }

        ChartSubtitle.Text = $"{students.Count} students plotted";
    }

    private void RefreshAll_Click(object sender, RoutedEventArgs e) => RefreshAll();
}
