using YMH219.Chatbot.Models;

namespace YMH219.Chatbot.UI;

internal sealed class SettingsDialog : Form
{
    private readonly TextBox _endpointBox;

    public string Endpoint => _endpointBox.Text.Trim().TrimEnd('/');

    public SettingsDialog(string endpoint)
    {
        Text = "Bağlantı ayarları";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(520, 270);
        BackColor = Color.White;
        Font = new Font("Segoe UI", 10f);

        var heading = new Label
        {
            Text = "Yerel model bağlantısı",
            Font = new Font("Segoe UI Semibold", 17f, FontStyle.Bold),
            ForeColor = Palette.Ink,
            AutoSize = true,
            Location = new Point(28, 24)
        };
        var description = new Label
        {
            Text = "Kıvılcım Chat, Ollama ile yerel ağ bağlantısı kurar. Varsayılan adresi değiştirebilirsiniz.",
            ForeColor = Palette.Muted,
            AutoSize = false,
            Size = new Size(455, 42),
            Location = new Point(30, 65)
        };
        var endpointLabel = new Label
        {
            Text = "Ollama adresi",
            ForeColor = Palette.Ink,
            AutoSize = true,
            Location = new Point(30, 126)
        };
        _endpointBox = new TextBox
        {
            Text = endpoint,
            Font = new Font("Segoe UI", 10.5f),
            BorderStyle = BorderStyle.FixedSingle,
            Location = new Point(30, 151),
            Size = new Size(454, 32)
        };

        var cancel = new Button
        {
            Text = "Vazgeç",
            DialogResult = DialogResult.Cancel,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            ForeColor = Palette.Ink,
            Location = new Point(282, 207),
            Size = new Size(94, 38)
        };
        cancel.FlatAppearance.BorderColor = Palette.Border;
        var save = new Button
        {
            Text = "Kaydet",
            FlatStyle = FlatStyle.Flat,
            BackColor = Palette.Accent,
            ForeColor = Color.White,
            Location = new Point(390, 207),
            Size = new Size(94, 38)
        };
        save.FlatAppearance.BorderSize = 0;
        save.Click += (_, _) => SaveEndpoint();

        Controls.AddRange([heading, description, endpointLabel, _endpointBox, cancel, save]);
        AcceptButton = save;
        CancelButton = cancel;
    }

    private void SaveEndpoint()
    {
        if (!Uri.TryCreate(Endpoint, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https"))
        {
            MessageBox.Show(
                this,
                "Adres `http://` veya `https://` ile başlayan geçerli bir URL olmalıdır.",
                "Adres geçersiz",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            _endpointBox.Focus();
            return;
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}
