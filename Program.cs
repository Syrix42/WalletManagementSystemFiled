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
 





    class Program
    {
        public static object TraceLock = new object();
        static void Main(string[] args)
        {
            TextWriterTraceListener textListener = new TextWriterTraceListener("Traces.txt");
            Trace.Listeners.Add(textListener);
            Trace.AutoFlush = true;
            UserDataAcess user = new UserDataAcess();
            SecurityServices securty = new SecurityServices();
            MenuManager menu = new MenuManager(securty , user);
            menu.ShowMainMenu();
        }
    }


