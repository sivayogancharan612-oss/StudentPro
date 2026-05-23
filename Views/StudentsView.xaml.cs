using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;
using StudentPro.Management.Models;
using StudentPro.Management.Utility;
using Microsoft.Data.SqlClient;

namespace StudentPro.Management.Views;

public partial class StudentsView : UserControl
{
    private List<Student> activeEnrollmentRegistry = [];
    private int currentlyEditingStudentId = 0;

    private static readonly string[] statusOptions = ["All", "Active", "Probation", "Inactive"];
    private static readonly string[] formStatuses  = ["Active", "Probation", "Inactive"];
    private static readonly int[]    yearOptions   = [1, 2, 3, 4, 5, 6];

    public StudentsView()
    {
        InitializeComponent();
        
        // Initialize the UI dropdowns.
        ViewHelper.SetComboStrings(StatusFilterCombo, statusOptions, "All");
        ViewHelper.SetCombo(FormYear, yearOptions, 1);
        ViewHelper.SetComboStrings(FormStatus, formStatuses, "Active");
        
        this.Loaded += (s, e) => RefreshStudentRegistry();
    }

    public void RefreshStudentRegistry() => LoadRegistryData(GetSelectedStatusFilter());
    public void RefreshAll() => RefreshStudentRegistry();

    // ── Data Loading ───────────────────────────────────────────────────────────

    private async void LoadRegistryData(string? filter)
    {
        try
        {
            // Offload the DB call to keep the UI responsive, especially when fetching thousands of rows.
            var data = await System.Threading.Tasks.Task.Run(() => StudentRepository.FetchAll(filter == "All" ? null : filter));
            
            activeEnrollmentRegistry = data;
            ApplySearchFilter();
        }
        catch (SqlException sqlEx)
        {
            AppLogger.LogCritical("LoadRegistryData", sqlEx);
            MessageBox.Show("Unable to retrieve student data. Please check the database connection.", "Data Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ApplySearchFilter()
    {
        var term = SearchInput.Text.Trim();
        enrollmentRegistryGrid.ItemsSource = string.IsNullOrEmpty(term)
            ? activeEnrollmentRegistry
            : activeEnrollmentRegistry.Where(s =>
                s.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.Email.Contains(term, StringComparison.OrdinalIgnoreCase)    ||
                s.Department.Contains(term, StringComparison.OrdinalIgnoreCase))
              .ToList();
    }

    private string GetSelectedStatusFilter() => StatusFilterCombo.SelectedItem as string ?? "All";

    // ── Events ─────────────────────────────────────────────────────────────────

    private void SearchInput_TextChanged(object s, TextChangedEventArgs e) => ApplySearchFilter();
    
    private void StatusFilterCombo_SelectionChanged(object s, SelectionChangedEventArgs e)
    {
        LoadRegistryData(GetSelectedStatusFilter());
    }

    private void RefreshBtn_Click(object s, RoutedEventArgs e) => RefreshStudentRegistry();

    // ── Add / Edit Overlay ─────────────────────────────────────────────────────

    private void AddStudentBtn_Click(object sender, RoutedEventArgs e)
    {
        currentlyEditingStudentId = 0;
        FormTitle.Text            = "ADD STUDENT";
        FormSaveBtn.Content       = "SAVE STUDENT";
        
        ClearStudentForm();
        TriggerOverlayAnimation(true);
    }

    private void InitializeStudentEdit_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: int id })
        {
            var studentEntity = StudentRepository.FetchById(id);
            if (studentEntity is null) return;
            
            currentlyEditingStudentId = id;
            FormTitle.Text            = "EDIT STUDENT";
            FormSaveBtn.Content       = "UPDATE STUDENT";
            
            PopulateStudentForm(studentEntity);
            TriggerOverlayAnimation(true);
        }
    }

    private void CommitStudentChanges_Click(object sender, RoutedEventArgs e)
    {
        if (!ValidateStudentForm(out var newStudent)) 
            return;

        try
        {
            if (currentlyEditingStudentId == 0)
            {
                StudentRepository.Insert(newStudent);
            }
            else
            {
                // Fetch the previous state to maintain accurate audit diffs.
                var previousState = StudentRepository.FetchById(currentlyEditingStudentId);
                newStudent.StudentId = currentlyEditingStudentId;
                StudentRepository.Update(newStudent, previousState);
            }
            
            TriggerOverlayAnimation(false);
            RefreshStudentRegistry();
        }
        catch (SqlException ex) when (ex.Number == 2627) // Catch specific unique constraint violation
        {
            AppLogger.LogWarning($"Duplicate student entry attempted: {newStudent.Email}");
            ShowFormError("A student with this email already exists.");
        }
        catch (Exception ex)
        {
            AppLogger.LogCritical("CommitStudentChanges", ex);
            ShowFormError("An unexpected error occurred while saving.");
        }
    }

    private void CancelStudentForm_Click(object sender, RoutedEventArgs e) => TriggerOverlayAnimation(false);

    // ── Delete ─────────────────────────────────────────────────────────────────

