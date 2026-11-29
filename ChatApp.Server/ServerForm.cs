using System.Net.Sockets;
using ChatApp.Shared;

namespace ChatApp.Server;

/// <summary>
/// Sunucu yonetim penceresi olusturuldu.
/// </summary>
public class ServerForm : Form
{
    private readonly ChatServer _server = new();

    private readonly NumericUpDown _portInput = new();
    private readonly Button _startButton = new();
    private readonly Button _stopButton = new();
    private readonly Label _statusLabel = new();

    private readonly ListView _clientList = new();
    private readonly Button _kickButton = new();
    private readonly RichTextBox _logBox = new();
    private readonly TextBox _announcementBox = new();
    private readonly Button _announceButton = new();
    private readonly Button _saveLogButton = new();

    public ServerForm()
    {
        BuildLayout();
        RegisterEvents();
        UpdateState();
    }

    /// <summary>
    /// Form uzerindeki kontroller olusturuldu ve yerlestirildi.
    /// </summary>
    private void BuildLayout()
    {
        Text = "YMH219 - Chat Sunucusu";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(920, 600);
        MinimumSize = new Size(800, 500);
        Font = new Font("Segoe UI", 9.5f);

        // Ust bolumde port ve sunucu kontrol butonlari yerlestirildi.
        var topPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 50,
            Padding = new Padding(10, 10, 10, 0),
            WrapContents = false
        };
        var portLabel = new Label { Text = "Port:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) };
        _portInput.Minimum = 1024;
        _portInput.Maximum = 65535;
        _portInput.Value = ChatMessage.DefaultPort;
        _portInput.Width = 80;
        _portInput.Margin = new Padding(0, 4, 12, 0);
        _startButton.Text = "Sunucuyu Başlat";
        _startButton.AutoSize = true;
        _stopButton.Text = "Sunucuyu Durdur";
        _stopButton.AutoSize = true;
        _statusLabel.AutoSize = true;
        _statusLabel.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        _statusLabel.Margin = new Padding(20, 7, 0, 0);
        topPanel.Controls.AddRange(new Control[] { portLabel, _portInput, _startButton, _stopButton, _statusLabel });

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10, 6, 10, 6)
        };

        // Sol bolumde bagli istemciler listelendi.
        var clientsGroup = new GroupBox { Text = "Bağlı İstemciler", Dock = DockStyle.Fill, Padding = new Padding(8) };
        _clientList.Dock = DockStyle.Fill;
        _clientList.View = View.Details;
        _clientList.FullRowSelect = true;
        _clientList.GridLines = true;
        _clientList.MultiSelect = false;
        _clientList.Columns.Add("Kullanıcı", 100);
        _clientList.Columns.Add("Adres", 130);
        _clientList.Columns.Add("Bağlanma", 75);
        _clientList.Columns.Add("Mesaj", 55, HorizontalAlignment.Right);
        _kickButton.Text = "Seçili İstemcinin Bağlantısını Kes";
        _kickButton.Dock = DockStyle.Bottom;
        _kickButton.Height = 32;
        clientsGroup.Controls.Add(_clientList);
        clientsGroup.Controls.Add(_kickButton);
        split.Panel1.Controls.Add(clientsGroup);

        // Sag bolumde sunucu gunlugu ve duyuru alani yerlestirildi.
        var logGroup = new GroupBox { Text = "Sunucu Günlüğü", Dock = DockStyle.Fill, Padding = new Padding(8) };
        _logBox.Dock = DockStyle.Fill;
        _logBox.ReadOnly = true;
        _logBox.BackColor = Color.White;
        _logBox.Font = new Font("Consolas", 9.5f);

        var announcePanel = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 36, ColumnCount = 3 };
        announcePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        announcePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        announcePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _announcementBox.Dock = DockStyle.Fill;
        _announcementBox.PlaceholderText = "Tüm istemcilere duyuru gönder...";
        _announceButton.Text = "Duyur";
        _announceButton.AutoSize = true;
        _saveLogButton.Text = "Günlüğü Kaydet";
        _saveLogButton.AutoSize = true;
        announcePanel.Controls.Add(_announcementBox, 0, 0);
        announcePanel.Controls.Add(_announceButton, 1, 0);
        announcePanel.Controls.Add(_saveLogButton, 2, 0);

        logGroup.Controls.Add(_logBox);
        logGroup.Controls.Add(announcePanel);
        split.Panel2.Controls.Add(logGroup);

        Controls.Add(split);
        Controls.Add(topPanel);

        // Bolme orani pencere gosterildikten sonra ayarlandi.
        Shown += (_, _) => split.SplitterDistance = split.Width / 2;
    }

    /// <summary>
    /// Olay baglantilari tek bir yerde yapildi.
    /// </summary>
    private void RegisterEvents()
    {
        _startButton.Click += StartButton_Click;
        _stopButton.Click += async (_, _) => await _server.StopAsync();
        _kickButton.Click += KickButton_Click;
        _announceButton.Click += async (_, _) => await SendAnnouncementAsync();
        _announcementBox.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await SendAnnouncementAsync();
            }
        };
        _saveLogButton.Click += SaveLogButton_Click;
        _clientList.SelectedIndexChanged += (_, _) => UpdateState();

        _server.Log += (_, text) => AppendLog(text);
        _server.ClientsChanged += (_, _) => RefreshClientList();
        _server.StateChanged += (_, _) => UpdateState();

        FormClosing += async (_, _) => await _server.StopAsync();
    }

    private void StartButton_Click(object? sender, EventArgs e)
    {
        try
        {
            _server.Start((int)_portInput.Value);
        }
        catch (SocketException ex)
        {
            // Portun kullanimda olmasi gibi hatalar kullaniciya bildirildi.
            MessageBox.Show(this,
                $"Sunucu başlatılamadı. Port kullanımda olabilir.\n\nAyrıntı: {ex.Message}",
                "Sunucu Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async void KickButton_Click(object? sender, EventArgs e)
    {
        if (_clientList.SelectedItems.Count == 0 || _clientList.SelectedItems[0].Tag is not ClientSession session)
        {
            return;
        }

        await _server.KickAsync(session);
    }

    private async Task SendAnnouncementAsync()
    {
        string text = _announcementBox.Text.Trim();
        if (text.Length == 0)
        {
            return;
        }

        await _server.BroadcastAnnouncementAsync(text);
        _announcementBox.Clear();
    }

    private void SaveLogButton_Click(object? sender, EventArgs e)
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "Metin dosyası (*.txt)|*.txt",
            FileName = $"sunucu-gunlugu-{DateTime.Now:yyyyMMdd-HHmmss}.txt"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            ChatHistoryFile.Save(dialog.FileName, "YMH219 - Chat Sunucusu Günlüğü", _logBox.Lines);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, "Dosya kaydedilemedi:\n" + ex.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void AppendLog(string text)
    {
        _logBox.AppendText(text + Environment.NewLine);
        _logBox.ScrollToCaret();
    }

    /// <summary>
    /// Bagli istemci listesi sunucudaki guncel bilgilere gore yenilendi.
    /// </summary>
    private void RefreshClientList()
    {
        _clientList.BeginUpdate();
        _clientList.Items.Clear();
        foreach (ClientSession client in _server.Clients)
        {
            var item = new ListViewItem(client.UserName) { Tag = client };
            item.SubItems.Add(client.Address);
            item.SubItems.Add(client.ConnectedAt.ToString("HH:mm:ss"));
            item.SubItems.Add(client.MessageCount.ToString());
            _clientList.Items.Add(item);
        }
        _clientList.EndUpdate();
        UpdateState();
    }

    private void UpdateState()
    {
        bool running = _server.IsRunning;
        _startButton.Enabled = !running;
        _stopButton.Enabled = running;
        _portInput.Enabled = !running;
        _announceButton.Enabled = running;
        _kickButton.Enabled = running && _clientList.SelectedItems.Count > 0;

        _statusLabel.Text = running
            ? $"Durum: Çalışıyor (port {_server.Port}) - {_server.Clients.Count} istemci"
            : "Durum: Durduruldu";
        _statusLabel.ForeColor = running ? Color.ForestGreen : Color.Firebrick;
    }
}
