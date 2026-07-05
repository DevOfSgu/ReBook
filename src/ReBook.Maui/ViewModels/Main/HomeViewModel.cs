using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ReBook.Maui.Services;
using ReBook.Maui.Views.Main;
using ReBook.Shared;
using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.Messaging;

namespace ReBook.Maui.ViewModels.Main;

public class ReloadHomeMessage { }

public partial class HomeViewModel : ObservableObject
{
    private readonly ApiService _apiService;
    private readonly CartService _cartService;
    private readonly IServiceProvider _serviceProvider;

    [ObservableProperty]
    private string _userName = string.Empty;

    [ObservableProperty]
    private ObservableCollection<Book> _books = new();

    [ObservableProperty]
    private bool _isRefreshing;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _isEmpty;

    [ObservableProperty]
    private bool _isNotEmpty;

    [ObservableProperty]
    private ObservableCollection<Category> _categories = new();

    [ObservableProperty]
    private Category? _selectedCategory;

    public HomeViewModel(ApiService apiService, CartService cartService, IServiceProvider serviceProvider)
    {
        _apiService = apiService;
        _cartService = cartService;
        _serviceProvider = serviceProvider;

        // Initialize with default categories
        Categories.Add(new Category { Id = 0, Name = "Tất cả" });
        Categories.Add(new Category { Id = 1, Name = "Giáo khoa - Giáo trình" });
        Categories.Add(new Category { Id = 2, Name = "Văn học - Tiểu thuyết" });
        Categories.Add(new Category { Id = 3, Name = "Kỹ năng sống" });
        Categories.Add(new Category { Id = 4, Name = "Kinh tế - Kinh doanh" });
        Categories.Add(new Category { Id = 5, Name = "Thiếu nhi" });
        SelectedCategory = Categories[0];

        WeakReferenceMessenger.Default.Register<ReloadHomeMessage>(this, (r, m) =>
        {
            MainThread.BeginInvokeOnMainThread(async () => await LoadDataAsync());
        });
    }

    [RelayCommand]
    public async Task LoadDataAsync()
    {
        System.Diagnostics.Debug.WriteLine($"[DEBUG] HomeViewModel.LoadDataAsync called");
        
        // Prevent concurrent calls
        if (IsLoading)
        {
            IsRefreshing = false;
            return;
        }

        // Only show the center ActivityIndicator if not using pull-to-refresh
        if (!IsRefreshing)
        {
            IsLoading = true;
        }

        try
        {
            // Kiểm tra tài khoản có bị khóa không
            var isActive = await _apiService.CheckAccountActiveAsync();
            if (!isActive)
            {
                if (Application.Current is App app)
                    app.SwitchToLoginPage();
                return;
            }

            // Load user name
            UserName = _apiService.CurrentUser?.FullName ?? "Guest";

            // (Skipping fetching categories from API to use the full local list)
            /*
            var categoriesFromApi = await _apiService.GetCategoriesAsync();
            if (categoriesFromApi != null)
            {
                Categories.Clear();
                Categories.Add(new Category { Id = 0, Name = "Tất cả" });
                foreach (var cat in categoriesFromApi)
                {
                    Categories.Add(cat);
                }
            }
            */

            // Load books with filter
            List<Book>? booksFromApi;
            if (SelectedCategory != null && SelectedCategory.Id > 0)
            {
                booksFromApi = await _apiService.GetBooksByCategoryAsync(SelectedCategory.Id);
            }
            else
            {
                booksFromApi = await _apiService.GetBooksAsync();
            }

            Books.Clear();
            if (booksFromApi != null)
            {
                foreach (var book in booksFromApi)
                {
                    Books.Add(book);
                }
            }

            IsEmpty = Books.Count == 0;
            IsNotEmpty = !IsEmpty;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ERROR] HomeViewModel.LoadDataAsync: {ex.Message}");
            var page = GetCurrentPage();
            if (page != null)
            {                    await PopupService.ShowErrorAsync("Không thể tải dữ liệu. Vui lòng thử lại.");
            }
        }
        finally
        {
            IsRefreshing = false;
            IsLoading = false;
        }
    }

    [RelayCommand]
    public async Task GoToBookDetailAsync(Book book)
    {
        try
        {
            if (Shell.Current != null)
            {
                var navigationParameter = new Dictionary<string, object>
                {
                    { "Book", book }
                };
                await Shell.Current.GoToAsync("BookDetailPage", navigationParameter);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ERROR] HomeViewModel.GoToBookDetailAsync: {ex.Message}");
        }
    }

    [RelayCommand]
    public async Task AddToCartAsync(Book book)
    {
        try
        {
            // Prevent user from buying their own books
            if (book.SellerId == _apiService.CurrentUser?.Id)
            {
                var page = GetCurrentPage();
                if (page != null)
                {
                    await page.DisplayAlert("Thông báo", "Bạn không thể mua sách của chính mình!", "OK");
                }
                return;
            }

            _cartService.AddToCart(book);
            await PopupService.ShowSuccessAsync("Đã thêm sách vào giỏ hàng!");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ERROR] HomeViewModel.AddToCartAsync: {ex.Message}");
        }
    }

    partial void OnSelectedCategoryChanged(Category? value)
    {
        if (value != null)
        {
            LoadDataCommand.Execute(null);
        }
    }

    private Page? GetCurrentPage()
    {
        try
        {
            var window = Application.Current?.Windows.FirstOrDefault();
            return window?.Page;
        }
        catch
        {
            return null;
        }
    }
}