using System;
using System.IO;
using System.Runtime.InteropServices;
using Application = Eto.Forms.Application;

namespace devtime
{
    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            try
            {
                // 1. Initialize SQLite Database
                InitializeDatabase();
                Console.WriteLine("SQLite3 database 'data.db' initialized successfully.");

                // 2. Detect platform and initialize Eto Application
                Application app;
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                {
                    Console.WriteLine("Running on Windows. Initializing WinForms platform...");
                    app = new Application(Eto.Platforms.WinForms);
                }
                else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                {
                    Console.WriteLine("Running on macOS. Initializing Mac64 platform...");
                    app = new Application(Eto.Platforms.Mac64);
                }
                else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                {
                    Console.WriteLine("Running on Linux. Initializing Gtk platform...");
                    app = new Application(Eto.Platforms.Gtk);
                }
                else
                {
                    Console.WriteLine("Running on Unknown OS. Initializing default platform...");
                    app = new Application();
                }

                // 3. Run the main form
                app.Run(new MainForm());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error starting application: {ex}");
            }
        }

        private static void InitializeDatabase()
        {
            string dbPath;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string appDir = Path.Combine(appData, "devtime");
                Directory.CreateDirectory(appDir);
                dbPath = Path.Combine(appDir, "data.db");
            }
            else
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                dbPath = Path.Combine(baseDir, "data.db");
            }

            using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={dbPath}"))
            {
                connection.Open();
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = "CREATE TABLE IF NOT EXISTS logs (id INTEGER PRIMARY KEY AUTOINCREMENT, message TEXT, timestamp DATETIME DEFAULT CURRENT_TIMESTAMP);";
                    command.ExecuteNonQuery();

                    command.CommandText = "INSERT INTO logs (message) VALUES ('Application started');";
                    command.ExecuteNonQuery();
                }
            }
        }
    }
}
