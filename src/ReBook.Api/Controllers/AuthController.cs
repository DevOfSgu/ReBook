using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ReBook.Api.Data;
using ReBook.Shared;
using Microsoft.Extensions.Caching.Memory;
using ReBook.Api.Services;

namespace ReBook.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly IMemoryCache _cache;
    private readonly EmailService _emailService;
    private readonly IWebHostEnvironment _env;

    public AuthController(AppDbContext context, IConfiguration configuration, IMemoryCache cache, EmailService emailService, IWebHostEnvironment env)
    {
        _context = context;
        _configuration = configuration;
        _cache = cache;
        _emailService = emailService;
        _env = env;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        if (await _context.Users.AnyAsync(u => u.Email.ToLower() == request.Email.ToLower()))
        {
            return BadRequest(new { Message = "Email đã tồn tại trong hệ thống." });
        }

        var user = new User
        {
            Email = request.Email,
            PasswordHash = HashPassword(request.Password),
            FullName = request.FullName,
            Phone = request.Phone,
            Address = request.Address,
            Role = UserRole.User,
            IsLocked = false,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return Ok(new { Message = "Đăng ký tài khoản thành công!" });
    }

    [HttpPost("register-request")]
    public async Task<IActionResult> RegisterRequest([FromBody] RegisterRequest request)
    {
        if (await _context.Users.AnyAsync(u => u.Email.ToLower() == request.Email.ToLower()))
        {
            return BadRequest(new { Message = "Email đã tồn tại trong hệ thống." });
        }

        // Generate 6-digit OTP
        var otpCode = Random.Shared.Next(100000, 999999).ToString();

        // Cache registration request data for 10 minutes
        var emailKey = request.Email.ToLower();
        _cache.Set($"REG_REQ_{emailKey}", request, TimeSpan.FromMinutes(10));
        
        // Cache OTP code for 5 minutes
        _cache.Set($"REG_OTP_{emailKey}", otpCode, TimeSpan.FromMinutes(5));

        // Send Email
        var isSent = await _emailService.SendOtpEmailAsync(request.Email, otpCode);
        if (!isSent)
        {
            return StatusCode(500, new { Message = "Lỗi khi gửi email xác thực. Vui lòng thử lại." });
        }

        // Log to console for easy testing/debugging
        Console.WriteLine($"[OTP REGISTER] Generated OTP {otpCode} for {request.Email}");

        return Ok(new { Message = "Mã OTP đã được gửi đến email của bạn!" });
    }

    [HttpPost("register-verify")]
    public async Task<IActionResult> RegisterVerify([FromBody] VerifyOtpRequest request)
    {
        var emailKey = request.Email.ToLower();

        // Verify OTP
        if (!_cache.TryGetValue($"REG_OTP_{emailKey}", out string? cachedOtp) || cachedOtp != request.Otp)
        {
            return BadRequest(new { Message = "Mã OTP không chính xác hoặc đã hết hạn." });
        }

        // Retrieve registration details
        if (!_cache.TryGetValue($"REG_REQ_{emailKey}", out RegisterRequest? regRequest) || regRequest == null)
        {
            return BadRequest(new { Message = "Yêu cầu đăng ký đã hết hạn. Vui lòng quay lại trang đăng ký." });
        }

        // Double check email uniqueness just in case
        if (await _context.Users.AnyAsync(u => u.Email.ToLower() == regRequest.Email.ToLower()))
        {
            return BadRequest(new { Message = "Email đã tồn tại trong hệ thống." });
        }

        // Create User
        var user = new User
        {
            Email = regRequest.Email,
            PasswordHash = HashPassword(regRequest.Password),
            FullName = regRequest.FullName,
            Phone = regRequest.Phone,
            Address = regRequest.Address,
            Role = UserRole.User,
            IsLocked = false,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Clean up cache
        _cache.Remove($"REG_REQ_{emailKey}");
        _cache.Remove($"REG_OTP_{emailKey}");

        return Ok(new { Message = "Xác thực OTP và đăng ký tài khoản thành công!" });
    }

    [HttpPost("register-resend-otp")]
    public async Task<IActionResult> RegisterResendOtp([FromBody] VerifyOtpRequest request)
    {
        var emailKey = request.Email.ToLower();

        // Check if registration data is still in cache
        if (!_cache.TryGetValue($"REG_REQ_{emailKey}", out RegisterRequest? regRequest) || regRequest == null)
        {
            return BadRequest(new { Message = "Yêu cầu đăng ký đã hết hạn. Vui lòng quay lại trang đăng ký." });
        }

        // Generate new 6-digit OTP
        var otpCode = Random.Shared.Next(100000, 999999).ToString();

        // Update OTP cache
        _cache.Set($"REG_OTP_{emailKey}", otpCode, TimeSpan.FromMinutes(5));

        // Send Email
        var isSent = await _emailService.SendOtpEmailAsync(regRequest.Email, otpCode);
        if (!isSent)
        {
            return StatusCode(500, new { Message = "Lỗi khi gửi email xác thực. Vui lòng thử lại." });
        }

        // Log to console for easy testing/debugging
        Console.WriteLine($"[OTP RESEND] Re-generated OTP {otpCode} for {regRequest.Email}");

        return Ok(new { Message = "Mã OTP mới đã được gửi đến email của bạn!" });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == request.Email.ToLower());

        var computedHash = HashPassword(request.Password);
        
        // DEBUG LOG
        Console.WriteLine($"=== DEBUG LOGIN ===");
        Console.WriteLine($"Email: {request.Email}");
        Console.WriteLine($"Password received: {request.Password}");
        Console.WriteLine($"Computed hash:  {computedHash}");
        Console.WriteLine($"Stored hash:    {user?.PasswordHash ?? "USER NOT FOUND"}");
        Console.WriteLine($"Match: {user?.PasswordHash == computedHash}");
        Console.WriteLine($"===================");

        if (user == null || user.PasswordHash != computedHash)
        {
            return Unauthorized(new { Message = "Email hoặc mật khẩu không chính xác." });
        }

        if (user.IsLocked)
        {
            return BadRequest(new { Message = "Tài khoản của bạn đã bị khóa bởi Admin." });
        }

        var token = GenerateJwtToken(user);

        return Ok(new LoginResponse
        {
            Token = token,
            User = new User
            {
                Id = user.Id,
                Email = user.Email,
                FullName = user.FullName,
                Phone = user.Phone,
                Address = user.Address,
                AvatarUrl = user.AvatarUrl,
                Role = user.Role,
                IsLocked = user.IsLocked,
                CreatedAt = user.CreatedAt,
                AverageRating = user.AverageRating,
                RatingCount = user.RatingCount,
                FollowerCount = user.FollowerCount
            }
        });
    }

    [Authorize]
    [HttpGet("check-status")]
    public async Task<IActionResult> CheckStatus()
    {
        var userId = GetUserId();
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return NotFound(new { IsActive = false, IsLocked = false });

        return Ok(new
        {
            IsActive = !user.IsLocked,
            IsLocked = user.IsLocked
        });
    }

    [Authorize]
    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile()
    {
        var userId = GetUserId();
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return NotFound(new { Message = "Không tìm thấy người dùng." });

        return Ok(new User
        {
            Id = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            Phone = user.Phone,
            Address = user.Address,
            AvatarUrl = user.AvatarUrl,
            Role = user.Role,
            IsLocked = user.IsLocked,
            CreatedAt = user.CreatedAt
        });
    }

    [Authorize]
    [HttpGet("profile-stats")]
    public async Task<IActionResult> GetProfileStats()
    {
        var userId = GetUserId();
        
        var user = await _context.Users.FindAsync(userId);
        
        // Count books being sold by this user
        var sellingCount = await _context.Books
            .Where(b => b.SellerId == userId && !b.IsHidden)
            .CountAsync();
            
        // Count all orders bought by this user (không phân biệt trạng thái)
        var boughtCount = await _context.Orders
            .Where(o => o.BuyerId == userId)
            .CountAsync();

        return Ok(new UserProfileStats
        {
            SellingCount = sellingCount,
            BoughtCount = boughtCount,
            Rating = user?.AverageRating ?? 0
        });
    }

    [Authorize]
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] User model)
    {
        var userId = GetUserId();
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return NotFound(new { Message = "Không tìm thấy người dùng." });

        user.FullName = model.FullName;
        user.Phone = model.Phone;
        user.Address = model.Address;

        await _context.SaveChangesAsync();
        return Ok(new { Message = "Cập nhật thông tin thành công!", User = user });
    }

    [Authorize]
    [HttpPost("avatar")]
    public async Task<IActionResult> UploadAvatar(IFormFile? image)
    {
        var userId = GetUserId();
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return NotFound(new { Message = "Không tìm thấy người dùng." });

        if (image != null && image.Length > 0)
        {
            var uploadsFolder = Path.Combine(_env.ContentRootPath, "wwwroot", "uploads", "avatars");
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(image.FileName)}";
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await image.CopyToAsync(fileStream);
            }

            user.AvatarUrl = $"/uploads/avatars/{uniqueFileName}";
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Cập nhật ảnh đại diện thành công!", AvatarUrl = user.AvatarUrl });
        }

        return BadRequest(new { Message = "Vui lòng chọn ảnh hợp lệ." });
    }

    private string GenerateJwtToken(User user)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.UTF8.GetBytes(_configuration["Jwt:Key"] ?? "SuperSecretKeyForReBookC2CBookApplication2026");
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role.ToString())
            }),
            Expires = DateTime.UtcNow.AddDays(30),
            Issuer = _configuration["Jwt:Issuer"] ?? "ReBook.Api",
            Audience = _configuration["Jwt:Audience"] ?? "ReBook.Clients",
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };
        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    private string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(hashedBytes);
    }

    [HttpGet("user/{userId}")]
    public async Task<IActionResult> GetUser(int userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            return NotFound(new { Message = "Không tìm thấy người dùng." });
        }

        return Ok(new User
        {
            Id = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            Phone = user.Phone,
            Address = user.Address,
            AvatarUrl = user.AvatarUrl,
            Role = user.Role,
            IsLocked = user.IsLocked,
            CreatedAt = user.CreatedAt,
            AverageRating = user.AverageRating,
            RatingCount = user.RatingCount,
            FollowerCount = user.FollowerCount
        });
    }

    [HttpGet("user/{sellerId}/reviews")]
    public async Task<IActionResult> GetReviews(int sellerId)
    {
        var reviews = await _context.Reviews
            .Where(r => r.SellerId == sellerId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return Ok(reviews);
    }

    [Authorize]
    [HttpPost("review")]
    public async Task<IActionResult> CreateReview([FromBody] Review review)
    {
        var userId = GetUserId();
        
        // Kiểm tra không tự đánh giá mình
        if (userId == review.SellerId)
        {
            return BadRequest(new { Message = "Bạn không thể đánh giá chính mình." });
        }

        // Kiểm tra đã đánh giá cho đơn hàng này chưa
        var existingReview = await _context.Reviews
            .FirstOrDefaultAsync(r => r.SellerId == review.SellerId && r.ReviewerId == userId && r.OrderId == review.OrderId);

        if (existingReview != null)
        {
            return BadRequest(new { Message = "Bạn đã đánh giá cho đơn hàng này rồi." });
        }

        // Kiểm tra đơn hàng tồn tại và thuộc về người mua này
        var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == review.OrderId && o.BuyerId == userId);
        if (order == null)
        {
            return BadRequest(new { Message = "Đơn hàng không hợp lệ." });
        }

        // Chỉ được đánh giá khi đơn đã hoàn thành
        if (order.Status != OrderStatus.Completed)
        {
            return BadRequest(new { Message = "Chỉ có thể đánh giá sau khi đơn hàng hoàn thành." });
        }

        review.ReviewerId = userId;
        review.CreatedAt = DateTime.UtcNow;

        _context.Reviews.Add(review);
        await _context.SaveChangesAsync();

        // Cập nhật AverageRating và RatingCount cho seller
        var seller = await _context.Users.FindAsync(review.SellerId);
        if (seller != null)
        {
            var allReviews = await _context.Reviews.Where(r => r.SellerId == seller.Id).ToListAsync();
            seller.AverageRating = allReviews.Average(r => r.Rating);
            seller.RatingCount = allReviews.Count;
            await _context.SaveChangesAsync();
        }

        return Ok(new { Message = "Đánh giá thành công!", Review = review });
    }

    [Authorize]
    [HttpGet("user/reviews/order/{orderId}")]
    public async Task<IActionResult> GetReviewsByOrder(int orderId)
    {
        var reviews = await _context.Reviews
            .Where(r => r.OrderId == orderId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return Ok(reviews);
    }

    private int GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        return claim != null ? int.Parse(claim.Value) : 0;
    }
}
