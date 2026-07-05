using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ReBook.Maui.Services;
using ReBook.Shared;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;

namespace ReBook.Maui.ViewModels.Main;

public partial class EditProfileViewModel : ObservableObject
{
    private readonly ApiService _apiService;

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _fullName = string.Empty;

    [ObservableProperty]
    private string _phone = string.Empty;

    [ObservableProperty]
    private string _address = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    public EditProfileViewModel(ApiService apiService)
    {
        _apiService = apiService;
        
        // Fill existing data if any
        if (_apiService.CurrentUser != null)
        {
            Email = _apiService.CurrentUser.Email ?? "";
            FullName = _apiService.CurrentUser.FullName ?? "";
            Phone = _apiService.CurrentUser.Phone ?? "";
            Address = _apiService.CurrentUser.Address ?? "";
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (IsBusy) return;

        if (string.IsNullOrWhiteSpace(FullName))
        {
            await Application.Current!.MainPage!.DisplayAlert("Lỗi", "Vui lòng nhập họ tên.", "OK");
            return;
        }

        IsBusy = true;
        try
        {
            var updatedUser = new User
            {
                FullName = FullName,
                Phone = Phone,
                Address = Address
            };

            var (isSuccess, errorMessage, user) = await _apiService.UpdateProfileAsync(updatedUser);

            if (isSuccess)
        {
            await Application.Current!.MainPage!.DisplayAlert("Thành công", "Cập nhật hồ sơ thành công.", "OK");
            await Shell.Current.GoToAsync("..");
        }
        else
        {
            await Application.Current!.MainPage!.DisplayAlert("Lỗi", errorMessage, "OK");
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task GoBackAsync()
    {
        await Shell.Current.GoToAsync("..");
    }
}
