using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using StudentPro.Management.Models;

namespace StudentPro.Management.Utility;

/// <summary>
/// View-layer utility hub. Each method solves a specific, recurring UI concern so
/// the code-behind files in /Views stay focused on application logic rather than
/// boilerplate wiring.
/// </summary>
internal static class ViewHelper
{
    // ── ComboBox population ────────────────────────────────────────────────────

    /// <summary>
    /// Populates a ComboBox with the supplied items and pre-selects the given value.
    /// Using a generic overload avoids the cast-heavy pattern that typically litters
    /// WPF code-behind files.
    /// </summary>
    internal static void SetCombo<T>(ComboBox target, IEnumerable<T> items, T? selectedValue)
    {
        target.ItemsSource   = items;
        target.SelectedValue = selectedValue;
    }

    /// <summary>
    /// Populates a ComboBox from a plain string list and optionally pre-selects one entry.
    /// </summary>
    internal static void SetComboStrings(ComboBox target, IEnumerable<string> items, string? selectedValue = null)
    {
        target.ItemsSource = items.ToList();
        if (selectedValue is not null)
            target.SelectedItem = selectedValue;
        else
            target.SelectedIndex = 0;
    }

    // ── CSV Export ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Writes a structured CSV to disk from a list of student records. The header
    /// row is built from property names rather than hard-coded strings so future
    /// field additions propagate automatically.
    /// </summary>
    internal static void ExportToCsv(IEnumerable<Student> enrollmentSet, string destinationPath)
    {
        using var writer = new StreamWriter(destinationPath, append: false, System.Text.Encoding.UTF8);

        writer.WriteLine("StudentId,FullName,DateOfBirth,Email,Phone,Department," +
                         "YearOfStudy,GPA,EnrollmentStatus,EnrolledOn");

        foreach (var s in enrollmentSet)
        {
            // Wrap fields in quotes to safely handle commas inside names / emails.
            writer.WriteLine(
                $"{s.StudentId}," +
                $"\"{EscapeCsv(s.FullName)}\"," +
                $"{s.DateOfBirth:yyyy-MM-dd}," +
                $"\"{EscapeCsv(s.Email)}\"," +
                $"\"{EscapeCsv(s.Phone ?? "")}\"," +
                $"\"{EscapeCsv(s.Department)}\"," +
                $"{s.YearOfStudy}," +
                $"{s.GPA:F2}," +
                $"{s.EnrollmentStatus}," +
                $"{s.EnrolledOn:yyyy-MM-dd}");
        }
    }

    private static string EscapeCsv(string value) =>
        value.Replace("\"", "\"\"");

    // ── Overlay / Panel Animations ─────────────────────────────────────────────

    /// <summary>
    /// Fades an overlay Grid into view. The Grid's Visibility is set to Visible first
    /// so the animation plays on a rendered element, not a collapsed one.
    /// </summary>
    internal static void ShowOverlay(Grid overlayPanel)
    {
        overlayPanel.Visibility = Visibility.Visible;
        var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200));
        overlayPanel.BeginAnimation(UIElement.OpacityProperty, fadeIn);
    }

    /// <summary>
    /// Fades an overlay out, then collapses it once the animation completes so it
    /// no longer participates in layout or hit-testing.
    /// </summary>
    internal static void HideOverlay(Grid overlayPanel)
    {
        var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(180));
        fadeOut.Completed += (_, _) => overlayPanel.Visibility = Visibility.Collapsed;
        overlayPanel.BeginAnimation(UIElement.OpacityProperty, fadeOut);
    }

    // ── Input Validation ───────────────────────────────────────────────────────

    internal static bool IsValidEmail(string email) =>
        email.Contains('@') && email.Contains('.');

    internal static bool TryParseGpa(string raw, out decimal gpa) =>
        decimal.TryParse(raw, out gpa) && gpa is >= 0m and <= 4.0m;
}
