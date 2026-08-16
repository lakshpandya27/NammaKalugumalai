using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using NammaKalugumalai.Api.Models;
using NammaKalugumalai.Shared;

namespace NammaKalugumalai.Api.Controllers;

public class UpdatePushTokenDto
{
    public string PushToken { get; set; } = string.Empty;
}

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IMongoCollection<UserProfile> _users;

    public UsersController(IMongoDatabase db)
    {
        _users = db.GetCollection<UserProfile>("UserProfiles");
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<UserProfileDto>> GetUser(string id)
    {
        var u = await _users.Find(x => x.Id == id).FirstOrDefaultAsync();
        return u == null ? NotFound() : Ok(new UserProfileDto
        {
            Id = u.Id,
            Name = u.Name,
            Phone = u.Phone,
            Location = u.Location,
            PushToken = u.PushToken,
            IsAdmin = u.IsAdmin,
            UpdatedAt = u.UpdatedAt
        });
    }

    [HttpPost]
    public async Task<IActionResult> SaveUser([FromBody] UserProfileDto dto)
    {
        var profile = new UserProfile
        {
            Id = dto.Id,
            Name = dto.Name,
            Phone = dto.Phone,
            Location = dto.Location,
            AvatarUrl = dto.AvatarUrl,
            PushToken = dto.PushToken,
            IsAdmin = dto.IsAdmin,
            UpdatedAt = DateTime.UtcNow
        };
        await _users.ReplaceOneAsync(u => u.Id == dto.Id, profile, new ReplaceOptions { IsUpsert = true });
        return Ok(profile);
    }

    [HttpPost("{id}/push-token")]
    public async Task<IActionResult> UpdatePushToken(string id, [FromBody] UpdatePushTokenDto req)
    {
        if (string.IsNullOrWhiteSpace(req.PushToken)) return BadRequest("Push token is required.");

        var update = Builders<UserProfile>.Update.Set(u => u.PushToken, req.PushToken.Trim());
        var result = await _users.UpdateOneAsync(u => u.Id == id, update);

        return result.MatchedCount > 0 ? Ok(new { success = true }) : NotFound();
    }
}