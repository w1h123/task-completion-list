using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("划掉 · 任务清单")]
[assembly: AssemblyDescription("一个把任务一件件划掉的极简桌面清单")]
[assembly: AssemblyProduct("划掉")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace HuaDiao
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindowAsync(IntPtr hWnd, int nCmdShow);

        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, @"Local\HuaDiao.TaskList.SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    ActivateExistingWindow();
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += OnThreadException;

                try
                {
                    Application.Run(new MainForm());
                }
                catch (Exception ex)
                {
                    ReportCrash(ex);
                }
                finally
                {
                    GC.KeepAlive(mutex);
                }
            }
        }

        private static void ActivateExistingWindow()
        {
            try
            {
                Process current = Process.GetCurrentProcess();
                Process[] all = Process.GetProcessesByName(current.ProcessName);
                foreach (Process p in all)
                {
                    if (p.Id == current.Id) continue;
                    IntPtr hwnd = p.MainWindowHandle;
                    if (hwnd == IntPtr.Zero) continue;
                    ShowWindowAsync(hwnd, 9); // SW_RESTORE
                    SetForegroundWindow(hwnd);
                    break;
                }
            }
            catch
            {
            }
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            ReportCrash(e.Exception);
        }

        private static void ReportCrash(Exception ex)
        {
            try
            {
                TaskStore store = new TaskStore(null);
                store.AppendError("Unhandled: " + ex);
            }
            catch
            {
            }
            try
            {
                MessageBox.Show(
                    "「划掉」遇到了一点问题，即将关闭。\n\n" + ex.Message,
                    "划掉",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            catch
            {
            }
        }
    }
}