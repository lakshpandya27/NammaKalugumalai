using System.Text;
using System.Text.Json;

namespace NammaKalugumalai.Api.Services;

public interface IExpoNotificationService
{
    Task<bool> SendPushNotificationAsync(string? pushToken, string title, string body, object? data = null);
}

public class ExpoNotificationService : IExpoNotificationService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ExpoNotificationService> _logger;

    public ExpoNotificationService(HttpClient httpClient, ILogger<ExpoNotificationService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<bool> SendPushNotificationAsync(string? pushToken, string title, string body, object? data = null)
    {
        if (string.IsNullOrWhiteSpace(pushToken) || !pushToken.StartsWith("ExponentPushToken"))
        {
            _logger.LogInformation($"[PUSH] Skipped: No valid Expo Push Token for user.");
            return false;
        }

        try
        {
            var payload = new
            {
                to = pushToken,
                sound = "default",
                title = title,
                body = body,
                data = data ?? new { }
            };

            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync("https://exp.host/--/api/v2/push/send", content);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation($"[PUSH SENT] Successfully dispatched to {pushToken}");
                return true;
            }

            var responseBody = await response.Content.ReadAsStringAsync();
            _logger.LogWarning($"[PUSH FAILED] Expo returned status {response.StatusCode}: {responseBody}");
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"[PUSH ERROR] Failed to send notification: {ex.Message}");
            return false;
        }
    }
}