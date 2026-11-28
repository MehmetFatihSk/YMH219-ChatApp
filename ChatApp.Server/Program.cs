namespace ChatApp.Server;

internal static class Program
{
    /// <summary>
    /// Sunucu uygulamasinin giris noktasi tanimlandi.
    /// </summary>
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new ServerForm());
    }
}
