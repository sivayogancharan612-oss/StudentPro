using System.Windows;
using System.Windows.Input;
using StudentPro.Management.Database;
using StudentPro.Management.Utility;

namespace StudentPro.Management.Views;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        UsernameInput.Focus();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 1) DragMove();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) =>
        Application.Current.Shutdown();

    private void Input_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) AttemptAuthentication();
    }

    private void LoginButton_Click(object sender, RoutedEventArgs e) =>
        AttemptAuthentication();

    private void AttemptAuthentication()
    {
        var username = UsernameInput.Text.Trim();
        var password = PasswordInput.Password;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            ShowError("Please enter your username and password.");
            return;
        }

        LoginButton.IsEnabled = false;
        ErrorLabel.Visibility = Visibility.Collapsed;

        var resolvedUser = UserRepository.Authenticate(username, password);

        if (resolvedUser is null)
        {
            ShowError("Invalid credentials. Please try again.");
            LoginButton.IsEnabled = true;
            PasswordInput.Clear();
            return;
        }

        Session.Establish(resolvedUser.UserId, resolvedUser.Username, resolvedUser.Role);
        AuditEngine.Record("INSERT", "Session", $"Login: {resolvedUser.Username}");

        var mainShell = new MainShell();
        mainShell.Show();
        Close();
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text       = message;
        ErrorLabel.Visibility = Visibility.Visible;
    }
}
