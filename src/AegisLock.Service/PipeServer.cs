using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using AegisLock.Core;

namespace AegisLock.Service;

public sealed class PipeServer
{
    private readonly LockWorker _worker;

    public PipeServer(LockWorker worker)
    {
        _worker = worker;
    }

    public async Task RunAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            NamedPipeServerStream? server = null;
            try
            {
                var ps = new PipeSecurity();
                ps.AddAccessRule(new PipeAccessRule(
                    new SecurityIdentifier(WellKnownSidType.NetworkSid, null),
                    PipeAccessRights.FullControl, AccessControlType.Deny));
                ps.AddAccessRule(new PipeAccessRule(
                    new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                    PipeAccessRights.FullControl, AccessControlType.Allow));
                ps.AddAccessRule(new PipeAccessRule(
                    new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
                    PipeAccessRights.FullControl, AccessControlType.Allow));
                ps.AddAccessRule(new PipeAccessRule(
                    new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null),
                    PipeAccessRights.ReadWrite, AccessControlType.Allow));

                server = NamedPipeServerStreamAcl.Create(
                    IpcClient.PipeName,
                    PipeDirection.InOut,
                    NamedPipeServerStream.MaxAllowedServerInstances,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous,
                    4096,
                    4096,
                    ps);

                await server.WaitForConnectionAsync(ct);
                _ = HandleClientAsync(server, ct);
                server = null; // Ownership transferred to handler
            }
            catch (OperationCanceledException)
            {
                server?.Dispose();
                break;
            }
            catch
            {
                server?.Dispose();
                await Task.Delay(300, ct);
            }
        }
    }

    private async Task HandleClientAsync(NamedPipeServerStream pipe, CancellationToken ct)
    {
        using (pipe)
        {
            try
            {
                using var reader = new StreamReader(pipe, Encoding.UTF8, false, leaveOpen: true);
                var line = await reader.ReadLineAsync(ct);
                if (string.IsNullOrWhiteSpace(line) || line.Length > 262_144) return;

                var req = JsonSerializer.Deserialize<IpcRequest>(line, ConfigStore.CompactJsonOpts);
                bool isPrivilegedCaller = false;
                if (req is not null)
                {
                    // Authenticate caller identity at the OS kernel level (cannot be spoofed via JSON payload)
                    try
                    {
                        pipe.RunAsClient(() =>
                        {
                            using var id = WindowsIdentity.GetCurrent();
                            var principal = new WindowsPrincipal(id);
                            isPrivilegedCaller = id.IsSystem || principal.IsInRole(WindowsBuiltInRole.Administrator);
                        });
                    }
                    catch
                    {
                        isPrivilegedCaller = false;
                    }
                }

                var resp = req is null
                    ? new IpcResponse { Ok = false, Message = "Malformed IPC request." }
                    : _worker.HandleCommand(req, isPrivilegedCaller);

                var outBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(resp, ConfigStore.CompactJsonOpts) + "\n");
                await pipe.WriteAsync(outBytes, ct);
                await pipe.FlushAsync(ct);
            }
            catch { }
        }
    }
}
