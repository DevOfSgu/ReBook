using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReBook.Api.Data;
using ReBook.Shared;

namespace ReBook.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BooksController : ControllerBase
{
    private readonly AppDbContext _context;

    public BooksController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Book>>> GetBooks()
    {
        // Return books that are not hidden, include their categories if needed
        var books = await _context.Books
            .Include(b => b.Category)
            .Where(b => !b.IsHidden)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();
            
        return Ok(books);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Book>> GetBook(int id)
    {
        var book = await _context.Books
            .Include(b => b.Category)
            .FirstOrDefaultAsync(b => b.Id == id && !b.IsHidden);

        if (book == null)
        {
            return NotFound();
        }

        // Lấy thông tin seller
        var seller = await _context.Users.FindAsync(book.SellerId);
        if (seller != null)
        {
            book.Seller = seller;
        }

        return Ok(book);
    }

    [HttpGet("seller/{sellerId}")]
    public async Task<ActionResult<IEnumerable<Book>>> GetBooksBySeller(int sellerId)
    {
        var books = await _context.Books
            .Include(b => b.Category)
            .Where(b => b.SellerId == sellerId && !b.IsHidden)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

        return Ok(books);
    }
}
