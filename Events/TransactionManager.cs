namespace WalletApp.Events;
using System.Diagnostics;

public delegate Task TransactionEventHandler(object sender, TransactionEventArgs e);

public class TransactionManager : IDisposable
{

    public event TransactionEventHandler? CriticalTransaction;



    public async Task OnTransactionAsync(TransactionEventArgs e)
    {
        if (CriticalTransaction != null)
        {
            foreach (var d in CriticalTransaction.GetInvocationList().Cast<TransactionEventHandler>())
            {
                try
                {
                    await d(this, e);

                }
                catch (Exception ex)
                {

                    LogCriticalFailure(e.TransactionId, d.Method.Name, ex);
                    throw;
                }

            }
        }

    }


    private void LogCriticalFailure(Guid txId, string handlerName, Exception ex)
    {
        lock (Program.TraceLock)
        {
            Trace.WriteLine($"[TX {txId}] Critical handler {handlerName} failed: {ex}");
        }

    }

    public void Dispose()
    {

    }
}