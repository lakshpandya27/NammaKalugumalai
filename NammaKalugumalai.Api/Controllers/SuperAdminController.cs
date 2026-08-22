using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using NammaKalugumalai.Api.Models;
using System.Text.Json;

namespace NammaKalugumalai.Api.Controllers;

[ApiController]
[Route("admin/api/users")]
public class SuperAdminController : ControllerBase
{
    private readonly IMongoDatabase _database;
    private readonly ILogger<SuperAdminController> _logger;

    public SuperAdminController(IMongoDatabase database, ILogger<SuperAdminController> logger)
    {
        _database = database;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllUsers()
    {
        try
        {
            var collection = _database.GetCollection<UserProfile>("UserProfiles");
            var users = await collection.Find(FilterDefinition<UserProfile>.Empty).ToListAsync();
            return Ok(users);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve users");
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpPatch("{id}/toggle-admin")]
    public async Task<IActionResult> ToggleAdminStatus(string id, [FromBody] JsonElement body)
    {
        try
        {
            if (!body.TryGetProperty("isAdmin", out var adminElement))
                return BadRequest(new { success = false, message = "isAdmin property missing." });

            bool makeAdmin = adminElement.GetBoolean();
            var collection = _database.GetCollection<BsonDocument>("UserProfiles");

            FilterDefinition<BsonDocument> filter;
            if (ObjectId.TryParse(id, out var objId))
            {
                filter = Builders<BsonDocument>.Filter.Or(
                    Builders<BsonDocument>.Filter.Eq("_id", objId),
                    Builders<BsonDocument>.Filter.Eq("_id", id)
                );
            }
            else
            {
                filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            }

            var update = Builders<BsonDocument>.Update
                .Set("IsAdmin", makeAdmin)
                .Set("UpdatedAt", DateTime.UtcNow);

            var result = await collection.UpdateOneAsync(filter, update);

            if (result.MatchedCount == 0)
                return NotFound(new { success = false, message = "User not found." });

            return Ok(new { success = true, message = "Admin status updated successfully." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update admin status");
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpPatch("{id}/upi")]
    public async Task<IActionResult> UpdateVendorUpi(string id, [FromBody] JsonElement body)
    {
        try
        {
            if (!body.TryGetProperty("upiId", out var upiElement))
                return BadRequest(new { success = false, message = "upiId property missing." });

            string upiId = upiElement.GetString() ?? string.Empty;
            var collection = _database.GetCollection<BsonDocument>("UserProfiles");

            FilterDefinition<BsonDocument> filter;
            if (ObjectId.TryParse(id, out var objId))
            {
                filter = Builders<BsonDocument>.Filter.Or(
                    Builders<BsonDocument>.Filter.Eq("_id", objId),
                    Builders<BsonDocument>.Filter.Eq("_id", id)
                );
            }
            else
            {
                filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            }

            var update = Builders<BsonDocument>.Update
                .Set("UpiId", upiId)
                .Set("UpdatedAt", DateTime.UtcNow);

            var result = await collection.UpdateOneAsync(filter, update);

            if (result.MatchedCount == 0)
                return NotFound(new { success = false, message = "User not found." });

            return Ok(new { success = true, message = "Vendor UPI ID updated." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update vendor UPI");
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }
}