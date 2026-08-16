namespace NammaKalugumalai.Shared;

public class DashboardMetricsDto
{
    public long TotalUsers { get; set; }
    public long TotalPosts { get; set; }
    public long TotalProducts { get; set; }
    public long TotalCategories { get; set; }
    public long TotalOrders { get; set; }
    public long PendingOrders { get; set; }
    public long FollowedUpOrders { get; set; }
    public long CompletedOrders { get; set; }
    public long CancelledOrders { get; set; }
    public decimal TotalRevenue { get; set; }
    public int TotalLikes { get; set; }
    public int TotalComments { get; set; }
    public long PostsToday { get; set; }
    public long PostsThisWeek { get; set; }
    public long PostsThisMonth { get; set; }
    public long TotalViews { get; set; }
    public long TotalPurchases { get; set; }
    public long ActiveLoggedInUsers { get; set; }
}