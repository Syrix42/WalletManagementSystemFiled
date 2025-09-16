namespace WalletApp.Models;

public class Transaction
{
    public int Id { get; set; }
    public Guid TransactionId { get; set; }
    public string SourceAccount { get; set; }
    public string DestinationAccount { get; set; }
    public decimal Amount { get; set; }
    public TransactionStatus Status { get; set; }
    public DateTime Timestamp { get; set; }
}