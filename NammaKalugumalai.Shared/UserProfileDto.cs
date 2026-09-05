namespace NammaKalugumalai.Shared;

public class UserProfileDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string AvatarUrl { get; set; } = string.Empty;
    public string? PushToken { get; set; }
    public bool IsAdmin { get; set; } = false;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string? StreetAddress { get; set; }
    public string? Landmark { get; set; }
    public string? City { get; set; }
    public string? Pincode { get; set; }
}