using Microsoft.EntityFrameworkCore;
using StoreApi.Data;
using StoreApi.Models;

namespace StoreApi.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id);
    Task<User?> GetByLoginAsync(string login);
    Task<bool> ExistsAsync(string login, string email);
    Task<List<User>> ListAsync();
    Task AddAsync(User user);
    Task SaveAsync();
}

public interface IRoleRepository { Task<Role?> GetByNameAsync(string name); }

public interface ICategoryRepository
{
    Task<List<Category>> ListAsync();
    Task<bool> ExistsAsync(int id);
}

public interface IProductRepository
{
    Task<List<Product>> ListActiveAsync(int? categoryId);
    Task<Product?> GetAsync(int id);
    Task<List<Product>> GetByIdsAsync(IEnumerable<int> ids);
    Task AddAsync(Product product);
    Task SaveAsync();
}

public interface IOrderRepository
{
    Task<List<Order>> ListAsync();
    Task<List<Order>> ListByUserAsync(int userId);
    Task<Order?> GetAsync(int id);
    Task<bool> StatusExistsAsync(int statusId);
    Task AddAsync(Order order);
    Task SaveAsync();
}

public class UserRepository : IUserRepository
{
    private readonly StoreDbContext _db;
    public UserRepository(StoreDbContext db) => _db = db;
    public Task<User?> GetByIdAsync(int id) => _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == id);
    public Task<User?> GetByLoginAsync(string login) => _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Login == login);
    public Task<bool> ExistsAsync(string login, string email) => _db.Users.AnyAsync(u => u.Login == login || u.Email == email);
    public Task<List<User>> ListAsync() => _db.Users.Include(u => u.Role).OrderBy(u => u.Id).ToListAsync();
    public async Task AddAsync(User user) => await _db.Users.AddAsync(user);
    public Task SaveAsync() => _db.SaveChangesAsync();
}

public class RoleRepository : IRoleRepository
{
    private readonly StoreDbContext _db;
    public RoleRepository(StoreDbContext db) => _db = db;
    public Task<Role?> GetByNameAsync(string name) => _db.Roles.FirstOrDefaultAsync(r => r.Name == name);
}

public class CategoryRepository : ICategoryRepository
{
    private readonly StoreDbContext _db;
    public CategoryRepository(StoreDbContext db) => _db = db;
    public Task<List<Category>> ListAsync() => _db.Categories.OrderBy(c => c.Name).ToListAsync();
    public Task<bool> ExistsAsync(int id) => _db.Categories.AnyAsync(c => c.Id == id);
}

public class ProductRepository : IProductRepository
{
    private readonly StoreDbContext _db;
    public ProductRepository(StoreDbContext db) => _db = db;

    public Task<List<Product>> ListActiveAsync(int? categoryId) =>
        _db.Products.Include(p => p.Category)
            .Where(p => p.IsActive && (categoryId == null || p.CategoryId == categoryId))
            .OrderBy(p => p.Id).ToListAsync();

    public Task<Product?> GetAsync(int id) => _db.Products.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id);
    public Task<List<Product>> GetByIdsAsync(IEnumerable<int> ids) => _db.Products.Where(p => ids.Contains(p.Id)).ToListAsync();
    public async Task AddAsync(Product product) => await _db.Products.AddAsync(product);
    public Task SaveAsync() => _db.SaveChangesAsync();
}

public class OrderRepository : IOrderRepository
{
    private readonly StoreDbContext _db;
    public OrderRepository(StoreDbContext db) => _db = db;

    private IQueryable<Order> Full() => _db.Orders.Include(o => o.Status).Include(o => o.Items).ThenInclude(i => i.Product);

    public Task<List<Order>> ListAsync() => Full().OrderByDescending(o => o.OrderDate).ToListAsync();
    public Task<List<Order>> ListByUserAsync(int userId) => Full().Where(o => o.UserId == userId).OrderByDescending(o => o.OrderDate).ToListAsync();
    public Task<Order?> GetAsync(int id) => Full().FirstOrDefaultAsync(o => o.Id == id);
    public Task<bool> StatusExistsAsync(int statusId) => _db.OrderStatuses.AnyAsync(s => s.Id == statusId);
    public async Task AddAsync(Order order) => await _db.Orders.AddAsync(order);
    public Task SaveAsync() => _db.SaveChangesAsync();
}
