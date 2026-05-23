using System.Windows;
using System.Windows.Controls;
using StudentPro.Management.Models;
using StudentPro.Management.Utility;

namespace StudentPro.Management.Views;

public partial class FinanceView : UserControl
{
    private List<FeeRecord> feeCache   = [];
    private int             payFeeId   = 0;

    private static readonly string[] statusFilters = ["All", "Pending", "Partial", "Paid"];

    public FinanceView()
    {
        InitializeComponent();
        ViewHelper.SetComboStrings(FeeStatusFilter, statusFilters, "All");
        this.Loaded += (s, e) => RefreshAll();
    }

    public void RefreshAll()
    {
        LoadSummary();
        LoadFees(GetStatusFilter());
        FeeStudentCombo.ItemsSource = StudentRepository.FetchAll();
    }

    private void LoadSummary()
    {
        var (due, paid, pending) = FeeRepository.FetchSummary();
        SumDue.Text     = $"₹ {due:N0}";
        SumPaid.Text    = $"₹ {paid:N0}";
        SumPending.Text = $"₹ {pending:N0}";
    }

    private void LoadFees(string? filter)
    {
        feeCache             = FeeRepository.FetchAll(filter == "All" ? null : filter);
        feesGrid.ItemsSource = feeCache;
    }

    private string GetStatusFilter() => FeeStatusFilter.SelectedItem as string ?? "All";

    private void FeeStatusFilter_SelectionChanged(object s, SelectionChangedEventArgs e) =>
        LoadFees(GetStatusFilter());

    private void RefreshBtn_Click(object s, RoutedEventArgs e) => RefreshAll();


    private void AddFeeBtn_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("AddFeeBtn Clicked!");
        FeeDescInput.Clear();
        FeeAmountInput.Clear();
        FeeDueDateInput.Text  = DateTime.Today.ToString("yyyy-MM-dd");
        FeeFormError.Visibility = Visibility.Collapsed;
        addFeeOverlay.Visibility = Visibility.Visible;
    }

    private void FeeSaveBtn_Click(object sender, RoutedEventArgs e)
    {
        if (FeeStudentCombo.SelectedValue is not int sid)
        { ShowFeeError("Select a student."); return; }
        if (string.IsNullOrWhiteSpace(FeeDescInput.Text))
        { ShowFeeError("Description is required."); return; }
        if (!decimal.TryParse(FeeAmountInput.Text, out var amount) || amount <= 0)
        { ShowFeeError("Enter a valid amount."); return; }
        if (!DateTime.TryParse(FeeDueDateInput.Text, out var dueDate))
        { ShowFeeError("Invalid due date."); return; }

        FeeRepository.Insert(new FeeRecord
        {
            StudentId   = sid,
            Description = FeeDescInput.Text.Trim(),
            AmountDue   = amount,
            AmountPaid  = 0,
            DueDate     = dueDate,
            Status      = "Pending",
        });
        addFeeOverlay.Visibility = Visibility.Collapsed;
        RefreshAll();
    }

    private void FeeCancelBtn_Click(object sender, RoutedEventArgs e) =>
        addFeeOverlay.Visibility = Visibility.Collapsed;


    private void PayFeeRow_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("PayFeeRow Clicked!");
        if (sender is not Button { Tag: int id }) return;
        payFeeId = id;
        PaymentAmountInput.Clear();
        paymentOverlay.Visibility = Visibility.Visible;
    }

    private void PaymentApplyBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!decimal.TryParse(PaymentAmountInput.Text, out var amt) || amt <= 0)
        {
            MessageBox.Show("Enter a valid payment amount.", "Validation",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        FeeRepository.RecordPayment(payFeeId, amt);
        paymentOverlay.Visibility = Visibility.Collapsed;
        RefreshAll();
    }

    private void PaymentCancelBtn_Click(object sender, RoutedEventArgs e) =>
        paymentOverlay.Visibility = Visibility.Collapsed;


    private void DeleteFeeRow_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("DeleteFeeRow Clicked!");
        if (sender is not Button { Tag: int id }) return;
        var target = feeCache.FirstOrDefault(f => f.FeeId == id);
        if (target is null) return;

        if (MessageBox.Show($"Delete fee record '{target.Description}'?",
            "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

        FeeRepository.Delete(id, target.Description);
        RefreshAll();
    }

    private void ShowFeeError(string msg)
    {
        FeeFormError.Text       = msg;
        FeeFormError.Visibility = Visibility.Visible;
    }
}
