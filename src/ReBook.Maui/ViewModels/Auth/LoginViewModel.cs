using System;
using Microsoft.Extensions.DependencyInjection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ReBook.Maui.Services;
using ReBook.Maui.Views.Auth;
using ReBook.Maui.Views.Main;

namespace ReBook.Maui.ViewModels.Auth;

public partial class LoginViewModel : ObservableObject
{
    private readonly ApiService _apiService;
    private readonly IServiceProvider _serviceProvider;

    public LoginViewModel(ApiService apiService, IServiceProvider serviceProvider)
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
    private string _email = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private bool _isPasswordHidden = true;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _isAutoLoggingIn = true;

    [RelayCommand]
    private void TogglePasswordVisibility()
    {
        IsPasswordHidden = !IsPasswordHidden;
    }

    [RelayCommand]
    private void ToggleConfirmPasswordVisibility()
    {
        // Placeholder
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
            {
                var page = GetCurrentPage();
                if (page != null)
                {
                    await page.DisplayAlert("Lỗi", "Vui lòng nhập đầy đủ Email và Mật khẩu.", "OK");
                }
                return;
            }

            IsBusy = true;
            try
            {
                var (isSuccess, errorMessage) = await _apiService.LoginAsync(Email, Password);

                if (isSuccess)
                {
                    await NavigateToMainPageAsync();
                }
                else
                {
                    var page = GetCurrentPage();
                    if (page != null)
                    {
                        await page.DisplayAlert("Đăng nhập thất bại", errorMessage, "OK");
                    }
                }
            }
            finally
            {
                IsBusy = false;
            }
        }
        catch (Exception ex)
        {
            var page = GetCurrentPage();
            if (page != null)
            {
                await page.DisplayAlert("Lỗi Hệ Thống (Fatal)", $"Lỗi: {ex.Message}\n\nStack: {ex.StackTrace}", "OK");
            }
        }
    }

    private bool _checkingAutoLogin = false;

    public async Task CheckAutoLoginAsync()
    {
        if (_checkingAutoLogin) return;
        _checkingAutoLogin = true;
        IsAutoLoggingIn = true;
        try
        {
            var isAutoLoggedIn = await _apiService.AutoLoginAsync();
            if (isAutoLoggedIn)
            {
                await NavigateToMainPageAsync();
            }
            else
            {
                IsAutoLoggingIn = false;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Auto-login error: {ex.Message}");
            IsAutoLoggingIn = false;
        }
        finally
        {
            _checkingAutoLogin = false;
        }
    }

    [RelayCommand]
    private async Task GoToRegisterAsync()
    {
        try
        {
            var currentPage = GetCurrentPage();
            if (currentPage != null)
            {
                var registerPage = _serviceProvider.GetRequiredService<RegisterPage>();
                await currentPage.Navigation.PushAsync(registerPage);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ERROR] GoToRegister: {ex.Message}");
            if (Shell.Current != null)
                await Shell.Current.GoToAsync("RegisterPage");
        }
    }

    [RelayCommand]
    private async Task GoToForgotPasswordAsync()
    {
        try
        {
            var currentPage = GetCurrentPage();
            if (currentPage != null)
            {
                var forgotPage = _serviceProvider.GetRequiredService<ForgotPasswordPage>();
                await currentPage.Navigation.PushAsync(forgotPage);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ERROR] GoToForgotPassword: {ex.Message}");
            if (Shell.Current != null)
                await Shell.Current.GoToAsync("ForgotPasswordPage");
        }
    }

    private async Task NavigateToMainPageAsync()
    {
        try
        {
            // Swap from LoginPage (NavigationPage) to AppShell (MainContainerPage)
            if (Application.Current is App app)
            {
                app.SwitchToMainShell();
            }
            else
            {
                // Fallback: try Shell navigation if AppShell is already active
                if (Shell.Current != null)
                {
                    await Shell.Current.GoToAsync("//MainContainerPage");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("[ERROR] App is not App instance, cannot navigate");
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ERROR] NavigateToMainPage: {ex.Message}");
            var page = GetCurrentPage();
            if (page != null)
            {
                await page.DisplayAlert("Lỗi Chuyển Trang",
                    $"Không thể mở trang chính: {ex.Message}. Vui lòng thử lại.", "OK");
            }
        }
    }
}
