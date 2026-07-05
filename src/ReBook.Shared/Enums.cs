namespace ReBook.Shared;

public enum BookCondition
{
    New100 = 0, // Mới 100%
    New90 = 1,  // Mới 90%
    Old = 2     // Cũ
}

public enum OrderStatus
{
    Pending = 0,    // Chờ xác nhận
    Preparing = 1,  // Đang chuẩn bị
    Shipping = 2,   // Đang giao
    Completed = 3,  // Hoàn thành
    Cancelled = 4   // Đã hủy
}

public enum UserRole
{
    User = 0,
    Admin = 1
}

public enum PaymentMethod
{
    COD = 0,
    VNPAY = 1,
    MoMo = 2,
    BankTransfer = 3
}
