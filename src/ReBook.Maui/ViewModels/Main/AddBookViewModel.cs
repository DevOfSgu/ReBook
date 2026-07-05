using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using ReBook.Maui.Services;
using ReBook.Maui.Views.Main;
using ReBook.Shared;

namespace ReBook.Maui.ViewModels.Main;

public partial class AddBookViewModel : ObservableObject
{
    private readonly ApiService _apiService;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _author = string.Empty;

    [ObservableProperty]
    private string _coverPriceText = "0";

    [ObservableProperty]
    private string _sellingPriceText = "0";

    [ObservableProperty]
    private string _description = string.Empty;

    [ObservableProperty]
    private string _pickupAddress = string.Empty;

    [ObservableProperty]
    private int _quantity = 1;

    [ObservableProperty]
    private bool _isBusy;

    // Categories List
    public List<Category> Categories { get; } = new()
    {
        new Category { Id = 1, Name = "Giáo khoa - Giáo trình" },
        new Category { Id = 2, Name = "Văn học - Tiểu thuyết" },
        new Category { Id = 3, Name = "Kỹ năng sống" },
        new Category { Id = 4, Name = "Kinh tế - Kinh doanh" },
        new Category { Id = 5, Name = "Thiếu nhi" }
    };

    [ObservableProperty]
    private Category? _selectedCategory;

    // Conditions List
    public List<string> Conditions { get; } = new() { "Mới 100%", "Mới 90%", "Cũ" };

    [ObservableProperty]
    private string? _selectedCondition;

    // Images fields
    [ObservableProperty]
    private ImageSource? _imageSourceCover;

    [ObservableProperty]
    private ImageSource? _imageSourceBack;

    [ObservableProperty]
    private ImageSource? _imageSourceInside;

    private byte[]? _imageBytesCover;
    private byte[]? _imageBytesBack;
    private byte[]? _imageBytesInside;
    
    private string? _fileNameCover;
    private string? _fileNameBack;
    private string? _fileNameInside;

    [ObservableProperty]
    private string _imageCountText = "0/3";

    public AddBookViewModel(ApiService apiService)
    {
        _apiService = apiService;
        UpdateImageCount();
        _pickupAddress = _apiService.CurrentUser?.Address ?? string.Empty;

        CommunityToolkit.Mvvm.Messaging.WeakReferenceMessenger.Default.Register<ClearAddBookFormMessage>(this, (r, m) =>
        {
            ClearForm();
        });
    }

