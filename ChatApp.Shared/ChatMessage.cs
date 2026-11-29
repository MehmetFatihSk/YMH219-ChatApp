using System.Text.Json;
using System.Text.Json.Serialization;

namespace ChatApp.Shared;

/// <summary>
/// Istemci ile sunucu arasinda gonderilen mesaj turleri tanimlandi.
/// </summary>
public enum MessageType
{
    Join,
    Leave,
    Message,
    Private,
    System,
    UserList,
    Error
}

/// <summary>
/// Ag uzerinden tasinan mesaj modeli olusturuldu.
/// Her mesaj JSON formatina cevrilip tek satir olarak gonderilir.
/// </summary>
public class ChatMessage
{
    /// <summary>
    /// Sunucu ve istemcide varsayilan olarak kullanilan port numarasi tanimlandi.
    /// </summary>
    public const int DefaultPort = 5000;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public MessageType Type { get; set; }
    public string? From { get; set; }
    public string? To { get; set; }
    public string? Text { get; set; }
    public DateTime Time { get; set; } = DateTime.Now;
    public List<string>? Users { get; set; }

    /// <summary>
    /// Mesaj JSON metnine donusturuldu.
    /// </summary>
    public string Serialize() => JsonSerializer.Serialize(this, JsonOptions);

    /// <summary>
    /// JSON metni mesaj nesnesine donusturuldu; gecersiz veride null donduruldu.
    /// </summary>
    public static ChatMessage? Deserialize(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<ChatMessage>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static ChatMessage CreateSystem(string text) =>
        new() { Type = MessageType.System, From = "Sunucu", Text = text };

    public static ChatMessage CreateError(string text) =>
        new() { Type = MessageType.Error, From = "Sunucu", Text = text };
}
