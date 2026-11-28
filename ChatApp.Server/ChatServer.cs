using System.Net;
using System.Net.Sockets;
using ChatApp.Shared;

namespace ChatApp.Server;

/// <summary>
/// TcpListener ile istemci kabul eden ve mesajlari dagitan sunucu sinifi olusturuldu.
/// </summary>
public class ChatServer
{
    private readonly List<ClientSession> _sessions = new();
    private TcpListener? _listener;
    private CancellationTokenSource? _cts;

    public bool IsRunning { get; private set; }
    public int Port { get; private set; }

    /// <summary>
    /// Katilim islemini tamamlamis istemciler listelendi.
    /// </summary>
    public IReadOnlyList<ClientSession> Clients => _sessions.Where(s => s.IsJoined).ToList();

    /// <summary>
    /// Sunucu gunlugune yazilacak metinler icin olay tanimlandi.
    /// </summary>
    public event EventHandler<string>? Log;

    /// <summary>
    /// Istemci listesi degistiginde arayuzun bilgilendirilmesi icin olay tanimlandi.
    /// </summary>
    public event EventHandler? ClientsChanged;

    /// <summary>
    /// Sunucu durumu degistiginde arayuzun bilgilendirilmesi icin olay tanimlandi.
    /// </summary>
    public event EventHandler? StateChanged;

    /// <summary>
    /// Sunucu belirtilen portta dinlemeye baslatildi.
    /// </summary>
    public void Start(int port)
    {
        if (IsRunning)
        {
            return;
        }

        _listener = new TcpListener(IPAddress.Any, port);
        _listener.Start();
        _cts = new CancellationTokenSource();
        Port = port;
        IsRunning = true;

        WriteLog($"Sunucu {port} portunda başlatıldı.");
        StateChanged?.Invoke(this, EventArgs.Empty);

        _ = AcceptLoopAsync(_cts.Token);
    }

