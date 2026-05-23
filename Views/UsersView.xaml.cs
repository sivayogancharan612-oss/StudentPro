using System.Windows;
using System.Windows.Controls;
using StudentPro.Management.Models;
using StudentPro.Management.Utility;

namespace StudentPro.Management.Views;

public partial class UsersView : UserControl
{
    private List<SystemUser> userCache       = [];
    private int              resetTargetId   = 0;

    private static readonly string[] roleOptions = ["Admin", "Staff"];

    public UsersView()
    {
        InitializeComponent();
        ViewHelper.SetComboStrings(NewRoleCombo, roleOptions, "Staff");
        this.Loaded += (s, e) => RefreshAll();
    }

    public void RefreshAll()
    {
        userCache = UserRepository.FetchAll();
        systemUserGrid.ItemsSource = userCache;
    }

    // ── Add User ───────────────────────────────────────────────────────────────

    private void AddUserBtn_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("AddUserBtn Clicked!");
        NewUsername.Clear(); NewPassword.Clear();
        NewRoleCombo.SelectedIndex   = 1;
        UserFormError.Visibility     = Visibility.Collapsed;
        addUserOverlay.Visibility    = Visibility.Visible;
    }

    private void AddUserSave_Click(object sender, RoutedEventArgs e)
    {
        var u = NewUsername.Text.Trim();
        var p = NewPassword.Password;
        var r = NewRoleCombo.SelectedItem as string ?? "Staff";

        if (string.IsNullOrWhiteSpace(u) || string.IsNullOrWhiteSpace(p))
        { ShowUserError("Username and password are required."); return; }
        if (p.Length < 6)
        { ShowUserError("Password must be at least 6 characters."); return; }

        try
        {
            UserRepository.Insert(u, p, r);
            addUserOverlay.Visibility = Visibility.Collapsed;
            RefreshAll();
        }
        catch (Exception ex)
        {
            ShowUserError(ex.Message.Contains("duplicate", StringComparison.OrdinalIgnoreCase)
                ? "Username already exists." : ex.Message);
        }
    }

    private void AddUserCancel_Click(object sender, RoutedEventArgs e) =>
        addUserOverlay.Visibility = Visibility.Collapsed;

    // ── Reset Password ─────────────────────────────────────────────────────────

    private void ResetPasswordRow_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("ResetPasswordRow Clicked!");
        if (sender is not Button { Tag: int id }) return;
        if (id == Database.Session.CurrentUserId)
        {
            MessageBox.Show("Use your profile settings to change your own password.",
                "Restricted", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        resetTargetId = id;
        ResetPasswordInput.Clear();
        ResetError.Visibility = Visibility.Collapsed;
        resetPasswordOverlay.Visibility = Visibility.Visible;
    }

    private void ResetApply_Click(object sender, RoutedEventArgs e)
    {
        if (ResetPasswordInput.Password.Length < 6)
        {
            ResetError.Text       = "Minimum 6 characters required.";
            ResetError.Visibility = Visibility.Visible;
            return;
        }
        UserRepository.ResetPassword(resetTargetId, ResetPasswordInput.Password);
        resetPasswordOverlay.Visibility = Visibility.Collapsed;
        MessageBox.Show("Password reset successfully.", "Done",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ResetCancel_Click(object sender, RoutedEventArgs e) =>
        resetPasswordOverlay.Visibility = Visibility.Collapsed;

    // ── Toggle Active ──────────────────────────────────────────────────────────

    private void ToggleActiveRow_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("ToggleActiveRow Clicked!");
        if (sender is not Button { Tag: int id }) return;
        if (id == Database.Session.CurrentUserId)
        {
            MessageBox.Show("You cannot deactivate your own account.", "Restricted",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var target = userCache.FirstOrDefault(u => u.UserId == id);
        if (target is null) return;
        UserRepository.SetActiveState(id, !target.IsActive, target.Username);
        RefreshAll();
    }

    // ── Delete ─────────────────────────────────────────────────────────────────

    private void DeleteUserRow_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("DeleteUserRow Clicked!");
        if (sender is not Button { Tag: int id }) return;
        if (id == Database.Session.CurrentUserId)
        {
            MessageBox.Show("Cannot delete the active session account.", "Restricted",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var target = userCache.FirstOrDefault(u => u.UserId == id);
        if (target is null) return;

        if (MessageBox.Show($"Permanently delete '{target.Username}'?",
            "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

        UserRepository.Delete(id, target.Username);
        RefreshAll();
    }

    private void ShowUserError(string msg)
    {
        UserFormError.Text       = msg;
        UserFormError.Visibility = Visibility.Visible;
    }
}
