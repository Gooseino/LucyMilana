using System.Security.Claims;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using StoreApi.Authorization;
using StoreApi.DTOs;
using StoreApi.Services;

namespace StoreApi.Controllers;

[ApiController]
public abstract class ApiBase : ControllerBase
{
    protected int CurrentUserId => int.Parse(User.FindFirstValue("sub")!);
}

[ApiVersionNeutral]
[Route("api/auth")]
public class AuthController : ApiBase
{
    private readonly IAuthService _auth;
    public AuthController(IAuthService auth) => _auth = auth;

    [HttpPost("register"), AllowAnonymous]
    public async Task<ActionResult<UserDto>> Register(RegisterDto dto)
    {
        var user = await _auth.RegisterAsync(dto);
        return StatusCode(StatusCodes.Status201Created, user);
    }

    /// <summary>Вход. Ограничен rate limiting (429 при превышении числа попыток).</summary>
    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto) => await _auth.LoginAsync(dto);
}

[ApiVersionNeutral]
[Route("api/categories")]
public class CategoriesController : ApiBase
{
    private readonly ICategoryService _service;
    public CategoriesController(ICategoryService service) => _service = service;

    [HttpGet, AllowAnonymous]
    public async Task<ActionResult<List<CategoryDto>>> Get() => await _service.ListAsync();
}

[ApiVersion("1.0")]
[ApiVersion("2.0")]
[Route("api/products")]
public class ProductsController : ApiBase
{
    private readonly IProductService _service;
    public ProductsController(IProductService service) => _service = service;

    [HttpGet, AllowAnonymous]
    [MapToApiVersion("1.0")]
    public async Task<ActionResult<List<ProductDto>>> Get([FromQuery] int? categoryId) =>
        await _service.ListAsync(categoryId);

    // v2: тот же сервис, но другой контракт — карточка, цена и наличие вложены в объект каталога.
    [HttpGet, AllowAnonymous]
    [MapToApiVersion("2.0")]
    public async Task<ActionResult<ProductCatalogV2>> GetV2([FromQuery] int? categoryId)
    {
        var items = await _service.ListAsync(categoryId);
        return ProductCatalogV2.From(items);
    }

    [HttpGet("{id:int}"), AllowAnonymous]
    [MapToApiVersion("1.0")]
    [MapToApiVersion("2.0")]
    public async Task<ActionResult<ProductDto>> GetById(int id) => await _service.GetAsync(id);

    [HttpPost, Authorize(Policy = Policies.StaffOnly)]
    [MapToApiVersion("1.0")]
    [MapToApiVersion("2.0")]
    public async Task<ActionResult<ProductDto>> Create(ProductEditDto dto)
    {
        var created = await _service.CreateAsync(dto);
        var version = HttpContext.GetRequestedApiVersion();
        return Created($"/api/products/{created.Id}?api-version={version}", created);
    }

    [HttpPut("{id:int}"), Authorize(Policy = Policies.StaffOnly)]
    [MapToApiVersion("1.0")]
    [MapToApiVersion("2.0")]
    public async Task<ActionResult<ProductDto>> Update(int id, ProductEditDto dto) => await _service.UpdateAsync(id, dto);

    [HttpDelete("{id:int}"), Authorize(Policy = Policies.StaffOnly)]
    [MapToApiVersion("1.0")]
    [MapToApiVersion("2.0")]
    public async Task<IActionResult> Delete(int id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}

[ApiVersionNeutral]
[Route("api/orders")]
[Authorize]
public class OrdersController : ApiBase
{
    private readonly IOrderService _service;
    private readonly IAuthorizationService _authz;
    public OrdersController(IOrderService service, IAuthorizationService authz) { _service = service; _authz = authz; }

    /// <summary>Все заказы - только Менеджер/Администратор (role-based policy).</summary>
    [HttpGet, Authorize(Policy = Policies.StaffOnly)]
    public async Task<ActionResult<List<OrderDto>>> GetAll() => await _service.ListAllAsync();

    [HttpGet("my")]
    public async Task<ActionResult<List<OrderDto>>> GetMy() => await _service.ListByUserAsync(CurrentUserId);

    /// <summary>Чужой заказ видит только Администратор (resource-based policy).</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDto>> GetById(int id)
    {
        var order = await _service.GetAsync(id);
        var auth = await _authz.AuthorizeAsync(User, order, Policies.OwnerOrAdmin);
        if (!auth.Succeeded) return Forbid();
        return order;
    }

    [HttpPost]
    public async Task<ActionResult<OrderDto>> Create(CreateOrderDto dto)
    {
        var created = await _service.CreateAsync(CurrentUserId, dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<OrderDto>> Update(int id, UpdateOrderDto dto)
    {
        var order = await _service.GetAsync(id);
        var auth = await _authz.AuthorizeAsync(User, order, Policies.OwnerOrAdmin);
        if (!auth.Succeeded) return Forbid();
        return await _service.UpdateAsync(id, dto);
    }

    [HttpPut("{id:int}/status"), Authorize(Policy = Policies.StaffOnly)]
    public async Task<ActionResult<OrderDto>> SetStatus(int id, SetStatusDto dto) => await _service.SetStatusAsync(id, dto.StatusId);
}

[ApiVersionNeutral]
[Route("api/users")]
[Authorize]
public class UsersController : ApiBase
{
    private readonly IUserService _service;
    private readonly IAuthorizationService _authz;
    public UsersController(IUserService service, IAuthorizationService authz) { _service = service; _authz = authz; }

    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me() => await _service.GetAsync(CurrentUserId);

    [HttpGet, Authorize(Policy = Policies.AdminOnly)]
    public async Task<ActionResult<List<UserDto>>> GetAll() => await _service.ListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserDto>> GetById(int id)
    {
        var user = await _service.GetAsync(id);
        var auth = await _authz.AuthorizeAsync(User, user, Policies.OwnerOrAdmin);
        if (!auth.Succeeded) return Forbid();
        return user;
    }

    /// <summary>Профиль редактирует только владелец или Администратор.</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<UserDto>> Update(int id, UpdateUserDto dto)
    {
        var user = await _service.GetAsync(id);
        var auth = await _authz.AuthorizeAsync(User, user, Policies.OwnerOrAdmin);
        if (!auth.Succeeded) return Forbid();
        return await _service.UpdateAsync(id, dto);
    }

    [HttpPut("{id:int}/active"), Authorize(Policy = Policies.AdminOnly)]
    public async Task<ActionResult<UserDto>> SetActive(int id, SetActiveDto dto) => await _service.SetActiveAsync(id, dto.IsActive);
}
