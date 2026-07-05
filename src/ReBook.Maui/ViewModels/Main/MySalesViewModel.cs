using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ReBook.Maui.Services;
using ReBook.Shared;
using System.Collections.ObjectModel;

namespace ReBook.Maui.ViewModels.Main;

public partial class MySalesViewModel : ObservableObject
{
    private readonly ApiService _apiService;

    [ObservableProperty]
    private ObservableCollection<OrderGroup> _orderGroups = new();

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _isRefreshing;

    [ObservableProperty]
    private int _selectedTabIndex; // 0 = Đang xử lý, 1 = Đã giao, 2 = Đã hủy

    [ObservableProperty]
    private string _selectedTabTitle = "Đơn bán";

    // Cache reviews by OrderId
    private Dictionary<int, Review> _reviewsByOrder = new();

    public List<TabOption> TabOptions { get; } = new()
    {
        new TabOption { Title = "Đang xử lý", Icon = "pending_actions" },
        new TabOption { Title = "Đã giao", Icon = "local_shipping" },
        new TabOption { Title = "Đã hủy", Icon = "cancel" }
    };

    public MySalesViewModel(ApiService apiService)
    {
        _apiService = apiService;
    }

    [RelayCommand]
    public async Task LoadDataAsync()
    {
        IsLoading = true;
        try
        {
            await LoadMySalesAsync();
        }
        finally
        {
            IsLoading = false;
            IsRefreshing = false;
        }
    }

    private async Task LoadMySalesAsync()
    {
        var orders = await _apiService.GetMySalesAsync();
        OrderGroups.Clear();

        // Load reviews for completed orders if current user's ID is known
        if (_apiService.CurrentUser != null && SelectedTabIndex == 1)
        {
            var allReviews = await _apiService.GetReviewsAsync(_apiService.CurrentUser.Id);
            _reviewsByOrder = allReviews
                .Where(r => r.OrderId > 0)
                .GroupBy(r => r.OrderId)
                .ToDictionary(g => g.Key, g => g.First());
        }

        IEnumerable<Shared.Order> filteredOrders = SelectedTabIndex switch
        {
            0 => orders.Where(o => o.Status == OrderStatus.Pending || o.Status == OrderStatus.Preparing || o.Status == OrderStatus.Shipping),
            1 => orders.Where(o => o.Status == OrderStatus.Completed),
            2 => orders.Where(o => o.Status == OrderStatus.Cancelled),
            _ => orders
        };

        foreach (var order in filteredOrders)
        {
            Review? orderReview = null;
            _reviewsByOrder.TryGetValue(order.Id, out orderReview);

            OrderGroups.Add(new OrderGroup
            {
                Order = order,
                StatusText = GetStatusText(order.Status),
                StatusColor = GetStatusColor(order.Status),
                CanCancel = order.Status == OrderStatus.Pending,
                IsActive = SelectedTabIndex == 0,
                Review = orderReview
            });
        }
    }

    [RelayCommand]
    private void SwitchTab(string tabIndex)
    {
        if (int.TryParse(tabIndex, out int index))
        {
            SelectedTabIndex = index;
            LoadDataCommand.Execute(null);
        }
    }

    [RelayCommand]
    private async Task CancelOrderAsync(OrderGroup group)
    {
        if (group.Order == null || !group.CanCancel) return;

        bool confirm = await PopupService.ShowConfirmAsync("Xác nhận", 
            "Bạn có chắc muốn hủy đơn hàng này?", "Hủy đơn", "Không");
        if (!confirm) return;

        var success = await _apiService.UpdateOrderStatusAsync(group.Order.Id, OrderStatus.Cancelled);
        if (success)
        {
            group.Order.Status = OrderStatus.Cancelled;
            group.StatusText = GetStatusText(OrderStatus.Cancelled);
            group.StatusColor = GetStatusColor(OrderStatus.Cancelled);
            group.CanCancel = false;
            
            // Reload to refresh stats
            LoadDataCommand.Execute(null);
        }
        else
        {
            await PopupService.ShowErrorAsync("Không thể hủy đơn hàng.");
        }
    }

    [RelayCommand]
    private async Task GoBackAsync()
    {
        await Shell.Current.GoToAsync("..");
    }

    private string GetStatusText(OrderStatus status) => status switch
    {
        OrderStatus.Pending => "Chờ xác nhận",
        OrderStatus.Preparing => "Đang chuẩn bị",
        OrderStatus.Shipping => "Đang giao hàng",
        OrderStatus.Completed => "Hoàn thành",
        OrderStatus.Cancelled => "Đã hủy",
        _ => "Không xác định"
    };

    private string GetStatusColor(OrderStatus status) => status switch
    {
        OrderStatus.Pending => "#FF9800",
        OrderStatus.Preparing => "#2196F3",
        OrderStatus.Shipping => "#4CAF50",
        OrderStatus.Completed => "#2E7D32",
        OrderStatus.Cancelled => "#F44336",
        _ => "#999"
    };
}

