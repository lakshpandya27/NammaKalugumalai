using MongoDB.Bson.Serialization.Attributes;
using NammaKalugumalai.Shared;

namespace NammaKalugumalai.Api.Models;

[BsonIgnoreExtraElements]
public class Post
{
    [BsonId]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = string.Empty;
    public string? TitleTamil { get; set; }
    public string? Category { get; set; }
    public string? CategoryId { get; set; }
    public string? Caption { get; set; }
    public string MediaUrl { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<TaggedItemDto> Items { get; set; } = new();
    public List<string> LikedByUserIds { get; set; } = new();
    public List<CommentDto> Comments { get; set; } = new();
}