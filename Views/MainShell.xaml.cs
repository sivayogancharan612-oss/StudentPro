using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using StudentPro.Management.Database;

namespace StudentPro.Management.Views;

public partial class MainShell : Window
{
    private UserControl? activePageControl;

    public MainShell()
    {
        InitializeComponent();
        ApplySessionContext();
        // Dashboard is the initial active page.
        activePageControl = PageDashboard;
        PageDashboard.RefreshAll();
    }

    private void ApplySessionContext()
    {
        SidebarUserLabel.Text = Session.CurrentUser;
        SidebarRoleLabel.Text = Session.CurrentRole;
        NavUsers.Visibility   = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
    }

    // ── Navigation ─────────────────────────────────────────────────────────────

    private void NavDashboard_Click(object s, RoutedEventArgs e)  => ActivatePage(PageDashboard,  NavDashboard);
    private void NavStudents_Click(object s, RoutedEventArgs e)   => ActivatePage(PageStudents,   NavStudents);
    private void NavAcademic_Click(object s, RoutedEventArgs e)   => ActivatePage(PageAcademic,   NavAcademic);
    private void NavAttendance_Click(object s, RoutedEventArgs e) => ActivatePage(PageAttendance, NavAttendance);
    private void NavFinance_Click(object s, RoutedEventArgs e)    => ActivatePage(PageFinance,    NavFinance);
    private void NavUsers_Click(object s, RoutedEventArgs e)      => ActivatePage(PageUsers,      NavUsers);
    private void NavAudit_Click(object s, RoutedEventArgs e)      => ActivatePage(PageAudit,      NavAudit);

    private void ActivatePage(UserControl targetPage, Button activeNavBtn)
    {
        if (activePageControl == targetPage) return;

        // Collapse all pages except the incoming one.
        foreach (var page in new UserControl[]
            { PageDashboard, PageStudents, PageAcademic, PageAttendance,
              PageFinance, PageUsers, PageAudit })
        {
            if (page != targetPage)
                page.Visibility = Visibility.Collapsed;
        }

        // Make the target page visible and run slide-fade animation.
        targetPage.Visibility = Visibility.Visible;
        AnimatePageEntry(targetPage);

        // Trigger data refresh on the newly-active page.
        switch (targetPage)
        {
            case DashboardView  p: p.RefreshAll();  break;
            case StudentsView   p: p.RefreshAll();  break;
            case AcademicView   p: p.RefreshAll();  break;
            case AttendanceView p: p.RefreshAll();  break;
            case FinanceView    p: p.RefreshAll();  break;
            case UsersView      p: p.RefreshAll();  break;
            case AuditView      p: p.RefreshAll();  break;
        }

        // Reset all nav buttons to inactive, then activate the pressed one.
        foreach (var btn in new[] { NavDashboard, NavStudents, NavAcademic,
            NavAttendance, NavFinance, NavUsers, NavAudit })
        {
            btn.Style = (System.Windows.Style)FindResource(
                btn == activeNavBtn ? "NavBtnActive" : "NavBtn");
        }

        activePageControl = targetPage;
    }

    /// <summary>
    /// Plays a 280ms opacity + X-axis slide on the incoming page's RenderTransform.
    /// Each page host has a TranslateTransform defined in XAML as its RenderTransform.
    /// </summary>
    private static void AnimatePageEntry(UIElement page)
    {
        var slideIn = new DoubleAnimation(24, 0, TimeSpan.FromMilliseconds(280))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(240));

        if (page.RenderTransform is System.Windows.Media.TranslateTransform tt)
            tt.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, slideIn);

        page.BeginAnimation(UIElement.OpacityProperty, fadeIn);
    }

    // ── Window Chrome ──────────────────────────────────────────────────────────

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 1) DragMove();
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void MaximizeButton_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;

    private void CloseButton_Click(object sender, RoutedEventArgs e) =>
        Application.Current.Shutdown();

    private void SignOutButton_Click(object sender, RoutedEventArgs e)
    {
        AuditEngine.Record("DELETE", "Session", $"Logout: {Session.CurrentUser}");
        Session.Invalidate();
        new LoginWindow().Show();
        Close();
    }
}
