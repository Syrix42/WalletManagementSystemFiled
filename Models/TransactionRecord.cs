namespace WalletApp.Models;

public record TransactionRecord(Guid TransactionId, string From, string To, decimal Amount, TransactionStatus status, DateTime Date);