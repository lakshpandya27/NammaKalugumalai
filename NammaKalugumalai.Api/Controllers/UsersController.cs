using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using NammaKalugumalai.Api.Models;
using NammaKalugumalai.Shared;
using NammaKalugumalai.Api.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace NammaKalugumalai.Api.Controllers;

public class UpdatePushTokenDto
{
    public string PushToken { get; set; } = string.Empty;
}

public class OtpRequestDto
{
    public string Phone { get; set; } = string.Empty;
    public string? Name { get; set; }
}

public class OtpVerifyDto
{
    public string Phone { get; set; } = string.Empty;
    public string OtpCode { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string? StreetAddress { get; set; }
    public string? Landmark { get; set; }
    public string? City { get; set; }
    public string? Pincode { get; set; }
}

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IMongoCollection<UserProfile> _users;
    private readonly IWhatsAppService _whatsappService;

    // Temporary in-memory store for OTPs (Phone -> [OTP Code, Expiration Time])
    private static readonly Dictionary<string, (string Code, DateTime Expiry)> _otpCache = new();

    public UsersController(IMongoDatabase db, IWhatsAppService whatsappService)
    {
        _users = db.GetCollection<UserProfile>("UserProfiles");
        _whatsappService = whatsappService;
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
            StreetAddress = u.StreetAddress,
            Landmark = u.Landmark,
            City = u.City,
            Pincode = u.Pincode,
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
            StreetAddress = dto.StreetAddress,
            Landmark = dto.Landmark,
            City = dto.City,
            Pincode = dto.Pincode,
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

    [HttpPost("request-otp")]
    public async Task<IActionResult> RequestOtp([FromBody] OtpRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Phone)) return BadRequest(new { message = "Phone is required." });

        string otpCode = new Random().Next(100000, 999999).ToString();
        _otpCache[dto.Phone] = (otpCode, DateTime.UtcNow.AddMinutes(5));

        Console.WriteLine($"\n========================================");
        Console.WriteLine($" 📩 NEW OTP REQUEST via WHATSAPP");
        Console.WriteLine($" Phone: {dto.Phone}");
        Console.WriteLine($" OTP CODE: {otpCode}");
        Console.WriteLine($"========================================\n");

        await _whatsappService.SendOtpAsync(dto.Phone, otpCode);
        return Ok(new { 
            success = true, 
            message = "OTP sent via WhatsApp!", 
            debugOtp = otpCode 
        });
    }

    [HttpPost("verify-otp")]
    public async Task<IActionResult> VerifyOtp([FromBody] OtpVerifyDto dto)
    {
        if (!_otpCache.TryGetValue(dto.Phone, out var cacheEntry))
            return BadRequest(new { message = "No OTP requested for this number." });

        if (cacheEntry.Expiry < DateTime.UtcNow)
        {
            _otpCache.Remove(dto.Phone);
            return BadRequest(new { message = "OTP has expired. Please request a new one." });
        }

        if (cacheEntry.Code != dto.OtpCode)
            return BadRequest(new { message = "Invalid OTP code." });

        _otpCache.Remove(dto.Phone);

        var user = await _users.Find(x => x.Phone == dto.Phone).FirstOrDefaultAsync();
        if (user == null)
        {
            user = new UserProfile
            {
                Id = MongoDB.Bson.ObjectId.GenerateNewId().ToString(),
                Phone = dto.Phone,
                Name = string.IsNullOrWhiteSpace(dto.Name) ? "Namma Resident" : dto.Name,
                StreetAddress = dto.StreetAddress,
                Landmark = dto.Landmark,
                City = dto.City,
                Pincode = dto.Pincode,
                IsAdmin = dto.Phone == "9345867601",
                UpdatedAt = DateTime.UtcNow
            };
            await _users.InsertOneAsync(user);
        }
        else
        {
            user.Name = string.IsNullOrWhiteSpace(dto.Name) ? user.Name : dto.Name;
            if (!string.IsNullOrWhiteSpace(dto.StreetAddress)) user.StreetAddress = dto.StreetAddress;
            if (!string.IsNullOrWhiteSpace(dto.Landmark)) user.Landmark = dto.Landmark;
            if (!string.IsNullOrWhiteSpace(dto.City)) user.City = dto.City;
            if (!string.IsNullOrWhiteSpace(dto.Pincode)) user.Pincode = dto.Pincode;
            user.UpdatedAt = DateTime.UtcNow;

            var updateDef = Builders<UserProfile>.Update
                .Set(u => u.Name, user.Name)
                .Set(u => u.StreetAddress, user.StreetAddress)
                .Set(u => u.Landmark, user.Landmark)
                .Set(u => u.City, user.City)
                .Set(u => u.Pincode, user.Pincode)
                .Set(u => u.UpdatedAt, DateTime.UtcNow);

            await _users.UpdateOneAsync(u => u.Id == user.Id, updateDef);
        }

        var userDto = new UserProfileDto
        {
            Id = user.Id,
            Name = user.Name,
            Phone = user.Phone,
            Location = user.Location,
            StreetAddress = user.StreetAddress,
            Landmark = user.Landmark,
            City = user.City,
            Pincode = user.Pincode,
            IsAdmin = user.IsAdmin
        };

        return Ok(new { success = true, user = userDto });
    }
}