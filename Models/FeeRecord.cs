namespace StudentPro.Management.Models;

public sealed class FeeRecord
{
    public int      FeeId       { get; set; }
    public int      StudentId   { get; set; }
    public string   StudentName { get; set; } = string.Empty;
    public string   Description { get; set; } = string.Empty;
    public decimal  AmountDue   { get; set; }
    public decimal  AmountPaid  { get; set; }
    public decimal  Balance     => AmountDue - AmountPaid;
    public DateTime DueDate     { get; set; }
    public DateTime? PaidDate   { get; set; }
    public string   Status      { get; set; } = "Pending";

    public string BalanceDisplay => $"₹ {Balance:N0}";
    public string AmountDueDisplay => $"₹ {AmountDue:N0}";
    public string AmountPaidDisplay => $"₹ {AmountPaid:N0}";
}