    [RelayCommand]
    private async Task SelectImageAsync(string position)
    {
        try
        {
            var result = await MediaPicker.Default.PickPhotoAsync(new MediaPickerOptions
            {
                Title = "Chọn ảnh sách"
            });

            if (result != null)
            {
                using var stream = await result.OpenReadAsync();
                using var memoryStream = new MemoryStream();
                await stream.CopyToAsync(memoryStream);
                var bytes = memoryStream.ToArray();

                var imageSource = ImageSource.FromStream(() => new MemoryStream(bytes));

                if (position == "Cover")
                {
                    _imageBytesCover = bytes;
                    _fileNameCover = result.FileName;
                    ImageSourceCover = imageSource;
                }
                else if (position == "Back")
                {
                    _imageBytesBack = bytes;
                    _fileNameBack = result.FileName;
                    ImageSourceBack = imageSource;
                }
                else if (position == "Inside")
                {
                    _imageBytesInside = bytes;
                    _fileNameInside = result.FileName;
                    ImageSourceInside = imageSource;
                }

                UpdateImageCount();
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Lỗi", $"Không thể tải ảnh: {ex.Message}", "OK");
        }
    }

    private void UpdateImageCount()
    {
        int count = 0;
        if (_imageBytesCover != null) count++;
        if (_imageBytesBack != null) count++;
        if (_imageBytesInside != null) count++;
        ImageCountText = $"{count}/3";
    }

    [RelayCommand]
    private async Task PublishBookAsync()
    {
        // Kiểm tra người dùng đã cập nhật số điện thoại chưa
        var currentUser = _apiService.CurrentUser;
        if (currentUser == null || string.IsNullOrWhiteSpace(currentUser.Phone))
        {
            await Shell.Current.DisplayAlert(
                "Thiếu thông tin",
                "Bạn cần cập nhật số điện thoại trong hồ sơ trước khi đăng bán sách.\n\nVào Hồ sơ → Chỉnh sửa hồ sơ để cập nhật.",
                "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(Title))
        {
            await Shell.Current.DisplayAlert("Thiếu thông tin", "Vui lòng nhập tên sách.", "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(Author))
        {
            await Shell.Current.DisplayAlert("Thiếu thông tin", "Vui lòng nhập tên tác giả.", "OK");
            return;
        }

        if (SelectedCategory == null)
        {
            await Shell.Current.DisplayAlert("Thiếu thông tin", "Vui lòng chọn thể loại sách.", "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(SelectedCondition))
        {
            await Shell.Current.DisplayAlert("Thiếu thông tin", "Vui lòng chọn tình trạng sách.", "OK");
            return;
        }

        if (!decimal.TryParse(CoverPriceText, out decimal coverPrice) || coverPrice < 0)
        {
            await Shell.Current.DisplayAlert("Dữ liệu không hợp lệ", "Giá gốc phải là số lớn hơn hoặc bằng 0.", "OK");
            return;
        }

        if (!decimal.TryParse(SellingPriceText, out decimal sellingPrice) || sellingPrice <= 0)
        {
            await Shell.Current.DisplayAlert("Dữ liệu không hợp lệ", "Giá bán phải là số lớn hơn 0.", "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(PickupAddress))
        {
            await Shell.Current.DisplayAlert("Thiếu thông tin", "Vui lòng nhập địa chỉ lấy hàng.", "OK");
            return;
        }

        // Map condition string to enum
        BookCondition condition = BookCondition.New100;
        if (SelectedCondition == "Mới 90%")
        {
            condition = BookCondition.New90;
        }
        else if (SelectedCondition == "Cũ")
        {
            condition = BookCondition.Old;
        }

        IsBusy = true;
        try
        {
            // We use the cover photo as the primary book image for the API
            var (isSuccess, errorMessage) = await _apiService.CreateBookAsync(
                Title,
                Author,
                coverPrice,
                sellingPrice,
                condition,
                Quantity,
                Description,
                SelectedCategory.Id,
                PickupAddress,
                _imageBytesCover,
                _fileNameCover ?? "cover.png",
                _imageBytesBack,
                _fileNameBack ?? "back.png",
                _imageBytesInside,
                _fileNameInside ?? "inside.png"
            );

            if (isSuccess)
            {
                await GetCurrentPage()?.DisplayAlert("Thành công", "Đăng tin bán sách thành công!", "OK");
                ClearForm();

                // Trigger home reload
                CommunityToolkit.Mvvm.Messaging.WeakReferenceMessenger.Default.Send(new ReloadHomeMessage());

                // Switch back to Home tab
                if (Application.Current?.MainPage is Shell shell && shell.CurrentPage is MainContainerPage containerPage)
                {
                    if (containerPage.BindingContext is MainContainerViewModel containerVm)
                    {
                        containerVm.SwitchTabCommand.Execute("0");
                    }
                }
            }
            else
            {
                await GetCurrentPage()?.DisplayAlert("Lỗi", errorMessage, "OK");
            }
        }
        catch (Exception ex)
        {
            await GetCurrentPage()?.DisplayAlert("Lỗi", $"Có lỗi xảy ra: {ex.Message}", "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void IncreaseQuantity()
    {
        if (Quantity < 999)
            Quantity++;
    }

    [RelayCommand]
    private void DecreaseQuantity()
    {
        if (Quantity > 1)
            Quantity--;
    }

    [RelayCommand]
    private void SaveDraft()
    {
        // Removed logic for save draft
    }

    private Page? GetCurrentPage()
    {
        return Application.Current?.Windows.FirstOrDefault()?.Page ?? Application.Current?.MainPage;
    }

    [RelayCommand]
    private async Task GoBackAsync()
    {
        // Switch back to Home tab
        if (Application.Current?.MainPage is Shell shell && shell.CurrentPage is MainContainerPage containerPage)
        {
            if (containerPage.BindingContext is MainContainerViewModel containerVm)
            {
                containerVm.SwitchTabCommand.Execute("0");
            }
        }
        await Task.CompletedTask;
    }

    [RelayCommand]
    private async Task ShowHelpAsync()
    {
        await GetCurrentPage()?.DisplayAlert("Trợ giúp", "Vui lòng nhập đầy đủ thông tin sách và đăng ít nhất 1 ảnh bìa để người mua dễ hình dung sản phẩm.", "OK");
    }

    public void ClearForm()
    {
        Title = string.Empty;
        Author = string.Empty;
        CoverPriceText = "0";
        SellingPriceText = "0";
        Description = string.Empty;
        SelectedCategory = null;
        SelectedCondition = null;
        Quantity = 1;
        _imageBytesCover = null;
        _imageBytesBack = null;
        _imageBytesInside = null;
        ImageSourceCover = null;
        ImageSourceBack = null;
        ImageSourceInside = null;
        UpdateImageCount();
        PickupAddress = _apiService.CurrentUser?.Address ?? string.Empty;
    }
}

public class ClearAddBookFormMessage { }
