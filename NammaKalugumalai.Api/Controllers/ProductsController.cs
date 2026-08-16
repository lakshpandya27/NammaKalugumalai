using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using NammaKalugumalai.Api.Models;
using NammaKalugumalai.Shared;

namespace NammaKalugumalai.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IMongoCollection<Product> _productsCollection;

    public ProductsController(IMongoDatabase database)
    {
        _productsCollection = database.GetCollection<Product>("Products");
    }

    [HttpGet]
    public async Task<ActionResult<List<ProductDto>>> GetAll([FromQuery] string? search, [FromQuery] string? categoryId)
    {
        var builder = Builders<Product>.Filter;
        var filter = builder.Empty;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var regex = new BsonRegularExpression(search.Trim(), "i");
            filter &= builder.Or(
                builder.Regex(p => p.Name, regex),
                builder.Regex(p => p.NameTamil, regex),
                builder.Regex(p => p.Description, regex)
            );
        }

        if (!string.IsNullOrWhiteSpace(categoryId) && categoryId != "All")
        {
            filter &= builder.Eq(p => p.CategoryId, categoryId);
        }

        var list = await _productsCollection.Find(filter).SortByDescending(p => p.CreatedAt).ToListAsync();
        return Ok(list.Select(p => new ProductDto
        {
            Id = p.Id,
            Name = p.Name,
            NameTamil = p.NameTamil,
            Description = p.Description,
            Price = p.Price,
            OriginalPrice = p.OriginalPrice,
            CategoryId = p.CategoryId,
            CategoryName = p.CategoryName,
            ImageUrl = p.ImageUrl,
            Images = p.Images,
            Sizes = p.Sizes,
            Stock = p.Stock,
            IsAvailable = p.IsAvailable,
            CreatedAt = p.CreatedAt
        }));
    }

    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create([FromBody] ProductDto dto)
    {
        var prod = new Product
        {
            Id = Guid.NewGuid().ToString(),
            Name = dto.Name,
            NameTamil = dto.NameTamil,
            Description = dto.Description,
            Price = dto.Price,
            OriginalPrice = dto.OriginalPrice,
            CategoryId = dto.CategoryId,
            CategoryName = dto.CategoryName,
            ImageUrl = dto.ImageUrl,
            Images = dto.Images ?? new(),
            Sizes = dto.Sizes ?? new(),
            Stock = dto.Stock,
            IsAvailable = dto.IsAvailable,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        await _productsCollection.InsertOneAsync(prod);
        dto.Id = prod.Id;
        return Ok(dto);
    }
}