using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using NammaKalugumalai.Api.Models;
using NammaKalugumalai.Api.Services;
using NammaKalugumalai.Shared;

namespace NammaKalugumalai.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IMongoCollection<OrderInquiry> _orders;
    private readonly IMongoCollection<UserProfile> _users;
    private readonly IExpoNotificationService _pushService;

    public OrdersController(IMongoDatabase db, IExpoNotificationService pushService)
    {
        _orders = db.GetCollection<OrderInquiry>("Orders");
        _users = db.GetCollection<UserProfile>("Users");
        _pushService = pushService;
    }

    [HttpGet]
    public async Task<ActionResult<List<OrderInquiry>>> GetAll(
        [FromQuery] string? status, 
        [FromQuery] string? search,
        [FromQuery] string? phone)
    {
        var filter = Builders<OrderInquiry>.Filter.Empty;
        
        if (!string.IsNullOrWhiteSpace(status) && status != "All")
            filter &= Builders<OrderInquiry>.Filter.Eq(o => o.Status, status);

        if (!string.IsNullOrWhiteSpace(phone))
            filter &= Builders<OrderInquiry>.Filter.Eq(o => o.UserPhone, phone.Trim());

        if (!string.IsNullOrWhiteSpace(search))
        {
            filter &= Builders<OrderInquiry>.Filter.Or(
                Builders<OrderInquiry>.Filter.Regex(o => o.UserName, new BsonRegularExpression(search, "i")),
                Builders<OrderInquiry>.Filter.Regex(o => o.UserPhone, new BsonRegularExpression(search, "i")),
                Builders<OrderInquiry>.Filter.Regex(o => o.ItemName, new BsonRegularExpression(search, "i")),
                Builders<OrderInquiry>.Filter.Regex(o => o.UtrNumber, new BsonRegularExpression(search, "i"))
            );
        }

        var list = await _orders.Find(filter).SortByDescending(o => o.CreatedAt).ToListAsync();
        return Ok(list);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<OrderInquiry>> GetById(string id)
    {
        var order = await _orders.Find(o => o.Id == id).FirstOrDefaultAsync();
        if (order == null) return NotFound(new { message = "Order not found" });
        return Ok(order);
    }

    [HttpPost]
    public async Task<ActionResult<OrderInquiryDto>> Create([FromBody] OrderInquiryDto dto)
    {
        var order = new OrderInquiry
        {
            Id = Guid.NewGuid().ToString(),
            PostId = dto.PostId,
            ItemName = dto.ItemName,
            Price = dto.Price,
            SelectedSize = dto.SelectedSize,
            UserId = dto.UserId,
            UserName = dto.UserName,
            UserPhone = dto.UserPhone,
            Status = "Pending",
            PaymentMethod = dto.PaymentMethod ?? "UPI",
            PaymentStatus = dto.PaymentStatus ?? "Pending",
            UtrNumber = dto.UtrNumber,
            StreetAddress = dto.StreetAddress,
            Landmark = dto.Landmark,
            City = dto.City,
            Pincode = dto.Pincode,
            AlternatePhone = dto.AlternatePhone,
            CreatedAt = DateTime.UtcNow
        };
        
        await _orders.InsertOneAsync(order);
        dto.Id = order.Id;
        return Ok(dto);
    }

    [HttpPost("{id}/submit-utr")]
    public async Task<IActionResult> SubmitUtr(string id, [FromBody] SubmitUtrDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.UtrNumber))
            return BadRequest("UTR / Transaction Reference Number is required.");

        var update = Builders<OrderInquiry>.Update
            .Set(o => o.UtrNumber, dto.UtrNumber.Trim())
            .Set(o => o.PaymentStatus, "Submitted");

        var result = await _orders.UpdateOneAsync(o => o.Id == id, update);
        return result.MatchedCount > 0 ? Ok(new { success = true, utr = dto.UtrNumber }) : NotFound();
    }

    [HttpPatch("{id}/status")]
    public async Task<IActionResult> UpdateStatus(string id, [FromBody] UpdateOrderStatusDto dto)
    {
        var order = await _orders.Find(o => o.Id == id).FirstOrDefaultAsync();
        if (order == null) return NotFound();

        order.Status = dto.Status;
        if (dto.Status == "Completed")
        {
            order.PaymentStatus = "Verified";
        }

        await _orders.ReplaceOneAsync(o => o.Id == id, order);

        try
        {
            if (!string.IsNullOrWhiteSpace(order.UserId))
            {
                var customer = await _users.Find(u => u.Id == order.UserId).FirstOrDefaultAsync();
                if (customer != null && !string.IsNullOrWhiteSpace(customer.PushToken))
                {
                    string title = dto.Status == "Completed" ? "நம்ம கழுகுமலை - கட்டணம் பெறப்பட்டது! 🎉" : "நம்ம கழுகுமலை - ஆர்டர் அப்டேட் 📦";
                    string body = dto.Status == "Completed"
                        ? $"உங்கள் {order.Price} UPI கட்டணம் உறுதி செய்யப்பட்டது! \"{order.ItemName}\" விரைவில் வழங்கப்படும்."
                        : $"உங்கள் \"{order.ItemName}\" ஆர்டர் நிலை: {dto.Status}";

                    _ = _pushService.SendPushNotificationAsync(customer.PushToken, title, body, new { orderId = id, status = dto.Status });
                }
            }
        }
        catch { }

        return Ok(new { success = true, status = dto.Status, paymentStatus = order.PaymentStatus });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var res = await _orders.DeleteOneAsync(o => o.Id == id);
        return res.DeletedCount > 0 ? Ok(new { success = true }) : NotFound();
    }
}