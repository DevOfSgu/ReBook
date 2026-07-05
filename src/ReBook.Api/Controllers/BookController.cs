using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReBook.Api.Data;
using ReBook.Shared;

namespace ReBook.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BookController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _env;

    public BookController(AppDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    [HttpGet]
    public async Task<IActionResult> GetBooks(
        [FromQuery] string? search,
        [FromQuery] BookCondition? condition,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] string? sort = "newest")
    {
        var query = _context.Books.Where(b => !b.IsHidden);

        // Tìm kiếm
        if (!string.IsNullOrEmpty(search))
        {
            var searchLower = search.ToLower();
            query = query.Where(b => b.Title.ToLower().Contains(searchLower) || 
                                     b.Author.ToLower().Contains(searchLower));
        }

        // Lọc tình trạng
        if (condition.HasValue)
        {
            query = query.Where(b => b.Condition == condition.Value);
        }

        // Lọc giá
        if (minPrice.HasValue)
        {
            query = query.Where(b => b.SellingPrice >= minPrice.Value);
        }
        if (maxPrice.HasValue)
        {
            query = query.Where(b => b.SellingPrice <= maxPrice.Value);
        }

        // Sắp xếp
        query = sort switch
        {
            "price_asc" => query.OrderBy(b => b.SellingPrice),
            "price_desc" => query.OrderByDescending(b => b.SellingPrice),
            _ => query.OrderByDescending(b => b.CreatedAt) // newest
        };

        var books = await query.ToListAsync();

        // Chuẩn hóa ImageUrl đầy đủ URL host (để MAUI app hiển thị được)
        var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
        foreach (var book in books)
        {
            if (!string.IsNullOrEmpty(book.ImageUrl) && !book.ImageUrl.StartsWith("http"))
                book.ImageUrl = $"{baseUrl}{book.ImageUrl}";
            if (!string.IsNullOrEmpty(book.ImageBackUrl) && !book.ImageBackUrl.StartsWith("http"))
                book.ImageBackUrl = $"{baseUrl}{book.ImageBackUrl}";
            if (!string.IsNullOrEmpty(book.ImageInsideUrl) && !book.ImageInsideUrl.StartsWith("http"))
                book.ImageInsideUrl = $"{baseUrl}{book.ImageInsideUrl}";
        }

        return Ok(books);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetBookById(int id)
    {
        var book = await _context.Books.FindAsync(id);
        if (book == null) return NotFound(new { Message = "Không tìm thấy sách." });

        var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
        if (!string.IsNullOrEmpty(book.ImageUrl) && !book.ImageUrl.StartsWith("http"))
            book.ImageUrl = $"{baseUrl}{book.ImageUrl}";
        if (!string.IsNullOrEmpty(book.ImageBackUrl) && !book.ImageBackUrl.StartsWith("http"))
            book.ImageBackUrl = $"{baseUrl}{book.ImageBackUrl}";
        if (!string.IsNullOrEmpty(book.ImageInsideUrl) && !book.ImageInsideUrl.StartsWith("http"))
            book.ImageInsideUrl = $"{baseUrl}{book.ImageInsideUrl}";

        return Ok(book);
    }

    [Authorize]
    [HttpGet("my-listings")]
    public async Task<IActionResult> GetMyListings()
    {
        var userId = GetUserId();
        var books = await _context.Books
            .Where(b => b.SellerId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

        var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
        foreach (var book in books)
        {
            if (!string.IsNullOrEmpty(book.ImageUrl) && !book.ImageUrl.StartsWith("http"))
                book.ImageUrl = $"{baseUrl}{book.ImageUrl}";
            if (!string.IsNullOrEmpty(book.ImageBackUrl) && !book.ImageBackUrl.StartsWith("http"))
                book.ImageBackUrl = $"{baseUrl}{book.ImageBackUrl}";
            if (!string.IsNullOrEmpty(book.ImageInsideUrl) && !book.ImageInsideUrl.StartsWith("http"))
                book.ImageInsideUrl = $"{baseUrl}{book.ImageInsideUrl}";
        }

        return Ok(books);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> CreateBook([FromForm] string title, [FromForm] string author, 
                                                [FromForm] decimal coverPrice, [FromForm] decimal sellingPrice, 
                                                [FromForm] BookCondition condition, [FromForm] int quantity,
                                                [FromForm] string description, 
                                                [FromForm] int? categoryId, [FromForm] string pickupAddress,
                                                IFormFile? image, IFormFile? imageBack, IFormFile? imageInside)
    {
        var userId = GetUserId();
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return Unauthorized();

        var book = new Book
        {
            Title = title,
            Author = author,
            CoverPrice = coverPrice,
            SellingPrice = sellingPrice,
            Condition = condition,
            Quantity = quantity > 0 ? quantity : 1,
            Description = description ?? string.Empty,
            PickupAddress = pickupAddress ?? string.Empty,
            ImageUrl = await SaveImageAsync(image, "/uploads/default_book.png"),
            ImageBackUrl = await SaveImageAsync(imageBack, ""),
            ImageInsideUrl = await SaveImageAsync(imageInside, ""),
            CategoryId = categoryId,
            SellerId = userId,
            SellerName = user.FullName,
            IsHidden = false,
            CreatedAt = DateTime.UtcNow
        };

        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetBookById), new { id = book.Id }, book);
    }

    [Authorize]
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateBook(int id, [FromForm] string title, [FromForm] string author, 
                                                [FromForm] decimal coverPrice, [FromForm] decimal sellingPrice, 
                                                [FromForm] BookCondition condition, [FromForm] string description, 
                                                [FromForm] int? categoryId, [FromForm] string pickupAddress,
                                                IFormFile? image, IFormFile? imageBack, IFormFile? imageInside)
    {
        var userId = GetUserId();
        var book = await _context.Books.FindAsync(id);

        if (book == null) return NotFound(new { Message = "Không tìm thấy sách." });
        if (book.SellerId != userId && User.FindFirst(ClaimTypes.Role)?.Value != UserRole.Admin.ToString())
        {
            return Forbid();
        }

        book.Title = title;
        book.Author = author;
        book.CoverPrice = coverPrice;
        book.SellingPrice = sellingPrice;
        book.Condition = condition;
        book.Description = description ?? string.Empty;
        book.PickupAddress = pickupAddress ?? string.Empty;
        book.CategoryId = categoryId;

        book.ImageUrl = await SaveImageAsync(image, book.ImageUrl);
        book.ImageBackUrl = await SaveImageAsync(imageBack, book.ImageBackUrl);
        book.ImageInsideUrl = await SaveImageAsync(imageInside, book.ImageInsideUrl);

        await _context.SaveChangesAsync();
        return Ok(book);
    }

    [Authorize]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteBook(int id)
    {
        var userId = GetUserId();
        var book = await _context.Books.FindAsync(id);

        if (book == null) return NotFound(new { Message = "Không tìm thấy sách." });
        if (book.SellerId != userId && User.FindFirst(ClaimTypes.Role)?.Value != UserRole.Admin.ToString())
        {
            return Forbid();
        }

        DeleteImage(book.ImageUrl);
        DeleteImage(book.ImageBackUrl);
        DeleteImage(book.ImageInsideUrl);

        _context.Books.Remove(book);
        await _context.SaveChangesAsync();

        return Ok(new { Message = "Xóa sách thành công!" });
    }

    [Authorize]
    [HttpPut("{id}/toggle-hide")]
    public async Task<IActionResult> ToggleHide(int id)
    {
        var userId = GetUserId();
        var book = await _context.Books.FindAsync(id);

        if (book == null) return NotFound(new { Message = "Không tìm thấy sách." });
        if (book.SellerId != userId && User.FindFirst(ClaimTypes.Role)?.Value != UserRole.Admin.ToString())
        {
            return Forbid();
        }

        book.IsHidden = !book.IsHidden;
        await _context.SaveChangesAsync();

        return Ok(new { Message = book.IsHidden ? "Đã ẩn tin đăng." : "Đã hiện tin đăng.", IsHidden = book.IsHidden });
    }

    private int GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        return claim != null ? int.Parse(claim.Value) : 0;
    }

    private async Task<string> SaveImageAsync(IFormFile? image, string currentUrl)
    {
        if (image == null || image.Length == 0) return currentUrl;
        
        var uploadsFolder = Path.Combine(_env.ContentRootPath, "wwwroot", "uploads");
        if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
        
        var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(image.FileName)}";
        var filePath = Path.Combine(uploadsFolder, uniqueFileName);
        
        using (var fileStream = new FileStream(filePath, FileMode.Create))
        {
            await image.CopyToAsync(fileStream);
        }
        
        DeleteImage(currentUrl);
        
        return $"/uploads/{uniqueFileName}";
    }

    private void DeleteImage(string currentUrl)
    {
        if (!string.IsNullOrEmpty(currentUrl) && !currentUrl.Contains("default_book.png"))
        {
            var uploadsFolder = Path.Combine(_env.ContentRootPath, "wwwroot", "uploads");
            var fileName = currentUrl.Replace("/uploads/", "");
            var filePath = Path.Combine(uploadsFolder, fileName);
            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }
        }
    }
}
