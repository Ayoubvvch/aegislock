using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using AegisLock.Core;

namespace AegisLock.Guard;

internal sealed class WindowEnforcer
{
    private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
    private const uint PROCESS_TERMINATE = 0x0001;
    private const uint WM_CLOSE = 0x0010;
    private const int SW_MINIMIZE = 6;

    private delegate bool EnumWindowsProc(nint hwnd, nint lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, nint lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(nint hwnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassNameW(nint hwnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint hwnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    private static extern bool PostMessageW(nint hwnd, uint msg, nint wParam, nint lParam);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(nint hwnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint hwnd, out RECT lpRect);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(nint hObject);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool QueryFullProcessImageNameW(nint hProcess, uint dwFlags, StringBuilder lpExeName, ref uint lpdwSize);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool TerminateProcess(nint hProcess, uint uExitCode);

    private readonly int _myPid = Environment.ProcessId;
    private readonly int _mySession = Process.GetCurrentProcess().SessionId;
    private readonly string _installRoot;
    private readonly Dictionary<uint, long> _closeAttempts = new();

    public WindowEnforcer()
    {
        var guardDir = AppContext.BaseDirectory.TrimEnd('\\');
        _installRoot = Directory.GetParent(guardDir)?.FullName ?? guardDir;
    }

    public int ScanOnce(AegisConfig cfg)
    {
        int blocked = 0;
        long now = Environment.TickCount64;

        EnumWindows((hwnd, _) =>
        {
            try
            {
                if (!IsWindowVisible(hwnd)) return true;

                var clsBuf = new StringBuilder(128);
                GetClassNameW(hwnd, clsBuf, clsBuf.Capacity);
                if (ProcessFilter.AllowedShellWindowClasses.Contains(clsBuf.ToString()))
                    return true;

                if (GetWindowRect(hwnd, out var rect))
                {
                    if ((rect.Right - rect.Left) < 80 || (rect.Bottom - rect.Top) < 60)
                        return true;
                }

                GetWindowThreadProcessId(hwnd, out uint pid);
                if (pid <= 4 || pid == _myPid) return true;

                using var proc = Process.GetProcessById((int)pid);
                if (proc.SessionId != _mySession) return true;

                string? path = TryGetProcessPath(pid);
                if (ProcessFilter.IsAllowedExecutablePath(path, cfg, _installRoot))
                    return true;

                string baseName = string.IsNullOrEmpty(path) ? proc.ProcessName : Path.GetFileName(path);
                ShowWindow(hwnd, SW_MINIMIZE);
                PostMessageW(hwnd, WM_CLOSE, 0, 0);

                if (ProcessFilter.IsHardBlockedProcessName(baseName, cfg))
                {
                    TryTerminatePid(pid);
                    ReportBlocked(baseName);
                    blocked++;
                }
                else
                {
                    if (!_closeAttempts.TryGetValue(pid, out long firstTick))
                    {
                        _closeAttempts[pid] = now;
                        ReportBlocked(baseName);
                        blocked++;
                    }
                    else if (now - firstTick > 1000)
                    {
                        TryTerminatePid(pid);
                        _closeAttempts.Remove(pid);
                    }
                }
            }
            catch { }
            return true;
        }, 0);

        if (_closeAttempts.Count > 120)
        {
            var stale = _closeAttempts.Where(kv => now - kv.Value > 10_000).Select(kv => kv.Key).ToList();
            foreach (var k in stale) _closeAttempts.Remove(k);
        }

        return blocked;
    }

    private static string? TryGetProcessPath(uint pid)
    {
        nint h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (h == 0) return null;
        try
        {
            var sb = new StringBuilder(1024);
            uint len = (uint)sb.Capacity;
            return QueryFullProcessImageNameW(h, 0, sb, ref len) ? sb.ToString() : null;
        }
        finally
        {
            CloseHandle(h);
        }
    }

    private static void TryTerminatePid(uint pid)
    {
        nint h = OpenProcess(PROCESS_TERMINATE, false, pid);
        if (h == 0) return;
        try { TerminateProcess(h, 1); }
        finally { CloseHandle(h); }
    }

    private static void ReportBlocked(string app)
    {
        _ = Task.Run(() => IpcClient.Send("report_blocked", new { app }, 800));
    }
}
