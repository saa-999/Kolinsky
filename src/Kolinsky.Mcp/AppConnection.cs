using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Pipes;
using System.Security.Principal;
using Kolinsky.Core;
using Microsoft.Extensions.Hosting;

namespace Kolinsky.Mcp;

/// <summary>A problem the user can fix. Its message goes back to the MCP client as is.</summary>
public sealed class KolinskyUnavailableException(string message) : Exception(message);

/// <summary>
/// The pipe to the running Kolinsky app. Opened on the first image request; starts the app
/// when it isn't running. If the app closes, the next request opens it again.
/// </summary>
public sealed class AppConnection(IHostApplicationLifetime lifetime) : IAsyncDisposable
{
    private static readonly TimeSpan LaunchTimeout = TimeSpan.FromSeconds(20);

    private readonly SemaphoreSlim _connectLock = new(1, 1);
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly ConcurrentDictionary<int, TaskCompletionSource<PipeMessage>> _pending = new();
    private NamedPipeClientStream? _pipe;
    private int _nextId;

    private static string PipeName => McpPipe.PipeName(WindowsIdentity.GetCurrent().User!.Value);

    /// <summary>Sends one request and waits for the app's answer.</summary>
    public async Task<PipeMessage> SendAsync(PipeMessage request, string clientName, TimeSpan timeout, CancellationToken ct)
    {
        var pipe = await EnsureConnectedAsync(clientName, ct);
        request.Id = Interlocked.Increment(ref _nextId);
        var answer = new TaskCompletionSource<PipeMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending[request.Id] = answer;
        try
        {
            await WriteAsync(pipe, request, ct);
            using var wait = CancellationTokenSource.CreateLinkedTokenSource(ct);
            wait.CancelAfter(timeout);
            try
            {
                return await answer.Task.WaitAsync(wait.Token);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                throw new KolinskyUnavailableException(
                    "Kolinsky didn't answer in time. Open the Kolinsky window to see what it's doing, then try again.");
            }
        }
        catch (IOException)
        {
            Reset(pipe);
            throw new KolinskyUnavailableException("The connection to Kolinsky was lost. Try again.");
        }
        finally
        {
            _pending.TryRemove(request.Id, out _);
        }
    }

    private async Task<NamedPipeClientStream> EnsureConnectedAsync(string clientName, CancellationToken ct)
    {
        var current = _pipe;
        if (current is { IsConnected: true }) return current;

        await _connectLock.WaitAsync(ct);
        try
        {
            if (_pipe is { IsConnected: true }) return _pipe;

            var pipe = await TryConnectAsync(TimeSpan.FromMilliseconds(300), ct);
            if (pipe == null)
            {
                if (!AppIsRunning()) LaunchApp();
                pipe = await WaitForAppAsync(ct);
            }

            try
            {
                await WriteAsync(pipe, new PipeMessage { Type = McpPipe.Hello, Client = clientName }, ct);
            }
            catch (IOException)
            {
                await pipe.DisposeAsync();
                throw new KolinskyUnavailableException("Kolinsky closed the connection right away. Try again.");
            }
            _pipe = pipe;
            _ = Task.Run(() => ReadLoopAsync(pipe));
            return pipe;
        }
        finally
        {
            _connectLock.Release();
        }
    }

    private static async Task<NamedPipeClientStream> WaitForAppAsync(CancellationToken ct)
    {
        var deadline = DateTime.UtcNow + LaunchTimeout;
        while (DateTime.UtcNow < deadline)
        {
            var pipe = await TryConnectAsync(TimeSpan.FromSeconds(1), ct);
            if (pipe != null) return pipe;
        }
        throw new KolinskyUnavailableException(
            "Kolinsky didn't respond. Open Kolinsky, click the gear button at the top right, and check that " +
            "\"Let AI apps use Kolinsky\" is on.");
    }

    private static async Task<NamedPipeClientStream?> TryConnectAsync(TimeSpan timeout, CancellationToken ct)
    {
        // CurrentUserOnly also checks that the pipe belongs to this Windows user.
        var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        try
        {
            await pipe.ConnectAsync((int)timeout.TotalMilliseconds, ct);
            return pipe;
        }
        catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException)
        {
            await pipe.DisposeAsync();
            return null;
        }
    }

    private static bool AppIsRunning()
    {
        if (!Mutex.TryOpenExisting(AppPaths.AppMutexName, out var mutex)) return false;
        mutex.Dispose();
        return true;
    }

    private static void LaunchApp()
    {
        var exe = Path.Combine(AppContext.BaseDirectory, "Kolinsky.exe");
        if (!File.Exists(exe))
            throw new KolinskyUnavailableException(
                $"Kolinsky.exe wasn't found next to {McpSetup.ExeName}. Unzip the full Kolinsky release into one folder.");

        // Shell execute, so the app doesn't inherit this process's stdio pipes.
        Process.Start(new ProcessStartInfo(exe, AppPaths.FromMcpSwitch)
        {
            UseShellExecute = true,
            WorkingDirectory = AppContext.BaseDirectory,
        });
    }

    private async Task WriteAsync(Stream pipe, PipeMessage message, CancellationToken ct)
    {
        await _writeLock.WaitAsync(ct);
        try { await McpPipe.WriteAsync(pipe, message, ct); }
        finally { _writeLock.Release(); }
    }

    private async Task ReadLoopAsync(NamedPipeClientStream pipe)
    {
        try
        {
            while (true)
            {
                var message = await McpPipe.ReadAsync(pipe);
                if (message == null) break;

                if (message.Type == McpPipe.Shutdown)
                {
                    // The app is about to install an update and needs this exe unlocked.
                    lifetime.StopApplication();
                    break;
                }
                if (_pending.TryRemove(message.Id, out var waiter))
                    waiter.TrySetResult(message);
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or ObjectDisposedException) { }

        Reset(pipe);
    }

    /// <summary>Drops a closed pipe and fails every request that was waiting on it.</summary>
    private void Reset(NamedPipeClientStream pipe)
    {
        pipe.Dispose();
        var previous = Interlocked.CompareExchange(ref _pipe, null, pipe);
        if (previous != pipe && previous != null) return; // a newer connection is already in use
        foreach (var id in _pending.Keys)
            if (_pending.TryRemove(id, out var waiter))
                waiter.TrySetException(new IOException("Kolinsky closed the connection."));
    }

    public async ValueTask DisposeAsync()
    {
        if (_pipe != null) await _pipe.DisposeAsync();
    }
}
