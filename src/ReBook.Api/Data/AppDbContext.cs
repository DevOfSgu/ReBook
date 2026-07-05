using Microsoft.EntityFrameworkCore;
using ReBook.Shared;

namespace ReBook.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Seed Categories
        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Giáo khoa - Giáo trình" },
            new Category { Id = 2, Name = "Văn học - Tiểu thuyết" },
            new Category { Id = 3, Name = "Kỹ năng sống" },
            new Category { Id = 4, Name = "Kinh tế - Kinh doanh" },
            new Category { Id = 5, Name = "Thiếu nhi" }
        );

        // Configure User constraints
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // Configure Review relationships
        modelBuilder.Entity<Review>()
            .HasOne(r => r.Seller)
            .WithMany()
            .HasForeignKey(r => r.SellerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Review>()
            .HasOne(r => r.Reviewer)
            .WithMany()
            .HasForeignKey(r => r.ReviewerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Configure decimal precision for all money properties
        modelBuilder.Entity<OrderItem>()
            .Property(oi => oi.Price)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Order>()
            .Property(o => o.ShippingFee)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Order>()
            .Property(o => o.TotalAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Book>()
            .Property(b => b.CoverPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Book>()
            .Property(b => b.SellingPrice)
            .HasPrecision(18, 2);

        // Configure relationships
        modelBuilder.Entity<Order>()
            .HasMany(o => o.Items)
            .WithOne()
            .HasForeignKey(oi => oi.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
            
        // Seed initial admin account for testing (password: admin123)
        // Password hash generated using BCrypt or a simple hash function. For simplicity, we'll store hashes.
        // admin123 BCrypt hash: $2a$11$mC5Y38wJgR2gM7l8x9v.3uy4D7R2g9k2P1n7h/sM2s0qGZqVb5y2i (or simple hash for testing)
        // Let's seed an Admin and a couple of test users.
        // We will seed them in DB initializer or inside OnModelCreating.
        // Seed data:
        modelBuilder.Entity<User>().HasData(
            new User
            {
                Id = 1,
                Email = "admin@rebook.com",
                PasswordHash = "240BE518FABD2724DDB6F04EEB1DA5967448D7E831C08C8FA822809F74C720A9", // SHA256 of admin123
                FullName = "System Admin",
                Phone = "0123456789",
                Address = "Hanoi, Vietnam",
                Role = UserRole.Admin,
                IsLocked = false,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );
    }
}
