using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ReBook.Maui.Services;
using ReBook.Shared;
using System.Collections.ObjectModel;

namespace ReBook.Maui.ViewModels.Main;

public partial class MyOrdersViewModel : ObservableObject
{
    private readonly ApiService _apiService;

    private Page? GetCurrentPage()
    {
        if (Application.Current?.Windows.Count > 0)
        {
            return Application.Current.Windows[0].Page;
        }
        return null;
    }

    [ObservableProperty]
    private ObservableCollection<OrderGroup> _orderGroups = new();

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _isRefreshing;

    [ObservableProperty]
    private int _selectedTabIndex; // 0 = Hiện tại, 1 = Cũ, 2 = Đã huỷ

    [ObservableProperty]
    private string _selectedTabTitle = "Đơn mua";

    public List<TabOption> TabOptions { get; } = new()
    {
        new TabOption { Title = "Đơn hàng hiện tại", Icon = "shopping_bag" },
        new TabOption { Title = "Đơn hàng cũ", Icon = "history" },
        new TabOption { Title = "Đã huỷ", Icon = "cancel" }
    };

    public MyOrdersViewModel(ApiService apiService)
    {
        _apiService = apiService;
    }

    [RelayCommand]
    public async Task LoadDataAsync()
    {
        IsLoading = true;
        try
        {
            await LoadMyOrdersAsync();
        }
        finally
        {
            IsLoading = false;
            IsRefreshing = false;
        }
    }

