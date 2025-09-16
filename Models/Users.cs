namespace WalletApp.Models;

public class User
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Email { get; set; }
    public string PassHash { get; set; }
    public string Salt { get; set; }
    public string WalletId { get; set; }
    public DateTime Date { get; set; }
}