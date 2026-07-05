using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ReBook.Maui.ViewModels.Auth;

public partial class ForgotPasswordViewModel : ObservableObject
{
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

    [RelayCommand]
    private async Task SendResetLinkAsync()
    {
        if (string.IsNullOrWhiteSpace(Email))
        {
            var page = GetCurrentPage();
            if (page != null)
            {
                await page.DisplayAlert("Lỗi", "Vui lòng nhập địa chỉ email.", "OK");
            }
            return;
        }

        // TODO: Call API to send reset link
        var successPage = GetCurrentPage();
        if (successPage != null)
        {
            await successPage.DisplayAlert("Thành công", "Hướng dẫn khôi phục mật khẩu đã được gửi đến email của bạn.", "OK");
            await successPage.Navigation.PopAsync();
        }
    }

    [RelayCommand]
    private async Task GoBackToLoginAsync()
    {
        var page = GetCurrentPage();
        if (page != null)
        {
            await page.Navigation.PopAsync();
        }
    }
}
