using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace BluePointLilac.Methods
{
    public static class SingleInstance
    {
        [DllImport("user32.dll")]
        private static extern bool ShowWindowAsync(IntPtr hWnd, int cmdShow);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        /// <summary>判断单实例程序是否正在运行</summary>
        /// <remarks>若正在运行激活窗口</remarks>
        public static bool IsRunning()
        {
            using(Process current = Process.GetCurrentProcess())
            {
                string currentPath = current.MainModule.FileName;
                foreach(Process process in Process.GetProcessesByName(current.ProcessName))
                {
                    using(process)
                    {
                        if(process.Id == current.Id) continue;
                        try
                        {
                            if(!string.Equals(process.MainModule.FileName, currentPath,
                                StringComparison.OrdinalIgnoreCase)) continue;
                            const int SW_RESTORE = 9;
                            ShowWindowAsync(process.MainWindowHandle, SW_RESTORE);
                            SetForegroundWindow(process.MainWindowHandle);
                            return true;
                        }
                        catch(InvalidOperationException) { }
                        catch(System.ComponentModel.Win32Exception) { }
                    }
                }
                return false;
            }
        }

        /// <summary>重启单实例程序</summary>
        /// <param name="args">重启程序时传入参数</param>
        /// <param name="updatePath">用于更新程序的新版本文件路径，为null则为普通重启</param>
        public static void Restart(string[] args = null, string updatePath = null)
        {
            string appPath = Application.ExecutablePath;
            string command = QuoteCommandLineArgument(appPath);
            if(args != null && args.Length > 0)
            {
                foreach(string arg in args)
                {
                    command += " " + QuoteCommandLineArgument(arg ?? string.Empty);
                }
            }
            string escapedAppPath = EscapeVbsString(appPath);
            string escapedUpdatePath = EscapeVbsString(updatePath);
            string backupPath = appPath + ".restart-backup-" + Guid.NewGuid().ToString("N") + ".tmp";
            string escapedBackupPath = EscapeVbsString(backupPath);
            List<string> contents = new List<string>();
            //vbs命令逐行执行不等待，故加些代码确定上一条命令执行是否完成
            contents.AddRange(new[]
            {
                "On Error Resume Next",
                "WScript.Sleep 1000",//等待程序结束
                "Dim wsh, fso, waitCount",
                "Set wsh = CreateObject(\"WScript.Shell\")",
                "Set fso = CreateObject(\"Scripting.FileSystemObject\")",
            });

            if(File.Exists(updatePath))
            {
                contents.AddRange(new[]
                {
                    $"fso.CopyFile \"{escapedAppPath}\", \"{escapedBackupPath}\", True",
                    $"fso.DeleteFile \"{escapedAppPath}\"",
                    "waitCount = 0",
                    $"Do While fso.FileExists(\"{escapedAppPath}\") And waitCount < 300",
                        "WScript.Sleep 100",
                        "waitCount = waitCount + 1",
                    "Loop",
                    $"If fso.FileExists(\"{escapedAppPath}\") Then",
                    $"wsh.Run \"{EscapeVbsString(command)}\"",
                    $"If fso.FileExists(\"{escapedBackupPath}\") Then fso.DeleteFile \"{escapedBackupPath}\", True",
                    "fso.DeleteFile(WScript.ScriptFullName)",
                    "WScript.Quit",
                    "End If",
                    $"If fso.FileExists(\"{escapedUpdatePath}\") Then fso.MoveFile \"{escapedUpdatePath}\", \"{escapedAppPath}\"",
                    $"If Not fso.FileExists(\"{escapedAppPath}\") Then fso.CopyFile \"{escapedBackupPath}\", \"{escapedAppPath}\", True",
                    $"If fso.FileExists(\"{escapedAppPath}\") Then fso.DeleteFile \"{escapedBackupPath}\", True",
                    "waitCount = 0",
                    $"Do While fso.FileExists(\"{escapedUpdatePath}\") And waitCount < 300",
                        "WScript.Sleep 100",
                        "waitCount = waitCount + 1",
                    $"Loop",
                });
            }
            contents.AddRange(new[]
            {
                $"wsh.Run \"{EscapeVbsString(command)}\"",
                "fso.DeleteFile(WScript.ScriptFullName)",//vbs自删命令
                "Set wsh = Nothing",
                "Set fso = Nothing",
            });

            string vbsPath = Path.GetTempPath() + Guid.NewGuid() + ".vbs";
            File.WriteAllLines(vbsPath, contents.ToArray(), Encoding.Unicode);
            Application.Exit();
            using(Process process = new Process())
            {
                process.StartInfo.FileName = "wscript.exe";
                process.StartInfo.Arguments = vbsPath;
                process.Start();
            }
        }

        private static string EscapeVbsString(string value)
        {
            return (value ?? string.Empty).Replace("\"", "\"\"");
        }

        private static string QuoteCommandLineArgument(string value)
        {
            if(string.IsNullOrEmpty(value)) return "\"\"";
            if(value.IndexOfAny(new[] { ' ', '\t', '\"' }) < 0) return value;
            return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }
    }
}
