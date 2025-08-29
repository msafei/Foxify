using System;
using System.Windows.Forms;

namespace Foxify
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            // MUST be set before any controls are created
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

            // Global handlers (UI & background threads)
            Application.ThreadException += (s, e) =>
            {
                try
                {
                    MessageBox.Show(e.Exception.ToString(), "Foxify Error (UI thread)",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch { }
            };

            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                if (ex != null)
                {
                    try
                    {
                        MessageBox.Show(ex.ToString(), "Foxify Error (Background thread)",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    catch { }
                }
            };

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Foxify.Forms.MainForm());
        }
    }
}
