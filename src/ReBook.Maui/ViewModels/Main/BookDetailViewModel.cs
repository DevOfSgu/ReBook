using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ReBook.Maui.Services;
using ReBook.Maui.Views.Main;
using ReBook.Shared;

namespace ReBook.Maui.ViewModels.Main;

public partial class BookDetailViewModel : ObservableObject, IQueryAttributable
{
    private readonly ApiService _apiService;
    private readonly CartService _cartService;
    private readonly IServiceProvider _serviceProvider;

    private Page? GetCurrentPage()
    {
        if (Application.Current?.Windows.Count > 0)
        {
            return Application.Current.Windows[0].Page;
        }
        return null;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAvailable))]
    private Book? _book;

    public bool IsAvailable => Book != null && Book.Quantity > 0;

    [ObservableProperty]
    private System.Collections.ObjectModel.ObservableCollection<string> _images = new();

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private int _currentImageIndex = 0;

    public BookDetailViewModel(ApiService apiService, CartService cartService, IServiceProvider serviceProvider)
    {
        _apiService = apiService;
        _cartService = cartService;
        _serviceProvider = serviceProvider;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("BookId", out var bookIdObj) && bookIdObj is int bookId)
        {
            LoadBookCommand.Execute(bookId);
        }
        else if (query.TryGetValue("Book", out var bookObj) && bookObj is Book book)
        {
            Book = book;
            LoadBookCommand.Execute(book.Id);
        }
    }

    [RelayCommand]
    public async Task LoadBook(int bookId)
    {
        IsLoading = true;
        Images.Clear();
        Images.Add("dotnet_bot.png"); // Loading placeholder
        try
        {
            var book = await _apiService.GetBookAsync(bookId);
            if (book != null)
            {
                Book = null; // Force UI to detach
                Book = book;
                UpdateImages();
            }
        }
        catch (Exception ex)
        {
            var page = GetCurrentPage();
            if (page != null)
            {
                await page.DisplayAlert("Lỗi", $"Không thể tải thông tin sách: {ex.Message}", "OK");
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void UpdateImages()
    {
        Images.Clear();
        if (Book != null)
        {
            if (!string.IsNullOrEmpty(Book.ImageUrl)) Images.Add(Book.ImageUrl);
            if (!string.IsNullOrEmpty(Book.ImageBackUrl)) Images.Add(Book.ImageBackUrl);
            if (!string.IsNullOrEmpty(Book.ImageInsideUrl)) Images.Add(Book.ImageInsideUrl);
        }
        if (Images.Count == 0)
        {
            Images.Add("dotnet_bot.png");
        }
        CurrentImageIndex = 0;
        OnPropertyChanged(nameof(IsAvailable));
    }

    [RelayCommand]
    private void NextImage()
    {
        if (Images.Count > 0)
        {
            CurrentImageIndex = (CurrentImageIndex + 1) % Images.Count;
        }
    }

    [RelayCommand]
    private void PreviousImage()
    {
        if (Images.Count > 0)
        {
            CurrentImageIndex = (CurrentImageIndex - 1 + Images.Count) % Images.Count;
        }
    }

    [RelayCommand]
    private async Task GoToSellerShop()
    {
        if (Book == null) return;

        try
        {
            if (Shell.Current != null)
            {
                var navigationParameter = new Dictionary<string, object>
                {
                    { "SellerId", Book.SellerId }
                };
                await Shell.Current.GoToAsync("SellerShopPage", navigationParameter);
            }
        }
        catch (Exception ex)
        {
            var page = GetCurrentPage();
            if (page != null)
            {
                _ = page.DisplayAlert("Lỗi", $"Không thể mở trang shop: {ex.Message}", "OK");
            }
        }
    }

    [RelayCommand]
    private async Task AddToCart()
    {
        if (Book == null) return;

        // Kiểm tra không tự mua sách của mình
        if (_apiService.CurrentUser != null && Book.SellerId == _apiService.CurrentUser.Id)
        {
            var page = GetCurrentPage();
            if (page != null)
            {                    await page.DisplayAlert("Thông báo", "Bạn không thể mua sách của chính mình!", "OK");
            }
            return;
        }

        try
        {
            _cartService.AddToCart(Book);
            await PopupService.ShowSuccessAsync("Đã thêm sách vào giỏ hàng!");
        }
        catch (Exception ex)
        {
            await PopupService.ShowErrorAsync($"Không thể thêm vào giỏ hàng: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task CallSeller()
    {
        if (Book?.Seller == null || string.IsNullOrWhiteSpace(Book.Seller.Phone))
        {
            var page = GetCurrentPage();
            if (page != null)
            {
                await page.DisplayAlert("Thông báo", "Không có số điện thoại người bán!", "OK");
            }
            return;
        }

        try
        {
            var phoneNumber = Book.Seller.Phone.Trim();
            var uri = $"tel:{phoneNumber}";
            await Launcher.OpenAsync(uri);
        }
        catch (Exception ex)
        {
            var page = GetCurrentPage();
            if (page != null)
            {
                await page.DisplayAlert("Lỗi", $"Không thể mở ứng dụng gọi điện: {ex.Message}", "OK");
            }
        }
    }

    [RelayCommand]
    private async Task GoBack()
    {
        try
        {
            var page = GetCurrentPage();
            if (page?.Navigation != null && page.Navigation.NavigationStack.Count > 1)
            {
                await page.Navigation.PopAsync();
            }
            else if (Application.Current?.MainPage is Shell shell)
            {
                await shell.GoToAsync("..");
            }
        }
        catch (Exception ex)
        {
            var page = GetCurrentPage();
            if (page != null)
            {
                await page.DisplayAlert("Lỗi", ex.Message, "OK");
            }
        }
    }
}
