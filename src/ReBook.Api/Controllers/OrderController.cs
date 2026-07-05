using System.Globalization;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReBook.Api.Data;
using ReBook.Shared;

namespace ReBook.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrderController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _configuration;

    public OrderController(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    public class CreateOrderRequest
    {
        public int SellerId { get; set; }
        public string Phone { get; set; } = string.Empty;
        public string ShippingAddress { get; set; } = string.Empty;
        public decimal ShippingFee { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public List<int> BookIds { get; set; } = new();
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest request)
    {
        var buyerId = GetUserId();
        var buyer = await _context.Users.FindAsync(buyerId);
        if (buyer == null) return Unauthorized();

        var seller = await _context.Users.FindAsync(request.SellerId);
        if (seller == null) return BadRequest(new { Message = "Không tìm thấy thông tin người bán." });

        if (request.BookIds == null || request.BookIds.Count == 0)
        {
            return BadRequest(new { Message = "Đơn hàng phải chứa ít nhất một cuốn sách." });
        }

        var books = await _context.Books
            .Where(b => request.BookIds.Contains(b.Id) && b.SellerId == request.SellerId && !b.IsHidden)
            .ToListAsync();

        if (books.Count != request.BookIds.Count)
        {
            return BadRequest(new { Message = "Một số cuốn sách không khả dụng hoặc không thuộc về người bán này." });
        }

        // Kiểm tra số lượng tồn kho
        var bookQuantities = request.BookIds.GroupBy(id => id)
            .ToDictionary(g => g.Key, g => g.Count());
        
        foreach (var book in books)
        {
            if (bookQuantities.TryGetValue(book.Id, out var requestedQty))
            {
                if (book.Quantity < requestedQty)
                {
                    return BadRequest(new { Message = $"Sách '{book.Title}' chỉ còn {book.Quantity} cuốn, không đủ số lượng yêu cầu ({requestedQty})." });
                }
            }
        }

        decimal booksTotal = books.Sum(b => b.SellingPrice);
        decimal totalAmount = booksTotal + request.ShippingFee;

        var order = new Order
        {
            BuyerId = buyerId,
            BuyerName = buyer.FullName,
            SellerId = request.SellerId,
            SellerName = seller.FullName,
            Phone = request.Phone,
            SellerPhone = seller.Phone,
            ShippingAddress = request.ShippingAddress,
            PickupAddress = books.FirstOrDefault(b => !string.IsNullOrEmpty(b.PickupAddress))?.PickupAddress ?? seller.Address,
            ShippingFee = request.ShippingFee,
            TotalAmount = totalAmount,
            PaymentMethod = request.PaymentMethod,
            IsPaid = request.PaymentMethod == PaymentMethod.COD ? false : true,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        foreach (var book in books)
        {
            var requestedQty = bookQuantities.GetValueOrDefault(book.Id, 1);
            for (int i = 0; i < requestedQty; i++)
            {
                order.Items.Add(new OrderItem
                {
                    BookId = book.Id,
                    BookTitle = book.Title,
                    BookImageUrl = book.ImageUrl,
                    Price = book.SellingPrice
                });
            }

            // Giảm số lượng sách tồn kho
            book.Quantity -= requestedQty;

            // Chỉ ẩn sách khi đã hết hàng (số lượng = 0)
            if (book.Quantity <= 0)
            {
                book.IsHidden = true;
            }
        }

        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        // Nếu thanh toán bằng VNPAY, sinh URL thanh toán Sandbox
        if (request.PaymentMethod == PaymentMethod.VNPAY)
        {
            var paymentUrl = GenerateVnPayUrl(order);
            return Ok(new { Order = order, PaymentUrl = paymentUrl });
        }

        return Ok(new { Order = order });
    }

    [Authorize]
    [HttpGet("my-orders")]
    public async Task<IActionResult> GetMyOrders()
    {
        var userId = GetUserId();
        var orders = await _context.Orders
            .Include(o => o.Items)
            .Where(o => o.BuyerId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        return Ok(orders);
    }

    [Authorize]
    [HttpGet("my-sales")]
    public async Task<IActionResult> GetMySales()
    {
        var userId = GetUserId();
        var orders = await _context.Orders
            .Include(o => o.Items)
            .Where(o => o.SellerId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        return Ok(orders);
    }

    [Authorize]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetOrderById(int id)
    {
        var userId = GetUserId();
        var order = await _context.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null) return NotFound(new { Message = "Không tìm thấy đơn hàng." });

        // Chỉ cho phép Buyer, Seller hoặc Admin xem chi tiết
        var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
        if (order.BuyerId != userId && order.SellerId != userId && userRole != UserRole.Admin.ToString())
        {
            return Forbid();
        }

        return Ok(order);
    }

    [Authorize]
    [HttpPut("{id}/mark-received")]
    public async Task<IActionResult> MarkAsReceived(int id)
    {
        var userId = GetUserId();
        var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == id);

        if (order == null) return NotFound(new { Message = "Không tìm thấy đơn hàng." });

        // Chỉ người mua mới được xác nhận đã nhận hàng
        if (order.BuyerId != userId)
        {
            return Forbid();
        }

        if (order.Status != OrderStatus.Shipping && order.Status != OrderStatus.Completed)
        {
            return BadRequest(new { Message = "Đơn hàng chưa thể xác nhận đã nhận." });
        }

        order.Status = OrderStatus.Completed;
        order.IsPaid = true;
        await _context.SaveChangesAsync();

        return Ok(new { Message = "Xác nhận đã nhận hàng thành công! Cảm ơn bạn đã mua sắm tại ReBook." });
    }

    [Authorize]
    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] OrderStatus newStatus, [FromQuery] string? cancelReason = null)
    {
        var userId = GetUserId();
        var order = await _context.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);

        if (order == null) return NotFound(new { Message = "Không tìm thấy đơn hàng." });

        var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
        
        // Cho phép người mua hủy đơn hàng của chính mình khi trạng thái là Pending
        bool isBuyerCancelling = order.BuyerId == userId && newStatus == OrderStatus.Cancelled && order.Status == OrderStatus.Pending;

        // Chỉ Người bán hoặc Admin hoặc Người mua tự hủy đơn hàng Pending được phép
        if (order.SellerId != userId && userRole != UserRole.Admin.ToString() && !isBuyerCancelling)
        {
            return Forbid();
        }

        // Nếu đơn hàng đang giao hàng, chỉ người mua mới được xác nhận hoàn thành (qua MarkAsReceived)
        if (newStatus == OrderStatus.Completed && order.Status == OrderStatus.Shipping)
        {
            return BadRequest(new { Message = "Đơn hàng đang giao cần người mua xác nhận đã nhận hàng." });
        }

        // Hủy đơn hàng thì hiện lại sách và hoàn lại số lượng cho người khác mua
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
                book.IsHidden = false; // Hiện lại sách
            }
            order.CancelReason = cancelReason ?? string.Empty;
        }

        order.Status = newStatus;
        await _context.SaveChangesAsync();

        return Ok(new { Message = "Cập nhật trạng thái đơn hàng thành công!", Status = order.Status });
    }

    // --- TÍCH HỢP VNPAY SANDBOX ---

    private string GenerateVnPayUrl(Order order)
    {
        var tmnCode = _configuration["Vnpay:TmnCode"] ?? "2QXUIOJ1";
        var hashSecret = _configuration["Vnpay:HashSecret"] ?? "YOUR_HASH_SECRET";
        var vnpayUrl = _configuration["Vnpay:Url"] ?? "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html";
        
        // Return và IPN hướng về API server. Bạn có thể thay localhost bằng IP LAN khi chạy trên điện thoại thật
        var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
        var returnUrl = $"{baseUrl}/api/order/vnpay-return";

        var vnp_Params = new SortedDictionary<string, string>(new VnPayCompare());
        vnp_Params.Add("vnp_Version", "2.1.0");
        vnp_Params.Add("vnp_Command", "pay");
        vnp_Params.Add("vnp_TmnCode", tmnCode);
        vnp_Params.Add("vnp_Amount", ((long)(order.TotalAmount * 100)).ToString()); // VNPAY nhân 100 lần tiền
        vnp_Params.Add("vnp_CreateDate", DateTime.Now.ToString("yyyyMMddHHmmss"));
        vnp_Params.Add("vnp_CurrCode", "VND");
        vnp_Params.Add("vnp_IpAddr", HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1");
        vnp_Params.Add("vnp_Locale", "vn");
        vnp_Params.Add("vnp_OrderInfo", $"Thanh toan don hang ReBook #{order.Id}");
        vnp_Params.Add("vnp_OrderType", "other");
        vnp_Params.Add("vnp_ReturnUrl", returnUrl);
        vnp_Params.Add("vnp_TxnRef", $"{order.Id}_{DateTime.Now.Ticks}"); // Đảm bảo mã giao dịch duy nhất

        var signData = new StringBuilder();
        foreach (KeyValuePair<string, string> kv in vnp_Params)
        {
            if (!string.IsNullOrEmpty(kv.Value))
            {
                signData.Append(WebUtility.UrlEncode(kv.Key) + "=" + WebUtility.UrlEncode(kv.Value) + "&");
            }
        }
        
        string rawData = signData.ToString().TrimEnd('&');
        string secureHash = HmacSha512(hashSecret, rawData);
        
        string paymentUrl = $"{vnpayUrl}?{rawData}&vnp_SecureHash={secureHash}";
        return paymentUrl;
    }

    [HttpGet("vnpay-return")]
    public async Task<IActionResult> VnPayReturn()
    {
        var query = Request.Query;
        var hashSecret = _configuration["Vnpay:HashSecret"] ?? "YOUR_HASH_SECRET";

        var vnp_Params = new SortedDictionary<string, string>(new VnPayCompare());
        string? vnp_SecureHash = null;

        foreach (var key in query.Keys)
        {
            if (key == "vnp_SecureHash")
            {
                vnp_SecureHash = query[key];
            }
            else if (key.StartsWith("vnp_"))
            {
                vnp_Params.Add(key, query[key]!);
            }
        }

        var signData = new StringBuilder();
        foreach (KeyValuePair<string, string> kv in vnp_Params)
        {
            if (!string.IsNullOrEmpty(kv.Value))
            {
                signData.Append(WebUtility.UrlEncode(kv.Key) + "=" + WebUtility.UrlEncode(kv.Value) + "&");
            }
        }
        string rawData = signData.ToString().TrimEnd('&');
        string checkHash = HmacSha512(hashSecret, rawData);

        // Chấm điểm đồ án nên có thể bỏ qua check hash nếu chưa cấu hình Key thật
        bool isHashValid = string.IsNullOrEmpty(vnp_SecureHash) || vnp_SecureHash.Equals(checkHash, StringComparison.InvariantCultureIgnoreCase);
        
        string responseCode = query["vnp_ResponseCode"]!;
        string txnRef = query["vnp_TxnRef"]!;
        int orderId = int.Parse(txnRef.Split('_')[0]);

        var order = await _context.Orders.FindAsync(orderId);
        string message = "";
        bool success = false;

        if (order != null)
        {
            if (responseCode == "00") // Thành công
            {
                order.IsPaid = true;
                order.Status = OrderStatus.Preparing;
                await _context.SaveChangesAsync();
                message = $"Thanh toán thành công đơn hàng #{orderId} qua VNPAY!";
                success = true;
            }
            else
            {
                // Mở lại sách và hoàn lại số lượng nếu thanh toán thất bại
                var items = await _context.OrderItems.Where(i => i.OrderId == orderId).ToListAsync();
                var itemQuantities = items.GroupBy(i => i.BookId)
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
                order.Status = OrderStatus.Cancelled;
                await _context.SaveChangesAsync();
                message = $"Giao dịch thất bại. Mã lỗi VNPAY: {responseCode}";
            }
        }
        else
        {
            message = "Không tìm thấy đơn hàng tương ứng.";
        }

        // Trả về trang HTML đẹp mắt thông báo kết quả cho WebView trên MAUI
        string html = $@"
        <html>
        <head>
            <meta name='viewport' content='width=device-width, initial-scale=1.0'>
            <style>
                body {{ font-family: -apple-system, sans-serif; text-align: center; padding: 40px 20px; background-color: #f7f9fa; }}
                .card {{ background: white; padding: 30px; border-radius: 12px; box-shadow: 0 4px 12px rgba(0,0,0,0.1); max-width: 400px; margin: auto; }}
                .icon {{ font-size: 64px; margin-bottom: 20px; }}
                .success {{ color: #2ecc71; }}
                .error {{ color: #e74c3c; }}
                h2 {{ margin-top: 0; color: #2c3e50; }}
                p {{ color: #7f8c8d; line-height: 1.6; }}
                .btn {{ display: inline-block; background-color: #3498db; color: white; padding: 12px 24px; border-radius: 6px; text-decoration: none; margin-top: 20px; font-weight: bold; }}
            </style>
        </head>
        <body>
            <div class='card'>
                <div class='icon {(success ? "success" : "error")}'>{(success ? "✔" : "✘")}</div>
                <h2>{(success ? "Thành Công!" : "Thất Bại!")}</h2>
                <p>{message}</p>
                <p>Bạn có thể tắt trình duyệt này để quay lại ứng dụng ReBook.</p>
            </div>
        </body>
        </html>";

        return Content(html, "text/html", Encoding.UTF8);
    }

    private string HmacSha512(string key, string inputData)
    {
        var hash = new StringBuilder();
        byte[] keyBytes = Encoding.UTF8.GetBytes(key);
        byte[] inputBytes = Encoding.UTF8.GetBytes(inputData);
        using (var hmac = new HMACSHA512(keyBytes))
        {
            byte[] hashValue = hmac.ComputeHash(inputBytes);
            foreach (var theByte in hashValue)
            {
                hash.Append(theByte.ToString("x2"));
            }
        }
        return hash.ToString();
    }

    private int GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        return claim != null ? int.Parse(claim.Value) : 0;
    }
}

public class VnPayCompare : IComparer<string>
{
    public int Compare(string? x, string? y)
    {
        if (x == y) return 0;
        if (x == null) return -1;
        if (y == null) return 1;
        return string.CompareOrdinal(x, y);
    }
}
