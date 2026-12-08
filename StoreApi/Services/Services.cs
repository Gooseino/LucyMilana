using System.IdentityModel.Tokens.Jwt;
using System.Text;
using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using StoreApi.DTOs;
using StoreApi.Models;
using StoreApi.Repositories;

namespace StoreApi.Services;

/// <summary>Ошибка бизнес-логики с HTTP-кодом (превращается в понятный ответ, а не в 500).</summary>
public class AppException : Exception
{
    public int StatusCode { get; }
    public AppException(int statusCode, string message) : base(message) => StatusCode = statusCode;
}

public class JwtOptions
{
    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    public string Key { get; set; } = "";
    public int ExpiresMinutes { get; set; } = 60;
}

public interface IJwtService { (string Token, DateTime ExpiresAt) Create(User user); }

public class JwtService : IJwtService
{
    private readonly JwtOptions _opt;
    public JwtService(IOptions<JwtOptions> opt) => _opt = opt.Value;

    public (string Token, DateTime ExpiresAt) Create(User user)
    {
        var claims = new[]
        {
            new System.Security.Claims.Claim("sub", user.Id.ToString()),
            new System.Security.Claims.Claim("name", user.Login),
            new System.Security.Claims.Claim("role", user.Role.Name),
            new System.Security.Claims.Claim("jti", Guid.NewGuid().ToString())
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opt.Key));
        var expires = DateTime.UtcNow.AddMinutes(_opt.ExpiresMinutes);
        var token = new JwtSecurityToken(_opt.Issuer, _opt.Audience, claims,
            notBefore: DateTime.UtcNow, expires: expires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}

// ---------- Auth ----------
public interface IAuthService
{
    Task<UserDto> RegisterAsync(RegisterDto dto);
    Task<AuthResponseDto> LoginAsync(LoginDto dto);
}

public class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly IRoleRepository _roles;
    private readonly IPasswordHasher<User> _hasher;
    private readonly IJwtService _jwt;
    private readonly IMapper _mapper;

    public AuthService(IUserRepository users, IRoleRepository roles, IPasswordHasher<User> hasher, IJwtService jwt, IMapper mapper)
    { _users = users; _roles = roles; _hasher = hasher; _jwt = jwt; _mapper = mapper; }

    public async Task<UserDto> RegisterAsync(RegisterDto dto)
    {
        if (await _users.ExistsAsync(dto.Login, dto.Email))
            throw new AppException(409, "Пользователь с таким логином или email уже существует");
        var role = await _roles.GetByNameAsync(AppRoles.Customer)
                   ?? throw new AppException(500, "Роль 'Покупатель' не найдена в БД");

        var user = new User
        {
            Login = dto.Login, Email = dto.Email, RoleId = role.Id, Role = role,
            IsActive = true, RegistrationDate = DateTime.Today
        };
        user.PasswordHash = _hasher.HashPassword(user, dto.Password);
        await _users.AddAsync(user);
        await _users.SaveAsync();
        return _mapper.Map<UserDto>(user);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var user = await _users.GetByLoginAsync(dto.Login)
                   ?? throw new AppException(401, "Неверный логин или пароль");

        PasswordVerificationResult result;
        try { result = _hasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password); }
        catch (FormatException) { result = PasswordVerificationResult.Failed; }

        if (result == PasswordVerificationResult.Failed)
            throw new AppException(401, "Неверный логин или пароль");
        if (!user.IsActive)
            throw new AppException(403, "Учётная запись отключена");
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _hasher.HashPassword(user, dto.Password);
            await _users.SaveAsync();
        }

        var (token, expires) = _jwt.Create(user);
        return new AuthResponseDto { Token = token, ExpiresAt = expires, User = _mapper.Map<UserDto>(user) };
    }
}

// ---------- Users ----------
public interface IUserService
{
    Task<List<UserDto>> ListAsync();
    Task<UserDto> GetAsync(int id);
    Task<UserDto> UpdateAsync(int id, UpdateUserDto dto);
    Task<UserDto> SetActiveAsync(int id, bool isActive);
}

public class UserService : IUserService
{
    private readonly IUserRepository _users;
    private readonly IMapper _mapper;
    public UserService(IUserRepository users, IMapper mapper) { _users = users; _mapper = mapper; }

    public async Task<List<UserDto>> ListAsync() => _mapper.Map<List<UserDto>>(await _users.ListAsync());

    public async Task<UserDto> GetAsync(int id) =>
        _mapper.Map<UserDto>(await _users.GetByIdAsync(id) ?? throw new AppException(404, "Пользователь не найден"));

    public async Task<UserDto> UpdateAsync(int id, UpdateUserDto dto)
    {
        var user = await _users.GetByIdAsync(id) ?? throw new AppException(404, "Пользователь не найден");
        if (await _users.ExistsAsync("\0", dto.Email) && !string.Equals(user.Email, dto.Email, StringComparison.OrdinalIgnoreCase))
            throw new AppException(409, "Email уже используется");
        user.Email = dto.Email;
        await _users.SaveAsync();
        return _mapper.Map<UserDto>(user);
    }

    public async Task<UserDto> SetActiveAsync(int id, bool isActive)
    {
        var user = await _users.GetByIdAsync(id) ?? throw new AppException(404, "Пользователь не найден");
        user.IsActive = isActive;
        await _users.SaveAsync();
        return _mapper.Map<UserDto>(user);
    }
}

