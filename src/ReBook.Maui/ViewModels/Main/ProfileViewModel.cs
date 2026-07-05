using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using ReBook.Maui.Services;
using ReBook.Shared;
using System.Collections.ObjectModel;

namespace ReBook.Maui.ViewModels.Main;

public partial class ProfileViewModel : ObservableObject
{
    private readonly ApiService _apiService;

    [ObservableProperty]
    private User? _currentUser;

    [ObservableProperty]
    private int _sellingCount;

    [ObservableProperty]
    private int _boughtCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayRating))]
    [NotifyPropertyChangedFor(nameof(HasAvatar))]
    private double _rating;

    public string DisplayRating => Rating > 0 ? Rating.ToString("F1") : "...";

    public bool HasAvatar => !string.IsNullOrEmpty(CurrentUser?.AvatarUrl);

    // Revenue stats
    [ObservableProperty]
    private decimal _totalRevenue;

    [ObservableProperty]
    private decimal _platformFee;

    [ObservableProperty]
    private int _totalSalesOrders;

    [ObservableProperty]
    private int _completedSales;

    [ObservableProperty]
    private int _shippingSales;

    [ObservableProperty]
    private int _pendingSales;

    [ObservableProperty]
    private int _cancelledSales;

    [ObservableProperty]
    private bool _hasSalesData;

    [ObservableProperty]
    private ObservableCollection<SalesOrderItem> _recentSales = new();

    [ObservableProperty]
    private bool _isLoading;

    // Chart bar widths (pixels, based on proportions)
    [ObservableProperty]
    private double _completedBarWidth;

    [ObservableProperty]
    private double _shippingBarWidth;

    [ObservableProperty]
    private double _pendingBarWidth;

    [ObservableProperty]
    private string _completedPercent = "0%";

    [ObservableProperty]
    private string _shippingPercent = "0%";

    [ObservableProperty]
    private string _pendingPercent = "0%";

    public ProfileViewModel(ApiService apiService)
    {
        _apiService = apiService;
    }


    [RelayCommand]
    public async Task LoadDataAsync()
    {
        IsLoading = true;
        try
        {
            // Kiểm tra tài khoản có bị khóa không — nếu bị khóa thì force logout
            var isActive = await _apiService.CheckAccountActiveAsync();
            if (!isActive)
            {
                if (Application.Current is App app)
                    app.SwitchToLoginPage();
                return;
            }

            var stats = await _apiService.GetProfileStatsAsync();
            if (stats != null)
            {
                SellingCount = stats.SellingCount;
                BoughtCount = stats.BoughtCount;
                Rating = stats.Rating;
            }
            
            CurrentUser = _apiService.CurrentUser;
            OnPropertyChanged(nameof(HasAvatar));

            // Load revenue data from sales
            await LoadRevenueDataAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ERROR] ProfileViewModel.LoadDataAsync: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task LoadRevenueDataAsync()
    {
        try
        {
            var sales = await _apiService.GetMySalesAsync();
            if (sales != null && sales.Count > 0)
            {
                TotalSalesOrders = sales.Count;
                // Doanh thu thực nhận = 90% giá trị sách từ các đơn hàng đã hoàn tất
                TotalRevenue = sales.Where(o => o.Status == OrderStatus.Completed)
                                    .Sum(o => (o.TotalAmount - o.ShippingFee) * 0.9m);
                // Chi phí bán hàng (phí dịch vụ nền tảng) = 10% giá trị sách từ các đơn hàng đã hoàn tất
                PlatformFee = sales.Where(o => o.Status == OrderStatus.Completed)
                                   .Sum(o => (o.TotalAmount - o.ShippingFee) * 0.1m);
                CompletedSales = sales.Count(o => o.Status == OrderStatus.Completed);
                ShippingSales = sales.Count(o => o.Status == OrderStatus.Shipping);
                PendingSales = sales.Count(o => o.Status == OrderStatus.Pending || o.Status == OrderStatus.Preparing);
                CancelledSales = sales.Count(o => o.Status == OrderStatus.Cancelled);
                HasSalesData = true;

                // Calculate chart bar widths (max width = 240px)
                const double maxBarWidth = 240;
                var total = TotalSalesOrders > 0 ? TotalSalesOrders : 1;
                CompletedBarWidth = maxBarWidth * (double)CompletedSales / total;
                ShippingBarWidth = maxBarWidth * (double)ShippingSales / total;
                PendingBarWidth = maxBarWidth * (double)PendingSales / total;
                CompletedPercent = $"{(double)CompletedSales / total * 100:F0}%";
                ShippingPercent = $"{(double)ShippingSales / total * 100:F0}%";
                PendingPercent = $"{(double)PendingSales / total * 100:F0}%";

                RecentSales.Clear();
                foreach (var sale in sales.Take(5))
                {
                    RecentSales.Add(new SalesOrderItem
                    {
                        OrderId = sale.Id,
                        BookTitle = sale.Items.FirstOrDefault()?.BookTitle ?? "Sách",
                        TotalAmount = sale.TotalAmount,
                        Status = sale.Status,
                        StatusText = GetStatusText(sale.Status),
                        CreatedAt = sale.CreatedAt,
                        IsPaid = sale.IsPaid
                    });
                }
            }
            else
            {
                HasSalesData = false;
            }
        }
        catch
        {
            HasSalesData = false;
        }
    }

    private string GetStatusText(OrderStatus status) => status switch
    {
        OrderStatus.Pending => "Chờ xác nhận",
        OrderStatus.Preparing => "Đang chuẩn bị",
        OrderStatus.Shipping => "Đang giao",
        OrderStatus.Completed => "Hoàn thành",
        OrderStatus.Cancelled => "Đã hủy",
        _ => ""
    };

    [RelayCommand]
    private async Task GoToEditProfileAsync()
    {
        await Shell.Current.GoToAsync("EditProfilePage");
    }

    [RelayCommand]
    private async Task GoToMyOrdersAsync()
    {
        await Shell.Current.GoToAsync("MyOrdersPage");
    }

    [RelayCommand]
    private async Task GoToMySalesAsync()
    {
        await Shell.Current.GoToAsync("MySalesPage");
    }

    [RelayCommand]
    public async Task LogoutAsync()
    {
        _apiService.Logout();
        CommunityToolkit.Mvvm.Messaging.WeakReferenceMessenger.Default.Send(new ClearAddBookFormMessage());
        if (Application.Current is App app)
            app.SwitchToLoginPage();
    }
}

public class SalesOrderItem
{
    public int OrderId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public OrderStatus Status { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsPaid { get; set; }
}