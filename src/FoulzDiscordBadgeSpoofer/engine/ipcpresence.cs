using System.IO.Pipes;
using System.Text;
using System.Text.Json;

namespace FoulzDiscordBadgeSpoofer.Engine;

public sealed class IpcPresence : IDisposable
{
    private const int Handshake = 0;
    private const int Frame = 1;
    private const int Ping = 2;
    private const int Close = 3;
    private const int Pong = 4;

    private NamedPipeClientStream? _pipe;
    private readonly object _gate = new();
    private byte[] _buffer = Array.Empty<byte>();

    public bool IsConnected => _pipe is { IsConnected: true };

    public string? LastError { get; private set; }

    public async Task<bool> ConnectAsync(string applicationId)
    {
        Dispose();
        for (var index = 0; index < 10; index++)
        {
            foreach (var candidate in new[]
                     {
                         $"discord-ipc-{index}",
                         $@"\\.\pipe\discord-ipc-{index}"
                     })
            {
                NamedPipeClientStream? pipe = null;
                try
                {
                    pipe = new NamedPipeClientStream(".", candidate, PipeDirection.InOut, PipeOptions.None);
                    await pipe.ConnectAsync(1200);
                    _pipe = pipe;
                    _buffer = Array.Empty<byte>();

                    await SendAsync(Handshake, Encoding.UTF8.GetBytes(JsonSerializer.Serialize(
                        new { v = 1, client_id = applicationId })));

                    var reply = await ReadFrameAsync(5000);
                    if (reply is null)
                    {
                        LastError = "no handshake reply";
                    }
                    else
                    {
                        using var document = JsonDocument.Parse(reply);
                        if (document.RootElement.TryGetProperty("evt", out var evt) &&
                            evt.GetString() == "READY")
                        {
                            LastError = null;
                            return true;
                        }
                        LastError = "unexpected handshake reply";
                    }
                }
                catch (Exception exception)
                {
                    LastError = exception.Message;
                }

                if (LastError is not null)
                {
                    _pipe?.Dispose();
                    _pipe = null;
                }
            }
        }

        LastError ??= "no discord ipc pipe";
        return false;
    }

    public async Task<bool> SetActivityAsync(string applicationId, string details, string? imageUrl = null)
    {
        if (_pipe is null || !_pipe.IsConnected) return false;
        try
        {
            var payload = JsonSerializer.Serialize(new
            {
                cmd = "SET_ACTIVITY",
                args = new
                {
                    application_id = applicationId,
                    type = 0,
                    pid = Environment.ProcessId,
                    flags = 0,
                    details,
                    state = string.Empty,
                    timestamps = new { start = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() },
                    assets = imageUrl is null ? null : new { large_image = imageUrl }
                },
                nonce = Guid.NewGuid().ToString("N"),
                evt = (object?)null
            });
            await SendAsync(Frame, Encoding.UTF8.GetBytes(payload));
            return true;
        }
        catch (Exception exception)
        {
            LastError = exception.Message;
            return false;
        }
    }

    private async Task SendAsync(int opcode, byte[] payload)
    {
        if (_pipe is null) return;
        var frame = new byte[8 + payload.Length];
        BitConverter.GetBytes(opcode).CopyTo(frame, 0);
        BitConverter.GetBytes(payload.Length).CopyTo(frame, 4);
        payload.CopyTo(frame, 8);
        await _pipe.WriteAsync(frame, 0, frame.Length);
        await _pipe.FlushAsync();
    }

    private async Task<byte[]?> ReadFrameAsync(int timeoutMs)
    {
        if (_pipe is null) return null;
        using var cancellation = new CancellationTokenSource(timeoutMs);
        try
        {
            while (true)
            {
                if (_buffer.Length >= 8)
                {
                    var opcode = BitConverter.ToInt32(_buffer, 0);
                    var length = BitConverter.ToInt32(_buffer, 4);
                    if (length is < 0 or > 4_000_000)
                    {
                        LastError = "bad frame length";
                        return null;
                    }
                    if (_buffer.Length >= 8 + length)
                    {
                        var body = _buffer.AsSpan(8, length).ToArray();
                        _buffer = _buffer[(8 + length)..];
                        if (opcode == Ping)
                        {
                            await SendAsync(Pong, body);
                            continue;
                        }
                        if (opcode == Close) return null;
                        if (opcode != Frame) continue;
                        return body;
                    }
                }

                var chunk = new byte[8192];
                var read = await _pipe.ReadAsync(chunk, 0, chunk.Length, cancellation.Token);
                if (read <= 0) return null;
                var merged = new byte[_buffer.Length + read];
                Buffer.BlockCopy(_buffer, 0, merged, 0, _buffer.Length);
                Buffer.BlockCopy(chunk, 0, merged, _buffer.Length, read);
                _buffer = merged;
            }
        }
        catch (OperationCanceledException)
        {
            LastError = "timeout";
            return null;
        }
        catch (Exception exception)
        {
            LastError = exception.Message;
            return null;
        }
    }

    public void Dispose()
    {
        try
        {
            if (_pipe is { IsConnected: true })
            {
                var payload = Encoding.UTF8.GetBytes("{\"code\":1000,\"message\":\"bye\"}");
                var frame = new byte[8 + payload.Length];
                BitConverter.GetBytes(Close).CopyTo(frame, 0);
                BitConverter.GetBytes(payload.Length).CopyTo(frame, 4);
                payload.CopyTo(frame, 8);
                _pipe.Write(frame, 0, frame.Length);
                _pipe.Flush();
            }
        }
        catch
        {
        }

        _pipe?.Dispose();
        _pipe = null;
        _buffer = Array.Empty<byte>();
    }
}
