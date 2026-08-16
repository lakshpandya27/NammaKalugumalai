using MongoDB.Bson.Serialization.Attributes;

namespace NammaKalugumalai.Api.Models;

[BsonIgnoreExtraElements]
public class UserProfile
{
    [BsonId]
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string AvatarUrl { get; set; } = string.Empty;
    public string? PushToken { get; set; }
    public bool IsAdmin { get; set; } = false;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}