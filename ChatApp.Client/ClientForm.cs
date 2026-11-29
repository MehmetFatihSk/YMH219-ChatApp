using System.Net.Sockets;
using ChatApp.Shared;

namespace ChatApp.Client;

/// <summary>
/// Istemci sohbet penceresi olusturuldu.
/// </summary>
public class ClientForm : Form
{
    private const string EveryoneItem = "(Herkes)";

    private readonly ChatClient _client = new();
    private readonly List<string> _history = new();

    private readonly TextBox _hostBox = new();
    private readonly NumericUpDown _portInput = new();
    private readonly TextBox _userNameBox = new();
    private readonly Button _connectButton = new();
    private readonly Button _disconnectButton = new();
    private readonly Label _statusLabel = new();

    private readonly RichTextBox _messagesBox = new();
    private readonly ListBox _usersList = new();
    private readonly Label _targetLabel = new();
    private readonly TextBox _messageBox = new();
    private readonly Button _sendButton = new();
    private readonly Button _saveHistoryButton = new();

    public ClientForm()
    {
        BuildLayout();
        RegisterEvents();
        UpdateConnectionState(false, "Bağlı değil");
    }

    /// <summary>
    /// Form uzerindeki kontroller olusturuldu ve yerlestirildi.
    /// </summary>
    private void BuildLayout()
    {
        Text = "YMH219 - Chat İstemcisi";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(820, 580);
        MinimumSize = new Size(700, 450);
        Font = new Font("Segoe UI", 9.5f);

        // Ust bolumde baglanti bilgileri yerlestirildi.
        var connectionPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 46,
            Padding = new Padding(10, 10, 10, 0),
            WrapContents = false
        };
        _hostBox.Text = "127.0.0.1";
        _hostBox.Width = 110;
        _portInput.Minimum = 1;
        _portInput.Maximum = 65535;
        _portInput.Value = ChatMessage.DefaultPort;
        _portInput.Width = 70;
        _userNameBox.Width = 120;
        _userNameBox.MaxLength = 20;
        _userNameBox.PlaceholderText = "Kullanıcı adı";
        _userNameBox.AccessibleName = "Kullanıcı adı";
        _connectButton.Text = "Bağlan";
        _connectButton.AutoSize = true;
        _disconnectButton.Text = "Bağlantıyı Kes";
        _disconnectButton.AutoSize = true;
        _statusLabel.AutoSize = true;
        _statusLabel.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        _statusLabel.Margin = new Padding(10, 7, 0, 0);

        connectionPanel.Controls.AddRange(new Control[]
        {
            CreateCaption("Sunucu:"), _hostBox,
            CreateCaption("Port:"), _portInput,
            CreateCaption("Ad:"), _userNameBox,
            _connectButton, _disconnectButton, _statusLabel
        });

