using System.Text;
using System.Text.Json;

namespace NammaKalugumalai.Api.Services;

public interface IWhatsAppService
{
    Task<bool> SendOtpAsync(string recipientPhone, string otpCode);
}

public class WhatsAppService : IWhatsAppService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<WhatsAppService> _logger;

    public WhatsAppService(HttpClient httpClient, ILogger<WhatsAppService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<bool> SendOtpAsync(string recipientPhone, string otpCode)
    {
        var formattedMessage = $"👑 *நம்ம கழுகுமலை (Namma Kalugumalai)*\n\nYour OTP Verification Code is: *{otpCode}*\nValid for 5 minutes.";
        _logger.LogInformation("🔑 OTP generated for {Phone}: {Otp}", recipientPhone, otpCode);

        // Fire-and-forget dispatch to the WhatsApp bot process so the API never blocks or cancels on bot latency
        _ = Task.Run(async () =>
        {
            try
            {
                var payload = new 
                { 
                    phone = recipientPhone, 
                    otp = otpCode,
                    message = formattedMessage 
                };
                
                var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync("http://localhost:5001/send-otp", content);
                if (!response.IsSuccessStatusCode)
                {
                    await _httpClient.PostAsync("http://localhost:5001/send-message", content);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning("[WhatsAppBot Dispatch] Bot on 5001 not ready or slow ({Message}). Dev OTP remains active.", ex.Message);
            }
        });

        // Always return true immediately so the user can enter the Dev OTP
        return await Task.FromResult(true);
    }
}