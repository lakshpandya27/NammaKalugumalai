using MongoDB.Bson.Serialization.Attributes;

namespace NammaKalugumalai.Api.Models;

[BsonIgnoreExtraElements]
public class Category
{
    [BsonId]
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? NameTamil { get; set; }
    public string? Icon { get; set; } = "🛍️";
    public string? ImageUrl { get; set; }
    public string? IconUrl { get; set; }
    public int? DisplayOrder { get; set; } = 0;
    public bool? IsActive { get; set; } = true;
    public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;
}