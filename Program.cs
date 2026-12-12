using System;
using System.Threading;
using System.Windows.Forms;

namespace TaskbarTimer
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool created;
            using (Mutex mutex = new Mutex(true, "Local\\TaskbarTimer.SingleInstance", out created))
            {
                if (!created)
                {
                    MessageBox.Show("TaskbarTimer 已在运行。", "TaskbarTimer",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }
    }
}
