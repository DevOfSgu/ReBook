using System.Timers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ReBook.Maui.Services;
using Timer = System.Timers.Timer;

namespace ReBook.Maui.ViewModels.Auth;

[QueryProperty(nameof(Email), "Email")]
public partial class OtpVerificationViewModel : ObservableObject, IDisposable
{
    private readonly ApiService _apiService;
    private Timer _countdownTimer;

    public OtpVerificationViewModel(ApiService apiService)
    {
        _apiService = apiService;
        StartCountdown();
    }

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _otpChar1 = string.Empty;
    [ObservableProperty]
    private string _otpChar2 = string.Empty;
    [ObservableProperty]
    private string _otpChar3 = string.Empty;
    [ObservableProperty]
    private string _otpChar4 = string.Empty;
    [ObservableProperty]
    private string _otpChar5 = string.Empty;
    [ObservableProperty]
    private string _otpChar6 = string.Empty;

    [ObservableProperty]
    private int _remainingSeconds = 28;

    [ObservableProperty]
    private bool _canResend = false;

    [ObservableProperty]
    private bool _isBusy;

    private void StartCountdown()
    {
        RemainingSeconds = 28;
        CanResend = false;
        
        _countdownTimer?.Stop();
        _countdownTimer?.Dispose();

        _countdownTimer = new Timer(1000);
        _countdownTimer.Elapsed += (s, e) =>
        {
            if (RemainingSeconds > 0)
            {
                RemainingSeconds--;
            }
            else
            {
                _countdownTimer.Stop();
                CanResend = true;
            }
        };
        _countdownTimer.Start();
    }

    private Page? GetCurrentPage()
    {
        if (Application.Current?.Windows.Count > 0)
        {
            return Application.Current.Windows[0].Page;
        }
        return null;
    }

    [RelayCommand]
    private async Task VerifyOtpAsync()
    {
        var otp = $"{OtpChar1}{OtpChar2}{OtpChar3}{OtpChar4}{OtpChar5}{OtpChar6}";
        if (otp.Length < 6)
        {
            var page = GetCurrentPage();
            if (page != null)
                await page.DisplayAlert("Lỗi", "Vui lòng nhập đầy đủ mã OTP.", "OK");
            return;
        }

        IsBusy = true;
        try
        {
            var (isSuccess, errorMessage) = await _apiService.VerifyRegisterOtpAsync(Email, otp);
            if (isSuccess)
            {
                var page = GetCurrentPage();
                if (page != null)
                {
                    await page.DisplayAlert("Thành công", "Xác thực OTP và đăng ký tài khoản thành công!", "OK");
                    // Pop back to LoginPage (root of NavigationPage)
                    await page.Navigation.PopToRootAsync();
                }
            }
            else
            {
                var page = GetCurrentPage();
                if (page != null)
                    await page.DisplayAlert("Lỗi", errorMessage, "OK");
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ResendOtpAsync()
    {
        if (CanResend)
        {
            IsBusy = true;
            try
            {
                var (isSuccess, errorMessage) = await _apiService.ResendRegisterOtpAsync(Email);
                if (isSuccess)
                {
                    var page = GetCurrentPage();
                    if (page != null)
                        await page.DisplayAlert("Thông báo", "Đã gửi lại mã OTP mới vào email của bạn.", "OK");
                    StartCountdown();
                }
                else
                {
                    var page = GetCurrentPage();
                    if (page != null)
                        await page.DisplayAlert("Lỗi", errorMessage, "OK");
                }
            }
            finally
            {
                IsBusy = false;
            }
        }
    }

    [RelayCommand]
    private async Task GoBackToEmailInputAsync()
    {
        // Go back to the previous page (Register page) via NavigationPage
        var currentPage = GetCurrentPage();
        if (currentPage != null)
        {
            await currentPage.Navigation.PopAsync();
        }
    }

    public void Dispose()
    {
        _countdownTimer?.Stop();
        _countdownTimer?.Dispose();
    }
}
