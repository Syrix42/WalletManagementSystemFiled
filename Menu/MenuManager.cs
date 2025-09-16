namespace WalletApp.Menu;
using WalletApp.Models;
using WalletApp.Data;
using WalletApp.Security;
using Microsoft.EntityFrameworkCore;
using WalletApp.Events;

class MenuManager
{
    private SecurityServices _security;
    private UserDataAcess _userDataAccess;

    public MenuManager(SecurityServices security, UserDataAcess User)
    {
        _security = security;
        _userDataAccess = User;
    }

    public void ShowMainMenu()
    {
        bool Exiting = false;

        while (true)
        {
            Console.WriteLine("1[Register]\n2[Login]\n3[Exit]");
            string i = Console.ReadLine();

            switch (i)
            {
                case "1":
                    ShowRegisteration().GetAwaiter().GetResult();
                    break;
                case "2":
                    _security.CheckAndApplyLockout().GetAwaiter().GetResult();
                    ShowLogInPanel().GetAwaiter().GetResult();
                    break;
                case "3":
                    Console.WriteLine("Exiting");
                    Exiting = true;
                    break;
                default:
                    Console.WriteLine("Invalid");
                    break;
            }

            if (Exiting)
                break;
        }
    }

    public async Task WalletMenu(int id)
    {
        bool Exiting = false;

        while (true)
        {
            Console.WriteLine($"1[Account Balance]\n2[Withdraw]\n3[Transaction History]\n4[Change Password]\n5[Logout]");
            string i = Console.ReadLine();
            switch (i)
            {
                case "1":
                    await AccountInfo(id);
                    break;
                case "2":
                    await WithdrawFlow(id);
                    break;
                case "3":
                    await TransactionInfo(id);
                    break;
                case "4":
                    await ChangingPassword(id);
                    break;
                case "5":
                    Exiting = true;
                    break;
                default:
                    Console.WriteLine("Invalid");
                    break;
            }
            if (Exiting)
            {
                break;
            }
        }
    }

    private async Task ShowRegisteration()
    {
        Console.Write("1[Name]: ");
        string FullName = Console.ReadLine();
        Console.Write("2[Email Adress]: ");
        string EmailAdress = Console.ReadLine();
        Console.Write("3[Password]: ");
        string Password = Console.ReadLine();

        try
        {
            var _result = _security.HashPasswordForRegistration(Password);
            await _userDataAccess.AddUser(FullName, EmailAdress.Trim(), _result);

            Console.WriteLine("Registration successful.");
        }
        catch (InvalidOperationException)
        {
            Console.WriteLine("A user with this email already exists");
        }
        catch (DbUpdateException ex)
        {
            Console.WriteLine("A database error occurred: " + ex.Message);
        }
        finally
        {
            Console.WriteLine("Returning to the Main Menu");
        }
    }


