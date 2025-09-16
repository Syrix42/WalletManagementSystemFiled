namespace WalletApp.Events;
using WalletApp.Database;
using WalletApp.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

public class TransactionHandlers : IDisposable
{
    AppDbContext _dbcontext;

    public TransactionHandlers(TransactionManager manager)
    {

        _dbcontext = new AppDbContext();

        manager.CriticalTransaction += CheckBalance;
        manager.CriticalTransaction += RecordReserver;
        manager.CriticalTransaction += VerificationProcess;
        manager.CriticalTransaction += TransferFundsAsync;

    }

    private async Task CheckBalance(object sender, TransactionEventArgs e)
    {
        var balance = await (from n in _dbcontext.Balance
                             where e.FromWalletId == n.WalletId
                             select n.balance).FirstOrDefaultAsync();
        if (balance < e.Amount)
        {
            throw new InvalidOperationException(
                $"Insufficient funds in wallet {e.FromWalletId}. Balance: {balance}, Required: {e.Amount}");
        }

    }

    private async Task RecordReserver(object sender, TransactionEventArgs e)
    {
        var Transaction = new Transaction()
        {
            TransactionId = e.TransactionId,
            SourceAccount = e.FromWalletId,
            DestinationAccount = e.ToWalletId,
            Amount = e.Amount,
            Status = TransactionStatus.Pending,
            Timestamp = DateTime.UtcNow,
        };
        _dbcontext.Transactions.Add(Transaction);
        await _dbcontext.SaveChangesAsync();
    }
    private (string, MailMessage) CodeGeneration(string Email)
    {

        StringBuilder TwoFaCode = new StringBuilder();
        for (int i = 0; i < 6; i++)
            TwoFaCode.Append(RandomNumberGenerator.GetInt32(0, 10));


        MailMessage mailMessage = new MailMessage();

        mailMessage.From = new MailAddress("hello@demomailtrap.co");
        mailMessage.To.Add(Email.Trim());
        mailMessage.Subject = "2FA Registration Code";
        mailMessage.Body = $"Here is your login code: {TwoFaCode}";
        return (TwoFaCode.ToString(), mailMessage);



    }
    private async Task SendEmailAsync(MailMessage msg)
    {
        bool result = false;
        StringBuilder excetionHappend = new StringBuilder();
        try
        {
            using var smtpClient = new SmtpClient("live.smtp.mailtrap.io", 587)
            {
                Port = 587,
                Credentials = new NetworkCredential("api", "a554208fb34450bc317e04146b362d03"),
                EnableSsl = true
            };
            await smtpClient.SendMailAsync(msg);
            result = true;
        }
        catch (Exception ex)
        {
            result = false;
            excetionHappend.Append(ex.Message);
        }
        finally
        {
            string messege = $"[LOG Type : Emailing] ,[Time : {DateTime.UtcNow} ] , [Destination : {msg.To}] , [Result : {result}] ,[Exception : {excetionHappend}]";
            lock (Program.TraceLock)
            {
                Trace.WriteLine(messege);

            }
            try { msg.Dispose(); } catch { }
        }
    }
    private bool Verify2FACode(string userCode, string orgCode)
    {
        if (userCode == orgCode) return true;
        else return false;

    }
    private string ConsoleIntractions()
    {
        Console.Write("Insert the  2fa Code :");
        string code = Console.ReadLine();
        return code;
    }
    private async Task VerificationProcess(object sender, TransactionEventArgs e)
    {

        var email = await _dbcontext.Users
            .Where(u => u.WalletId == e.FromWalletId)
            .Select(u => u.Email)
            .FirstOrDefaultAsync();

        if (string.IsNullOrEmpty(email))
            throw new InvalidOperationException("User email not found.");


        (string code, MailMessage mailMessage) = CodeGeneration(email);


        _ = SendEmailAsync(mailMessage);


        string userCode = ConsoleIntractions();


        bool success = Verify2FACode(userCode, code);
        if (!success)
        {
            await MarkTransactionFailedAsync(e.TransactionId, "2FA verification failed.");
            throw new UnauthorizedAccessException("2FA verification failed.");
        }
    }
    private async Task TransferFundsAsync(object sender, TransactionEventArgs e)
    {
        const int maxAttempts = 3;
        int attempt = 0;
        int backoffBaseMs = 150;

        while (++attempt <= maxAttempts)
        {

            using var ctx = new AppDbContext();


            using var dbTx = await ctx.Database.BeginTransactionAsync();

            try
            {
                // load by WalletId (not FindAsync)
                var fromAcc = await ctx.Balance
                    .Where(b => b.WalletId == e.FromWalletId)
                    .SingleOrDefaultAsync();

                var toAcc = await ctx.Balance
                    .Where(b => b.WalletId == e.ToWalletId)
                    .SingleOrDefaultAsync();

                if (fromAcc == null)
                    throw new InvalidOperationException($"Source wallet not found: {e.FromWalletId}");
                if (toAcc == null)
                    throw new InvalidOperationException($"Destination wallet not found: {e.ToWalletId}");

                if (fromAcc.balance < e.Amount)
                {
                    await MarkTransactionFailedAsync(e.TransactionId, "Insufficient funds");
                    throw new InvalidOperationException("Insufficient funds.");
                }


                fromAcc.balance -= e.Amount;
                fromAcc.LastUpdated = DateTime.UtcNow;

                toAcc.balance += e.Amount;
                toAcc.LastUpdated = DateTime.UtcNow;


                await ctx.SaveChangesAsync();

                // commit DB transaction for this attempt
                await dbTx.CommitAsync();

                // mark success in your transactions table (use a separate context or same ctx)
                await MarkTransactionSuccessAsync(e.TransactionId);

                // success — exit
                return;
            }
            catch (DbUpdateConcurrencyException)
            {
                // concurrency conflict: rollback and retry (unless attempts exhausted)
                await dbTx.RollbackAsync();

                if (attempt == maxAttempts)
                {
                    // final failure after retries
                    await MarkTransactionFailedAsync(e.TransactionId, "Concurrency conflict - retries exhausted");
                    throw new InvalidOperationException("Transfer failed due to concurrent updates. Please retry.");
                }


                int backoff = backoffBaseMs * attempt;
                var jitter = RandomNumberGenerator.GetInt32(0, 100);
                await Task.Delay(backoff + jitter);
                // loop will retry
            }
            catch (Exception ex)
            {

                try { await dbTx.RollbackAsync(); } catch { }

                await MarkTransactionFailedAsync(e.TransactionId, ex.Message);
                throw; // preserve original exception for caller/logging
            }
        }
    }

