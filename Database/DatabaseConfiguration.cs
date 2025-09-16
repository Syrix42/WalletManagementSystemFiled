using Microsoft.EntityFrameworkCore;
using WalletApp.Models;
using Pomelo.EntityFrameworkCore.MySql;





namespace WalletApp.Database;

public class AppDbContext : DbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<Transaction> Transactions { get; set; }

    public DbSet<Balance> Balance { get; set; }


    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        string connectionString = "server=localhost;database=wallet_db;user=root;password=12345678;";
        var serverVersion = new MySqlServerVersion(new Version(8, 0, 41));
        optionsBuilder.UseMySql(connectionString, serverVersion);
    }

}
