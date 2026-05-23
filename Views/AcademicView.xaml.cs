using System.Windows;
using System.Windows.Controls;
using StudentPro.Management.Utility;

namespace StudentPro.Management.Views;

public partial class AcademicView : UserControl
{
    private static readonly string[] gradeLetters = ["A", "A-", "B+", "B", "B-", "C+", "C", "D", "F"];
    private static readonly int[]    creditOptions = [1, 2, 3, 4, 5, 6];

    public AcademicView()
    {
        InitializeComponent();
        ViewHelper.SetCombo(CourseCreditsCombo, creditOptions, 3);
        ViewHelper.SetComboStrings(GradeLetterCombo, gradeLetters, "A");
        this.Loaded += (s, e) => RefreshAll();
    }

    public void RefreshAll()
    {
        coursesGrid.ItemsSource = CourseRepository.FetchAll();
        gradesGrid.ItemsSource  = GradeRepository.FetchAll();
        RefreshStudentCourseDropdowns();
    }

    private void RefreshStudentCourseDropdowns()
    {
        GradeStudentCombo.ItemsSource = StudentRepository.FetchAll();
        GradeCourseCombo.ItemsSource  = CourseRepository.FetchAll();
    }

    // ── Add Course ─────────────────────────────────────────────────────────────

    private void AddCourseBtn_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("AddCourseBtn Clicked!");
        CourseCodeInput.Clear(); CourseNameInput.Clear();
        CourseDeptInput.Clear(); CourseSemesterInput.Clear();
        CourseCreditsCombo.SelectedIndex = 2;  // default 3 credits
        CourseError.Visibility = Visibility.Collapsed;
        courseOverlay.Visibility = Visibility.Visible;
    }

    private void CourseSaveBtn_Click(object sender, RoutedEventArgs e)
    {
        var code = CourseCodeInput.Text.Trim();
        var name = CourseNameInput.Text.Trim();
        var dept = CourseDeptInput.Text.Trim();
        var sem  = CourseSemesterInput.Text.Trim();

        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name) ||
            string.IsNullOrWhiteSpace(dept)  || string.IsNullOrWhiteSpace(sem))
        {
            ShowCourseError("All fields are required."); return;
        }

        try
        {
            CourseRepository.Insert(new Models.Course
            {
                CourseCode = code, CourseName = name,
                Department = dept, Semester   = sem,
                Credits    = CourseCreditsCombo.SelectedItem is int cr ? cr : 3,
                IsActive   = true,
            });
            courseOverlay.Visibility = Visibility.Collapsed;
            RefreshAll();
        }
        catch (Exception ex) { ShowCourseError(ex.Message); }
    }

    private void CourseCancelBtn_Click(object sender, RoutedEventArgs e) =>
        courseOverlay.Visibility = Visibility.Collapsed;

    private void DeleteCourseRow_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("DeleteCourseRow Clicked!");
        if (sender is not Button { Tag: int id }) return;
        var courses = CourseRepository.FetchAll();
        var target  = courses.FirstOrDefault(c => c.CourseId == id);
        if (target is null) return;

        if (MessageBox.Show($"Delete course '{target.CourseCode}'? All linked grades will be removed.",
            "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

        CourseRepository.Delete(id, target.CourseCode);
        RefreshAll();
    }

    // ── Record Grade ───────────────────────────────────────────────────────────

    private void RecordGradeBtn_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("RecordGradeBtn Clicked!");
        GradePointInput.Clear();
        GradeError.Visibility = Visibility.Collapsed;
        gradeOverlay.Visibility = Visibility.Visible;
    }

    private void GradeSaveBtn_Click(object sender, RoutedEventArgs e)
    {
        if (GradeStudentCombo.SelectedValue is not int studentId)
        { ShowGradeError("Select a student."); return; }
        if (GradeCourseCombo.SelectedValue is not int courseId)
        { ShowGradeError("Select a course."); return; }
        if (!decimal.TryParse(GradePointInput.Text, out var gp) || gp < 0 || gp > 4)
        { ShowGradeError("Grade point must be 0.0 – 4.0."); return; }

        var letter = GradeLetterCombo.SelectedItem as string ?? "A";
        GradeRepository.Upsert(studentId, courseId, letter, gp);
        gradeOverlay.Visibility = Visibility.Collapsed;
        RefreshAll();
    }

    private void GradeCancelBtn_Click(object sender, RoutedEventArgs e) =>
        gradeOverlay.Visibility = Visibility.Collapsed;

    private void DeleteGradeRow_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("DeleteGradeRow Clicked!");
        if (sender is not Button { Tag: int id }) return;
        if (MessageBox.Show("Remove this grade entry?", "Confirm",
            MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        GradeRepository.Delete(id);
        RefreshAll();
    }

    private void ShowCourseError(string msg) { CourseError.Text = msg; CourseError.Visibility = Visibility.Visible; }
    private void ShowGradeError(string msg)  { GradeError.Text  = msg; GradeError.Visibility  = Visibility.Visible; }
}
