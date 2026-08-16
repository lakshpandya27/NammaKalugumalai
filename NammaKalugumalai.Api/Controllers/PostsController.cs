using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace NammaKalugumalai.Api.Controllers;

[ApiController]
[Route("api/posts")]
public class PostsController : ControllerBase
{
    private readonly IMongoCollection<PostDocument> _postsCollection;
    private readonly ILogger<PostsController> _logger;

    public PostsController(IMongoDatabase db, ILogger<PostsController> logger)
    {
        _postsCollection = db.GetCollection<PostDocument>("Posts");
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetPosts(
        [FromQuery] int page = 1,
        [FromQuery] int limit = 10,
        [FromQuery] string? category = null,
        [FromQuery] string? search = null)
    {
        page = Math.Max(page, 1);
        limit = Math.Clamp(limit, 1, 50);

        var builder = Builders<PostDocument>.Filter;
        var filter = builder.Empty;

        if (!string.IsNullOrWhiteSpace(category) && category != "All" && category != "அனைத்தும்")
        {
            filter &= builder.Eq(p => p.Category, category);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            filter &= (builder.Regex(p => p.Title, new BsonRegularExpression(search, "i")) |
                       builder.Regex(p => p.Caption, new BsonRegularExpression(search, "i")));
        }

        try
        {
            var totalCount = await _postsCollection.CountDocumentsAsync(filter);
            var posts = await _postsCollection.Find(filter)
                .SortByDescending(p => p.CreatedAt)
                .Skip((page - 1) * limit)
                .Limit(limit)
                .ToListAsync();

            return Ok(new
            {
                items = posts,
                totalCount,
                page,
                limit,
                hasMore = (page * limit) < totalCount
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning("MongoDB offline for GetPosts. Returning empty list: {Message}", ex.Message);
            
            // Return an empty, safe paginated object to prevent mobile crashes
            return Ok(new
            {
                items = new List<PostDocument>(),
                totalCount = 0,
                page,
                limit,
                hasMore = false
            });
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreatePost([FromBody] PostDocument post)
    {
        if (string.IsNullOrWhiteSpace(post.Title))
        {
            return BadRequest(new { success = false, message = "Title is required." });
        }

        post.Id = Guid.NewGuid().ToString();
        post.CreatedAt = DateTime.UtcNow;

        try
        {
            await _postsCollection.InsertOneAsync(post);
            return Ok(new { success = true, post });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to insert post.");
            return StatusCode(500, new { success = false, message = "Database error." });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeletePost(string id)
    {
        try
        {
            var result = await _postsCollection.DeleteOneAsync(p => p.Id == id);
            return Ok(new { success = result.DeletedCount > 0 });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete post.");
            return StatusCode(500, new { success = false, message = "Database error." });
        }
    }

    [HttpPost("{id}/like")]
    public async Task<IActionResult> LikePost(string id)
    {
        try
        {
            var update = Builders<PostDocument>.Update.Inc(p => p.LikesCount, 1);
            await _postsCollection.UpdateOneAsync(p => p.Id == id, update);
            return Ok(new { success = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to like post.");
            return StatusCode(500, new { success = false, message = "Database error." });
        }
    }
}

[BsonIgnoreExtraElements]
public class PostDocument
{
    [BsonId]
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? TitleTamil { get; set; }
    public string Category { get; set; } = "General";
    public string MediaUrl { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public string MediaType { get; set; } = "image";
    public string? Caption { get; set; }
    public List<MarketItemDto> Items { get; set; } = new();
    public int LikesCount { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

[BsonIgnoreExtraElements]
public class MarketItemDto
{
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public List<string> Sizes { get; set; } = new();
}