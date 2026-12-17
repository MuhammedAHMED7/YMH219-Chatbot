namespace YMH219.Chatbot.Models;

public sealed class AppSettings
{
    public string OllamaEndpoint { get; set; } = "http://localhost:11434";
    public string SelectedModel { get; set; } = "llama3.2:3b";
    public string ProfileId { get; set; } = "study";
}