    private async Task LoadMyOrdersAsync()
    {
        var orders = await _apiService.GetMyOrdersAsync();
        OrderGroups.Clear();

        IEnumerable<Shared.Order> filteredOrders = SelectedTabIndex switch
        {
            0 => orders.Where(o => o.Status == OrderStatus.Pending || o.Status == OrderStatus.Preparing || o.Status == OrderStatus.Shipping),
            1 => orders.Where(o => o.Status == OrderStatus.Completed),
            2 => orders.Where(o => o.Status == OrderStatus.Cancelled),
            _ => orders
        };

        foreach (var order in filteredOrders)
        {
            OrderGroups.Add(new OrderGroup
            {
                Order = order,
                StatusText = GetStatusText(order.Status),
                StatusColor = GetStatusColor(order.Status),
                CanCancel = order.Status == OrderStatus.Pending,
                IsActive = SelectedTabIndex == 0,
                CanMarkReceived = order.Status == OrderStatus.Shipping,
                PaymentIcon = GetPaymentIcon(order.PaymentMethod, order.IsPaid),
                PaymentText = GetPaymentText(order.PaymentMethod, order.IsPaid)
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
    private async Task MarkReceivedAsync(OrderGroup group)
    {
        if (group.Order == null || !group.CanMarkReceived) return;

        bool confirm = await PopupService.ShowConfirmAsync("Xác nhận",
            "Bạn đã nhận được hàng? Hệ thống sẽ cập nhật đơn hàng là hoàn thành và thanh toán.",
            "Đã nhận hàng", "Chưa");
        if (!confirm) return;

        var (success, message) = await _apiService.MarkOrderAsReceivedAsync(group.Order.Id);
        if (success)
        {
            await PopupService.ShowSuccessAsync(message);
            LoadDataCommand.Execute(null);

            // Mở trang đánh giá người bán
            if (Shell.Current != null)
            {
                var navParam = new Dictionary<string, object>
                {
                    { "SellerId", group.Order.SellerId },
                    { "SellerName", group.Order.SellerName },
                    { "OrderId", group.Order.Id }
                };
                await Shell.Current.GoToAsync("ReviewPage", navParam);
            }
        }
        else
        {
            await PopupService.ShowErrorAsync(message);
        }
    }

    [RelayCommand]
    private async Task CancelOrderAsync(OrderGroup group)
    {
        if (group.Order == null || !group.CanCancel) return;

        var page = GetCurrentPage();
        if (page == null) return;

        string reason = await page.DisplayPromptAsync("Hủy đơn hàng", 
            "Vui lòng nhập lý do hủy đơn hàng này:", "Xác nhận", "Hủy", "Lý do hủy...");
            
        if (reason == null) return; // User clicked Cancel/Dismissed

        var success = await _apiService.UpdateOrderStatusAsync(group.Order.Id, OrderStatus.Cancelled, reason);
        if (success)
        {
            group.Order.Status = OrderStatus.Cancelled;
            group.Order.CancelReason = reason;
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

    private string GetPaymentIcon(PaymentMethod method, bool isPaid)
    {
        if (isPaid) return "paid";
        return method == PaymentMethod.COD ? "payments" : "account_balance";
    }

    private string GetPaymentText(PaymentMethod method, bool isPaid)
    {
        if (isPaid) return "Đã thanh toán";
        return method == PaymentMethod.COD ? "COD" : "Chuyển khoản";
    }
}

public class OrderGroup
{
    public Order? Order { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public string StatusColor { get; set; } = "#999";
    public bool CanCancel { get; set; }
    public bool CanMarkReceived { get; set; }
    public bool IsActive { get; set; }
    public bool IsCancelled => Order != null && Order.Status == OrderStatus.Cancelled;
    public bool HasSellerPhone => Order != null && !string.IsNullOrWhiteSpace(Order.SellerPhone);
    public bool HasCancelReason => Order != null && Order.Status == OrderStatus.Cancelled && !string.IsNullOrWhiteSpace(Order.CancelReason);
    public string PaymentIcon { get; set; } = "payments";
    public string PaymentText { get; set; } = string.Empty;

    // --- Timeline step states ---
    // Step 1 (Đã đặt) always done. Steps 2-4 fade until reached.
    public bool Step2Done => Order != null && Order.Status >= OrderStatus.Preparing;
    public bool Step3Done => Order != null && Order.Status >= OrderStatus.Shipping;
    public bool Step4Done => Order != null && Order.Status == OrderStatus.Completed;

    // Connector line colors: bright when next step is done
    public string Connector2Color => Step2Done ? "#0D6B8C" : "#E0E0E0";
    public string Connector3Color => Step3Done ? "#0D6B8C" : "#E0E0E0";
    public string Connector4Color => Step4Done ? "#2E7D32" : "#E0E0E0";

    // Step 2 colors (Đang chuẩn bị)
    // Done = PrimaryDark bg, white check  |  Faded = #F5F5F5 bg, #9E9E9E icon
    public string Step2BgColor => Step2Done ? "#0D6B8C" : "#F5F5F5";
    public string Step2IconColor => Step2Done ? "White" : "#9E9E9E";
    // Step label color
    public string Step2LabelColor => Step2Done ? "#212121" : "#9E9E9E";

    // Step 3 colors (Đang giao hàng)
    public string Step3BgColor => Step3Done ? "#E0F2F1" : "#F5F5F5";
    public string Step3IconColor => Step3Done ? "#0D6B8C" : "#9E9E9E";
    public string Step3LabelColor => Step3Done ? "#212121" : "#9E9E9E";

    // Step 4 colors (Hoàn tất)
    public string Step4BgColor => Step4Done ? "#E8F5E9" : "#F5F5F5";
    public string Step4IconColor => Step4Done ? "#2E7D32" : "#9E9E9E";
    public string Step4LabelColor => Step4Done ? "#212121" : "#9E9E9E";

    // Step 2-4 auto-fade icon: show 'check' when done, show material icon when faded
    public string Step2IconText => Step2Done ? "check" : "more_horiz";
    public string Step3IconText => Step3Done ? "local_shipping" : "more_horiz";
    public string Step4IconText => Step4Done ? "flag" : "more_horiz";

    // --- Review display (for seller's MySalesPage) ---
    public bool HasReview => Review != null;
    public Review? Review { get; set; }
    public int ReviewRating => Review?.Rating ?? 0;
    public string ReviewComment => Review?.Comment ?? string.Empty;
    public string ReviewDate => Review?.CreatedAt.ToString("dd/MM/yyyy") ?? string.Empty;
    // Star display
    public string Star1Icon => ReviewRating >= 1 ? "★" : "☆";
    public string Star2Icon => ReviewRating >= 2 ? "★" : "☆";
    public string Star3Icon => ReviewRating >= 3 ? "★" : "☆";
    public string Star4Icon => ReviewRating >= 4 ? "★" : "☆";
    public string Star5Icon => ReviewRating >= 5 ? "★" : "☆";
}

public class TabOption
{
    public string Title { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
}