    private void ConfirmStudentDeletion_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: int id }) return;
        
        var targetStudent = activeEnrollmentRegistry.FirstOrDefault(s => s.StudentId == id);
        if (targetStudent is null) return;

        if (MessageBox.Show($"Are you sure you want to permanently remove '{targetStudent.FullName}'?",
            "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) 
            return;

        try
        {
            StudentRepository.Delete(id, targetStudent.FullName);
            RefreshStudentRegistry();
        }
        catch (SqlException ex)
        {
            AppLogger.LogCritical("ConfirmStudentDeletion", ex);
            MessageBox.Show("Cannot delete this student because they have existing grade or fee records.", "Constraint Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ── Bulk Promote ───────────────────────────────────────────────────────────

    private void BulkPromoteBtn_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(
            "Advance all Active students below Year 6 to the next academic year?\n" +
            "This operation runs inside a transaction and rolls back on any failure.",
            "Bulk Academic Promotion", MessageBoxButton.YesNo, MessageBoxImage.Question)
            != MessageBoxResult.Yes) return;

        try
        {
            int promotedCount = StudentRepository.BulkPromote();
            MessageBox.Show($"{promotedCount} student(s) promoted successfully.",
                "Promotion Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                
            RefreshStudentRegistry();
        }
        catch (SqlException ex)
        {
            AppLogger.LogCritical("BulkPromote", ex);
            MessageBox.Show($"Database transaction rolled back. Check logs for details.", "Rollback", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ── Export ─────────────────────────────────────────────────────────────────

    private void ExportBtn_Click(object sender, RoutedEventArgs e)
    {
        var exportDialog = new SaveFileDialog
        {
            Filter   = "CSV Files|*.csv",
            FileName = $"StudentRegistry_{DateTime.Now:yyyyMMdd_HHmm}.csv"
        };
        
        if (exportDialog.ShowDialog() != true) return;
        
        try
        {
            ViewHelper.ExportToCsv(activeEnrollmentRegistry, exportDialog.FileName);
            MessageBox.Show($"Data successfully exported to:\n{exportDialog.FileName}", "Export Complete", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (System.IO.IOException ioEx)
        {
            AppLogger.LogWarning($"Export IO failure: {ioEx.Message}");
            MessageBox.Show("Failed to write the file. Make sure it is not open in another program.", "File Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (Exception ex)
        {
            AppLogger.LogCritical("ExportCSV", ex);
            MessageBox.Show("An unexpected error occurred during export.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ── Overlay Slide Animation ────────────────────────────────────────────────

    private void TriggerOverlayAnimation(bool isOpening)
    {
        if (isOpening)
        {
            studentFormOverlay.Visibility = Visibility.Visible;
            var slideIn = new DoubleAnimation(480, 0, TimeSpan.FromMilliseconds(300))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            formTranslate.BeginAnimation(TranslateTransform.XProperty, slideIn);
        }
        else
        {
            var slideOut = new DoubleAnimation(0, 480, TimeSpan.FromMilliseconds(240))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            slideOut.Completed += (_, _) => studentFormOverlay.Visibility = Visibility.Collapsed;
            formTranslate.BeginAnimation(TranslateTransform.XProperty, slideOut);
        }
    }

    // ── Form Helpers ───────────────────────────────────────────────────────────

    private void ClearStudentForm()
    {
        FormFullName.Clear(); 
        FormEmail.Clear(); 
        FormDob.Clear();
        FormPhone.Clear(); 
        FormDept.Clear(); 
        FormGpa.Clear();
        
        FormYear.SelectedIndex   = 0;
        FormStatus.SelectedIndex = 0;
        FormError.Visibility     = Visibility.Collapsed;
    }

    private void PopulateStudentForm(Student s)
    {
        FormFullName.Text       = s.FullName;
        FormEmail.Text          = s.Email;
        FormDob.Text            = s.DateOfBirth.ToString("yyyy-MM-dd");
        FormPhone.Text          = s.Phone ?? string.Empty;
        FormDept.Text           = s.Department;
        FormGpa.Text            = s.GPA.ToString("F2");
        
        FormYear.SelectedItem   = s.YearOfStudy;
        FormStatus.SelectedItem = s.EnrollmentStatus;
        FormError.Visibility    = Visibility.Collapsed;
    }

    private bool ValidateStudentForm(out Student mappedStudent)
    {
        mappedStudent = new Student();
        
        var fullName = FormFullName.Text.Trim();
        var email    = FormEmail.Text.Trim();
        var dept     = FormDept.Text.Trim();

        // Manual validation approach
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(dept))
        {
            ShowFormError("Name, Email, and Department are required fields.");
            return false;
        }
        
        if (!ViewHelper.IsValidEmail(email)) 
        { 
            ShowFormError("Please enter a valid email address."); 
            return false; 
        }
        
        if (!DateTime.TryParse(FormDob.Text, out var dobParsed)) 
        { 
            ShowFormError("Invalid date format. Expected: YYYY-MM-DD."); 
            return false; 
        }
        
        if (!ViewHelper.TryParseGpa(FormGpa.Text, out var gpaParsed) || gpaParsed < 0m || gpaParsed > 4.0m) 
        { 
            ShowFormError("GPA must be a numeric value between 0.00 and 4.00."); 
            return false; 
        }

        mappedStudent = new Student
        {
            FullName         = fullName,
            Email            = email,
            DateOfBirth      = dobParsed,
            Phone            = string.IsNullOrWhiteSpace(FormPhone.Text) ? null : FormPhone.Text.Trim(),
            Department       = dept,
            GPA              = gpaParsed,
            YearOfStudy      = FormYear.SelectedItem is int yr ? yr : 1,
            EnrollmentStatus = FormStatus.SelectedItem as string ?? "Active",
            EnrolledOn       = DateTime.Today,
        };
        
        return true;
    }

    private void ShowFormError(string message)
    {
        FormError.Text       = message;
        FormError.Visibility = Visibility.Visible;
    }
}
