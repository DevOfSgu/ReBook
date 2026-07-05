using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ReBook.Maui.Services;
using ReBook.Maui.Views.Main;
using ReBook.Shared;
using System.Collections.ObjectModel;

namespace ReBook.Maui.ViewModels.Main;

public partial class SellerShopViewModel : ObservableObject, IQueryAttributable
{
    private readonly ApiService _apiService;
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
    private User? _seller;

    [ObservableProperty]
    private ObservableCollection<Book> _books = new();

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private int _sellerId;

    public SellerShopViewModel(ApiService apiService, IServiceProvider serviceProvider)
    {
        _apiService = apiService;
        _serviceProvider = serviceProvider;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("SellerId", out var sellerIdObj) && sellerIdObj is int sellerId)
        {
            _ = LoadSellerAsync(sellerId);
        }
    }

    public async Task LoadSellerAsync(int sellerId)
    {
        SellerId = sellerId;
        IsLoading = true;
        try
        {
            var seller = await _apiService.GetUserAsync(sellerId);
            if (seller != null)
            {
                Seller = seller;
            }

            var books = await _apiService.GetBooksBySellerAsync(sellerId);
            Books = new ObservableCollection<Book>(books);
        }
        catch (Exception ex)
        {
            var page = GetCurrentPage();
            if (page != null)
            {
                _ = page.DisplayAlert("Lỗi", $"Không thể tải thông tin shop: {ex.Message}", "OK");
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task GoToBookDetail(Book book)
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
            var page = GetCurrentPage();
            if (page != null)
            {
                _ = page.DisplayAlert("Lỗi", ex.Message, "OK");
            }
        }
    }

    [RelayCommand]
    private async Task GoBack()
    {
        try
        {
            if (Shell.Current != null)
            {
                await Shell.Current.GoToAsync("..");
            }
        }
        catch (Exception ex)
        {
            var page = GetCurrentPage();
            if (page != null)
            {
                _ = page.DisplayAlert("Lỗi", ex.Message, "OK");
            }
        }
    }
}
