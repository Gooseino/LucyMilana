using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StoreApi.Models;

namespace StoreApi.Data;

public class StoreDbContext : DbContext
{
    public StoreDbContext(DbContextOptions<StoreDbContext> options) : base(options) { }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<OrderStatus> OrderStatuses => Set<OrderStatus>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Role>(e =>
        {
            e.ToTable("Roles"); e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ID_role");
            e.Property(x => x.Name).HasColumnName("name_role").HasMaxLength(50);
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(200);
        });
        b.Entity<User>(e =>
        {
            e.ToTable("Users"); e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ID_user");
            e.Property(x => x.Login).HasColumnName("login").HasMaxLength(50);
            e.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(256);
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(100);
            e.Property(x => x.RegistrationDate).HasColumnName("registration_date").HasColumnType("date");
            e.Property(x => x.RoleId).HasColumnName("role_ID");
            e.Property(x => x.IsActive).HasColumnName("IsActive");
            e.HasOne(x => x.Role).WithMany().HasForeignKey(x => x.RoleId);
        });
        b.Entity<Category>(e =>
        {
            e.ToTable("Categories"); e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ID_category");
            e.Property(x => x.Name).HasColumnName("name_category").HasMaxLength(100);
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(500);
        });
        b.Entity<Product>(e =>
        {
            e.ToTable("Products"); e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ID_product");
            e.Property(x => x.Name).HasColumnName("name_product").HasMaxLength(200);
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(1000);
            e.Property(x => x.Price).HasColumnName("price").HasPrecision(10, 2);
            e.Property(x => x.StockQuantity).HasColumnName("stock_quantity");
            e.Property(x => x.CategoryId).HasColumnName("category_ID");
            e.Property(x => x.CreatedDate).HasColumnName("created_date").HasColumnType("date");
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
        });
        b.Entity<OrderStatus>(e =>
        {
            e.ToTable("OrderStatuses"); e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ID_status");
            e.Property(x => x.Name).HasColumnName("name_status").HasMaxLength(50);
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(200);
        });
        b.Entity<Order>(e =>
        {
            e.ToTable("Orders"); e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ID_order");
            e.Property(x => x.UserId).HasColumnName("user_ID");
            e.Property(x => x.OrderDate).HasColumnName("order_date");
            e.Property(x => x.StatusId).HasColumnName("status_ID");
            e.Property(x => x.TotalAmount).HasColumnName("total_amount").HasPrecision(10, 2);
            e.Property(x => x.DeliveryAddress).HasColumnName("delivery_address").HasMaxLength(500);
            e.Property(x => x.ContactPhone).HasColumnName("contact_phone").HasMaxLength(20);
            e.Property(x => x.Notes).HasColumnName("notes").HasMaxLength(1000);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
            e.HasOne(x => x.Status).WithMany().HasForeignKey(x => x.StatusId);
            e.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.OrderId);
        });
        b.Entity<OrderItem>(e =>
        {
            e.ToTable("OrderItems"); e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ID_order_item");
            e.Property(x => x.OrderId).HasColumnName("order_ID");
            e.Property(x => x.ProductId).HasColumnName("product_ID");
            e.Property(x => x.Quantity).HasColumnName("quantity");
            e.Property(x => x.PriceAtTime).HasColumnName("price_at_time").HasPrecision(10, 2);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        });
    }
}

/// <summary>
/// В исходном SQL-скрипте у тестовых пользователей "хеши" - произвольные строки.
/// При старте заменяем их настоящими хешами PasswordHasher (admin / Admin123!, остальные / Password123!).
/// </summary>
public static class DbSeeder
{
    public static async Task FixSeedPasswordsAsync(StoreDbContext db, IPasswordHasher<User> hasher)
    {
        var users = await db.Users.ToListAsync();
        foreach (var u in users.Where(u => !u.PasswordHash.StartsWith("AQAAAA")))
            u.PasswordHash = hasher.HashPassword(u, u.Login == "admin" ? "Admin123!" : "Password123!");
        await db.SaveChangesAsync();
    }
}
