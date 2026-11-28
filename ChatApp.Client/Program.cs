namespace ChatApp.Client;

internal static class Program
{
    /// <summary>
    /// Istemci uygulamasinin giris noktasi tanimlandi.
    /// </summary>
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new ClientForm());
    }
}
