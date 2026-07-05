using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;

namespace ReBook.Maui.Services;

public static class PopupService
{
    private static Page? GetCurrentPage()
    {
        if (Application.Current?.Windows.Count > 0)
        {
            return Application.Current.Windows[0].Page;
        }
        return null;
    }

    private static async Task ShowOnCurrentPage(string title, string message, string cancel = "OK")
    {
        var page = GetCurrentPage();
        if (page != null)
        {
            await page.DisplayAlert(title, message, cancel);
        }
    }

    public static async Task ShowAlertAsync(string title, string message, string cancel = "OK")
    {
        await ShowOnCurrentPage(title, message, cancel);
    }

    public static async Task ShowSuccessAsync(string message)
    {
        try
        {
            // Toast xanh lá - màu success của app
            var toast = Toast.Make(message, ToastDuration.Short, 14);
            await toast.Show();
        }
        catch
        {
            // Fallback: dùng DisplayAlert với màu
            await ShowOnCurrentPage("✅ Thành công", message);
        }
    }

    public static async Task ShowErrorAsync(string message)
    {
        try
        {
            var toast = Toast.Make(message, ToastDuration.Long, 14);
            await toast.Show();
        }
        catch
        {
            await ShowOnCurrentPage("❌ Lỗi", message);
        }
    }

    public static async Task<bool> ShowConfirmAsync(string title, string message, string accept = "Xác nhận", string cancel = "Hủy")
    {
        var page = GetCurrentPage();
        if (page != null)
        {
            return await page.DisplayAlert(title, message, accept, cancel);
        }
        return false;
    }
}
