using System.Text;

namespace ChatApp.Shared;

/// <summary>
/// Mesaj gecmisinin metin dosyasina kaydedilmesi icin yardimci sinif olusturuldu.
/// </summary>
public static class ChatHistoryFile
{
    /// <summary>
    /// Verilen satirlar UTF-8 formatinda dosyaya yazildi.
    /// </summary>
    public static void Save(string filePath, string title, IEnumerable<string> lines)
    {
        using var writer = new StreamWriter(filePath, append: false, Encoding.UTF8);
        writer.WriteLine(title);
        writer.WriteLine($"Kaydedilme zamanı: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        writer.WriteLine(new string('-', 60));

        foreach (string line in lines)
        {
            writer.WriteLine(line);
        }
    }
}
