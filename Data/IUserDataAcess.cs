
namespace WalletApp.Data;
using WalletApp.Models;




interface IUserDataAceess
{
    Task AddUser(string UserName, string EmailAdress, PasswordData Encryption);
    Task<bool> AuthenticateUserAsync(int Id, string passwordhash);
    Task<int> FindUserIdByEmail(string email);
    Task<string> GetPasswordDataByIdAsync(int id);
    Task<string> GetSaltDataByIdAsync(int id);
    Task<bool> UpdateHashPassAsync(int id, string Hash, string Salt);

    Task<WalletInfo> UserInfo(int id);
    Task<string> GetWalletId(int id);
    Task<List<TransactionRecord>> TransactionHistory(int id);

    Task<string> GetEmailByIdAsync(int id);
}