    private async Task MarkTransactionSuccessAsync(Guid txId)
    {
        var tx = await _dbcontext.Transactions
                    .FirstOrDefaultAsync(t => t.TransactionId == txId);

        if (tx == null)
        {
            lock (Program.TraceLock)
                Trace.WriteLine($"[TX {txId}] MarkSuccess: transaction record not found.");
            return;
        }

        tx.Status = TransactionStatus.Resolved;
        tx.Timestamp = DateTime.UtcNow;

        await _dbcontext.SaveChangesAsync();

        lock (Program.TraceLock)
            Trace.WriteLine($"[TX {txId}] Marked Resolved at {DateTime.UtcNow}.");
    }

    private async Task MarkTransactionFailedAsync(Guid txId, string reason)
    {
        var tx = await _dbcontext.Transactions
                    .FirstOrDefaultAsync(t => t.TransactionId == txId);

        if (tx == null)
        {
            lock (Program.TraceLock)
                Trace.WriteLine($"[TX {txId}] MarkFailed: transaction record not found. Reason: {reason}");
            return;
        }

        tx.Status = TransactionStatus.Failed;
        tx.Timestamp = DateTime.UtcNow;

        await _dbcontext.SaveChangesAsync();

        lock (Program.TraceLock)
            Trace.WriteLine($"[TX {txId}] Marked Failed at {DateTime.UtcNow}. Reason: {reason}");
    }

    public void Dispose()
    {
        _dbcontext.Dispose();
    }
}

