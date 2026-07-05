using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;

namespace ReBook.Api.Services;

public class EmailService
{
    private readonly IConfiguration _configuration;

    public EmailService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<bool> SendOtpEmailAsync(string toEmail, string otpCode)
    {
        var host = _configuration["Smtp:Host"];
        var portStr = _configuration["Smtp:Port"];
        var enableSslStr = _configuration["Smtp:EnableSsl"];
        var username = _configuration["Smtp:Username"];
        var password = _configuration["Smtp:Password"];

        Console.WriteLine($"[SMTP] Host: '{host}', Port: '{portStr}', SSL: '{enableSslStr}', Username: '{username}'");

        // Bypass if configuration is empty or placeholders
        if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(username) || 
            username == "your-email@gmail.com" || string.IsNullOrEmpty(password))
        {
            Console.WriteLine($"[EMAIL MOCK] Gửi OTP {otpCode} tới email: {toEmail} (Cấu hình SMTP mặc định)");
            return true;
        }

        try
        {
            int port = int.TryParse(portStr, out var p) ? p : 587;
            bool enableSsl = !bool.TryParse(enableSslStr, out var s) || s;

            using var client = new SmtpClient(host, port)
            {
                Credentials = new NetworkCredential(username, password),
                EnableSsl = enableSsl
            };

            var mailMessage = new MailMessage
            {
                From = new MailAddress(username, "ReBook Support"),
                Subject = "Mã xác thực đăng ký tài khoản ReBook",
                Body = $"<h3>Mã xác thực OTP của bạn là: <strong>{otpCode}</strong></h3><p>Mã này có hiệu lực trong vòng 5 phút.</p>",
                IsBodyHtml = true
            };

            mailMessage.To.Add(toEmail);

            Console.WriteLine($"[SMTP] Sending to {toEmail}...");
            await client.SendMailAsync(mailMessage);
            Console.WriteLine($"[SMTP] Sent!");
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SMTP ERROR] Gửi mail qua {host} thất bại: {ex.Message}");
            Console.WriteLine($"[EMAIL MOCK FALLBACK] OTP {otpCode} cho {toEmail} (do SMTP lỗi)");
            return true; // Fallback to mock — không làm hỏng luồng đăng ký
        }
    }
}
