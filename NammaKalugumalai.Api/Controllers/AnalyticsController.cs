using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using NammaKalugumalai.Shared;

namespace NammaKalugumalai.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AnalyticsController : ControllerBase
{
    private readonly IMongoCollection<BsonDocument> _posts;
    private readonly IMongoCollection<BsonDocument> _products;
    private readonly IMongoCollection<BsonDocument> _orders;
    private readonly IMongoCollection<BsonDocument> _categories;

    public AnalyticsController(IMongoDatabase database)
    {
        _posts = database.GetCollection<BsonDocument>("Posts");
        _products = database.GetCollection<BsonDocument>("Products");
        _orders = database.GetCollection<BsonDocument>("Orders");
        _categories = database.GetCollection<BsonDocument>("Categories");
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardMetricsDto>> GetDashboardMetrics()
    {
        try
        {
            var postsCount = await _posts.CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty);
            var productsCount = await _products.CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty);
            var categoriesCount = await _categories.CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty);
            var orders = await _orders.Find(FilterDefinition<BsonDocument>.Empty).ToListAsync();

            decimal totalRevenue = 0;
            long completedOrders = 0;
            long pendingOrders = 0;

            foreach (var order in orders)
            {
                if (order.Contains("price") && order["price"].IsNumeric)
                {
                    totalRevenue += Convert.ToDecimal(order["price"].ToDouble());
                }
                var status = order.Contains("status") ? order["status"].AsString : "Pending";
                if (status == "Completed") completedOrders++;
                else pendingOrders++;
            }

            return Ok(new DashboardMetricsDto
            {
                TotalUsers = Math.Max(AuthController.Users.Count, 1),
                TotalPosts = postsCount,
                TotalProducts = productsCount,
                TotalCategories = categoriesCount,
                TotalOrders = orders.Count,
                PendingOrders = pendingOrders,
                CompletedOrders = completedOrders,
                TotalRevenue = totalRevenue,
                ActiveLoggedInUsers = Math.Max(AuthController.Users.Count, 1)
            });
        }
        catch
        {
            return Ok(new DashboardMetricsDto());
        }
    }
}