using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using StoreApi.Authorization;

namespace StoreApi.DTOs;

public class RegisterDto
{
    [Required, StringLength(50, MinimumLength = 3)] public string Login { get; set; } = "";
    [Required, EmailAddress, StringLength(100)] public string Email { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 6)] public string Password { get; set; } = "";
}

public class LoginDto
{
    [Required] public string Login { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}

public class AuthResponseDto
{
    public string Token { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public UserDto User { get; set; } = null!;
}

public class UserDto : IOwnedResource
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "";
    public bool IsActive { get; set; }
    public DateTime RegistrationDate { get; set; }
    [JsonIgnore] public int OwnerId => Id;
}

public class UpdateUserDto
{
    [Required, EmailAddress, StringLength(100)] public string Email { get; set; } = "";
}

public class SetActiveDto { public bool IsActive { get; set; } }

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
}

public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public bool IsActive { get; set; }
}

public class ProductCatalogV2
{
    public int Total { get; set; }
    public List<ProductCardV2> Products { get; set; } = new();

    public static ProductCatalogV2 From(IReadOnlyList<ProductDto> items) => new()
    {
        Total = items.Count,
        Products = items.Select(ToCard).ToList()
    };

    private static ProductCardV2 ToCard(ProductDto dto) => new()
    {
        Product = new ProductInfoV2
        {
            Id = dto.Id,
            Name = dto.Name,
            Description = dto.Description,
            Category = new ProductCategoryV2 { Id = dto.CategoryId, Name = dto.CategoryName }
        },
        Pricing = new ProductPricingV2 { Value = dto.Price, Currency = "RUB" },
        Availability = new ProductAvailabilityV2
        {
            InStock = dto.IsActive && dto.StockQuantity > 0,
            Quantity = dto.StockQuantity,
            OnSale = dto.IsActive
        }
    };
}

public class ProductCardV2
{
    public ProductInfoV2 Product { get; set; } = new();
    public ProductPricingV2 Pricing { get; set; } = new();
    public ProductAvailabilityV2 Availability { get; set; } = new();
}

public class ProductInfoV2
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public ProductCategoryV2 Category { get; set; } = new();
}

public class ProductCategoryV2
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class ProductPricingV2
{
    public decimal Value { get; set; }
    public string Currency { get; set; } = "RUB";
}

public class ProductAvailabilityV2
{
    public bool InStock { get; set; }
    public int Quantity { get; set; }
    public bool OnSale { get; set; }
}

public class ProductEditDto
{
    [Required, StringLength(200)] public string Name { get; set; } = "";
    [StringLength(1000)] public string? Description { get; set; }
    [Range(0.01, 10000000)] public decimal Price { get; set; }
    [Range(0, int.MaxValue)] public int StockQuantity { get; set; }
    public int CategoryId { get; set; }
    public bool IsActive { get; set; } = true;
}

public class OrderItemDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal PriceAtTime { get; set; }
}

public class OrderDto : IOwnedResource
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public DateTime OrderDate { get; set; }
    public int StatusId { get; set; }
    public string StatusName { get; set; } = "";
    public decimal TotalAmount { get; set; }
    public string DeliveryAddress { get; set; } = "";
    public string ContactPhone { get; set; } = "";
    public string? Notes { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
    [JsonIgnore] public int OwnerId => UserId;
}

public class CreateOrderItemDto
{
    public int ProductId { get; set; }
    [Range(1, 1000)] public int Quantity { get; set; }
}

public class CreateOrderDto
{
    [Required, StringLength(500)] public string DeliveryAddress { get; set; } = "";
    [Required, StringLength(20)] public string ContactPhone { get; set; } = "";
    [StringLength(1000)] public string? Notes { get; set; }
    [Required, MinLength(1)] public List<CreateOrderItemDto> Items { get; set; } = new();
}

public class UpdateOrderDto
{
    [Required, StringLength(500)] public string DeliveryAddress { get; set; } = "";
    [Required, StringLength(20)] public string ContactPhone { get; set; } = "";
    [StringLength(1000)] public string? Notes { get; set; }
}

public class SetStatusDto { public int StatusId { get; set; } }
