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
        var fallbackCategories = new List<Category>
        {
            new() { Id = "cat-1", Name = "General", NameTamil = "பொதுவானவை", Icon = "🏛️", IsActive = true },
            new() { Id = "cat-2", Name = "Men Fashion", NameTamil = "ஆண்கள் ஆடை", Icon = "👕", IsActive = true },
            new() { Id = "cat-3", Name = "Textiles", NameTamil = "துணிகள்", Icon = "🛍️", IsActive = true },
            new() { Id = "cat-4", Name = "Groceries", NameTamil = "மளிகை", Icon = "🌾", IsActive = true },
            new() { Id = "cat-5", Name = "Services", NameTamil = "சேவைகள்", Icon = "🛠️", IsActive = true },
            new() { Id = "cat-6", Name = "Temple News", NameTamil = "கோவில் செய்திகள்", Icon = "🛕", IsActive = true }
        };

        try
        {
            // Removed the manual CancellationTokenSource to prevent VS debugger breaks
            var categories = await _categories.Find(_ => true).ToListAsync();
            return Ok(categories.Count > 0 ? categories : fallbackCategories);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("MongoDB connection unavailable for categories; returning defaults: {Message}", ex.Message);
            return Ok(fallbackCategories);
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