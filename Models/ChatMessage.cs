namespace YMH219.Chatbot.Models;

public sealed class ChatMessage
{
    public string Role { get; set; } = "user";
    public string Content { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.Now;

    public static ChatMessage User(string content) => new()
    {
        Role = "user",
        Content = content,
        CreatedAt = DateTimeOffset.Now
    };

    public static ChatMessage Assistant(string content) => new()
    {
        Role = "assistant",
        Content = content,
        CreatedAt = DateTimeOffset.Now
    };
}
