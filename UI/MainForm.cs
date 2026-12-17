using YMH219.Chatbot.Models;
using YMH219.Chatbot.Services;

namespace YMH219.Chatbot.UI;

public sealed class MainForm : Form
{
    private const string SuggestedModel = "llama3.2:3b";
    private const int SidebarWidth = 282;

    private readonly LocalDataStore _dataStore = new();
    private readonly AppSettings _settings;
    private readonly List<ChatMessage> _messages;
    private readonly OllamaChatService _chatService;

    private ComboBox _modelBox = null!;
    private ComboBox _profileBox = null!;
    private Label _connectionLabel = null!;
    private Label _headerSubtitle = null!;
    private Label _shortcutLabel = null!;
    private FlowLayoutPanel _headerActions = null!;
    private Label _feedbackLabel = null!;
    private Panel _welcomePanel = null!;
    private Panel _transcriptPanel = null!;
    private FlowLayoutPanel _messageFlow = null!;
    private RichTextBox _composer = null!;
    private Button _sendButton = null!;
    private bool _isSending;
    private bool _updatingControls;
    private CancellationTokenSource? _sendCancellation;

    public MainForm()
    {
        _settings = _dataStore.LoadSettings();
        _messages = _dataStore.LoadConversation()
            .Where(message => (message.Role is "user" or "assistant") && !string.IsNullOrWhiteSpace(message.Content))
            .TakeLast(250)
            .ToList();
        _chatService = new OllamaChatService(_settings.OllamaEndpoint);

        Text = "Kıvılcım Chat — YMH219";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1050, 720);
        Size = new Size(1450, 920);
        BackColor = Palette.Canvas;
        Font = new Font("Segoe UI", 10f);
        AutoScaleMode = AutoScaleMode.Dpi;

        BuildInterface();
        RenderConversation();

