using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ReBook.Maui.Services;
using ReBook.Maui.Views.Main;
using ReBook.Shared;
using System.Collections.ObjectModel;

namespace ReBook.Maui.ViewModels.Main;

public partial class SearchViewModel : ObservableObject
{
    private readonly ApiService _apiService;
    private readonly CartService _cartService;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private ObservableCollection<Book> _searchResults = new();

    [ObservableProperty]
    private bool _isSearching;

    [ObservableProperty]
    private bool _hasResults;

    [ObservableProperty]
    private bool _hasSearched;



    public SearchViewModel(ApiService apiService, CartService cartService)
    {
        _apiService = apiService;
        _cartService = cartService;
    }

    [RelayCommand]
    public async Task SearchAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchText))
        {
            await Shell.Current.DisplayAlert("Thông báo", "Vui lòng nhập từ khóa tìm kiếm.", "OK");
            return;
        }

        IsSearching = true;
        HasSearched = true;

        try
        {
            var results = await _apiService.SearchBooksAsync(SearchText);
            SearchResults.Clear();
            
            if (results != null)
            {
                foreach (var book in results)
                {
                    SearchResults.Add(book);
                }
            }

            HasResults = SearchResults.Count > 0;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ERROR] SearchViewModel.SearchAsync: {ex.Message}");
            await Shell.Current.DisplayAlert("Lỗi", "Không thể tìm kiếm. Vui lòng thử lại.", "OK");
        }
        finally
        {
            IsSearching = false;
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
            System.Diagnostics.Debug.WriteLine($"[ERROR] SearchViewModel.GoToBookDetailAsync: {ex.Message}");
        }
    }

    [RelayCommand]
    public async Task AddToCartAsync(Book book)
    {
        try
        {
            if (book.SellerId == _apiService.CurrentUser?.Id)
            {
                await Shell.Current.DisplayAlert("Thông báo", "Bạn không thể mua sách của chính mình!", "OK");
                return;
            }

            _cartService.AddToCart(book);
            await Shell.Current.DisplayAlert("Thành công", "Đã thêm sách vào giỏ hàng!", "OK");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ERROR] SearchViewModel.AddToCartAsync: {ex.Message}");
        }
    }

    [RelayCommand]
    private void ClearSearch()
    {
        SearchText = string.Empty;
        SearchResults.Clear();
        HasSearched = false;
        HasResults = false;
    }
}
