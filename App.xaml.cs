using StudentPro.Management.Database;

namespace StudentPro.Management;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(System.Windows.StartupEventArgs e)
    {
        base.OnStartup(e);
        // Database bootstrap happens before any window is shown.
        DatabaseHelper.EnsureDatabase();
    }
}