        Shown += async (_, _) =>
        {
            ScrollToBottom();
            await RefreshModelsAsync(showFeedback: true);
        };
        FormClosing += (_, e) =>
        {
            if (_isSending)
            {
                e.Cancel = true;
                _sendCancellation?.Cancel();
                SetFeedback("İstek durduruluyor. Kapatmak için yanıt durduktan sonra pencereyi kapatın.", Palette.Muted);
                return;
            }
            SaveConversation();
            _sendCancellation?.Cancel();
            _chatService.Dispose();
        };
    }

    private void BuildInterface()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = Palette.Canvas
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, SidebarWidth));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(BuildSidebar(), 0, 0);
        root.Controls.Add(BuildMainContent(), 1, 0);
        Controls.Add(root);
    }

    private Control BuildSidebar()
    {
        var sidebar = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Sidebar };
        var logo = new Panel
        {
            Location = new Point(24, 24),
            Size = new Size(44, 44),
            BackColor = Palette.Accent
        };
        logo.Controls.Add(new Label
        {
            Text = "K",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 19f, FontStyle.Bold)
        });
        sidebar.Controls.Add(logo);
        sidebar.Controls.Add(new Label
        {
            Text = "KIVILCIM",
            AutoSize = true,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 13f, FontStyle.Bold),
            Location = new Point(80, 24)
        });
        sidebar.Controls.Add(new Label
        {
            Text = "CHAT STUDIO  ·  YMH219",
            AutoSize = true,
            ForeColor = Palette.SidebarMuted,
            Font = new Font("Segoe UI", 8f, FontStyle.Regular),
            Location = new Point(81, 48)
        });

        var divider = new Panel
        {
            BackColor = Color.FromArgb(45, 59, 70),
            Location = new Point(22, 91),
            Size = new Size(238, 1),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        sidebar.Controls.Add(divider);

        var newChat = CreateSidebarButton("＋   Yeni sohbet", filled: true);
        newChat.Location = new Point(21, 119);
        newChat.Size = new Size(240, 48);
        newChat.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        newChat.Click += (_, _) => StartNewConversation();
        sidebar.Controls.Add(newChat);

        sidebar.Controls.Add(new Label
        {
            Text = "ÇALIŞMA ALANI",
            AutoSize = true,
            ForeColor = Palette.SidebarMuted,
            Font = new Font("Segoe UI Semibold", 8f, FontStyle.Bold),
            Location = new Point(25, 204)
        });

        var localChat = CreateSidebarButton("●   Yerel model sohbeti", filled: false);
        localChat.Location = new Point(18, 231);
        localChat.Size = new Size(246, 42);
        localChat.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        localChat.Click += (_, _) => _composer.Focus();
        sidebar.Controls.Add(localChat);

        var localCard = new Panel
        {
            BackColor = Color.FromArgb(29, 43, 53),
            Height = 106,
            Location = new Point(18, 0),
            Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom
        };
        var localTitle = new Label
        {
            Text = "●  YEREL OTURUM",
            AutoSize = true,
            ForeColor = Color.FromArgb(119, 210, 170),
            Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold),
            Location = new Point(15, 15)
        };
        var localDescription = new Label
        {
            Text = "Sohbet geçmişi bu cihazda saklanır.",
            AutoSize = false,
            ForeColor = Color.FromArgb(198, 207, 213),
            Font = new Font("Segoe UI", 9f),
            Location = new Point(15, 39),
            Size = new Size(208, 34)
        };
        var settingsButton = new Button
        {
            Text = "⚙   Bağlantı ayarları",
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            BackColor = Color.FromArgb(29, 43, 53),
            Font = new Font("Segoe UI", 9f),
            TextAlign = ContentAlignment.MiddleLeft,
            Location = new Point(10, 73),
            Size = new Size(222, 28),
            Cursor = Cursors.Hand
        };
        settingsButton.FlatAppearance.BorderSize = 0;
        settingsButton.Click += async (_, _) => await OpenConnectionSettingsAsync();
        localCard.Controls.AddRange([localTitle, localDescription, settingsButton]);
        sidebar.Controls.Add(localCard);
        sidebar.Resize += (_, _) => localCard.Width = sidebar.ClientSize.Width - 36;
        sidebar.Resize += (_, _) => localCard.Top = sidebar.ClientSize.Height - localCard.Height - 16;
        localCard.Width = sidebar.ClientSize.Width - 36;
        localCard.Top = sidebar.ClientSize.Height - localCard.Height - 16;

        return sidebar;
    }

    private Control BuildMainContent()
    {
        var main = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Palette.Canvas,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 166));
        main.Controls.Add(BuildHeader(), 0, 0);

        var body = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Canvas };
        _transcriptPanel = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Canvas, Visible = false };
        _messageFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Palette.Canvas,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(34, 22, 26, 20),
            Margin = Padding.Empty
        };
        _messageFlow.SizeChanged += (_, _) => ResizeMessageRows();
        _transcriptPanel.Controls.Add(_messageFlow);

        _welcomePanel = BuildWelcomePanel();
        body.Controls.Add(_transcriptPanel);
        body.Controls.Add(_welcomePanel);
        main.Controls.Add(body, 0, 1);
        main.Controls.Add(BuildComposer(), 0, 2);
        return main;
    }

    private Control BuildHeader()
    {
        var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        header.Controls.Add(new Label
        {
            Text = "Sohbet alanı",
            AutoSize = true,
            ForeColor = Palette.Ink,
            Font = new Font("Segoe UI Semibold", 17f, FontStyle.Bold),
            Location = new Point(30, 15)
        });
        _headerSubtitle = new Label
        {
            Text = "Yerel yapay zekâ ile fikirlerini geliştir",
            AutoSize = true,
            ForeColor = Palette.Muted,
            Font = new Font("Segoe UI", 9f),
            Location = new Point(32, 49)
        };
        header.Controls.Add(_headerSubtitle);

        _headerActions = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 650,
            Height = 50,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 21, 20, 0),
            BackColor = Color.White,
            Margin = Padding.Empty
        };
        _connectionLabel = new Label
        {
            Text = "●  Kontrol ediliyor",
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold),
            ForeColor = Palette.Muted,
            BackColor = Palette.Canvas,
            Size = new Size(136, 34),
            Margin = new Padding(0, 0, 8, 0)
        };
        _profileBox = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 9f),
            Width = 139,
            Height = 34,
            Margin = new Padding(0, 0, 8, 0),
            FlatStyle = FlatStyle.Flat
        };
        foreach (var profile in ChatProfile.All)
            _profileBox.Items.Add(profile);
        _profileBox.SelectedItem = ChatProfile.All.FirstOrDefault(profile => profile.Id == _settings.ProfileId)
                                  ?? ChatProfile.All[1];
        _profileBox.SelectedIndexChanged += (_, _) => ProfileChanged();

        _modelBox = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDown,
            Font = new Font("Segoe UI", 9f),
            Width = 182,
            Height = 34,
            Margin = new Padding(0, 0, 8, 0),
            AutoCompleteMode = AutoCompleteMode.SuggestAppend,
            AutoCompleteSource = AutoCompleteSource.ListItems,
            Text = _settings.SelectedModel
        };
        _modelBox.TextChanged += (_, _) =>
        {
            if (!_updatingControls)
            {
                _settings.SelectedModel = _modelBox.Text.Trim();
                SaveSettings();
            }
        };

        var refresh = CreateActionButton("↻", 40);
        refresh.AccessibleName = "Ollama model listesini yenile";
        var tooltip = new ToolTip();
        tooltip.SetToolTip(refresh, "Ollama bağlantısını ve modelleri yenile");
        refresh.Click += async (_, _) => await RefreshModelsAsync(showFeedback: true);

        var clear = CreateActionButton("Temizle", 78);
        clear.Click += (_, _) => StartNewConversation();

        _headerActions.Controls.AddRange([_connectionLabel, _profileBox, _modelBox, refresh, clear]);
        header.Controls.Add(_headerActions);
        header.Resize += (_, _) => LayoutHeader(header);
        LayoutHeader(header);
        header.Controls.Add(new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 1,
            BackColor = Palette.Border
        });
        return header;
    }

    private Panel BuildWelcomePanel()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Canvas };
        var center = new Panel { Size = new Size(710, 438), BackColor = Palette.Canvas };
        var mark = new Label
        {
            Text = "K",
            Size = new Size(52, 52),
            Location = new Point(0, 8),
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Palette.AccentLight,
            ForeColor = Palette.AccentDark,
            Font = new Font("Segoe UI Semibold", 21f, FontStyle.Bold)
        };
        var greeting = new Label
        {
            Text = "Merhaba Muhammed.",
            AutoSize = true,
            Location = new Point(0, 78),
            ForeColor = Palette.Ink,
            Font = new Font("Segoe UI Semibold", 28f, FontStyle.Bold)
        };
        var subtitle = new Label
        {
            Text = "Bugün hangi konuyu birlikte keşfedelim?",
            AutoSize = true,
            Location = new Point(2, 145),
            ForeColor = Palette.Muted,
            Font = new Font("Segoe UI", 11f)
        };
        center.Controls.AddRange([mark, greeting, subtitle]);

        var prompts = new (string Title, string Detail, string Prompt)[]
        {
            ("Kavramı açıkla", "Nesne yönelimli programlamayı örnekle öğren", "Nesne tabanlı programlama nedir? Günlük hayattan kısa bir örnekle açıkla."),
            ("Koduma rehberlik et", "C# kodunu anlamak için adım adım yardım al", "C#'ta sınıf ve nesne arasındaki farkı kısa bir kod örneğiyle açıkla."),
            ("Bir fikir geliştir", "Aklındaki projeyi küçük adımlara böl", "Yeni başlayan bir öğrenci için küçük bir C# masaüstü projesi fikri öner ve adımlarını sırala."),
            ("Çalışma planı hazırla", "Kısa ve gerçekçi bir plan oluştur", "Nesne tabanlı programlama sınavına hazırlanmak için 30 dakikalık bir çalışma planı oluştur.")
        };
        for (var index = 0; index < prompts.Length; index++)
        {
            var item = prompts[index];
            var button = new Button
            {
                Text = $"{item.Title}\r\n{item.Detail}",
                TextAlign = ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Palette.Ink,
                Font = new Font("Segoe UI", 9.5f),
                Size = new Size(345, 76),
                Location = new Point(index % 2 == 0 ? 0 : 365, 196 + index / 2 * 88),
                Padding = new Padding(16, 6, 12, 6),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderColor = Palette.Border;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(239, 247, 243);
            button.Click += async (_, _) => await SendMessageAsync(item.Prompt);
            center.Controls.Add(button);
        }
        panel.Controls.Add(center);
        panel.Resize += (_, _) => CenterWelcome(panel, center);
        CenterWelcome(panel, center);
        return panel;
    }

    private static void CenterWelcome(Control parent, Control child)
    {
        child.Location = new Point(
            Math.Max(20, (parent.ClientSize.Width - child.Width) / 2),
            Math.Max(12, (parent.ClientSize.Height - child.Height) / 2 - 12));
    }

    private Control BuildComposer()
    {
        var footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        footer.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Palette.Border });
        footer.Controls.Add(new Label
        {
            Text = "MESAJINIZ",
            AutoSize = true,
            ForeColor = Palette.Muted,
            Font = new Font("Segoe UI Semibold", 8f, FontStyle.Bold),
            Location = new Point(30, 15)
        });
        _shortcutLabel = new Label
        {
            Text = "Ctrl + Enter  ·  Gönder",
            AutoSize = true,
            ForeColor = Palette.Muted,
            Font = new Font("Segoe UI", 8f),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(800, 15)
        };
        footer.Controls.Add(_shortcutLabel);

        var frame = new Panel
        {
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Location = new Point(26, 41),
            Height = 76,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        _composer = new RichTextBox
        {
            BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 10.5f),
            ForeColor = Palette.Ink,
            BackColor = Color.White,
            WordWrap = true,
            ScrollBars = RichTextBoxScrollBars.Vertical,
            DetectUrls = false,
            AcceptsTab = false,
            Location = new Point(14, 12),
            Size = new Size(600, 50)
        };
        _composer.KeyDown += Composer_KeyDown;
        _sendButton = new Button
        {
            Text = "Gönder  ↑",
            FlatStyle = FlatStyle.Flat,
            BackColor = Palette.Accent,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold),
            Size = new Size(108, 44),
            Location = new Point(0, 15),
            Cursor = Cursors.Hand
        };
        _sendButton.FlatAppearance.BorderSize = 0;
        _sendButton.Click += async (_, _) => await SendOrCancelAsync();
        frame.Controls.Add(_composer);
        frame.Controls.Add(_sendButton);
        frame.Resize += (_, _) => LayoutComposerFrame(frame);
        LayoutComposerFrame(frame);
        footer.Controls.Add(frame);

        _feedbackLabel = new Label
        {
            Text = "Yanıtlar, seçtiğiniz yerel model tarafından oluşturulur.",
            AutoSize = false,
            ForeColor = Palette.Muted,
            Font = new Font("Segoe UI", 8.5f),
            Location = new Point(30, 126),
            Size = new Size(800, 24),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        footer.Controls.Add(_feedbackLabel);
        footer.Resize += (_, _) =>
        {
            frame.Width = Math.Max(420, footer.ClientSize.Width - 52);
            LayoutComposerFrame(frame);
            _feedbackLabel.Width = Math.Max(250, footer.ClientSize.Width - 60);
            _shortcutLabel.Left = Math.Max(250, footer.ClientSize.Width - _shortcutLabel.Width - 30);
        };
        _shortcutLabel.Left = Math.Max(250, footer.ClientSize.Width - _shortcutLabel.Width - 30);
        return footer;
    }

    private void LayoutHeader(Control header)
    {
        if (_headerActions is null)
            return;

        var compact = header.ClientSize.Width < 930;
        _headerSubtitle.Visible = !compact;
        _headerActions.Width = Math.Min(650, Math.Max(540, header.ClientSize.Width - 185));
        _connectionLabel.Width = compact ? 112 : 136;
        _profileBox.Width = compact ? 128 : 139;
        _modelBox.Width = compact ? 150 : 182;
    }

    private void LayoutComposerFrame(Control frame)
    {
        if (_composer is null || _sendButton is null)
            return;
        _sendButton.Left = Math.Max(12, frame.ClientSize.Width - _sendButton.Width - 14);
        _composer.Width = Math.Max(120, _sendButton.Left - 30);
        _composer.Height = Math.Max(44, frame.ClientSize.Height - 18);
    }

    private void Composer_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            e.Handled = true;
            _ = SendOrCancelAsync();
        }
    }

    private async Task SendOrCancelAsync()
    {
        if (_isSending)
        {
            _sendCancellation?.Cancel();
            return;
        }

        await SendMessageAsync(_composer.Text);
    }

    private async Task SendMessageAsync(string text)
    {
        var content = text.Trim();
        if (content.Length == 0 || _isSending)
            return;

        if (content.Length > 12000)
        {
            SetFeedback("Mesajınız 12.000 karakteri geçemez. Biraz kısaltıp tekrar deneyin.", Palette.Danger);
            return;
        }

        var model = _modelBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(model))
        {
            SetFeedback("Model adı boş. Ollama'da yüklü bir model seçin veya adını yazın.", Palette.Danger);
            _modelBox.Focus();
            return;
        }

        _composer.Clear();
        _messages.Add(ChatMessage.User(content));
        SaveConversation();
        RenderConversation();

        var profile = _profileBox.SelectedItem as ChatProfile
                      ?? ChatProfile.All.First(item => item.Id == "study");
        _sendCancellation = new CancellationTokenSource();
        SetSending(true);
        SetFeedback($"{model} yanıt hazırlıyor…", Palette.Muted);

        try
        {
            var answer = await _chatService.SendAsync(model, profile.SystemPrompt, _messages, _sendCancellation.Token);
            _messages.Add(ChatMessage.Assistant(answer));
            SaveConversation();
            RenderConversation();
            SetFeedback("Yanıt hazır. Sohbet geçmişi bu cihazda saklandı.", Palette.AccentDark);
        }
        catch (OperationCanceledException) when (_sendCancellation.IsCancellationRequested)
        {
            SetFeedback("İstek durduruldu. Yazdığınız mesaj bu cihazdaki geçmişte tutuluyor.", Palette.Muted);
        }
        catch (ChatServiceException ex)
        {
            SetFeedback(ex.Message, Palette.Danger);
        }
        catch (IOException)
        {
            SetFeedback("Sohbet yanıtlandı ancak yerel geçmiş kaydedilemedi. Disk alanını ve klasör izinlerini kontrol edin.", Palette.Danger);
        }
        finally
        {
            SetSending(false);
            _sendCancellation?.Dispose();
            _sendCancellation = null;
            _composer.Focus();
        }
    }

    private void SetSending(bool isSending)
    {
        _isSending = isSending;
        _composer.Enabled = !isSending;
        _sendButton.Text = isSending ? "Durdur  ■" : "Gönder  ↑";
        _sendButton.BackColor = isSending ? Palette.Danger : Palette.Accent;
        _modelBox.Enabled = !isSending;
        _profileBox.Enabled = !isSending;
    }

    private async Task RefreshModelsAsync(bool showFeedback)
    {
        SetConnection("●  Kontrol ediliyor", Palette.Muted);
        if (showFeedback)
            SetFeedback("Ollama hizmeti ve yüklü modeller kontrol ediliyor…", Palette.Muted);

        try
        {
            var models = await _chatService.GetInstalledModelsAsync();
            _updatingControls = true;
            var selected = _modelBox.Text.Trim();
            _modelBox.Items.Clear();
            foreach (var model in models)
                _modelBox.Items.Add(model);

            if (models.Count == 0)
            {
                _modelBox.Text = string.IsNullOrWhiteSpace(selected) ? _settings.SelectedModel : selected;
                SetConnection("●  Model gerekli", Color.FromArgb(157, 112, 30));
                SetFeedback("Ollama açık ancak model yüklenmemiş. PowerShell'de `ollama pull llama3.2:3b` çalıştırın.", Color.FromArgb(157, 112, 30));
            }
            else
            {
                var preferred = models.FirstOrDefault(model => string.Equals(model, selected, StringComparison.OrdinalIgnoreCase))
                                ?? models.FirstOrDefault(model => string.Equals(model, _settings.SelectedModel, StringComparison.OrdinalIgnoreCase))
                                ?? models[0];
                _modelBox.Text = preferred;
                _settings.SelectedModel = preferred;
                SetConnection("●  Bağlı", Palette.AccentDark);
                if (showFeedback)
                    SetFeedback($"{models.Count} yerel model bulundu.", Palette.AccentDark);
            }
            SaveSettings();
        }
        catch (ChatServiceException ex)
        {
            _updatingControls = true;
            if (_modelBox.Items.Count == 0)
                _modelBox.Items.Add(SuggestedModel);
            if (string.IsNullOrWhiteSpace(_modelBox.Text))
                _modelBox.Text = string.IsNullOrWhiteSpace(_settings.SelectedModel) ? SuggestedModel : _settings.SelectedModel;
            SetConnection("●  Ollama kapalı", Palette.Danger);
            if (showFeedback)
                SetFeedback(ex.Message, Palette.Danger);
        }
        finally
        {
            _updatingControls = false;
        }
    }

    private async Task OpenConnectionSettingsAsync()
    {
        using var dialog = new SettingsDialog(_settings.OllamaEndpoint);
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        _settings.OllamaEndpoint = dialog.Endpoint;
        _chatService.SetEndpoint(dialog.Endpoint);
        SaveSettings();
        await RefreshModelsAsync(showFeedback: true);
    }

    private void ProfileChanged()
    {
        if (_updatingControls || _profileBox.SelectedItem is not ChatProfile profile)
            return;
        _settings.ProfileId = profile.Id;
        SaveSettings();
    }

    private void StartNewConversation()
    {
        if (_isSending)
        {
            SetFeedback("Önce devam eden isteği durdurun veya tamamlanmasını bekleyin.", Palette.Danger);
            return;
        }

        if (_messages.Count > 0)
        {
            var result = MessageBox.Show(
                this,
                "Bu konuşma ve bu cihazdaki geçmiş silinecek. Devam edilsin mi?",
                "Yeni sohbet",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (result != DialogResult.Yes)
                return;
        }

        _messages.Clear();
        _dataStore.ClearConversation();
        RenderConversation();
        SetFeedback("Yeni bir sohbet için hazır.", Palette.Muted);
    }

    private void RenderConversation()
    {
        _messageFlow.SuspendLayout();
        _messageFlow.Controls.Clear();
        foreach (var message in _messages)
        {
            var bubble = new ChatMessageBubble(message)
            {
                Width = Math.Max(280, _messageFlow.ClientSize.Width - 65)
            };
            _messageFlow.Controls.Add(bubble);
        }
        _messageFlow.ResumeLayout(performLayout: true);
        _welcomePanel.Visible = _messages.Count == 0;
        _transcriptPanel.Visible = _messages.Count > 0;
        ScrollToBottom();
    }

    private void ResizeMessageRows()
    {
        var width = Math.Max(280, _messageFlow.ClientSize.Width - 66);
        foreach (Control control in _messageFlow.Controls)
            control.Width = width;
        ScrollToBottom();
    }

    private void ScrollToBottom()
    {
        if (_messageFlow.Controls.Count == 0 || IsDisposed || !IsHandleCreated)
            return;
        BeginInvoke(new Action(() => _messageFlow.ScrollControlIntoView(_messageFlow.Controls[^1])));
    }

    private void SaveConversation()
    {
        try { _dataStore.SaveConversation(_messages); }
        catch (IOException) { SetFeedback("Sohbet geçmişi bu cihazda kaydedilemedi.", Palette.Danger); }
        catch (UnauthorizedAccessException) { SetFeedback("Sohbet geçmişi kaydedilemedi: uygulama klasörüne erişim izni yok.", Palette.Danger); }
    }

    private void SaveSettings()
    {
        try { _dataStore.SaveSettings(_settings); }
        catch (IOException) { SetFeedback("Ayarlar bu cihazda kaydedilemedi.", Palette.Danger); }
        catch (UnauthorizedAccessException) { SetFeedback("Ayarlar kaydedilemedi: uygulama klasörüne erişim izni yok.", Palette.Danger); }
    }

    private void SetFeedback(string text, Color color)
    {
        if (_feedbackLabel is null || _feedbackLabel.IsDisposed)
            return;
        _feedbackLabel.Text = text;
        _feedbackLabel.ForeColor = color;
    }

    private void SetConnection(string text, Color color)
    {
        _connectionLabel.Text = text;
        _connectionLabel.ForeColor = color;
        _connectionLabel.BackColor = Color.FromArgb(246, 248, 250);
    }

    private void CreateMessageBoxPrompt(string prompt) => _composer.Text = prompt;

    private static Button CreateSidebarButton(string text, bool filled)
    {
        var button = new Button
        {
            Text = text,
            FlatStyle = FlatStyle.Flat,
            BackColor = filled ? Palette.Accent : Palette.Sidebar,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(14, 0, 8, 0),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = filled ? Palette.AccentDark : Color.FromArgb(34, 48, 59);
        return button;
    }

    private static Button CreateActionButton(string text, int width)
    {
        var button = new Button
        {
            Text = text,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            ForeColor = Palette.Ink,
            Font = new Font("Segoe UI", 8.5f),
            Size = new Size(width, 34),
            Margin = new Padding(0, 0, 8, 0),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderColor = Palette.Border;
        return button;
    }
}
