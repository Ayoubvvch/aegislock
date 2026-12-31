using System.Runtime.InteropServices;

namespace AegisLock.Service;

internal static class NativeMethods
{
    public const uint TOKEN_DUPLICATE = 0x0002;
    public const uint TOKEN_QUERY = 0x0008;
    public const uint TOKEN_ASSIGN_PRIMARY = 0x0001;
    public const uint TOKEN_ADJUST_DEFAULT = 0x0080;
    public const uint TOKEN_ADJUST_SESSIONID = 0x0100;
    public const uint MAXIMUM_ALLOWED = 0x02000000;
    public const uint CREATE_UNICODE_ENVIRONMENT = 0x00000400;
    public const uint CREATE_NEW_CONSOLE = 0x00000010;
    public const uint DETACHED_PROCESS = 0x00000008;
    public const uint DACL_SECURITY_INFORMATION = 0x00000004;

    public const int SecurityIdentification = 2;
    public const int TokenPrimary = 1;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct STARTUPINFO
    {
        public int cb;
        public string? lpReserved;
        public string? lpDesktop;
        public string? lpTitle;
        public int dwX;
        public int dwY;
        public int dwXSize;
        public int dwYSize;
        public int dwXCountChars;
        public int dwYCountChars;
        public int dwFillAttribute;
        public int dwFlags;
        public short wShowWindow;
        public short cbReserved2;
        public nint lpReserved2;
        public nint hStdInput;
        public nint hStdOutput;
        public nint hStdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PROCESS_INFORMATION
    {
        public nint hProcess;
        public nint hThread;
        public uint dwProcessId;
        public uint dwThreadId;
    }

    [DllImport("kernel32.dll")]
    public static extern uint WTSGetActiveConsoleSessionId();

    [DllImport("wtsapi32.dll", SetLastError = true)]
    public static extern bool WTSQueryUserToken(uint sessionId, out nint phToken);

    [DllImport("advapi32.dll", SetLastError = true)]
    public static extern bool DuplicateTokenEx(
        nint hExistingToken,
        uint dwDesiredAccess,
        nint lpTokenAttributes,
        int impersonationLevel,
        int tokenType,
        out nint phNewToken);

    [DllImport("userenv.dll", SetLastError = true)]
    public static extern bool CreateEnvironmentBlock(out nint lpEnvironment, nint hToken, bool bInherit);

    [DllImport("userenv.dll", SetLastError = true)]
    public static extern bool DestroyEnvironmentBlock(nint lpEnvironment);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool CreateProcessAsUserW(
        nint hToken,
        string? lpApplicationName,
        string lpCommandLine,
        nint lpProcessAttributes,
        nint lpThreadAttributes,
        bool bInheritHandles,
        uint dwCreationFlags,
        nint lpEnvironment,
        string? lpCurrentDirectory,
        ref STARTUPINFO lpStartupInfo,
        out PROCESS_INFORMATION lpProcessInformation);

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool CloseHandle(nint hObject);

    [DllImport("kernel32.dll")]
    public static extern nint GetCurrentProcess();

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool ConvertStringSecurityDescriptorToSecurityDescriptorW(
        string stringSecurityDescriptor,
        uint stringSDRevision,
        out nint securityDescriptor,
        out uint securityDescriptorSize);

    [DllImport("advapi32.dll", SetLastError = true)]
    public static extern bool SetKernelObjectSecurity(
        nint handle,
        uint securityInformation,
        nint securityDescriptor);

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern nint LocalFree(nint hMem);

    public static bool LaunchInActiveUserSession(string exePath, string args, string workingDir)
    {
        nint userToken = 0;
        nint primaryToken = 0;
        nint env = 0;
        try
        {
            uint sessionId = WTSGetActiveConsoleSessionId();
            if (sessionId == 0xFFFFFFFF || sessionId == 0)
                return false;

            if (!WTSQueryUserToken(sessionId, out userToken) || userToken == 0)
                return false;

            if (!DuplicateTokenEx(userToken, MAXIMUM_ALLOWED, 0, SecurityIdentification, TokenPrimary, out primaryToken))
                return false;

            CreateEnvironmentBlock(out env, primaryToken, false);

            var si = new STARTUPINFO
            {
                cb = Marshal.SizeOf<STARTUPINFO>(),
                lpDesktop = @"winsta0\default"
            };
            string cmdLine = string.IsNullOrWhiteSpace(args) ? $"\"{exePath}\"" : $"\"{exePath}\" {args}";
            uint flags = CREATE_UNICODE_ENVIRONMENT;

            if (!CreateProcessAsUserW(primaryToken, exePath, cmdLine, 0, 0, false, flags, env, workingDir, ref si, out var pi))
                return false;

            if (pi.hThread != 0) CloseHandle(pi.hThread);
            if (pi.hProcess != 0) CloseHandle(pi.hProcess);
            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            if (env != 0) DestroyEnvironmentBlock(env);
            if (primaryToken != 0) CloseHandle(primaryToken);
            if (userToken != 0) CloseHandle(userToken);
        }
    }

    public static void ApplyProcessProtection(bool hardened)
    {
        // When locked: deny PROCESS_TERMINATE (0x0001), PROCESS_VM_WRITE (0x0020), PROCESS_SUSPEND_RESUME (0x0800) to non-SYSTEM
        string sddl = hardened
            ? "D:(D;;0x0821;;;BU)(D;;0x0821;;;BA)(A;;GA;;;SY)"
            : "D:(A;;GA;;;SY)(A;;GA;;;BA)";

        if (ConvertStringSecurityDescriptorToSecurityDescriptorW(sddl, 1, out nint sd, out _))
        {
            try
            {
                SetKernelObjectSecurity(GetCurrentProcess(), DACL_SECURITY_INFORMATION, sd);
            }
            finally
            {
                LocalFree(sd);
            }
        }
    }
}