// ---------- Catalog ----------
public interface ICategoryService { Task<List<CategoryDto>> ListAsync(); }

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _repo;
    private readonly IMapper _mapper;
    public CategoryService(ICategoryRepository repo, IMapper mapper) { _repo = repo; _mapper = mapper; }
    public async Task<List<CategoryDto>> ListAsync() => _mapper.Map<List<CategoryDto>>(await _repo.ListAsync());
}

public interface IProductService
{
    Task<List<ProductDto>> ListAsync(int? categoryId);
    Task<ProductDto> GetAsync(int id);
    Task<ProductDto> CreateAsync(ProductEditDto dto);
    Task<ProductDto> UpdateAsync(int id, ProductEditDto dto);
    Task DeleteAsync(int id);
}

public class ProductService : IProductService
{
    private readonly IProductRepository _products;
    private readonly ICategoryRepository _categories;
    private readonly IMapper _mapper;
    public ProductService(IProductRepository products, ICategoryRepository categories, IMapper mapper)
    { _products = products; _categories = categories; _mapper = mapper; }

    public async Task<List<ProductDto>> ListAsync(int? categoryId) =>
        _mapper.Map<List<ProductDto>>(await _products.ListActiveAsync(categoryId));

    public async Task<ProductDto> GetAsync(int id) =>
        _mapper.Map<ProductDto>(await _products.GetAsync(id) ?? throw new AppException(404, "Товар не найден"));

    public async Task<ProductDto> CreateAsync(ProductEditDto dto)
    {
        if (!await _categories.ExistsAsync(dto.CategoryId)) throw new AppException(400, "Категория не существует");
        var product = _mapper.Map<Product>(dto);
        product.CreatedDate = DateTime.Today;
        await _products.AddAsync(product);
        await _products.SaveAsync();
        return await GetAsync(product.Id);
    }

    public async Task<ProductDto> UpdateAsync(int id, ProductEditDto dto)
    {
        var product = await _products.GetAsync(id) ?? throw new AppException(404, "Товар не найден");
        if (!await _categories.ExistsAsync(dto.CategoryId)) throw new AppException(400, "Категория не существует");
        _mapper.Map(dto, product);
        await _products.SaveAsync();
        return await GetAsync(id);
    }

    // мягкое удаление: товар может быть в заказах
    public async Task DeleteAsync(int id)
    {
        var product = await _products.GetAsync(id) ?? throw new AppException(404, "Товар не найден");
        product.IsActive = false;
        await _products.SaveAsync();
    }
}

// ---------- Orders ----------
public interface IOrderService
{
    Task<List<OrderDto>> ListAllAsync();
    Task<List<OrderDto>> ListByUserAsync(int userId);
    Task<OrderDto> GetAsync(int id);
    Task<OrderDto> CreateAsync(int userId, CreateOrderDto dto);
    Task<OrderDto> UpdateAsync(int id, UpdateOrderDto dto);
    Task<OrderDto> SetStatusAsync(int id, int statusId);
}

public class OrderService : IOrderService
{
    private const int NewStatusId = 1; // "Новый"
    private readonly IOrderRepository _orders;
    private readonly IProductRepository _products;
    private readonly IMapper _mapper;
    public OrderService(IOrderRepository orders, IProductRepository products, IMapper mapper)
    { _orders = orders; _products = products; _mapper = mapper; }

    public async Task<List<OrderDto>> ListAllAsync() => _mapper.Map<List<OrderDto>>(await _orders.ListAsync());
    public async Task<List<OrderDto>> ListByUserAsync(int userId) => _mapper.Map<List<OrderDto>>(await _orders.ListByUserAsync(userId));

    public async Task<OrderDto> GetAsync(int id) =>
        _mapper.Map<OrderDto>(await _orders.GetAsync(id) ?? throw new AppException(404, "Заказ не найден"));

    public async Task<OrderDto> CreateAsync(int userId, CreateOrderDto dto)
    {
        var wanted = dto.Items.GroupBy(i => i.ProductId).ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));
        var products = await _products.GetByIdsAsync(wanted.Keys);

        var order = new Order
        {
            UserId = userId, OrderDate = DateTime.Now, StatusId = NewStatusId,
            DeliveryAddress = dto.DeliveryAddress, ContactPhone = dto.ContactPhone, Notes = dto.Notes
        };
        foreach (var (productId, qty) in wanted)
        {
            var p = products.FirstOrDefault(x => x.Id == productId && x.IsActive)
                    ?? throw new AppException(400, $"Товар {productId} не найден");
            if (p.StockQuantity < qty)
                throw new AppException(400, $"Недостаточно товара '{p.Name}' на складе (доступно {p.StockQuantity})");
            p.StockQuantity -= qty;
            order.Items.Add(new OrderItem { ProductId = p.Id, Quantity = qty, PriceAtTime = p.Price });
            order.TotalAmount += p.Price * qty;
        }
        await _orders.AddAsync(order);
        await _orders.SaveAsync();
        return await GetAsync(order.Id);
    }

    public async Task<OrderDto> UpdateAsync(int id, UpdateOrderDto dto)
    {
        var order = await _orders.GetAsync(id) ?? throw new AppException(404, "Заказ не найден");
        _mapper.Map(dto, order);
        await _orders.SaveAsync();
        return _mapper.Map<OrderDto>(order);
    }

    public async Task<OrderDto> SetStatusAsync(int id, int statusId)
    {
        var order = await _orders.GetAsync(id) ?? throw new AppException(404, "Заказ не найден");
        if (!await _orders.StatusExistsAsync(statusId)) throw new AppException(400, "Статус не существует");
        order.StatusId = statusId;
        await _orders.SaveAsync();
        return await GetAsync(id);
    }
}
