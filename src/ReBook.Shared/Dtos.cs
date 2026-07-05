using System.Collections.Generic;

namespace ReBook.Shared;

public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public User User { get; set; } = new();
}

public class RegisterRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
}

public class VerifyOtpRequest
{
    public string Email { get; set; } = string.Empty;
    public string Otp { get; set; } = string.Empty;
}

public class ChatRequest
{
    public string Message { get; set; } = string.Empty;
    public List<ChatMessageDto> History { get; set; } = new();
}

public class ChatMessageDto
{
    public string Role { get; set; } = string.Empty; // "user" or "model" (Gemini format)
    public string Parts { get; set; } = string.Empty; // content
}

public class ChatResponse
{
    public string Reply { get; set; } = string.Empty;
}

public class DashboardStatsDto
{
    public int TotalUsers { get; set; }
    public int TotalBooks { get; set; }
    public int TotalOrders { get; set; }
    public decimal TotalRevenue { get; set; }
    public List<RecentActivityDto> RecentActivities { get; set; } = new();
    public List<OrderTrendDto> OrderTrend { get; set; } = new();
}

public class RecentActivityDto
{
    public string Type { get; set; } = string.Empty; // "Book" or "Order"
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class OrderTrendDto
{
    public string Date { get; set; } = string.Empty; // "dd/MM"
    public int OrderCount { get; set; }
    public decimal Revenue { get; set; }
}
