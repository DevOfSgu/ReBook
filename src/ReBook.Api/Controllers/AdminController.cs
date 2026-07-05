using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReBook.Api.Data;
using ReBook.Shared;

namespace ReBook.Api.Controllers;

[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _context;

    public AdminController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats()
    {
        var totalUsers = await _context.Users.CountAsync(u => u.Role != UserRole.Admin);
        var totalBooks = await _context.Books.CountAsync();
        var totalOrders = await _context.Orders.CountAsync();
        
        // Doanh thu hoa hồng (10% hoa hồng trên giá trị sách của các đơn hàng đã hoàn thành)
        var totalRevenue = await _context.Orders
            .Where(o => o.Status == OrderStatus.Completed)
            .SumAsync(o => (o.TotalAmount - o.ShippingFee) * 0.1m);

        // Fetch recent books
        var recentBooksRaw = await _context.Books
            .OrderByDescending(b => b.CreatedAt)
            .Take(5)
            .Select(b => new
            {
                b.SellerName,
                b.Title,
                b.CreatedAt
            })
            .ToListAsync();

        var recentBooks = recentBooksRaw.Select(b => new RecentActivityDto
        {
            Type = "Book",
            Title = $"Người dùng @{b.SellerName} vừa đăng một cuốn sách mới",
            Description = $"'{b.Title}'",
            CreatedAt = b.CreatedAt
        }).ToList();

        // Fetch recent orders
        var recentOrdersRaw = await _context.Orders
            .OrderByDescending(o => o.CreatedAt)
            .Take(5)
            .Select(o => new
            {
                o.Id,
                o.TotalAmount,
                o.CreatedAt
            })
            .ToListAsync();

        var recentOrders = recentOrdersRaw.Select(o => new RecentActivityDto
        {
            Type = "Order",
            Title = $"Đơn hàng mới #{o.Id} đã được đặt",
            Description = $"Tổng cộng: {o.TotalAmount.ToString("C0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"))}",
            CreatedAt = o.CreatedAt
        }).ToList();

        var recentActivities = recentBooks.Concat(recentOrders)
            .OrderByDescending(a => a.CreatedAt)
            .Take(5)
            .ToList();

        // Calculate order and revenue trend for the last 30 days
        var thirtyDaysAgo = DateTime.UtcNow.Date.AddDays(-29);
        var ordersIn30Days = await _context.Orders
            .Where(o => o.CreatedAt >= thirtyDaysAgo)
            .Select(o => new { o.CreatedAt, o.Status, o.TotalAmount, o.ShippingFee })
            .ToListAsync();

        var orderTrend = new List<OrderTrendDto>();
        for (int i = 0; i < 30; i++)
        {
            var date = thirtyDaysAgo.AddDays(i);
            var dayOrders = ordersIn30Days.Where(o => o.CreatedAt.Date == date.Date).ToList();
            var count = dayOrders.Count;
            var dailyRevenue = dayOrders
                .Where(o => o.Status == OrderStatus.Completed)
                .Sum(o => (o.TotalAmount - o.ShippingFee) * 0.1m);

            orderTrend.Add(new OrderTrendDto
            {
                Date = date.ToString("dd/MM"),
                OrderCount = count,
                Revenue = dailyRevenue
            });
        }
        
        return Ok(new DashboardStatsDto
        {
            TotalUsers = totalUsers,
            TotalBooks = totalBooks,
            TotalOrders = totalOrders,
            TotalRevenue = totalRevenue,
            RecentActivities = recentActivities,
            OrderTrend = orderTrend
        });
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers()
    {
        var users = await _context.Users
            .Where(u => u.Role != UserRole.Admin)
            .OrderByDescending(u => u.CreatedAt)
            .Select(u => new User
            {
                Id = u.Id,
                Email = u.Email,
                FullName = u.FullName,
                Phone = u.Phone,
                Address = u.Address,
                Role = u.Role,
                IsLocked = u.IsLocked,
                CreatedAt = u.CreatedAt
            })
            .ToListAsync();

        return Ok(users);
    }

    [HttpPut("user/{id}/toggle-lock")]
    public async Task<IActionResult> ToggleLockUser(int id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null) return NotFound(new { Message = "Không tìm thấy người dùng." });
        if (user.Role == UserRole.Admin) return BadRequest(new { Message = "Không thể khóa tài khoản Admin hệ thống." });

        user.IsLocked = !user.IsLocked;
        await _context.SaveChangesAsync();

        return Ok(new { Message = user.IsLocked ? "Đã khóa tài khoản." : "Đã mở khóa tài khoản.", IsLocked = user.IsLocked });
    }

    [HttpGet("books")]
    public async Task<IActionResult> GetAllBooks()
    {
        var books = await _context.Books
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

        var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
        foreach (var book in books)
        {
            if (!string.IsNullOrEmpty(book.ImageUrl) && !book.ImageUrl.StartsWith("http"))
            {
                book.ImageUrl = $"{baseUrl}{book.ImageUrl}";
            }
        }

        return Ok(books);
    }

    [HttpGet("orders")]
    public async Task<IActionResult> GetAllOrders()
    {
        var orders = await _context.Orders
            .Include(o => o.Items)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        return Ok(orders);
    }

    [HttpPut("order/{id}/status")]
    public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] OrderStatus newStatus, [FromQuery] string? cancelReason = null)
    {
        var order = await _context.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return NotFound(new { Message = "Không tìm thấy đơn hàng." });

        // Nếu đơn COD đang giao hàng, chỉ người mua mới được xác nhận hoàn thành
        if (newStatus == OrderStatus.Completed && order.PaymentMethod == PaymentMethod.COD && order.Status == OrderStatus.Shipping)
        {
            return BadRequest(new { Message = "Đơn COD đang giao cần người mua xác nhận đã nhận hàng." });
        }

        // Hủy đơn hàng thì hiện lại sách và hoàn lại số lượng
        if (newStatus == OrderStatus.Cancelled && order.Status != OrderStatus.Cancelled && order.Status != OrderStatus.Completed)
        {
            var itemQuantities = order.Items.GroupBy(i => i.BookId)
                .ToDictionary(g => g.Key, g => g.Count());
            
            var bookIds = itemQuantities.Keys.ToList();
            var books = await _context.Books.Where(b => bookIds.Contains(b.Id)).ToListAsync();
            foreach (var book in books)
            {
                if (itemQuantities.TryGetValue(book.Id, out var qtyToRestore))
                {
                    book.Quantity += qtyToRestore;
                }
                book.IsHidden = false;
            }
            order.CancelReason = cancelReason ?? string.Empty;
        }

        order.Status = newStatus;
        await _context.SaveChangesAsync();

        return Ok(new { Message = "Cập nhật trạng thái đơn hàng thành công!", Status = order.Status.ToString() });
    }
}
