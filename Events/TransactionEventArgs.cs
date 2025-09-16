namespace WalletApp.Events;




public sealed class TransactionEventArgs : EventArgs
{
    public Guid TransactionId { get; }
    public string FromWalletId { get; }
    public string ToWalletId { get; }
    public decimal Amount { get; }
    public DateTime timeStamp { get; }
    public string? MetaData { get; }


    public TransactionEventArgs(Guid txId, string from, string to, decimal amount, DateTime timestamp, string? metadata = null)
    {
        TransactionId = txId;
        FromWalletId = from;
        ToWalletId = to;
        Amount = amount;
        timeStamp = timestamp;
        MetaData = metadata;
    }

}
