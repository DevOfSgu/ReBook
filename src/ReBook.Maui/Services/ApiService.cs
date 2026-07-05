using System.Net.Http.Json;
using ReBook.Shared;
using System.Net.Http.Headers;
using ReBook.Maui.ViewModels.Main;

namespace ReBook.Maui.Services;

public class ApiService
{
    private readonly HttpClient _http;
    public string? Token { get; private set; }
    public User? CurrentUser { get; private set; }
    public string BaseUrl => _http.BaseAddress?.ToString() ?? "";

    public ApiService(HttpClient http)
    {
        _http = http;
    }

    public async Task<(bool IsSuccess, string ErrorMessage)> LoginAsync(string email, string password)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/login", new LoginRequest { Email = email, Password = password });
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
                if (result != null)
                {
                    Token = result.Token;
                    CurrentUser = result.User;
                    _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
                    
                    // Save token and user details for auto-login
                    await SaveTokenAsync(Token);
                    if (CurrentUser != null)
                    {
                        var userJson = System.Text.Json.JsonSerializer.Serialize(CurrentUser);
                        Preferences.Default.Set("current_user", userJson);
                    }
                    
                    return (true, string.Empty);
                }
            }

            // Parse error message từ API response (bao gồm locked, sai mật khẩu, etc.)
            try
            {
                var errBody = await response.Content.ReadAsStringAsync();
                var doc = System.Text.Json.JsonDocument.Parse(errBody);
                if (doc.RootElement.TryGetProperty("message", out var msg))
                {
                    return (false, msg.GetString() ?? "Email hoặc mật khẩu không đúng.");
                }
            }
            catch { }

            return (false, "Email hoặc mật khẩu không đúng.");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi kết nối máy chủ: {ex.Message}");
        }
    }

    public async Task<(bool IsSuccess, string ErrorMessage)> RequestRegisterOtpAsync(RegisterRequest request)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/register-request", request);
            if (response.IsSuccessStatusCode)
            {
                return (true, string.Empty);
            }

            var err = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
            var msg = err != null && err.TryGetValue("message", out var value) ? value : "Yêu cầu mã OTP thất bại.";
            return (false, msg);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi kết nối máy chủ: {ex.Message}");
        }
    }

    public async Task<(bool IsSuccess, string ErrorMessage)> VerifyRegisterOtpAsync(string email, string otp)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/register-verify", new VerifyOtpRequest { Email = email, Otp = otp });
            if (response.IsSuccessStatusCode)
            {
                return (true, string.Empty);
            }

            var err = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
            var msg = err != null && err.TryGetValue("message", out var value) ? value : "Xác thực mã OTP thất bại.";
            return (false, msg);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi kết nối máy chủ: {ex.Message}");
        }
    }

    public async Task<(bool IsSuccess, string ErrorMessage)> ResendRegisterOtpAsync(string email)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/register-resend-otp", new VerifyOtpRequest { Email = email });
            if (response.IsSuccessStatusCode)
            {
                return (true, string.Empty);
            }

            var err = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
            var msg = err != null && err.TryGetValue("message", out var value) ? value : "Gửi lại mã OTP thất bại.";
            return (false, msg);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi kết nối máy chủ: {ex.Message}");
        }
    }

    public async Task<List<Book>> GetBooksAsync()
    {
        try
        {
            var books = await _http.GetFromJsonAsync<List<Book>>("api/books");
            if (books != null)
            {
                foreach (var book in books)
                {
                    book.ImageUrl = NormalizeUrl(book.ImageUrl);
                    book.ImageBackUrl = NormalizeUrl(book.ImageBackUrl);
                    book.ImageInsideUrl = NormalizeUrl(book.ImageInsideUrl);
                }
            }
            return books ?? new List<Book>();
        }
        catch
        {
            return new List<Book>();
        }
    }

    public async Task<List<Book>> SearchBooksAsync(string search, BookCondition? condition = null, decimal? minPrice = null, decimal? maxPrice = null, string sort = "newest")
    {
        try
        {
            var query = System.Web.HttpUtility.ParseQueryString(string.Empty);
            query["search"] = search;
            if (condition.HasValue) query["condition"] = ((int)condition.Value).ToString();
            if (minPrice.HasValue) query["minPrice"] = minPrice.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (maxPrice.HasValue) query["maxPrice"] = maxPrice.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            query["sort"] = sort;
            
            var url = $"api/book?{query}";
            var books = await _http.GetFromJsonAsync<List<Book>>(url);
            if (books != null)
            {
                foreach (var book in books)
                {
                    book.ImageUrl = NormalizeUrl(book.ImageUrl);
                    book.ImageBackUrl = NormalizeUrl(book.ImageBackUrl);
                    book.ImageInsideUrl = NormalizeUrl(book.ImageInsideUrl);
                }
            }
            return books ?? new List<Book>();
        }
        catch
        {
            return new List<Book>();
        }
    }

    public async Task<List<Category>> GetCategoriesAsync()
    {
        // Mock categories since API doesn't have it yet
        return await Task.FromResult(new List<Category>
        {
            new Category { Id = 1, Name = "Sách giáo khoa" },
            new Category { Id = 2, Name = "Tiểu thuyết" }
        });
    }

    public async Task<List<Book>> GetBooksByCategoryAsync(int categoryId)
    {
        var allBooks = await GetBooksAsync();
        return allBooks.Where(b => b.CategoryId == categoryId).ToList();
    }

    public async Task<Book?> GetBookAsync(int bookId)
    {
        try
        {
            var book = await _http.GetFromJsonAsync<Book>($"api/books/{bookId}");
            if (book != null)
            {
                book.ImageUrl = NormalizeUrl(book.ImageUrl);
                book.ImageBackUrl = NormalizeUrl(book.ImageBackUrl);
                book.ImageInsideUrl = NormalizeUrl(book.ImageInsideUrl);
                if (book.Seller != null)
                {
                    book.Seller.AvatarUrl = NormalizeUrl(book.Seller.AvatarUrl);
                }
            }
            return book;
        }
        catch
        {
            return null;
        }
    }

    public async Task<List<Book>> GetBooksBySellerAsync(int sellerId)
    {
        try
        {
            var books = await _http.GetFromJsonAsync<List<Book>>($"api/books/seller/{sellerId}");
            if (books != null)
            {
                foreach (var book in books)
                {
                    book.ImageUrl = NormalizeUrl(book.ImageUrl);
                    book.ImageBackUrl = NormalizeUrl(book.ImageBackUrl);
                    book.ImageInsideUrl = NormalizeUrl(book.ImageInsideUrl);
                }
            }
            return books ?? new List<Book>();
        }
        catch
        {
            return new List<Book>();
        }
    }

    public async Task<User?> GetUserAsync(int userId)
    {
        try
        {
            var user = await _http.GetFromJsonAsync<User>($"api/auth/user/{userId}");
            if (user != null)
            {
                user.AvatarUrl = NormalizeUrl(user.AvatarUrl);
            }
            return user;
        }
        catch
        {
            return null;
        }
    }

    public async Task<List<Review>> GetReviewsAsync(int sellerId)
    {
        try
        {
            var reviews = await _http.GetFromJsonAsync<List<Review>>($"api/auth/user/{sellerId}/reviews");
            return reviews ?? new List<Review>();
        }
        catch
        {
            return new List<Review>();
        }
    }

    public async Task<UserProfileStats> GetProfileStatsAsync()
    {
        try
        {
            var stats = await _http.GetFromJsonAsync<UserProfileStats>("api/auth/profile-stats");
            return stats ?? new UserProfileStats();
        }
        catch
        {
            return new UserProfileStats();
        }
    }

    /// <summary>
    /// Kiểm tra tài khoản còn hoạt động không. Nếu bị khóa → tự động logout.
    /// Gọi sau mỗi lần load trang chính hoặc khi app resume.
    /// </summary>
    public async Task<bool> CheckAccountActiveAsync()
    {
        if (string.IsNullOrEmpty(Token))
            return true; // Chưa login, không cần check

        try
        {
            var response = await _http.GetAsync("api/auth/check-status");
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync();
                try
                {
                    var doc = System.Text.Json.JsonDocument.Parse(body);
                    if (doc.RootElement.TryGetProperty("isLocked", out var locked) && locked.GetBoolean())
                    {
                        // Tài khoản bị khóa — force logout
                        Logout();
                        return false;
                    }
                }
                catch { }
                return true;
            }

            var result = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
            if (result.TryGetProperty("isLocked", out var isLocked) && isLocked.GetBoolean())
            {
                Logout();
                return false;
            }

            return true;
        }
        catch
        {
            // Lỗi mạng — không block user, vẫn cho dùng tiếp
            return true;
        }
    }

    public void Logout()
    {
        Token = null;
        CurrentUser = null;
        _http.DefaultRequestHeaders.Authorization = null;
        RemoveToken();
        Preferences.Default.Remove("current_user");
    }

    public async Task<bool> AutoLoginAsync()
    {
        try
        {
            var token = await GetTokenAsync();
            var userJson = Preferences.Default.Get("current_user", string.Empty);

            if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(userJson))
            {
                return false;
            }

            var user = System.Text.Json.JsonSerializer.Deserialize<User>(userJson);
            if (user == null)
            {
                return false;
            }

            Token = token;
            CurrentUser = user;
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);

            // Kiểm tra tài khoản có bị khóa không — nếu bị khóa thì clear login
            var isActive = await CheckAccountActiveAsync();
            return isActive;
        }
        catch
        {
            return false;
        }
    }

    public async Task<(bool IsSuccess, string ErrorMessage)> CreateBookAsync(
        string title, 
        string author, 
        decimal coverPrice, 
        decimal sellingPrice, 
        BookCondition condition, 
        int quantity,
        string description, 
        int? categoryId, 
        string pickupAddress,
        byte[]? imageBytes, 
        string fileName,
        byte[]? imageBytesBack,
        string fileNameBack,
        byte[]? imageBytesInside,
        string fileNameInside)
    {
        try
        {
            using var content = new MultipartFormDataContent();
            content.Add(new StringContent(title), "title");
            content.Add(new StringContent(author), "author");
            content.Add(new StringContent(coverPrice.ToString(System.Globalization.CultureInfo.InvariantCulture)), "coverPrice");
            content.Add(new StringContent(sellingPrice.ToString(System.Globalization.CultureInfo.InvariantCulture)), "sellingPrice");
            content.Add(new StringContent(((int)condition).ToString()), "condition");
            content.Add(new StringContent(quantity.ToString()), "quantity");
            content.Add(new StringContent(description ?? string.Empty), "description");
            content.Add(new StringContent(pickupAddress ?? string.Empty), "pickupAddress");
            
            if (categoryId.HasValue)
            {
                content.Add(new StringContent(categoryId.Value.ToString()), "categoryId");
            }

            if (imageBytes != null && imageBytes.Length > 0)
            {
                var imageContent = new ByteArrayContent(imageBytes);
                imageContent.Headers.ContentType = MediaTypeHeaderValue.Parse("image/png");
                content.Add(imageContent, "image", string.IsNullOrEmpty(fileName) ? "book.png" : fileName);
            }
            if (imageBytesBack != null && imageBytesBack.Length > 0)
            {
                var imageBackContent = new ByteArrayContent(imageBytesBack);
                imageBackContent.Headers.ContentType = MediaTypeHeaderValue.Parse("image/png");
                content.Add(imageBackContent, "imageBack", string.IsNullOrEmpty(fileNameBack) ? "book_back.png" : fileNameBack);
            }
            if (imageBytesInside != null && imageBytesInside.Length > 0)
            {
                var imageInsideContent = new ByteArrayContent(imageBytesInside);
                imageInsideContent.Headers.ContentType = MediaTypeHeaderValue.Parse("image/png");
                content.Add(imageInsideContent, "imageInside", string.IsNullOrEmpty(fileNameInside) ? "book_inside.png" : fileNameInside);
            }

            var response = await _http.PostAsync("api/book", content);
            if (response.IsSuccessStatusCode)
            {
                return (true, string.Empty);
            }

            var err = await response.Content.ReadAsStringAsync();
            try
            {
                var doc = System.Text.Json.JsonDocument.Parse(err);
                if (doc.RootElement.TryGetProperty("message", out var msg))
                {
                    return (false, msg.GetString() ?? "Đăng tin thất bại.");
                }
            }
            catch { }
            return (false, "Đăng tin thất bại. Vui lòng thử lại.");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi kết nối máy chủ: {ex.Message}");
        }
    }

    public async Task<(bool IsSuccess, string ErrorMessage, User? User)> UpdateProfileAsync(User model)
    {
        try
        {
            var response = await _http.PutAsJsonAsync("api/auth/profile", model);
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
                var userElement = result.GetProperty("user");
                var updatedUser = System.Text.Json.JsonSerializer.Deserialize<User>(userElement.GetRawText(), new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                
                if (updatedUser != null)
                {
                    CurrentUser = updatedUser;
                    Preferences.Default.Set("current_user", System.Text.Json.JsonSerializer.Serialize(updatedUser));
                    return (true, string.Empty, updatedUser);
                }
            }
            return (false, "Cập nhật hồ sơ thất bại.", null);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi kết nối máy chủ: {ex.Message}", null);
        }
    }

    public async Task<List<Order>> GetMyOrdersAsync()
    {
        try
        {
            var orders = await _http.GetFromJsonAsync<List<Order>>("api/order/my-orders");
            if (orders != null)
            {
                foreach (var order in orders)
                {
                    foreach (var item in order.Items)
                    {
                        item.BookImageUrl = NormalizeUrl(item.BookImageUrl);
                    }
                }
            }
            return orders ?? new List<Order>();
        }
        catch
        {
            return new List<Order>();
        }
    }

    public async Task<List<Order>> GetMySalesAsync()
    {
        try
        {
            var orders = await _http.GetFromJsonAsync<List<Order>>("api/order/my-sales");
            if (orders != null)
            {
                foreach (var order in orders)
                {
                    foreach (var item in order.Items)
                    {
                        item.BookImageUrl = NormalizeUrl(item.BookImageUrl);
                    }
                }
            }
            return orders ?? new List<Order>();
        }
        catch
        {
            return new List<Order>();
        }
    }

    public async Task<bool> UpdateOrderStatusAsync(int orderId, OrderStatus status, string? cancelReason = null)
    {
        try
        {
            var url = $"api/order/{orderId}/status";
            if (!string.IsNullOrEmpty(cancelReason))
            {
                url += $"?cancelReason={Uri.EscapeDataString(cancelReason)}";
            }
            var response = await _http.PutAsJsonAsync(url, status);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<(bool Success, string Message)> MarkOrderAsReceivedAsync(int orderId)
    {
        try
        {
            var response = await _http.PutAsync($"api/order/{orderId}/mark-received", null);
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
                var msg = result.GetProperty("message").GetString() ?? "Xác nhận thành công!";
                return (true, msg);
            }
            var err = await response.Content.ReadAsStringAsync();
            try
            {
                var doc = System.Text.Json.JsonDocument.Parse(err);
                if (doc.RootElement.TryGetProperty("message", out var m))
                    return (false, m.GetString() ?? "Lỗi");
            }
            catch { }
            return (false, "Không thể xác nhận.");
        }
        catch
        {
            return (false, "Lỗi kết nối máy chủ.");
        }
    }

    public async Task<(bool Success, string Message)> SubmitReviewAsync(Review review)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/review", review);
            if (response.IsSuccessStatusCode)
            {
                return (true, string.Empty);
            }

            var err = await response.Content.ReadAsStringAsync();
            try
            {
                var doc = System.Text.Json.JsonDocument.Parse(err);
                if (doc.RootElement.TryGetProperty("message", out var m))
                    return (false, m.GetString() ?? "Lỗi");
            }
            catch { }
            return (false, "Không thể gửi đánh giá.");
        }
        catch
        {
            return (false, "Lỗi kết nối máy chủ.");
        }
    }



    public async Task<string?> ChatAsync(string message, List<ChatMessageDto> history)
    {
        try
        {
            var request = new ChatRequest
            {
                Message = message,
                History = history
            };
            var response = await _http.PostAsJsonAsync("api/chatbot/chat", request);
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ChatResponse>();
                return result?.Reply;
            }
            // Log chi tiết lỗi từ server để debug
            var errorBody = await response.Content.ReadAsStringAsync();
            System.Diagnostics.Debug.WriteLine($"[ChatAsync] Server error {(int)response.StatusCode}: {errorBody}");
            return null;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ChatAsync] Exception: {ex.Message}");
            return null;
        }
    }

    public async Task<(bool IsSuccess, string ErrorMessage)> CreateOrderAsync(CreateOrderRequestDto request)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/order", request);
            if (response.IsSuccessStatusCode)
            {
                return (true, string.Empty);
            }

            var err = await response.Content.ReadAsStringAsync();
            try
            {
                var doc = System.Text.Json.JsonDocument.Parse(err);
                if (doc.RootElement.TryGetProperty("message", out var msg))
                {
                    return (false, msg.GetString() ?? "Đặt hàng thất bại.");
                }
            }
            catch { }
            return (false, "Đặt hàng thất bại. Vui lòng thử lại.");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi kết nối máy chủ: {ex.Message}");
        }
    }

    public async Task<(bool IsSuccess, string ErrorMessage, string AvatarUrl)> UpdateAvatarAsync(byte[] imageBytes, string fileName)
    {
        try
        {
            using var content = new MultipartFormDataContent();
            var imageContent = new ByteArrayContent(imageBytes);
            imageContent.Headers.ContentType = MediaTypeHeaderValue.Parse("image/png");
            content.Add(imageContent, "image", string.IsNullOrEmpty(fileName) ? "avatar.png" : fileName);

            var response = await _http.PostAsync("api/auth/avatar", content);
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
                var avatarUrl = result.GetProperty("avatarUrl").GetString();
                
                if (CurrentUser != null && avatarUrl != null)
                {
                    var normalizedAvatarUrl = NormalizeUrl(avatarUrl);
                    CurrentUser.AvatarUrl = normalizedAvatarUrl;
                    Preferences.Default.Set("current_user", System.Text.Json.JsonSerializer.Serialize(CurrentUser));
                    return (true, string.Empty, normalizedAvatarUrl);
                }
            }
            return (false, "Cập nhật ảnh đại diện thất bại.", string.Empty);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi kết nối máy chủ: {ex.Message}", string.Empty);
        }
    }

    private async Task SaveTokenAsync(string token)
    {
        try
        {
            await SecureStorage.Default.SetAsync("auth_token", token);
        }
        catch
        {
            // Fallback for Windows unpackaged apps where SecureStorage is not supported
            Preferences.Default.Set("auth_token_fallback", token);
        }
    }

    private async Task<string?> GetTokenAsync()
    {
        try
        {
            return await SecureStorage.Default.GetAsync("auth_token");
        }
        catch
        {
            return Preferences.Default.Get("auth_token_fallback", string.Empty);
        }
    }

    private void RemoveToken()
    {
        try
        {
            SecureStorage.Default.Remove("auth_token");
        }
        catch
        {
        }
        Preferences.Default.Remove("auth_token_fallback");
    }

    private string NormalizeUrl(string? url)
    {
        if (string.IsNullOrEmpty(url))
            return string.Empty;

        var baseUrl = BaseUrl.TrimEnd('/');

        if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            var cleanUrl = url.StartsWith("/") ? url : $"/{url}";
            return $"{baseUrl}{cleanUrl}";
        }

        if (url.Contains("localhost") || url.Contains("127.0.0.1"))
        {
            try
            {
                var uri = new Uri(url);
                var resolvedUrl = $"{baseUrl}{uri.PathAndQuery}";
                return resolvedUrl;
            }
            catch
            {
                // Fallback
            }
        }

        // Ép sang https nếu BaseUrl sử dụng https để tránh lỗi bảo mật cleartext của Android/iOS
        if (baseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && 
            url.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
        {
            url = "https://" + url.Substring(7);
        }

        return url;
    }
}
