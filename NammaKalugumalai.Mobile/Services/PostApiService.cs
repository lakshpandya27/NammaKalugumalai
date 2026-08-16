using System.Text.Json;
using System.Text.Json.Nodes;
using NammaKalugumalai.Shared;

namespace NammaKalugumalai.Mobile.Services;

public class PostApiService
{
    private readonly HttpClient _http;

    public static string ApiBaseUrl =>
        DeviceInfo.Platform == DevicePlatform.Android
            ? "http://10.0.2.2:5000/"
            : "http://localhost:5000/";

    public PostApiService(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<PostDto>> GetFeedPostsAsync()
    {
        try
        {
            var json = await _http.GetStringAsync("api/posts");
            if (string.IsNullOrWhiteSpace(json))
                return new List<PostDto>();

            var node = JsonNode.Parse(json);
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            if (node is JsonObject obj && obj.ContainsKey("items"))
            {
                var itemsJson = obj["items"]?.ToJsonString();
                if (!string.IsNullOrEmpty(itemsJson))
                {
                    return JsonSerializer.Deserialize<List<PostDto>>(itemsJson, options) ?? new List<PostDto>();
                }
            }
            else if (node is JsonArray)
            {
                return JsonSerializer.Deserialize<List<PostDto>>(json, options) ?? new List<PostDto>();
            }

            return new List<PostDto>();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PostApiService Error]: {ex.Message}");
            return new List<PostDto>();
        }
    }
}