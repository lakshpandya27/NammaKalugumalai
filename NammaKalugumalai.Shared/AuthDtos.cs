namespace NammaKalugumalai.Shared;

public class SendOtpRequestDto
{
    public string Phone { get; set; } = string.Empty;
    public string? AppHash { get; set; }
}

public class SendOtpResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? DevOtp { get; set; }
}

public class VerifyOtpRequestDto
{
    public string Phone { get; set; } = string.Empty;
    public string Otp { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string? Location { get; set; }
    public string? AvatarUrl { get; set; }
}

public class AuthResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public UserProfileDto? User { get; set; }
}