        // Orta bolumde mesaj alani ve kullanici listesi yerlestirildi.
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            FixedPanel = FixedPanel.Panel2,
            Padding = new Padding(10, 4, 10, 4)
        };

        _messagesBox.Dock = DockStyle.Fill;
        _messagesBox.ReadOnly = true;
        _messagesBox.BackColor = Color.White;
        _messagesBox.Font = new Font("Segoe UI", 10);
        split.Panel1.Controls.Add(_messagesBox);

        var usersGroup = new GroupBox { Text = "Çevrimiçi Kullanıcılar", Dock = DockStyle.Fill, Padding = new Padding(6) };
        _usersList.Dock = DockStyle.Fill;
        _usersList.IntegralHeight = false;
        var usersHint = new Label
        {
            Text = "Özel mesaj için kullanıcı seçin.",
            Dock = DockStyle.Bottom,
            Height = 34,
            ForeColor = Color.DimGray
        };
        usersGroup.Controls.Add(_usersList);
        usersGroup.Controls.Add(usersHint);
        split.Panel2.Controls.Add(usersGroup);

        // Alt bolumde mesaj yazma alani yerlestirildi.
        var sendPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 44,
            ColumnCount = 4,
            Padding = new Padding(10, 4, 10, 6)
        };
        sendPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        sendPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sendPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        sendPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _targetLabel.AutoSize = true;
        _targetLabel.Anchor = AnchorStyles.Left;
        _messageBox.Dock = DockStyle.Fill;
        _messageBox.PlaceholderText = "Mesajınızı yazın ve Enter'a basın...";
        _messageBox.AccessibleName = "Mesaj";
        _sendButton.Text = "Mesaj Gönder";
        _sendButton.AutoSize = true;
        _saveHistoryButton.Text = "Geçmişi Kaydet";
        _saveHistoryButton.AutoSize = true;
        sendPanel.Controls.Add(_targetLabel, 0, 0);
        sendPanel.Controls.Add(_messageBox, 1, 0);
        sendPanel.Controls.Add(_sendButton, 2, 0);
        sendPanel.Controls.Add(_saveHistoryButton, 3, 0);

        Controls.Add(split);
        Controls.Add(sendPanel);
        Controls.Add(connectionPanel);

        Shown += (_, _) =>
        {
            split.SplitterDistance = Math.Max(300, split.Width - 220);
            _userNameBox.Focus();
        };
    }

    private static Label CreateCaption(string text) =>
        new() { Text = text, AutoSize = true, Margin = new Padding(6, 7, 2, 0) };

    /// <summary>
    /// Olay baglantilari tek bir yerde yapildi.
    /// </summary>
    private void RegisterEvents()
    {
        _connectButton.Click += async (_, _) => await ConnectAsync();
        _disconnectButton.Click += async (_, _) => await _client.DisconnectAsync();
        _sendButton.Click += async (_, _) => await SendMessageAsync();
        _saveHistoryButton.Click += SaveHistoryButton_Click;
        _usersList.SelectedIndexChanged += (_, _) => UpdateTargetLabel();

        _userNameBox.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await ConnectAsync();
            }
        };
        _messageBox.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await SendMessageAsync();
            }
        };

        _client.MessageReceived += (_, message) => ShowMessage(message);
        _client.UserListReceived += (_, users) => UpdateUserList(users);
        _client.Disconnected += (_, reason) =>
        {
            AppendLine(DateTime.Now, reason, Color.Firebrick, FontStyle.Italic);
            UpdateUserList(Array.Empty<string>());
            UpdateConnectionState(false, "Bağlı değil");
        };

        FormClosing += async (_, _) => await _client.DisconnectAsync();
    }

    /// <summary>
    /// Girilen bilgiler kontrol edilerek sunucuya baglanildi.
    /// </summary>
    private async Task ConnectAsync()
    {
        if (_client.IsConnected)
        {
            return;
        }

        string host = _hostBox.Text.Trim();
        string userName = _userNameBox.Text.Trim();

        if (host.Length == 0 || userName.Length == 0)
        {
            MessageBox.Show(this, "Sunucu adresi ve kullanıcı adı boş bırakılamaz.", "Uyarı",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        UpdateConnectionState(false, "Bağlanılıyor...");
        _connectButton.Enabled = false;

        try
        {
            await _client.ConnectAsync(host, (int)_portInput.Value, userName);
            UpdateConnectionState(true, $"Bağlı: {host}:{_portInput.Value}");
            _messageBox.Focus();
        }
        catch (Exception ex) when (ex is SocketException or TimeoutException or IOException or ArgumentException)
        {
            // Baglanti hatasi uygulama kapanmadan kullaniciya bildirildi.
            UpdateConnectionState(false, "Bağlantı başarısız");
            AppendLine(DateTime.Now, "Bağlantı kurulamadı: " + ex.Message, Color.Firebrick, FontStyle.Italic);
            MessageBox.Show(this,
                $"Sunucuya bağlanılamadı.\nSunucunun çalıştığından ve adres/port bilgisinin doğru olduğundan emin olun.\n\nAyrıntı: {ex.Message}",
                "Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task SendMessageAsync()
    {
        string text = _messageBox.Text.Trim();
        if (text.Length == 0 || !_client.IsConnected)
        {
            return;
        }

        string? target = _usersList.SelectedItem as string;
        if (target == EveryoneItem)
        {
            target = null;
        }

        try
        {
            await _client.SendAsync(text, target);
            _messageBox.Clear();
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException)
        {
            AppendLine(DateTime.Now, "Mesaj gönderilemedi: " + ex.Message, Color.Firebrick, FontStyle.Italic);
        }
    }

    /// <summary>
    /// Gelen mesaj turune gore farkli renk ve bicimde gosterildi.
    /// </summary>
    private void ShowMessage(ChatMessage message)
    {
        switch (message.Type)
        {
            case MessageType.Message:
                Color nameColor = message.From == _client.UserName ? Color.SeaGreen : Color.RoyalBlue;
                AppendChatLine(message.Time, message.From ?? "?", message.Text ?? string.Empty, nameColor);
                break;

            case MessageType.Private:
                string header = message.From == _client.UserName
                    ? $"[Özel -> {message.To}]"
                    : $"[Özel] {message.From}";
                AppendChatLine(message.Time, header, message.Text ?? string.Empty, Color.DarkMagenta);
                break;

            case MessageType.System:
                AppendLine(message.Time, message.Text ?? string.Empty, Color.DimGray, FontStyle.Italic);
                break;

            case MessageType.Error:
                AppendLine(message.Time, "Hata: " + message.Text, Color.Firebrick, FontStyle.Bold);
                break;
        }
    }

    private void AppendChatLine(DateTime time, string from, string text, Color nameColor)
    {
        AppendText($"[{time:HH:mm:ss}] ", Color.Gray, FontStyle.Regular);
        AppendText(from + ": ", nameColor, FontStyle.Bold);
        AppendText(text + Environment.NewLine, Color.Black, FontStyle.Regular);
        _history.Add($"[{time:HH:mm:ss}] {from}: {text}");
    }

    private void AppendLine(DateTime time, string text, Color color, FontStyle style)
    {
        AppendText($"[{time:HH:mm:ss}] ", Color.Gray, FontStyle.Regular);
        AppendText(text + Environment.NewLine, color, style);
        _history.Add($"[{time:HH:mm:ss}] * {text}");
    }

    private void AppendText(string text, Color color, FontStyle style)
    {
        _messagesBox.SelectionStart = _messagesBox.TextLength;
        _messagesBox.SelectionLength = 0;
        _messagesBox.SelectionColor = color;
        _messagesBox.SelectionFont = new Font(_messagesBox.Font, style);
        _messagesBox.AppendText(text);
        _messagesBox.ScrollToCaret();
    }

    /// <summary>
    /// Cevrimici kullanici listesi sunucudan gelen bilgiye gore yenilendi.
    /// </summary>
    private void UpdateUserList(IReadOnlyList<string> users)
    {
        string? selected = _usersList.SelectedItem as string;

        _usersList.BeginUpdate();
        _usersList.Items.Clear();
        if (users.Count > 0)
        {
            _usersList.Items.Add(EveryoneItem);
            foreach (string user in users.Where(u => u != _client.UserName))
            {
                _usersList.Items.Add(user);
            }
        }
        _usersList.EndUpdate();

        // Onceki secim hala listede ise korundu.
        int index = selected == null ? 0 : _usersList.Items.IndexOf(selected);
        if (_usersList.Items.Count > 0)
        {
            _usersList.SelectedIndex = Math.Max(0, index);
        }

        UpdateTargetLabel();
    }

    private void UpdateTargetLabel()
    {
        string? selected = _usersList.SelectedItem as string;
        _targetLabel.Text = selected == null || selected == EveryoneItem
            ? "Alıcı: Herkes"
            : $"Alıcı: {selected} (özel)";
        _targetLabel.ForeColor = selected == null || selected == EveryoneItem ? Color.Black : Color.DarkMagenta;
    }

    private void SaveHistoryButton_Click(object? sender, EventArgs e)
    {
        if (_history.Count == 0)
        {
            MessageBox.Show(this, "Kaydedilecek mesaj bulunamadı.", "Bilgi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "Metin dosyası (*.txt)|*.txt",
            FileName = $"sohbet-gecmisi-{DateTime.Now:yyyyMMdd-HHmmss}.txt"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            ChatHistoryFile.Save(dialog.FileName, $"YMH219 - Sohbet Geçmişi ({_userNameBox.Text})", _history);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, "Dosya kaydedilemedi:\n" + ex.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Baglanti durumuna gore kontrollerin etkinligi ve durum metni guncellendi.
    /// </summary>
    private void UpdateConnectionState(bool connected, string status)
    {
        _hostBox.Enabled = !connected;
        _portInput.Enabled = !connected;
        _userNameBox.Enabled = !connected;
        _connectButton.Enabled = !connected;
        _disconnectButton.Enabled = connected;
        _messageBox.Enabled = connected;
        _sendButton.Enabled = connected;

        _statusLabel.Text = status;
        _statusLabel.ForeColor = connected ? Color.ForestGreen : Color.Firebrick;
        Text = connected ? $"YMH219 - Chat İstemcisi ({_client.UserName})" : "YMH219 - Chat İstemcisi";
    }
}
