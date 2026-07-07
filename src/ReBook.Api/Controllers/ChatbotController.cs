using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using ReBook.Shared;

namespace ReBook.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ChatbotController : ControllerBase
{
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;

    public ChatbotController(IConfiguration configuration, IHttpClientFactory httpClientFactory)
    {
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
    }

    [HttpPost("chat")]
    public async Task<IActionResult> Chat([FromBody] ChatRequest request)
    {
        var apiKey = _configuration["Groq:ApiKey"];
        var model = _configuration["Groq:Model"] ?? "llama3-70b-8192";

        // Fallback chuyên nghiệp khi API key chưa được cấu hình
        if (string.IsNullOrEmpty(apiKey))
        {
            var fallbackReply = "Xin chào! Tôi là trợ lý ảo của ReBook. Tôi có thể hỗ trợ gì cho bạn !: \n" +
                                "- Phí ship đồng giá: 20.000đ.\n" +
                                "- Cổng thanh toán hỗ trợ: COD (tiền mặt) và Chuyển khoản ngân hàng.\n" +
                                "- Bạn có thể vừa đăng bán sách cũ vừa mua sách của người khác bằng cùng một tài khoản.";
            return Ok(new ChatResponse { Reply = fallbackReply });
        }

        try
        {
            var client = _httpClientFactory.CreateClient();
            var url = "https://api.groq.com/openai/v1/chat/completions";
            client.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

            // Định dạng system instruction hướng dẫn hành vi chatbot hỗ trợ ReBook
            var systemPrompt = "Bạn là trợ lý ảo hỗ trợ khách hàng của ReBook - nền tảng thanh lý sách cũ C2C (User-to-User).\n" +
                               "Hãy trả lời khách hàng thân thiện, ngắn gọn và tập trung vào các thông tin sau:\n" +
                               "1. Tài khoản: Một tài khoản dùng chung cho cả mua và bán sách.\n" +
                               "2. Đăng bán sách: Điền form, tải từ 1-3 ảnh thực tế của sách.\n" +
                               "3. Phí ship: Đồng giá toàn quốc là 20.000đ.\n" +
                               "4. Thanh toán: COD (tiền mặt khi nhận hàng) và Chuyển khoản ngân hàng.\n" +
                               "5. Giao dịch trực tiếp: Người mua liên hệ với người bán bằng cách click nút Gọi điện trực tiếp trên trang chi tiết sách.\n" +
                               "Hãy trả lời bằng Tiếng Việt và tự nhiên.";

            // Xây dựng payload gọi Groq API
            var messages = new List<object>();

            messages.Add(new { role = "system", content = systemPrompt });

            // Thêm các tin nhắn lịch sử (nếu có)
            if (request.History != null)
            {
                foreach (var msg in request.History)
                {
                    messages.Add(new
                    {
                        role = msg.Role == "model" ? "assistant" : "user",
                        content = msg.Parts
                    });
                }
            }

            // Thêm tin nhắn mới nhất của user
            messages.Add(new
            {
                role = "user",
                content = request.Message
            });

            var payload = new
            {
                model = model,
                messages = messages
            };

            var response = await client.PostAsJsonAsync(url, payload);

            if (!response.IsSuccessStatusCode)
            {
                var errContent = await response.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"[ChatbotController] Groq API error: {errContent}");
                
                string fallbackReply;
                if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                {
                    fallbackReply = "🤖 Hệ thống AI đang quá tải. Bạn có thể tham khảo nhanh thông tin sau:\n" +
                                    "• Phí ship: Đồng giá 20.000đ toàn quốc.\n" +
                                    "• Thanh toán: COD (tiền mặt khi nhận) hoặc Chuyển khoản ngân hàng.\n" +
                                    "• Đăng sách: Vào tab 'Đăng tin', điền thông tin và đăng ít nhất 1 ảnh thực tế.\n" +
                                    "• Liên hệ: Click nút 'Gọi điện trực tiếp' tại trang chi tiết sách để liên lạc người bán.";
                }
                else
                {
                    fallbackReply = "Hiện tại máy chủ AI đang gặp trục trặc. Vui lòng thử lại sau giây lát.";
                }

                return Ok(new ChatResponse { Reply = fallbackReply });
            }

            var jsonResult = await response.Content.ReadFromJsonAsync<JsonElement>();
            
            // Trích xuất văn bản trả về từ cấu trúc json của Groq
            string reply = "";
            try
            {
                reply = jsonResult
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString() ?? "";
            }
            catch
            {
                reply = "Xin lỗi, tôi không thể xử lý câu trả lời từ hệ thống AI lúc này.";
            }

            // Loại bỏ các ký tự Markdown (như dấu **) để hiển thị đẹp hơn trên app Mobile
            reply = reply.Replace("**", "");

            return Ok(new ChatResponse { Reply = reply });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Message = "Lỗi hệ thống khi gọi Groq chatbot", Error = ex.Message });
        }
    }
}
