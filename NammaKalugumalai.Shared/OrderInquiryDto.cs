namespace NammaKalugumalai.Shared;

public class OrderInquiryDto
{
    public string? Id { get; set; }
    public string PostId { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string? SelectedSize { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string UserPhone { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public string PaymentMethod { get; set; } = "UPI";
    public string PaymentStatus { get; set; } = "Pending";
    public string? UtrNumber { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class SubmitUtrDto
{
    public string UtrNumber { get; set; } = string.Empty;
}

public class UpdateOrderStatusDto
{
    public string Status { get; set; } = "Pending";
}