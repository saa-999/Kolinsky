using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;
using Kolinsky.Core;

namespace Kolinsky.Services;

/// <summary>
/// Serves Kolinsky.Mcp.exe over a named pipe. Only processes of the current Windows user can
/// open the pipe, and nothing listens on the network. Requests are handled one at a time per
/// connection by the handler the window passes in.
/// </summary>
public sealed class McpHost : IDisposable
{
    public delegate Task<PipeMessage> GenerateHandler(ImageRequest request, string client, CancellationToken ct);

    private const int MaxClients = 4;
    private const int MaxClientNameLength = 60;

    private readonly GenerateHandler _generate;
    private readonly CancellationTokenSource _stop = new();
    private readonly List<Connection> _connections = new();
    private readonly object _gate = new();
    private NamedPipeServerStream? _listening; // the instance waiting for the next client

    public McpHost(GenerateHandler generate) => _generate = generate;

    public static string PipeName { get; } = McpPipe.PipeName(WindowsIdentity.GetCurrent().User!.Value);

    /// <summary>False when another Kolinsky window already serves the pipe.</summary>
    public bool IsServing { get; private set; }

    public void Start()
    {
        if (!TryCreate(first: true, out var pipe)) return;
        lock (_gate) _listening = pipe;
        IsServing = true;
        _ = Task.Run(() => AcceptLoopAsync(pipe!, _stop.Token));
    }

    private static bool TryCreate(bool first, out NamedPipeServerStream? pipe)
    {
        var options = PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly;
        if (first) options |= PipeOptions.FirstPipeInstance;
        try
        {
            pipe = new NamedPipeServerStream(PipeName, PipeDirection.InOut, MaxClients, PipeTransmissionMode.Byte, options);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            pipe = null;
            return false;
        }
    }

    private async Task AcceptLoopAsync(NamedPipeServerStream pipe, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await pipe.WaitForConnectionAsync(ct);
            }
            catch (Exception ex) when (ex is OperationCanceledException or IOException or ObjectDisposedException)
            {
                await pipe.DisposeAsync();
                if (ct.IsCancellationRequested) return;
                if (!await NextAsync()) return;
                continue;
            }

            var connection = new Connection(pipe, ClientProcessId(pipe));
            lock (_gate) _connections.Add(connection);
            _ = Task.Run(() => ServeAsync(connection, ct));

            if (!await NextAsync()) return;
        }

        // All instances can be busy for a moment; wait and try again.
        async Task<bool> NextAsync()
        {
            while (!ct.IsCancellationRequested)
            {
                if (TryCreate(first: false, out var next))
                {
                    pipe = next!;
                    lock (_gate)
                    {
                        _listening = pipe;
                        // Dispose may have run while the new instance was being made.
                        if (ct.IsCancellationRequested) { pipe.Dispose(); return false; }
                    }
                    return true;
                }
                try { await Task.Delay(500, ct); } catch (OperationCanceledException) { return false; }
            }
            return false;
        }
    }

    private async Task ServeAsync(Connection connection, CancellationToken ct)
    {
        var client = "an AI app";
        try
        {
            while (true)
            {
                var message = await McpPipe.ReadAsync(connection.Pipe, ct);
                if (message == null) break;

                switch (message.Type)
                {
                    case McpPipe.Hello when !string.IsNullOrWhiteSpace(message.Client):
                        client = message.Client.Trim();
                        if (client.Length > MaxClientNameLength) client = client[..MaxClientNameLength];
                        break;

                    case McpPipe.Generate when message.Request != null:
                        PipeMessage reply;
                        try
                        {
                            reply = await _generate(message.Request, client, ct);
                        }
                        catch (Exception ex) when (ex is not OutOfMemoryException)
                        {
                            reply = new PipeMessage { Type = McpPipe.Error, Error = ex.Message };
                        }
                        reply.Id = message.Id;
                        await connection.SendAsync(reply, ct);
                        break;

                    // Unknown types are ignored, so an older app still works with a newer MCP server.
                }
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or OperationCanceledException or ObjectDisposedException)
        {
            // The client went away or sent something we don't understand; drop the connection.
        }
        finally
        {
            lock (_gate) _connections.Remove(connection);
            connection.Dispose();
        }
    }

    /// <summary>
    /// Asks every connected Kolinsky.Mcp.exe to exit so the updater can replace its file,
    /// then waits up to <paramref name="wait"/> for them to close.
    /// </summary>
    public async Task ShutdownClientsAsync(TimeSpan wait)
    {
        Connection[] list;
        lock (_gate) list = _connections.ToArray();

        var exits = new List<Task>();
        foreach (var c in list)
        {
            try { await c.SendAsync(new PipeMessage { Type = McpPipe.Shutdown }, CancellationToken.None); }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException) { }

            if (c.ProcessId is not { } pid) continue;
            try { exits.Add(Process.GetProcessById(pid).WaitForExitAsync()); }
            catch (ArgumentException) { } // already gone
        }

        if (exits.Count > 0) await Task.WhenAny(Task.WhenAll(exits), Task.Delay(wait));
    }

    public void Dispose()
    {
        _stop.Cancel();
        Connection[] list;
        NamedPipeServerStream? listening;
        lock (_gate)
        {
            list = _connections.ToArray();
            listening = _listening;
            _listening = null;
        }
        // Close the waiting instance now, not when the accept loop gets round to it, so turning the
        // setting off and on again right away doesn't find the pipe name still taken.
        listening?.Dispose();
        foreach (var c in list) c.Dispose();
        IsServing = false;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe, out uint processId);

    private static int? ClientProcessId(NamedPipeServerStream pipe) =>
        GetNamedPipeClientProcessId(pipe.SafePipeHandle, out var pid) ? (int)pid : null;

    private sealed class Connection(NamedPipeServerStream pipe, int? processId) : IDisposable
    {
        private readonly SemaphoreSlim _write = new(1, 1);

        public NamedPipeServerStream Pipe { get; } = pipe;
        public int? ProcessId { get; } = processId;

        public async Task SendAsync(PipeMessage message, CancellationToken ct)
        {
            await _write.WaitAsync(ct);
            try { await McpPipe.WriteAsync(Pipe, message, ct); }
            finally { _write.Release(); }
        }

        public void Dispose() => Pipe.Dispose();
    }
}
