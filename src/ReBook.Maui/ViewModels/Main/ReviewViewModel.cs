using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ReBook.Maui.Services;
using ReBook.Shared;

namespace ReBook.Maui.ViewModels.Main;

public partial class ReviewViewModel : ObservableObject, IQueryAttributable
{
    private readonly ApiService _apiService;

    [ObservableProperty]
    private int _sellerId;

    [ObservableProperty]
    private string _sellerName = string.Empty;

    [ObservableProperty]
    private int _orderId;

    [ObservableProperty]
    private int _rating = 5;

    [ObservableProperty]
    private string _comment = string.Empty;

    [ObservableProperty]
    private bool _isSubmitting;

    [ObservableProperty]
    private bool _isSubmitted;

    [ObservableProperty]
    private string _tempRatingText = "Rất tốt";

    public ReviewViewModel(ApiService apiService)
    {
        _apiService = apiService;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("SellerId", out var sellerIdObj))
            SellerId = (int)sellerIdObj;
        if (query.TryGetValue("SellerName", out var sellerNameObj))
            SellerName = (string)sellerNameObj;
        if (query.TryGetValue("OrderId", out var orderIdObj))
            OrderId = (int)orderIdObj;
    }

    partial void OnRatingChanged(int value)
    {
        TempRatingText = value switch
        {
            1 => "Rất tệ",
            2 => "Tệ",
            3 => "Tạm được",
            4 => "Tốt",
            5 => "Rất tốt",
            _ => ""
        };
    }

    [RelayCommand]
    private async Task SubmitReviewAsync()
    {
        if (Rating < 1 || Rating > 5)
        {
            await Shell.Current.DisplayAlert("Lỗi", "Vui lòng chọn số sao đánh giá.", "OK");
            return;
        }

        IsSubmitting = true;
        try
        {
            var review = new Review
            {
                SellerId = SellerId,
                OrderId = OrderId,
                Rating = Rating,
                Comment = Comment.Trim()
            };

            var (success, message) = await _apiService.SubmitReviewAsync(review);
            if (success)
            {
                IsSubmitted = true;
            }
            else
            {
                await Shell.Current.DisplayAlert("Lỗi", message, "OK");
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Lỗi", ex.Message, "OK");
        }
        finally
        {
            IsSubmitting = false;
        }
    }

    [RelayCommand]
    private async Task GoBack()
    {
        if (Shell.Current != null)
        {
            await Shell.Current.GoToAsync("..");
        }
    }

    [RelayCommand]
    private async Task GoToOrders()
    {
        if (Shell.Current != null)
        {
            await Shell.Current.GoToAsync("//MainContainerPage");
        }
    }
}
