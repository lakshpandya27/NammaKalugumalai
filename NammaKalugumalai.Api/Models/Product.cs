using MongoDB.Bson.Serialization.Attributes;

namespace NammaKalugumalai.Api.Models;

[BsonIgnoreExtraElements]
public class Product
{
    [BsonId]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string? NameTamil { get; set; }
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public decimal? OriginalPrice { get; set; }
    public string CategoryId { get; set; } = string.Empty;
    public string? CategoryName { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public List<string> Images { get; set; } = new();
    public List<string> ImageUrls { get; set; } = new();
    public List<string> Sizes { get; set; } = new();
    public List<string> AvailableSizes { get; set; } = new();
    public int Stock { get; set; } = 10;
    public bool IsAvailable { get; set; } = true;
    public bool IsInStock { get; set; } = true;
    public double AverageRating { get; set; } = 4.5;
    public int TotalReviews { get; set; } = 0;
    public int PurchaseType { get; set; } = 0;
    public string ContactPhone { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}