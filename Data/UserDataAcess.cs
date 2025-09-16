namespace WalletApp.Data;
using WalletApp.Models;
using WalletApp.Database;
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
using WalletApp.Menu;
using WalletApp.Security;
using WalletApp.Data;


public class UserDataAcess : IUserDataAceess, IDisposable
{
    private AppDbContext _dbcontext;
    private bool _disposed = false;


    public UserDataAcess() => _dbcontext = new AppDbContext();

    public async Task AddUser(string UserName, string EmailAdress, PasswordData Encryption)
    {
        if (await CheckEmail(EmailAdress))
            throw new InvalidOperationException("A user with this email already exists");
        string walletid = await WalletIdGenerator();
        var NewUser = new User
        {
            Name = UserName,
            Email = EmailAdress,
            PassHash = Encryption.Hash,
            Date = DateTime.Today,
            Salt = Encryption.Salt,
            WalletId = walletid
        };

        var newBalance = new Balance
        {
            WalletId = walletid,
            balance = 20,
            LastUpdated = DateTime.UtcNow
        };
        using var transaction = await _dbcontext.Database.BeginTransactionAsync();

        try
        {
            _dbcontext.Users.Add(NewUser);
            _dbcontext.Balance.Add(newBalance);

            await _dbcontext.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private async Task<bool> CheckEmail(string EmailAdress)
        => await _dbcontext.Users.AnyAsync(u => u.Email == EmailAdress);

    public async Task<bool> AuthenticateUserAsync(int Id, string passwordhash)
    {
        if (Id == -1) return false;
        string UserPassHash = await GetPasswordDataByIdAsync(Id);
        return passwordhash == UserPassHash;
    }

    public async Task<int> FindUserIdByEmail(string email)
    {
        int? Id = await (from n in _dbcontext.Users
                         where n.Email == email
                         select (int?)n.Id).FirstOrDefaultAsync();
        return Id ?? -1;
    }

    public async Task<string> GetPasswordDataByIdAsync(int id)
        => await (from n in _dbcontext.Users
                  where n.Id == id
                  select n.PassHash).FirstOrDefaultAsync();

    public async Task<string> GetSaltDataByIdAsync(int id)
        => await (from n in _dbcontext.Users
                  where n.Id == id
                  select n.Salt).FirstOrDefaultAsync();

    public async Task<bool> UpdateHashPassAsync(int id, string Hash, string Salt)
    {
        var user = await _dbcontext.Users.FindAsync(id);
        if (user == null) return false;

        user.PassHash = Hash;
        user.Salt = Salt;
        await _dbcontext.SaveChangesAsync();
        return true;
    }


    private async Task<string> WalletIdGenerator()
    {
        var RandomId = new Random();
        while (true)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < 16; i++)
                sb.Append(RandomId.Next(0, 10));

            bool Isthere = await _dbcontext.Users.AnyAsync(u => u.WalletId == sb.ToString());
            if (!Isthere)
                return sb.ToString();
        }
    }
    public async Task<string> GetWalletId(int id)
    {
        var Walletid = await (from n in _dbcontext.Users
                              where n.Id == id
                              select n.WalletId).FirstOrDefaultAsync();
        return Walletid;
    }
    public async Task<WalletInfo> UserInfo(int id)
    {
        var result = await (
            from n in _dbcontext.Users
            where n.Id == id
            join b in _dbcontext.Balance on n.WalletId equals b.WalletId
            select new WalletInfo(n.Name, b.WalletId, b.balance)).FirstOrDefaultAsync();

        return result;

    }

    public async Task<List<TransactionRecord>> TransactionHistory(int id)
    {
        var Walletid = await (from n in _dbcontext.Users
                              where n.Id == id
                              select n.WalletId).SingleOrDefaultAsync();
        var records = await (
    from n in _dbcontext.Transactions
    where n.SourceAccount == Walletid
    select new TransactionRecord(
        n.TransactionId,
        n.SourceAccount,
        n.DestinationAccount,
        n.Amount,
        n.Status,
        n.Timestamp
    )
).ToListAsync();
        return records;
    }

    public async Task<string> GetEmailByIdAsync(int id)
    {
        var Email = await (from n in _dbcontext.Users
                           where n.Id == id
                           select n.Email).FirstOrDefaultAsync();
        return Email;
    }




    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed) return;

        if (disposing)
        {

        }
        _dbcontext.Dispose();
        _disposed = true;



    }
    ~UserDataAcess()
    {
        Dispose(false);
    }

}