using System;
using System.Collections.Generic;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace NammaKalugumalai.Api.Models
{
    [BsonIgnoreExtraElements]
    public class Post
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        public string Title { get; set; } = string.Empty;
        public string TitleTamil { get; set; } = string.Empty;
        public string Category { get; set; } = "General";
        public string CategoryId { get; set; } = string.Empty;
        public string? MediaUrl { get; set; }
        public string? ImageUrl { get; set; }
        public string MediaType { get; set; } = "image";
        public string Caption { get; set; } = string.Empty;
        public List<PostItem> Items { get; set; } = new();
        public int LikesCount { get; set; } = 0;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    [BsonIgnoreExtraElements]
    public class PostItem
    {
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public List<string> Sizes { get; set; } = new();
    }
}