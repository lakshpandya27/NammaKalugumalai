using Microsoft.AspNetCore.Mvc;

namespace NammaKalugumalai.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public PaymentController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [HttpGet("config")]
    public IActionResult GetPaymentConfig()
    {
        var upiId = _configuration["PaymentSettings:UpiId"] ?? "lakshmanapandian777-1@oksbi";
        var payeeName = _configuration["PaymentSettings:PayeeName"] ?? "Namma Kalugumalai";
        var contactPhone = _configuration["PaymentSettings:ContactPhone"] ?? "9345867601";

        return Ok(new
        {
            upiId,
            payeeName,
            contactPhone,
            currency = "INR",
            mode = "DirectUPI"
        });
    }
}