    /// <summary>
    /// Sunucu durduruldu ve tum istemci baglantilari kapatildi.
    /// </summary>
    public async Task StopAsync()
    {
        if (!IsRunning)
        {
            return;
        }

        IsRunning = false;
        _cts?.Cancel();
        _listener?.Stop();

        foreach (ClientSession session in _sessions.ToList())
        {
            try
            {
                await session.Channel.SendAsync(ChatMessage.CreateSystem("Sunucu kapatıldı."));
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException)
            {
                // Kapanis sirasinda gonderilemeyen mesajlar gormezden gelindi.
            }
            session.Channel.Dispose();
        }

        _sessions.Clear();
        WriteLog("Sunucu durduruldu.");
        ClientsChanged?.Invoke(this, EventArgs.Empty);
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Sunucu adina tum istemcilere duyuru gonderildi.
    /// </summary>
    public async Task BroadcastAnnouncementAsync(string text)
    {
        if (!IsRunning || string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        WriteLog($"[Duyuru] {text}");
        await BroadcastAsync(ChatMessage.CreateSystem("Duyuru: " + text));
    }

    /// <summary>
    /// Secilen istemcinin baglantisi sunucu tarafindan sonlandirildi.
    /// </summary>
    public async Task KickAsync(ClientSession session)
    {
        try
        {
            await session.Channel.SendAsync(ChatMessage.CreateError("Bağlantınız sunucu tarafından sonlandırıldı."));
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException)
        {
            // Gonderilemeyen bildirim gormezden gelindi.
        }

        session.Channel.Dispose();
    }

    private async Task AcceptLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested && _listener != null)
        {
            TcpClient tcpClient;
            try
            {
                tcpClient = await _listener.AcceptTcpClientAsync(token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (SocketException ex)
            {
                WriteLog("Bağlantı kabul edilemedi: " + ex.Message);
                continue;
            }

            var session = new ClientSession(new MessageChannel(tcpClient));
            _sessions.Add(session);
            WriteLog($"Yeni bağlantı: {session.Address}");

            // Her istemci icin ayri okuma dongusu baslatildi.
            _ = HandleClientAsync(session, token);
        }
    }

    private async Task HandleClientAsync(ClientSession session, CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                ChatMessage? message = await session.Channel.ReceiveAsync(token);
                if (message == null)
                {
                    break;
                }

                bool keepConnection = await ProcessMessageAsync(session, message);
                if (!keepConnection)
                {
                    break;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or OperationCanceledException
                                       or SocketException or InvalidOperationException)
        {
            // Istemcinin beklenmedik sekilde kopmasi normal ayrilma olarak ele alindi.
        }
        finally
        {
            await RemoveSessionAsync(session);
        }
    }

    /// <summary>
    /// Istemciden gelen mesaj turune gore islendi.
    /// Baglantinin surdurulup surdurulmeyecegi donduruldu.
    /// </summary>
    private async Task<bool> ProcessMessageAsync(ClientSession session, ChatMessage message)
    {
        if (!session.IsJoined)
        {
            return message.Type == MessageType.Join && await TryJoinAsync(session, message.From);
        }

        switch (message.Type)
        {
            case MessageType.Message:
                if (string.IsNullOrWhiteSpace(message.Text))
                {
                    return true;
                }
                session.MessageCount++;
                var publicMessage = new ChatMessage
                {
                    Type = MessageType.Message,
                    From = session.UserName,
                    Text = message.Text.Trim(),
                    Time = DateTime.Now
                };
                WriteLog($"{session.UserName}: {publicMessage.Text}");
                await BroadcastAsync(publicMessage);
                ClientsChanged?.Invoke(this, EventArgs.Empty);
                return true;

            case MessageType.Private:
                await SendPrivateAsync(session, message);
                ClientsChanged?.Invoke(this, EventArgs.Empty);
                return true;

            case MessageType.Leave:
                return false;

            default:
                return true;
        }
    }

    /// <summary>
    /// Kullanici adi kontrol edilerek istemci sohbete dahil edildi.
    /// </summary>
    private async Task<bool> TryJoinAsync(ClientSession session, string? userName)
    {
        userName = userName?.Trim();

        if (string.IsNullOrWhiteSpace(userName) || userName.Length > 20)
        {
            await session.Channel.SendAsync(ChatMessage.CreateError("Kullanıcı adı 1-20 karakter arasında olmalıdır."));
            return false;
        }

        if (_sessions.Any(s => s.IsJoined && string.Equals(s.UserName, userName, StringComparison.OrdinalIgnoreCase)))
        {
            await session.Channel.SendAsync(ChatMessage.CreateError($"\"{userName}\" kullanıcı adı zaten kullanılıyor."));
            return false;
        }

        session.UserName = userName;
        WriteLog($"{userName} sohbete katıldı ({session.Address}).");

        await session.Channel.SendAsync(ChatMessage.CreateSystem($"Hoş geldin {userName}! Sohbet odasına bağlandın."));
        await BroadcastAsync(ChatMessage.CreateSystem($"{userName} sohbete katıldı."), except: session);
        await BroadcastUserListAsync();
        ClientsChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Ozel mesaj yalnizca alici ve gondericiye iletildi.
    /// </summary>
    private async Task SendPrivateAsync(ClientSession sender, ChatMessage message)
    {
        if (string.IsNullOrWhiteSpace(message.Text))
        {
            return;
        }

        ClientSession? target = _sessions.FirstOrDefault(s =>
            s.IsJoined && string.Equals(s.UserName, message.To, StringComparison.OrdinalIgnoreCase));

        if (target == null)
        {
            await sender.Channel.SendAsync(ChatMessage.CreateError($"\"{message.To}\" adlı kullanıcı bulunamadı."));
            return;
        }

        sender.MessageCount++;
        var privateMessage = new ChatMessage
        {
            Type = MessageType.Private,
            From = sender.UserName,
            To = target.UserName,
            Text = message.Text.Trim(),
            Time = DateTime.Now
        };

        WriteLog($"[Özel] {sender.UserName} -> {target.UserName}: {privateMessage.Text}");
        await SafeSendAsync(target, privateMessage);
        if (target != sender)
        {
            await SafeSendAsync(sender, privateMessage);
        }
    }

    private async Task RemoveSessionAsync(ClientSession session)
    {
        if (!_sessions.Remove(session))
        {
            return;
        }

        session.Channel.Dispose();

        if (session.IsJoined)
        {
            WriteLog($"{session.UserName} ayrıldı.");
            if (IsRunning)
            {
                await BroadcastAsync(ChatMessage.CreateSystem($"{session.UserName} sohbetten ayrıldı."));
                await BroadcastUserListAsync();
            }
        }
        else
        {
            WriteLog($"Bağlantı kapatıldı: {session.Address}");
        }

        ClientsChanged?.Invoke(this, EventArgs.Empty);
    }

    private Task BroadcastUserListAsync()
    {
        var message = new ChatMessage
        {
            Type = MessageType.UserList,
            Users = Clients.Select(c => c.UserName).OrderBy(n => n).ToList()
        };
        return BroadcastAsync(message);
    }

    /// <summary>
    /// Mesaj katilmis tum istemcilere gonderildi.
    /// </summary>
    private async Task BroadcastAsync(ChatMessage message, ClientSession? except = null)
    {
        foreach (ClientSession session in _sessions.Where(s => s.IsJoined && s != except).ToList())
        {
            await SafeSendAsync(session, message);
        }
    }

    /// <summary>
    /// Gonderim hatasi olusan istemcinin baglantisi kapatildi; sunucu calismaya devam ettirildi.
    /// </summary>
    private async Task SafeSendAsync(ClientSession session, ChatMessage message)
    {
        try
        {
            await session.Channel.SendAsync(message);
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException or SocketException)
        {
            WriteLog($"{session.UserName} kullanıcısına mesaj gönderilemedi.");
            session.Channel.Dispose();
        }
    }

    private void WriteLog(string text)
    {
        Log?.Invoke(this, $"[{DateTime.Now:HH:mm:ss}] {text}");
    }
}
