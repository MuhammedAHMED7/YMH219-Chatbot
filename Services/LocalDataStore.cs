using System.Text.Json;
using YMH219.Chatbot.Models;

namespace YMH219.Chatbot.Services;

public sealed class LocalDataStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly string _directory = Environment.GetEnvironmentVariable("YMH219_CHATBOT_DATA_DIR") is { Length: > 0 } overridePath
        ? Path.GetFullPath(overridePath)
        : Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FiratAI",
            "KivilcimChat");

    private string SettingsPath => Path.Combine(_directory, "settings.json");
    private string ConversationPath => Path.Combine(_directory, "conversation.json");

    public AppSettings LoadSettings()
    {
        try
        {
            if (!File.Exists(SettingsPath))
                return new AppSettings();

            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath), JsonOptions)
                   ?? new AppSettings();
        }
        catch (IOException)
        {
            return new AppSettings();
        }
        catch (JsonException)
        {
            return new AppSettings();
        }
        catch (UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }

    public void SaveSettings(AppSettings settings)
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, JsonOptions));
    }

    public List<ChatMessage> LoadConversation()
    {
        try
        {
            if (!File.Exists(ConversationPath))
                return [];

            return JsonSerializer.Deserialize<List<ChatMessage>>(File.ReadAllText(ConversationPath), JsonOptions)
                   ?? [];
        }
        catch (IOException)
        {
            return [];
        }
        catch (JsonException)
        {
            return [];
        }
        catch (UnauthorizedAccessException)
        {
            return [];
        }
    }

    public void SaveConversation(IReadOnlyCollection<ChatMessage> messages)
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(ConversationPath, JsonSerializer.Serialize(messages, JsonOptions));
    }

    public void ClearConversation()
    {
        if (File.Exists(ConversationPath))
            File.Delete(ConversationPath);
    }
}
