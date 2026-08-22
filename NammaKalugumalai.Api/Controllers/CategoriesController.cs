using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using NammaKalugumalai.Api.Models;

namespace NammaKalugumalai.Api.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController : ControllerBase
{
    private readonly IMongoCollection<Category> _categories;
    private readonly ILogger<CategoriesController> _logger;

    public CategoriesController(IMongoDatabase db, ILogger<CategoriesController> logger)
    {
        _categories = db.GetCollection<Category>("Categories");
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetCategories()
    {
        try
        {
            var categories = await _categories.Find(_ => true).ToListAsync();

            // If the database is empty, seed it with our perfect defaults!
            if (categories.Count == 0)
            {
                var fallbackCategories = new List<Category>
                {
                    new() { Id = Guid.NewGuid().ToString(), Name = "General", NameTamil = "பொதுவானவை", Icon = "🏛️", IsActive = true, CreatedAt = DateTime.UtcNow },
                    new() { Id = Guid.NewGuid().ToString(), Name = "Men Fashion", NameTamil = "ஆண்கள் ஆடை", Icon = "👕", IsActive = true, CreatedAt = DateTime.UtcNow },
                    new() { Id = Guid.NewGuid().ToString(), Name = "Women Fashion", NameTamil = "பெண்கள் ஆடை", Icon = "👗", IsActive = true, CreatedAt = DateTime.UtcNow },
                    new() { Id = Guid.NewGuid().ToString(), Name = "Textiles", NameTamil = "துணிகள்", Icon = "🛍️", IsActive = true, CreatedAt = DateTime.UtcNow },
                    new() { Id = Guid.NewGuid().ToString(), Name = "Groceries", NameTamil = "மளிகை", Icon = "🌾", IsActive = true, CreatedAt = DateTime.UtcNow },
                    new() { Id = Guid.NewGuid().ToString(), Name = "Services", NameTamil = "சேவைகள்", Icon = "🛠️", IsActive = true, CreatedAt = DateTime.UtcNow },
                    new() { Id = Guid.NewGuid().ToString(), Name = "Temple News", NameTamil = "கோவில் செய்திகள்", Icon = "🛕", IsActive = true, CreatedAt = DateTime.UtcNow }
                };

                await _categories.InsertManyAsync(fallbackCategories);
                return Ok(fallbackCategories);
            }

            return Ok(categories);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("MongoDB connection unavailable for categories; returning error: {Message}", ex.Message);
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateCategory([FromBody] Category category)
    {
        if (string.IsNullOrWhiteSpace(category.Name))
        {
            return BadRequest(new { success = false, message = "Category name is required." });
        }

        if (string.IsNullOrWhiteSpace(category.Id))
        {
            category.Id = Guid.NewGuid().ToString();
        }

        category.IsActive = true;
        category.CreatedAt = DateTime.UtcNow;

        try
        {
            await _categories.InsertOneAsync(category);
            return Ok(new { success = true, category });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCategory(string id)
    {
        try
        {
            var result = await _categories.DeleteOneAsync(c => c.Id == id);
            return Ok(new { success = result.DeletedCount > 0 });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }
}