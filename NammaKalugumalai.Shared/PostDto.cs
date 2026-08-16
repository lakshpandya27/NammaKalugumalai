namespace NammaKalugumalai.Shared;

public class CommentDto
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = "Anonymous";
    public string? UserAvatar { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class LikeRequestDto
{
    public string UserId { get; set; } = string.Empty;
}

public class TaggedItemDto
{
    public string Name { get; set; } = string.Empty;
    public string? NameTamil { get; set; }
    public decimal Price { get; set; }
    public decimal? OriginalPrice { get; set; }
    public int PurchaseType { get; set; }
    public List<string> Sizes { get; set; } = new();
}

public class PostDto
{
    public string? Id { get; set; }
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