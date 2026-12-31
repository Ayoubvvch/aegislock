using System.IO.Pipes;
using System.Text;
using System.Text.Json;

namespace AegisLock.Core;

public static class IpcClient
{
    public const string PipeName = "AegisLock.IPC.v1";

    public static async Task<IpcResponse?> SendAsync(string command, object? payload = null, int timeoutMs = 2500)
    {
        try
        {
            using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
            await pipe.ConnectAsync(timeoutMs);

            var req = new IpcRequest
            {
                Command = command,
                JsonPayload = payload is null ? "{}" : JsonSerializer.Serialize(payload, ConfigStore.CompactJsonOpts)
            };
            var line = JsonSerializer.Serialize(req, ConfigStore.CompactJsonOpts) + "\n";
            var bytes = Encoding.UTF8.GetBytes(line);
            await pipe.WriteAsync(bytes);
            await pipe.FlushAsync();

            using var reader = new StreamReader(pipe, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
            var respLine = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(respLine)) return null;
            return JsonSerializer.Deserialize<IpcResponse>(respLine, ConfigStore.CompactJsonOpts);
        }
        catch
        {
            return null;
        }
    }

    public static IpcResponse? Send(string command, object? payload = null, int timeoutMs = 2000)
        => SendAsync(command, payload, timeoutMs).GetAwaiter().GetResult();
}
