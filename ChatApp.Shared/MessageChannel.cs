using System.Net;
using System.Net.Sockets;
using System.Text;

namespace ChatApp.Shared;

/// <summary>
/// TcpClient uzerinde satir tabanli mesaj alip gonderme islemleri bu sinifta toplandi.
/// Istemci ve sunucu tarafinda ortak olarak kullanilir.
/// </summary>
public sealed class MessageChannel : IDisposable
{
    private readonly TcpClient _client;
    private readonly StreamReader _reader;
    private readonly StreamWriter _writer;

    /// <summary>
    /// Ayni anda birden fazla yazma isleminin cakismasi semafor ile engellendi.
    /// </summary>
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    private bool _disposed;

    public EndPoint? RemoteEndPoint { get; }

    public MessageChannel(TcpClient client)
    {
        _client = client;
        RemoteEndPoint = client.Client.RemoteEndPoint;

        NetworkStream stream = client.GetStream();
        var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        _reader = new StreamReader(stream, encoding);
        _writer = new StreamWriter(stream, encoding) { AutoFlush = true, NewLine = "\n" };
    }

    public bool IsConnected => !_disposed && _client.Connected;

    /// <summary>
    /// Mesaj JSON satiri olarak karsi tarafa gonderildi.
    /// </summary>
    public async Task SendAsync(ChatMessage message)
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(MessageChannel));
        }

        await _writeLock.WaitAsync();
        try
        {
            await _writer.WriteLineAsync(message.Serialize());
        }
        finally
        {
            _writeLock.Release();
        }
    }

    /// <summary>
    /// Karsi taraftan bir sonraki mesaj okundu; baglanti kapandiysa null donduruldu.
    /// </summary>
    public async Task<ChatMessage?> ReceiveAsync(CancellationToken token = default)
    {
        while (!_disposed)
        {
            string? line = await _reader.ReadLineAsync(token);
            if (line == null)
            {
                return null;
            }

            // Bos veya bozuk satirlar atlandi.
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            ChatMessage? message = ChatMessage.Deserialize(line);
            if (message != null)
            {
                return message;
            }
        }

        return null;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        try
        {
            _client.Close();
        }
        catch (SocketException)
        {
            // Kapatma sirasindaki soket hatalari gormezden gelindi.
        }

        _reader.Dispose();
        _writeLock.Dispose();
    }
}
