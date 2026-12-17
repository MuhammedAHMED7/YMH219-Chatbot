using YMH219.Chatbot.Models;

namespace YMH219.Chatbot.UI;

internal sealed class ChatMessageBubble : UserControl
{
    private readonly Panel _card;
    private readonly Label _heading;
    private readonly RichTextBox _content;
    private readonly bool _isUser;

    public ChatMessageBubble(ChatMessage message)
    {
        _isUser = message.Role == "user";
        BackColor = Palette.Canvas;
        Margin = new Padding(0, 0, 0, 12);
        Height = 82;
        MinimumSize = new Size(260, 82);

        _card = new Panel
        {
            BackColor = _isUser ? Palette.AccentLight : Color.White,
            Padding = new Padding(16, 11, 16, 13)
        };
        _heading = new Label
        {
            AutoSize = false,
            Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold),
            ForeColor = _isUser ? Palette.AccentDark : Palette.Muted,
            Text = $"{(_isUser ? "SEN" : "KIVILCIM AI")}  ·  {message.CreatedAt.ToLocalTime():HH:mm}",
            TextAlign = ContentAlignment.MiddleLeft
        };
        _content = new RichTextBox
        {
            BorderStyle = BorderStyle.None,
            DetectUrls = true,
            ReadOnly = true,
            ScrollBars = RichTextBoxScrollBars.Vertical,
            WordWrap = true,
            BackColor = _card.BackColor,
            ForeColor = Palette.Ink,
            Font = new Font("Segoe UI", 10.5f),
            Text = message.Content,
            TabStop = false
        };

        _card.Controls.Add(_content);
        _card.Controls.Add(_heading);
        Controls.Add(_card);
        Resize += (_, _) => LayoutBubble();
        LayoutBubble();
    }

    private void LayoutBubble()
    {
        if (Width <= 0)
            return;

        var availableWidth = Math.Max(230, Width - 18);
        var cardWidth = Math.Min(820, availableWidth);
        var textWidth = Math.Max(190, cardWidth - 34);
        var measured = TextRenderer.MeasureText(
            _content.Text.Length == 0 ? " " : _content.Text,
            _content.Font,
            new Size(textWidth, 5000),
            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding);
        var textHeight = Math.Max(22, measured.Height + 5);
        var headingHeight = 22;
        var contentHeight = Math.Min(2500, textHeight);
        var cardHeight = headingHeight + contentHeight + 30;

        Height = cardHeight + 4;
        _card.SetBounds(_isUser ? Width - cardWidth : 0, 0, cardWidth, cardHeight);
        _heading.SetBounds(16, 9, cardWidth - 32, headingHeight);
        _content.SetBounds(16, headingHeight + 7, cardWidth - 32, contentHeight);
    }
}
