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
                // Load configuration
                Config.Load();

                // Initialize SQLite Database
                DB.Initialize();
                Console.WriteLine("SQLite3 database initialized successfully.");

                // Detect platform and initialize Eto Application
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

                // Run the main form
                app.Run(new MainForm());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error starting application: {ex}");
            }
            finally
            {
                // Ensure connection is closed on exit
                DB.Close();
            }
        }
    }
}
