using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ReBook.Maui.Services;
using ReBook.Maui.Views.Main;
using ReBook.Shared;
using System.Collections.ObjectModel;

namespace ReBook.Maui.ViewModels.Main;

public partial class PaymentViewModel : ObservableObject, IQueryAttributable
{
    private readonly ApiService _apiService;
    private readonly CartService _cartService;

    [ObservableProperty]
    private string _buyerName = string.Empty;

    [ObservableProperty]
    private string _phone = string.Empty;

    [ObservableProperty]
    private string _shippingAddress = string.Empty;

    [ObservableProperty]
    private decimal _shippingFee = 20000;

    [ObservableProperty]
    private decimal _booksTotal;

    [ObservableProperty]
    private decimal _totalAmount;

    [ObservableProperty]
    private bool _isProcessing;

    [ObservableProperty]
    private bool _paymentSuccess;

    [ObservableProperty]
    private bool _isCodSelected = true;

    [ObservableProperty]
    private bool _isBankTransferSelected;

    [ObservableProperty]
    private string _paymentMethodLabel = "Tiền mặt (COD)";

    [ObservableProperty]
    private string _orderResultMessage = string.Empty;

    public PaymentViewModel(ApiService apiService, CartService cartService)
    {
        _apiService = apiService;
        _cartService = cartService;

        // Pre-fill user info from profile
        if (_apiService.CurrentUser != null)
        {
            BuyerName = _apiService.CurrentUser.FullName ?? "";
            Phone = _apiService.CurrentUser.Phone ?? "";
            ShippingAddress = _apiService.CurrentUser.Address ?? "";
        }

        BooksTotal = _cartService.TotalAmount;
        TotalAmount = BooksTotal + ShippingFee;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        // Refresh data when navigated to
        BooksTotal = _cartService.TotalAmount;
        TotalAmount = BooksTotal + ShippingFee;
    }

    partial void OnShippingFeeChanged(decimal value)
    {
        TotalAmount = BooksTotal + value;
    }

    public void SelectPaymentMethod(string method)
    {
        if (method == "cod")
        {
            IsCodSelected = true;
            IsBankTransferSelected = false;
            PaymentMethodLabel = "Tiền mặt (COD)";
        }
        else
        {
            IsCodSelected = false;
            IsBankTransferSelected = true;
            PaymentMethodLabel = "Chuyển khoản ngân hàng";
        }
    }

    [RelayCommand]
    private async Task PlaceOrderAsync()
    {
        if (string.IsNullOrWhiteSpace(Phone))
        {
            await Shell.Current.DisplayAlert("Thiếu thông tin", "Vui lòng nhập số điện thoại.", "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(ShippingAddress))
        {
            await Shell.Current.DisplayAlert("Thiếu thông tin", "Vui lòng nhập địa chỉ nhận hàng.", "OK");
            return;
        }

        IsProcessing = true;

        try
        {
            // Map payment method
            PaymentMethod paymentMethod = IsBankTransferSelected ? PaymentMethod.BankTransfer : PaymentMethod.COD;

            // Get all unique sellers from cart
            var groupedItems = _cartService.Items.GroupBy(i => new { i.SellerId, i.SellerName });

            foreach (var group in groupedItems)
            {
                var bookIds = group.Select(i => i.BookId).ToList();

                var request = new CreateOrderRequestDto
                {
                    SellerId = group.Key.SellerId,
                    Phone = Phone,
                    ShippingAddress = ShippingAddress,
                    ShippingFee = ShippingFee / groupedItems.Count(), // Split shipping among sellers
                    PaymentMethod = paymentMethod,
                    BookIds = bookIds
                };

                var (success, message) = await _apiService.CreateOrderAsync(request);
                if (!success)
                {
                    await Shell.Current.DisplayAlert("Lỗi", message, "OK");
                    IsProcessing = false;
                    return;
                }
            }

            // Clear cart
            foreach (var item in _cartService.Items.ToList())
            {
                _cartService.RemoveFromCart(item);
            }

            // Show success
            string paymentText = PaymentMethodLabel;
            OrderResultMessage = $"Đặt hàng thành công!\nPhương thức thanh toán: {paymentText}\nTổng tiền: {TotalAmount:N0} đ\n\nBạn sẽ thanh toán khi nhận hàng.";
            PaymentSuccess = true;
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Lỗi", $"Không thể đặt hàng: {ex.Message}", "OK");
        }
        finally
        {
            IsProcessing = false;
        }
    }

    [RelayCommand]
    private async Task GoToHomeAsync()
    {
        PaymentSuccess = false;
        if (Shell.Current != null)
        {
            await Shell.Current.GoToAsync("//MainContainerPage");
        }
    }

    [RelayCommand]
    private async Task GoBackAsync()
    {
        await Shell.Current.GoToAsync("..");
    }
}

public class CreateOrderRequestDto
{
    public int SellerId { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public decimal ShippingFee { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public List<int> BookIds { get; set; } = new();
}
