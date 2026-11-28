using ChatApp.Shared;

namespace ChatApp.Server;

/// <summary>
/// Sunucuya bagli tek bir istemcinin bilgileri bu sinifta tutuldu.
/// </summary>
public class ClientSession
{
    private static int _nextId;

    public int Id { get; } = Interlocked.Increment(ref _nextId);
    public MessageChannel Channel { get; }
    public string UserName { get; set; } = string.Empty;
    public DateTime ConnectedAt { get; } = DateTime.Now;
    public int MessageCount { get; set; }

    /// <summary>
    /// Istemcinin kullanici adi ile katilim islemini tamamlayip tamamlamadigi bilgisi tutuldu.
    /// </summary>
    public bool IsJoined => !string.IsNullOrEmpty(UserName);

    public string Address => Channel.RemoteEndPoint?.ToString() ?? "bilinmiyor";

    public ClientSession(MessageChannel channel)
    {
        Channel = channel;
    }
}
