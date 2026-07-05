using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ReBook.Maui.Services;
using ReBook.Maui.Views.Auth;
using ReBook.Shared;

namespace ReBook.Maui.ViewModels.Auth;

public partial class RegisterViewModel : ObservableObject
{
    private readonly ApiService _apiService;
    private readonly IServiceProvider _serviceProvider;

    public RegisterViewModel(ApiService apiService, IServiceProvider serviceProvider)
    {
        _apiService = apiService;
        _serviceProvider = serviceProvider;
    }

    private Page? GetCurrentPage()
    {
        if (Application.Current?.Windows.Count > 0)
        {
            return Application.Current.Windows[0].Page;
        }
        return null;
    }

    [ObservableProperty]
    private string _fullName = string.Empty;

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private string _confirmPassword = string.Empty;

    [ObservableProperty]
    private bool _isPasswordHidden = true;

    [ObservableProperty]
    private bool _isConfirmPasswordHidden = true;

    [ObservableProperty]
    private bool _isBusy;

    [RelayCommand]
    private void TogglePasswordVisibility()
    {
        IsPasswordHidden = !IsPasswordHidden;
    }

    [RelayCommand]
    private void ToggleConfirmPasswordVisibility()
    {
        IsConfirmPasswordHidden = !IsConfirmPasswordHidden;
    }

    [RelayCommand]
    private async Task RegisterAsync()
    {
        if (string.IsNullOrWhiteSpace(FullName) || string.IsNullOrWhiteSpace(Email) || 
            string.IsNullOrWhiteSpace(Password) || string.IsNullOrWhiteSpace(ConfirmPassword))
        {
            var page = GetCurrentPage();
            if (page != null)
            {
                await page.DisplayAlert("Lỗi", "Vui lòng nhập đầy đủ thông tin.", "OK");
            }
            return;
        }

        if (Password != ConfirmPassword)
        {
            var page = GetCurrentPage();
            if (page != null)
            {
                await page.DisplayAlert("Lỗi", "Mật khẩu xác nhận không khớp.", "OK");
            }
            return;
        }

        var request = new RegisterRequest
        {
            Email = Email,
            Password = Password,
            FullName = FullName,
            Phone = "",
            Address = ""
        };

        IsBusy = true;
        try
        {
            var (isSuccess, errorMessage) = await _apiService.RequestRegisterOtpAsync(request);
            if (isSuccess)
            {
                // Push OtpVerificationPage via NavigationPage (not Shell)
                var currentPage = GetCurrentPage();
                if (currentPage != null)
                {
                    var otpPage = _serviceProvider.GetRequiredService<OtpVerificationPage>();
                    if (otpPage.BindingContext is OtpVerificationViewModel otpVm)
                    {
                        otpVm.Email = Email;
                    }
                    await currentPage.Navigation.PushAsync(otpPage);
                }
            }
            else
            {
                var page = GetCurrentPage();
                if (page != null)
                {
                    await page.DisplayAlert("Lỗi", errorMessage, "OK");
                }
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task GoToLoginAsync()
    {
        var currentPage = GetCurrentPage();
        if (currentPage != null)
        {
            await currentPage.Navigation.PopAsync();
        }
    }
}
