using ReBook.Shared;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ReBook.Maui.Services;

public partial class CartService : ObservableObject
{
    public ObservableCollection<CartItem> Items { get; } = new();

    public decimal TotalAmount => Items.Sum(i => i.Price * i.Quantity);

    public void AddToCart(Book book)
    {
        var existingItem = Items.FirstOrDefault(i => i.BookId == book.Id);
        if (existingItem != null)
        {
            // Update quantity if book already in cart
            if (existingItem.Quantity >= existingItem.MaxQuantity)
            {
                // Hit max, can't add more
                return;
            }
            existingItem.Quantity++;
            OnPropertyChanged(nameof(TotalAmount));
        }
        else
        {
            var newItem = new CartItem
            {
                BookId = book.Id,
                BookTitle = book.Title,
                BookImageUrl = book.ImageUrl,
                Price = book.SellingPrice,
                ConditionText = GetConditionText(book.Condition),
                SellerId = book.SellerId,
                SellerName = book.SellerName,
                Quantity = 1,
                MaxQuantity = book.Quantity > 0 ? book.Quantity : 1
            };
            Items.Add(newItem);
            OnPropertyChanged(nameof(TotalAmount));
        }
    }

    public void RemoveFromCart(CartItem item)
    {
        if (Items.Contains(item))
        {
            Items.Remove(item);
            OnPropertyChanged(nameof(TotalAmount));
        }
    }

    public void UpdateQuantity(CartItem item, int change)
    {
        var newQuantity = item.Quantity + change;
        if (newQuantity <= 0)
        {
            RemoveFromCart(item);
        }
        else if (newQuantity > item.MaxQuantity)
        {
            // Không cho tăng quá số lượng tồn kho
            return;
        }
        else
        {
            item.Quantity = newQuantity;
            OnPropertyChanged(nameof(TotalAmount));
        }
    }

    private string GetConditionText(BookCondition condition)
    {
        return condition switch
        {
            BookCondition.New100 => "Mới 100%",
            BookCondition.New90 => "Mới 90%",
            BookCondition.Old => "Cũ",
            _ => "Cũ"
        };
    }
}

public partial class CartItem : ObservableObject
{
    public int BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public string BookImageUrl { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string ConditionText { get; set; } = string.Empty;
    
    public int SellerId { get; set; }
    public string SellerName { get; set; } = string.Empty;
    
    [ObservableProperty]
    private int _quantity = 1;

    // Số lượng tồn kho tối đa, lấy từ DB khi thêm vào giỏ
    public int MaxQuantity { get; set; } = 1;
}