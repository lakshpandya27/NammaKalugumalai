using MongoDB.Bson.Serialization.Attributes;

namespace NammaKalugumalai.Api.Models;

[BsonIgnoreExtraElements]
public class OtpRecord
{
    [BsonId]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Phone { get; set; } = string.Empty;
    public string OtpCode { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddMinutes(5);
    public bool IsUsed { get; set; } = false;
}