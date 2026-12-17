using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using YMH219.Chatbot.Models;

namespace YMH219.Chatbot.Services;

public sealed class OllamaChatService : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _httpClient = new()
    {
        Timeout = TimeSpan.FromMinutes(3)
    };

    private string _endpoint;

    public OllamaChatService(string endpoint)
    {
        _endpoint = NormalizeEndpoint(endpoint);
    }

    public void SetEndpoint(string endpoint) => _endpoint = NormalizeEndpoint(endpoint);

    public async Task<IReadOnlyList<string>> GetInstalledModelsAsync(CancellationToken cancellationToken = default)
    {
        using var response = await ExecuteHttpAsync(
            () => _httpClient.GetAsync($"{_endpoint}/api/tags", cancellationToken), cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
            throw MakeServiceException(response.StatusCode, body);

        try
        {
            using var document = JsonDocument.Parse(body);
            if (!document.RootElement.TryGetProperty("models", out var models)
                || models.ValueKind != JsonValueKind.Array)
            {
                throw new ChatServiceException("Ollama yanıtı beklenen model listesini içermiyor.");
            }

            return models.EnumerateArray()
                .Select(model => model.TryGetProperty("name", out var name) ? name.GetString() : null)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
        catch (JsonException ex)
        {
            throw new ChatServiceException("Ollama model listesini okuyamadım. Ollama hizmetinin çalıştığını kontrol edin.", ex);
        }
        catch (InvalidOperationException ex)
        {
            throw new ChatServiceException("Ollama model listesi beklenen biçimde değil.", ex);
        }
    }

    public async Task<string> SendAsync(
        string model,
        string systemPrompt,
        IReadOnlyList<ChatMessage> conversation,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(model))
            throw new ChatServiceException("Önce kullanılacak bir model adı seçin.");

        var messages = new List<OllamaMessage>
        {
            new("system", systemPrompt)
        };
        messages.AddRange(conversation
            .TakeLast(80)
            .Where(message => message.Role is "user" or "assistant")
            .Select(message => new OllamaMessage(message.Role, message.Content)));

        using var response = await ExecuteHttpAsync(
            () => _httpClient.PostAsJsonAsync(
                $"{_endpoint}/api/chat",
                new OllamaChatRequest(model.Trim(), messages, Stream: false),
                JsonOptions,
                cancellationToken),
            cancellationToken);

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw MakeServiceException(response.StatusCode, body, model);

        try
        {
            using var document = JsonDocument.Parse(body);
            var content = document.RootElement
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            if (string.IsNullOrWhiteSpace(content))
                throw new ChatServiceException("Model boş yanıt verdi. Bir kez daha deneyin veya başka bir model seçin.");

            return content.Trim();
        }
        catch (JsonException ex)
        {
            throw new ChatServiceException("Ollama yanıtı okunamadı. Modelin API uyumluluğunu kontrol edin.", ex);
        }
        catch (KeyNotFoundException ex)
        {
            throw new ChatServiceException("Ollama yanıtında beklenen mesaj alanı bulunamadı.", ex);
        }
        catch (InvalidOperationException ex)
        {
            throw new ChatServiceException("Ollama yanıtındaki mesaj alanı geçersiz.", ex);
        }
    }

    private static ChatServiceException MakeServiceException(HttpStatusCode statusCode, string body, string? model = null)
    {
        string? providerMessage = null;
        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.TryGetProperty("error", out var error))
                providerMessage = error.GetString();
        }
        catch (JsonException)
        {
            // The HTTP status still gives us enough information to show a useful message.
        }

        if ((providerMessage?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true
             || providerMessage?.Contains("model", StringComparison.OrdinalIgnoreCase) == true)
            && (int)statusCode == 404)
        {
            return new ChatServiceException(
                $"'{model}' modeli Ollama'da bulunamadı. PowerShell'de `ollama pull {model}` komutunu çalıştırıp modelleri yenileyin.");
        }

        if (statusCode == HttpStatusCode.NotFound)
            return new ChatServiceException("Ollama uç noktası bulunamadı. Ayarlardaki adresi kontrol edin.");

        if ((int)statusCode == 429)
            return new ChatServiceException("Ollama isteği yoğunluk nedeniyle reddetti. Birkaç saniye sonra yeniden deneyin.");

        var detail = string.IsNullOrWhiteSpace(providerMessage)
            ? $"HTTP {(int)statusCode} ({statusCode})"
            : providerMessage;
        return new ChatServiceException($"Ollama isteği tamamlanamadı: {detail}");
    }

    private static async Task<HttpResponseMessage> ExecuteHttpAsync(
        Func<Task<HttpResponseMessage>> request,
        CancellationToken cancellationToken)
    {
        try
        {
            return await request();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (TaskCanceledException ex)
        {
            throw new ChatServiceException("Ollama isteği zaman aşımına uğradı. Modelin yüklenmesi için biraz bekleyip tekrar deneyin.", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new ChatServiceException(
                "Ollama hizmetine ulaşılamadı. Ollama'nın açık olduğunu ve ayarlardaki adresin doğru olduğunu kontrol edin.", ex);
        }
    }

    private static string NormalizeEndpoint(string endpoint)
    {
        if (string.IsNullOrWhiteSpace(endpoint))
            throw new ArgumentException("Ollama adresi boş bırakılamaz.", nameof(endpoint));

        var value = endpoint.Trim().TrimEnd('/');
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https"))
        {
            throw new ArgumentException("Ollama adresi geçerli bir http:// veya https:// adresi olmalıdır.", nameof(endpoint));
        }

        return uri.ToString().TrimEnd('/');
    }

    public void Dispose() => _httpClient.Dispose();

    private sealed record OllamaChatRequest(string Model, IReadOnlyList<OllamaMessage> Messages, bool Stream);
    private sealed record OllamaMessage(string Role, string Content);
}

public sealed class ChatServiceException : Exception
{
    public ChatServiceException(string message) : base(message) { }
    public ChatServiceException(string message, Exception innerException) : base(message, innerException) { }
}
