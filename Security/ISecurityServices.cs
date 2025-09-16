namespace WalletApp.Security;
using WalletApp.Models;
interface ISecurityServices
{
    PasswordData HashPasswordForRegistration(string Password);
    PasswordData HashPasswordForLogin(string Password, string existingsalt);

    Task CheckAndApplyLockout();
    void RestLockout();

    public bool Verify2FACode(string Email, string Code);
    public void EmailPreparationandsending(string Email);
}