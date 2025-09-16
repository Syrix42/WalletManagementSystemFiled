namespace WalletApp.Security;
using WalletApp.Models;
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
public class SecurityServices : ISecurityServices, IDisposable
{

    private int _counter;
    private ConcurrentDictionary<string, StringBuilder> _twoFaCodes;
    private bool _disposed = false;


    public SecurityServices()
    {

        _twoFaCodes = new ConcurrentDictionary<string, StringBuilder>();
    }

    public PasswordData HashPasswordForRegistration(string password)
    {
        string salt = GenerateSalt();
        return ComputeHash(password, salt);
    }

    public PasswordData HashPasswordForLogin(string Password, string existingsalt)
    {
        return ComputeHash(Password, existingsalt);
    }

    private PasswordData ComputeHash(string password, string salt)
    {
        string PasswordWithSalt = password + salt;
        using (SHA256 sha256 = SHA256.Create())
        {
            byte[] hashbytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(PasswordWithSalt));
            string hash = Convert.ToBase64String(hashbytes);
            return new PasswordData(hash, salt);
        }
    }

    private string GenerateSalt(int length = 16)
    {
        byte[] bytesalt = new byte[length];
        RandomNumberGenerator.Fill(bytesalt);
        return Convert.ToBase64String(bytesalt);
    }



    private async void SendEmailAsync(MailMessage msg)
    {
        bool result = false;
        StringBuilder excetionHappend = new StringBuilder();
        try
        {
            var smtpClient = new SmtpClient("live.smtp.mailtrap.io")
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
            string messege = $"[LOG Type : Emailing] ,[Time : {DateTime.Now} ] , [Destination : {msg.To}] , [Result : {result}] ,[Exception : {excetionHappend}]";
            lock (Program.TraceLock)
            {
                Trace.WriteLine(messege);
            }
        }
    }

    public void EmailPreparationandsending(string Email)
    {
        StringBuilder TwoFaCode = new StringBuilder();
        for (int i = 0; i < 6; i++)
            TwoFaCode.Append(RandomNumberGenerator.GetInt32(0, 10));

        _twoFaCodes[Email] = TwoFaCode;
        MailMessage mailMessage = new MailMessage();
        mailMessage.From = new MailAddress("hello@demomailtrap.co");
        mailMessage.To.Add(Email.Trim());
        mailMessage.Subject = "2FA Registration Code";
        mailMessage.Body = $"Here is your login code: {TwoFaCode}";
        SendEmailAsync(mailMessage);

    }
    public bool Verify2FACode(string Email, string Code)
    {

        if (_twoFaCodes.TryGetValue(Email, out StringBuilder expectedCode))
        {
            bool result = Code == expectedCode.ToString();

            _twoFaCodes.TryRemove(Email, out _);

            return result;
        }
        return false;
    }

    public async Task CheckAndApplyLockout()
    {
        _counter += 1;
        if (_counter >= 5)
        {
            Console.WriteLine("App is locked, wait for 90 seconds ");
            await Task.Delay(90000);
            _counter = 0;
        }
    }

    public void RestLockout() => _counter = 0;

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

        _disposed = true;



    }
    ~SecurityServices()
    {
        Dispose(false);
    }
}
