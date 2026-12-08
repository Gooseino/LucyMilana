namespace StoreApi.Models;

public static class AppRoles
{
    public const string Admin = "Администратор";
    public const string Manager = "Менеджер";
    public const string Customer = "Покупатель";
}

public class Role
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
}

public class User
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Email { get; set; } = "";
    public DateTime RegistrationDate { get; set; }
    public int RoleId { get; set; }
    public bool IsActive { get; set; } = true;
    public Role Role { get; set; } = null!;
}

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
}

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public int CategoryId { get; set; }
    public DateTime CreatedDate { get; set; }
    public bool IsActive { get; set; } = true;
    public Category Category { get; set; } = null!;
}

public class OrderStatus
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
}

public class Order
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public DateTime OrderDate { get; set; }
    public int StatusId { get; set; }
    public decimal TotalAmount { get; set; }
    public string DeliveryAddress { get; set; } = "";
    public string ContactPhone { get; set; } = "";
    public string? Notes { get; set; }
    public OrderStatus Status { get; set; } = null!;
    public List<OrderItem> Items { get; set; } = new();
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal PriceAtTime { get; set; }
    public Product Product { get; set; } = null!;
}
