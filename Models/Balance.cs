namespace WalletApp.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
public class Balance
{
    public int Id { get; set; }

    public string WalletId { get; set; }

    public decimal balance { get; set; }

    public DateTime LastUpdated { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; }

}