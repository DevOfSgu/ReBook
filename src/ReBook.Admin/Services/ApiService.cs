using System.Net.Http.Headers;
using System.Net.Http.Json;
using ReBook.Shared;

namespace ReBook.Admin.Services;

public class ApiService
{
    private readonly HttpClient _http;
    public string? Token { get; private set; }
    public User? CurrentUser { get; private set; }

    public ApiService(HttpClient http)
    {
        _http = http;
    }

    public async Task<(bool Success, string Error)> Login(string email, string password)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/login", new LoginRequest { Email = email, Password = password });
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
                if (result != null && result.User.Role == UserRole.Admin)
                {
                    Token = result.Token;
                    CurrentUser = result.User;
                    _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
                    return (true, string.Empty);
                }
                return (false, "Tài khoản không có quyền Admin.");
            }
            var err = await response.Content.ReadAsStringAsync();
            // Parse friendly message from JSON if possible
            try {
                var doc = System.Text.Json.JsonDocument.Parse(err);
                if (doc.RootElement.TryGetProperty("message", out var msg))
                    return (false, msg.GetString() ?? "Đăng nhập thất bại.");
            } catch { }
            return (false, "Email hoặc mật khẩu không chính xác.");
        }
        catch (Exception ex)
        {
            return (false, $"Exception: {ex.Message}");
        }
    }

    public void Logout()
    {
        Token = null;
        CurrentUser = null;
        _http.DefaultRequestHeaders.Authorization = null;
    }

    public async Task<DashboardStatsDto?> GetStats()
    {
        try
        {
            return await _http.GetFromJsonAsync<DashboardStatsDto>("api/admin/stats");
        }
        catch
        {
            return null;
        }
    }

    public async Task<List<User>?> GetUsers()
    {
        try
        {
            return await _http.GetFromJsonAsync<List<User>>("api/admin/users");
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> ToggleLockUser(int userId)
    {
        try
        {
            var response = await _http.PutAsync($"api/admin/user/{userId}/toggle-lock", null);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<List<Book>?> GetBooks()
    {
        try
        {
            return await _http.GetFromJsonAsync<List<Book>>("api/admin/books");
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> ToggleHideBook(int bookId)
    {
        try
        {
            var response = await _http.PutAsync($"api/book/{bookId}/toggle-hide", null);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<(bool Success, string Error, string AvatarUrl)> UpdateAvatar(byte[] imageBytes, string fileName)
    {
        try
        {
            using var content = new MultipartFormDataContent();
            var fileContent = new ByteArrayContent(imageBytes);
            fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("image/png");
            content.Add(fileContent, "image", fileName);

            var response = await _http.PostAsync("api/auth/avatar", content);
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
                if (result != null && result.TryGetValue("avatarUrl", out var avatarUrl))
                {
                    if (CurrentUser != null)
                    {
                        CurrentUser.AvatarUrl = avatarUrl;
                    }
                    return (true, string.Empty, avatarUrl);
                }
            }
            return (false, "Không thể cập nhật ảnh đại diện.", string.Empty);
        }
        catch (Exception ex)
        {
            return (false, ex.Message, string.Empty);
        }
    }

    public async Task<(bool Success, string Error)> UpdateProfile(User updatedUser)
    {
        try
        {
            var response = await _http.PutAsJsonAsync("api/auth/profile", updatedUser);
            if (response.IsSuccessStatusCode)
            {
                // API trả về { "message": "...", "user": { ... } }
                // nên cần parse nested JSON thay vì deserialize trực tiếp thành User
                var result = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
                if (result.TryGetProperty("user", out var userElement))
                {
                    var user = System.Text.Json.JsonSerializer.Deserialize<User>(userElement.GetRawText(), new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (user != null)
                    {
                        CurrentUser = user;
                    }
                }
                return (true, string.Empty);
            }
            return (false, "Cập nhật hồ sơ thất bại.");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public async Task<List<Order>?> GetOrders()
    {
        try
        {
            return await _http.GetFromJsonAsync<List<Order>>("api/admin/orders");
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> UpdateOrderStatus(int orderId, OrderStatus status, string? cancelReason = null)
    {
        try
        {
            var url = $"api/admin/order/{orderId}/status";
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
}
