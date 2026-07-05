using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace ReBook.Shared;

public class User
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string AvatarUrl { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.User;
    public bool IsLocked { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Thông tin seller
    public double AverageRating { get; set; } = 0;
    public int RatingCount { get; set; } = 0;
    public int FollowerCount { get; set; } = 0;
}

public class UserProfileStats
{
    public int SellingCount { get; set; }
    public int BoughtCount { get; set; }
    public double Rating { get; set; }
}

public class Review
{
    public int Id { get; set; }
    public int SellerId { get; set; }
    public User? Seller { get; set; }
    public int ReviewerId { get; set; }
    public User? Reviewer { get; set; }
    public int OrderId { get; set; } // Liên kết đến đơn hàng
    public int Rating { get; set; } // 1-5
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Book
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public decimal CoverPrice { get; set; }
    public decimal SellingPrice { get; set; }
    public BookCondition Condition { get; set; } = BookCondition.New100;
    public int Quantity { get; set; } = 1; // Số lượng sách có sẵn
    public string Description { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string ImageBackUrl { get; set; } = string.Empty;
    public string ImageInsideUrl { get; set; } = string.Empty;
    
    public string PickupAddress { get; set; } = string.Empty;
    
    public int? CategoryId { get; set; }
    public Category? Category { get; set; }
    
    // Seller Info
    public int SellerId { get; set; }
    public string SellerName { get; set; } = string.Empty;
    [NotMapped]
    public User? Seller { get; set; }
    
    public bool IsHidden { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Order
{
    public int Id { get; set; }
    public int BuyerId { get; set; }
    public string BuyerName { get; set; } = string.Empty;
    public int SellerId { get; set; }
    public string SellerName { get; set; } = string.Empty;
    
    public string Phone { get; set; } = string.Empty;
    public string SellerPhone { get; set; } = string.Empty;
    public string CancelReason { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public string PickupAddress { get; set; } = string.Empty;
    public decimal ShippingFee { get; set; }
    public decimal TotalAmount { get; set; } // books total + shipping fee
    
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.COD;
    public bool IsPaid { get; set; } = false;
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<OrderItem> Items { get; set; } = new();
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public string BookImageUrl { get; set; } = string.Empty;
    public decimal Price { get; set; }
}
