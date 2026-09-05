using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Text.Json.Serialization;

namespace NammaKalugumalai.Api.Models;

[BsonIgnoreExtraElements]
public class UserProfile
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [BsonElement("Name")]
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [BsonElement("Phone")]
    [JsonPropertyName("phone")]
    public string Phone { get; set; } = string.Empty;

    [BsonElement("Location")]
    [JsonPropertyName("location")]
    public string Location { get; set; } = string.Empty;

    [BsonElement("AvatarUrl")]
    [JsonPropertyName("avatarUrl")]
    public string AvatarUrl { get; set; } = string.Empty;

    [BsonElement("PushToken")]
    [JsonPropertyName("pushToken")]
    public string? PushToken { get; set; }

    [BsonIgnore]
    [JsonPropertyName("isAdmin")]
    public bool IsAdmin { get; set; }

    [BsonElement("IsAdmin")]
    [System.Text.Json.Serialization.JsonIgnore]
    public BsonValue? IsAdminBson
    {
        get => new BsonBoolean(IsAdmin);
        set
        {
            if (value == null) { IsAdmin = false; return; }
            if (value.IsBoolean) { IsAdmin = value.AsBoolean; }
            else if (value.IsString) { IsAdmin = bool.TryParse(value.AsString, out var b) && b; }
            else if (value.IsInt32) { IsAdmin = value.AsInt32 == 1; }
            else { IsAdmin = false; }
        }
    }

    [BsonElement("UpiId")]
    [JsonPropertyName("upiId")]
    public string? UpiId { get; set; }

        [BsonElement("StreetAddress")]
    [JsonPropertyName("streetAddress")]
    public string? StreetAddress { get; set; }

    [BsonElement("Landmark")]
    [JsonPropertyName("landmark")]
    public string? Landmark { get; set; }

    [BsonElement("City")]
    [JsonPropertyName("city")]
    public string? City { get; set; }

    [BsonElement("Pincode")]
    [JsonPropertyName("pincode")]
    public string? Pincode { get; set; }

    [BsonElement("UpdatedAt")]
    [JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}