    private async Task ShowLogInPanel()
    {
        Console.Write("[Email Adress]: ");
        string Email = Console.ReadLine();
        int id = await _userDataAccess.FindUserIdByEmail(Email);

        if (id == -1)
        {
            Console.WriteLine("Could not find such an email");
            return;
        }

        Console.Write("[Password]: ");
        string Password = Console.ReadLine();
        string UserSalt = await _userDataAccess.GetSaltDataByIdAsync(id);
        PasswordData Data = _security.HashPasswordForLogin(Password, UserSalt);

        bool FirstDoor = await _userDataAccess.AuthenticateUserAsync(id, Data.Hash);

        if (FirstDoor)
        {
            try
            {
                Console.WriteLine("2FA code has been sent to your email adress insert it you have 90 seconds  ");
                Console.Write("Insert the Code :");


                _security.EmailPreparationandsending(Email);
                string code = await PerformTwoFactorAsync();
                bool TwoFaResult = _security.Verify2FACode(Email, code);


                if (TwoFaResult)
                {
                    Console.WriteLine("Authentication successful");
                    _security.RestLockout();
                    await WalletMenu(id);
                }
                else
                {
                    Console.WriteLine("Invalid Code");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"{ex.Message}");
            }



        }
        else
        {
            Console.WriteLine("Invalid Password");
            Console.WriteLine("Forgotten password ?[1 if yes]");
            string choice = Console.ReadLine();
            if (choice == "1")
            {
                try
                {
                    Console.WriteLine("2FA code has been sent to your email adress insert it you have 90 seconds  ");
                    Console.Write("Insert the Code : ");
                    _security.EmailPreparationandsending(Email);
                    string code = await PerformTwoFactorAsync();

                    await ResetPasswordFlowAsync(id, Email, code);
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.Message);
                }



            }
        }
    }



    private async Task<string> PerformTwoFactorAsync()
    {
        var inputtask = Task.Run(() => Console.ReadLine());
        var complieted = await Task.WhenAny(inputtask, Task.Delay(90000));
        if (complieted == inputtask)
        {
            string userInput = inputtask.Result;
            return userInput;

        }
        else throw new Exception("you Ran out of time ");

    }

    private async Task ResetPasswordFlowAsync(int id, string email, string code)
    {



        if (_security.Verify2FACode(email, code))
        {
            Console.WriteLine("Insert your new Password:");
            Console.Write("Password: ");
            string newPassword = Console.ReadLine();

            PasswordData newData = _security.HashPasswordForRegistration(newPassword);
            await _userDataAccess.UpdateHashPassAsync(id, newData.Hash, newData.Salt);

            _security.RestLockout();
            Console.WriteLine("Password updated successfully.");
        }
        else
        {
            Console.WriteLine("2FA verification failed or timed out. Password not updated.");
        }
    }

    private async Task WithdrawFlow(int id)
    {
        (string wallet, decimal amount) = WithdrawInfo();
        if (wallet != null)
        {
            string from = await _userDataAccess.GetWalletId(id);
            TransactionEventArgs info = new TransactionEventArgs(
                Guid.NewGuid()
                , from
                , wallet
                , amount
                , DateTime.UtcNow
                );
            using TransactionManager manager = new TransactionManager();
            using TransactionHandlers handler = new TransactionHandlers(manager);
            try
            {
                await manager.OnTransactionAsync(info);
                Console.WriteLine("Transaction completed successfully!");

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Transaction failed: {ex.Message}");
            }



        }

    }

    private (string Wallet, decimal Amount) WithdrawInfo()
    {
        Console.Write("Please insert the Wallet id you want to Transfer Found to :");
        string Wallet = Console.ReadLine();
        Console.Write("Amount :");
        decimal amount = decimal.Parse(Console.ReadLine());
        return (Wallet, amount);
    }


    private async Task AccountInfo(int id)
    {
        var info = await _userDataAccess.UserInfo(id);
        Console.WriteLine($"Name : {info.Name}\nWalletId :{info.WalletId}\nBalance : {info.Balance.ToString("C")}");

    }

    private async Task TransactionInfo(int id)
    {
        var info = await _userDataAccess.TransactionHistory(id);
        foreach (var record in info)
        {
            string sourceToShow;
            if (record.From.Length >= 4)
            {
                string first4 = record.From.Substring(0, 4);
                string masked = new string('*', 16 - 4); // fill rest with stars
                sourceToShow = first4 + masked;
            }
            else
            {
                // If it's shorter than 4, just mask the rest up to 16
                string masked = new string('*', 16 - record.From.Length);
                sourceToShow = record.From + masked;
            }
            Console.WriteLine(
        $"TransactionId : {record.TransactionId}\n" +
        $"From          : {sourceToShow}\n" +
        $"To            : {record.To}\n" +
        $"Amount        : {record.Amount:C}\n" +
        $"Status        : {record.status}\n" +
        $"Date          : {record.Date}\n"
    );
        }
    }
    private async Task ChangingPassword(int id)
    {
        string Email = await _userDataAccess.GetEmailByIdAsync(id);
        try
        {
            Console.WriteLine("2FA code has been sent to your email adress insert it you have 90 seconds  ");
            Console.Write("Insert the Code : ");
            string code = await PerformTwoFactorAsync();

            await ResetPasswordFlowAsync(id, Email, code);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
    }
}