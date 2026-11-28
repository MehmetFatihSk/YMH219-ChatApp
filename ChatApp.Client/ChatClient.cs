using System.Net.Sockets;
using ChatApp.Shared;

namespace ChatApp.Client;

/// <summary>
/// Sunucuya baglanan, mesaj gonderen ve alan istemci sinifi olusturuldu.
/// </summary>
public class ChatClient
{
    private MessageChannel? _channel;
    private CancellationTokenSource? _cts;

    public string UserName { get; private set; } = string.Empty;
    public bool IsConnected => _channel?.IsConnected == true;

    /// <summary>
    /// Sunucudan mesaj geldiginde arayuzun bilgilendirilmesi icin olay tanimlandi.
    /// </summary>
    public event EventHandler<ChatMessage>? MessageReceived;

    /// <summary>
    /// Kullanici listesi geldiginde arayuzun bilgilendirilmesi icin olay tanimlandi.
    /// </summary>
    public event EventHandler<IReadOnlyList<string>>? UserListReceived;

    /// <summary>
    /// Baglanti kapandiginda nedeni ile birlikte olay tetiklendi.
    /// </summary>
    public event EventHandler<string>? Disconnected;

    /// <summary>
    /// Sunucuya baglanildi ve kullanici adi ile katilim istegi gonderildi.
    /// </summary>
    public async Task ConnectAsync(string host, int port, string userName)
    {
        if (IsConnected)
        {
            throw new InvalidOperationException("Zaten bir sunucuya bağlı.");
        }

        var tcpClient = new TcpClient();
        using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
        {
            try
            {
                await tcpClient.ConnectAsync(host, port, timeout.Token);
            }
            catch (OperationCanceledException)
            {
                tcpClient.Dispose();
                throw new TimeoutException("Sunucuya bağlanma süresi aşıldı.");
            }
            catch
            {
                tcpClient.Dispose();
                throw;
            }
        }

        _channel = new MessageChannel(tcpClient);
        _cts = new CancellationTokenSource();
        UserName = userName;

        await _channel.SendAsync(new ChatMessage { Type = MessageType.Join, From = userName });

        // Sunucudan gelen mesajlari dinleyen dongu baslatildi.
        _ = ReceiveLoopAsync(_channel, _cts.Token);
    }

    /// <summary>
    /// Genel veya ozel mesaj sunucuya gonderildi.
    /// </summary>
    public async Task SendAsync(string text, string? privateTo = null)
    {
        if (_channel == null || !IsConnected)
        {
            throw new InvalidOperationException("Sunucuya bağlı değil.");
        }

        var message = new ChatMessage
        {
            Type = privateTo == null ? MessageType.Message : MessageType.Private,
            To = privateTo,
            Text = text
        };

        await _channel.SendAsync(message);
    }

    /// <summary>
    /// Sunucuya ayrilma bilgisi gonderildi ve baglanti kapatildi.
    /// </summary>
    public async Task DisconnectAsync()
    {
        if (_channel == null)
        {
            return;
        }

        try
        {
            await _channel.SendAsync(new ChatMessage { Type = MessageType.Leave });
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException)
        {
            // Ayrilma bildirimi gonderilemezse baglanti yine de kapatildi.
        }

        CloseConnection("Bağlantı kullanıcı tarafından kesildi.");
    }

    private async Task ReceiveLoopAsync(MessageChannel channel, CancellationToken token)
    {
        string reason = "Sunucu bağlantıyı kapattı.";

        try
        {
            while (!token.IsCancellationRequested)
            {
                ChatMessage? message = await channel.ReceiveAsync(token);
                if (message == null)
                {
                    break;
                }

                if (message.Type == MessageType.UserList)
                {
                    UserListReceived?.Invoke(this, message.Users ?? new List<string>());
                }
                else
                {
                    MessageReceived?.Invoke(this, message);
                }
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException or InvalidOperationException)
        {
            // Ag hatasi uygulama kapanmadan baglanti kopmasi olarak bildirildi.
            reason = "Sunucu ile bağlantı koptu.";
        }

        if (_channel == channel)
        {
            CloseConnection(reason);
        }
    }

    private void CloseConnection(string reason)
    {
        if (_channel == null)
        {
            return;
        }

        _cts?.Cancel();
        _channel.Dispose();
        _channel = null;
        Disconnected?.Invoke(this, reason);
    }
}
