using System;
using System.IO;
using System.Windows.Forms;
using _4RTools.Model;
using _4RTools.Forms;


namespace FourRTools.Migrated
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => Log(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Log(e.ExceptionObject as Exception);

            try
            {
                // 1) carrega o supported_servers.json ao lado do .exe
                var path = Path.Combine(AppContext.BaseDirectory, "supported_servers.json");
                ClientListSingleton.InitializeFromFile(path);

                // (opcional) se quiser reaproveitar seu updater depois:
                // new ClientUpdaterForm().Show();  // ele também adiciona na lista
                // return;

                ApplicationConfiguration.Initialize();
                Application.Run(new Container());
            }
            catch (Exception ex)
            {
                Log(ex);
            }
        }

        static void Log(Exception ex)
        {
            if (ex == null) return;
            try
            {
                File.AppendAllText("4rtools.log",
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}\r\n");
            }
            catch { /* evita crash do logger */ }
        }
    }
}
