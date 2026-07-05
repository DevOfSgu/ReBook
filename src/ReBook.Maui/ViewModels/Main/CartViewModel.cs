using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ReBook.Maui.Services;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;

namespace ReBook.Maui.ViewModels.Main;

public partial class CartViewModel : ObservableObject
{
    private readonly CartService _cartService;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool _hasItems;

    public bool IsEmpty => !HasItems;

    public ObservableCollection<CartItem> Items => _cartService.Items;

    public decimal TotalAmount => _cartService.TotalAmount;

    // We can group items by Seller for UI display
    public ObservableCollection<SellerGroup> GroupedItems { get; } = new();

    public CartViewModel(CartService cartService)
    {
        _cartService = cartService;
        _cartService.Items.CollectionChanged += (s, e) => UpdateGroups();
        _cartService.PropertyChanged += (s, e) => 
        {
            if (e.PropertyName == nameof(_cartService.TotalAmount))
            {
                OnPropertyChanged(nameof(TotalAmount));
                UpdateGroups();
            }
        };
        UpdateGroups();
    }

    private void UpdateGroups()
    {
        HasItems = Items.Any();
        
        GroupedItems.Clear();
        var groups = Items.GroupBy(i => new { i.SellerId, i.SellerName });
        foreach (var g in groups)
        {
            var sellerGroup = new SellerGroup(g.Key.SellerName, g.ToList());
            GroupedItems.Add(sellerGroup);
        }
    }

    [RelayCommand]
    private void IncreaseQuantity(CartItem item)
    {
        _cartService.UpdateQuantity(item, 1);
    }

    [RelayCommand]
    private void DecreaseQuantity(CartItem item)
    {
        _cartService.UpdateQuantity(item, -1);
    }

    [RelayCommand]
    private void RemoveItem(CartItem item)
    {
        _cartService.RemoveFromCart(item);
    }

    [RelayCommand]
    private async Task CheckoutAsync()
    {
        if (Items.Count == 0) return;

        try
        {
            if (Shell.Current != null)
            {
                await Shell.Current.GoToAsync("PaymentPage");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ERROR] CartViewModel.CheckoutAsync: {ex.Message}");
            await PopupService.ShowErrorAsync("Không thể mở trang thanh toán.");
        }
    }
}

public class SellerGroup : List<CartItem>
{
    public string SellerName { get; }

    public SellerGroup(string sellerName, List<CartItem> items) : base(items)
    {
        SellerName = sellerName;
    }
}